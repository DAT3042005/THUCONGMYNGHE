using System.Net;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ThuCongMyNghe.Tests;

[Collection("app")]
public sealed class ReviewAndStaffTests(AppFactory app)
{
    private async Task<HttpClient> AdminAsync() { var c = app.NewClient(); await c.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword); return c; }
    private Task<int> OrderIdAsync(string code) => app.WithDbAsync(db => db.Orders.Where(o => o.Code == code).Select(o => o.Id).SingleAsync());
    private static Task<HttpResponseMessage> SetStatusAsync(HttpClient staff, int orderId, string status) =>
        staff.PostFormAsync($"/Staff/Details/{orderId}", "/Staff/UpdateStatus", new { id = orderId, status });

    [Fact]
    public async Task Review_requires_a_delivered_order()
    {
        var client = app.NewClient();
        await client.RegisterCustomerAsync();
        var id = await app.ProductIdAsync("Gối tựa thêu hoa hồng");
        Assert.Contains("sau khi đơn hàng có sản phẩm này được giao", await client.GetStringAsync($"/Shop/Product/{id}"));
        var page = await client.FollowAsync(await client.PostFormAsync($"/Shop/Product/{id}", $"/Shop/Review/{id}", new { Rating = 5, Comment = "Chưa mua mà vẫn muốn khen" }));
        Assert.Contains("chỉ có thể đánh giá sản phẩm đã nhận hàng", page);
        Assert.False(await app.WithDbAsync(db => db.Reviews.AnyAsync(r => r.ProductId == id && r.Comment.StartsWith("Chưa mua"))));

        // returnUrl trỏ ra ngoài trang bị bỏ qua (chống chuyển hướng mở).
        var external = await client.PostFormAsync($"/Shop/Product/{id}", $"/Shop/Review/{id}?returnUrl=https%3A%2F%2Fevil.example", new { Rating = 5, Comment = "Thử chuyển hướng" });
        Assert.Equal($"/Shop/Product/{id}", external.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Full_order_lifecycle_then_review_update_and_moderation()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync("Lê Minh Châu");
        var id = await app.ProductIdAsync("Hộp gỗ hương chạm khắc");
        await customer.AddToCartAsync(id);
        var code = await customer.CheckoutAsync();
        var orderId = await OrderIdAsync(code);

        var staff = await AdminAsync();
        var shipping = await staff.PostFormAsync($"/Staff/Details/{orderId}", "/Staff/UpdateShipping", new { id = orderId, trackingCode = "VN123456", fee = 30000 });
        Assert.Equal(HttpStatusCode.Redirect, shipping.StatusCode);
        foreach (var status in new[] { "Đang chuẩn bị", "Đang giao", "Đã giao" })
            Assert.Contains("Đã chuyển đơn sang", await staff.FollowAsync(await SetStatusAsync(staff, orderId, status)));

        var order = await app.WithDbAsync(db => db.Orders.Include(o => o.Payment).Include(o => o.Shipment).SingleAsync(o => o.Id == orderId));
        Assert.Equal("Đã thanh toán", order.Payment!.Status); // COD được ghi nhận khi giao xong
        Assert.Equal("VN123456", order.Shipment!.TrackingCode);
        Assert.NotNull(order.Shipment.DeliveredAt);
        var details = await customer.GetStringAsync($"/Cart/Details?code={code}");
        Assert.Contains("VN123456", details);
        Assert.DoesNotContain("Hủy đơn hàng", details);

        // Form đánh giá nằm ngay trong đơn đã giao; trang sản phẩm chỉ dẫn về đơn.
        Assert.Contains("Đánh giá <em>sản phẩm đã nhận</em>", details);
        Assert.Contains("Viết đánh giá trong đơn hàng", await customer.GetStringAsync($"/Shop/Product/{id}"));
        Assert.DoesNotContain("name=\"Comment\"", await customer.GetStringAsync($"/Shop/Product/{id}"));
        var orderUrl = $"/Cart/Details?code={code}";

        var form = BrowserForm.Parse(details, $"form[action^='/Shop/Review/{id}']").Set("Rating", "4").Set("Comment", "ok");
        var tooShort = await customer.FollowAsync(await form.SubmitAsync(customer));
        Assert.Contains("từ 5 đến 1000 ký tự", tooShort);
        Assert.Contains("Đánh giá <em>sản phẩm đã nhận</em>", tooShort); // quay lại đúng trang đơn hàng

        form.Set("Comment", "Hộp chạm khắc đẹp, mùi gỗ thơm.");
        var response = await form.SubmitAsync(customer);
        Assert.StartsWith(orderUrl, Uri.UnescapeDataString(response.Headers.Location!.ToString()));
        var afterReview = await customer.FollowAsync(response);
        Assert.Contains("Cảm ơn bạn đã đánh giá", afterReview);
        Assert.Contains("Sửa đánh giá", afterReview);
        Assert.Contains("Hộp chạm khắc đẹp, mùi gỗ thơm.", afterReview);

        var productPage = await app.NewClient().GetStringAsync($"/Shop/Product/{id}"); // khách khác thấy ngay
        Assert.Contains("Lê Minh Châu", productPage);
        Assert.Contains("Hộp chạm khắc đẹp, mùi gỗ thơm.", productPage);
        Assert.Contains("Sửa đánh giá trong đơn hàng", await customer.GetStringAsync($"/Shop/Product/{id}"));

        var edit = BrowserForm.Parse(afterReview, $"form[action^='/Shop/Review/{id}']");
        Assert.Equal("Hộp chạm khắc đẹp, mùi gỗ thơm.", edit.Get("Comment")); // form sửa điền sẵn nội dung cũ
        Assert.Equal("4", edit.Get("Rating"));
        Assert.Contains("Đã cập nhật đánh giá", await customer.FollowAsync(await edit.Set("Rating", "5").Set("Comment", "Dùng một tuần rồi, rất ưng ý!").SubmitAsync(customer)));
        var reviews = await app.WithDbAsync(db => db.Reviews.Where(r => r.ProductId == id).ToListAsync());
        var review = Assert.Single(reviews); // cập nhật chứ không tạo trùng
        Assert.Equal(5, review.Rating);
        var shop = await app.NewClient().GetStringAsync("/?q=" + Uri.EscapeDataString("Hộp gỗ hương"));
        Assert.Matches(@"★ 5[.,]0 \(1\)", shop);

        var admin = await AdminAsync();
        Assert.Contains("Dùng một tuần rồi", await admin.GetStringAsync("/Admin/Reviews"));
        await admin.PostFormAsync("/Admin/Reviews", "/Admin/DeleteReview", new { id = review.Id });
        Assert.False(await app.WithDbAsync(db => db.Reviews.AnyAsync(r => r.Id == review.Id)));
    }

    [Fact]
    public async Task Staff_cancel_restores_stock()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        var id = await app.ProductIdAsync("Đĩa gốm men lam vẽ hoa");
        var before = await app.StockAsync(id);
        await customer.AddToCartAsync(id, 2);
        var orderId = await OrderIdAsync(await customer.CheckoutAsync());
        Assert.Equal(before - 2, await app.StockAsync(id));

        var staff = await AdminAsync();
        await SetStatusAsync(staff, orderId, "Đang chuẩn bị");
        Assert.Contains("Đã hủy đơn hàng", await staff.FollowAsync(await SetStatusAsync(staff, orderId, "Đã hủy")));
        Assert.Equal(before, await app.StockAsync(id));
        Assert.Equal("Đã hủy", await app.WithDbAsync(db => db.Payments.Where(p => p.OrderId == orderId).Select(p => p.Status).SingleAsync()));
    }

    [Fact]
    public async Task Checkout_only_offers_cash_on_delivery()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(await app.ProductIdAsync("Nón lá bài thơ Huế"));
        var page = await customer.GetStringAsync("/Cart/Checkout");
        Assert.Contains("Thanh toán khi nhận hàng (COD)", page);
        Assert.DoesNotContain("BankTransfer", page);
        var response = await customer.PostFormAsync("/Cart/Checkout", "/Cart/Checkout", new { Customer__Name = "A", Customer__Phone = "0912345678", Customer__Address = "Huế", Customer__Payment = "BankTransfer" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Phương thức thanh toán không hợp lệ.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Old_bank_transfer_orders_must_still_be_confirmed_before_preparing()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(await app.ProductIdAsync("Bộ bát gốm men hỏa biến (2 chiếc)"));
        var code = await customer.CheckoutAsync();
        var orderId = await OrderIdAsync(code);
        // Giả lập đơn chuyển khoản đặt trước khi bỏ phương thức này.
        await app.WithDbAsync(db => db.Payments.Where(p => p.OrderId == orderId).ExecuteUpdateAsync(s => s.SetProperty(p => p.Method, "BankTransfer").SetProperty(p => p.Status, "Chờ chuyển khoản")));
        Assert.Contains("Nội dung: " + code, await customer.GetStringAsync($"/Cart/Details?code={code}"));

        var staff = await AdminAsync();
        Assert.Contains("cần xác nhận chuyển khoản trước", await staff.FollowAsync(await SetStatusAsync(staff, orderId, "Đang chuẩn bị")));
        Assert.Contains("Đã xác nhận thanh toán", await staff.FollowAsync(await staff.PostFormAsync($"/Staff/Details/{orderId}", "/Staff/ConfirmPayment", new { id = orderId, transactionCode = "FT2612" })));
        Assert.Contains("Đã chuyển đơn sang", await staff.FollowAsync(await SetStatusAsync(staff, orderId, "Đang chuẩn bị")));
        // Đơn đã thanh toán không được khách tự hủy.
        Assert.DoesNotContain("Hủy đơn hàng", await customer.GetStringAsync($"/Cart/Details?code={code}"));
    }

    [Fact]
    public async Task Staff_sees_customer_note()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(await app.ProductIdAsync("Nón lá bài thơ Huế"));
        var orderId = await OrderIdAsync(await customer.CheckoutAsync(note: "Giao giờ hành chính"));
        var html = await (await AdminAsync()).GetStringAsync($"/Staff/Details/{orderId}");
        Assert.Contains("Giao giờ hành chính", html);
    }
}
