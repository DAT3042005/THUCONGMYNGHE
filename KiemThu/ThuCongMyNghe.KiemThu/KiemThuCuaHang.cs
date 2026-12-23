using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ThuCongMyNghe.DuLieu;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

[Collection("app")]
public sealed class KiemThuCuaHang(AppFactory app)
{
    private static int CountCards(string html) => Regex.Matches(html, "<article class=\"product-card\">").Count;
    private static List<decimal> Prices(string html) => Regex.Matches(html, "<div class=\"product-bottom\">\\s*<strong>([\\d.,]+)₫</strong>")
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
    public async Task Seeder_upgrades_database_from_before_erd_keeping_data()
    {
        // Một đơn hàng có sẵn để kiểm tra dữ liệu được giữ lại.
        var customer = app.NewClient();
        var email = await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(await app.ProductIdAsync("Nón lá bài thơ Huế"));
        var orderId = await customer.CheckoutAsync();
        var products = await app.WithDbAsync(db => db.Products.CountAsync());
        var orders = await app.WithDbAsync(db => db.Orders.CountAsync());

        // Đưa database về dạng trước khi sửa theo ERD (giống database thật đang dùng).
        await app.WithDbAsync(db => db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE DANH_GIA (MaDG int IDENTITY PRIMARY KEY, NoiDung nvarchar(100));
            ALTER TABLE NGUOI_DUNG ADD DiaChi nvarchar(255) NULL;
            ALTER TABLE NGUOI_DUNG DROP COLUMN TrangThaiTK;
            ALTER TABLE VAI_TRO DROP COLUMN MoTaVaiTro;
            ALTER TABLE CHAT_LIEU DROP COLUMN MoTaChatLieu;
            ALTER TABLE MUC_DICH DROP COLUMN MoTaMucDich;
            ALTER TABLE DON_HANG ADD MaTraCuu nvarchar(32) NULL;
            EXEC (N'CREATE UNIQUE INDEX IX_Orders_Code ON DON_HANG (MaTraCuu) WHERE MaTraCuu IS NOT NULL');
            ALTER TABLE DON_HANG DROP CONSTRAINT FK_DON_HANG_KHACH_HANG_MaND;
            ALTER TABLE DON_HANG ADD CONSTRAINT FK_Orders_AspNetUsers_CustomerId FOREIGN KEY (MaND) REFERENCES NGUOI_DUNG (MaND);
            ALTER TABLE DON_HANG DROP CONSTRAINT FK_DON_HANG_NHAN_VIEN_MaNV;
            DROP INDEX IX_DON_HANG_MaNV ON DON_HANG;
            ALTER TABLE DON_HANG DROP COLUMN MaNV;
            ALTER TABLE THANH_TOAN ADD PhuongThucTT nvarchar(30) NULL;
            EXEC (N'UPDATE THANH_TOAN SET PhuongThucTT = CASE MaPT WHEN 2 THEN N''BankTransfer'' ELSE N''COD'' END');
            ALTER TABLE THANH_TOAN DROP CONSTRAINT FK_THANH_TOAN_PHUONG_THUC_TT_MaPT;
            DROP INDEX IX_THANH_TOAN_MaPT ON THANH_TOAN;
            ALTER TABLE THANH_TOAN DROP COLUMN MaPT;
            ALTER TABLE GIAO_HANG DROP CONSTRAINT FK_GIAO_HANG_PHUONG_XA_MaPhuong;
            DROP INDEX IX_GIAO_HANG_MaPhuong ON GIAO_HANG;
            ALTER TABLE GIAO_HANG DROP COLUMN MaPhuong;
            ALTER TABLE NHA_CUNG_CAP DROP CONSTRAINT FK_NHA_CUNG_CAP_QUOC_GIA_MaQG, FK_NHA_CUNG_CAP_PHUONG_XA_MaPhuong;
            DROP INDEX IX_NHA_CUNG_CAP_MaQG ON NHA_CUNG_CAP;
            DROP INDEX IX_NHA_CUNG_CAP_MaPhuong ON NHA_CUNG_CAP;
            ALTER TABLE NHA_CUNG_CAP DROP COLUMN MaQG, MaPhuong, GhiChuNCC;
            DROP TABLE NHAN_VIEN, KHACH_HANG, PHUONG_XA, TINH_THANH, QUOC_GIA, PHUONG_THUC_TT;
            """));

        await KhoiTaoDuLieu.InitializeAsync(app.Services, app.Services.GetRequiredService<IConfiguration>());
        await KhoiTaoDuLieu.InitializeAsync(app.Services, app.Services.GetRequiredService<IConfiguration>()); // chạy lại không sao

        int Count(string sql) => app.WithDbAsync(db => db.Database.SqlQueryRaw<int>(sql).SingleAsync()).GetAwaiter().GetResult();
        Assert.Equal(0, Count("SELECT COUNT(*) AS Value FROM sys.tables WHERE name = 'DANH_GIA'"));
        Assert.Equal(0, Count("SELECT COUNT(*) AS Value FROM sys.columns WHERE name IN ('MaTraCuu', 'DiaChi', 'PhuongThucTT')"));
        Assert.Equal(products, await app.WithDbAsync(db => db.Products.CountAsync()));
        Assert.Equal(orders, await app.WithDbAsync(db => db.Orders.CountAsync()));
        Assert.Equal(34, await app.WithDbAsync(db => db.Provinces.CountAsync()));
        Assert.True(await app.WithDbAsync(db => db.Wards.CountAsync()) >= 34);
        // Đơn cũ vẫn mở được, thanh toán vẫn là COD; người đặt có dòng KHACH_HANG, quản trị có dòng NHAN_VIEN.
        var order = await app.WithDbAsync(db => db.Orders.Include(o => o.Customer).ThenInclude(c => c.User).Include(o => o.Payment).SingleAsync(o => o.Id == orderId));
        Assert.Equal(email, order.Customer.User.Email);
        Assert.Equal(ThuCongMyNghe.Models.PaymentMethod.Cod, order.Payment!.PaymentMethodId);
        Assert.True(await app.WithDbAsync(db => db.Staff.AnyAsync(s => s.User.Email == AppFactory.AdminEmail)));
        Assert.Equal("Quản trị hệ thống", await app.WithDbAsync(db => db.Roles.Where(r => r.Name == "Admin").Select(r => r.Description).SingleAsync()));
        Assert.True(await app.WithDbAsync(db => db.Suppliers.AllAsync(s => s.Country.IsoCode == "VN")));
        Assert.Contains("Nón lá bài thơ Huế", await customer.GetStringAsync($"/GioHang/ChiTietDonHang/{orderId}"));
    }

    [Fact]
    public async Task Seeder_renames_legacy_english_schema_to_vietnamese_keeping_data()
    {
        var products = await app.WithDbAsync(db => db.Products.CountAsync());
        var users = await app.WithDbAsync(db => db.Users.CountAsync());
        // Mô phỏng database tạo từ phiên bản trước: bảng/cột/khóa chính mang tên tiếng Anh.
        var revert = new System.Text.StringBuilder();
        foreach (var map in LuocDoTiengViet.Tables)
        {
            foreach (var (oldColumn, column) in map.Columns) revert.Append($"EXEC sp_rename N'[dbo].[{map.Table}].[{column}]', N'{oldColumn}', N'COLUMN';\n");
            revert.Append($"EXEC sp_rename N'[dbo].[PK_{map.Table}]', N'PK_{map.OldTable}', N'OBJECT';\n");
            revert.Append($"EXEC sp_rename N'[dbo].[{map.Table}]', N'{map.OldTable}';\n");
        }
        await app.WithDbAsync(db => db.Database.ExecuteSqlRawAsync(revert.ToString()));
        Assert.Equal(1, await app.WithDbAsync(db => db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.tables WHERE name = 'Products'").SingleAsync()));

        await KhoiTaoDuLieu.InitializeAsync(app.Services, app.Services.GetRequiredService<IConfiguration>());

        var tables = await app.WithDbAsync(db => db.Database.SqlQueryRaw<string>("SELECT name AS Value FROM sys.tables").ToListAsync());
        Assert.All(LuocDoTiengViet.Tables, map => { Assert.Contains(map.Table, tables); Assert.DoesNotContain(map.OldTable, tables); });
        Assert.Equal(products, await app.WithDbAsync(db => db.Products.CountAsync()));
        Assert.Equal(users, await app.WithDbAsync(db => db.Users.CountAsync()));
        var active = await app.WithDbAsync(db => db.Products.CountAsync(p => p.Status == "Active"));
        Assert.Contains($"{active} sản phẩm", await app.NewClient().GetStringAsync("/"));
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
        var html = await app.NewClient().GetStringAsync($"/CuaHang/SanPham/{id}");
        Assert.Contains("Dung tích 600 ml", html);
        Assert.Contains("Có thể bạn", html);
        Assert.Contains("Bộ bát gốm men hỏa biến", html); // cùng nhóm Gốm sứ
        Assert.DoesNotContain("đánh giá", html, StringComparison.OrdinalIgnoreCase); // ERD không có bảng đánh giá
    }

    [Fact]
    public async Task Missing_product_returns_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await app.NewClient().GetAsync("/CuaHang/SanPham/999999")).StatusCode);
    }
}

[Collection("app")]
public sealed class KiemThuSapXepCuaHang(AppFactory app)
{
    [Theory]
    [InlineData("price_asc")]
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
public sealed class KiemThuAnhSanPham(AppFactory app)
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

        await KhoiTaoDuLieu.InitializeAsync(app.Services, app.Services.GetRequiredService<IConfiguration>());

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
        var html = await app.NewClient().GetStringAsync("/TrangChu/NguonAnh");
        var catalogImages = await app.WithDbAsync(db => db.ProductImages.Where(i => i.Path.StartsWith("/images/catalog/")).Select(i => i.Path).Distinct().ToListAsync());
        Assert.Equal(19, catalogImages.Count);
        foreach (var path in catalogImages) Assert.Contains($"src=\"{path}\"", html);
        Assert.Contains("commons.wikimedia.org", html);
        Assert.Contains("CC BY-SA 4.0", html);
        Assert.DoesNotContain("Website đồ án", await app.NewClient().GetStringAsync("/")); // chân trang chỉ còn bản quyền
    }
}
