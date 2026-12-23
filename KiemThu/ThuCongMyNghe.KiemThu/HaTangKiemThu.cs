using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ThuCongMyNghe.DuLieu;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

/// <summary>
/// Chạy ứng dụng thật trên một database SQL Server tạm (tạo mới khi bắt đầu, xóa khi kết thúc).
/// Đổi máy chủ SQL bằng biến môi trường TEST_SQL_SERVER (mặc định .\SQLEXPRESS).
/// </summary>
public sealed class AppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Admin@12345";
    public const string Password = "Khach@12345";

    public AppFactory()
    {
        var server = Environment.GetEnvironmentVariable("TEST_SQL_SERVER") ?? @".\SQLEXPRESS";
        var database = "ThuCongMyNghe_Test_" + Guid.NewGuid().ToString("N")[..8];
        // Biến môi trường được ưu tiên hơn appsettings.json nên database thật không bị đụng tới.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", $"Server={server};Database={database};Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False");
        Environment.SetEnvironmentVariable("InitialAdmin__Email", AdminEmail);
        Environment.SetEnvironmentVariable("InitialAdmin__Password", AdminPassword);
    }

    public Task InitializeAsync() { _ = Server; return Task.CompletedTask; } // khởi động app => seed database

    async Task IAsyncLifetime.DisposeAsync()
    {
        using (var scope = Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureDeletedAsync();
        await base.DisposeAsync();
    }

    public HttpClient NewClient() => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

    public async Task<T> WithDbAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }
    public Task WithDbAsync(Func<ApplicationDbContext, Task> action) => WithDbAsync(async db => { await action(db); return 0; });

    public Task<int> ProductIdAsync(string name) => WithDbAsync(db => db.Products.Where(p => p.Name == name).Select(p => p.Id).SingleAsync());
    public Task<int> StockAsync(int productId) => WithDbAsync(db => db.Products.Where(p => p.Id == productId).Select(p => p.Stock).SingleAsync());
}

[CollectionDefinition("app")]
public sealed class AppCollection : ICollectionFixture<AppFactory>;

public static partial class Http
{
    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenRegex();

    public static async Task<string> GetTokenAsync(this HttpClient client, string pageUrl)
    {
        var html = await client.GetStringAsync(pageUrl);
        var match = TokenRegex().Match(html);
        Assert.True(match.Success, $"Không tìm thấy anti-forgery token trên {pageUrl}");
        return match.Groups[1].Value;
    }

    /// <summary>Lấy token từ trang chứa form rồi POST như trình duyệt.</summary>
    public static async Task<HttpResponseMessage> PostFormAsync(this HttpClient client, string pageUrl, string actionUrl, IEnumerable<KeyValuePair<string, string>> fields)
    {
        var token = await client.GetTokenAsync(pageUrl);
        var form = fields.Append(new("__RequestVerificationToken", token)).ToList();
        return await client.PostAsync(actionUrl, new FormUrlEncodedContent(form));
    }
    public static Task<HttpResponseMessage> PostFormAsync(this HttpClient client, string pageUrl, string actionUrl, object? fields = null) =>
        client.PostFormAsync(pageUrl, actionUrl, ToPairs(fields));

    public static async Task<string> FollowAsync(this HttpClient client, HttpResponseMessage response)
    {
        Assert.True(response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Found or HttpStatusCode.SeeOther, $"Mong đợi redirect nhưng nhận {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return await client.GetStringAsync(response.Headers.Location);
    }

    public static IEnumerable<KeyValuePair<string, string>> ToPairs(object? fields) =>
        fields?.GetType().GetProperties().Select(p => new KeyValuePair<string, string>(p.Name.Replace("__", "."), Convert.ToString(p.GetValue(fields), System.Globalization.CultureInfo.InvariantCulture) ?? "")) ?? [];

    public static async Task LoginAsync(this HttpClient client, string email, string password)
    {
        var response = await client.PostFormAsync("/TaiKhoan/DangNhap", "/TaiKhoan/DangNhap", new { Email = email, Password = password });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    public static async Task<string> RegisterCustomerAsync(this HttpClient client, string? name = null)
    {
        var email = $"kh{Guid.NewGuid():N}"[..14] + "@test.local";
        var response = await client.PostFormAsync("/TaiKhoan/DangKy", "/TaiKhoan/DangKy", new
        {
            FullName = name ?? "Khách Kiểm Thử",
            Email = email,
            Phone = "0912345678",
            Password = AppFactory.Password,
            ConfirmPassword = AppFactory.Password
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return email;
    }

    public static async Task AddToCartAsync(this HttpClient client, int productId, int qty = 1)
    {
        var response = await client.PostFormAsync("/", "/GioHang/Them", new { id = productId, qty });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [GeneratedRegex("data-province=\"\\d+\">\\s*<option value=\"(\\d+)\"")]
    private static partial Regex FirstWardRegex();

    /// <summary>Mã phường/xã đầu tiên trong ô chọn của trang đặt hàng.</summary>
    public static async Task<int> FirstWardIdAsync(this HttpClient client)
    {
        var match = FirstWardRegex().Match(await client.GetStringAsync("/GioHang/DatHang"));
        Assert.True(match.Success, "Trang đặt hàng không có phường/xã nào");
        return int.Parse(match.Groups[1].Value);
    }

    /// <summary>Đặt hàng giỏ hiện tại (COD), trả về mã đơn (MaDH).</summary>
    public static async Task<int> CheckoutAsync(this HttpClient client, string? note = null)
    {
        var wardId = await client.FirstWardIdAsync();
        var response = await client.PostFormAsync("/GioHang/DatHang", "/GioHang/DatHang", new
        {
            Customer__Name = "Người Nhận",
            Customer__Phone = "0912345678",
            Customer__WardId = wardId,
            Customer__Address = "12 Lê Lợi",
            Customer__PaymentMethodId = 1,
            Customer__Note = note ?? ""
        });
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!.ToString();
        Assert.Contains("/GioHang/ChiTietDonHang/", location);
        return int.Parse(location.Split("/GioHang/ChiTietDonHang/")[1]);
    }
}
