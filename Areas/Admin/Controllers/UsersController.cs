using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Data;
using Shop.Models;
using Shop.Models.ViewModels;

namespace Shop.Areas.Admin.Controllers;

/// <summary>Управление пользователями: создание, изменение данных и ролей, блокировка, удаление.</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class UsersController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;

    public UsersController(AppDbContext db, UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
    {
        _db = db;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<IActionResult> Index(string? q, string? role)
    {
        var users = await _userManager.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();
        var userRoles = await _db.UserRoles
            .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
            .ToListAsync();

        var list = users.Select(u => new UserListItem
        {
            Id = u.Id,
            Email = u.Email ?? u.UserName ?? "",
            FullName = u.FullName,
            PhoneNumber = u.PhoneNumber,
            RegisteredAt = u.RegisteredAt,
            IsLocked = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow,
            Roles = userRoles.Where(x => x.UserId == u.Id).Select(x => x.Name!).OrderBy(x => x).ToList()
        });

        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim();
            list = list.Where(u => u.Email.Contains(t, StringComparison.OrdinalIgnoreCase)
                                || u.FullName.Contains(t, StringComparison.OrdinalIgnoreCase)
                                || (u.PhoneNumber?.Contains(t) ?? false));
        }
        if (!string.IsNullOrEmpty(role))
            list = list.Where(u => u.Roles.Contains(role));

        ViewBag.Q = q;
        ViewBag.Role = role;
        ViewBag.CurrentUserId = _userManager.GetUserId(User);
        return View(list.ToList());
    }

    [HttpGet]
    public IActionResult Create() => View(new UserCreateViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new AppUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber
        };
        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            return View(model);
        }

        var roles = (model.SelectedRoles ?? new()).Intersect(Roles.All).ToList();
        if (roles.Count == 0) roles.Add(Roles.User);
        await _userManager.AddToRolesAsync(user, roles);

        TempData["Success"] = $"Пользователь {user.Email} создан.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        return View(await BuildEdit(user));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserEditViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user is null) return NotFound();

        var isSelf = user.Id == _userManager.GetUserId(User);
        model.SelectedRoles = (model.SelectedRoles ?? new()).Intersect(Roles.All).ToList();

        // Нельзя снять роль администратора с самого себя — иначе можно потерять доступ к админке
        if (isSelf && !model.SelectedRoles.Contains(Roles.Admin))
            ModelState.AddModelError("", "Нельзя снять роль администратора с самого себя.");

        if (!ModelState.IsValid) return View(await Refill(model, user));

        // 1. Основные данные
        user.Email = model.Email.Trim();
        user.UserName = model.Email.Trim();
        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber;
        user.Address = model.Address;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            return View(await Refill(model, user));
        }

        // 2. Роли
        var current = await _userManager.GetRolesAsync(user);
        var toRemove = current.Except(model.SelectedRoles).ToList();
        var toAdd = model.SelectedRoles.Except(current).ToList();
        if (toRemove.Count > 0) await _userManager.RemoveFromRolesAsync(user, toRemove);
        if (toAdd.Count > 0) await _userManager.AddToRolesAsync(user, toAdd);

        // 3. Новый пароль (необязательно)
        if (!string.IsNullOrWhiteSpace(model.NewPassword))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var pr = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
            if (!pr.Succeeded)
            {
                foreach (var e in pr.Errors) ModelState.AddModelError(nameof(model.NewPassword), e.Description);
                return View(await Refill(model, user));
            }
        }

        // Чтобы изменения ролей применились у пользователя (cookie пересоздастся)
        await _userManager.UpdateSecurityStampAsync(user);
        if (isSelf) await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = $"Пользователь {user.Email} сохранён.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "Нельзя заблокировать самого себя.";
            return RedirectToAction(nameof(Index));
        }

        var locked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;
        if (locked)
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);
            TempData["Success"] = $"{user.Email} разблокирован.";
        }
        else
        {
            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            await _userManager.UpdateSecurityStampAsync(user);   // выкинет пользователя из системы
            TempData["Success"] = $"{user.Email} заблокирован.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "Нельзя удалить самого себя.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _userManager.DeleteAsync(user);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? $"Пользователь {user.Email} удалён."
            : string.Join(" ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Index));
    }

    private async Task<UserEditViewModel> BuildEdit(AppUser user) => new()
    {
        Id = user.Id,
        Email = user.Email ?? "",
        FullName = user.FullName,
        PhoneNumber = user.PhoneNumber,
        Address = user.Address,
        SelectedRoles = (await _userManager.GetRolesAsync(user)).ToList(),
        IsLocked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow,
        IsSelf = user.Id == _userManager.GetUserId(User),
        RegisteredAt = user.RegisteredAt,
        OrdersCount = await _db.Orders.CountAsync(o => o.UserId == user.Id)
    };

    private async Task<UserEditViewModel> Refill(UserEditViewModel model, AppUser user)
    {
        var fresh = await BuildEdit(user);
        model.IsLocked = fresh.IsLocked;
        model.IsSelf = fresh.IsSelf;
        model.RegisteredAt = fresh.RegisteredAt;
        model.OrdersCount = fresh.OrdersCount;
        return model;
    }
}
