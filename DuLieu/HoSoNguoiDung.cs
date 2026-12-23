using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.DuLieu;

/// <summary>
/// Tạo dòng KHACH_HANG / NHAN_VIEN cho một NGUOI_DUNG khi cần (chưa gọi SaveChanges).
/// </summary>
public static class HoSoNguoiDung
{
    public static async Task<CustomerProfile> EnsureCustomerAsync(
        ApplicationDbContext db,
        string userId
    )
    {
        var customer = await db.Customers.FindAsync(userId);
        if (customer is null)
        {
            customer = new CustomerProfile { UserId = userId };
            db.Customers.Add(customer);
        }
        return customer;
    }

    public static async Task<StaffProfile> EnsureStaffAsync(
        ApplicationDbContext db,
        string userId,
        string? position = null
    )
    {
        var staff = await db.Staff.FindAsync(userId);
        if (staff is null)
        {
            staff = new StaffProfile
            {
                UserId = userId,
                Position = string.IsNullOrWhiteSpace(position)
                    ? "Nhân viên bán hàng"
                    : position.Trim(),
            };
            db.Staff.Add(staff);
        }
        else if (staff.WorkStatus != "Đang làm việc")
            staff.WorkStatus = "Đang làm việc";
        return staff;
    }
}
