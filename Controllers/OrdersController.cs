using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Data;
using Shop.Models;

namespace Shop.Controllers;

/// <summary>Заказы текущего пользователя.</summary>
[Authorize]
public class OrdersController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public OrdersController(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        var orders = await _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.Id)
            .ToListAsync();
        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);
        return order is null ? NotFound() : View(order);
    }

    /// <summary>Пользователь может отменить заказ, пока он не взят в работу.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = _userManager.GetUserId(User);
        var order = await _db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);
        if (order is null) return NotFound();

        if (order.Status != OrderStatus.New)
        {
            TempData["Error"] = "Этот заказ уже нельзя отменить.";
        }
        else
        {
            order.Status = OrderStatus.Cancelled;
            foreach (var i in order.Items)
                if (i.Product != null) i.Product.Stock += i.Quantity;   // возвращаем на склад
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Заказ №{order.Id} отменён.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
