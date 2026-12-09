using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ThuCongMyNghe.Data;
using Xunit;

namespace ThuCongMyNghe.Tests;

[Collection("app")]
public sealed class ShopTests(AppFactory app)
{
    private static int CountCards(string html) => Regex.Matches(html, "<article class=\"product-card\">").Count;
    private static List<decimal> Prices(string html) => Regex.Matches(html, "<div class=\"product-bottom\"><strong>([\\d.,]+)₫</strong>")
        .Select(m => decimal.Parse(m.Groups[1].Value.Replace(",", "").Replace(".", ""), CultureInfo.InvariantCulture)).ToList();

    [Fact]
    public async Task Seeder_adds_extended_catalog_with_images_that_exist()
    {
        var products = await app.WithDbAsync(db => db.Products.Include(p => p.Images).Include(p => p.Category).ToListAsync());
        Assert.True(products.Count >= 25, $"Mong đợi ít nhất 25 sản phẩm mẫu, có {products.Count}");
        Assert.Contains(products, p => p.Category.Name == "Sơn mài");
        Assert.Contains(products, p => p.Category.Name == "Nón lá & cói");
        var client = app.NewClient();
        foreach (var path in products.SelectMany(p => p.Images).Select(i => i.Path).Where(p => p.StartsWith("/images/")).Distinct())
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Seeder_is_idempotent_and_recreates_missing_review_table()
    {
        var before = await app.WithDbAsync(db => db.Products.CountAsync());
        // Mô phỏng database cũ chưa có bảng đánh giá.
        await app.WithDbAsync(db => db.Database.ExecuteSqlRawAsync("DROP TABLE ProductReviews"));
        await DatabaseSeeder.InitializeAsync(app.Services, app.Services.GetRequiredService<IConfiguration>());
        await DatabaseSeeder.InitializeAsync(app.Services, app.Services.GetRequiredService<IConfiguration>());
        Assert.Equal(before, await app.WithDbAsync(db => db.Products.CountAsync()));
        Assert.Equal(0, await app.WithDbAsync(db => db.Reviews.CountAsync()));
    }

    [Fact]
    public async Task Home_shows_total_and_paginates_nine_per_page()
    {
        var active = await app.WithDbAsync(db => db.Products.CountAsync(p => p.Status == "Active"));
        var client = app.NewClient();
        var first = await client.GetStringAsync("/");
        Assert.Contains($"{active} sản phẩm", first);
        Assert.Equal(9, CountCards(first));
        Assert.Contains("class=\"pagination\"", first);
        var lastPage = (int)Math.Ceiling(active / 9.0);
        var last = await client.GetStringAsync($"/?page={lastPage}");
        Assert.Equal(active - (lastPage - 1) * 9, CountCards(last));
        // Trang vượt quá được đưa về trang cuối thay vì trả trang trống.
        Assert.Equal(CountCards(last), CountCards(await client.GetStringAsync("/?page=999")));
    }

    [Theory]
    [InlineData("price_asc")]
    [InlineData("price_desc")]
    public async Task Sorting_by_price_orders_products(string sort)
    {
        var client = app.NewClient();
        var prices = new List<decimal>();
        for (var page = 1; page <= 3; page++) prices.AddRange(Prices(await client.GetStringAsync($"/?sort={sort}&page={page}")));
        var expected = sort == "price_asc" ? prices.Order().ToList() : prices.OrderDescending().ToList();
        Assert.True(prices.Count >= 9);
        Assert.Equal(expected, prices);
    }

    [Fact]
    public async Task Category_filter_and_in_stock_filter_work()
    {
        var client = app.NewClient();
        var lacquer = await client.GetStringAsync("/?category=" + Uri.EscapeDataString("Sơn mài"));
        Assert.Contains("Hộp sơn mài vẽ vàng", lacquer);
        Assert.Contains("Tranh sơn mài hoa điểu", lacquer);
        Assert.DoesNotContain("Nón lá bài thơ Huế", lacquer);

        var search = await client.GetStringAsync("/?q=" + Uri.EscapeDataString("dáng tỏi"));
        Assert.Contains("Lọ hoa gốm dáng tỏi", search);
        Assert.Contains("Hết hàng", search);
        var inStock = await client.GetStringAsync("/?inStock=true&q=" + Uri.EscapeDataString("dáng tỏi"));
        Assert.DoesNotContain("Lọ hoa gốm dáng tỏi", inStock);
        Assert.Contains("Chưa tìm thấy sản phẩm phù hợp", inStock);
    }

    [Fact]
    public async Task Price_range_filter_limits_results()
    {
        var html = await app.NewClient().GetStringAsync("/?minPrice=1000000&maxPrice=2000000");
        var prices = Prices(html);
        Assert.NotEmpty(prices);
        Assert.All(prices, p => Assert.InRange(p, 1_000_000m, 2_000_000m));
    }

    [Fact]
    public async Task Product_detail_shows_specs_and_related_products()
    {
        var id = await app.ProductIdAsync("Ấm trà gốm men rạn");
        var html = await app.NewClient().GetStringAsync($"/Shop/Product/{id}");
        Assert.Contains("Dung tích 600 ml", html);
        Assert.Contains("Có thể bạn", html);
        Assert.Contains("Bộ bát gốm men hỏa biến", html); // cùng nhóm Gốm sứ
        Assert.Contains("Đăng nhập</a> để đánh giá", html);
    }

    [Fact]
    public async Task Missing_product_returns_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await app.NewClient().GetAsync("/Shop/Product/999999")).StatusCode);
    }
}

