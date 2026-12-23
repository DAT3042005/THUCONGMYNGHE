using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.DuLieu;

/// <summary>
/// Tên bảng/cột tiếng Việt trong SQL Server theo ERD đồ án. Lớp C# vẫn giữ tên tiếng Anh;
/// EF Core ánh xạ sang tên ở đây. Danh sách này dùng cho cả <see cref="Apply"/> (cấu hình model)
/// và <see cref="UpgradeSql"/> (đổi tên database cũ đã tạo bằng tên tiếng Anh, giữ nguyên dữ liệu).
/// </summary>
public static class LuocDoTiengViet
{
    /// <param name="OldTable">Tên bảng cũ (tiếng Anh) do EF Core / Identity tạo trước đây.</param>
    /// <param name="Columns">Thuộc tính C# → tên cột mới. Tên cột cũ trùng tên thuộc tính.</param>
    public sealed record TableMap(
        Type Entity,
        string OldTable,
        string Table,
        IReadOnlyDictionary<string, string> Columns
    );

    private static TableMap Map<T>(
        string oldTable,
        string table,
        params (string Property, string Column)[] columns
    ) => new(typeof(T), oldTable, table, columns.ToDictionary(c => c.Property, c => c.Column));

    public static readonly IReadOnlyList<TableMap> Tables =
    [
        // ===== Người dùng & phân quyền (ASP.NET Core Identity) =====
        Map<ApplicationUser>(
            "AspNetUsers",
            "NGUOI_DUNG",
            ("Id", "MaND"),
            ("FullName", "HoTen"),
            ("UserName", "TenDangNhap"),
            ("PasswordHash", "MatKhauHash"),
            ("PhoneNumber", "SDT"),
            ("AccountStatus", "TrangThaiTK"),
            ("CreatedAt", "NgayTaoTK"),
            ("LockoutEnd", "KhoaDen")
        ),
        Map<ApplicationRole>(
            "AspNetRoles",
            "VAI_TRO",
            ("Id", "MaVaiTro"),
            ("Name", "TenVaiTro"),
            ("Description", "MoTaVaiTro")
        ),
        Map<IdentityUserRole<string>>(
            "AspNetUserRoles",
            "NGUOI_DUNG_VAI_TRO",
            ("UserId", "MaND"),
            ("RoleId", "MaVaiTro")
        ),
        Map<IdentityUserClaim<string>>("AspNetUserClaims", "NGUOI_DUNG_QUYEN", ("UserId", "MaND")),
        Map<IdentityRoleClaim<string>>("AspNetRoleClaims", "VAI_TRO_QUYEN", ("RoleId", "MaVaiTro")),
        Map<IdentityUserLogin<string>>(
            "AspNetUserLogins",
            "NGUOI_DUNG_DANG_NHAP",
            ("UserId", "MaND")
        ),
        Map<IdentityUserToken<string>>("AspNetUserTokens", "NGUOI_DUNG_TOKEN", ("UserId", "MaND")),
        // Hai loại người dùng con (kế thừa NGUOI_DUNG).
        Map<CustomerProfile>(
            "CustomerProfiles",
            "KHACH_HANG",
            ("UserId", "MaND"),
            ("DateOfBirth", "NgaySinh"),
            ("Gender", "GioiTinh"),
            ("RegisteredAt", "NgayDangKy")
        ),
        Map<StaffProfile>(
            "StaffProfiles",
            "NHAN_VIEN",
            ("UserId", "MaND"),
            ("Position", "ChucVu"),
            ("HiredAt", "NgayVaoLam"),
            ("WorkStatus", "TrangThaiLV")
        ),
        // ===== Địa chỉ =====
        Map<Province>(
            "Provinces",
            "TINH_THANH",
            ("Id", "MaTinh"),
            ("Name", "TenTinh"),
            ("Type", "LoaiDonViTinh")
        ),
        Map<Ward>(
            "Wards",
            "PHUONG_XA",
            ("Id", "MaPhuong"),
            ("ProvinceId", "MaTinh"),
            ("Name", "TenPhuong"),
            ("Type", "LoaiDonViPhuong")
        ),
        Map<Country>(
            "Countries",
            "QUOC_GIA",
            ("Id", "MaQG"),
            ("Name", "TenQG"),
            ("IsoCode", "MaISO")
        ),
        // ===== Sản phẩm =====
        Map<ProductCategory>(
            "Categories",
            "NHOM_SAN_PHAM",
            ("Id", "MaNhom"),
            ("Name", "TenNhom"),
            ("Description", "MoTaNhom")
        ),
        Map<Material>(
            "Materials",
            "CHAT_LIEU",
            ("Id", "MaChatLieu"),
            ("Name", "TenChatLieu"),
            ("Description", "MoTaChatLieu")
        ),
        Map<UsagePurpose>(
            "Purposes",
            "MUC_DICH",
            ("Id", "MaMucDich"),
            ("Name", "TenMucDich"),
            ("Description", "MoTaMucDich")
        ),
        Map<Supplier>(
            "Suppliers",
            "NHA_CUNG_CAP",
            ("Id", "MaNCC"),
            ("Name", "TenNCC"),
            ("Phone", "SDTNCC"),
            ("Email", "EmailNCC"),
            ("Address", "DiaChiNCC"),
            ("Note", "GhiChuNCC"),
            ("CountryId", "MaQG"),
            ("WardId", "MaPhuong")
        ),
        Map<Product>(
            "Products",
            "SAN_PHAM",
            ("Id", "MaSP"),
            ("CategoryId", "MaNhom"),
            ("Name", "TenSP"),
            ("Description", "MoTaSP"),
            ("Price", "GiaBan"),
            ("Stock", "SoLuongTon"),
            ("Size", "KichThuoc"),
            ("Weight", "TrongLuong"),
            ("Origin", "XuatXu"),
            ("Status", "TrangThaiSP"),
            ("CreatedAt", "NgayTaoSP"),
            ("RowVersion", "PhienBan")
        ),
        Map<ProductImage>(
            "ProductImages",
            "HINH_ANH",
            ("Id", "MaHinh"),
            ("ProductId", "MaSP"),
            ("Path", "DuongDan"),
            ("IsPrimary", "LaAnhChinh"),
            ("SortOrder", "ThuTu")
        ),
        // Bảng nối của các quan hệ nhiều-nhiều, đặt theo tên quan hệ trong ERD.
        Map<ProductMaterial>(
            "ProductMaterials",
            "LAM_TU",
            ("ProductId", "MaSP"),
            ("MaterialId", "MaChatLieu")
        ),
        Map<ProductPurpose>(
            "ProductPurposes",
            "PHU_HOP",
            ("ProductId", "MaSP"),
            ("PurposeId", "MaMucDich")
        ),
        Map<ProductSupplier>(
            "ProductSuppliers",
            "CUNG_CAP",
            ("ProductId", "MaSP"),
            ("SupplierId", "MaNCC")
        ),
        // ===== Đơn hàng =====
        Map<PaymentMethod>(
            "PaymentMethods",
            "PHUONG_THUC_TT",
            ("Id", "MaPT"),
            ("Name", "TenPT"),
            ("Description", "MoTaPT")
        ),
        Map<CustomerOrder>(
            "Orders",
            "DON_HANG",
            ("Id", "MaDH"),
            ("CustomerId", "MaND"),
            ("StaffId", "MaNV"),
            ("CreatedAt", "NgayDat"),
            ("Total", "TongTien"),
            ("Status", "TrangThaiDH"),
            ("Note", "GhiChuDH")
        ),
        Map<OrderItem>(
            "OrderItems",
            "CHI_TIET_DON_HANG",
            ("Id", "MaCTDH"),
            ("OrderId", "MaDH"),
            ("ProductId", "MaSP"),
            ("ProductName", "TenSP"),
            ("Quantity", "SoLuong"),
            ("UnitPrice", "DonGia")
        ),
        Map<Payment>(
            "Payments",
            "THANH_TOAN",
            ("Id", "MaTT"),
            ("OrderId", "MaDH"),
            ("PaymentMethodId", "MaPT"),
            ("Amount", "SoTien"),
            ("Status", "TrangThaiTT"),
            ("PaidAt", "NgayTT"),
            ("TransactionCode", "MaGiaoDich")
        ),
        Map<Shipment>(
            "Shipments",
            "GIAO_HANG",
            ("Id", "MaGiao"),
            ("OrderId", "MaDH"),
            ("Recipient", "TenNguoiNhan"),
            ("Phone", "SDTNhan"),
            ("Address", "DiaChiGiao"),
            ("WardId", "MaPhuong"),
            ("Fee", "PhiVanChuyen"),
            ("TrackingCode", "MaVanDon"),
            ("Status", "TrangThaiGiao"),
            ("SentAt", "NgayGui"),
            ("DeliveredAt", "NgayNhan")
        ),
    ];

