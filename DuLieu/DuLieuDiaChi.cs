using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.DuLieu;

/// <summary>
/// Dữ liệu mẫu cho TINH_THANH, PHUONG_XA và QUOC_GIA.
/// 34 tỉnh/thành theo sắp xếp đơn vị hành chính từ 01/7/2025 (6 thành phố, 28 tỉnh).
/// Phường/xã chỉ là vài đơn vị mẫu cho mỗi tỉnh; quản trị thêm/sửa ở trang Admin → Tỉnh/thành.
/// Chỉ thêm khi bảng còn trống nên dữ liệu quản trị đã sửa không bị ghi đè.
/// </summary>
public static class DuLieuDiaChi
{
    private static readonly (string Name, string Type, string[] Wards)[] Provinces =
    [
        // ===== 6 thành phố trực thuộc trung ương =====
        (
            "Hà Nội",
            "Thành phố",
            [
                "Phường Hoàn Kiếm",
                "Phường Cửa Nam",
                "Phường Ba Đình",
                "Phường Ngọc Hà",
                "Phường Văn Miếu - Quốc Tử Giám",
                "Phường Đống Đa",
                "Phường Hai Bà Trưng",
                "Phường Cầu Giấy",
                "Phường Tây Hồ",
                "Xã Bát Tràng",
            ]
        ),
        (
            "Huế",
            "Thành phố",
            ["Phường Thuận Hóa", "Phường Phú Xuân", "Phường Kim Long", "Phường Vỹ Dạ"]
        ),
        (
            "Hải Phòng",
            "Thành phố",
            ["Phường Hồng Bàng", "Phường Lê Chân", "Phường Ngô Quyền", "Phường Hải An"]
        ),
        (
            "Đà Nẵng",
            "Thành phố",
            [
                "Phường Hải Châu",
                "Phường Hòa Cường",
                "Phường Thanh Khê",
                "Phường Sơn Trà",
                "Phường Ngũ Hành Sơn",
                "Phường Hội An",
            ]
        ),
        (
            "Hồ Chí Minh",
            "Thành phố",
            [
                "Phường Sài Gòn",
                "Phường Bến Thành",
                "Phường Tân Định",
                "Phường Cầu Ông Lãnh",
                "Phường Bàn Cờ",
                "Phường Xuân Hòa",
                "Phường Bình Thạnh",
                "Phường Thủ Đức",
            ]
        ),
        (
            "Cần Thơ",
            "Thành phố",
            ["Phường Ninh Kiều", "Phường Cái Khế", "Phường Tân An", "Phường An Bình"]
        ),
        // ===== 28 tỉnh =====
        ("Tuyên Quang", "Tỉnh", ["Phường Minh Xuân", "Phường Hà Giang 1"]),
        ("Cao Bằng", "Tỉnh", ["Phường Thục Phán", "Phường Tân Giang"]),
        ("Lai Châu", "Tỉnh", ["Phường Tân Phong", "Phường Đoàn Kết"]),
        ("Lào Cai", "Tỉnh", ["Phường Lào Cai", "Phường Cam Đường", "Phường Yên Bái"]),
        ("Thái Nguyên", "Tỉnh", ["Phường Phan Đình Phùng", "Phường Gia Sàng"]),
        ("Điện Biên", "Tỉnh", ["Phường Điện Biên Phủ", "Phường Mường Thanh"]),
        ("Lạng Sơn", "Tỉnh", ["Phường Lương Văn Tri", "Phường Tam Thanh"]),
        ("Sơn La", "Tỉnh", ["Phường Tô Hiệu", "Phường Chiềng An"]),
        ("Phú Thọ", "Tỉnh", ["Phường Việt Trì", "Phường Vĩnh Phúc", "Phường Hòa Bình"]),
        ("Bắc Ninh", "Tỉnh", ["Phường Kinh Bắc", "Phường Bắc Giang"]),
        ("Quảng Ninh", "Tỉnh", ["Phường Hạ Long", "Phường Bãi Cháy"]),
        ("Hưng Yên", "Tỉnh", ["Phường Phố Hiến", "Phường Thái Bình"]),
        ("Ninh Bình", "Tỉnh", ["Phường Hoa Lư", "Phường Nam Định", "Phường Phủ Lý"]),
        ("Thanh Hóa", "Tỉnh", ["Phường Hạc Thành", "Phường Hàm Rồng"]),
        ("Nghệ An", "Tỉnh", ["Phường Thành Vinh", "Phường Trường Vinh"]),
        ("Hà Tĩnh", "Tỉnh", ["Phường Thành Sen", "Phường Trần Phú"]),
        ("Quảng Trị", "Tỉnh", ["Phường Đồng Hới", "Phường Đông Hà"]),
        ("Quảng Ngãi", "Tỉnh", ["Phường Cẩm Thành", "Phường Kon Tum"]),
        ("Gia Lai", "Tỉnh", ["Phường Pleiku", "Phường Quy Nhơn"]),
        ("Khánh Hòa", "Tỉnh", ["Phường Nha Trang", "Phường Phan Rang"]),
        ("Lâm Đồng", "Tỉnh", ["Phường Xuân Hương - Đà Lạt", "Phường Phan Thiết"]),
        ("Đắk Lắk", "Tỉnh", ["Phường Buôn Ma Thuột", "Phường Tuy Hòa"]),
        ("Đồng Nai", "Tỉnh", ["Phường Trấn Biên", "Phường Biên Hòa", "Phường Bình Phước"]),
        ("Tây Ninh", "Tỉnh", ["Phường Tân Ninh", "Phường Long An"]),
        ("Vĩnh Long", "Tỉnh", ["Phường Long Châu", "Phường Thanh Đức", "Phường Bến Tre"]),
        ("Đồng Tháp", "Tỉnh", ["Phường Mỹ Tho", "Phường Cao Lãnh"]),
        ("Cà Mau", "Tỉnh", ["Phường An Xuyên", "Phường Bạc Liêu"]),
        ("An Giang", "Tỉnh", ["Phường Long Xuyên", "Phường Rạch Giá", "Phường Châu Đốc"]),
    ];

    private static readonly (string Name, string Iso)[] Countries =
    [
        ("Việt Nam", "VN"),
        ("Lào", "LA"),
        ("Campuchia", "KH"),
        ("Thái Lan", "TH"),
        ("Trung Quốc", "CN"),
        ("Nhật Bản", "JP"),
        ("Hàn Quốc", "KR"),
    ];

    public static async Task SeedAsync(ApplicationDbContext db)
    {
        // QUOC_GIA: database nâng cấp đã có sẵn Việt Nam nên kiểm tra từng nước.
        var isoCodes = await db.Countries.Select(c => c.IsoCode).ToListAsync();
        foreach (var (name, iso) in Countries)
            if (!isoCodes.Contains(iso))
                db.Countries.Add(new Country { Name = name, IsoCode = iso });

        if (!await db.Provinces.AnyAsync())
            foreach (var (name, type, wards) in Provinces)
            {
                var province = new Province { Name = name, Type = type };
                foreach (var ward in wards)
                {
                    // "Phường Hoàn Kiếm" -> loại "Phường", tên "Hoàn Kiếm".
                    var wardType = ward.StartsWith("Xã ") ? "Xã" : "Phường";
                    province.Wards.Add(
                        new Ward { Name = ward[(wardType.Length + 1)..], Type = wardType }
                    );
                }
                db.Provinces.Add(province);
            }
        await db.SaveChangesAsync();
    }
}
