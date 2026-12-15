using System.ComponentModel.DataAnnotations;

namespace Shop.Models;

/// <summary>Названия ролей.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
    public static readonly string[] All = { Admin, User };
}

public class Category
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите название")]
    [StringLength(100)]
    [Display(Name = "Название")]
    public string Name { get; set; } = "";

    public List<Product> Products { get; set; } = new();
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
}

public enum OrderStatus
{
    [Display(Name = "Новый")] New = 0,
    [Display(Name = "В обработке")] Processing = 1,
    [Display(Name = "Отправлен")] Shipped = 2,
    [Display(Name = "Доставлен")] Completed = 3,
    [Display(Name = "Отменён")] Cancelled = 4
}

public class Order
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public OrderStatus Status { get; set; } = OrderStatus.New;
    public decimal Total { get; set; }
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Comment { get; set; }

    public string UserId { get; set; } = "";
    public AppUser? User { get; set; }

    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }

    /// <summary>Ссылка на товар (null, если товар потом удалили — название и цена сохраняются в заказе).</summary>
    public int? ProductId { get; set; }
    public Product? Product { get; set; }

    public string ProductName { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
