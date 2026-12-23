using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

/// <summary>Gửi form thêm sản phẩm y như trình duyệt: multipart, đủ mọi ô, có chọn nhiều và tải ảnh.</summary>
[Collection("app")]
public sealed class KiemThuFormSanPham(AppFactory app)
{
    private static readonly byte[] TinyPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private static List<string> OptionValues(string html, string select) =>
        Regex.Matches(Regex.Match(html, $"<select[^>]*name=\"{select}\"[^>]*>(.*?)</select>", RegexOptions.Singleline).Groups[1].Value, "value=\"(\\d+)\"").Select(m => m.Groups[1].Value).ToList();

    private async Task<(HttpClient Admin, string Html)> OpenFormAsync()
    {
        var admin = app.NewClient();
        await admin.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword);
        var html = await admin.GetStringAsync("/QuanTri/SanPham");
        return (admin, html);
    }

    private static MultipartFormDataContent Form(string html, IEnumerable<(string Key, string Value)> fields, (string Name, byte[] Bytes)? image)
    {
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        var form = new MultipartFormDataContent { { new StringContent(token), "__RequestVerificationToken" } };
        foreach (var (key, value) in fields) form.Add(new StringContent(value), key);
        // Trình duyệt luôn gửi ô file, kể cả khi không chọn ảnh (tên rỗng, 0 byte).
        var file = new ByteArrayContent(image?.Bytes ?? []);
        file.Headers.ContentType = new MediaTypeHeaderValue(image is null ? "application/octet-stream" : "image/png");
        file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"ImageFiles\"", FileName = $"\"{image?.Name ?? ""}\"" };
        form.Add(file);
        return form;
    }

    [Fact]
    public async Task Admin_can_add_product_with_all_fields_tags_and_image()
    {
        var (admin, html) = await OpenFormAsync();
        Assert.Contains("name=\"MaterialNames\"", html);
        Assert.Contains("data-material=\"Gỗ hương\"", html); // gợi ý chất liệu có sẵn
        Assert.DoesNotContain("data-val-required=\"The ", html); // không còn ô bắt buộc tiếng Anh/ẩn
        var category = OptionValues(html, "CategoryId").First();
        var newMaterial = "Gỗ dừa " + Guid.NewGuid().ToString("N")[..4];
        var purpose = OptionValues(html, "PurposeIds").First();
        var supplier = OptionValues(html, "SupplierIds").First();
        var name = "Khay mây kiểm thử " + Guid.NewGuid().ToString("N")[..6];

        var fields = new List<(string, string)>
        {
            ("Id", "0"), ("Name", name), ("CategoryId", category), ("Status", "Active"), ("Price", "450000"), ("Stock", "12"),
            ("Description", "Khay mây đan tay, dùng bày trà."), ("Size", "30 x 20 cm"), ("Weight", "0.6"), ("Origin", "Phú Vinh"),
            ("PurposeIds", purpose), ("SupplierIds", supplier),
        };
        fields.Add(("MaterialNames", $"  gỗ HƯƠNG ,{newMaterial}, Gỗ hương ")); // trùng + khác hoa thường + thừa khoảng trắng

        var response = await admin.PostAsync("/QuanTri/LuuSanPham", Form(html, fields, ("khay.png", TinyPng)));
        Assert.Contains("Đã lưu sản phẩm", await admin.FollowAsync(response));

        var product = await app.WithDbAsync(db => db.Products.Include(p => p.Materials).Include(p => p.Purposes).Include(p => p.Suppliers).Include(p => p.Images).SingleAsync(p => p.Name == name));
        Assert.Equal(450000m, product.Price);
        Assert.Equal(12, product.Stock);
        Assert.Equal(0.6m, product.Weight);
        Assert.Equal("Phú Vinh", product.Origin);
        Assert.Equal(2, product.Materials.Count);
        Assert.Equal(1, await app.WithDbAsync(db => db.Materials.CountAsync(m => m.Name == "Gỗ hương"))); // dùng lại, không tạo trùng
        Assert.True(await app.WithDbAsync(db => db.Materials.AnyAsync(m => m.Name == newMaterial))); // chất liệu mới được tạo
        var editForm = await admin.GetStringAsync($"/QuanTri/SanPham/{product.Id}");
        Assert.Matches($"name=\"MaterialNames\"[^>]*value=\"(Gỗ dừa[^\"]*, Gỗ hương|Gỗ hương, Gỗ dừa[^\"]*)\"", editForm);
        // Sửa lại: giữ 1 chất liệu cũ, bỏ chất liệu kia.
        var editFields = fields.Where(f => f.Item1 != "MaterialNames" && f.Item1 != "Id").Append(("Id", product.Id.ToString())).Append(("MaterialNames", "Gỗ hương")).ToList();
        Assert.Contains("Đã lưu sản phẩm", await admin.FollowAsync(await admin.PostAsync("/QuanTri/LuuSanPham", Form(editForm, editFields, null))));
        Assert.Equal(["Gỗ hương"], await app.WithDbAsync(db => db.ProductMaterials.Where(x => x.ProductId == product.Id).Select(x => x.Material.Name).ToListAsync()));
        Assert.Single(product.Purposes);
        Assert.Single(product.Suppliers);
        var image = Assert.Single(product.Images);
        Assert.True(image.IsPrimary);

        var shop = app.NewClient();
        Assert.Contains(name, await shop.GetStringAsync($"/CuaHang/SanPham/{product.Id}"));
        Assert.Equal(HttpStatusCode.OK, (await shop.GetAsync(image.Path)).StatusCode);

        await admin.PostFormAsync("/QuanTri/DanhSachSanPham", "/QuanTri/XoaSanPham", new { id = product.Id }); // dọn ảnh đã tải lên
    }

    [Fact]
    public async Task Admin_can_add_product_with_only_required_fields_and_no_image()
    {
        var (admin, html) = await OpenFormAsync();
        var name = "Sản phẩm tối giản " + Guid.NewGuid().ToString("N")[..6];
        var fields = new List<(string, string)>
        {
            ("Id", "0"), ("Name", name), ("CategoryId", OptionValues(html, "CategoryId").First()), ("Status", "Hidden"),
            ("Price", "0"), ("Stock", "0"), ("Description", "Mô tả ngắn"), ("Size", ""), ("Weight", ""), ("Origin", ""),
        };
        Assert.Contains("Đã lưu sản phẩm", await admin.FollowAsync(await admin.PostAsync("/QuanTri/LuuSanPham", Form(html, fields, null))));
        var product = await app.WithDbAsync(db => db.Products.Include(p => p.Images).SingleAsync(p => p.Name == name));
        Assert.Equal("Hidden", product.Status);
        Assert.Null(product.Weight);
        Assert.Empty(product.Images);
        await admin.PostFormAsync("/QuanTri/DanhSachSanPham", "/QuanTri/XoaSanPham", new { id = product.Id });
    }

    [Fact]
    public async Task Fake_image_is_rejected_and_form_keeps_selections()
    {
        var (admin, html) = await OpenFormAsync();
        var material = "Tre ngâm bùn";
        var name = "Ảnh giả " + Guid.NewGuid().ToString("N")[..6];
        var fields = new List<(string, string)>
        {
            ("Id", "0"), ("Name", name), ("CategoryId", OptionValues(html, "CategoryId").First()), ("Status", "Active"),
            ("Price", "1000"), ("Stock", "1"), ("Description", "x"), ("MaterialNames", material),
        };
        var response = await admin.PostAsync("/QuanTri/LuuSanPham", Form(html, fields, ("virus.png", "not an image"u8.ToArray())));
        var page = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Chỉ nhận ảnh JPG, PNG hoặc WEBP hợp lệ.", page);
        Assert.Contains($"value=\"{material}\"", page); // giữ chữ đã ghi
        Assert.False(await app.WithDbAsync(db => db.Materials.AnyAsync(m => m.Name == material))); // không tạo chất liệu khi form lỗi
        Assert.False(await app.WithDbAsync(db => db.Products.AnyAsync(p => p.Name == name)));
    }
}
