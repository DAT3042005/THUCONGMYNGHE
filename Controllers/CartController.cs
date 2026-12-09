using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThuCongMyNghe.Data;
using ThuCongMyNghe.Models;

namespace ThuCongMyNghe.Controllers;

public sealed class CartController(ApplicationDbContext db, UserManager<ApplicationUser> users, IConfiguration config) : Controller
{
    private const string CartKey = "cart";
    private const int MaxPerItem = 20;
    private Dictionary<int, int> Cart => HttpContext.Session.GetString(CartKey) is { } json ? JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? [] : [];
    private void SaveCart(Dictionary<int, int> cart) => HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));
    private async Task<List<CartItem>> ItemsAsync()
    {
        var cart = Cart;
        var products = await db.Products.Where(p => cart.Keys.Contains(p.Id) && p.Status == "Active").Include(p => p.Category).Include(p => p.Images).ToListAsync();
        return products.Select(p => new CartItem { Product = p, Quantity = Math.Min(cart.GetValueOrDefault(p.Id), p.Stock) }).Where(x => x.Quantity > 0).ToList();
    }
    public async Task<IActionResult> Index() => View(await ItemsAsync());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int id, int qty = 1, string? returnUrl = null)
    {
        var p = await db.Products.FindAsync(id);
        if (p is not null && p.Status == "Active" && p.Stock > 0) { var cart = Cart; cart[id] = Math.Min(Math.Min(p.Stock, MaxPerItem), cart.GetValueOrDefault(id) + Math.Clamp(qty, 1, MaxPerItem)); SaveCart(cart); TempData["Notice"] = $"Đã thêm “{p.Name}” vào giỏ hàng."; }
        else TempData["Error"] = "Sản phẩm hiện không còn hàng.";
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(Dictionary<int, int> qty)
    {
        var cart = Cart;
        foreach (var (id, amount) in qty) { if (amount < 1) cart.Remove(id); else if (await db.Products.FindAsync(id) is { Status: "Active" } p) cart[id] = Math.Min(p.Stock, Math.Min(amount, MaxPerItem)); }
        SaveCart(cart); TempData["Notice"] = "Đã cập nhật giỏ hàng."; return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        var cart = Cart;
        if (cart.Remove(id)) { SaveCart(cart); TempData["Notice"] = "Đã xóa sản phẩm khỏi giỏ hàng."; }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Clear() { SaveCart([]); TempData["Notice"] = "Đã xóa toàn bộ giỏ hàng."; return RedirectToAction(nameof(Index)); }

    [Authorize, HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var items = await ItemsAsync(); if (items.Count == 0) return RedirectToAction(nameof(Index));
        var user = await users.GetUserAsync(User);
        return View(new CheckoutViewModel(items, new CustomerInput { Name = user?.FullName ?? "", Phone = user?.PhoneNumber ?? "", Address = user?.Address ?? "" }));
    }
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CustomerInput customer)
    {
        if (customer.Payment != "COD") ModelState.AddModelError(nameof(customer.Payment), "Phương thức thanh toán không hợp lệ.");
        var items = await ItemsAsync(); if (items.Count == 0) return RedirectToAction(nameof(Index));
        if (!ModelState.IsValid) return View(new CheckoutViewModel(items, customer));
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var ids = items.Select(x => x.Product.Id).ToArray();
            var products = await db.Products.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
            if (items.Any(i => !products.TryGetValue(i.Product.Id, out var current) || current.Stock < i.Quantity || current.Status != "Active"))
            {
                await transaction.RollbackAsync(); ModelState.AddModelError("", "Có sản phẩm vừa hết hàng. Vui lòng cập nhật giỏ hàng."); return View(new CheckoutViewModel(await ItemsAsync(), customer));
            }
            var subtotal = items.Sum(i => products[i.Product.Id].Price * i.Quantity);
            var fee = ShopRules.ShippingFee(subtotal);
            var order = new CustomerOrder { Code = "MV" + DateTime.Now.ToString("yyMMddHHmmss") + Guid.NewGuid().ToString("N")[..5].ToUpperInvariant(), CustomerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!, Total = subtotal + fee, Note = customer.Note?.Trim() };
            foreach (var item in items) { var product = products[item.Product.Id]; product.Stock -= item.Quantity; order.Items.Add(new OrderItem { ProductId = product.Id, ProductName = product.Name, Quantity = item.Quantity, UnitPrice = product.Price }); }
            order.Payment = new Payment { Method = customer.Payment, Status = customer.Payment == "COD" ? "Thanh toán khi nhận hàng" : "Chờ chuyển khoản", Amount = order.Total };
            order.Shipment = new Shipment { Recipient = customer.Name.Trim(), Phone = customer.Phone.Trim(), Address = customer.Address.Trim(), Fee = fee, Status = "Chờ lấy hàng" };
            db.Orders.Add(order); await db.SaveChangesAsync(); await transaction.CommitAsync(); SaveCart([]);
            var user = await users.GetUserAsync(User);
            if (user is not null && string.IsNullOrWhiteSpace(user.Address)) { user.Address = order.Shipment.Address; await users.UpdateAsync(user); }
            TempData["Notice"] = "Đặt hàng thành công! Cảm ơn bạn đã ủng hộ Mộc Việt.";
            return RedirectToAction(nameof(Details), new { code = order.Code });
        }
        catch (DbUpdateException) { await transaction.RollbackAsync(); ModelState.AddModelError("", "Chưa lưu được đơn hàng. Vui lòng thử lại."); return View(new CheckoutViewModel(items, customer)); }
    }
    [Authorize]
    public async Task<IActionResult> Orders(string? status)
    {
        var id = users.GetUserId(User);
        var query = db.Orders.AsNoTracking().Where(o => o.CustomerId == id);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(o => o.Status == status);
        ViewBag.Status = status;
        return View(await query.Include(o => o.Items).Include(o => o.Payment).Include(o => o.Shipment).OrderByDescending(o => o.CreatedAt).ToListAsync());
    }
    [Authorize]
    public async Task<IActionResult> Details(string code)
    {
        var id = users.GetUserId(User); var order = await db.Orders.AsNoTracking().Where(o => o.Code == code && o.CustomerId == id).Include(o => o.Items).Include(o => o.Payment).Include(o => o.Shipment).FirstOrDefaultAsync();
        if (order is null) return NotFound();
        ViewBag.BankTransferInfo = (config["BankTransfer:Info"] ?? "Tài khoản demo") + " · Nội dung: " + code;
        if (order.Status == "Đã giao")
        {
            // Đánh giá được viết ngay tại đơn đã giao; sản phẩm đã ngừng bán thì không đánh giá được.
            var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
            ViewBag.ReviewableIds = (await db.Products.Where(p => productIds.Contains(p.Id) && p.Status == "Active").Select(p => p.Id).ToListAsync()).ToHashSet();
            ViewBag.MyReviews = await db.Reviews.AsNoTracking().Where(r => r.UserId == id && productIds.Contains(r.ProductId)).ToDictionaryAsync(r => r.ProductId);
        }
        return View(order);
    }
    public static bool CanCustomerCancel(CustomerOrder order) => order.Status == "Chờ xác nhận" && order.Payment?.Status != "Đã thanh toán";

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(string code)
    {
        var id = users.GetUserId(User);
        var order = await db.Orders.Include(o => o.Items).Include(o => o.Payment).Include(o => o.Shipment).FirstOrDefaultAsync(o => o.Code == code && o.CustomerId == id);
        if (order is null) return NotFound();
        if (!CanCustomerCancel(order)) { TempData["Error"] = "Đơn hàng đã được xử lý hoặc đã thanh toán nên không thể tự hủy. Vui lòng liên hệ cửa hàng."; return RedirectToAction(nameof(Details), new { code }); }
        await OrderOperations.CancelAsync(db, order);
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã hủy đơn hàng.";
        return RedirectToAction(nameof(Details), new { code });
    }
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reorder(string code)
    {
        var id = users.GetUserId(User);
        var items = await db.OrderItems.AsNoTracking().Where(i => i.Order.Code == code && i.Order.CustomerId == id).Select(i => new { i.ProductId, i.Quantity }).ToListAsync();
        if (items.Count == 0) return NotFound();
        var ids = items.Select(i => i.ProductId).ToArray();
        var products = await db.Products.AsNoTracking().Where(p => ids.Contains(p.Id) && p.Status == "Active" && p.Stock > 0).ToDictionaryAsync(p => p.Id);
        var cart = Cart; var added = 0;
        foreach (var item in items)
            if (products.TryGetValue(item.ProductId, out var p)) { cart[p.Id] = Math.Min(Math.Min(p.Stock, MaxPerItem), cart.GetValueOrDefault(p.Id) + item.Quantity); added++; }
        SaveCart(cart);
        if (added == 0) TempData["Error"] = "Các sản phẩm trong đơn này hiện không còn bán.";
        else TempData["Notice"] = added < items.Count ? "Đã thêm vào giỏ các sản phẩm còn hàng; một số sản phẩm đã ngừng bán hoặc hết hàng." : "Đã thêm lại các sản phẩm vào giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }
}
public sealed record CheckoutViewModel(IReadOnlyList<CartItem> Items, CustomerInput Customer)
{
    public decimal Subtotal => Items.Sum(x => x.LineTotal);
    public decimal ShippingFee => ShopRules.ShippingFee(Subtotal);
    public decimal Total => Subtotal + ShippingFee;
}
