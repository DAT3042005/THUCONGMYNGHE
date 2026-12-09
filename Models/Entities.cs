using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ThuCongMyNghe.Models;

public sealed class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [StringLength(255)] public string? Address { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ProductCategory
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [StringLength(255)] public string? Description { get; set; }
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public sealed class Supplier
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [StringLength(100)] public string? Email { get; set; }
    [StringLength(20)] public string? Phone { get; set; }
    [StringLength(255)] public string? Address { get; set; }
    public ICollection<ProductSupplier> Products { get; set; } = new List<ProductSupplier>();
}

public sealed class Material
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    public ICollection<ProductMaterial> Products { get; set; } = new List<ProductMaterial>();
}

public sealed class UsagePurpose
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    public ICollection<ProductPurpose> Products { get; set; } = new List<ProductPurpose>();
}

public sealed class Product
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public ProductCategory Category { get; set; } = null!;
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [StringLength(2000)] public string Description { get; set; } = "";
    [Range(0, 999999999)] public decimal Price { get; set; }
    [Range(0, 1000000)] public int Stock { get; set; }
    [StringLength(100)] public string? Size { get; set; }
    public decimal? Weight { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
    [StringLength(100)] public string? Origin { get; set; }
    [StringLength(20)] public string Status { get; set; } = "Active";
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
    [Required, StringLength(255)] public string Path { get; set; } = "";
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
}

public sealed class ProductMaterial { public int ProductId { get; set; } public Product Product { get; set; } = null!; public int MaterialId { get; set; } public Material Material { get; set; } = null!; }
public sealed class ProductPurpose { public int ProductId { get; set; } public Product Product { get; set; } = null!; public int PurposeId { get; set; } public UsagePurpose Purpose { get; set; } = null!; }
public sealed class ProductSupplier { public int ProductId { get; set; } public Product Product { get; set; } = null!; public int SupplierId { get; set; } public Supplier Supplier { get; set; } = null!; }

public sealed class CustomerOrder
{
    public int Id { get; set; }
    [Required, StringLength(32)] public string Code { get; set; } = "";
    [Required] public string CustomerId { get; set; } = "";
    public ApplicationUser Customer { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [Required, StringLength(30)] public string Status { get; set; } = "Chờ xác nhận";
    [StringLength(255)] public string? Note { get; set; }
    public decimal Total { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
    public Shipment? Shipment { get; set; }
}

public sealed class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public CustomerOrder Order { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    [Required, StringLength(150)] public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public CustomerOrder Order { get; set; } = null!;
    [Required, StringLength(30)] public string Method { get; set; } = "COD";
    [Required, StringLength(30)] public string Status { get; set; } = "Chưa thanh toán";
    public decimal Amount { get; set; }
    [StringLength(80)] public string? TransactionCode { get; set; }
    public DateTime? PaidAt { get; set; }
}

public sealed class Shipment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public CustomerOrder Order { get; set; } = null!;
    [Required, StringLength(100)] public string Recipient { get; set; } = "";
    [Required, StringLength(20)] public string Phone { get; set; } = "";
    [Required, StringLength(255)] public string Address { get; set; } = "";
    public decimal Fee { get; set; }
    [StringLength(60)] public string? TrackingCode { get; set; }
    [Required, StringLength(30)] public string Status { get; set; } = "Chờ lấy hàng";
    public DateTime? SentAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
}

public sealed class CustomerInput
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên."), StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")] public string Name { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."), RegularExpression(InputRules.PhonePattern, ErrorMessage = InputRules.PhoneMessage)] public string Phone { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ nhận hàng."), StringLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự.")] public string Address { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")] public string Payment { get; set; } = "COD";
    [StringLength(255, ErrorMessage = "Ghi chú tối đa 255 ký tự.")] public string? Note { get; set; }
}