    /// <summary>Gọi sau base.OnModelCreating để ghi đè tên AspNet* của Identity.</summary>
    public static void Apply(ModelBuilder b)
    {
        foreach (var map in Tables)
        {
            var entity = b.Entity(map.Entity);
            entity.ToTable(map.Table);
            foreach (var (property, column) in map.Columns)
                entity.Property(property).HasColumnName(column);
            // Khóa chính đặt theo tên bảng mới (PK_SAN_PHAM...) để database tạo mới và database nâng cấp giống nhau.
            entity.Metadata.FindPrimaryKey()!.SetName("PK_" + map.Table);
        }
    }

    /// <summary>
    /// Script đổi tên bảng, cột và khóa chính từ tên tiếng Anh cũ sang tên tiếng Việt, giữ nguyên dữ liệu.
    /// Chạy lại nhiều lần không sao: chỉ đổi những gì còn mang tên cũ.
    /// </summary>
    public static string UpgradeSql()
    {
        var sql = new StringBuilder("SET XACT_ABORT ON;\nBEGIN TRANSACTION;\n");
        foreach (var map in Tables)
        {
            sql.Append(
                $"IF OBJECT_ID(N'[dbo].[{map.OldTable}]', N'U') IS NOT NULL AND OBJECT_ID(N'[dbo].[{map.Table}]', N'U') IS NULL EXEC sp_rename N'[dbo].[{map.OldTable}]', N'{map.Table}';\n"
            );
            sql.Append(
                $"IF OBJECT_ID(N'[dbo].[PK_{map.OldTable}]', N'PK') IS NOT NULL AND OBJECT_ID(N'[dbo].[PK_{map.Table}]') IS NULL EXEC sp_rename N'[dbo].[PK_{map.OldTable}]', N'PK_{map.Table}', N'OBJECT';\n"
            );
            foreach (var (oldColumn, column) in map.Columns)
                sql.Append(
                    $"IF COL_LENGTH(N'[dbo].[{map.Table}]', N'{oldColumn}') IS NOT NULL AND COL_LENGTH(N'[dbo].[{map.Table}]', N'{column}') IS NULL EXEC sp_rename N'[dbo].[{map.Table}].[{oldColumn}]', N'{column}', N'COLUMN';\n"
                );
        }
        return sql.Append("COMMIT TRANSACTION;").ToString();
    }
}
