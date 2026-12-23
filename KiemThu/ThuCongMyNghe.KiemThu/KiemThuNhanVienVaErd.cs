using System.Net;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

[Collection("app")]
public sealed class KiemThuNhanVienVaErd(AppFactory app)
{
    private async Task<HttpClient> AdminAsync() { var c = app.NewClient(); await c.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword); return c; }
    private static Task<HttpResponseMessage> SetStatusAsync(HttpClient staff, int orderId, string status) =>
        staff.PostFormAsync($"/NhanVien/ChiTietDonHang/{orderId}", "/NhanVien/CapNhatTrangThai", new { id = orderId, status });

    [Fact]
    public async Task Full_order_lifecycle_records_handling_staff()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync("Lê Minh Châu");
        await customer.AddToCartAsync(await app.ProductIdAsync("Hộp gỗ hương chạm khắc"));
        var orderId = await customer.CheckoutAsync();
        Assert.Null(await app.WithDbAsync(db => db.Orders.Where(o => o.Id == orderId).Select(o => o.StaffId).SingleAsync()));

        var staff = await AdminAsync();
        var shipping = await staff.PostFormAsync($"/NhanVien/ChiTietDonHang/{orderId}", "/NhanVien/CapNhatVanChuyen", new { id = orderId, trackingCode = "VN123456", fee = 30000 });
        Assert.Equal(HttpStatusCode.Redirect, shipping.StatusCode);
        foreach (var status in new[] { "Đang chuẩn bị", "Đang giao", "Đã giao" })
            Assert.Contains("Đã chuyển đơn sang", await staff.FollowAsync(await SetStatusAsync(staff, orderId, status)));

        var order = await app.WithDbAsync(db => db.Orders.Include(o => o.Payment).Include(o => o.Shipment).Include(o => o.Staff).ThenInclude(s => s!.User).SingleAsync(o => o.Id == orderId));
        Assert.Equal("Đã thanh toán", order.Payment!.Status); // COD được ghi nhận khi giao xong
        Assert.Equal("VN123456", order.Shipment!.TrackingCode);
        Assert.NotNull(order.Shipment.DeliveredAt);
        // XU_LY: đơn ghi lại nhân viên (NHAN_VIEN) đã xử lý.
        Assert.Equal(AppFactory.AdminEmail, order.Staff!.User.Email);
        Assert.Contains("Nhân viên xử lý: Quản trị viên", await staff.GetStringAsync($"/NhanVien/ChiTietDonHang/{orderId}"));
        var details = await customer.GetStringAsync($"/GioHang/ChiTietDonHang/{orderId}");
        Assert.Contains("VN123456", details);
        Assert.DoesNotContain("Hủy đơn hàng", details);
    }

    [Fact]
    public async Task Checkout_stores_ward_and_shows_full_address()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(await app.ProductIdAsync("Nón lá bài thơ Huế"));
        var page = await customer.GetStringAsync("/GioHang/DatHang");
        Assert.Contains("Thành phố Hà Nội", page);
        Assert.Contains("Phường Hoàn Kiếm", page);
        Assert.Contains("Số nhà, tên đường", page);

        // Thiếu phường/xã thì không đặt được.
        var missing = await customer.PostFormAsync("/GioHang/DatHang", "/GioHang/DatHang", new { Customer__Name = "A", Customer__Phone = "0912345678", Customer__Address = "12 Lê Lợi", Customer__PaymentMethodId = 1 });
        Assert.Equal(HttpStatusCode.OK, missing.StatusCode);
        Assert.Contains("Vui lòng chọn phường/xã.", await missing.Content.ReadAsStringAsync());

        var wardId = await app.WithDbAsync(db => db.Wards.Where(w => w.Name == "Hoàn Kiếm").Select(w => w.Id).SingleAsync());
        var response = await customer.PostFormAsync("/GioHang/DatHang", "/GioHang/DatHang", new
        {
            Customer__Name = "Người Nhận",
            Customer__Phone = "0912345678",
            Customer__WardId = wardId,
            Customer__Address = "12 Hàng Gai",
            Customer__PaymentMethodId = 1
        });
        var details = await customer.FollowAsync(response);
        Assert.Contains("12 Hàng Gai, Phường Hoàn Kiếm, Thành phố Hà Nội", details);
        Assert.Contains("Thanh toán khi nhận hàng (COD)", details);
        var shipment = await app.WithDbAsync(db => db.Shipments.OrderByDescending(s => s.Id).FirstAsync());
        Assert.Equal(wardId, shipment.WardId);
        Assert.Equal("12 Hàng Gai", shipment.Address);

        // Lần sau trang đặt hàng điền sẵn địa chỉ vừa dùng.
        await customer.AddToCartAsync(await app.ProductIdAsync("Nón lá bài thơ Huế"));
        var again = FormTrinhDuyet.Parse(await customer.GetStringAsync("/GioHang/DatHang"), "form.checkout-form");
        Assert.Equal(wardId.ToString(), again.Get("Customer.WardId"));
        Assert.Equal("12 Hàng Gai", again.Get("Customer.Address"));
    }

    [Fact]
    public async Task Register_creates_customer_row_and_profile_edits_it()
    {
        var client = app.NewClient();
        var email = await client.RegisterCustomerAsync();
        var page = await client.FollowAsync(await client.PostFormAsync("/TaiKhoan/HoSo", "/TaiKhoan/HoSo", new { FullName = "Khách ERD", Phone = "0912345678", DateOfBirth = "2001-05-20", Gender = "Nữ" }));
        Assert.Contains("Đã cập nhật thông tin tài khoản", page);
        var customer = await app.WithDbAsync(db => db.Customers.Include(c => c.User).SingleAsync(c => c.User.Email == email));
        Assert.Equal(new DateTime(2001, 5, 20), customer.DateOfBirth);
        Assert.Equal("Nữ", customer.Gender);
        Assert.Equal(AccountStatuses.Active, customer.User.AccountStatus);
    }

    [Fact]
    public async Task Admin_creates_employee_with_staff_row_and_lock_updates_account_status()
    {
        var admin = await AdminAsync();
        var email = $"nv{Guid.NewGuid():N}"[..12] + "@test.local";
        await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/TaoNguoiDung", new { FullName = "Nhân Viên Mới", Email = email, Phone = "0911111111", Password = AppFactory.Password, Role = "Employee", Position = "Thủ kho" });
        var user = await app.WithDbAsync(db => db.Users.Include(u => u.Staff).SingleAsync(u => u.Email == email));
        Assert.Equal("Thủ kho", user.Staff!.Position);
        Assert.Equal("Đang làm việc", user.Staff.WorkStatus);

        await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/KhoaTaiKhoan", new { userId = user.Id });
        Assert.Equal(AccountStatuses.Locked, await app.WithDbAsync(db => db.Users.Where(u => u.Id == user.Id).Select(u => u.AccountStatus).SingleAsync()));
        await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/KhoaTaiKhoan", new { userId = user.Id });
        Assert.Equal(AccountStatuses.Active, await app.WithDbAsync(db => db.Users.Where(u => u.Id == user.Id).Select(u => u.AccountStatus).SingleAsync()));
    }

    [Fact]
    public async Task Admin_manages_provinces_wards_countries_and_supplier_address()
    {
        var admin = await AdminAsync();
        var name = "Tỉnh Thử " + Guid.NewGuid().ToString("N")[..4];
        var added = await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/TinhThanh", "/QuanTri/ThemTinhThanh", new { name, type = "Tỉnh" }));
        Assert.Contains("Đã thêm Tỉnh " + name, added);
        var provinceId = await app.WithDbAsync(db => db.Provinces.Where(p => p.Name == name).Select(p => p.Id).SingleAsync());
        await admin.PostFormAsync($"/QuanTri/TinhThanh/{provinceId}", "/QuanTri/ThemPhuongXa", new { provinceId, name = "Thử Nghiệm", type = "Xã" });
        var wardId = await app.WithDbAsync(db => db.Wards.Where(w => w.ProvinceId == provinceId).Select(w => w.Id).SingleAsync());
        Assert.Contains("còn phường/xã", await admin.FollowAsync(await admin.PostFormAsync($"/QuanTri/TinhThanh/{provinceId}", "/QuanTri/XoaTinhThanh", new { id = provinceId })));

        var laos = await app.WithDbAsync(db => db.Countries.Where(c => c.IsoCode == "LA").Select(c => c.Id).SingleAsync());
        var supplier = "NCC Thử " + Guid.NewGuid().ToString("N")[..4];
        await admin.PostFormAsync("/QuanTri/NhaCungCap", "/QuanTri/ThemNhaCungCap", new { Name = supplier, CountryId = laos, WardId = wardId, Address = "Số 1", Note = "Giao thứ Hai" });
        var html = await admin.GetStringAsync("/QuanTri/NhaCungCap");
        Assert.Contains($"Số 1, Xã Thử Nghiệm, Tỉnh {name} · Lào", html);
        // Phường/xã đang được nhà cung cấp dùng thì không xóa được.
        Assert.Contains("chưa thể xóa", await admin.FollowAsync(await admin.PostFormAsync($"/QuanTri/TinhThanh/{provinceId}", "/QuanTri/XoaPhuongXa", new { id = wardId })));
        Assert.Contains("đang có nhà cung cấp", await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/QuocGia", "/QuanTri/XoaQuocGia", new { id = laos })));
    }

    [Fact]
    public async Task Staff_cancel_restores_stock()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        var id = await app.ProductIdAsync("Đĩa gốm men lam vẽ hoa");
        var before = await app.StockAsync(id);
        await customer.AddToCartAsync(id, 2);
        var orderId = await customer.CheckoutAsync();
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
        var page = await customer.GetStringAsync("/GioHang/DatHang");
        Assert.Contains("Thanh toán khi nhận hàng (COD)", page);
        Assert.DoesNotContain("Chuyển khoản ngân hàng", page);
        var wardId = await customer.FirstWardIdAsync();
        var response = await customer.PostFormAsync("/GioHang/DatHang", "/GioHang/DatHang", new
        {
            Customer__Name = "A",
            Customer__Phone = "0912345678",
            Customer__WardId = wardId,
            Customer__Address = "Huế",
            Customer__PaymentMethodId = PaymentMethod.BankTransfer
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Phương thức thanh toán không hợp lệ.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Old_bank_transfer_orders_must_still_be_confirmed_before_preparing()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(await app.ProductIdAsync("Bộ bát gốm men hỏa biến (2 chiếc)"));
        var orderId = await customer.CheckoutAsync();
        // Giả lập đơn chuyển khoản đặt trước khi bỏ phương thức này.
        await app.WithDbAsync(db => db.Payments.Where(p => p.OrderId == orderId).ExecuteUpdateAsync(s => s.SetProperty(p => p.PaymentMethodId, PaymentMethod.BankTransfer).SetProperty(p => p.Status, "Chờ chuyển khoản")));
        Assert.Contains($"Nội dung: DH{orderId:D5}", await customer.GetStringAsync($"/GioHang/ChiTietDonHang/{orderId}"));

        var staff = await AdminAsync();
        Assert.Contains("cần xác nhận chuyển khoản trước", await staff.FollowAsync(await SetStatusAsync(staff, orderId, "Đang chuẩn bị")));
        Assert.Contains("Đã xác nhận thanh toán", await staff.FollowAsync(await staff.PostFormAsync($"/NhanVien/ChiTietDonHang/{orderId}", "/NhanVien/XacNhanThanhToan", new { id = orderId, transactionCode = "FT2612" })));
        Assert.Contains("Đã chuyển đơn sang", await staff.FollowAsync(await SetStatusAsync(staff, orderId, "Đang chuẩn bị")));
        // Đơn đã thanh toán không được khách tự hủy.
        Assert.DoesNotContain("Hủy đơn hàng", await customer.GetStringAsync($"/GioHang/ChiTietDonHang/{orderId}"));
    }

    [Fact]
    public async Task Staff_finds_order_by_code_and_sees_customer_note()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(await app.ProductIdAsync("Nón lá bài thơ Huế"));
        var orderId = await customer.CheckoutAsync(note: "Giao giờ hành chính");
        var admin = await AdminAsync();
        Assert.Contains($"/NhanVien/ChiTietDonHang/{orderId}\"", await admin.GetStringAsync($"/NhanVien/DonHang?q=DH{orderId:D5}"));
        Assert.Contains("Giao giờ hành chính", await admin.GetStringAsync($"/NhanVien/ChiTietDonHang/{orderId}"));
    }
}
