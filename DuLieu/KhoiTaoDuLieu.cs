using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.DuLieu;

public static class KhoiTaoDuLieu
{
    private sealed record SeedProduct(
        string Name,
        string Category,
        decimal Price,
        int Stock,
        string Material,
        string Purpose,
        string Desc,
        string Image,
        string? Size = null,
        decimal? Weight = null,
        string Origin = "Việt Nam",
        string? LegacyName = null
    );

    // Bộ sản phẩm ban đầu: chỉ thêm khi database còn trống.
    private static readonly SeedProduct[] InitialCatalog =
    [
        new(
            "Bình gốm men lam An Nhiên",
            "Gốm sứ",
            485000m,
            12,
            "Gốm Bát Tràng",
            "Trang trí",
            "Bình gốm thủ công với họa tiết vẽ tay xanh lam, phù hợp trang trí phòng khách hoặc làm quà tặng.",
            "/images/binh-gom.jpg"
        ),
        new(
            "Giỏ mây đan thủ công Mộc",
            "Mây tre đan",
            320000m,
            8,
            "Mây tự nhiên",
            "Quà tặng",
            "Giỏ mây đan tay chắc chắn, nhẹ nhàng, có thể dùng đựng đồ hoặc trang trí không gian sống.",
            "/images/gio-may.jpg"
        ),
        new(
            "Đèn lồng tre Hội An",
            "Mây tre đan",
            550000m,
            5,
            "Tre, vải lụa",
            "Trang trí",
            "Đèn lồng tre mang sắc màu ấm áp, điểm nhấn thủ công cho góc nhà thêm thư thái.",
            "/images/den-long.jpg"
        ),
        new(
            "Tượng gỗ hương Bình An",
            "Đồ gỗ",
            890000m,
            4,
            "Gỗ hương",
            "Quà biếu",
            "Tượng gỗ được chế tác và hoàn thiện thủ công, vân gỗ tự nhiên độc bản.",
            "/images/tuong-go.jpg"
        ),
        new(
            "Bộ ly gốm men ngọc",
            "Gốm sứ",
            420000m,
            15,
            "Gốm Bát Tràng",
            "Tân gia",
            "Bộ ly gốm men ngọc thanh lịch, mỗi chiếc được tạo hình và tráng men thủ công.",
            "/images/bo-ly.jpg"
        ),
        new(
            "Tranh thêu Sen Việt",
            "Thêu tay",
            1250000m,
            3,
            "Lụa, chỉ tơ",
            "Quà biếu",
            "Tranh thêu tay hình hoa sen trên nền lụa, gửi gắm vẻ đẹp thanh nhã Việt Nam.",
            "/images/tranh-theu.jpg"
        ),
    ];

