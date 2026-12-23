using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

[Collection("app")]
public sealed class KiemThuTaiKhoan(AppFactory app)
{
    [Fact]
    public async Task Register_signs_in_and_profile_can_be_updated()
    {
        var client = app.NewClient();
        var email = await client.RegisterCustomerAsync("Nguyễn Thị Lan");
        var profile = await client.GetStringAsync("/TaiKhoan/HoSo");
        Assert.Contains("Nguyễn Thị Lan", profile);
        Assert.Contains(email, profile);

        var page = await client.FollowAsync(await client.PostFormAsync("/TaiKhoan/HoSo", "/TaiKhoan/HoSo", new { FullName = "Nguyễn Thị Lan Anh", Phone = "0987654321", Gender = "Nữ" }));
        Assert.Contains("Đã cập nhật thông tin tài khoản", page);
        Assert.Contains("Nguyễn Thị Lan Anh", page);
        Assert.Contains("<option selected=\"selected\">Nữ</option>", page);
    }

    [Fact]
    public async Task Change_password_rejects_wrong_current_and_accepts_correct()
    {
        var client = app.NewClient();
        var email = await client.RegisterCustomerAsync();
        const string newPassword = "MatKhau#2026";

        var wrong = await client.PostFormAsync("/TaiKhoan/DoiMatKhau", "/TaiKhoan/DoiMatKhau", new { CurrentPassword = "Sai@12345", NewPassword = newPassword, ConfirmPassword = newPassword });
        Assert.Equal(HttpStatusCode.OK, wrong.StatusCode);
        Assert.Contains("Mật khẩu hiện tại không đúng", await wrong.Content.ReadAsStringAsync());

        var mismatch = await client.PostFormAsync("/TaiKhoan/DoiMatKhau", "/TaiKhoan/DoiMatKhau", new { CurrentPassword = AppFactory.Password, NewPassword = newPassword, ConfirmPassword = "Khac#2026xx" });
        Assert.Contains("không khớp", await mismatch.Content.ReadAsStringAsync());

        var ok = await client.PostFormAsync("/TaiKhoan/DoiMatKhau", "/TaiKhoan/DoiMatKhau", new { CurrentPassword = AppFactory.Password, NewPassword = newPassword, ConfirmPassword = newPassword });
        Assert.Contains("Đã đổi mật khẩu", await client.FollowAsync(ok));

        var oldLogin = await app.NewClient().PostFormAsync("/TaiKhoan/DangNhap", "/TaiKhoan/DangNhap", new { Email = email, Password = AppFactory.Password });
        Assert.Equal(HttpStatusCode.OK, oldLogin.StatusCode); // ở lại trang đăng nhập với lỗi
        await app.NewClient().LoginAsync(email, newPassword);
    }

    [Fact]
    public async Task Login_redirects_back_to_return_url()
    {
        var client = app.NewClient();
        var email = await client.RegisterCustomerAsync();
        await client.PostFormAsync("/", "/TaiKhoan/DangXuat");
        var response = await client.PostFormAsync("/TaiKhoan/DangNhap?returnUrl=%2FCart%2FOrders", "/TaiKhoan/DangNhap", new { Email = email, Password = AppFactory.Password, returnUrl = "/GioHang/DonHang" });
        Assert.Equal("/GioHang/DonHang", response.Headers.Location!.ToString());
        // Không cho chuyển hướng ra trang ngoài.
        await client.PostFormAsync("/", "/TaiKhoan/DangXuat");
        response = await client.PostFormAsync("/TaiKhoan/DangNhap", "/TaiKhoan/DangNhap", new { Email = email, Password = AppFactory.Password, returnUrl = "https://evil.example/" });
        Assert.Equal("/", response.Headers.Location!.ToString());
    }
}

