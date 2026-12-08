using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

public sealed class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller
{
    [AllowAnonymous] public IActionResult Login(string? returnUrl = null) { ViewBag.ReturnUrl = returnUrl; return View(new LoginInput()); }
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginInput input, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl; if (!ModelState.IsValid) return View(input);
        var result = await signIn.PasswordSignInAsync(input.Email, input.Password, false, true);
        if (result.Succeeded) return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Shop");
        ModelState.AddModelError("", "Email hoặc mật khẩu không đúng."); return View(input);
    }
    [AllowAnonymous] public IActionResult Register() => View(new RegisterInput());
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = new ApplicationUser { UserName = input.Email, Email = input.Email, FullName = input.FullName, PhoneNumber = input.Phone, EmailConfirmed = true, LockoutEnabled = true };
        var result = await users.CreateAsync(user, input.Password);
        if (!result.Succeeded) { foreach (var error in result.Errors) ModelState.AddModelError("", error.Description); return View(input); }
        await users.AddToRoleAsync(user, "Customer"); await signIn.SignInAsync(user, false); return RedirectToAction("Index", "Shop");
    }
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction("Index", "Shop"); }
    [AllowAnonymous] public IActionResult Denied() => View();
    [Authorize] public async Task<IActionResult> Profile() { var user=await users.GetUserAsync(User);return View(new ProfileInput{FullName=user?.FullName??"",Phone=user?.PhoneNumber??"",Address=user?.Address}); }
    [Authorize,HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileInput input){if(!ModelState.IsValid)return View(input);var user=await users.GetUserAsync(User);if(user is null)return Challenge();user.FullName=input.FullName.Trim();user.PhoneNumber=input.Phone.Trim();user.Address=input.Address?.Trim();var result=await users.UpdateAsync(user);if(!result.Succeeded){foreach(var error in result.Errors)ModelState.AddModelError("",error.Description);return View(input);}TempData["Notice"]="Đã cập nhật thông tin tài khoản.";return RedirectToAction(nameof(Profile));}
}
