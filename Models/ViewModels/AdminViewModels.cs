using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Shop.Models.ViewModels;

public class ProductEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите название")]
    [StringLength(200, ErrorMessage = "Название: до 200 символов")]
    [Display(Name = "Название")]
    public string Name { get; set; } = "";

    [StringLength(2000, ErrorMessage = "Описание: до 2000 символов")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Введите цену")]
    [Range(0.01, 10_000_000, ErrorMessage = "Цена должна быть от 0,01 до 10 000 000")]
    [Display(Name = "Цена, ₽")]
    public decimal Price { get; set; }

    [Range(0, 1_000_000, ErrorMessage = "Количество не может быть отрицательным")]
    [Display(Name = "На складе, шт.")]
    public int Stock { get; set; }

    [Display(Name = "Категория")]
    public int? CategoryId { get; set; }

    [Display(Name = "Показывать на витрине")]
    public bool IsActive { get; set; } = true;

    [StringLength(500)]
    [Display(Name = "Ссылка на изображение")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Загрузить изображение")]
    public IFormFile? ImageFile { get; set; }

    [Display(Name = "Удалить изображение")]
    public bool RemoveImage { get; set; }
}

public class UserListItem
{
    public string Id { get; set; } = "";
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public DateTime RegisteredAt { get; set; }
    public bool IsLocked { get; set; }
    public List<string> Roles { get; set; } = new();
}

public class UserCreateViewModel
{
    [Required(ErrorMessage = "Введите email")]
    [EmailAddress(ErrorMessage = "Некорректный email")]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Введите имя")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Имя: от 2 до 100 символов")]
    [Display(Name = "Имя и фамилия")]
    public string FullName { get; set; } = "";

    [Phone(ErrorMessage = "Некорректный телефон")]
    [Display(Name = "Телефон")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Введите пароль")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль: минимум 6 символов")]
    [Display(Name = "Пароль")]
    public string Password { get; set; } = "";

    public List<string> SelectedRoles { get; set; } = new() { Shop.Models.Roles.User };
}

public class UserEditViewModel
{
    public string Id { get; set; } = "";

    [Required(ErrorMessage = "Введите email")]
    [EmailAddress(ErrorMessage = "Некорректный email")]
    [Display(Name = "Email (логин)")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Введите имя")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Имя: от 2 до 100 символов")]
    [Display(Name = "Имя и фамилия")]
    public string FullName { get; set; } = "";

    [Phone(ErrorMessage = "Некорректный телефон")]
    [Display(Name = "Телефон")]
    public string? PhoneNumber { get; set; }

    [StringLength(300)]
    [Display(Name = "Адрес")]
    public string? Address { get; set; }

    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль: минимум 6 символов")]
    [Display(Name = "Новый пароль (оставьте пустым, чтобы не менять)")]
    public string? NewPassword { get; set; }

    public List<string> SelectedRoles { get; set; } = new();

    public bool IsLocked { get; set; }
    public bool IsSelf { get; set; }
    public DateTime RegisteredAt { get; set; }
    public int OrdersCount { get; set; }
}

public class DashboardViewModel
{
    public int ProductsCount { get; set; }
    public int ActiveProductsCount { get; set; }
    public int CategoriesCount { get; set; }
    public int UsersCount { get; set; }
    public int OrdersCount { get; set; }
    public int NewOrdersCount { get; set; }
    public decimal Revenue { get; set; }
    public List<Order> LastOrders { get; set; } = new();
    public List<Product> LowStock { get; set; } = new();
}
