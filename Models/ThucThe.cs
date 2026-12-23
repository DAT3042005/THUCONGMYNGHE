using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ThuCongMyNghe.Models;

// NGUOI_DUNG: tài khoản đăng nhập (ASP.NET Identity) + các cột theo ERD.
public sealed class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    // TrangThaiTK: "Hoạt động" hoặc "Đã khóa".
    [Required, StringLength(20)]
    public string AccountStatus { get; set; } = AccountStatuses.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Kế thừa trong ERD: một người dùng có thể là KHACH_HANG và/hoặc NHAN_VIEN.
    public CustomerProfile? Customer { get; set; }
    public StaffProfile? Staff { get; set; }
}

public static class AccountStatuses
{
    public const string Active = "Hoạt động";
    public const string Locked = "Đã khóa";
}

// VAI_TRO: thêm cột MoTaVaiTro.
public sealed class ApplicationRole : IdentityRole
{
    public ApplicationRole() { }

    public ApplicationRole(string name)
        : base(name) { }

    [StringLength(100)]
    public string? Description { get; set; }
}

// KHACH_HANG: khóa chính MaND cũng là khóa ngoại tới NGUOI_DUNG.
public sealed class CustomerProfile
{
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public DateTime? DateOfBirth { get; set; }

    [StringLength(10)]
    public string? Gender { get; set; }
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    public ICollection<CustomerOrder> Orders { get; set; } = new List<CustomerOrder>();
}

// NHAN_VIEN: khóa chính MaND cũng là khóa ngoại tới NGUOI_DUNG.
public sealed class StaffProfile
{
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;

    [Required, StringLength(50)]
    public string Position { get; set; } = "Nhân viên bán hàng";
    public DateTime HiredAt { get; set; } = DateTime.Today;

    [Required, StringLength(20)]
    public string WorkStatus { get; set; } = "Đang làm việc";
    public ICollection<CustomerOrder> Orders { get; set; } = new List<CustomerOrder>();
}

// TINH_THANH
public sealed class Province
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    // LoaiDonViTinh: "Thành phố" hoặc "Tỉnh".
    [Required, StringLength(30)]
    public string Type { get; set; } = "Tỉnh";
    public ICollection<Ward> Wards { get; set; } = new List<Ward>();
    public string FullName => $"{Type} {Name}";
}

// PHUONG_XA: mỗi phường/xã thuộc một tỉnh/thành (quan hệ THUOC_TINH).
public sealed class Ward
{
    public int Id { get; set; }
    public int ProvinceId { get; set; }
    public Province Province { get; set; } = null!;

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    // LoaiDonViPhuong: "Phường", "Xã" hoặc "Đặc khu".
    [Required, StringLength(30)]
    public string Type { get; set; } = "Phường";
    public string FullName => $"{Type} {Name}";
}

// QUOC_GIA
public sealed class Country
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(10)]
    public string? IsoCode { get; set; }
}

// PHUONG_THUC_TT
public sealed class PaymentMethod
{
    // Mã cố định do hệ thống tạo sẵn.
    public const int Cod = 1;
    public const int BankTransfer = 2;

    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = "";

    [StringLength(100)]
    public string? Description { get; set; }
}

/// <summary>Ghép địa chỉ đầy đủ: "số nhà, đường, phường/xã, tỉnh/thành".</summary>
public static class AddressText
{
    public static string Join(string? street, Ward? ward) =>
        string.Join(
            ", ",
            new[] { street?.Trim(), ward?.FullName, ward?.Province?.FullName }.Where(x =>
                !string.IsNullOrWhiteSpace(x)
            )
        );
}

public sealed class ProductCategory
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(255)]
    public string? Description { get; set; }
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public sealed class Supplier
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(255)]
    public string? Address { get; set; }

    [StringLength(255)]
    public string? Note { get; set; }

    // THUOC_QG: bắt buộc một quốc gia.
    public int CountryId { get; set; }
    public Country Country { get; set; } = null!;

    // DAT_TAI: có thể không có phường/xã (nhà cung cấp nước ngoài).
    public int? WardId { get; set; }
    public Ward? Ward { get; set; }
    public ICollection<ProductSupplier> Products { get; set; } = new List<ProductSupplier>();
}

