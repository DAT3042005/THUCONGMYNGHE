using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Data;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AdminController(ApplicationDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles, IWebHostEnvironment env) : Controller
{
    public const int LowStockThreshold = 5;
    private static readonly string[] Roles = ["Admin", "Employee", "Customer"];

    public async Task<IActionResult> Index()
    {
        ViewBag.Products = await db.Products.CountAsync(); ViewBag.Orders = await db.Orders.CountAsync();
        ViewBag.Pending = await db.Orders.CountAsync(x => x.Status == "Chờ xác nhận");
        ViewBag.Revenue = await db.Orders.Where(x => x.Status != "Đã hủy" && x.Payment != null && x.Payment.Status == "Đã thanh toán").SumAsync(x => (decimal?)x.Total) ?? 0;
        ViewBag.LowStock = await db.Products.CountAsync(x => x.Stock < LowStockThreshold && x.Status == "Active");
        ViewBag.Customers = (await users.GetUsersInRoleAsync("Customer")).Count;
        ViewBag.Reviews = await db.Reviews.CountAsync();
        ViewBag.LowStockItems = await db.Products.AsNoTracking().Where(x => x.Stock < LowStockThreshold && x.Status == "Active").OrderBy(x => x.Stock).ThenBy(x => x.Name).Take(6).ToListAsync();
        return View(await db.Orders.Include(x => x.Customer).OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync());
    }

    public async Task<IActionResult> Products(string? q, string? status, int? categoryId, bool lowStock = false)
    {
        var query = db.Products.Include(x => x.Category).Include(x => x.Images).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Name.Contains(q));
        if (status is "Active" or "Hidden") query = query.Where(x => x.Status == status);
        if (categoryId.HasValue) query = query.Where(x => x.CategoryId == categoryId);
        if (lowStock) query = query.Where(x => x.Stock < LowStockThreshold);
        ViewBag.Query = q; ViewBag.Status = status; ViewBag.CategoryId = categoryId; ViewBag.LowStock = lowStock;
        ViewBag.Categories = await db.Categories.OrderBy(x => x.Name).ToListAsync();
        return View(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
    }
    public async Task<IActionResult> Product(int? id)
    {
        await LoadProductOptions(id);
        if (id is null) return View(new ProductInput());
        var p = await db.Products.Include(x => x.Materials).ThenInclude(x => x.Material).Include(x => x.Purposes).Include(x => x.Suppliers).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        return View(new ProductInput { Id = p.Id, Name = p.Name, CategoryId = p.CategoryId, Price = p.Price, Stock = p.Stock, Description = p.Description, Size = p.Size, Weight = p.Weight, Origin = p.Origin, Status = p.Status, MaterialNames = string.Join(", ", p.Materials.Select(x => x.Material.Name).OrderBy(x => x)), PurposeIds = p.Purposes.Select(x => x.PurposeId).ToArray(), SupplierIds = p.Suppliers.Select(x => x.SupplierId).ToArray() });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProduct(ProductInput input)
    {
        await LoadProductOptions(input.Id == 0 ? null : input.Id);
        // Ô nhóm để trống đã có lỗi chuyển đổi dữ liệu; thay bằng một thông báo dễ hiểu.
        if (!await db.Categories.AnyAsync(x => x.Id == input.CategoryId)) { ModelState.Remove(nameof(input.CategoryId)); ModelState.AddModelError(nameof(input.CategoryId), "Vui lòng chọn nhóm sản phẩm."); }
        Product? p = null;
        if (input.Id != 0)
        {
            p = await db.Products.Include(x => x.Materials).Include(x => x.Purposes).Include(x => x.Suppliers).Include(x => x.Images).FirstOrDefaultAsync(x => x.Id == input.Id);
            if (p is null) return NotFound();
        }
        var uploads = (input.ImageFiles ?? []).Where(x => x.Length > 0).ToList();
        if (uploads.Any(x => x.Length > 5 * 1024 * 1024)) ModelState.AddModelError(nameof(input.ImageFiles), "Mỗi ảnh không được vượt quá 5 MB.");
        foreach (var file in uploads) if (!await IsImageAsync(file)) ModelState.AddModelError(nameof(input.ImageFiles), "Chỉ nhận ảnh JPG, PNG hoặc WEBP hợp lệ.");
        var materialNames = ParseMaterialNames(input.MaterialNames);
        if (materialNames.Any(x => x.Length > 100)) ModelState.AddModelError(nameof(input.MaterialNames), "Mỗi chất liệu tối đa 100 ký tự.");
        if (materialNames.Count > 10) ModelState.AddModelError(nameof(input.MaterialNames), "Chỉ ghi tối đa 10 chất liệu.");
        if (!ModelState.IsValid) return View("Product", input);
        var uploadedPaths = new List<string>();
        var folder = Path.Combine(env.WebRootPath, "images", "products"); Directory.CreateDirectory(folder);
        foreach (var file in uploads)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant(); var name = $"{Guid.NewGuid():N}{ext}";
            await using var stream = System.IO.File.Create(Path.Combine(folder, name)); await file.CopyToAsync(stream); uploadedPaths.Add("/images/products/" + name);
        }
        if (p is null) { p = new Product(); db.Products.Add(p); }
        p.Name = input.Name.Trim(); p.Description = input.Description.Trim(); p.CategoryId = input.CategoryId; p.Price = input.Price; p.Stock = input.Stock; p.Size = input.Size?.Trim(); p.Weight = input.Weight; p.Origin = input.Origin?.Trim(); p.Status = input.Status == "Hidden" ? "Hidden" : "Active";
        var wanted = await ResolveMaterialsAsync(materialNames);
        foreach (var link in p.Materials.Where(l => !wanted.Any(m => m.Id != 0 && m.Id == l.MaterialId)).ToList()) p.Materials.Remove(link);
        foreach (var material in wanted.Where(m => m.Id == 0 || !p.Materials.Any(l => l.MaterialId == m.Id))) p.Materials.Add(new ProductMaterial { Product = p, Material = material });
        p.Purposes.Clear(); foreach (var id in (input.PurposeIds ?? []).Distinct()) if (await db.Purposes.AnyAsync(x => x.Id == id)) p.Purposes.Add(new ProductPurpose { Product = p, PurposeId = id });
        p.Suppliers.Clear(); foreach (var id in (input.SupplierIds ?? []).Distinct()) if (await db.Suppliers.AnyAsync(x => x.Id == id)) p.Suppliers.Add(new ProductSupplier { Product = p, SupplierId = id });
        if (uploadedPaths.Count > 0)
        {
            var hasPrimary = p.Images.Any(x => x.IsPrimary);
            var order = p.Images.Count == 0 ? 0 : p.Images.Max(x => x.SortOrder) + 1;
            foreach (var (path, index) in uploadedPaths.Select((path, index) => (path, index))) p.Images.Add(new ProductImage { Product = p, Path = path, IsPrimary = !hasPrimary && index == 0, SortOrder = order + index });
        }
        await db.SaveChangesAsync(); TempData["Notice"] = "Đã lưu sản phẩm."; return RedirectToAction(nameof(Products));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var p = await db.Products.Include(x => x.Images).FirstOrDefaultAsync(x => x.Id == id); if (p is null) return NotFound();
        if (await db.OrderItems.AnyAsync(x => x.ProductId == id)) { p.Status = "Hidden"; TempData["Notice"] = "Sản phẩm đã có trong đơn hàng nên được ẩn thay vì xóa."; }
        else { var files = p.Images.Select(x => x.Path).ToList(); db.Products.Remove(p); await db.SaveChangesAsync(); foreach (var f in files) DeleteUploadedFile(f); TempData["Notice"] = "Đã xóa sản phẩm."; return RedirectToAction(nameof(Products)); }
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Products));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleProductStatus(int id)
    {
        var p = await db.Products.FindAsync(id); if (p is null) return NotFound();
        p.Status = p.Status == "Active" ? "Hidden" : "Active";
        await db.SaveChangesAsync(); TempData["Notice"] = p.Status == "Active" ? $"Đã hiển thị lại “{p.Name}”." : $"Đã ẩn “{p.Name}”.";
        return RedirectToAction(nameof(Products));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPrimaryImage(int id)
    {
        var image = await db.ProductImages.FindAsync(id); if (image is null) return NotFound();
        foreach (var other in await db.ProductImages.Where(x => x.ProductId == image.ProductId).ToListAsync()) other.IsPrimary = other.Id == id;
        await db.SaveChangesAsync(); TempData["Notice"] = "Đã đặt ảnh chính."; return RedirectToAction(nameof(Product), new { id = image.ProductId });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(int id)
    {
        var image = await db.ProductImages.FindAsync(id); if (image is null) return NotFound();
        var productId = image.ProductId; db.ProductImages.Remove(image); await db.SaveChangesAsync();
        DeleteUploadedFile(image.Path);
        if (image.IsPrimary && await db.ProductImages.Where(x => x.ProductId == productId).OrderBy(x => x.SortOrder).FirstOrDefaultAsync() is { } next) { next.IsPrimary = true; await db.SaveChangesAsync(); }
        TempData["Notice"] = "Đã xóa ảnh."; return RedirectToAction(nameof(Product), new { id = productId });
    }

    public async Task<IActionResult> Categories() { ViewBag.Counts = await db.Products.GroupBy(p => p.CategoryId).ToDictionaryAsync(g => g.Key, g => g.Count()); return View(await db.Categories.OrderBy(x => x.Name).ToListAsync()); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name)) TempData["Error"] = "Vui lòng nhập tên nhóm.";
        else if (await db.Categories.AnyAsync(x => x.Name == name.Trim())) TempData["Error"] = "Nhóm sản phẩm này đã tồn tại.";
        else { db.Categories.Add(new ProductCategory { Name = name.Trim(), Description = description?.Trim() }); await db.SaveChangesAsync(); TempData["Notice"] = "Đã thêm nhóm sản phẩm."; }
        return RedirectToAction(nameof(Categories));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(int id, string name, string? description) { var x = await db.Categories.FindAsync(id); if (x is null) return NotFound(); if (string.IsNullOrWhiteSpace(name)) return BadRequest(); x.Name = name.Trim(); x.Description = description?.Trim(); await db.SaveChangesAsync(); TempData["Notice"] = "Đã lưu nhóm sản phẩm."; return RedirectToAction(nameof(Categories)); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id) { var x = await db.Categories.FindAsync(id); if (x is not null && !await db.Products.AnyAsync(p => p.CategoryId == id)) { db.Categories.Remove(x); await db.SaveChangesAsync(); TempData["Notice"] = "Đã xóa nhóm sản phẩm."; } else TempData["Error"] = "Danh mục đang có sản phẩm nên chưa thể xóa."; return RedirectToAction(nameof(Categories)); }

    public async Task<IActionResult> Materials() => View(new LookupPageModel("Chất liệu", await db.Materials.OrderBy(x => x.Name).Select(x => new LookupRow(x.Id, x.Name)).ToListAsync()));
    public async Task<IActionResult> Purposes() => View(new LookupPageModel("Mục đích sử dụng", await db.Purposes.OrderBy(x => x.Name).Select(x => new LookupRow(x.Id, x.Name)).ToListAsync()));
    public async Task<IActionResult> Suppliers() => View(await db.Suppliers.OrderBy(x => x.Name).ToListAsync());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLookup(string type, string name)
    {
        if (!string.IsNullOrWhiteSpace(name)) { if (type == "material") db.Materials.Add(new Material { Name = name.Trim() }); else if (type == "purpose") db.Purposes.Add(new UsagePurpose { Name = name.Trim() }); await db.SaveChangesAsync(); }
        return RedirectToAction(type == "material" ? nameof(Materials) : nameof(Purposes));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditLookup(string type, int id, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return BadRequest();
        if (type == "material") { var x = await db.Materials.FindAsync(id); if (x is null) return NotFound(); x.Name = name.Trim(); }
        else if (type == "purpose") { var x = await db.Purposes.FindAsync(id); if (x is null) return NotFound(); x.Name = name.Trim(); }
        else return BadRequest();
        await db.SaveChangesAsync(); return RedirectToAction(type == "material" ? nameof(Materials) : nameof(Purposes));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLookup(string type, int id)
    {
        var inUse = false;
        if (type == "material") { var x = await db.Materials.Include(x => x.Products).FirstOrDefaultAsync(x => x.Id == id); if (x is not null && x.Products.Count == 0) db.Remove(x); else inUse = x is not null; }
        if (type == "purpose") { var x = await db.Purposes.Include(x => x.Products).FirstOrDefaultAsync(x => x.Id == id); if (x is not null && x.Products.Count == 0) db.Remove(x); else inUse = x is not null; }
        if (inUse) TempData["Error"] = "Mục này đang được sản phẩm sử dụng nên chưa thể xóa.";
        await db.SaveChangesAsync(); return RedirectToAction(type == "material" ? nameof(Materials) : nameof(Purposes));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSupplier(string name, string? email, string? phone, string? address) { if (!string.IsNullOrWhiteSpace(name)) { db.Suppliers.Add(new Supplier { Name = name.Trim(), Email = email, Phone = phone, Address = address }); await db.SaveChangesAsync(); } return RedirectToAction(nameof(Suppliers)); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSupplier(int id, string name, string? email, string? phone, string? address) { var x = await db.Suppliers.FindAsync(id); if (x is null) return NotFound(); if (string.IsNullOrWhiteSpace(name)) return BadRequest(); x.Name = name.Trim(); x.Email = email; x.Phone = phone; x.Address = address; await db.SaveChangesAsync(); return RedirectToAction(nameof(Suppliers)); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSupplier(int id) { var x = await db.Suppliers.Include(x => x.Products).FirstOrDefaultAsync(x => x.Id == id); if (x is not null && x.Products.Count == 0) db.Remove(x); else TempData["Error"] = "Nhà cung cấp đang liên kết sản phẩm."; await db.SaveChangesAsync(); return RedirectToAction(nameof(Suppliers)); }

    public async Task<IActionResult> Users(string? q, string? role)
    {
        var query = users.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.FullName.Contains(q) || x.Email!.Contains(q) || x.PhoneNumber!.Contains(q));
        var list = await query.OrderBy(x => x.FullName).ToListAsync();
        var map = new Dictionary<string, string>(); foreach (var user in list) map[user.Id] = string.Join(", ", await users.GetRolesAsync(user));
        if (role is not null && Roles.Contains(role)) list = list.Where(u => map[u.Id].Split(", ").Contains(role)).ToList();
        ViewBag.Roles = await roles.Roles.Select(x => x.Name!).ToListAsync(); ViewBag.UserRoles = map; ViewBag.Query = q; ViewBag.Role = role;
        ViewBag.CurrentUserId = users.GetUserId(User);
        ViewBag.NewUser = TempData["NewUserError"] is null ? new CreateUserInput() : new CreateUserInput { FullName = TempData["NewUserName"] as string ?? "", Email = TempData["NewUserEmail"] as string ?? "", Phone = TempData["NewUserPhone"] as string ?? "", Role = TempData["NewUserRole"] as string ?? "Employee" };
        return View(list);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(CreateUserInput input)
    {
        string? error = null;
        if (!Roles.Contains(input.Role)) error = "Vai trò không hợp lệ.";
        else if (!ModelState.IsValid) error = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
        else
        {
            var user = new ApplicationUser { UserName = input.Email.Trim(), Email = input.Email.Trim(), FullName = input.FullName.Trim(), PhoneNumber = input.Phone.Trim(), EmailConfirmed = true, LockoutEnabled = true };
            var result = await users.CreateAsync(user, input.Password);
            if (result.Succeeded) { await users.AddToRoleAsync(user, input.Role); TempData["Notice"] = $"Đã tạo tài khoản {user.Email} ({input.Role})."; return RedirectToAction(nameof(Users)); }
            error = string.Join(" ", result.Errors.Select(e => e.Description).Distinct());
        }
        TempData["Error"] = error; TempData["NewUserError"] = true; TempData["NewUserName"] = input.FullName; TempData["NewUserEmail"] = input.Email; TempData["NewUserPhone"] = input.Phone; TempData["NewUserRole"] = input.Role;
        return RedirectToAction(nameof(Users));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRole(string userId, string role)
    {
        if (!Roles.Contains(role)) return BadRequest();
        var user = await users.FindByIdAsync(userId); if (user is null) return NotFound();
        if (await users.IsInRoleAsync(user, "Admin") && userId == users.GetUserId(User) && role != "Admin") { TempData["Error"] = "Không thể tự gỡ quyền quản trị."; return RedirectToAction(nameof(Users)); }
        var current = await users.GetRolesAsync(user); await users.RemoveFromRolesAsync(user, current); await users.AddToRoleAsync(user, role); await users.UpdateSecurityStampAsync(user);
        TempData["Notice"] = $"Đã đổi vai trò của {user.Email} thành {role}."; return RedirectToAction(nameof(Users));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(string userId)
    {
        var user = await users.FindByIdAsync(userId); if (user is null) return NotFound();
        if (userId == users.GetUserId(User)) { TempData["Error"] = "Không thể tự khóa tài khoản của mình."; return RedirectToAction(nameof(Users)); }
        if (await users.IsLockedOutAsync(user)) { await users.SetLockoutEndDateAsync(user, null); await users.ResetAccessFailedCountAsync(user); TempData["Notice"] = $"Đã mở khóa {user.Email}."; }
        else { await users.SetLockoutEnabledAsync(user, true); await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue); await users.UpdateSecurityStampAsync(user); TempData["Notice"] = $"Đã khóa {user.Email}."; }
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> Reviews(int? rating) { var query = db.Reviews.AsNoTracking().Include(r => r.Product).Include(r => r.User).AsQueryable(); if (rating is >= 1 and <= 5) query = query.Where(r => r.Rating == rating); ViewBag.Rating = rating; return View(await query.OrderByDescending(r => r.CreatedAt).ToListAsync()); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(int id) { var r = await db.Reviews.FindAsync(id); if (r is null) return NotFound(); db.Reviews.Remove(r); await db.SaveChangesAsync(); TempData["Notice"] = "Đã xóa đánh giá."; return RedirectToAction(nameof(Reviews)); }

    public async Task<IActionResult> Reports(int? year, int? quarter, int? month)
    {
        var selectedYear = Math.Clamp(year ?? DateTime.Today.Year, 2000, 2100);
        if (month is not (>= 1 and <= 12)) month = null; if (quarter is not (>= 1 and <= 4) || month is not null) quarter = null;
        var start = month is not null ? new DateTime(selectedYear, month.Value, 1) : quarter is not null ? new DateTime(selectedYear, (quarter.Value - 1) * 3 + 1, 1) : new DateTime(selectedYear, 1, 1);
        var end = month is not null ? start.AddMonths(1) : quarter is not null ? start.AddMonths(3) : start.AddYears(1);
        // CreatedAt lưu theo UTC; kỳ báo cáo tính theo giờ địa phương.
        var startUtc = DateTime.SpecifyKind(start, DateTimeKind.Local).ToUniversalTime(); var endUtc = DateTime.SpecifyKind(end, DateTimeKind.Local).ToUniversalTime();
        var orders = await db.Orders.AsNoTracking().Where(x => x.CreatedAt >= startUtc && x.CreatedAt < endUtc).Include(x => x.Customer).Include(x => x.Payment).OrderByDescending(x => x.CreatedAt).ToListAsync();
        var top = await db.OrderItems.AsNoTracking().Where(i => i.Order.CreatedAt >= startUtc && i.Order.CreatedAt < endUtc && i.Order.Status != "Đã hủy")
            .GroupBy(i => new { i.ProductId, i.ProductName }).Select(g => new { g.Key.ProductId, g.Key.ProductName, Quantity = g.Sum(i => i.Quantity), Revenue = g.Sum(i => i.Quantity * i.UnitPrice) })
            .OrderByDescending(x => x.Quantity).ThenByDescending(x => x.Revenue).Take(10)
            .Select(x => new TopProductRow(x.ProductId, x.ProductName, x.Quantity, x.Revenue)).ToListAsync();
        var paid = orders.Where(x => x.Status != "Đã hủy" && x.Payment?.Status == "Đã thanh toán").ToList();
        return View(new ReportViewModel(start, end, orders, paid.Count, paid.Sum(x => x.Total))
        {
            Year = selectedYear, Quarter = quarter, Month = month, TopProducts = top,
            StatusCounts = orders.GroupBy(o => o.Status).ToDictionary(g => g.Key, g => g.Count())
        });
    }
    /// <summary>Tách chuỗi chất liệu do quản trị ghi (cách nhau bởi dấu phẩy, chấm phẩy hoặc xuống dòng), bỏ trùng không phân biệt hoa thường.</summary>
    private static List<string> ParseMaterialNames(string? raw) =>
        (raw ?? "").Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => System.Text.RegularExpressions.Regex.Replace(x, @"\s+", " "))
            .Where(x => x.Length > 0).DistinctBy(x => x.ToLowerInvariant()).ToList();

    /// <summary>Dùng lại chất liệu đã có cùng tên, chưa có thì tạo mới.</summary>
    private async Task<List<Material>> ResolveMaterialsAsync(List<string> names)
    {
        var existing = names.Count == 0 ? [] : await db.Materials.Where(m => names.Contains(m.Name)).ToListAsync();
        var result = new List<Material>();
        foreach (var name in names)
        {
            var material = existing.Concat(db.Materials.Local).FirstOrDefault(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));
            if (material is null) { material = new Material { Name = name }; db.Materials.Add(material); }
            result.Add(material);
        }
        return result;
    }
    private async Task LoadProductOptions(int? productId)
    {
        ViewBag.Categories = await db.Categories.OrderBy(x => x.Name).ToListAsync(); ViewBag.Materials = await db.Materials.OrderBy(x => x.Name).ToListAsync(); ViewBag.Purposes = await db.Purposes.OrderBy(x => x.Name).ToListAsync(); ViewBag.Suppliers = await db.Suppliers.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Images = productId is null ? new List<ProductImage>() : await db.ProductImages.AsNoTracking().Where(x => x.ProductId == productId).OrderByDescending(x => x.IsPrimary).ThenBy(x => x.SortOrder).ToListAsync();
    }
    private void DeleteUploadedFile(string path)
    {
        if (!path.StartsWith("/images/products/", StringComparison.Ordinal)) return; // ảnh mẫu dùng chung, không xóa
        var full = Path.GetFullPath(Path.Combine(env.WebRootPath, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
        var root = Path.GetFullPath(Path.Combine(env.WebRootPath, "images", "products")) + Path.DirectorySeparatorChar;
        if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(full)) System.IO.File.Delete(full);
    }
    private static async Task<bool> IsImageAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant(); if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp")) return false;
        var header = new byte[12]; await using var input = file.OpenReadStream(); var read = await input.ReadAsync(header);
        return (ext is ".jpg" or ".jpeg") && read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF || ext == ".png" && read >= 8 && header.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) || ext == ".webp" && read >= 12 && header.Take(4).SequenceEqual("RIFF"u8.ToArray()) && header.Skip(8).Take(4).SequenceEqual("WEBP"u8.ToArray());
    }
}
public sealed record LookupRow(int Id, string Name);
public sealed record LookupPageModel(string Title, IReadOnlyList<LookupRow> Items);
public sealed record TopProductRow(int ProductId, string Name, int Quantity, decimal Revenue);
public sealed record ReportViewModel(DateTime Start, DateTime End, IReadOnlyList<CustomerOrder> Orders, int PaidCount, decimal Revenue)
{
    public int Year { get; init; }
    public int? Quarter { get; init; }
    public int? Month { get; init; }
    public IReadOnlyList<TopProductRow> TopProducts { get; init; } = [];
    public IReadOnlyDictionary<string, int> StatusCounts { get; init; } = new Dictionary<string, int>();
}