    // Bộ sưu tập mở rộng: được thêm cả vào database đã có dữ liệu (chỉ một lần).
    // Ảnh thật lấy từ Wikimedia Commons, nguồn và giấy phép ở wwwroot/images/catalog/credits.json (trang /TrangChu/NguonAnh).
    // LegacyName: tên ở phiên bản trước (khi còn dùng ảnh minh họa SVG) để cập nhật database cũ thay vì thêm trùng.
    private static readonly SeedProduct[] ExtendedCatalog =
    [
        new(
            "Đĩa gốm men lam vẽ hoa",
            "Gốm sứ",
            365000m,
            10,
            "Gốm Bát Tràng",
            "Trang trí",
            "Đĩa gốm trắng vẽ tay hoa lá bằng men lam, lòng đĩa rộng; dùng bày trái cây hoặc treo tường trang trí.",
            "/images/catalog/dia-gom-sen.jpg",
            "Ø 30 cm",
            0.9m,
            LegacyName: "Đĩa gốm vẽ sen Bát Tràng"
        ),
        new(
            "Ấm trà gốm men rạn",
            "Gốm sứ",
            690000m,
            7,
            "Gốm Bát Tràng",
            "Quà biếu",
            "Ấm gốm men trắng rạn, thân múi dưa, vòi ngắn — dáng ấm cổ được làng nghề làm lại hoàn toàn thủ công. Vết rạn hình thành tự nhiên khi nung.",
            "/images/catalog/am-tra-men-ran.jpg",
            "Dung tích 600 ml",
            0.7m
        ),
        new(
            "Bộ bát gốm men hỏa biến (2 chiếc)",
            "Gốm sứ",
            320000m,
            9,
            "Gốm Bát Tràng",
            "Gia dụng",
            "Hai chiếc bát men hỏa biến sắc đen ánh lam, vệt men chảy tự nhiên do lửa lò tạo nên; mỗi chiếc là một phiên bản riêng.",
            "/images/catalog/bat-men-hoa-bien.jpg",
            "Ø 13 cm",
            0.7m,
            LegacyName: "Bộ bát gốm men hỏa biến (4 chiếc)"
        ),
        new(
            "Lọ hoa gốm dáng tỏi",
            "Gốm sứ",
            450000m,
            0,
            "Gốm Bát Tràng",
            "Trang trí",
            "Lọ hoa dáng tỏi men đen bóng, cổ cao thanh mảnh, dáng cổ điển hợp cắm một cành hoa đơn.",
            "/images/catalog/lo-hoa-dang-toi.jpg",
            "Cao 28 cm",
            1.1m
        ),
        new(
            "Khay mây đan tròn hoa văn",
            "Mây tre đan",
            280000m,
            14,
            "Mây tự nhiên",
            "Gia dụng",
            "Khay mây đan xoắn ốc thủ công với hoa văn hình học sẫm màu; dùng bày bánh trái hoặc treo tường trang trí.",
            "/images/catalog/khay-may.jpg",
            "Ø 45 cm",
            0.6m,
            LegacyName: "Khay mây tròn hai quai"
        ),
        new(
            "Hộp tre đan đựng trà",
            "Mây tre đan",
            195000m,
            20,
            "Tre tự nhiên",
            "Quà tặng",
            "Hộp tre đan hoa văn hình khối, nắp đậy khít giữ trà khô thơm lâu; làm hộp quà cũng rất đẹp.",
            "/images/catalog/hop-tre.jpg",
            "10 × 10 × 14 cm",
            0.3m,
            LegacyName: "Hộp tre đựng trà"
        ),
        new(
            "Chụp đèn tre đan dáng dài",
            "Mây tre đan",
            760000m,
            6,
            "Tre tự nhiên",
            "Trang trí",
            "Chụp đèn tre đan mắt cáo dáng dài, ánh sáng lọt qua kẽ đan tạo bóng đổ mềm mại; hợp treo thành chùm ở phòng ăn hoặc quán cà phê.",
            "/images/catalog/chup-den-may.jpg",
            "Ø 30 × cao 60 cm",
            0.8m,
            LegacyName: "Chụp đèn mây đan hình chuông"
        ),
        new(
            "Túi cói đan tay quai vải",
            "Nón lá & cói",
            350000m,
            12,
            "Cói tự nhiên",
            "Quà tặng",
            "Túi cói đan sọc màu nhẹ nhàng, quai bọc vải chắc chắn, rộng rãi cho đi chợ, đi biển hay dạo phố.",
            "/images/catalog/tui-coi.jpg",
            "40 × 30 cm",
            0.4m,
            LegacyName: "Túi cói đan tay quai gỗ"
        ),
        new(
            "Nón lá bài thơ Huế",
            "Nón lá & cói",
            150000m,
            25,
            "Lá nón, tre",
            "Quà tặng",
            "Nón lá mỏng nhẹ, soi lên nắng thấy hình và câu thơ ép giữa hai lớp lá — món quà đậm chất Huế.",
            "/images/catalog/non-la.jpg",
            "Ø 41 cm",
            0.2m
        ),
        new(
            "Thảm cói dệt tay trải sàn",
            "Nón lá & cói",
            420000m,
            8,
            "Cói tự nhiên",
            "Gia dụng",
            "Thảm cói dệt tay dạng cuộn, thoáng mát, êm chân; trải phòng khách, góc đọc sách hoặc ban công.",
            "/images/catalog/tham-coi.jpg",
            "90 × 150 cm",
            1.5m,
            LegacyName: "Thảm cói tròn trải sàn"
        ),
        new(
            "Hộp sơn mài vẽ vàng",
            "Sơn mài",
            980000m,
            5,
            "Sơn ta, vàng thếp",
            "Quà biếu",
            "Hộp sơn mài vuông, nắp vẽ tre trúc và con thuyền bằng vàng thếp trên nền sơn nâu, viền sơn son.",
            "/images/catalog/hop-son-mai.jpg",
            "20 × 20 × 8 cm",
            0.5m,
            LegacyName: "Hộp sơn mài khảm trứng"
        ),
        new(
            "Tranh sơn mài hoa điểu",
            "Sơn mài",
            2450000m,
            2,
            "Sơn ta, khảm",
            "Trang trí",
            "Tranh sơn mài nền đen, chim và cành mai được chạm nổi rồi gắn lên mặt tranh; vẻ đẹp tĩnh tại hợp phòng khách, phòng trà.",
            "/images/catalog/tranh-son-mai.jpg",
            "40 × 60 cm",
            2.2m,
            LegacyName: "Tranh sơn mài phố cổ"
        ),
        new(
            "Bình sơn mài đỏ son",
            "Sơn mài",
            1150000m,
            4,
            "Sơn ta, vàng thếp",
            "Phong thủy",
            "Bình sơn mài đỏ son, vẽ phong cảnh bằng vàng thếp, mang ý nghĩa may mắn, hợp bày phòng khách.",
            "/images/catalog/binh-son-mai.jpg",
            "Cao 35 cm",
            1.0m
        ),
        new(
            "Bộ đũa gỗ mun khắc hoa văn (10 đôi)",
            "Đồ gỗ",
            260000m,
            30,
            "Gỗ mun",
            "Gia dụng",
            "Đũa gỗ mun sẫm màu, đầu đũa trang trí hoa văn, không sơn phủ hóa chất, an toàn cho bữa ăn.",
            "/images/catalog/dua-go-mun.jpg",
            "Dài 24 cm",
            0.3m
        ),
        new(
            "Hộp gỗ hương chạm khắc",
            "Đồ gỗ",
            640000m,
            6,
            "Gỗ hương",
            "Quà biếu",
            "Hộp gỗ chạm khắc hoa văn cuộn quanh thân, chân hộp chạm nổi; dùng đựng trang sức hoặc trà.",
            "/images/catalog/hop-go-huong.jpg",
            "18 × 12 × 9 cm",
            0.6m
        ),
        new(
            "Tượng Phật gỗ chạm tay",
            "Đồ gỗ",
            1350000m,
            3,
            "Gỗ xoan",
            "Phong thủy",
            "Tượng Phật ngồi thiền chạm khắc thủ công từ gỗ nguyên khối, từng nếp áo được đục tỉ mỉ; hợp bày phòng thờ hoặc góc thiền.",
            "/images/catalog/tuong-di-lac.jpg",
            "Cao 40 cm",
            2.0m,
            LegacyName: "Tượng Di Lặc gỗ xoan"
        ),
        new(
            "Khăn tay thêu viền ren",
            "Thêu tay",
            120000m,
            40,
            "Lụa, chỉ tơ",
            "Quà tặng",
            "Khăn tay vải mỏng thêu hoa lá trắng trên nền trắng, viền ren mềm mại — món quà nhỏ tinh tế mang dấu ấn thủ công.",
            "/images/catalog/khan-theu.jpg",
            "30 × 30 cm",
            0.05m,
            LegacyName: "Khăn tay thêu hoa cúc"
        ),
        new(
            "Gối tựa thêu hoa hồng",
            "Thêu tay",
            390000m,
            11,
            "Vải lanh, ruy băng lụa",
            "Trang trí",
            "Vỏ gối thêu ruy băng hoa hồng nổi xen lá xanh, kèm ruột gối bông mềm.",
            "/images/catalog/goi-theu.jpg",
            "45 × 45 cm",
            0.5m,
            LegacyName: "Gối tựa thêu chim lạc"
        ),
        new(
            "Tranh thêu sông nước",
            "Thêu tay",
            1850000m,
            2,
            "Lụa, chỉ tơ",
            "Tân gia",
            "Tranh thêu tay cảnh thuyền trên sông, từng mũi chỉ nhỏ tạo nên sóng nước và lau sậy; mất khoảng một tháng để hoàn thiện.",
            "/images/catalog/tranh-theu-lang-que.jpg",
            "50 × 40 cm",
            1.3m,
            LegacyName: "Tranh thêu làng quê"
        ),
    ];

