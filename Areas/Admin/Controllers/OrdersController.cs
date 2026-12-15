using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Data;
using Shop.Models;

namespace Shop.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class OrdersController : Controller
{
    private readonly AppDbContext _db;
    public OrdersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(OrderStatus? status)
    {
        var orders = await _db.Orders.AsNoTracking()
            .Include(o => o.User).Include(o => o.Items)
            .Where(o => status == null || o.Status == status)
            .OrderByDescending(o => o.Id)
            .ToListAsync();
        ViewBag.Status = status;
        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.User).Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, OrderStatus status)
    {
        var order = await _db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();

        // При отмене — возвращаем товар на склад, при «восстановлении» из отмены — снова списываем
        if (order.Status != OrderStatus.Cancelled && status == OrderStatus.Cancelled)
            foreach (var i in order.Items) { if (i.Product != null) i.Product.Stock += i.Quantity; }
        else if (order.Status == OrderStatus.Cancelled && status != OrderStatus.Cancelled)
            foreach (var i in order.Items) { if (i.Product != null) i.Product.Stock = Math.Max(0, i.Product.Stock - i.Quantity); }

        order.Status = status;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Статус заказа №{order.Id} изменён.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
