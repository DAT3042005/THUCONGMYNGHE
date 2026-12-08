using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Data;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

[Authorize(Roles = "Admin,Employee")]
public sealed class StaffController(ApplicationDbContext db) : Controller
{
    private static readonly string[] Statuses = ["Chờ xác nhận", "Đang chuẩn bị", "Đang giao", "Đã giao", "Đã hủy"];

    public async Task<IActionResult> Orders(string? q, string? status)
    {
        var query = db.Orders.Include(x => x.Customer).Include(x => x.Payment).Include(x => x.Shipment).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Code.Contains(q) || x.Customer.FullName.Contains(q) || x.Shipment!.Phone.Contains(q));
        if (!string.IsNullOrWhiteSpace(status) && Statuses.Contains(status)) query = query.Where(x => x.Status == status);
        ViewBag.Query = q; ViewBag.Status = status;
        return View(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await db.Orders.Include(x => x.Customer).Include(x => x.Items).Include(x => x.Payment).Include(x => x.Shipment).FirstOrDefaultAsync(x => x.Id == id);
        ViewBag.AllowedStatuses = order?.Status switch
        {
            "Chờ xác nhận" => new[] { "Đang chuẩn bị", "Đã hủy" },
            "Đang chuẩn bị" => new[] { "Đang giao", "Đã hủy" },
            "Đang giao" => new[] { "Đã giao" },
            _ => Array.Empty<string>()
        };
        return order is null ? NotFound() : View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        if (!Statuses.Contains(status)) return BadRequest();
        var order = await db.Orders.Include(x => x.Shipment).Include(x => x.Payment).Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (order is null) return NotFound();
        if (!CanTransition(order.Status, status))
        {
            TempData["Error"] = $"Không thể chuyển đơn từ “{order.Status}” sang “{status}”.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (status == "Đang chuẩn bị" && order.Payment?.Method == "BankTransfer" && order.Payment.Status != "Đã thanh toán")
        {
            TempData["Error"] = "Cần xác nhận chuyển khoản trước khi chuẩn bị đơn.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (status == "Đã hủy")
        {
            if (order.Payment?.Status == "Đã thanh toán")
            {
                TempData["Error"] = "Đơn đã thanh toán cần được hoàn tiền trước khi hủy.";
                return RedirectToAction(nameof(Details), new { id });
            }
            foreach (var item in order.Items)
            {
                var product = await db.Products.FindAsync(item.ProductId);
                if (product is not null) product.Stock += item.Quantity;
            }
        }

        order.Status = status;
        if (order.Shipment is not null)
        {
            order.Shipment.Status = status switch
            {
                "Đang chuẩn bị" => "Đang chuẩn bị",
                "Đang giao" => "Đang giao",
                "Đã giao" => "Đã giao",
                "Đã hủy" => "Đã hủy",
                _ => "Chờ lấy hàng"
            };
            if (status == "Đang giao") order.Shipment.SentAt = DateTime.UtcNow;
            if (status == "Đã giao")
            {
                order.Shipment.DeliveredAt = DateTime.UtcNow;
                if (order.Payment?.Method == "COD")
                {
                    order.Payment.Status = "Đã thanh toán";
                    order.Payment.PaidAt = DateTime.UtcNow;
                }
            }
        }
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã cập nhật trạng thái đơn hàng.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateShipping(int id, string? trackingCode, decimal fee)
    {
        var shipment = await db.Shipments.Include(x => x.Order).ThenInclude(x => x.Payment).Include(x => x.Order).ThenInclude(x => x.Items).FirstOrDefaultAsync(x => x.OrderId == id);
        if (shipment is null) return NotFound();
        if (shipment.Order.Status == "Đã hủy") return BadRequest("Đơn đã hủy.");
        if (fee < 0 || fee > 10_000_000) return BadRequest("Phí giao hàng không hợp lệ.");
        if (shipment.Order.Payment?.Status == "Đã thanh toán" && fee != shipment.Fee)
        {
            TempData["Error"] = "Không thể đổi phí của đơn đã thanh toán.";
            return RedirectToAction(nameof(Details), new { id });
        }

        shipment.TrackingCode = string.IsNullOrWhiteSpace(trackingCode) ? null : trackingCode.Trim();
        shipment.Fee = fee;
        shipment.Order.Total = shipment.Order.Items.Sum(x => x.UnitPrice * x.Quantity) + fee;
        if (shipment.Order.Payment is not null) shipment.Order.Payment.Amount = shipment.Order.Total;
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã cập nhật thông tin giao hàng và phí giao hàng.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPayment(int id, string? transactionCode)
    {
        var payment = await db.Payments.Include(x => x.Order).FirstOrDefaultAsync(x => x.OrderId == id);
        if (payment is null) return NotFound();
        if (payment.Method != "BankTransfer" || payment.Status != "Chờ chuyển khoản" || payment.Order.Status == "Đã hủy")
        {
            TempData["Error"] = "Chỉ xác nhận được khoản chuyển khoản đang chờ của đơn chưa hủy.";
            return RedirectToAction(nameof(Details), new { id });
        }
        payment.Status = "Đã thanh toán";
        payment.TransactionCode = string.IsNullOrWhiteSpace(transactionCode) ? null : transactionCode.Trim();
        payment.PaidAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã xác nhận thanh toán.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private static bool CanTransition(string current, string next) => current switch
    {
        "Chờ xác nhận" => next is "Đang chuẩn bị" or "Đã hủy",
        "Đang chuẩn bị" => next is "Đang giao" or "Đã hủy",
        "Đang giao" => next == "Đã giao",
        _ => false
    };
}