    // Vai trò và mô tả (VAI_TRO.MoTaVaiTro).
    private static readonly (string Name, string Description)[] RoleSeeds =
    [
        ("Admin", "Quản trị hệ thống"),
        ("Employee", "Xử lý đơn hàng và giao hàng"),
        ("Customer", "Mua sắm trực tuyến"),
    ];

    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        // Database cũ (bảng tên tiếng Anh) được đổi tên trước; EnsureCreated không đụng tới database đã có bảng.
        if (await db.Database.CanConnectAsync())
            await db.Database.ExecuteSqlRawAsync(LuocDoTiengViet.UpgradeSql());
        await db.Database.EnsureCreatedAsync();
        // Database đã có dữ liệu: thêm bảng/cột còn thiếu theo ERD, bỏ phần ERD không có.
        await NangCapErd.RunAsync(db);
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        foreach (var (name, description) in RoleSeeds)
        {
            var role = await roles.FindByNameAsync(name);
            if (role is null)
                await roles.CreateAsync(new ApplicationRole(name) { Description = description });
            else if (string.IsNullOrWhiteSpace(role.Description))
            {
                role.Description = description;
                await roles.UpdateAsync(role);
            }
        }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var adminEmail = config["InitialAdmin:Email"];
        var adminPassword = config["InitialAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            throw new InvalidOperationException(
                "Set InitialAdmin:Email and InitialAdmin:Password in local configuration before database seeding."
            );
        var admin = await users.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                LockoutEnabled = true,
                FullName = "Quản trị viên",
                PhoneNumber = "0900000000",
            };
            var result = await users.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    string.Join("; ", result.Errors.Select(e => e.Description))
                );
        }
        if (!await users.IsInRoleAsync(admin, "Admin"))
            await users.AddToRoleAsync(admin, "Admin");
        // Quản trị viên cũng là một NHAN_VIEN (để ghi nhận người xử lý đơn).
        await HoSoNguoiDung.EnsureStaffAsync(db, admin.Id, "Quản trị viên");
        await db.SaveChangesAsync();

        await DuLieuDiaChi.SeedAsync(db);
        if (!await db.Categories.AnyAsync())
            await AddProductsAsync(db, InitialCatalog);
        await UpdateLegacyCatalogAsync(db);
        var extendedNames = ExtendedCatalog
            .SelectMany(x => new[] { x.Name, x.LegacyName })
            .OfType<string>()
            .ToArray();
        if (!await db.Products.AnyAsync(p => extendedNames.Contains(p.Name)))
            await AddProductsAsync(db, ExtendedCatalog);
    }

    /// <summary>
    /// Database đã chạy phiên bản trước có sản phẩm mẫu dùng ảnh SVG (/images/catalog/*.svg).
    /// Đổi sang ảnh thật; sản phẩm nào vẫn giữ nguyên tên mẫu cũ (quản trị chưa sửa) thì cập nhật luôn tên, mô tả, giá, chất liệu.
    /// </summary>
    private static async Task UpdateLegacyCatalogAsync(ApplicationDbContext db)
    {
        var changed = false;
        foreach (var row in ExtendedCatalog)
        {
            var legacyImage = Path.ChangeExtension(row.Image, ".svg");
            var images = await db.ProductImages.Where(i => i.Path == legacyImage).ToListAsync();
            if (images.Count == 0)
                continue;
            foreach (var image in images)
                image.Path = row.Image;
            var ids = images.Select(i => i.ProductId).ToArray();
            var legacyName = row.LegacyName ?? row.Name;
            foreach (
                var product in await db
                    .Products.Include(p => p.Materials)
                        .ThenInclude(x => x.Material)
                    .Where(p => ids.Contains(p.Id) && p.Name == legacyName)
                    .ToListAsync()
            )
            {
                product.Name = row.Name;
                product.Description = row.Desc;
                product.Price = row.Price;
                product.Size = row.Size;
                product.Weight = row.Weight;
                if (product.Materials.Any(x => x.Material.Name == row.Material))
                    continue;
                // Local: chất liệu vừa thêm ở vòng trước nhưng chưa lưu.
                var material = db.Materials.Local.FirstOrDefault(m => m.Name == row.Material)
                    ?? await db.Materials.FirstOrDefaultAsync(m => m.Name == row.Material)
                    ?? db.Materials.Add(new Material { Name = row.Material }).Entity;
                product.Materials.Clear();
                product.Materials.Add(
                    new ProductMaterial { Product = product, Material = material }
                );
            }
            changed = true;
        }
        if (changed)
            await db.SaveChangesAsync();
    }

    private static async Task AddProductsAsync(
        ApplicationDbContext db,
        IReadOnlyList<SeedProduct> rows
    )
    {
        var categories = await EnsureNamedAsync(
            db.Categories,
            rows.Select(x => x.Category),
            name => new ProductCategory { Name = name },
            x => x.Name
        );
        var materials = await EnsureNamedAsync(
            db.Materials,
            rows.Select(x => x.Material),
            name => new Material { Name = name },
            x => x.Name
        );
        var purposes = await EnsureNamedAsync(
            db.Purposes,
            rows.Select(x => x.Purpose),
            name => new UsagePurpose { Name = name },
            x => x.Name
        );
        var supplier = await db.Suppliers.FirstOrDefaultAsync(x => x.Name == "Làng nghề Mộc Việt");
        if (supplier is null)
        {
            supplier = new Supplier
            {
                Name = "Làng nghề Mộc Việt",
                Email = "langnghe@example.local",
                Phone = "0900000001",
                Address = "Khu làng nghề",
                CountryId = await db
                    .Countries.Where(c => c.IsoCode == "VN")
                    .Select(c => c.Id)
                    .FirstAsync(),
                WardId = await db
                    .Wards.Where(w => w.Name == "Long Châu" && w.Province.Name == "Vĩnh Long")
                    .Select(w => (int?)w.Id)
                    .FirstOrDefaultAsync(),
            };
            db.Suppliers.Add(supplier);
        }
        var existing = (await db.Products.Select(p => p.Name).ToListAsync()).ToHashSet();
        var createdAt = DateTime.UtcNow;
        foreach (var (row, index) in rows.Select((row, index) => (row, index)))
        {
            if (existing.Contains(row.Name))
                continue;
            // Lệch thời gian một chút để sắp xếp "mới nhất" ổn định theo thứ tự khai báo.
            var product = new Product
            {
                Name = row.Name,
                Category = categories[row.Category],
                Price = row.Price,
                Stock = row.Stock,
                Description = row.Desc,
                Status = "Active",
                Origin = row.Origin,
                Size = row.Size,
                Weight = row.Weight,
                CreatedAt = createdAt.AddSeconds(index),
            };
            product.Images.Add(new ProductImage { Path = row.Image, IsPrimary = true });
            product.Materials.Add(new ProductMaterial { Material = materials[row.Material] });
            product.Purposes.Add(new ProductPurpose { Purpose = purposes[row.Purpose] });
            product.Suppliers.Add(new ProductSupplier { Supplier = supplier });
            db.Products.Add(product);
        }
        await db.SaveChangesAsync();
    }

    private static async Task<Dictionary<string, T>> EnsureNamedAsync<T>(
        DbSet<T> set,
        IEnumerable<string> names,
        Func<string, T> create,
        Func<T, string> nameOf
    )
        where T : class
    {
        var map = (await set.ToListAsync())
            .GroupBy(nameOf)
            .ToDictionary(g => g.Key, g => g.First());
        foreach (var name in names.Distinct())
            if (!map.ContainsKey(name))
            {
                var item = create(name);
                set.Add(item);
                map[name] = item;
            }
        return map;
    }
}
