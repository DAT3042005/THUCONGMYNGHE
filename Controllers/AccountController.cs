using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

public sealed class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller
{
    [AllowAnonymous] public IActionResult Login(string? returnUrl = null) { if (User.Identity?.IsAuthenticated == true) return RedirectToLocal(returnUrl); ViewBag.ReturnUrl = returnUrl; return View(new LoginInput()); }
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginInput input, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl; if (!ModelState.IsValid) return View(input);
        var result = await signIn.PasswordSignInAsync(input.Email!.Trim(), input.Password, false, true);
        if (result.Succeeded) return RedirectToLocal(returnUrl);
        ModelState.AddModelError("", result.IsLockedOut ? "Tài khoản đang bị khóa. Vui lòng thử lại sau hoặc liên hệ quản trị viên." : "Email hoặc mật khẩu không đúng.");
        return View(input);
    }
    [AllowAnonymous] public IActionResult Register(string? returnUrl = null) { if (User.Identity?.IsAuthenticated == true) return RedirectToLocal(returnUrl); ViewBag.ReturnUrl = returnUrl; return View(new RegisterInput()); }
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterInput input, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        input.Email = input.Email?.Trim() ?? "";
        if (!ModelState.IsValid) return View(input);
        var user = new ApplicationUser { UserName = input.Email, Email = input.Email, FullName = input.FullName.Trim(), PhoneNumber = input.Phone.Trim(), EmailConfirmed = true, LockoutEnabled = true };
        var result = await users.CreateAsync(user, input.Password);
        if (!result.Succeeded) { AddErrors(result); return View(input); }
        await users.AddToRoleAsync(user, "Customer"); await signIn.SignInAsync(user, false);
        TempData["Notice"] = "Chào mừng bạn đến với Mộc Việt!";
        return RedirectToLocal(returnUrl);
    }
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction("Index", "Shop"); }
    [AllowAnonymous] public IActionResult Denied() => View();
    [Authorize] public async Task<IActionResult> Profile() { var user = await users.GetUserAsync(User); ViewBag.Email = user?.Email; return View(new ProfileInput { FullName = user?.FullName ?? "", Phone = user?.PhoneNumber ?? "", Address = user?.Address }); }
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileInput input)
    {
        var user = await users.GetUserAsync(User); if (user is null) return Challenge();
        ViewBag.Email = user.Email;
        if (!ModelState.IsValid) return View(input);
        user.FullName = input.FullName.Trim(); user.PhoneNumber = input.Phone.Trim(); user.Address = input.Address?.Trim();
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) { AddErrors(result); return View(input); }
        TempData["Notice"] = "Đã cập nhật thông tin tài khoản."; return RedirectToAction(nameof(Profile));
    }
    [Authorize] public IActionResult ChangePassword() => View(new ChangePasswordInput());
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = await users.GetUserAsync(User); if (user is null) return Challenge();
        var result = await users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(new ChangePasswordInput());
        }
        await signIn.RefreshSignInAsync(user);
        TempData["Notice"] = "Đã đổi mật khẩu."; return RedirectToAction(nameof(Profile));
    }

    private IActionResult RedirectToLocal(string? returnUrl) => Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Shop");

    // Email cũng là tên đăng nhập nên Identity có thể báo trùng hai lần cùng một ý; chỉ hiện mỗi thông báo một lần.
    private void AddErrors(IdentityResult result)
    {
        foreach (var description in result.Errors.Select(e => e.Description).Distinct()) ModelState.AddModelError("", description);
    }
}
