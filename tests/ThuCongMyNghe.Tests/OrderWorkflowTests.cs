using System.Net;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ThuCongMyNghe.Tests;

[Collection("app")]
public sealed class OrderWorkflowTests(AppFactory app)
{
    private async Task<HttpClient> AdminAsync() { var c = app.NewClient(); await c.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword); return c; }

    private async Task<(int OrderId, int ProductId)> NewOrderAsync(string product = "Nón lá bài thơ Huế", int qty = 1, string payment = "COD")
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        var productId = await app.ProductIdAsync(product);
        await customer.AddToCartAsync(productId, qty);
        var code = await customer.CheckoutAsync(payment);
        return (await app.WithDbAsync(db => db.Orders.Where(o => o.Code == code).Select(o => o.Id).SingleAsync()), productId);
    }

    private static async Task<string> SetAsync(HttpClient staff, int id, string status) =>
        await staff.FollowAsync(await staff.PostFormAsync($"/Staff/Details/{id}", "/Staff/UpdateStatus", new { id, status }));

    [Fact]
    public async Task Details_page_lists_all_five_statuses_with_reasons()
    {
        var (id, _) = await NewOrderAsync();
        var html = await (await AdminAsync()).GetStringAsync($"/Staff/Details/{id}");
        foreach (var status in new[] { "Chờ xác nhận", "Đang chuẩn bị", "Đang giao", "Đã giao", "Đã hủy" })
            Assert.Contains($"name=\"status\" value=\"{status}\"", html);
        Assert.Contains("Trạng thái hiện tại", html);
        Assert.Contains("Hủy đơn và hoàn lại tồn kho", html);
    }

    [Fact]
    public async Task Staff_can_skip_straight_to_delivered_and_dates_and_cod_payment_are_recorded()
    {
        var (id, _) = await NewOrderAsync();
        var staff = await AdminAsync();
        Assert.Contains("Đã chuyển đơn sang “Đã giao”", await SetAsync(staff, id, "Đã giao"));
        var order = await app.WithDbAsync(db => db.Orders.Include(o => o.Shipment).Include(o => o.Payment).SingleAsync(o => o.Id == id));
        Assert.Equal("Đã giao", order.Status);
        Assert.Equal("Đã giao", order.Shipment!.Status);
        Assert.NotNull(order.Shipment.SentAt);
        Assert.NotNull(order.Shipment.DeliveredAt);
        Assert.Equal("Đã thanh toán", order.Payment!.Status);

        // Đơn đã giao là trạng thái cuối.
        var page = await SetAsync(staff, id, "Đã hủy");
        Assert.Contains("đơn đã giao, không thể thay đổi", page);
        Assert.Contains("Đơn đã hoàn tất, không còn thay đổi trạng thái được", page);
    }

    [Fact]
    public async Task Going_back_a_step_is_refused()
    {
        var (id, _) = await NewOrderAsync();
        var staff = await AdminAsync();
        await SetAsync(staff, id, "Đang giao");
        Assert.Contains("không thể quay lại bước trước", await SetAsync(staff, id, "Chờ xác nhận"));
        Assert.Equal("Đang giao", await app.WithDbAsync(db => db.Orders.Where(o => o.Id == id).Select(o => o.Status).SingleAsync()));
    }

    [Fact]
    public async Task Order_in_delivery_can_be_cancelled_and_stock_returns()
    {
        var (id, productId) = await NewOrderAsync("Hộp tre đan đựng trà", 2);
        var stock = await app.StockAsync(productId);
        var staff = await AdminAsync();
        await SetAsync(staff, id, "Đang giao");
        Assert.Contains("Đã hủy đơn hàng và hoàn lại tồn kho", await SetAsync(staff, id, "Đã hủy"));
        Assert.Equal(stock + 2, await app.StockAsync(productId));
        Assert.Contains("Đơn đã hủy — tồn kho đã được hoàn lại", await staff.GetStringAsync($"/Staff/Details/{id}"));
    }

    [Fact]
    public async Task Invalid_status_value_is_rejected()
    {
        var (id, _) = await NewOrderAsync();
        var response = await (await AdminAsync()).PostFormAsync($"/Staff/Details/{id}", "/Staff/UpdateStatus", new { id, status = "Bay lên trời" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
