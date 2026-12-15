using Microsoft.AspNetCore.Identity;

namespace Shop.Models;

/// <summary>Пользователь магазина — расширяет стандартного IdentityUser.</summary>
public class AppUser : IdentityUser
{
    public string FullName { get; set; } = "";
    public string? Address { get; set; }
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}
