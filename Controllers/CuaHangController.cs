using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.DuLieu;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

public sealed class CuaHangController(ApplicationDbContext db) : Controller
{
    public const int PageSize = 9;
    public static readonly IReadOnlyDictionary<string, string> SortOptions = new Dictionary<
        string,
        string
    >
    {
        ["newest"] = "Mới nhất",
        ["price_asc"] = "Giá tăng dần",
        ["price_desc"] = "Giá giảm dần",
        ["name"] = "Tên A → Z",
    };

    public async Task<IActionResult> Index(
        string? q,
        string? category,
        string? material,
        string? purpose,
        decimal? minPrice,
        decimal? maxPrice,
        string? sort,
        bool inStock = false,
        int page = 1
    )
    {
        var query = db.Products.AsNoTracking().Where(p => p.Status == "Active");
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(p => p.Name.Contains(term) || p.Description.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category.Name == category);
        if (!string.IsNullOrWhiteSpace(material))
            query = query.Where(p => p.Materials.Any(x => x.Material.Name == material));
        if (!string.IsNullOrWhiteSpace(purpose))
            query = query.Where(p => p.Purposes.Any(x => x.Purpose.Name == purpose));
        if (minPrice.HasValue)
            query = query.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue)
            query = query.Where(p => p.Price <= maxPrice.Value);
        if (inStock)
            query = query.Where(p => p.Stock > 0);

        sort = sort is not null && SortOptions.ContainsKey(sort) ? sort : "newest";
        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Name),
            "price_desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var products = await query
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Include(p => p.Category)
            .Include(p => p.Images)
            .ToListAsync();

        var model = new ShopIndexViewModel(
            products,
            await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(),
            await db.Materials.AsNoTracking().OrderBy(x => x.Name).ToListAsync(),
            await db.Purposes.AsNoTracking().OrderBy(x => x.Name).ToListAsync(),
            q ?? "",
            category ?? "",
            material ?? "",
            purpose ?? "",
            minPrice,
            maxPrice
        )
        {
            Sort = sort,
            InStock = inStock,
            Page = page,
            TotalPages = totalPages,
            TotalCount = total,
        };
        return View(model);
    }

    public async Task<IActionResult> SanPham(int id)
    {
        var product = await db
            .Products.AsNoTracking()
            .Where(p => p.Id == id && p.Status == "Active")
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.Materials)
                .ThenInclude(x => x.Material)
            .Include(p => p.Purposes)
                .ThenInclude(x => x.Purpose)
            .FirstOrDefaultAsync();
        if (product is null)
            return NotFound();
        var related = await db
            .Products.AsNoTracking()
            .Where(p => p.Status == "Active" && p.CategoryId == product.CategoryId && p.Id != id)
            .OrderByDescending(p => p.Stock > 0)
            .ThenByDescending(p => p.CreatedAt)
            .Take(4)
            .Include(p => p.Images)
            .Include(p => p.Category)
            .ToListAsync();
        return View(new ProductDetailViewModel(product, related));
    }
}

public sealed record ShopIndexViewModel(
    IReadOnlyList<Product> Products,
    IReadOnlyList<ProductCategory> Categories,
    IReadOnlyList<Material> Materials,
    IReadOnlyList<UsagePurpose> Purposes,
    string Query,
    string Category,
    string Material,
    string Purpose,
    decimal? MinPrice,
    decimal? MaxPrice
)
{
    public string Sort { get; init; } = "newest";
    public bool InStock { get; init; }
    public int Page { get; init; } = 1;
    public int TotalPages { get; init; } = 1;
    public int TotalCount { get; init; }
}

public sealed record ProductDetailViewModel(Product Product, IReadOnlyList<Product> Related);
