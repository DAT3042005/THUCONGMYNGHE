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
    [Required(ErrorMessage = "Vui lòng nhập họ tên."), StringLength(100)] public string Name { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."), RegularExpression(@"^[0-9+\s().-]{9,16}$", ErrorMessage = "Số điện thoại chưa hợp lệ.")] public string Phone { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ nhận hàng."), StringLength(255)] public string Address { get; set; } = "";
    [Required] public string Payment { get; set; } = "COD";
    [StringLength(255)] public string? Note { get; set; }
}

public sealed class ProductInput
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [Required] public int CategoryId { get; set; }
    [Required, Range(0, 999999999)] public decimal Price { get; set; }
    [Range(0, 1000000)] public int Stock { get; set; }
    [StringLength(2000)] public string Description { get; set; } = "";
    [StringLength(100)] public string? Size { get; set; }
    [Range(0, 999999)] public decimal? Weight { get; set; }
    [StringLength(100)] public string? Origin { get; set; }
    public int[] MaterialIds { get; set; } = [];
    public int[] PurposeIds { get; set; } = [];
    public int[] SupplierIds { get; set; } = [];
    public List<IFormFile> ImageFiles { get; set; } = [];
}

public sealed class LoginInput { [Required, EmailAddress] public string Email { get; set; } = ""; [Required, DataType(DataType.Password)] public string Password { get; set; } = ""; }
public sealed class RegisterInput { [Required, StringLength(100)] public string FullName { get; set; } = ""; [Required, EmailAddress] public string Email { get; set; } = ""; [Required, Phone] public string Phone { get; set; } = ""; [Required, MinLength(8), DataType(DataType.Password)] public string Password { get; set; } = ""; [Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = ""; }
public sealed class ProfileInput { [Required, StringLength(100)] public string FullName { get; set; } = ""; [Required, Phone] public string Phone { get; set; } = ""; [StringLength(255)] public string? Address { get; set; } }
