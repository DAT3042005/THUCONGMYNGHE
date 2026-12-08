using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Data;

public static class DatabaseSeeder
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "Employee", "Customer" })
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var adminEmail = config["InitialAdmin:Email"];
        var adminPassword = config["InitialAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            throw new InvalidOperationException("Set InitialAdmin:Email and InitialAdmin:Password in local configuration before database seeding.");
        var admin = await users.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true, LockoutEnabled = true, FullName = "Quản trị viên", PhoneNumber = "0900000000" };
            var result = await users.CreateAsync(admin, adminPassword);
            if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }
        if(!await users.IsInRoleAsync(admin,"Admin"))await users.AddToRoleAsync(admin,"Admin");

        if (await db.Categories.AnyAsync()) return;
        var categoryNames = new[] { "Gốm sứ", "Mây tre đan", "Đồ gỗ", "Thêu tay" };
        var categories = categoryNames.Select(x => new ProductCategory { Name = x }).ToList();
        var materials = new[] { "Gốm Bát Tràng", "Mây tự nhiên", "Tre, vải lụa", "Gỗ hương", "Lụa, chỉ tơ" }.Select(x => new Material { Name = x }).ToList();
        var purposes = new[] { "Trang trí", "Quà tặng", "Quà biếu", "Tân gia" }.Select(x => new UsagePurpose { Name = x }).ToList();
        var supplier = new Supplier { Name = "Làng nghề Mộc Việt", Email = "langnghe@example.local", Phone = "0900000001", Address = "Vĩnh Long" };
        db.AddRange(categories); db.AddRange(materials); db.AddRange(purposes); db.Suppliers.Add(supplier);
        await db.SaveChangesAsync();

        var rows = new[]
        {
            new { Name="Bình gốm men lam An Nhiên", Category="Gốm sứ", Price=485000m, Stock=12, Material="Gốm Bát Tràng", Purpose="Trang trí", Desc="Bình gốm thủ công với họa tiết vẽ tay xanh lam, phù hợp trang trí phòng khách hoặc làm quà tặng.", Image="binh-gom.jpg" },
            new { Name="Giỏ mây đan thủ công Mộc", Category="Mây tre đan", Price=320000m, Stock=8, Material="Mây tự nhiên", Purpose="Quà tặng", Desc="Giỏ mây đan tay chắc chắn, nhẹ nhàng, có thể dùng đựng đồ hoặc trang trí không gian sống.", Image="gio-may.jpg" },
            new { Name="Đèn lồng tre Hội An", Category="Mây tre đan", Price=550000m, Stock=5, Material="Tre, vải lụa", Purpose="Trang trí", Desc="Đèn lồng tre mang sắc màu ấm áp, điểm nhấn thủ công cho góc nhà thêm thư thái.", Image="den-long.jpg" },
            new { Name="Tượng gỗ hương Bình An", Category="Đồ gỗ", Price=890000m, Stock=4, Material="Gỗ hương", Purpose="Quà biếu", Desc="Tượng gỗ được chế tác và hoàn thiện thủ công, vân gỗ tự nhiên độc bản.", Image="tuong-go.jpg" },
            new { Name="Bộ ly gốm men ngọc", Category="Gốm sứ", Price=420000m, Stock=15, Material="Gốm Bát Tràng", Purpose="Tân gia", Desc="Bộ ly gốm men ngọc thanh lịch, mỗi chiếc được tạo hình và tráng men thủ công.", Image="bo-ly.jpg" },
            new { Name="Tranh thêu Sen Việt", Category="Thêu tay", Price=1250000m, Stock=3, Material="Lụa, chỉ tơ", Purpose="Quà biếu", Desc="Tranh thêu tay hình hoa sen trên nền lụa, gửi gắm vẻ đẹp thanh nhã Việt Nam.", Image="tranh-theu.jpg" }
        };
        foreach (var row in rows)
        {
            var product = new Product { Name = row.Name, Category = categories.Single(x => x.Name == row.Category), Price = row.Price, Stock = row.Stock, Description = row.Desc, Status = "Active", Origin = "Việt Nam" };
            product.Images.Add(new ProductImage { Path = "/images/" + row.Image, IsPrimary = true });
            product.Materials.Add(new ProductMaterial { Material = materials.Single(x => x.Name == row.Material) });
            product.Purposes.Add(new ProductPurpose { Purpose = purposes.Single(x => x.Name == row.Purpose) });
            product.Suppliers.Add(new ProductSupplier { Supplier = supplier });
            db.Products.Add(product);
        }
        await db.SaveChangesAsync();
    }
}
