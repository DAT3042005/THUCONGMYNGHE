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
    public async Task<IActionResult> Add(int id, int qty = 1)
    {
        var p = await db.Products.FindAsync(id);
        if (p is not null && p.Status == "Active" && p.Stock > 0) { var cart = Cart; cart[id] = Math.Min(p.Stock, cart.GetValueOrDefault(id) + Math.Clamp(qty, 1, 20)); SaveCart(cart); TempData["Notice"] = "Đã thêm sản phẩm vào giỏ hàng."; }
        else TempData["Error"] = "Sản phẩm hiện không còn hàng.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(Dictionary<int, int> qty)
    {
        var cart = Cart;
        foreach (var (id, amount) in qty) { if (amount < 1) cart.Remove(id); else if (await db.Products.FindAsync(id) is { Status: "Active" } p) cart[id] = Math.Min(p.Stock, Math.Min(amount, 20)); }
        SaveCart(cart); return RedirectToAction(nameof(Index));
    }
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
        if (customer.Payment is not ("COD" or "BankTransfer")) ModelState.AddModelError(nameof(customer.Payment), "Phương thức thanh toán không hợp lệ.");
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
            var total = items.Sum(i => products[i.Product.Id].Price * i.Quantity);
            var order = new CustomerOrder { Code = "MV" + DateTime.Now.ToString("yyMMddHHmmss") + Guid.NewGuid().ToString("N")[..5].ToUpperInvariant(), CustomerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!, Total = total, Note = customer.Note };
            foreach (var item in items) { var product = products[item.Product.Id]; product.Stock -= item.Quantity; order.Items.Add(new OrderItem { ProductId = product.Id, ProductName = product.Name, Quantity = item.Quantity, UnitPrice = product.Price }); }
            order.Payment = new Payment { Method = customer.Payment, Status = customer.Payment == "COD" ? "Thanh toán khi nhận hàng" : "Chờ chuyển khoản", Amount = total };
            order.Shipment = new Shipment { Recipient = customer.Name, Phone = customer.Phone, Address = customer.Address, Status = "Chờ lấy hàng" };
            db.Orders.Add(order); await db.SaveChangesAsync(); await transaction.CommitAsync(); SaveCart([]);
            return RedirectToAction(nameof(Details), new { code = order.Code });
        }
        catch (DbUpdateException) { await transaction.RollbackAsync(); ModelState.AddModelError("", "Chưa lưu được đơn hàng. Vui lòng thử lại."); return View(new CheckoutViewModel(items, customer)); }
    }
    [Authorize]
    public async Task<IActionResult> Orders() { var id = users.GetUserId(User); var orders = await db.Orders.AsNoTracking().Where(o => o.CustomerId == id).Include(o => o.Items).Include(o => o.Payment).Include(o => o.Shipment).OrderByDescending(o => o.CreatedAt).ToListAsync(); return View(orders); }
    [Authorize]
    public async Task<IActionResult> Details(string code)
    {
        var id = users.GetUserId(User); var order = await db.Orders.AsNoTracking().Where(o => o.Code == code && o.CustomerId == id).Include(o => o.Items).Include(o => o.Payment).Include(o => o.Shipment).FirstOrDefaultAsync();
        ViewBag.BankTransferInfo = (config["BankTransfer:Info"] ?? "Tài khoản demo") + " · Nội dung: " + code;
        return order is null ? NotFound() : View(order);
    }
}
public sealed record CheckoutViewModel(IReadOnlyList<CartItem> Items, CustomerInput Customer);
