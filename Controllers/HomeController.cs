using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Data;
using Shop.Models;
using Shop.Models.ViewModels;

namespace Shop.Controllers;

/// <summary>Витрина товаров.</summary>
public class HomeController : Controller
{
    private const int PageSize = 9;
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? q, int? categoryId, string sort = "new", int page = 1)
    {
        var query = _db.Products.AsNoTracking().Include(p => p.Category).Where(p => p.IsActive);
        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId);

        var list = await query.ToListAsync();

        // Поиск выполняется в памяти: функция lower() в SQLite не работает с кириллицей
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            list = list.Where(p =>
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (p.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        list = sort switch
        {
            "cheap" => list.OrderBy(p => p.Price).ToList(),
            "expensive" => list.OrderByDescending(p => p.Price).ToList(),
            "name" => list.OrderBy(p => p.Name).ToList(),
            _ => list.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).ToList()
        };

        var totalPages = Math.Max(1, (int)Math.Ceiling(list.Count / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var vm = new ShowcaseViewModel
        {
            Products = list.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
            Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            Q = q,
            CategoryId = categoryId,
            Sort = sort,
            Page = page,
            TotalPages = totalPages,
            TotalCount = list.Count
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products.AsNoTracking().Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (product is null || (!product.IsActive && !User.IsInRole(Roles.Admin)))
            return NotFound();

        ViewBag.Similar = await _db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Id != id && p.CategoryId == product.CategoryId)
            .OrderBy(p => p.Id).Take(4).ToListAsync();
        return View(product);
    }

    /// <summary>Страница ошибок 404/403 и т.п. (UseStatusCodePagesWithReExecute → /Home/StatusCode).</summary>
    [ActionName("StatusCode")]
    public IActionResult HttpStatus(int code)
    {
        ViewBag.Code = code;
        return View("StatusCode");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewBag.RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }
}
