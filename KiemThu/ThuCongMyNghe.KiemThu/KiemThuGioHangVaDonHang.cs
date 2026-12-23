using System.Net;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

[Collection("app")]
public sealed class KiemThuGioHangVaDonHang(AppFactory app)
{
    [Fact]
    public async Task Cart_add_update_remove_and_clear()
    {
        var client = app.NewClient();
        var hat = await app.ProductIdAsync("Nón lá bài thơ Huế");
        var tray = await app.ProductIdAsync("Khay mây đan tròn hoa văn");
        await client.AddToCartAsync(hat, 2);
        await client.AddToCartAsync(tray);
        var cart = await client.GetStringAsync("/GioHang");
        Assert.Contains("Nón lá bài thơ Huế", cart);
        Assert.Contains($"name=\"qty[{hat}]\" value=\"2\"", cart);
        Assert.Contains("Khay mây đan tròn hoa văn", cart);

        await client.PostFormAsync("/GioHang", "/GioHang/CapNhat", new[] { new KeyValuePair<string, string>($"qty[{hat}]", "3"), new($"qty[{tray}]", "1") });
        Assert.Contains($"name=\"qty[{hat}]\" value=\"3\"", await client.GetStringAsync("/GioHang"));

        await client.PostFormAsync("/GioHang", $"/GioHang/Xoa/{tray}");
        cart = await client.GetStringAsync("/GioHang");
        Assert.DoesNotContain("Khay mây đan tròn hoa văn", cart);
        Assert.Contains("Nón lá bài thơ Huế", cart);

        await client.PostFormAsync("/GioHang", "/GioHang/XoaHet");
        Assert.Contains("Chiếc giỏ đang đợi món đồ đầu tiên", await client.GetStringAsync("/GioHang"));
    }

    [Fact]
    public async Task Out_of_stock_product_cannot_be_added()
    {
        var client = app.NewClient();
        var vase = await app.ProductIdAsync("Lọ hoa gốm dáng tỏi");
        var response = await client.PostFormAsync("/", "/GioHang/Them", new { id = vase, qty = 1 });
        var page = await client.FollowAsync(response);
        Assert.Contains("không còn hàng", page);
        Assert.DoesNotContain("Lọ hoa gốm dáng tỏi", page);
    }

    [Fact]
    public async Task Quantity_is_capped_by_stock()
    {
        var client = app.NewClient();
        var painting = await app.ProductIdAsync("Tranh sơn mài hoa điểu");
        var stock = await app.StockAsync(painting);
        await client.AddToCartAsync(painting, 20);
        Assert.Contains($"name=\"qty[{painting}]\" value=\"{Math.Min(stock, 20)}\"", await client.GetStringAsync("/GioHang"));
    }

