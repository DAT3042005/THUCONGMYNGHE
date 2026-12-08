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
    public async Task<IActionResult> Index()
    {
        ViewBag.Products = await db.Products.CountAsync(); ViewBag.Orders = await db.Orders.CountAsync();
        ViewBag.Pending = await db.Orders.CountAsync(x => x.Status == "Chờ xác nhận");
        ViewBag.Revenue = await db.Orders.Where(x => x.Payment != null && x.Payment.Status == "Đã thanh toán").SumAsync(x => (decimal?)x.Total) ?? 0;
        ViewBag.LowStock = await db.Products.CountAsync(x => x.Stock < 5 && x.Status == "Active");
        return View(await db.Orders.Include(x => x.Customer).OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync());
    }

    public async Task<IActionResult> Products(string? q)
    {
        var query = db.Products.Include(x => x.Category).Include(x => x.Images).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Name.Contains(q));
        ViewBag.Query = q; return View(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
    }
    public async Task<IActionResult> Product(int? id)
    {
        ViewBag.Categories = await db.Categories.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Materials = await db.Materials.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Purposes = await db.Purposes.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Suppliers = await db.Suppliers.OrderBy(x => x.Name).ToListAsync();
        if (id is null) return View(new ProductInput());
        var p = await db.Products.Include(x => x.Materials).Include(x => x.Purposes).Include(x => x.Suppliers).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        return View(new ProductInput { Id = p.Id, Name = p.Name, CategoryId = p.CategoryId, Price = p.Price, Stock = p.Stock, Description = p.Description, Size = p.Size, Weight = p.Weight, Origin = p.Origin, MaterialIds = p.Materials.Select(x => x.MaterialId).ToArray(), PurposeIds = p.Purposes.Select(x => x.PurposeId).ToArray(), SupplierIds = p.Suppliers.Select(x => x.SupplierId).ToArray() });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProduct(ProductInput input)
    {
        await LoadProductOptions();
        if (!await db.Categories.AnyAsync(x => x.Id == input.CategoryId)) ModelState.AddModelError(nameof(input.CategoryId), "Vui lòng chọn danh mục.");
        var uploads=input.ImageFiles.Where(x=>x.Length>0).ToList();
        if(uploads.Any(x=>x.Length>5*1024*1024))ModelState.AddModelError(nameof(input.ImageFiles),"Mỗi ảnh không được vượt quá 5 MB.");
        foreach(var file in uploads)if(!await IsImageAsync(file))ModelState.AddModelError(nameof(input.ImageFiles),"Chỉ nhận ảnh JPG, PNG hoặc WEBP hợp lệ.");
        var uploadedPaths=new List<string>();
        if(ModelState.IsValid)
        {
            var folder=Path.Combine(env.WebRootPath,"images","products");Directory.CreateDirectory(folder);
            foreach(var file in uploads)
            {
                var ext=Path.GetExtension(file.FileName).ToLowerInvariant();var name=$"{Guid.NewGuid():N}{ext}";
                await using var stream=System.IO.File.Create(Path.Combine(folder,name));await file.CopyToAsync(stream);uploadedPaths.Add("/images/products/"+name);
            }
        }
        if (!ModelState.IsValid) return View("Product", input);
        Product p;
        if (input.Id == 0) { p = new Product(); db.Products.Add(p); }
        else { p = await db.Products.Include(x => x.Materials).Include(x => x.Purposes).Include(x => x.Suppliers).Include(x => x.Images).FirstOrDefaultAsync(x => x.Id == input.Id) ?? throw new InvalidOperationException("Không tìm thấy sản phẩm."); }
        p.Name = input.Name.Trim(); p.Description = input.Description.Trim(); p.CategoryId = input.CategoryId; p.Price = input.Price; p.Stock = input.Stock; p.Size = input.Size; p.Weight = input.Weight; p.Origin = input.Origin; p.Status = "Active";
        p.Materials.Clear(); foreach (var id in input.MaterialIds.Distinct()) if (await db.Materials.AnyAsync(x => x.Id == id)) p.Materials.Add(new ProductMaterial { Product = p, MaterialId = id });
        p.Purposes.Clear(); foreach (var id in input.PurposeIds.Distinct()) if (await db.Purposes.AnyAsync(x => x.Id == id)) p.Purposes.Add(new ProductPurpose { Product = p, PurposeId = id });
        p.Suppliers.Clear(); foreach (var id in input.SupplierIds.Distinct()) if (await db.Suppliers.AnyAsync(x => x.Id == id)) p.Suppliers.Add(new ProductSupplier { Product = p, SupplierId = id });
        if (uploadedPaths.Count>0) { foreach (var old in p.Images) old.IsPrimary = false; foreach(var (path,index) in uploadedPaths.Select((path,index)=>(path,index)))p.Images.Add(new ProductImage { Product=p, Path=path, IsPrimary=index==0, SortOrder=p.Images.Count }); }
        await db.SaveChangesAsync(); TempData["Notice"] = "Đã lưu sản phẩm."; return RedirectToAction(nameof(Products));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var p = await db.Products.FindAsync(id); if (p is null) return NotFound();
        if (await db.OrderItems.AnyAsync(x => x.ProductId == id)) p.Status = "Hidden";
        else db.Products.Remove(p);
        await db.SaveChangesAsync(); TempData["Notice"] = "Đã xóa/ẩn sản phẩm."; return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> Categories() => View(await db.Categories.OrderBy(x => x.Name).ToListAsync());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(string name, string? description) { if (!string.IsNullOrWhiteSpace(name)) { db.Categories.Add(new ProductCategory { Name = name.Trim(), Description = description?.Trim() }); await db.SaveChangesAsync(); } return RedirectToAction(nameof(Categories)); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(int id,string name,string? description) { var x=await db.Categories.FindAsync(id);if(x is null)return NotFound();if(string.IsNullOrWhiteSpace(name))return BadRequest();x.Name=name.Trim();x.Description=description?.Trim();await db.SaveChangesAsync();return RedirectToAction(nameof(Categories)); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id) { var x = await db.Categories.FindAsync(id); if (x is not null && !await db.Products.AnyAsync(p => p.CategoryId == id)) { db.Categories.Remove(x); await db.SaveChangesAsync(); } else TempData["Error"] = "Danh mục đang có sản phẩm nên chưa thể xóa."; return RedirectToAction(nameof(Categories)); }

    public async Task<IActionResult> Materials() => View(new LookupPageModel("Chất liệu", await db.Materials.OrderBy(x => x.Name).Select(x => new LookupRow(x.Id,x.Name)).ToListAsync()));
    public async Task<IActionResult> Purposes() => View(new LookupPageModel("Mục đích sử dụng", await db.Purposes.OrderBy(x => x.Name).Select(x => new LookupRow(x.Id,x.Name)).ToListAsync()));
    public async Task<IActionResult> Suppliers() => View(await db.Suppliers.OrderBy(x => x.Name).ToListAsync());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLookup(string type, string name)
    {
        if (!string.IsNullOrWhiteSpace(name)) { if (type == "material") db.Materials.Add(new Material { Name = name.Trim() }); else if (type == "purpose") db.Purposes.Add(new UsagePurpose { Name = name.Trim() }); await db.SaveChangesAsync(); }
        return RedirectToAction(type == "material" ? nameof(Materials) : nameof(Purposes));
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> EditLookup(string type,int id,string name)
    {
        if(string.IsNullOrWhiteSpace(name))return BadRequest();
        if(type=="material"){var x=await db.Materials.FindAsync(id);if(x is null)return NotFound();x.Name=name.Trim();}
        else if(type=="purpose"){var x=await db.Purposes.FindAsync(id);if(x is null)return NotFound();x.Name=name.Trim();}
        else return BadRequest();
        await db.SaveChangesAsync();return RedirectToAction(type=="material"?nameof(Materials):nameof(Purposes));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLookup(string type, int id)
    {
        if (type == "material") { var x=await db.Materials.Include(x=>x.Products).FirstOrDefaultAsync(x=>x.Id==id);if(x is not null && x.Products.Count==0)db.Remove(x); }
        if (type == "purpose") { var x=await db.Purposes.Include(x=>x.Products).FirstOrDefaultAsync(x=>x.Id==id);if(x is not null && x.Products.Count==0)db.Remove(x); }
        await db.SaveChangesAsync(); return RedirectToAction(type == "material" ? nameof(Materials) : nameof(Purposes));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSupplier(string name, string? email, string? phone, string? address) { if (!string.IsNullOrWhiteSpace(name)) { db.Suppliers.Add(new Supplier { Name=name.Trim(),Email=email,Phone=phone,Address=address }); await db.SaveChangesAsync(); } return RedirectToAction(nameof(Suppliers)); }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSupplier(int id,string name,string? email,string? phone,string? address){var x=await db.Suppliers.FindAsync(id);if(x is null)return NotFound();if(string.IsNullOrWhiteSpace(name))return BadRequest();x.Name=name.Trim();x.Email=email;x.Phone=phone;x.Address=address;await db.SaveChangesAsync();return RedirectToAction(nameof(Suppliers));}
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSupplier(int id) { var x=await db.Suppliers.Include(x=>x.Products).FirstOrDefaultAsync(x=>x.Id==id);if(x is not null && x.Products.Count==0)db.Remove(x);else TempData["Error"]="Nhà cung cấp đang liên kết sản phẩm.";await db.SaveChangesAsync();return RedirectToAction(nameof(Suppliers)); }

    public async Task<IActionResult> Users() { ViewBag.Roles = await roles.Roles.Select(x=>x.Name!).ToListAsync(); var map=new Dictionary<string,string>();foreach(var user in await users.Users.ToListAsync())map[user.Id]=string.Join(", ",await users.GetRolesAsync(user));ViewBag.UserRoles=map;return View(await users.Users.OrderBy(x=>x.FullName).ToListAsync()); }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRole(string userId, string role)
    {
        if (role is not ("Admin" or "Employee" or "Customer")) return BadRequest();
        var user=await users.FindByIdAsync(userId);if(user is null)return NotFound();
        if (await users.IsInRoleAsync(user,"Admin") && userId==users.GetUserId(User) && role!="Admin") { TempData["Error"]="Không thể tự gỡ quyền quản trị.";return RedirectToAction(nameof(Users)); }
        var current=await users.GetRolesAsync(user);await users.RemoveFromRolesAsync(user,current);await users.AddToRoleAsync(user,role);return RedirectToAction(nameof(Users));
    }
    public async Task<IActionResult> Reports(int? year, int? quarter, int? month)
    {
        var selectedYear = year ?? DateTime.Today.Year; var start = month is >= 1 and <= 12 ? new DateTime(selectedYear, month.Value, 1) : quarter is >= 1 and <= 4 ? new DateTime(selectedYear, (quarter.Value-1)*3+1, 1) : new DateTime(selectedYear,1,1); var end = month is >= 1 and <= 12 ? start.AddMonths(1) : quarter is >= 1 and <= 4 ? start.AddMonths(3) : start.AddYears(1);
        var orders=await db.Orders.AsNoTracking().Where(x=>x.CreatedAt>=start && x.CreatedAt<end).Include(x=>x.Customer).Include(x=>x.Payment).OrderByDescending(x=>x.CreatedAt).ToListAsync();
        return View(new ReportViewModel(start,end,orders,orders.Count(x=>x.Payment?.Status=="Đã thanh toán"),orders.Where(x=>x.Payment?.Status=="Đã thanh toán").Sum(x=>x.Total)));
    }
    private async Task LoadProductOptions() { ViewBag.Categories=await db.Categories.OrderBy(x=>x.Name).ToListAsync();ViewBag.Materials=await db.Materials.OrderBy(x=>x.Name).ToListAsync();ViewBag.Purposes=await db.Purposes.OrderBy(x=>x.Name).ToListAsync();ViewBag.Suppliers=await db.Suppliers.OrderBy(x=>x.Name).ToListAsync(); }
    private static async Task<bool> IsImageAsync(IFormFile file)
    {
        var ext=Path.GetExtension(file.FileName).ToLowerInvariant();if(ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))return false;
        var header=new byte[12];await using var input=file.OpenReadStream();var read=await input.ReadAsync(header);
        return (ext is ".jpg" or ".jpeg") && read>=3 && header[0]==0xFF && header[1]==0xD8 && header[2]==0xFF || ext==".png" && read>=8 && header.Take(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}) || ext==".webp" && read>=12 && header.Take(4).SequenceEqual("RIFF"u8.ToArray()) && header.Skip(8).Take(4).SequenceEqual("WEBP"u8.ToArray());
    }
}
public sealed record LookupRow(int Id,string Name);
public sealed record LookupPageModel(string Title,IReadOnlyList<LookupRow> Items);
public sealed record ReportViewModel(DateTime Start,DateTime End,IReadOnlyList<CustomerOrder> Orders,int PaidCount,decimal Revenue);
