using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.DuLieu;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, string>(options)
{
    public DbSet<CustomerProfile> Customers => Set<CustomerProfile>();
    public DbSet<StaffProfile> Staff => Set<StaffProfile>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<Ward> Wards => Set<Ward>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<ProductCategory> Categories => Set<ProductCategory>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<UsagePurpose> Purposes => Set<UsagePurpose>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductMaterial> ProductMaterials => Set<ProductMaterial>();
    public DbSet<ProductPurpose> ProductPurposes => Set<ProductPurpose>();
    public DbSet<ProductSupplier> ProductSuppliers => Set<ProductSupplier>();
    public DbSet<CustomerOrder> Orders => Set<CustomerOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Shipment> Shipments => Set<Shipment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Product>().Property(x => x.Price).HasPrecision(18, 2);
        b.Entity<Product>().Property(x => x.Weight).HasPrecision(8, 2);
        b.Entity<CustomerOrder>().Property(x => x.Total).HasPrecision(18, 2);
        b.Entity<OrderItem>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Entity<Payment>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Shipment>().Property(x => x.Fee).HasPrecision(18, 2);
        b.Entity<ProductMaterial>().HasKey(x => new { x.ProductId, x.MaterialId });
        b.Entity<ProductPurpose>().HasKey(x => new { x.ProductId, x.PurposeId });
        b.Entity<ProductSupplier>().HasKey(x => new { x.ProductId, x.SupplierId });

        // KHACH_HANG và NHAN_VIEN: khóa chính MaND đồng thời là khóa ngoại tới NGUOI_DUNG.
        b.Entity<CustomerProfile>().HasKey(x => x.UserId);
        b.Entity<CustomerProfile>()
            .HasOne(x => x.User)
            .WithOne(x => x.Customer)
            .HasForeignKey<CustomerProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<CustomerProfile>().Property(x => x.DateOfBirth).HasColumnType("date");
        b.Entity<StaffProfile>().HasKey(x => x.UserId);
        b.Entity<StaffProfile>()
            .HasOne(x => x.User)
            .WithOne(x => x.Staff)
            .HasForeignKey<StaffProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<StaffProfile>().Property(x => x.HiredAt).HasColumnType("date");

        // THUOC_TINH: xóa tỉnh/thành chỉ khi không còn phường/xã.
        b.Entity<Ward>()
            .HasOne(x => x.Province)
            .WithMany(x => x.Wards)
            .HasForeignKey(x => x.ProvinceId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Supplier>()
            .HasOne(x => x.Country)
            .WithMany()
            .HasForeignKey(x => x.CountryId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Supplier>()
            .HasOne(x => x.Ward)
            .WithMany()
            .HasForeignKey(x => x.WardId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Shipment>()
            .HasOne(x => x.Ward)
            .WithMany()
            .HasForeignKey(x => x.WardId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Payment>()
            .HasOne(x => x.PaymentMethod)
            .WithMany()
            .HasForeignKey(x => x.PaymentMethodId)
            .OnDelete(DeleteBehavior.Restrict);
        // Hai phương thức có sẵn, mã cố định để code nhận biết.
        b.Entity<PaymentMethod>()
            .HasData(
                new PaymentMethod
                {
                    Id = PaymentMethod.Cod,
                    Name = "Thanh toán khi nhận hàng (COD)",
                    Description = "Trả tiền mặt cho nhân viên giao hàng",
                },
                new PaymentMethod
                {
                    Id = PaymentMethod.BankTransfer,
                    Name = "Chuyển khoản ngân hàng",
                    Description = "Ngừng nhận ở đơn mới, chỉ còn ở đơn cũ",
                }
            );

        b.Entity<CustomerOrder>()
            .HasOne(x => x.Customer)
            .WithMany(x => x.Orders)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<CustomerOrder>()
            .HasOne(x => x.Staff)
            .WithMany(x => x.Orders)
            .HasForeignKey(x => x.StaffId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<OrderItem>()
            .HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Payment>().HasIndex(x => x.OrderId).IsUnique();
        b.Entity<Shipment>().HasIndex(x => x.OrderId).IsUnique();
        // Tên bảng/cột tiếng Việt theo ERD (đặt cuối để mọi khóa đã được cấu hình).
        LuocDoTiengViet.Apply(b);
    }
}
