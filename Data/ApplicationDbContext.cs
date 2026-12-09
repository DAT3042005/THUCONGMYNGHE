using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser, IdentityRole, string>(options)
{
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
    public DbSet<ProductReview> Reviews => Set<ProductReview>();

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
        b.Entity<CustomerOrder>().HasIndex(x => x.Code).IsUnique();
        b.Entity<CustomerOrder>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<OrderItem>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Payment>().HasIndex(x => x.OrderId).IsUnique();
        b.Entity<Shipment>().HasIndex(x => x.OrderId).IsUnique();
        b.Entity<ProductReview>().ToTable("ProductReviews");
        b.Entity<ProductReview>().HasIndex(x => new { x.ProductId, x.UserId }).IsUnique();
        b.Entity<ProductReview>().HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ProductReview>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