public sealed class ProductInput
{
    [Required(ErrorMessage = "Thiếu mã sản phẩm.")] public int Id { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm."), StringLength(150, ErrorMessage = "Tên sản phẩm tối đa 150 ký tự."), Display(Name = "tên sản phẩm")] public string Name { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng chọn nhóm sản phẩm."), Display(Name = "nhóm sản phẩm")] public int CategoryId { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập giá bán."), Range(0, 999999999, ErrorMessage = "Giá bán phải từ 0 đến 999.999.999₫."), Display(Name = "giá bán")] public decimal Price { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập số lượng tồn."), Range(0, 1000000, ErrorMessage = "Số lượng tồn phải từ 0 đến 1.000.000."), Display(Name = "số lượng tồn")] public int Stock { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập mô tả."), StringLength(2000, ErrorMessage = "Mô tả tối đa 2000 ký tự."), Display(Name = "mô tả")] public string Description { get; set; } = "";
    [StringLength(100, ErrorMessage = "Kích thước tối đa 100 ký tự."), Display(Name = "kích thước")] public string? Size { get; set; }
    [Range(0, 999999, ErrorMessage = "Khối lượng phải từ 0 đến 999.999 kg."), Display(Name = "khối lượng")] public decimal? Weight { get; set; }
    [StringLength(100, ErrorMessage = "Xuất xứ tối đa 100 ký tự."), Display(Name = "xuất xứ")] public string? Origin { get; set; }
    [StringLength(300, ErrorMessage = "Chất liệu tối đa 300 ký tự."), Display(Name = "chất liệu")] public string? MaterialNames { get; set; }
    public int[]? PurposeIds { get; set; } = [];
    public int[]? SupplierIds { get; set; } = [];
    [Required(ErrorMessage = "Vui lòng chọn trạng thái sản phẩm."), RegularExpression("^(Active|Hidden)$", ErrorMessage = "Trạng thái sản phẩm không hợp lệ.")] public string Status { get; set; } = "Active";
    public List<IFormFile>? ImageFiles { get; set; } = [];
}


public sealed class ProductReview
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    [Required] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Range(1, 5)] public int Rating { get; set; }
    [Required, StringLength(1000)] public string Comment { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public static class ShopRules
{
    public const decimal FreeShippingThreshold = 1_000_000m;
    public const decimal StandardShippingFee = 30_000m;
    public static decimal ShippingFee(decimal subtotal) => subtotal <= 0 || subtotal >= FreeShippingThreshold ? 0 : StandardShippingFee;
}

public sealed class ReviewInput
{
    [Required(ErrorMessage = "Vui lòng chọn số sao."), Range(1, 5, ErrorMessage = "Vui lòng chọn từ 1 đến 5 sao.")] public int Rating { get; set; } = 5;
    [Required(ErrorMessage = "Vui lòng nhập nhận xét."), StringLength(1000, MinimumLength = 5, ErrorMessage = "Nhận xét cần từ 5 đến 1000 ký tự.")] public string Comment { get; set; } = "";
}

public sealed class ChangePasswordInput
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại."), DataType(DataType.Password)] public string CurrentPassword { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới."), MinLength(8, ErrorMessage = "Mật khẩu mới cần ít nhất 8 ký tự."), DataType(DataType.Password)] public string NewPassword { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới."), Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu nhập lại không khớp."), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}

public sealed class CreateUserInput
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên."), StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")] public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email chưa hợp lệ.")] public string Email { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."), RegularExpression(InputRules.PhonePattern, ErrorMessage = InputRules.PhoneMessage)] public string Phone { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự."), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng chọn vai trò.")] public string Role { get; set; } = "Employee";
}

public static class InputRules
{
    // Dùng chung cho đăng ký, hồ sơ, đặt hàng và tạo tài khoản: 9–16 ký tự gồm số, khoảng trắng, + ( ) . -
    public const string PhonePattern = @"^[0-9+\s().-]{9,16}$";
    public const string PhoneMessage = "Số điện thoại chưa hợp lệ (9–16 chữ số).";
}

public sealed class LoginInput
{
    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email chưa đúng định dạng."), Display(Name = "Email")] public string Email { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), DataType(DataType.Password), Display(Name = "Mật khẩu")] public string Password { get; set; } = "";
}

public sealed class RegisterInput
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên."), StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự."), Display(Name = "Họ và tên")] public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email chưa đúng định dạng (ví dụ: ten@gmail.com)."), StringLength(256, ErrorMessage = "Email quá dài."), Display(Name = "Email")] public string Email { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."), RegularExpression(InputRules.PhonePattern, ErrorMessage = InputRules.PhoneMessage), Display(Name = "Số điện thoại")] public string Phone { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự."), DataType(DataType.Password), Display(Name = "Mật khẩu")] public string Password { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu."), Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại không khớp."), DataType(DataType.Password), Display(Name = "Nhập lại mật khẩu")] public string ConfirmPassword { get; set; } = "";
}

public sealed class ProfileInput
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên."), StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự."), Display(Name = "Họ và tên")] public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."), RegularExpression(InputRules.PhonePattern, ErrorMessage = InputRules.PhoneMessage), Display(Name = "Số điện thoại")] public string Phone { get; set; } = "";
    [StringLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự."), Display(Name = "Địa chỉ")] public string? Address { get; set; }
}
