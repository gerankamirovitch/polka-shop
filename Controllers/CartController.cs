using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Data;
using Shop.Infrastructure;
using Shop.Models;
using Shop.Models.ViewModels;

namespace Shop.Controllers;

public class CartController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public CartController(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index() => View(await LoadCart());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int id, int quantity = 1, string? returnUrl = null)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (product is null) return NotFound();

        var cart = Cart.Get(HttpContext.Session);
        var newQty = (cart.TryGetValue(id, out var q) ? q : 0) + Math.Max(1, quantity);
        if (newQty > product.Stock)
        {
            newQty = product.Stock;
            TempData["Error"] = $"На складе только {product.Stock} шт. товара «{product.Name}».";
        }
        else
        {
            TempData["Success"] = $"«{product.Name}» добавлен в корзину.";
        }

        if (newQty > 0) cart[id] = newQty; else cart.Remove(id);
        Cart.Save(HttpContext.Session, cart);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, int quantity)
    {
        var cart = Cart.Get(HttpContext.Session);
        if (quantity <= 0)
        {
            cart.Remove(id);
        }
        else
        {
            var stock = await _db.Products.Where(p => p.Id == id).Select(p => p.Stock).FirstOrDefaultAsync();
            if (quantity > stock)
            {
                quantity = stock;
                TempData["Error"] = $"Доступно только {stock} шт.";
            }
            if (quantity > 0) cart[id] = quantity; else cart.Remove(id);
        }
        Cart.Save(HttpContext.Session, cart);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        var cart = Cart.Get(HttpContext.Session);
        cart.Remove(id);
        Cart.Save(HttpContext.Session, cart);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        Cart.Clear(HttpContext.Session);
        return RedirectToAction(nameof(Index));
    }

    // ---------- Оформление заказа (только для вошедших пользователей) ----------
    [Authorize, HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var cart = await LoadCart();
        if (cart.Lines.Count == 0) return RedirectToAction(nameof(Index));

        var user = await _userManager.GetUserAsync(User);
        return View(new CheckoutViewModel
        {
            Cart = cart,
            Address = user?.Address ?? "",
            Phone = user?.PhoneNumber ?? ""
        });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        var raw = Cart.Get(HttpContext.Session);
        if (raw.Count == 0) return RedirectToAction(nameof(Index));

        var ids = raw.Keys.ToList();
        var products = await _db.Products.Where(p => ids.Contains(p.Id) && p.IsActive).ToListAsync();

        foreach (var (pid, qty) in raw)
        {
            var p = products.FirstOrDefault(x => x.Id == pid);
            if (p is null)
                ModelState.AddModelError("", "Один из товаров больше недоступен — он удалён из корзины.");
            else if (p.Stock < qty)
                ModelState.AddModelError("", $"«{p.Name}»: на складе осталось {p.Stock} шт.");
        }

        if (!ModelState.IsValid)
        {
            model.Cart = await LoadCart();
            return View(model);
        }

        var order = new Order
        {
            UserId = _userManager.GetUserId(User)!,
            Address = model.Address.Trim(),
            Phone = model.Phone.Trim(),
            Comment = model.Comment,
            Status = OrderStatus.New,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var p in products)
        {
            var qty = raw[p.Id];
            order.Items.Add(new OrderItem { ProductId = p.Id, ProductName = p.Name, Price = p.Price, Quantity = qty });
            p.Stock -= qty;   // списываем со склада
        }
        order.Total = order.Items.Sum(i => i.Price * i.Quantity);

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        Cart.Clear(HttpContext.Session);
        TempData["Success"] = $"Заказ №{order.Id} оформлен! Мы свяжемся с вами для подтверждения.";
        return RedirectToAction("Details", "Orders", new { id = order.Id });
    }

    /// <summary>Загружает товары из корзины, убирая удалённые/скрытые.</summary>
    private async Task<CartViewModel> LoadCart()
    {
        var raw = Cart.Get(HttpContext.Session);
        var ids = raw.Keys.ToList();
        var products = await _db.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => ids.Contains(p.Id) && p.IsActive).ToListAsync();

        if (products.Count != raw.Count)
        {
            foreach (var id in ids.Where(id => products.All(p => p.Id != id))) raw.Remove(id);
            Cart.Save(HttpContext.Session, raw);
        }

        return new CartViewModel
        {
            Lines = products.Select(p => new CartLine { Product = p, Quantity = raw[p.Id] }).ToList()
        };
    }
}
