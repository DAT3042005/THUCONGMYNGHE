using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Data;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

public sealed class ShopController(ApplicationDbContext db) : Controller
{
    public const int PageSize = 9;
    public static readonly IReadOnlyDictionary<string, string> SortOptions = new Dictionary<string, string>
    {
        ["newest"] = "Mới nhất",
        ["price_asc"] = "Giá tăng dần",
        ["price_desc"] = "Giá giảm dần",
        ["name"] = "Tên A → Z",
        ["rating"] = "Đánh giá cao"
    };

    public async Task<IActionResult> Index(string? q, string? category, string? material, string? purpose, decimal? minPrice, decimal? maxPrice, string? sort, bool inStock = false, int page = 1)
    {
        var query = db.Products.AsNoTracking().Where(p => p.Status == "Active");
        if (!string.IsNullOrWhiteSpace(q)) { var term = q.Trim(); query = query.Where(p => p.Name.Contains(term) || p.Description.Contains(term)); }
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(p => p.Category.Name == category);
        if (!string.IsNullOrWhiteSpace(material)) query = query.Where(p => p.Materials.Any(x => x.Material.Name == material));
        if (!string.IsNullOrWhiteSpace(purpose)) query = query.Where(p => p.Purposes.Any(x => x.Purpose.Name == purpose));
        if (minPrice.HasValue) query = query.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue) query = query.Where(p => p.Price <= maxPrice.Value);
        if (inStock) query = query.Where(p => p.Stock > 0);

        sort = sort is not null && SortOptions.ContainsKey(sort) ? sort : "newest";
        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Name),
            "price_desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
            "name" => query.OrderBy(p => p.Name),
            "rating" => query.OrderByDescending(p => db.Reviews.Where(r => r.ProductId == p.Id).Average(r => (double?)r.Rating) ?? 0).ThenBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var products = await query.Skip((page - 1) * PageSize).Take(PageSize).Include(p => p.Category).Include(p => p.Images).ToListAsync();
        var ratings = await RatingsAsync(products.Select(p => p.Id));

        var model = new ShopIndexViewModel(products, await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(), await db.Materials.AsNoTracking().OrderBy(x => x.Name).ToListAsync(), await db.Purposes.AsNoTracking().OrderBy(x => x.Name).ToListAsync(), q ?? "", category ?? "", material ?? "", purpose ?? "", minPrice, maxPrice)
        {
            Sort = sort, InStock = inStock, Page = page, TotalPages = totalPages, TotalCount = total, Ratings = ratings
        };
        return View(model);
    }

    public async Task<IActionResult> Product(int id)
    {
        var product = await db.Products.AsNoTracking().Where(p => p.Id == id && p.Status == "Active").Include(p => p.Category).Include(p => p.Images).Include(p => p.Materials).ThenInclude(x => x.Material).Include(p => p.Purposes).ThenInclude(x => x.Purpose).FirstOrDefaultAsync();
        if (product is null) return NotFound();
        var related = await db.Products.AsNoTracking().Where(p => p.Status == "Active" && p.CategoryId == product.CategoryId && p.Id != id).OrderByDescending(p => p.Stock > 0).ThenByDescending(p => p.CreatedAt).Take(4).Include(p => p.Images).Include(p => p.Category).ToListAsync();
        var reviews = await db.Reviews.AsNoTracking().Where(r => r.ProductId == id).Include(r => r.User).OrderByDescending(r => r.CreatedAt).ToListAsync();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        // Khách viết đánh giá ở trang đơn hàng đã giao; trang sản phẩm chỉ hiển thị và dẫn tới đơn đó.
        var reviewOrderCode = userId is null ? null : await db.Orders.Where(o => o.CustomerId == userId && o.Status == "Đã giao" && o.Items.Any(i => i.ProductId == id))
            .OrderByDescending(o => o.CreatedAt).Select(o => o.Code).FirstOrDefaultAsync();
        var hasReviewed = userId is not null && reviews.Any(r => r.UserId == userId);
        return View(new ProductDetailViewModel(product, related, reviews, reviewOrderCode, hasReviewed));
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, ReviewInput input, string? returnUrl)
    {
        if (!await db.Products.AnyAsync(p => p.Id == id && p.Status == "Active")) return NotFound();
        var back = returnUrl is not null && Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Product), new { id })!;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!await HasReceivedAsync(userId, id)) { TempData["Error"] = "Bạn chỉ có thể đánh giá sản phẩm đã nhận hàng thành công."; return LocalRedirect(back); }
        if (!ModelState.IsValid) { TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)); return LocalRedirect(back); }
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.ProductId == id && r.UserId == userId);
        var isNew = review is null;
        if (review is null) { review = new ProductReview { ProductId = id, UserId = userId }; db.Reviews.Add(review); }
        review.Rating = input.Rating; review.Comment = input.Comment.Trim(); review.CreatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Notice"] = isNew ? "Cảm ơn bạn đã đánh giá! Đánh giá đã hiện trên trang sản phẩm." : "Đã cập nhật đánh giá của bạn.";
        return LocalRedirect(back);
    }

    private Task<bool> HasReceivedAsync(string userId, int productId) =>
        db.Orders.AnyAsync(o => o.CustomerId == userId && o.Status == "Đã giao" && o.Items.Any(i => i.ProductId == productId));

    private async Task<Dictionary<int, RatingSummary>> RatingsAsync(IEnumerable<int> productIds)
    {
        var ids = productIds.ToArray();
        return await db.Reviews.AsNoTracking().Where(r => ids.Contains(r.ProductId)).GroupBy(r => r.ProductId)
            .Select(g => new { g.Key, Average = g.Average(r => (double)r.Rating), Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => new RatingSummary(x.Average, x.Count));
    }
}

public sealed record RatingSummary(double Average, int Count);
public sealed record ShopIndexViewModel(IReadOnlyList<Product> Products, IReadOnlyList<ProductCategory> Categories, IReadOnlyList<Material> Materials, IReadOnlyList<UsagePurpose> Purposes, string Query, string Category, string Material, string Purpose, decimal? MinPrice, decimal? MaxPrice)
{
    public string Sort { get; init; } = "newest";
    public bool InStock { get; init; }
    public int Page { get; init; } = 1;
    public int TotalPages { get; init; } = 1;
    public int TotalCount { get; init; }
    public IReadOnlyDictionary<int, RatingSummary> Ratings { get; init; } = new Dictionary<int, RatingSummary>();
}
public sealed record ProductDetailViewModel(Product Product, IReadOnlyList<Product> Related, IReadOnlyList<ProductReview> Reviews, string? ReviewOrderCode, bool HasReviewed)
{
    public double? AverageRating => Reviews.Count == 0 ? null : Reviews.Average(r => r.Rating);
}