    [Fact]
    public async Task Checkout_requires_login()
    {
        var response = await app.NewClient().GetAsync("/GioHang/DatHang");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/TaiKhoan/DangNhap", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Small_order_pays_shipping_fee_and_decrements_stock()
    {
        var client = app.NewClient();
        await client.RegisterCustomerAsync();
        var hanky = await app.ProductIdAsync("Khăn tay thêu viền ren");
        var stockBefore = await app.StockAsync(hanky);
        await client.AddToCartAsync(hanky, 2);
        // Định dạng số theo culture của máy (30.000 hoặc 30,000).
        var checkout = (await client.GetStringAsync("/GioHang/DatHang")).Replace(",", ".");
        Assert.Matches(@"Phí giao hàng</span>\s*<b>30\.000₫", checkout);

        var orderId = await client.CheckoutAsync(note: "Gói quà giúp mình");
        var order = await app.WithDbAsync(db => db.Orders.Include(o => o.Shipment).Include(o => o.Payment).Include(o => o.Items).SingleAsync(o => o.Id == orderId));
        Assert.Equal(2 * 120_000m + 30_000m, order.Total);
        Assert.Equal(30_000m, order.Shipment!.Fee);
        Assert.Equal(order.Total, order.Payment!.Amount);
        Assert.Equal("Gói quà giúp mình", order.Note);
        Assert.Equal(stockBefore - 2, await app.StockAsync(hanky));
        Assert.Contains("Chiếc giỏ đang đợi", await client.GetStringAsync("/GioHang")); // giỏ được làm trống
        var details = await client.GetStringAsync("/GioHang/ChiTietDonHang/" + orderId);
        Assert.Contains("Chờ xác nhận", details);
        Assert.Contains("Hủy đơn hàng", details);
    }

    [Fact]
    public async Task Order_from_one_million_ships_free()
    {
        var client = app.NewClient();
        await client.RegisterCustomerAsync();
        var lamp = await app.ProductIdAsync("Chụp đèn tre đan dáng dài"); // 760.000₫
        await client.AddToCartAsync(lamp, 2);
        var orderId = await client.CheckoutAsync();
        var order = await app.WithDbAsync(db => db.Orders.Include(o => o.Shipment).SingleAsync(o => o.Id == orderId));
        Assert.Equal(1_520_000m, order.Total);
        Assert.Equal(0m, order.Shipment!.Fee);
    }

    [Fact]
    public async Task Customer_can_cancel_pending_order_once_and_stock_is_restored()
    {
        var client = app.NewClient();
        await client.RegisterCustomerAsync();
        var box = await app.ProductIdAsync("Hộp tre đan đựng trà");
        var stockBefore = await app.StockAsync(box);
        await client.AddToCartAsync(box, 3);
        var orderId = await client.CheckoutAsync();
        Assert.Equal(stockBefore - 3, await app.StockAsync(box));

        var page = await client.FollowAsync(await client.PostFormAsync($"/GioHang/ChiTietDonHang/{orderId}", $"/GioHang/HuyDon/{orderId}"));
        Assert.Contains("Đã hủy đơn hàng", page);
        Assert.Equal(stockBefore, await app.StockAsync(box));
        var order = await app.WithDbAsync(db => db.Orders.Include(o => o.Payment).Include(o => o.Shipment).SingleAsync(o => o.Id == orderId));
        Assert.Equal("Đã hủy", order.Status);
        Assert.Equal("Đã hủy", order.Shipment!.Status);
        Assert.Equal("Đã hủy", order.Payment!.Status);

        // Hủy lần nữa không được hoàn kho lần hai.
        await client.PostFormAsync($"/GioHang/ChiTietDonHang/{orderId}", $"/GioHang/HuyDon/{orderId}");
        Assert.Equal(stockBefore, await app.StockAsync(box));
    }

    [Fact]
    public async Task Customer_cannot_cancel_after_processing_or_cancel_someone_elses_order()
    {
        var owner = app.NewClient();
        await owner.RegisterCustomerAsync();
        await owner.AddToCartAsync(await app.ProductIdAsync("Túi cói đan tay quai vải"));
        var orderId = await owner.CheckoutAsync();

        var stranger = app.NewClient();
        await stranger.RegisterCustomerAsync();
        var token = await stranger.GetTokenAsync("/TaiKhoan/HoSo");
        var foreign = await stranger.PostAsync($"/GioHang/HuyDon/{orderId}", new FormUrlEncodedContent([new("__RequestVerificationToken", token)]));
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/GioHang/ChiTietDonHang/{orderId}")).StatusCode);

        var staff = app.NewClient();
        await staff.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword);
        await staff.PostFormAsync($"/NhanVien/ChiTietDonHang/{orderId}", "/NhanVien/CapNhatTrangThai", new { id = orderId, status = "Đang chuẩn bị" });

        var details = await owner.GetStringAsync($"/GioHang/ChiTietDonHang/{orderId}");
        Assert.DoesNotContain("Hủy đơn hàng", details);
        var page = await owner.FollowAsync(await owner.PostFormAsync($"/GioHang/ChiTietDonHang/{orderId}", $"/GioHang/HuyDon/{orderId}"));
        Assert.Contains("không thể tự hủy", page);
        Assert.Equal("Đang chuẩn bị", await app.WithDbAsync(db => db.Orders.Where(o => o.Id == orderId).Select(o => o.Status).SingleAsync()));
    }

    [Fact]
    public async Task Reorder_puts_items_back_in_cart()
    {
        var client = app.NewClient();
        await client.RegisterCustomerAsync();
        var mat = await app.ProductIdAsync("Thảm cói dệt tay trải sàn");
        await client.AddToCartAsync(mat);
        var orderId = await client.CheckoutAsync();
        var page = await client.FollowAsync(await client.PostFormAsync($"/GioHang/ChiTietDonHang/{orderId}", $"/GioHang/DatLai/{orderId}"));
        Assert.Contains("Thảm cói dệt tay trải sàn", page);
        Assert.Contains($"name=\"qty[{mat}]\" value=\"1\"", page);
    }

    [Fact]
    public async Task Orders_page_filters_by_status()
    {
        var client = app.NewClient();
        await client.RegisterCustomerAsync();
        await client.AddToCartAsync(await app.ProductIdAsync("Nón lá bài thơ Huế"));
        var orderId = await client.CheckoutAsync();
        Assert.Contains($"DH{orderId:D5}", await client.GetStringAsync("/GioHang/DonHang"));
        Assert.Contains($"DH{orderId:D5}", await client.GetStringAsync("/GioHang/DonHang?status=" + Uri.EscapeDataString("Chờ xác nhận")));
        Assert.DoesNotContain($"DH{orderId:D5}", await client.GetStringAsync("/GioHang/DonHang?status=" + Uri.EscapeDataString("Đã giao")));
    }
}