[Collection("app")]
public sealed class KiemThuQuanTri(AppFactory app)
{
    private async Task<HttpClient> AdminAsync() { var c = app.NewClient(); await c.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword); return c; }

    [Fact]
    public async Task Admin_area_requires_admin_role()
    {
        var anonymous = await app.NewClient().GetAsync("/QuanTri");
        Assert.Contains("/TaiKhoan/DangNhap", anonymous.Headers.Location!.ToString());
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        Assert.Contains("/TaiKhoan/KhongCoQuyen", (await customer.GetAsync("/QuanTri")).Headers.Location!.ToString());
        Assert.Contains("/TaiKhoan/KhongCoQuyen", (await customer.GetAsync("/NhanVien/DonHang")).Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK, (await (await AdminAsync()).GetAsync("/QuanTri")).StatusCode);
    }

    [Fact]
    public async Task Admin_creates_employee_who_can_process_orders_but_not_administer()
    {
        var admin = await AdminAsync();
        var email = $"nv{Guid.NewGuid():N}"[..12] + "@test.local";
        var page = await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/TaoNguoiDung", new { FullName = "Trần Văn Nhân", Email = email, Phone = "0901112233", Password = "NhanVien@1", Role = "Employee" }));
        Assert.Contains($"Đã tạo tài khoản {email}", page);

        var duplicate = await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/TaoNguoiDung", new { FullName = "Trùng", Email = email, Phone = "0901112233", Password = "NhanVien@1", Role = "Employee" }));
        Assert.Contains("flash-error", duplicate);
        Assert.Equal(1, await app.WithDbAsync(db => db.Users.CountAsync(u => u.Email == email)));

        var employee = app.NewClient();
        await employee.LoginAsync(email, "NhanVien@1");
        Assert.Equal(HttpStatusCode.OK, (await employee.GetAsync("/NhanVien/DonHang")).StatusCode);
        Assert.Contains("/TaiKhoan/KhongCoQuyen", (await employee.GetAsync("/QuanTri")).Headers.Location!.ToString());
    }

    [Fact]
    public async Task Locked_user_cannot_log_in_until_unlocked()
    {
        var customer = app.NewClient();
        var email = await customer.RegisterCustomerAsync();
        var userId = await app.WithDbAsync(db => db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync());
        var admin = await AdminAsync();

        await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/KhoaTaiKhoan", new { userId });
        var blocked = await app.NewClient().PostFormAsync("/TaiKhoan/DangNhap", "/TaiKhoan/DangNhap", new { Email = email, Password = AppFactory.Password });
        Assert.Equal(HttpStatusCode.OK, blocked.StatusCode);
        Assert.Contains("đang bị khóa", await blocked.Content.ReadAsStringAsync());

        await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/KhoaTaiKhoan", new { userId });
        await app.NewClient().LoginAsync(email, AppFactory.Password);
    }

    [Fact]
    public async Task Admin_cannot_lock_self()
    {
        var admin = await AdminAsync();
        var adminId = await app.WithDbAsync(db => db.Users.Where(u => u.Email == AppFactory.AdminEmail).Select(u => u.Id).SingleAsync());
        var page = await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/NguoiDung", "/QuanTri/KhoaTaiKhoan", new { userId = adminId }));
        Assert.Contains("Không thể tự khóa", page);
    }

    [Fact]
    public async Task Product_can_be_created_hidden_shown_and_stays_hidden_when_edited()
    {
        var admin = await AdminAsync();
        var categoryId = await app.WithDbAsync(db => db.Categories.Where(c => c.Name == "Đồ gỗ").Select(c => c.Id).SingleAsync());
        var name = "Muỗng gỗ kiểm thử " + Guid.NewGuid().ToString("N")[..6];
        var saved = await admin.PostFormAsync("/QuanTri/SanPham", "/QuanTri/LuuSanPham", new
        {
            Id = 0,
            Name = name,
            CategoryId = categoryId,
            Price = 99000,
            Stock = 7,
            Description = "Sản phẩm tạo bởi kiểm thử",
            Status = "Active",
            Weight = "0.25"
        });
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        var product = await app.WithDbAsync(db => db.Products.SingleAsync(p => p.Name == name));
        Assert.Equal(0.25m, product.Weight);
        var client = app.NewClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/CuaHang/SanPham/{product.Id}")).StatusCode);

        await admin.PostFormAsync("/QuanTri/DanhSachSanPham", "/QuanTri/DoiTrangThaiSanPham", new { id = product.Id });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/CuaHang/SanPham/{product.Id}")).StatusCode);
        Assert.Contains(name, await admin.GetStringAsync("/QuanTri/DanhSachSanPham?status=Hidden"));

        // Lỗi cũ: lưu sản phẩm đang ẩn sẽ tự hiện lại. Giờ trạng thái được giữ theo form.
        await admin.PostFormAsync($"/QuanTri/SanPham/{product.Id}", "/QuanTri/LuuSanPham", new { Id = product.Id, Name = name, CategoryId = categoryId, Price = 89000, Stock = 7, Description = "Đã sửa", Status = "Hidden" });
        Assert.Equal("Hidden", await app.WithDbAsync(db => db.Products.Where(p => p.Id == product.Id).Select(p => p.Status).SingleAsync()));

        await admin.PostFormAsync("/QuanTri/DanhSachSanPham", "/QuanTri/DoiTrangThaiSanPham", new { id = product.Id });
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/CuaHang/SanPham/{product.Id}")).StatusCode);

        await admin.PostFormAsync("/QuanTri/DanhSachSanPham", "/QuanTri/XoaSanPham", new { id = product.Id });
        Assert.False(await app.WithDbAsync(db => db.Products.AnyAsync(p => p.Id == product.Id)));
    }

    [Fact]
    public async Task Product_images_can_be_reordered_and_deleted()
    {
        var admin = await AdminAsync();
        var categoryId = await app.WithDbAsync(db => db.Categories.Select(c => c.Id).FirstAsync());
        var productId = await app.WithDbAsync(async db =>
        {
            var p = new ThuCongMyNghe.Models.Product { Name = "Ảnh kiểm thử " + Guid.NewGuid().ToString("N")[..6], CategoryId = categoryId, Price = 1000, Stock = 1 };
            p.Images.Add(new() { Path = "/images/bo-ly.jpg", IsPrimary = true, SortOrder = 0 });
            p.Images.Add(new() { Path = "/images/binh-gom.jpg", SortOrder = 1 });
            db.Products.Add(p); await db.SaveChangesAsync(); return p.Id;
        });
        var second = await app.WithDbAsync(db => db.ProductImages.Where(i => i.ProductId == productId && !i.IsPrimary).Select(i => i.Id).SingleAsync());
        await admin.PostFormAsync($"/QuanTri/SanPham/{productId}", $"/QuanTri/DatAnhChinh/{second}");
        Assert.Equal(second, await app.WithDbAsync(db => db.ProductImages.Where(i => i.ProductId == productId && i.IsPrimary).Select(i => i.Id).SingleAsync()));

        await admin.PostFormAsync($"/QuanTri/SanPham/{productId}", $"/QuanTri/XoaAnh/{second}");
        var remaining = await app.WithDbAsync(db => db.ProductImages.Where(i => i.ProductId == productId).ToListAsync());
        var only = Assert.Single(remaining);
        Assert.True(only.IsPrimary); // ảnh còn lại được nâng làm ảnh chính
        Assert.True(File.Exists(Path.Combine(app.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>().WebRootPath, "images", "binh-gom.jpg")), "Ảnh mẫu dùng chung không được bị xóa khỏi ổ đĩa");
        await app.WithDbAsync(db => db.Products.Where(p => p.Id == productId).ExecuteDeleteAsync());
    }

    [Fact]
    public async Task Category_with_products_cannot_be_deleted_and_duplicates_are_rejected()
    {
        var admin = await AdminAsync();
        var id = await app.WithDbAsync(db => db.Categories.Where(c => c.Name == "Gốm sứ").Select(c => c.Id).SingleAsync());
        Assert.Contains("đang có sản phẩm", await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/NhomSanPham", "/QuanTri/XoaNhomSanPham", new { id })));
        Assert.Contains("đã tồn tại", await admin.FollowAsync(await admin.PostFormAsync("/QuanTri/NhomSanPham", "/QuanTri/ThemNhomSanPham", new { name = "Gốm sứ", description = "" })));
    }

    [Fact]
    public async Task Reports_keep_selected_period_and_list_best_sellers()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(await app.ProductIdAsync("Bộ đũa gỗ mun khắc hoa văn (10 đôi)"), 3);
        await customer.CheckoutAsync();

        var admin = await AdminAsync();
        var now = DateTime.Now;
        var quarter = (now.Month - 1) / 3 + 1;
        var html = await admin.GetStringAsync($"/QuanTri/BaoCao?year={now.Year}&quarter={quarter}");
        Assert.Contains($"<option value=\"{quarter}\" selected=\"selected\">Quý {quarter}</option>", html);
        Assert.Contains("Sản phẩm bán chạy", html);
        Assert.Contains("Bộ đũa gỗ mun khắc hoa văn (10 đôi)", html);
        var monthly = await admin.GetStringAsync($"/QuanTri/BaoCao?year={now.Year}&month={now.Month}");
        Assert.Contains($"<option value=\"{now.Month}\" selected=\"selected\">Tháng {now.Month}</option>", monthly);
        Assert.Contains("Bộ đũa gỗ mun khắc hoa văn (10 đôi)", monthly);
        var otherYear = await admin.GetStringAsync($"/QuanTri/BaoCao?year={now.Year - 3}");
        Assert.DoesNotContain("Sản phẩm bán chạy", otherYear);
    }

    [Fact]
    public async Task Dashboard_lists_low_stock_products()
    {
        var html = await (await AdminAsync()).GetStringAsync("/QuanTri");
        Assert.Contains("Cần nhập thêm hàng", html);
        Assert.Contains("Lọ hoa gốm dáng tỏi", html); // tồn kho 0
    }
}