public sealed class Material
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(255)]
    public string? Description { get; set; }
    public ICollection<ProductMaterial> Products { get; set; } = new List<ProductMaterial>();
}

public sealed class UsagePurpose
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(255)]
    public string? Description { get; set; }
    public ICollection<ProductPurpose> Products { get; set; } = new List<ProductPurpose>();
}

public sealed class Product
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public ProductCategory Category { get; set; } = null!;

    [Required, StringLength(150)]
    public string Name { get; set; } = "";

    [StringLength(2000)]
    public string Description { get; set; } = "";

    [Range(0, 999999999)]
    public decimal Price { get; set; }

    [Range(0, 1000000)]
    public int Stock { get; set; }

    [StringLength(100)]
    public string? Size { get; set; }
    public decimal? Weight { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    [StringLength(100)]
    public string? Origin { get; set; }

    [StringLength(20)]
    public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    public ICollection<ProductMaterial> Materials { get; set; } = new List<ProductMaterial>();
    public ICollection<ProductPurpose> Purposes { get; set; } = new List<ProductPurpose>();
    public ICollection<ProductSupplier> Suppliers { get; set; } = new List<ProductSupplier>();
}

public sealed class CartItem
{
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal LineTotal => Product.Price * Quantity;
}

public sealed class ProductImage
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [Required, StringLength(255)]
    public string Path { get; set; } = "";
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
}

public sealed class ProductMaterial
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int MaterialId { get; set; }
    public Material Material { get; set; } = null!;
}

public sealed class ProductPurpose
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int PurposeId { get; set; }
    public UsagePurpose Purpose { get; set; } = null!;
}

public sealed class ProductSupplier
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
}

public sealed class CustomerOrder
{
    public int Id { get; set; }

    // DAT: mỗi đơn do đúng một khách hàng (KHACH_HANG) đặt.
    [Required]
    public string CustomerId { get; set; } = "";
    public CustomerProfile Customer { get; set; } = null!;

    // XU_LY: nhân viên (NHAN_VIEN) xử lý đơn, có thể chưa có.
    public string? StaffId { get; set; }
    public StaffProfile? Staff { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required, StringLength(30)]
    public string Status { get; set; } = "Chờ xác nhận";

    [StringLength(255)]
    public string? Note { get; set; }
    public decimal Total { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
    public Shipment? Shipment { get; set; }

    // Mã hiển thị cho khách, tạo từ MaDH (không lưu thành cột riêng).
    public string DisplayCode => $"DH{Id:D5}";
}

public sealed class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public CustomerOrder Order { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    [Required, StringLength(150)]
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public CustomerOrder Order { get; set; } = null!;

    // DUNG_PT: mỗi lần thanh toán dùng một phương thức (PHUONG_THUC_TT).
    public int PaymentMethodId { get; set; } = PaymentMethod.Cod;
    public PaymentMethod PaymentMethod { get; set; } = null!;

    [Required, StringLength(30)]
    public string Status { get; set; } = "Chưa thanh toán";
    public decimal Amount { get; set; }

    [StringLength(80)]
    public string? TransactionCode { get; set; }
    public DateTime? PaidAt { get; set; }
}

public sealed class Shipment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public CustomerOrder Order { get; set; } = null!;

    [Required, StringLength(100)]
    public string Recipient { get; set; } = "";

    [Required, StringLength(20)]
    public string Phone { get; set; } = "";

    // DiaChiGiao: số nhà, tên đường. Phường/xã và tỉnh/thành lấy qua MaPhuong.
    [Required, StringLength(255)]
    public string Address { get; set; } = "";

    // GIAO_DEN: phường/xã nhận hàng (đơn cũ trước khi có bảng PHUONG_XA thì để trống).
    public int? WardId { get; set; }
    public Ward? Ward { get; set; }
    public decimal Fee { get; set; }

