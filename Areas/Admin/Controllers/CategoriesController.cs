using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Data;
using Shop.Models;

namespace Shop.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class CategoriesController : Controller
{
    private readonly AppDbContext _db;
    public CategoriesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ViewBag.Counts = await _db.Products.Where(p => p.CategoryId != null)
            .GroupBy(p => p.CategoryId!.Value)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        return View(await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0 || name.Length > 100)
            TempData["Error"] = "Название категории: от 1 до 100 символов.";
        else if (await NameExists(name, 0))
            TempData["Error"] = $"Категория «{name}» уже существует.";
        else
        {
            _db.Categories.Add(new Category { Name = name });
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Категория «{name}» добавлена.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _db.Categories.FindAsync(id);
        return c is null ? NotFound() : View(c);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category model)
    {
        var c = await _db.Categories.FindAsync(id);
        if (c is null) return NotFound();

        model.Name = (model.Name ?? "").Trim();
        if (ModelState.IsValid && await NameExists(model.Name, id))
            ModelState.AddModelError(nameof(Category.Name), "Такая категория уже существует.");
        if (!ModelState.IsValid) return View(model);

        c.Name = model.Name;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Категория сохранена.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await _db.Categories.FindAsync(id);
        if (c is null) return NotFound();
        _db.Categories.Remove(c);   // у товаров категория станет пустой (SetNull)
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Категория «{c.Name}» удалена.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> NameExists(string name, int exceptId)
    {
        var names = await _db.Categories.Where(c => c.Id != exceptId).Select(c => c.Name).ToListAsync();
        return names.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
    }
}
