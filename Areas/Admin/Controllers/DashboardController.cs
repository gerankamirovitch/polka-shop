using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Data;
using Shop.Models;
using Shop.Models.ViewModels;

namespace Shop.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]   // обычный пользователь получит 403 → /Account/AccessDenied
public class DashboardController : Controller
{
    private readonly AppDbContext _db;
    public DashboardController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var totals = await _db.Orders.Where(o => o.Status != OrderStatus.Cancelled).Select(o => o.Total).ToListAsync();
        var vm = new DashboardViewModel
        {
            ProductsCount = await _db.Products.CountAsync(),
            ActiveProductsCount = await _db.Products.CountAsync(p => p.IsActive),
            CategoriesCount = await _db.Categories.CountAsync(),
            UsersCount = await _db.Users.CountAsync(),
            OrdersCount = await _db.Orders.CountAsync(),
            NewOrdersCount = await _db.Orders.CountAsync(o => o.Status == OrderStatus.New),
            Revenue = totals.Sum(),
            LastOrders = await _db.Orders.AsNoTracking().Include(o => o.User)
                .OrderByDescending(o => o.Id).Take(5).ToListAsync(),
            LowStock = await _db.Products.AsNoTracking().Where(p => p.Stock < 10)
                .OrderBy(p => p.Stock).Take(5).ToListAsync()
        };
        return View(vm);
    }
}