    [StringLength(60)]
    public string? TrackingCode { get; set; }

    [Required, StringLength(30)]
    public string Status { get; set; } = "Chờ lấy hàng";
    public DateTime? SentAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string FullAddress => AddressText.Join(Address, Ward);
}

public sealed class CustomerInput
{
    [
        Required(ErrorMessage = "Vui lòng nhập họ tên."),
        StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")
    ]
    public string Name { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập số điện thoại."),
        RegularExpression(InputRules.PhonePattern, ErrorMessage = InputRules.PhoneMessage)
    ]
    public string Phone { get; set; } = "";

    // Chỉ dùng để lọc danh sách phường/xã trên form.
    public int? ProvinceId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn phường/xã.")]
    public int? WardId { get; set; }

    [
        Required(ErrorMessage = "Vui lòng nhập số nhà, tên đường."),
        StringLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự.")
    ]
    public string Address { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")]
    public int? PaymentMethodId { get; set; } = PaymentMethod.Cod;

    [StringLength(255, ErrorMessage = "Ghi chú tối đa 255 ký tự.")]
    public string? Note { get; set; }
}

public sealed class ProductInput
{
    [Required(ErrorMessage = "Thiếu mã sản phẩm.")]
    public int Id { get; set; }

    [
        Required(ErrorMessage = "Vui lòng nhập tên sản phẩm."),
        StringLength(150, ErrorMessage = "Tên sản phẩm tối đa 150 ký tự."),
        Display(Name = "tên sản phẩm")
    ]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn nhóm sản phẩm."), Display(Name = "nhóm sản phẩm")]
    public int CategoryId { get; set; }

    [
        Required(ErrorMessage = "Vui lòng nhập giá bán."),
        Range(0, 999999999, ErrorMessage = "Giá bán phải từ 0 đến 999.999.999₫."),
        Display(Name = "giá bán")
    ]
    public decimal Price { get; set; }

    [
        Required(ErrorMessage = "Vui lòng nhập số lượng tồn."),
        Range(0, 1000000, ErrorMessage = "Số lượng tồn phải từ 0 đến 1.000.000."),
        Display(Name = "số lượng tồn")
    ]
    public int Stock { get; set; }

    [
        Required(ErrorMessage = "Vui lòng nhập mô tả."),
        StringLength(2000, ErrorMessage = "Mô tả tối đa 2000 ký tự."),
        Display(Name = "mô tả")
    ]
    public string Description { get; set; } = "";

    [StringLength(100, ErrorMessage = "Kích thước tối đa 100 ký tự."), Display(Name = "kích thước")]
    public string? Size { get; set; }

    [
        Range(0, 999999, ErrorMessage = "Khối lượng phải từ 0 đến 999.999 kg."),
        Display(Name = "khối lượng")
    ]
    public decimal? Weight { get; set; }

    [StringLength(100, ErrorMessage = "Xuất xứ tối đa 100 ký tự."), Display(Name = "xuất xứ")]
    public string? Origin { get; set; }

    [StringLength(300, ErrorMessage = "Chất liệu tối đa 300 ký tự."), Display(Name = "chất liệu")]
    public string? MaterialNames { get; set; }
    public int[]? PurposeIds { get; set; } = [];
    public int[]? SupplierIds { get; set; } = [];

    [
        Required(ErrorMessage = "Vui lòng chọn trạng thái sản phẩm."),
        RegularExpression("^(Active|Hidden)$", ErrorMessage = "Trạng thái sản phẩm không hợp lệ.")
    ]
    public string Status { get; set; } = "Active";
    public List<IFormFile>? ImageFiles { get; set; } = [];
}

public static class ShopRules
{
    public const decimal FreeShippingThreshold = 1_000_000m;
    public const decimal StandardShippingFee = 30_000m;

