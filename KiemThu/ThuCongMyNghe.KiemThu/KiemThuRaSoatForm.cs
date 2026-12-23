using System.Net;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

[Collection("app")]
public sealed class KiemThuRaSoatForm(AppFactory app)
{
    [Fact]
    public async Task No_page_has_a_form_where_enter_presses_a_delete_button()
    {
        var problems = new List<string>();
        async Task Check(HttpClient client, string url)
        {
            var response = await client.GetAsync(url);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} trả về {(int)response.StatusCode}");
            problems.AddRange(RaSoatForm.EnterKeyTraps(await response.Content.ReadAsStringAsync(), url));
        }

        var productId = await app.ProductIdAsync("Nón lá bài thơ Huế");
        // Sản phẩm có 2 ảnh để trang sửa hiện nút “Đặt làm ảnh chính” và “Xóa”.
        var twoImages = await app.WithDbAsync(async db =>
        {
            var p = new ThuCongMyNghe.Models.Product
            {
                Name = "Hai ảnh " + Guid.NewGuid().ToString("N")[..5],
                CategoryId = await db.Categories.Select(c => c.Id).FirstAsync(),
                Price = 1000,
                Stock = 3,
                Description = "x"
            };
            p.Images.Add(new() { Path = "/images/catalog/binh-son-mai.jpg", IsPrimary = true });
            p.Images.Add(new() { Path = "/images/catalog/binh-son-mai.jpg", SortOrder = 1 });
            db.Products.Add(p); await db.SaveChangesAsync(); return p.Id;
        });

        var guest = app.NewClient();
        foreach (var url in new[] { "/", $"/CuaHang/SanPham/{productId}", "/TaiKhoan/DangNhap", "/TaiKhoan/DangKy" }) await Check(guest, url);

        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        await customer.AddToCartAsync(productId, 2);
        await customer.AddToCartAsync(twoImages, 1);
        await Check(customer, "/GioHang");
        await Check(customer, "/GioHang/DatHang");
        var orderId = await customer.CheckoutAsync();
        foreach (var url in new[] { "/GioHang/DonHang", $"/GioHang/ChiTietDonHang/{orderId}", "/TaiKhoan/HoSo", "/TaiKhoan/DoiMatKhau", $"/CuaHang/SanPham/{productId}" }) await Check(customer, url);

        var admin = app.NewClient();
        await admin.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword);
        var adminPages = new[]
        {
            "/QuanTri",
            "/QuanTri/DanhSachSanPham",
            "/QuanTri/SanPham",
            $"/QuanTri/SanPham/{twoImages}",
            "/QuanTri/NhomSanPham",
            "/QuanTri/ChatLieu",
            "/QuanTri/MucDichSuDung",
            "/QuanTri/NhaCungCap",
            "/QuanTri/NguoiDung",
            "/QuanTri/TinhThanh",
            "/QuanTri/QuocGia",
            "/QuanTri/PhuongThucThanhToan",
            "/QuanTri/BaoCao",
            "/NhanVien/DonHang",
            $"/NhanVien/ChiTietDonHang/{orderId}",
        };
        foreach (var url in adminPages)
            await Check(admin, url);

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public async Task Pressing_enter_in_cart_updates_quantity_instead_of_removing_item()
    {
        var customer = app.NewClient();
        await customer.RegisterCustomerAsync();
        var first = await app.ProductIdAsync("Nón lá bài thơ Huế");
        var second = await app.ProductIdAsync("Hộp tre đan đựng trà");
        await customer.AddToCartAsync(first, 1);
        await customer.AddToCartAsync(second, 1);
        // Như trình duyệt: đổi số lượng rồi nhấn Enter -> gửi form với nút mặc định.
        var form = FormTrinhDuyet.Parse(await customer.GetStringAsync("/GioHang"), "form.cart-list").Set($"qty[{first}]", "3");
        var page = await customer.FollowAsync(await form.SubmitAsync(customer));
        Assert.Contains("Nón lá bài thơ Huế", page);
        Assert.Contains("Hộp tre đan đựng trà", page);
        Assert.Contains($"name=\"qty[{first}]\" value=\"3\"", page);

        // Nút Xóa riêng vẫn hoạt động.
        var removed = await customer.FollowAsync(await customer.PostFormAsync("/GioHang", $"/GioHang/Xoa/{second}"));
        Assert.DoesNotContain("Hộp tre đan đựng trà", removed);
    }
}

public sealed class KiemThuBoRaSoatForm
{
    [Fact]
    public void Detects_old_product_form_where_enter_deleted_the_image()
    {
        const string oldHtml = """
            <form action="/QuanTri/LuuSanPham" method="post"><input name="Stock" type="number" value="0">
            <button class="danger-link" formnovalidate formaction="/QuanTri/XoaAnh/26">Xóa</button>
            <button class="button button-dark">Lưu sản phẩm</button></form>
            """;
        Assert.Contains(RaSoatForm.EnterKeyTraps(oldHtml, "cũ"), p => p.Contains("Xóa"));

        const string fixedHtml = """
            <form action="/QuanTri/LuuSanPham" method="post"><input name="Stock" type="number" value="0">
            <button class="danger-link" form="image-actions" formaction="/QuanTri/XoaAnh/26">Xóa</button>
            <button class="button button-dark">Lưu sản phẩm</button></form><form id="image-actions" method="post"></form>
            """;
        Assert.Empty(RaSoatForm.EnterKeyTraps(fixedHtml, "mới"));
    }
}
