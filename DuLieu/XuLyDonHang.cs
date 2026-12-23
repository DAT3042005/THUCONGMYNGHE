using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.DuLieu;

public static class XuLyDonHang
{
    /// <summary>Hủy đơn: hoàn lại tồn kho và cập nhật trạng thái đơn, giao hàng, thanh toán. Order phải được load kèm Items, Payment, Shipment.</summary>
    public static async Task CancelAsync(ApplicationDbContext db, CustomerOrder order)
    {
        var ids = order.Items.Select(i => i.ProductId).Distinct().ToArray();
        var products = await db
            .Products.Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);
        foreach (var item in order.Items)
            if (products.TryGetValue(item.ProductId, out var product))
                product.Stock += item.Quantity;
        order.Status = "Đã hủy";
        if (order.Shipment is not null)
            order.Shipment.Status = "Đã hủy";
        if (order.Payment is not null && order.Payment.Status != "Đã thanh toán")
            order.Payment.Status = "Đã hủy";
    }
}

/// <summary>Quy tắc chuyển trạng thái đơn hàng, dùng chung cho trang nhân viên và kiểm tra phía máy chủ.</summary>
public static class OrderWorkflow
{
    public const string Pending = "Chờ xác nhận",
        Preparing = "Đang chuẩn bị",
        Shipping = "Đang giao",
        Delivered = "Đã giao",
        Cancelled = "Đã hủy";

    /// <summary>Các bước theo thứ tự xử lý (không gồm Đã hủy).</summary>
    public static readonly string[] Flow = [Pending, Preparing, Shipping, Delivered];
    public static readonly string[] All = [.. Flow, Cancelled];

    public static readonly IReadOnlyDictionary<string, string> Hints = new Dictionary<
        string,
        string
    >
    {
        [Pending] = "Đơn mới, chưa xử lý",
        [Preparing] = "Đã xác nhận, đang đóng gói",
        [Shipping] = "Đã giao cho đơn vị vận chuyển",
        [Delivered] = "Khách đã nhận hàng (COD được ghi nhận đã thanh toán)",
        [Cancelled] = "Hủy đơn và hoàn lại tồn kho",
    };

    /// <summary>Trả về lý do không thể chuyển sang <paramref name="target"/>, hoặc null nếu được phép.</summary>
    public static string? BlockReason(CustomerOrder order, string target)
    {
        if (!All.Contains(target))
            return "Trạng thái không hợp lệ";
        if (order.Status == target)
            return "Trạng thái hiện tại";
        if (order.Status is Delivered or Cancelled)
            return $"Đơn {order.Status.ToLowerInvariant()}, không thể thay đổi";
        var paid = order.Payment?.Status == "Đã thanh toán";
        if (target == Cancelled)
            return paid ? "Đơn đã thanh toán, cần hoàn tiền trước khi hủy" : null;
        if (Array.IndexOf(Flow, target) < Array.IndexOf(Flow, order.Status))
            return "Không thể quay lại bước trước";
        if (order.Payment is { PaymentMethodId: not PaymentMethod.Cod } && !paid)
            return "Cần xác nhận chuyển khoản trước";
        return null;
    }
}