    public static decimal ShippingFee(decimal subtotal) =>
        subtotal <= 0 || subtotal >= FreeShippingThreshold ? 0 : StandardShippingFee;
}

public sealed class ChangePasswordInput
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại."), DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập mật khẩu mới."),
        MinLength(8, ErrorMessage = "Mật khẩu mới cần ít nhất 8 ký tự."),
        DataType(DataType.Password)
    ]
    public string NewPassword { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới."),
        Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu nhập lại không khớp."),
        DataType(DataType.Password)
    ]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class CreateUserInput
{
    [
        Required(ErrorMessage = "Vui lòng nhập họ tên."),
        StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")
    ]
    public string FullName { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập email."),
        EmailAddress(ErrorMessage = "Email chưa hợp lệ.")
    ]
    public string Email { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập số điện thoại."),
        RegularExpression(InputRules.PhonePattern, ErrorMessage = InputRules.PhoneMessage)
    ]
    public string Phone { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập mật khẩu."),
        MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự."),
        DataType(DataType.Password)
    ]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn vai trò.")]
    public string Role { get; set; } = "Employee";

    // ChucVu của NHAN_VIEN (khi vai trò là Admin hoặc Employee).
    [StringLength(50, ErrorMessage = "Chức vụ tối đa 50 ký tự.")]
    public string? Position { get; set; }
}

public static class InputRules
{
    // Dùng chung cho đăng ký, hồ sơ, đặt hàng và tạo tài khoản: 9–16 ký tự gồm số, khoảng trắng, + ( ) . -
    public const string PhonePattern = @"^[0-9+\s().-]{9,16}$";
    public const string PhoneMessage = "Số điện thoại chưa hợp lệ (9–16 chữ số).";
}

public sealed class LoginInput
{
    [
        Required(ErrorMessage = "Vui lòng nhập email."),
        EmailAddress(ErrorMessage = "Email chưa đúng định dạng."),
        Display(Name = "Email")
    ]
    public string Email { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập mật khẩu."),
        DataType(DataType.Password),
        Display(Name = "Mật khẩu")
    ]
    public string Password { get; set; } = "";
}

public sealed class RegisterInput
{
    [
        Required(ErrorMessage = "Vui lòng nhập họ và tên."),
        StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự."),
        Display(Name = "Họ và tên")
    ]
    public string FullName { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập email."),
        EmailAddress(ErrorMessage = "Email chưa đúng định dạng (ví dụ: ten@gmail.com)."),
        StringLength(256, ErrorMessage = "Email quá dài."),
        Display(Name = "Email")
    ]
    public string Email { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập số điện thoại."),
        RegularExpression(InputRules.PhonePattern, ErrorMessage = InputRules.PhoneMessage),
        Display(Name = "Số điện thoại")
    ]
    public string Phone { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập mật khẩu."),
        MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự."),
        DataType(DataType.Password),
        Display(Name = "Mật khẩu")
    ]
    public string Password { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập lại mật khẩu."),
        Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại không khớp."),
        DataType(DataType.Password),
        Display(Name = "Nhập lại mật khẩu")
    ]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class ProfileInput
{
    [
        Required(ErrorMessage = "Vui lòng nhập họ và tên."),
        StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự."),
        Display(Name = "Họ và tên")
    ]
    public string FullName { get; set; } = "";

    [
        Required(ErrorMessage = "Vui lòng nhập số điện thoại."),
        RegularExpression(InputRules.PhonePattern, ErrorMessage = InputRules.PhoneMessage),
        Display(Name = "Số điện thoại")
    ]
    public string Phone { get; set; } = "";

    // Thông tin riêng của KHACH_HANG.
    [DataType(DataType.Date), Display(Name = "Ngày sinh")]
    public DateTime? DateOfBirth { get; set; }

    [
        RegularExpression("^(Nam|Nữ|Khác)$", ErrorMessage = "Giới tính không hợp lệ."),
        Display(Name = "Giới tính")
    ]
    public string? Gender { get; set; }
}
