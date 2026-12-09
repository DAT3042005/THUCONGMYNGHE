using System.Net;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ThuCongMyNghe.Tests;

/// <summary>Mở trang, đọc form như trình duyệt, đổi một ô rồi lưu — bắt lỗi “sửa mà không lưu”.</summary>
[Collection("app")]
public sealed class BrowserFormTests(AppFactory app)
{
    private async Task<HttpClient> AdminAsync() { var c = app.NewClient(); await c.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword); return c; }

    private static async Task<string> SubmitOkAsync(HttpClient client, BrowserForm form)
    {
        var response = await form.SubmitAsync(client);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Redirect, $"Lưu không thành công ({(int)response.StatusCode}). Lỗi trên trang: {System.Text.RegularExpressions.Regex.Match(body, "<div class=\"form-error[^>]*>(.*?)</div>", System.Text.RegularExpressions.RegexOptions.Singleline).Groups[1].Value}");
        return await client.GetStringAsync(response.Headers.Location);
    }

    [Fact]
    public async Task Editing_existing_product_stock_saves()
    {
        var admin = await AdminAsync();
        // Sản phẩm giống hệt sản phẩm của người dùng: khối lượng 0, có chất liệu, có ảnh.
        var id = await app.WithDbAsync(async db =>
        {
            var p = new ThuCongMyNghe.Models.Product { Name = "Bát dừa " + Guid.NewGuid().ToString("N")[..5], CategoryId = await db.Categories.Select(c => c.Id).FirstAsync(), Price = 2000000, Stock = 0, Description = "làm gỗ của cây dừa", Size = "5X5", Weight = 0, Origin = "Việt Nam" };
            p.Images.Add(new() { Path = "/images/catalog/binh-son-mai.jpg", IsPrimary = true });
            p.Materials.Add(new() { Material = await db.Materials.FirstAsync() });
            db.Products.Add(p); await db.SaveChangesAsync(); return p.Id;
        });
        var form = BrowserForm.Parse(await admin.GetStringAsync($"/Admin/Product/{id}"), "form[action='/Admin/SaveProduct']").Set("Stock", "15");
        await SubmitOkAsync(admin, form);
        Assert.Equal(15, await app.WithDbAsync(db => db.Products.Where(p => p.Id == id).Select(p => p.Stock).SingleAsync()));
    }

    [Fact]
    public async Task Every_seeded_product_can_be_resaved_unchanged()
    {
        var admin = await AdminAsync();
        var ids = await app.WithDbAsync(db => db.Products.Select(p => p.Id).ToListAsync());
        foreach (var id in ids)
        {
            var before = await app.WithDbAsync(db => db.Products.AsNoTracking().SingleAsync(p => p.Id == id));
            var form = BrowserForm.Parse(await admin.GetStringAsync($"/Admin/Product/{id}"), "form[action='/Admin/SaveProduct']");
            await SubmitOkAsync(admin, form);
            var after = await app.WithDbAsync(db => db.Products.AsNoTracking().SingleAsync(p => p.Id == id));
            Assert.Equal((before.Price, before.Stock, before.Weight, before.Status, before.Name), (after.Price, after.Stock, after.Weight, after.Status, after.Name));
        }
    }
}
