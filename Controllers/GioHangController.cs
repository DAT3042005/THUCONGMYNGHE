using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.DuLieu;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

public sealed class GioHangController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    IConfiguration config
) : Controller
{
    private const string CartKey = "cart";
    private const int MaxPerItem = 20;
    private Dictionary<int, int> Cart =>
        HttpContext.Session.GetString(CartKey) is { } json
            ? JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? []
            : [];

    private void SaveCart(Dictionary<int, int> cart) =>
        HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));

    private async Task<List<CartItem>> ItemsAsync()
    {
        var cart = Cart;
        var products = await db
            .Products.Where(p => cart.Keys.Contains(p.Id) && p.Status == "Active")
            .Include(p => p.Category)
            .Include(p => p.Images)
            .ToListAsync();
        return products
            .Select(p => new CartItem
            {
                Product = p,
                Quantity = Math.Min(cart.GetValueOrDefault(p.Id), p.Stock),
            })
            .Where(x => x.Quantity > 0)
            .ToList();
    }

    public async Task<IActionResult> Index() => View(await ItemsAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Them(int id, int qty = 1, string? returnUrl = null)
    {
        var p = await db.Products.FindAsync(id);
        if (p is not null && p.Status == "Active" && p.Stock > 0)
        {
            var cart = Cart;
            cart[id] = Math.Min(
                Math.Min(p.Stock, MaxPerItem),
                cart.GetValueOrDefault(id) + Math.Clamp(qty, 1, MaxPerItem)
            );
            SaveCart(cart);
            TempData["Notice"] = $"Đã thêm “{p.Name}” vào giỏ hàng.";
        }
        else
            TempData["Error"] = "Sản phẩm hiện không còn hàng.";
        return Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl!)
            : RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhat(Dictionary<int, int> qty)
    {
        var cart = Cart;
        foreach (var (id, amount) in qty)
        {
            if (amount < 1)
                cart.Remove(id);
            else if (await db.Products.FindAsync(id) is { Status: "Active" } p)
                cart[id] = Math.Min(p.Stock, Math.Min(amount, MaxPerItem));
        }
        SaveCart(cart);
        TempData["Notice"] = "Đã cập nhật giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Xoa(int id)
    {
        var cart = Cart;
        if (cart.Remove(id))
        {
            SaveCart(cart);
            TempData["Notice"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult XoaHet()
    {
        SaveCart([]);
        TempData["Notice"] = "Đã xóa toàn bộ giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> DatHang()
    {
        var items = await ItemsAsync();
        if (items.Count == 0)
            return RedirectToAction(nameof(Index));
        var user = await users.GetUserAsync(User);
        // Điền sẵn địa chỉ của lần giao hàng gần nhất (nếu có).
        var last = await db
            .Shipments.AsNoTracking()
            .Where(s => s.Order.CustomerId == user!.Id && s.WardId != null)
            .OrderByDescending(s => s.Order.CreatedAt)
            .Select(s => new
            {
                s.Address,
                s.WardId,
                s.Ward!.ProvinceId,
            })
            .FirstOrDefaultAsync();
        var customer = new CustomerInput
        {
            Name = user?.FullName ?? "",
            Phone = user?.PhoneNumber ?? "",
            Address = last?.Address ?? "",
            WardId = last?.WardId,
            ProvinceId = last?.ProvinceId,
        };
        return View(await CheckoutModelAsync(items, customer));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatHang(CustomerInput customer)
    {
        // Đơn mới chỉ nhận thanh toán khi nhận hàng (COD).
        if (customer.PaymentMethodId != PaymentMethod.Cod)
            ModelState.AddModelError(
                nameof(customer.PaymentMethodId),
                "Phương thức thanh toán không hợp lệ."
            );
        var ward = customer.WardId is null
            ? null
            : await db
                .Wards.Include(w => w.Province)
                .FirstOrDefaultAsync(w => w.Id == customer.WardId);
        if (customer.WardId is not null && ward is null)
            ModelState.AddModelError(nameof(customer.WardId), "Phường/xã không hợp lệ.");
        if (ward is not null)
            customer.ProvinceId = ward.ProvinceId;
        var items = await ItemsAsync();
        if (items.Count == 0)
            return RedirectToAction(nameof(Index));
        if (!ModelState.IsValid)
            return View(await CheckoutModelAsync(items, customer));
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var ids = items.Select(x => x.Product.Id).ToArray();
            var products = await db
                .Products.Where(p => ids.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);
            if (
                items.Any(i =>
                    !products.TryGetValue(i.Product.Id, out var current)
                    || current.Stock < i.Quantity
                    || current.Status != "Active"
                )
            )
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(
                    "",
                    "Có sản phẩm vừa hết hàng. Vui lòng cập nhật giỏ hàng."
                );
                return View(await CheckoutModelAsync(await ItemsAsync(), customer));
            }
            // Người đặt hàng phải là một KHACH_HANG (quan hệ DAT trong ERD).
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            await HoSoNguoiDung.EnsureCustomerAsync(db, userId);
            var subtotal = items.Sum(i => products[i.Product.Id].Price * i.Quantity);
            var fee = ShopRules.ShippingFee(subtotal);
            var order = new CustomerOrder
            {
                CustomerId = userId,
                Total = subtotal + fee,
                Note = customer.Note?.Trim(),
            };
            foreach (var item in items)
            {
                var product = products[item.Product.Id];
                product.Stock -= item.Quantity;
                order.Items.Add(
                    new OrderItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price,
                    }
                );
            }
            order.Payment = new Payment
            {
                PaymentMethodId = PaymentMethod.Cod,
                Status = "Thanh toán khi nhận hàng",
                Amount = order.Total,
            };
            order.Shipment = new Shipment
            {
                Recipient = customer.Name.Trim(),
                Phone = customer.Phone.Trim(),
                Address = customer.Address.Trim(),
                WardId = ward!.Id,
                Fee = fee,
                Status = "Chờ lấy hàng",
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            SaveCart([]);
            TempData["Notice"] = "Đặt hàng thành công! Cảm ơn bạn đã ủng hộ Mộc Việt.";
            return RedirectToAction(nameof(ChiTietDonHang), new { id = order.Id });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError("", "Chưa lưu được đơn hàng. Vui lòng thử lại.");
            return View(await CheckoutModelAsync(items, customer));
        }
    }

    /// <summary>Gói dữ liệu cho trang đặt hàng: giỏ hàng, tỉnh/thành kèm phường/xã, phương thức thanh toán.</summary>
    private async Task<CheckoutViewModel> CheckoutModelAsync(
        IReadOnlyList<CartItem> items,
        CustomerInput customer
    ) =>
        new(items, customer)
        {
            Provinces = await db
                .Provinces.AsNoTracking()
                .Include(p => p.Wards)
                .Where(p => p.Wards.Any())
                .OrderBy(p => p.Name)
                .ToListAsync(),
            PaymentMethods = await db
                .PaymentMethods.AsNoTracking()
                .Where(m => m.Id == PaymentMethod.Cod)
                .ToListAsync(),
        };

    [Authorize]
    public async Task<IActionResult> DonHang(string? status)
    {
        var id = users.GetUserId(User);
        var query = db.Orders.AsNoTracking().Where(o => o.CustomerId == id);
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(o => o.Status == status);
        ViewBag.Status = status;
        return View(
            await query
                .Include(o => o.Items)
                .Include(o => o.Payment)
                .Include(o => o.Shipment)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync()
        );
    }

    [Authorize]
    public async Task<IActionResult> ChiTietDonHang(int id)
    {
        // Chỉ xem được đơn của chính mình.
        var userId = users.GetUserId(User);
        var order = await db
            .Orders.AsNoTracking()
            .Where(o => o.Id == id && o.CustomerId == userId)
            .Include(o => o.Items)
            .Include(o => o.Payment)
                .ThenInclude(p => p!.PaymentMethod)
            .Include(o => o.Shipment)
                .ThenInclude(s => s!.Ward)
                    .ThenInclude(w => w!.Province)
            .FirstOrDefaultAsync();
        if (order is null)
            return NotFound();
        ViewBag.BankTransferInfo =
            (config["BankTransfer:Info"] ?? "Tài khoản demo") + " · Nội dung: " + order.DisplayCode;
        return View(order);
    }

    public static bool CanCustomerCancel(CustomerOrder order) =>
        order.Status == "Chờ xác nhận" && order.Payment?.Status != "Đã thanh toán";

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyDon(int id)
    {
        var userId = users.GetUserId(User);
        var order = await db
            .Orders.Include(o => o.Items)
            .Include(o => o.Payment)
            .Include(o => o.Shipment)
            .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == userId);
        if (order is null)
            return NotFound();
        if (!CanCustomerCancel(order))
        {
            TempData["Error"] =
                "Đơn hàng đã được xử lý hoặc đã thanh toán nên không thể tự hủy. Vui lòng liên hệ cửa hàng.";
            return RedirectToAction(nameof(ChiTietDonHang), new { id });
        }
        await XuLyDonHang.CancelAsync(db, order);
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã hủy đơn hàng.";
        return RedirectToAction(nameof(ChiTietDonHang), new { id });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatLai(int id)
    {
        var userId = users.GetUserId(User);
        var items = await db
            .OrderItems.AsNoTracking()
            .Where(i => i.OrderId == id && i.Order.CustomerId == userId)
            .Select(i => new { i.ProductId, i.Quantity })
            .ToListAsync();
        if (items.Count == 0)
            return NotFound();
        var ids = items.Select(i => i.ProductId).ToArray();
        var products = await db
            .Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.Status == "Active" && p.Stock > 0)
            .ToDictionaryAsync(p => p.Id);
        var cart = Cart;
        var added = 0;
        foreach (var item in items)
            if (products.TryGetValue(item.ProductId, out var p))
            {
                cart[p.Id] = Math.Min(
                    Math.Min(p.Stock, MaxPerItem),
                    cart.GetValueOrDefault(p.Id) + item.Quantity
                );
                added++;
            }
        SaveCart(cart);
        if (added == 0)
            TempData["Error"] = "Các sản phẩm trong đơn này hiện không còn bán.";
        else
            TempData["Notice"] =
                added < items.Count
                    ? "Đã thêm vào giỏ các sản phẩm còn hàng; một số sản phẩm đã ngừng bán hoặc hết hàng."
                    : "Đã thêm lại các sản phẩm vào giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }
}

public sealed record CheckoutViewModel(IReadOnlyList<CartItem> Items, CustomerInput Customer)
{
    public IReadOnlyList<Province> Provinces { get; init; } = [];
    public IReadOnlyList<PaymentMethod> PaymentMethods { get; init; } = [];
    public decimal Subtotal => Items.Sum(x => x.LineTotal);
    public decimal ShippingFee => ShopRules.ShippingFee(Subtotal);
    public decimal Total => Subtotal + ShippingFee;
}
