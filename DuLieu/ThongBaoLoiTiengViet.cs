using Microsoft.AspNetCore.Identity;

namespace ThuCongMyNghe.DuLieu;

/// <summary>Thông báo lỗi tiếng Việt cho ASP.NET Core Identity (đăng ký, đổi mật khẩu, tạo tài khoản…).</summary>
public sealed class ThongBaoLoiTiengViet : IdentityErrorDescriber
{
    private static IdentityError E(string code, string description) =>
        new() { Code = code, Description = description };

    public override IdentityError DefaultError() =>
        E(nameof(DefaultError), "Đã xảy ra lỗi không xác định. Vui lòng thử lại.");

    public override IdentityError ConcurrencyFailure() =>
        E(
            nameof(ConcurrencyFailure),
            "Dữ liệu vừa được thay đổi ở nơi khác. Vui lòng tải lại trang và thử lại."
        );

    public override IdentityError PasswordMismatch() =>
        E(nameof(PasswordMismatch), "Mật khẩu hiện tại không đúng.");

    public override IdentityError InvalidToken() =>
        E(nameof(InvalidToken), "Mã xác thực không hợp lệ hoặc đã hết hạn.");

    public override IdentityError RecoveryCodeRedemptionFailed() =>
        E(nameof(RecoveryCodeRedemptionFailed), "Mã khôi phục không hợp lệ.");

    public override IdentityError LoginAlreadyAssociated() =>
        E(
            nameof(LoginAlreadyAssociated),
            "Tài khoản đăng nhập này đã được liên kết với người dùng khác."
        );

    // Tên đăng nhập chính là email nên thông báo nói về email cho dễ hiểu.
    public override IdentityError InvalidUserName(string? userName) =>
        E(nameof(InvalidUserName), $"Email “{userName}” chứa ký tự không hợp lệ.");

    public override IdentityError InvalidEmail(string? email) =>
        E(nameof(InvalidEmail), $"Email “{email}” không hợp lệ.");

    public override IdentityError DuplicateUserName(string userName) =>
        E(
            nameof(DuplicateUserName),
            $"Email “{userName}” đã được đăng ký. Vui lòng đăng nhập hoặc dùng email khác."
        );

    public override IdentityError DuplicateEmail(string email) =>
        E(
            nameof(DuplicateEmail),
            $"Email “{email}” đã được đăng ký. Vui lòng đăng nhập hoặc dùng email khác."
        );

    public override IdentityError InvalidRoleName(string? role) =>
        E(nameof(InvalidRoleName), $"Tên vai trò “{role}” không hợp lệ.");

    public override IdentityError DuplicateRoleName(string role) =>
        E(nameof(DuplicateRoleName), $"Vai trò “{role}” đã tồn tại.");

    public override IdentityError UserAlreadyHasPassword() =>
        E(nameof(UserAlreadyHasPassword), "Tài khoản đã có mật khẩu.");

    public override IdentityError UserLockoutNotEnabled() =>
        E(nameof(UserLockoutNotEnabled), "Tài khoản này không hỗ trợ khóa.");

    public override IdentityError UserAlreadyInRole(string role) =>
        E(nameof(UserAlreadyInRole), $"Tài khoản đã có vai trò “{role}”.");

    public override IdentityError UserNotInRole(string role) =>
        E(nameof(UserNotInRole), $"Tài khoản không có vai trò “{role}”.");

    public override IdentityError PasswordTooShort(int length) =>
        E(nameof(PasswordTooShort), $"Mật khẩu phải có ít nhất {length} ký tự.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        E(
            nameof(PasswordRequiresUniqueChars),
            $"Mật khẩu phải có ít nhất {uniqueChars} ký tự khác nhau."
        );

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        E(
            nameof(PasswordRequiresNonAlphanumeric),
            "Mật khẩu phải có ít nhất một ký tự đặc biệt (ví dụ: @ # ! $)."
        );

    public override IdentityError PasswordRequiresDigit() =>
        E(nameof(PasswordRequiresDigit), "Mật khẩu phải có ít nhất một chữ số (0–9).");

    public override IdentityError PasswordRequiresLower() =>
        E(nameof(PasswordRequiresLower), "Mật khẩu phải có ít nhất một chữ thường (a–z).");

    public override IdentityError PasswordRequiresUpper() =>
        E(nameof(PasswordRequiresUpper), "Mật khẩu phải có ít nhất một chữ hoa (A–Z).");
}