[Collection("app")]
public sealed class ShopSortingTests(AppFactory app)
{
    [Theory]
    [InlineData("rating")]
    [InlineData("name")]
    [InlineData("newest")]
    [InlineData("khong-hop-le")]
    public async Task Every_sort_option_renders(string sort)
    {
        var response = await app.NewClient().GetAsync($"/?sort={sort}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("product-card", await response.Content.ReadAsStringAsync());
    }
}

[Collection("app")]
public sealed class CatalogImageTests(AppFactory app)
{
    [Fact]
    public async Task Database_from_previous_version_is_updated_to_photos_without_duplicates()
    {
        // Giả lập sản phẩm mẫu của phiên bản trước: tên cũ + ảnh SVG.
        var hatId = await app.ProductIdAsync("Nón lá bài thơ Huế");
        var lacquer = await app.ProductIdAsync("Tranh sơn mài hoa điểu");
        await app.WithDbAsync(async db =>
        {
            await db.ProductImages.Where(i => i.ProductId == hatId).ExecuteUpdateAsync(s => s.SetProperty(i => i.Path, "/images/catalog/non-la.svg"));
            await db.ProductImages.Where(i => i.ProductId == lacquer).ExecuteUpdateAsync(s => s.SetProperty(i => i.Path, "/images/catalog/tranh-son-mai.svg"));
            await db.Products.Where(p => p.Id == lacquer).ExecuteUpdateAsync(s => s.SetProperty(p => p.Name, "Tranh sơn mài phố cổ").SetProperty(p => p.Description, "mô tả cũ"));
        });
        var count = await app.WithDbAsync(db => db.Products.CountAsync());

        await DatabaseSeeder.InitializeAsync(app.Services, app.Services.GetRequiredService<IConfiguration>());

        Assert.Equal(count, await app.WithDbAsync(db => db.Products.CountAsync()));
        var painting = await app.WithDbAsync(db => db.Products.Include(p => p.Images).Include(p => p.Materials).ThenInclude(x => x.Material).SingleAsync(p => p.Id == lacquer));
        Assert.Equal("Tranh sơn mài hoa điểu", painting.Name);
        Assert.NotEqual("mô tả cũ", painting.Description);
        Assert.Equal("/images/catalog/tranh-son-mai.jpg", Assert.Single(painting.Images).Path);
        Assert.Equal("Sơn ta, khảm", Assert.Single(painting.Materials).Material.Name);
        Assert.Equal("/images/catalog/non-la.jpg", await app.WithDbAsync(db => db.ProductImages.Where(i => i.ProductId == hatId).Select(i => i.Path).SingleAsync()));
        Assert.False(await app.WithDbAsync(db => db.ProductImages.AnyAsync(i => i.Path.EndsWith(".svg"))));
    }

    [Fact]
    public async Task Credits_page_lists_every_catalog_photo_with_license()
    {
        var html = await app.NewClient().GetStringAsync("/Home/Credits");
        var catalogImages = await app.WithDbAsync(db => db.ProductImages.Where(i => i.Path.StartsWith("/images/catalog/")).Select(i => i.Path).Distinct().ToListAsync());
        Assert.Equal(19, catalogImages.Count);
        foreach (var path in catalogImages) Assert.Contains($"src=\"{path}\"", html);
        Assert.Contains("commons.wikimedia.org", html);
        Assert.Contains("CC BY-SA 4.0", html);
        Assert.DoesNotContain("Website đồ án", await app.NewClient().GetStringAsync("/")); // chân trang chỉ còn bản quyền
    }
}
