using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ThuCongMyNghe.DuLieu;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

public sealed class TaiKhoanController(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    ApplicationDbContext db
) : Controller
{
    [AllowAnonymous]
    public IActionResult DangNhap(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToLocal(returnUrl);
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginInput());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> DangNhap(LoginInput input, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
            return View(input);
        var result = await signIn.PasswordSignInAsync(
            input.Email!.Trim(),
            input.Password,
            false,
            true
        );
        if (result.Succeeded)
            return RedirectToLocal(returnUrl);
        ModelState.AddModelError(
            "",
            result.IsLockedOut
                ? "Tài khoản đang bị khóa. Vui lòng thử lại sau hoặc liên hệ quản trị viên."
                : "Email hoặc mật khẩu không đúng."
        );
        return View(input);
    }

    [AllowAnonymous]
    public IActionResult DangKy(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToLocal(returnUrl);
        ViewBag.ReturnUrl = returnUrl;
        return View(new RegisterInput());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> DangKy(RegisterInput input, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        input.Email = input.Email?.Trim() ?? "";
        if (!ModelState.IsValid)
            return View(input);
        var user = new ApplicationUser
        {
            UserName = input.Email,
            Email = input.Email,
            FullName = input.FullName.Trim(),
            PhoneNumber = input.Phone.Trim(),
            EmailConfirmed = true,
            LockoutEnabled = true,
        };
        var result = await users.CreateAsync(user, input.Password);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(input);
        }
        await users.AddToRoleAsync(user, "Customer");
        // Tài khoản đăng ký từ trang web là một KHACH_HANG.
        await HoSoNguoiDung.EnsureCustomerAsync(db, user.Id);
        await db.SaveChangesAsync();
        await signIn.SignInAsync(user, false);
        TempData["Notice"] = "Chào mừng bạn đến với Mộc Việt!";
        return RedirectToLocal(returnUrl);
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> DangXuat()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "CuaHang");
    }

    [AllowAnonymous]
    public IActionResult KhongCoQuyen() => View();

    [Authorize]
    public async Task<IActionResult> HoSo()
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
            return Challenge();
        var customer = await db.Customers.FindAsync(user.Id);
        ViewBag.Email = user.Email;
        ViewBag.IsCustomer = customer is not null;
        return View(
            new ProfileInput
            {
                FullName = user.FullName,
                Phone = user.PhoneNumber ?? "",
                DateOfBirth = customer?.DateOfBirth,
                Gender = customer?.Gender,
            }
        );
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HoSo(ProfileInput input)
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
            return Challenge();
        var customer = await db.Customers.FindAsync(user.Id);
        ViewBag.Email = user.Email;
        ViewBag.IsCustomer = customer is not null;
        if (
            input.DateOfBirth is { } birthday
            && (birthday > DateTime.Today || birthday.Year < 1900)
        )
            ModelState.AddModelError(nameof(input.DateOfBirth), "Ngày sinh không hợp lệ.");
        if (!ModelState.IsValid)
            return View(input);
        user.FullName = input.FullName.Trim();
        user.PhoneNumber = input.Phone.Trim();
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(input);
        }
        // NgaySinh, GioiTinh nằm ở bảng KHACH_HANG.
        if (customer is not null)
        {
            customer.DateOfBirth = input.DateOfBirth?.Date;
            customer.Gender = string.IsNullOrWhiteSpace(input.Gender) ? null : input.Gender;
            await db.SaveChangesAsync();
        }
        TempData["Notice"] = "Đã cập nhật thông tin tài khoản.";
        return RedirectToAction(nameof(HoSo));
    }

    [Authorize]
    public IActionResult DoiMatKhau() => View(new ChangePasswordInput());

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiMatKhau(ChangePasswordInput input)
    {
        if (!ModelState.IsValid)
            return View(input);
        var user = await users.GetUserAsync(User);
        if (user is null)
            return Challenge();
        var result = await users.ChangePasswordAsync(
            user,
            input.CurrentPassword,
            input.NewPassword
        );
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(new ChangePasswordInput());
        }
        await signIn.RefreshSignInAsync(user);
        TempData["Notice"] = "Đã đổi mật khẩu.";
        return RedirectToAction(nameof(HoSo));
    }

    private IActionResult RedirectToLocal(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "CuaHang");

    // Email cũng là tên đăng nhập nên Identity có thể báo trùng hai lần cùng một ý; chỉ hiện mỗi thông báo một lần.
    private void AddErrors(IdentityResult result)
    {
        foreach (var description in result.Errors.Select(e => e.Description).Distinct())
            ModelState.AddModelError("", description);
    }
}
