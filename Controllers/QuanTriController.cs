using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.DuLieu;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

[Authorize(Roles = "Admin")]
public sealed class QuanTriController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<ApplicationRole> roles,
    IWebHostEnvironment env
) : Controller
{
    public const int LowStockThreshold = 5;
    private static readonly string[] Roles = ["Admin", "Employee", "Customer"];

    public async Task<IActionResult> Index()
    {
        ViewBag.Products = await db.Products.CountAsync();
        ViewBag.Orders = await db.Orders.CountAsync();
        ViewBag.Pending = await db.Orders.CountAsync(x => x.Status == "Chờ xác nhận");
        ViewBag.Revenue = await db
            .Orders.Where(x =>
                x.Status != "Đã hủy" && x.Payment != null && x.Payment.Status == "Đã thanh toán"
            )
            .SumAsync(x => (decimal?)x.Total)
            ?? 0;
        ViewBag.LowStock = await db.Products.CountAsync(x =>
            x.Stock < LowStockThreshold && x.Status == "Active"
        );
        ViewBag.Customers = await db.Customers.CountAsync();
        ViewBag.Staff = await db.Staff.CountAsync(x => x.WorkStatus == "Đang làm việc");
        ViewBag.LowStockItems = await db
            .Products.AsNoTracking()
            .Where(x => x.Stock < LowStockThreshold && x.Status == "Active")
            .OrderBy(x => x.Stock)
            .ThenBy(x => x.Name)
            .Take(6)
            .ToListAsync();
        return View(
            await db
                .Orders.Include(x => x.Customer)
                    .ThenInclude(x => x.User)
                .OrderByDescending(x => x.CreatedAt)
                .Take(8)
                .ToListAsync()
        );
    }

    public async Task<IActionResult> DanhSachSanPham(
        string? q,
        string? status,
        int? categoryId,
        bool lowStock = false
    )
    {
        var query = db.Products.Include(x => x.Category).Include(x => x.Images).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.Name.Contains(q));
        if (status is "Active" or "Hidden")
            query = query.Where(x => x.Status == status);
        if (categoryId.HasValue)
            query = query.Where(x => x.CategoryId == categoryId);
        if (lowStock)
            query = query.Where(x => x.Stock < LowStockThreshold);
        ViewBag.Query = q;
        ViewBag.Status = status;
        ViewBag.CategoryId = categoryId;
        ViewBag.LowStock = lowStock;
        ViewBag.Categories = await db.Categories.OrderBy(x => x.Name).ToListAsync();
        return View(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
    }

    public async Task<IActionResult> SanPham(int? id)
    {
        await LoadProductOptions(id);
        if (id is null)
            return View(new ProductInput());
        var p = await db
            .Products.Include(x => x.Materials)
                .ThenInclude(x => x.Material)
            .Include(x => x.Purposes)
            .Include(x => x.Suppliers)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (p is null)
            return NotFound();
        return View(
            new ProductInput
            {
                Id = p.Id,
                Name = p.Name,
                CategoryId = p.CategoryId,
                Price = p.Price,
                Stock = p.Stock,
                Description = p.Description,
                Size = p.Size,
                Weight = p.Weight,
                Origin = p.Origin,
                Status = p.Status,
                MaterialNames = string.Join(
                    ", ",
                    p.Materials.Select(x => x.Material.Name).OrderBy(x => x)
                ),
                PurposeIds = p.Purposes.Select(x => x.PurposeId).ToArray(),
                SupplierIds = p.Suppliers.Select(x => x.SupplierId).ToArray(),
            }
        );
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuSanPham(ProductInput input)
    {
        await LoadProductOptions(input.Id == 0 ? null : input.Id);
        // Ô nhóm để trống đã có lỗi chuyển đổi dữ liệu; thay bằng một thông báo dễ hiểu.
        if (!await db.Categories.AnyAsync(x => x.Id == input.CategoryId))
        {
            ModelState.Remove(nameof(input.CategoryId));
            ModelState.AddModelError(nameof(input.CategoryId), "Vui lòng chọn nhóm sản phẩm.");
        }
        Product? p = null;
        if (input.Id != 0)
        {
            p = await db
                .Products.Include(x => x.Materials)
                .Include(x => x.Purposes)
                .Include(x => x.Suppliers)
                .Include(x => x.Images)
                .FirstOrDefaultAsync(x => x.Id == input.Id);
            if (p is null)
                return NotFound();
        }
        var uploads = (input.ImageFiles ?? []).Where(x => x.Length > 0).ToList();
        if (uploads.Any(x => x.Length > 5 * 1024 * 1024))
            ModelState.AddModelError(nameof(input.ImageFiles), "Mỗi ảnh không được vượt quá 5 MB.");
        foreach (var file in uploads)
            if (!await IsImageAsync(file))
                ModelState.AddModelError(
                    nameof(input.ImageFiles),
                    "Chỉ nhận ảnh JPG, PNG hoặc WEBP hợp lệ."
                );
        var materialNames = ParseMaterialNames(input.MaterialNames);
        if (materialNames.Any(x => x.Length > 100))
            ModelState.AddModelError(
                nameof(input.MaterialNames),
                "Mỗi chất liệu tối đa 100 ký tự."
            );
        if (materialNames.Count > 10)
            ModelState.AddModelError(nameof(input.MaterialNames), "Chỉ ghi tối đa 10 chất liệu.");
        if (!ModelState.IsValid)
            return View("SanPham", input);
        var uploadedPaths = new List<string>();
        var folder = Path.Combine(env.WebRootPath, "images", "products");
        Directory.CreateDirectory(folder);
        foreach (var file in uploads)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var name = $"{Guid.NewGuid():N}{ext}";
            await using var stream = System.IO.File.Create(Path.Combine(folder, name));
            await file.CopyToAsync(stream);
            uploadedPaths.Add("/images/products/" + name);
        }
        if (p is null)
        {
            p = new Product();
            db.Products.Add(p);
        }
        p.Name = input.Name.Trim();
        p.Description = input.Description.Trim();
        p.CategoryId = input.CategoryId;
        p.Price = input.Price;
        p.Stock = input.Stock;
        p.Size = input.Size?.Trim();
        p.Weight = input.Weight;
        p.Origin = input.Origin?.Trim();
        p.Status = input.Status == "Hidden" ? "Hidden" : "Active";
        var wanted = await ResolveMaterialsAsync(materialNames);
        foreach (
            var link in p
                .Materials.Where(l => !wanted.Any(m => m.Id != 0 && m.Id == l.MaterialId))
                .ToList()
        )
            p.Materials.Remove(link);
        foreach (
            var material in wanted.Where(m =>
                m.Id == 0 || !p.Materials.Any(l => l.MaterialId == m.Id)
            )
        )
            p.Materials.Add(new ProductMaterial { Product = p, Material = material });
        p.Purposes.Clear();
        foreach (var id in (input.PurposeIds ?? []).Distinct())
            if (await db.Purposes.AnyAsync(x => x.Id == id))
                p.Purposes.Add(new ProductPurpose { Product = p, PurposeId = id });
        p.Suppliers.Clear();
        foreach (var id in (input.SupplierIds ?? []).Distinct())
            if (await db.Suppliers.AnyAsync(x => x.Id == id))
                p.Suppliers.Add(new ProductSupplier { Product = p, SupplierId = id });
        if (uploadedPaths.Count > 0)
        {
            var hasPrimary = p.Images.Any(x => x.IsPrimary);
            var order = p.Images.Count == 0 ? 0 : p.Images.Max(x => x.SortOrder) + 1;
            foreach (var (path, index) in uploadedPaths.Select((path, index) => (path, index)))
                p.Images.Add(
                    new ProductImage
                    {
                        Product = p,
                        Path = path,
                        IsPrimary = !hasPrimary && index == 0,
                        SortOrder = order + index,
                    }
                );
        }
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã lưu sản phẩm.";
        return RedirectToAction(nameof(DanhSachSanPham));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaSanPham(int id)
    {
        var p = await db.Products.Include(x => x.Images).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null)
            return NotFound();
        if (await db.OrderItems.AnyAsync(x => x.ProductId == id))
        {
            p.Status = "Hidden";
            TempData["Notice"] = "Sản phẩm đã có trong đơn hàng nên được ẩn thay vì xóa.";
        }
        else
        {
            var files = p.Images.Select(x => x.Path).ToList();
            db.Products.Remove(p);
            await db.SaveChangesAsync();
            foreach (var f in files)
                DeleteUploadedFile(f);
            TempData["Notice"] = "Đã xóa sản phẩm.";
            return RedirectToAction(nameof(DanhSachSanPham));
        }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(DanhSachSanPham));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThaiSanPham(int id)
    {
        var p = await db.Products.FindAsync(id);
        if (p is null)
            return NotFound();
        p.Status = p.Status == "Active" ? "Hidden" : "Active";
        await db.SaveChangesAsync();
        TempData["Notice"] =
            p.Status == "Active" ? $"Đã hiển thị lại “{p.Name}”." : $"Đã ẩn “{p.Name}”.";
        return RedirectToAction(nameof(DanhSachSanPham));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatAnhChinh(int id)
    {
        var image = await db.ProductImages.FindAsync(id);
        if (image is null)
            return NotFound();
        foreach (
            var other in await db
                .ProductImages.Where(x => x.ProductId == image.ProductId)
                .ToListAsync()
        )
            other.IsPrimary = other.Id == id;
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã đặt ảnh chính.";
        return RedirectToAction(nameof(SanPham), new { id = image.ProductId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaAnh(int id)
    {
        var image = await db.ProductImages.FindAsync(id);
        if (image is null)
            return NotFound();
        var productId = image.ProductId;
        db.ProductImages.Remove(image);
        await db.SaveChangesAsync();
        DeleteUploadedFile(image.Path);
        if (
            image.IsPrimary
            && await db
                .ProductImages.Where(x => x.ProductId == productId)
                .OrderBy(x => x.SortOrder)
                .FirstOrDefaultAsync()
                is { } next
        )
        {
            next.IsPrimary = true;
            await db.SaveChangesAsync();
        }
        TempData["Notice"] = "Đã xóa ảnh.";
        return RedirectToAction(nameof(SanPham), new { id = productId });
    }

    public async Task<IActionResult> NhomSanPham()
    {
        ViewBag.Counts = await db
            .Products.GroupBy(p => p.CategoryId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());
        return View(await db.Categories.OrderBy(x => x.Name).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemNhomSanPham(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            TempData["Error"] = "Vui lòng nhập tên nhóm.";
        else if (await db.Categories.AnyAsync(x => x.Name == name.Trim()))
            TempData["Error"] = "Nhóm sản phẩm này đã tồn tại.";
        else
        {
            db.Categories.Add(
                new ProductCategory { Name = name.Trim(), Description = description?.Trim() }
            );
            await db.SaveChangesAsync();
            TempData["Notice"] = "Đã thêm nhóm sản phẩm.";
        }
        return RedirectToAction(nameof(NhomSanPham));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaNhomSanPham(int id, string name, string? description)
    {
        var x = await db.Categories.FindAsync(id);
        if (x is null)
            return NotFound();
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest();
        x.Name = name.Trim();
        x.Description = description?.Trim();
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã lưu nhóm sản phẩm.";
        return RedirectToAction(nameof(NhomSanPham));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaNhomSanPham(int id)
    {
        var x = await db.Categories.FindAsync(id);
        if (x is not null && !await db.Products.AnyAsync(p => p.CategoryId == id))
        {
            db.Categories.Remove(x);
            await db.SaveChangesAsync();
            TempData["Notice"] = "Đã xóa nhóm sản phẩm.";
        }
        else
            TempData["Error"] = "Danh mục đang có sản phẩm nên chưa thể xóa.";
        return RedirectToAction(nameof(NhomSanPham));
    }

    // ===== Chất liệu (CHAT_LIEU) và mục đích sử dụng (MUC_DICH): tên + mô tả =====
    public async Task<IActionResult> ChatLieu() =>
        View(
            new LookupPageModel(
                "Chất liệu",
                await db
                    .Materials.OrderBy(x => x.Name)
                    .Select(x => new LookupRow(x.Id, x.Name, x.Description))
                    .ToListAsync()
            )
        );

    public async Task<IActionResult> MucDichSuDung() =>
        View(
            new LookupPageModel(
                "Mục đích sử dụng",
                await db
                    .Purposes.OrderBy(x => x.Name)
                    .Select(x => new LookupRow(x.Id, x.Name, x.Description))
                    .ToListAsync()
            )
        );

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemDanhMuc(string type, string name, string? description)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            if (type == "material")
                db.Materials.Add(
                    new Material { Name = name.Trim(), Description = Clean(description) }
                );
            else if (type == "purpose")
                db.Purposes.Add(
                    new UsagePurpose { Name = name.Trim(), Description = Clean(description) }
                );
            await db.SaveChangesAsync();
        }
        return RedirectToAction(type == "material" ? nameof(ChatLieu) : nameof(MucDichSuDung));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaDanhMuc(
        string type,
        int id,
        string name,
        string? description
    )
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest();
        if (type == "material")
        {
            var x = await db.Materials.FindAsync(id);
            if (x is null)
                return NotFound();
            x.Name = name.Trim();
            x.Description = Clean(description);
        }
        else if (type == "purpose")
        {
            var x = await db.Purposes.FindAsync(id);
            if (x is null)
                return NotFound();
            x.Name = name.Trim();
            x.Description = Clean(description);
        }
        else
            return BadRequest();
        await db.SaveChangesAsync();
        return RedirectToAction(type == "material" ? nameof(ChatLieu) : nameof(MucDichSuDung));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaDanhMuc(string type, int id)
    {
        var inUse = false;
        if (type == "material")
        {
            var x = await db
                .Materials.Include(x => x.Products)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (x is not null && x.Products.Count == 0)
                db.Remove(x);
            else
                inUse = x is not null;
        }
        if (type == "purpose")
        {
            var x = await db.Purposes.Include(x => x.Products).FirstOrDefaultAsync(x => x.Id == id);
            if (x is not null && x.Products.Count == 0)
                db.Remove(x);
            else
                inUse = x is not null;
        }
        if (inUse)
            TempData["Error"] = "Mục này đang được sản phẩm sử dụng nên chưa thể xóa.";
        await db.SaveChangesAsync();
        return RedirectToAction(type == "material" ? nameof(ChatLieu) : nameof(MucDichSuDung));
    }

    // ===== Nhà cung cấp (NHA_CUNG_CAP): thuộc một quốc gia, có thể đặt tại một phường/xã =====
    public async Task<IActionResult> NhaCungCap()
    {
        await LoadAddressOptions();
        return View(
            await db
                .Suppliers.Include(x => x.Country)
                .Include(x => x.Ward)
                    .ThenInclude(x => x!.Province)
                .OrderBy(x => x.Name)
                .ToListAsync()
        );
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemNhaCungCap(SupplierInput input)
    {
        if (await SupplierErrorAsync(input) is { } error)
            TempData["Error"] = error;
        else
        {
            var x = new Supplier();
            CopySupplier(input, x);
            db.Suppliers.Add(x);
            await db.SaveChangesAsync();
            TempData["Notice"] = "Đã thêm nhà cung cấp.";
        }
        return RedirectToAction(nameof(NhaCungCap));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaNhaCungCap(int id, SupplierInput input)
    {
        var x = await db.Suppliers.FindAsync(id);
        if (x is null)
            return NotFound();
        if (await SupplierErrorAsync(input) is { } error)
            TempData["Error"] = error;
        else
        {
            CopySupplier(input, x);
            await db.SaveChangesAsync();
            TempData["Notice"] = "Đã lưu nhà cung cấp.";
        }
        return RedirectToAction(nameof(NhaCungCap));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaNhaCungCap(int id)
    {
        var x = await db.Suppliers.Include(x => x.Products).FirstOrDefaultAsync(x => x.Id == id);
        if (x is not null && x.Products.Count == 0)
            db.Remove(x);
        else
            TempData["Error"] = "Nhà cung cấp đang liên kết sản phẩm.";
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(NhaCungCap));
    }

    private async Task<string?> SupplierErrorAsync(SupplierInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
            return "Vui lòng nhập tên nhà cung cấp.";
        if (!await db.Countries.AnyAsync(c => c.Id == input.CountryId))
            return "Vui lòng chọn quốc gia.";
        if (input.WardId is not null && !await db.Wards.AnyAsync(w => w.Id == input.WardId))
            return "Phường/xã không hợp lệ.";
        return null;
    }

    private static void CopySupplier(SupplierInput input, Supplier x)
    {
        x.Name = input.Name!.Trim();
        x.Email = Clean(input.Email);
        x.Phone = Clean(input.Phone);
        x.Address = Clean(input.Address);
        x.Note = Clean(input.Note);
        x.CountryId = input.CountryId;
        x.WardId = input.WardId;
    }

    // ===== Tỉnh/thành (TINH_THANH) và phường/xã (PHUONG_XA) =====
    public async Task<IActionResult> TinhThanh(int? id)
    {
        var provinces = await db.Provinces.Include(x => x.Wards).OrderBy(x => x.Name).ToListAsync();
        var selected = provinces.FirstOrDefault(x => x.Id == id) ?? provinces.FirstOrDefault();
        ViewBag.Selected = selected;
        return View(provinces);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemTinhThanh(string name, string type)
    {
        if (string.IsNullOrWhiteSpace(name) || !ProvinceTypes.Contains(type))
            TempData["Error"] = "Vui lòng nhập tên và chọn loại tỉnh/thành.";
        else if (await db.Provinces.AnyAsync(x => x.Name == name.Trim()))
            TempData["Error"] = "Tỉnh/thành này đã có.";
        else
        {
            var x = new Province { Name = name.Trim(), Type = type };
            db.Provinces.Add(x);
            await db.SaveChangesAsync();
            TempData["Notice"] = $"Đã thêm {x.FullName}.";
            return RedirectToAction(nameof(TinhThanh), new { id = x.Id });
        }
        return RedirectToAction(nameof(TinhThanh));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaTinhThanh(int id, string name, string type)
    {
        var x = await db.Provinces.FindAsync(id);
        if (x is null)
            return NotFound();
        if (string.IsNullOrWhiteSpace(name) || !ProvinceTypes.Contains(type))
            return BadRequest();
        x.Name = name.Trim();
        x.Type = type;
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã lưu tỉnh/thành.";
        return RedirectToAction(nameof(TinhThanh), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaTinhThanh(int id)
    {
        var x = await db.Provinces.Include(x => x.Wards).FirstOrDefaultAsync(x => x.Id == id);
        if (x is null)
            return NotFound();
        if (x.Wards.Count > 0)
        {
            TempData["Error"] = "Tỉnh/thành còn phường/xã nên chưa thể xóa.";
            return RedirectToAction(nameof(TinhThanh), new { id });
        }
        db.Provinces.Remove(x);
        await db.SaveChangesAsync();
        TempData["Notice"] = $"Đã xóa {x.FullName}.";
        return RedirectToAction(nameof(TinhThanh));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemPhuongXa(int provinceId, string name, string type)
    {
        if (!await db.Provinces.AnyAsync(x => x.Id == provinceId))
            return NotFound();
        if (string.IsNullOrWhiteSpace(name) || !WardTypes.Contains(type))
            TempData["Error"] = "Vui lòng nhập tên và chọn loại phường/xã.";
        else if (
            await db.Wards.AnyAsync(x =>
                x.ProvinceId == provinceId && x.Name == name.Trim() && x.Type == type
            )
        )
            TempData["Error"] = "Phường/xã này đã có.";
        else
        {
            db.Wards.Add(
                new Ward
                {
                    ProvinceId = provinceId,
                    Name = name.Trim(),
                    Type = type,
                }
            );
            await db.SaveChangesAsync();
            TempData["Notice"] = $"Đã thêm {type} {name.Trim()}.";
        }
        return RedirectToAction(nameof(TinhThanh), new { id = provinceId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaPhuongXa(int id, string name, string type)
    {
        var x = await db.Wards.FindAsync(id);
        if (x is null)
            return NotFound();
        if (string.IsNullOrWhiteSpace(name) || !WardTypes.Contains(type))
            return BadRequest();
        x.Name = name.Trim();
        x.Type = type;
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã lưu phường/xã.";
        return RedirectToAction(nameof(TinhThanh), new { id = x.ProvinceId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaPhuongXa(int id)
    {
        var x = await db.Wards.FindAsync(id);
        if (x is null)
            return NotFound();
        if (
            await db.Shipments.AnyAsync(s => s.WardId == id)
            || await db.Suppliers.AnyAsync(s => s.WardId == id)
        )
            TempData["Error"] =
                "Phường/xã đã được dùng trong đơn hàng hoặc nhà cung cấp nên chưa thể xóa.";
        else
        {
            db.Wards.Remove(x);
            await db.SaveChangesAsync();
            TempData["Notice"] = $"Đã xóa {x.FullName}.";
        }
        return RedirectToAction(nameof(TinhThanh), new { id = x.ProvinceId });
    }

    // ===== Quốc gia (QUOC_GIA) =====
    public async Task<IActionResult> QuocGia()
    {
        ViewBag.Counts = await db
            .Suppliers.GroupBy(x => x.CountryId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());
        return View(await db.Countries.OrderBy(x => x.Name).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemQuocGia(string name, string? isoCode)
    {
        if (string.IsNullOrWhiteSpace(name))
            TempData["Error"] = "Vui lòng nhập tên quốc gia.";
        else if (await db.Countries.AnyAsync(x => x.Name == name.Trim()))
            TempData["Error"] = "Quốc gia này đã có.";
        else
        {
            db.Countries.Add(
                new Country { Name = name.Trim(), IsoCode = Clean(isoCode)?.ToUpperInvariant() }
            );
            await db.SaveChangesAsync();
            TempData["Notice"] = "Đã thêm quốc gia.";
        }
        return RedirectToAction(nameof(QuocGia));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaQuocGia(int id, string name, string? isoCode)
    {
        var x = await db.Countries.FindAsync(id);
        if (x is null)
            return NotFound();
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest();
        x.Name = name.Trim();
        x.IsoCode = Clean(isoCode)?.ToUpperInvariant();
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã lưu quốc gia.";
        return RedirectToAction(nameof(QuocGia));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaQuocGia(int id)
    {
        var x = await db.Countries.FindAsync(id);
        if (x is null)
            return NotFound();
        if (await db.Suppliers.AnyAsync(s => s.CountryId == id))
            TempData["Error"] = "Quốc gia đang có nhà cung cấp nên chưa thể xóa.";
        else
        {
            db.Countries.Remove(x);
            await db.SaveChangesAsync();
            TempData["Notice"] = "Đã xóa quốc gia.";
        }
        return RedirectToAction(nameof(QuocGia));
    }

    // ===== Phương thức thanh toán (PHUONG_THUC_TT): mã cố định nên chỉ sửa tên và mô tả =====
    public async Task<IActionResult> PhuongThucThanhToan()
    {
        ViewBag.Counts = await db
            .Payments.GroupBy(x => x.PaymentMethodId)
            .ToDictionaryAsync(g => g.Key, g => g.Count());
        return View(await db.PaymentMethods.OrderBy(x => x.Id).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaPhuongThucThanhToan(int id, string name, string? description)
    {
        var x = await db.PaymentMethods.FindAsync(id);
        if (x is null)
            return NotFound();
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest();
        x.Name = name.Trim();
        x.Description = Clean(description);
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã lưu phương thức thanh toán.";
        return RedirectToAction(nameof(PhuongThucThanhToan));
    }

    public static readonly string[] ProvinceTypes = ["Thành phố", "Tỉnh"];
    public static readonly string[] WardTypes = ["Phường", "Xã", "Đặc khu"];

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task LoadAddressOptions()
    {
        ViewBag.Countries = await db.Countries.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Provinces = await db
            .Provinces.Include(x => x.Wards)
            .OrderBy(x => x.Name)
            .ToListAsync();
    }

    public async Task<IActionResult> NguoiDung(string? q, string? role)
    {
        var query = users.Users.Include(x => x.Staff).Include(x => x.Customer).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x =>
                x.FullName.Contains(q) || x.Email!.Contains(q) || x.PhoneNumber!.Contains(q)
            );
        var list = await query.OrderBy(x => x.FullName).ToListAsync();
        var map = new Dictionary<string, string>();
        foreach (var user in list)
            map[user.Id] = string.Join(", ", await users.GetRolesAsync(user));
        if (role is not null && Roles.Contains(role))
            list = list.Where(u => map[u.Id].Split(", ").Contains(role)).ToList();
        ViewBag.Roles = await roles.Roles.Select(x => x.Name!).ToListAsync();
        ViewBag.RoleDescriptions = await roles.Roles.ToDictionaryAsync(
            x => x.Name!,
            x => x.Description ?? ""
        );
        ViewBag.UserRoles = map;
        ViewBag.Query = q;
        ViewBag.Role = role;
        ViewBag.CurrentUserId = users.GetUserId(User);
        ViewBag.NewUser = TempData["NewUserError"] is null
            ? new CreateUserInput()
            : new CreateUserInput
            {
                FullName = TempData["NewUserName"] as string ?? "",
                Email = TempData["NewUserEmail"] as string ?? "",
                Phone = TempData["NewUserPhone"] as string ?? "",
                Role = TempData["NewUserRole"] as string ?? "Employee",
            };
        return View(list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoNguoiDung(CreateUserInput input)
    {
        string? error = null;
        if (!Roles.Contains(input.Role))
            error = "Vai trò không hợp lệ.";
        else if (!ModelState.IsValid)
            error = string.Join(
                " ",
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
            );
        else
        {
            var user = new ApplicationUser
            {
                UserName = input.Email.Trim(),
                Email = input.Email.Trim(),
                FullName = input.FullName.Trim(),
                PhoneNumber = input.Phone.Trim(),
                EmailConfirmed = true,
                LockoutEnabled = true,
            };
            var result = await users.CreateAsync(user, input.Password);
            if (result.Succeeded)
            {
                await users.AddToRoleAsync(user, input.Role);
                await ApplyProfilesAsync(user.Id, input.Role, input.Position);
                TempData["Notice"] = $"Đã tạo tài khoản {user.Email} ({input.Role}).";
                return RedirectToAction(nameof(NguoiDung));
            }
            error = string.Join(" ", result.Errors.Select(e => e.Description).Distinct());
        }
        TempData["Error"] = error;
        TempData["NewUserError"] = true;
        TempData["NewUserName"] = input.FullName;
        TempData["NewUserEmail"] = input.Email;
        TempData["NewUserPhone"] = input.Phone;
        TempData["NewUserRole"] = input.Role;
        return RedirectToAction(nameof(NguoiDung));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatVaiTro(string userId, string role)
    {
        if (!Roles.Contains(role))
            return BadRequest();
        var user = await users.FindByIdAsync(userId);
        if (user is null)
            return NotFound();
        if (
            await users.IsInRoleAsync(user, "Admin")
            && userId == users.GetUserId(User)
            && role != "Admin"
        )
        {
            TempData["Error"] = "Không thể tự gỡ quyền quản trị.";
            return RedirectToAction(nameof(NguoiDung));
        }
        var current = await users.GetRolesAsync(user);
        await users.RemoveFromRolesAsync(user, current);
        await users.AddToRoleAsync(user, role);
        await ApplyProfilesAsync(user.Id, role, null);
        await users.UpdateSecurityStampAsync(user);
        TempData["Notice"] = $"Đã đổi vai trò của {user.Email} thành {role}.";
        return RedirectToAction(nameof(NguoiDung));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KhoaTaiKhoan(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
            return NotFound();
        if (userId == users.GetUserId(User))
        {
            TempData["Error"] = "Không thể tự khóa tài khoản của mình.";
            return RedirectToAction(nameof(NguoiDung));
        }
        if (await users.IsLockedOutAsync(user))
        {
            // TrangThaiTK đi cùng việc khóa/mở khóa.
            user.AccountStatus = AccountStatuses.Active;
            await users.SetLockoutEndDateAsync(user, null);
            await users.ResetAccessFailedCountAsync(user);
            TempData["Notice"] = $"Đã mở khóa {user.Email}.";
        }
        else
        {
            user.AccountStatus = AccountStatuses.Locked;
            await users.SetLockoutEnabledAsync(user, true);
            await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            await users.UpdateSecurityStampAsync(user);
            TempData["Notice"] = $"Đã khóa {user.Email}.";
        }
        return RedirectToAction(nameof(NguoiDung));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaNhanVien(string userId, string position, string workStatus)
    {
        var staff = await db.Staff.FindAsync(userId);
        if (staff is null)
            return NotFound();
        if (string.IsNullOrWhiteSpace(position) || !WorkStatuses.Contains(workStatus))
            return BadRequest();
        staff.Position = position.Trim();
        staff.WorkStatus = workStatus;
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã lưu thông tin nhân viên.";
        return RedirectToAction(nameof(NguoiDung));
    }

    public static readonly string[] WorkStatuses = ["Đang làm việc", "Tạm nghỉ", "Đã nghỉ"];

    /// <summary>
    /// Vai trò Customer cần dòng KHACH_HANG; Admin/Employee cần dòng NHAN_VIEN.
    /// Bị đổi khỏi vai trò nhân viên thì ghi TrangThaiLV = Đã nghỉ (giữ lại lịch sử xử lý đơn).
    /// </summary>
    private async Task ApplyProfilesAsync(string userId, string role, string? position)
    {
        if (role == "Customer")
        {
            await HoSoNguoiDung.EnsureCustomerAsync(db, userId);
            if (await db.Staff.FindAsync(userId) is { } staff)
                staff.WorkStatus = "Đã nghỉ";
        }
        else
            await HoSoNguoiDung.EnsureStaffAsync(
                db,
                userId,
                position ?? (role == "Admin" ? "Quản trị viên" : null)
            );
        await db.SaveChangesAsync();
    }

    public async Task<IActionResult> BaoCao(int? year, int? quarter, int? month)
    {
        var selectedYear = Math.Clamp(year ?? DateTime.Today.Year, 2000, 2100);
        if (month is not (>= 1 and <= 12))
            month = null;
        if (quarter is not (>= 1 and <= 4) || month is not null)
            quarter = null;
        var start =
            month is not null ? new DateTime(selectedYear, month.Value, 1)
            : quarter is not null ? new DateTime(selectedYear, (quarter.Value - 1) * 3 + 1, 1)
            : new DateTime(selectedYear, 1, 1);
        var end =
            month is not null ? start.AddMonths(1)
            : quarter is not null ? start.AddMonths(3)
            : start.AddYears(1);
        // CreatedAt lưu theo UTC; kỳ báo cáo tính theo giờ địa phương.
        var startUtc = DateTime.SpecifyKind(start, DateTimeKind.Local).ToUniversalTime();
        var endUtc = DateTime.SpecifyKind(end, DateTimeKind.Local).ToUniversalTime();
        var orders = await db
            .Orders.AsNoTracking()
            .Where(x => x.CreatedAt >= startUtc && x.CreatedAt < endUtc)
            .Include(x => x.Customer)
                .ThenInclude(x => x.User)
            .Include(x => x.Payment)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
        var top = await db
            .OrderItems.AsNoTracking()
            .Where(i =>
                i.Order.CreatedAt >= startUtc
                && i.Order.CreatedAt < endUtc
                && i.Order.Status != "Đã hủy"
            )
            .GroupBy(i => new { i.ProductId, i.ProductName })
            .Select(g => new
            {
                g.Key.ProductId,
                g.Key.ProductName,
                Quantity = g.Sum(i => i.Quantity),
                Revenue = g.Sum(i => i.Quantity * i.UnitPrice),
            })
            .OrderByDescending(x => x.Quantity)
            .ThenByDescending(x => x.Revenue)
            .Take(10)
            .Select(x => new TopProductRow(x.ProductId, x.ProductName, x.Quantity, x.Revenue))
            .ToListAsync();
        var paid = orders
            .Where(x => x.Status != "Đã hủy" && x.Payment?.Status == "Đã thanh toán")
            .ToList();
        return View(
            new ReportViewModel(start, end, orders, paid.Count, paid.Sum(x => x.Total))
            {
                Year = selectedYear,
                Quarter = quarter,
                Month = month,
                TopProducts = top,
                StatusCounts = orders
                    .GroupBy(o => o.Status)
                    .ToDictionary(g => g.Key, g => g.Count()),
            }
        );
    }

    /// <summary>Tách chuỗi chất liệu do quản trị ghi (cách nhau bởi dấu phẩy, chấm phẩy hoặc xuống dòng), bỏ trùng không phân biệt hoa thường.</summary>
    private static List<string> ParseMaterialNames(string? raw) =>
        (raw ?? "")
            .Split(
                [',', ';', '\n'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            )
            .Select(x => System.Text.RegularExpressions.Regex.Replace(x, @"\s+", " "))
            .Where(x => x.Length > 0)
            .DistinctBy(x => x.ToLowerInvariant())
            .ToList();

    /// <summary>Dùng lại chất liệu đã có cùng tên, chưa có thì tạo mới.</summary>
    private async Task<List<Material>> ResolveMaterialsAsync(List<string> names)
    {
        var existing =
            names.Count == 0
                ? []
                : await db.Materials.Where(m => names.Contains(m.Name)).ToListAsync();
        var result = new List<Material>();
        foreach (var name in names)
        {
            var material = existing
                .Concat(db.Materials.Local)
                .FirstOrDefault(m =>
                    string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase)
                );
            if (material is null)
            {
                material = new Material { Name = name };
                db.Materials.Add(material);
            }
            result.Add(material);
        }
        return result;
    }

    private async Task LoadProductOptions(int? productId)
    {
        ViewBag.Categories = await db.Categories.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Materials = await db.Materials.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Purposes = await db.Purposes.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Suppliers = await db.Suppliers.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Images = productId is null
            ? new List<ProductImage>()
            : await db
                .ProductImages.AsNoTracking()
                .Where(x => x.ProductId == productId)
                .OrderByDescending(x => x.IsPrimary)
                .ThenBy(x => x.SortOrder)
                .ToListAsync();
    }

    private void DeleteUploadedFile(string path)
    {
        if (!path.StartsWith("/images/products/", StringComparison.Ordinal))
            return; // ảnh mẫu dùng chung, không xóa
        var full = Path.GetFullPath(
            Path.Combine(
                env.WebRootPath,
                path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)
            )
        );
        var root =
            Path.GetFullPath(Path.Combine(env.WebRootPath, "images", "products"))
            + Path.DirectorySeparatorChar;
        if (
            full.StartsWith(root, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(full)
        )
            System.IO.File.Delete(full);
    }

    private static async Task<bool> IsImageAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            return false;
        var header = new byte[12];
        await using var input = file.OpenReadStream();
        var read = await input.ReadAsync(header);
        return (ext is ".jpg" or ".jpeg")
                && read >= 3
                && header[0] == 0xFF
                && header[1] == 0xD8
                && header[2] == 0xFF
            || ext == ".png"
                && read >= 8
                && header.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
            || ext == ".webp"
                && read >= 12
                && header.Take(4).SequenceEqual("RIFF"u8.ToArray())
                && header.Skip(8).Take(4).SequenceEqual("WEBP"u8.ToArray());
    }
}

public sealed record LookupRow(int Id, string Name, string? Description);

public sealed class SupplierInput
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Note { get; set; }
    public int CountryId { get; set; }
    public int? WardId { get; set; }
}

public sealed record LookupPageModel(string Title, IReadOnlyList<LookupRow> Items);

public sealed record TopProductRow(int ProductId, string Name, int Quantity, decimal Revenue);

public sealed record ReportViewModel(
    DateTime Start,
    DateTime End,
    IReadOnlyList<CustomerOrder> Orders,
    int PaidCount,
    decimal Revenue
)
{
    public int Year { get; init; }
    public int? Quarter { get; init; }
    public int? Month { get; init; }
    public IReadOnlyList<TopProductRow> TopProducts { get; init; } = [];
    public IReadOnlyDictionary<string, int> StatusCounts { get; init; } =
        new Dictionary<string, int>();
}
