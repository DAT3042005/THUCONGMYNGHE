using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ThuCongMyNghe.Tests;

[Collection("app")]
public sealed class RegistrationTests(AppFactory app)
{
    // Các cụm tiếng Anh mặc định của ASP.NET Core / Identity không được xuất hiện.
    private static readonly string[] EnglishFragments = ["field is required", "is not valid", "is invalid", "Passwords must", "is already taken", "must be a string", "do not match", "The value", "minimum length"];

    private static List<string> Errors(string html)
    {
        var box = Regex.Match(html, "<div class=\"form-error validation-summary-errors\"[^>]*>(.*?)</div>", RegexOptions.Singleline);
        return box.Success ? Regex.Matches(box.Groups[1].Value, "<li>(.*?)</li>").Select(m => WebUtility.HtmlDecode(m.Groups[1].Value)).ToList() : [];
    }

    private async Task<(HttpStatusCode Status, List<string> Errors, string Html)> RegisterAsync(HttpClient client, object form)
    {
        var response = await client.PostFormAsync("/Account/Register", "/Account/Register", form);
        var html = await response.Content.ReadAsStringAsync();
        foreach (var english in EnglishFragments) Assert.DoesNotContain(english, html, StringComparison.OrdinalIgnoreCase);
        return (response.StatusCode, Errors(html), html);
    }

    private static object Form(string? fullName = "Phạm Thu Hà", string? email = null, string? phone = "0912345678", string? password = AppFactory.Password, string? confirm = null) =>
        new { FullName = fullName ?? "", Email = email ?? $"dk{Guid.NewGuid():N}"[..12] + "@test.local", Phone = phone ?? "", Password = password ?? "", ConfirmPassword = confirm ?? password ?? "" };

    [Fact]
    public async Task Empty_form_shows_every_required_message_in_vietnamese()
    {
        var (status, errors, _) = await RegisterAsync(app.NewClient(), new { FullName = "", Email = "", Phone = "", Password = "", ConfirmPassword = "" });
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Vui lòng nhập họ và tên.", errors);
        Assert.Contains("Vui lòng nhập email.", errors);
        Assert.Contains("Vui lòng nhập số điện thoại.", errors);
        Assert.Contains("Vui lòng nhập mật khẩu.", errors);
        Assert.Contains("Vui lòng nhập lại mật khẩu.", errors);
    }

    [Fact]
    public async Task Invalid_email_phone_and_mismatched_password_are_explained()
    {
        var (_, errors, _) = await RegisterAsync(app.NewClient(), Form(email: "khong-phai-email", phone: "abc", confirm: "Khac@12345"));
        Assert.Contains(errors, e => e.StartsWith("Email chưa đúng định dạng"));
        Assert.Contains("Số điện thoại chưa hợp lệ (9–16 chữ số).", errors);
        Assert.Contains("Mật khẩu nhập lại không khớp.", errors);
    }

    [Fact]
    public async Task Weak_password_lists_each_missing_rule_in_vietnamese()
    {
        var (_, errors, _) = await RegisterAsync(app.NewClient(), Form(password: "abcdefgh"));
        Assert.Contains("Mật khẩu phải có ít nhất một chữ hoa (A–Z).", errors);
        Assert.Contains("Mật khẩu phải có ít nhất một chữ số (0–9).", errors);
        Assert.Contains(errors, e => e.StartsWith("Mật khẩu phải có ít nhất một ký tự đặc biệt"));
        var (_, shortErrors, _) = await RegisterAsync(app.NewClient(), Form(password: "Ab@1"));
        Assert.Contains("Mật khẩu phải có ít nhất 8 ký tự.", shortErrors);
    }

    [Fact]
    public async Task Duplicate_email_is_reported_once_in_vietnamese()
    {
        var email = await app.NewClient().RegisterCustomerAsync();
        var (status, errors, _) = await RegisterAsync(app.NewClient(), Form(email: email));
        Assert.Equal(HttpStatusCode.OK, status);
        var error = Assert.Single(errors);
        Assert.Equal($"Email “{email}” đã được đăng ký. Vui lòng đăng nhập hoặc dùng email khác.", error);
    }

    [Fact]
    public async Task Email_with_spaces_is_trimmed_and_user_is_signed_in()
    {
        var email = $"tr{Guid.NewGuid():N}"[..12] + "@test.local";
        var client = app.NewClient();
        var response = await client.PostFormAsync("/Account/Register", "/Account/Register", Form(email: "  " + email + "  ", fullName: "  Võ Minh Khôi  "));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var user = await app.WithDbAsync(db => db.Users.SingleAsync(u => u.Email == email));
        Assert.Equal("Võ Minh Khôi", user.FullName);
        Assert.Contains("Chào mừng bạn đến với Mộc Việt", await client.FollowAsync(response));
        // Đã đăng nhập thì không vào lại trang đăng ký / đăng nhập.
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Account/Register")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Account/Login")).StatusCode);
        await app.NewClient().LoginAsync(email, AppFactory.Password);
    }

    [Fact]
    public async Task Register_page_shows_password_rules_and_no_empty_error_box()
    {
        var html = await app.NewClient().GetStringAsync("/Account/Register");
        Assert.Contains("Ít nhất 8 ký tự, gồm chữ hoa, chữ thường, chữ số và ký tự đặc biệt", html);
        Assert.Contains("form-error validation-summary-valid", html); // CSS ẩn hộp này khi chưa có lỗi
        Assert.Empty(Errors(html));
    }

    [Fact]
    public async Task Login_and_profile_errors_are_vietnamese()
    {
        var login = await app.NewClient().PostFormAsync("/Account/Login", "/Account/Login", new { Email = "", Password = "" });
        var loginErrors = Errors(await login.Content.ReadAsStringAsync());
        Assert.Contains("Vui lòng nhập email.", loginErrors);
        Assert.Contains("Vui lòng nhập mật khẩu.", loginErrors);

        var client = app.NewClient();
        await client.RegisterCustomerAsync();
        var profile = await client.PostFormAsync("/Account/Profile", "/Account/Profile", new { FullName = "", Phone = "12", Address = "" });
        var profileErrors = Errors(await profile.Content.ReadAsStringAsync());
        Assert.Contains("Vui lòng nhập họ và tên.", profileErrors);
        Assert.Contains("Số điện thoại chưa hợp lệ (9–16 chữ số).", profileErrors);
    }

    [Fact]
    public async Task Admin_product_form_errors_are_vietnamese()
    {
        var admin = app.NewClient();
        await admin.LoginAsync(AppFactory.AdminEmail, AppFactory.AdminPassword);
        var response = await admin.PostFormAsync("/Admin/Product", "/Admin/SaveProduct", new { Id = 0, Name = "", CategoryId = "", Price = "abc", Stock = "-1", Status = "Active" });
        var html = await response.Content.ReadAsStringAsync();
        var errors = Errors(html);
        Assert.Contains("Vui lòng nhập tên sản phẩm.", errors);
        Assert.Contains("Vui lòng chọn nhóm sản phẩm.", errors);
        Assert.Contains("Giá trị “abc” của giá bán không hợp lệ.", errors);
        Assert.Contains("Số lượng tồn phải từ 0 đến 1.000.000.", errors);
        foreach (var english in EnglishFragments) Assert.DoesNotContain(english, html, StringComparison.OrdinalIgnoreCase);
    }
}
