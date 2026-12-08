using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Data;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

public sealed class ShopController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, string? category, string? material, string? purpose, decimal? minPrice, decimal? maxPrice)
    {
        var query = db.Products.AsNoTracking().Where(p => p.Status == "Active").Include(p => p.Category).Include(p => p.Images).Include(p => p.Materials).ThenInclude(x => x.Material).Include(p => p.Purposes).ThenInclude(x => x.Purpose).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(p => p.Name.Contains(q) || p.Description.Contains(q));
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(p => p.Category.Name == category);
        if (!string.IsNullOrWhiteSpace(material)) query = query.Where(p => p.Materials.Any(x => x.Material.Name == material));
        if (!string.IsNullOrWhiteSpace(purpose)) query = query.Where(p => p.Purposes.Any(x => x.Purpose.Name == purpose));
        if (minPrice.HasValue) query = query.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue) query = query.Where(p => p.Price <= maxPrice.Value);
        var model = new ShopIndexViewModel(await query.OrderBy(p => p.Name).ToListAsync(), await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(), await db.Materials.AsNoTracking().OrderBy(x => x.Name).ToListAsync(), await db.Purposes.AsNoTracking().OrderBy(x => x.Name).ToListAsync(), q ?? "", category ?? "", material ?? "", purpose ?? "", minPrice, maxPrice);
        return View(model);
    }
    public async Task<IActionResult> Product(int id)
    {
        var product = await db.Products.AsNoTracking().Where(p => p.Id == id && p.Status == "Active").Include(p => p.Category).Include(p => p.Images).Include(p => p.Materials).ThenInclude(x => x.Material).Include(p => p.Purposes).ThenInclude(x => x.Purpose).FirstOrDefaultAsync();
        return product is null ? NotFound() : View(product);
    }
}
public sealed record ShopIndexViewModel(IReadOnlyList<Product> Products, IReadOnlyList<ProductCategory> Categories, IReadOnlyList<Material> Materials, IReadOnlyList<UsagePurpose> Purposes, string Query, string Category, string Material, string Purpose, decimal? MinPrice, decimal? MaxPrice);
