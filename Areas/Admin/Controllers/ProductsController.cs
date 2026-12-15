using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Shop.Data;
using Shop.Models;
using Shop.Models.ViewModels;

namespace Shop.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ProductsController : Controller
{
    private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private const long MaxImageSize = 5 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public ProductsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<IActionResult> Index(string? q, int? categoryId)
    {
        var list = await _db.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => categoryId == null || p.CategoryId == categoryId)
            .OrderByDescending(p => p.Id).ToListAsync();

        if (!string.IsNullOrWhiteSpace(q))
            list = list.Where(p => p.Name.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        ViewBag.Q = q;
        ViewBag.CategoryId = categoryId;
        ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", categoryId);
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await FillCategories();
        return View(new ProductEditViewModel { Stock = 1 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductEditViewModel model)
    {
        ValidateImage(model.ImageFile);
        if (!ModelState.IsValid)
        {
            await FillCategories();
            return View(model);
        }

        var product = new Product { CreatedAt = DateTime.UtcNow };
        Apply(model, product);
        if (model.ImageFile is { Length: > 0 })
            product.ImageUrl = await SaveImage(model.ImageFile);

        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Товар «{product.Name}» добавлен.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await _db.Products.FindAsync(id);
        if (p is null) return NotFound();

        await FillCategories();
        return View(new ProductEditViewModel
        {
            Id = p.Id, Name = p.Name, Description = p.Description, Price = p.Price, Stock = p.Stock,
            CategoryId = p.CategoryId, IsActive = p.IsActive, ImageUrl = p.ImageUrl
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductEditViewModel model)
    {
        if (id != model.Id) return BadRequest();
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        ValidateImage(model.ImageFile);
        if (!ModelState.IsValid)
        {
            await FillCategories();
            return View(model);
        }

        var oldImage = product.ImageUrl;
        Apply(model, product);

        if (model.ImageFile is { Length: > 0 })
            product.ImageUrl = await SaveImage(model.ImageFile);
        else if (model.RemoveImage)
            product.ImageUrl = null;

        if (oldImage != product.ImageUrl) DeleteLocalImage(oldImage);

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Товар «{product.Name}» сохранён.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var p = await _db.Products.FindAsync(id);
        if (p is null) return NotFound();
        p.IsActive = !p.IsActive;
        await _db.SaveChangesAsync();
        TempData["Success"] = p.IsActive ? $"«{p.Name}» снова на витрине." : $"«{p.Name}» скрыт с витрины.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await _db.Products.FindAsync(id);
        if (p is null) return NotFound();
        _db.Products.Remove(p);    // в заказах сохранятся название и цена (ProductId станет NULL)
        await _db.SaveChangesAsync();
        DeleteLocalImage(p.ImageUrl);
        TempData["Success"] = $"Товар «{p.Name}» удалён.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- вспомогательное ----------
    private static void Apply(ProductEditViewModel m, Product p)
    {
        p.Name = m.Name.Trim();
        p.Description = m.Description?.Trim();
        p.Price = m.Price;
        p.Stock = m.Stock;
        p.CategoryId = m.CategoryId;
        p.IsActive = m.IsActive;
        p.ImageUrl = string.IsNullOrWhiteSpace(m.ImageUrl) ? null : m.ImageUrl.Trim();
    }

    private async Task FillCategories() =>
        ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");

    private void ValidateImage(IFormFile? file)
    {
        if (file is null || file.Length == 0) return;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExt.Contains(ext))
            ModelState.AddModelError(nameof(ProductEditViewModel.ImageFile), "Допустимы только изображения: jpg, png, webp, gif.");
        if (file.Length > MaxImageSize)
            ModelState.AddModelError(nameof(ProductEditViewModel.ImageFile), "Размер файла — не более 5 МБ.");
    }

    private async Task<string> SaveImage(IFormFile file)
    {
        var dir = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        await using var stream = System.IO.File.Create(Path.Combine(dir, name));
        await file.CopyToAsync(stream);
        return "/uploads/" + name;
    }

    private void DeleteLocalImage(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/")) return;
        var path = Path.Combine(_env.WebRootPath, "uploads", Path.GetFileName(url));
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
    }
}
