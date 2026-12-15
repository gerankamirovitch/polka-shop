using System.ComponentModel.DataAnnotations;

namespace Shop.Models.ViewModels;

public class ShowcaseViewModel
{
    public List<Product> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public string? Q { get; set; }
    public int? CategoryId { get; set; }
    public string Sort { get; set; } = "new";
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}

public class CartLine
{
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal Sum => Product.Price * Quantity;
}

public class CartViewModel
{
    public List<CartLine> Lines { get; set; } = new();
    public decimal Total => Lines.Sum(l => l.Sum);
    public int Count => Lines.Sum(l => l.Quantity);
}

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Укажите адрес доставки")]
    [StringLength(300, ErrorMessage = "Адрес слишком длинный")]
    [Display(Name = "Адрес доставки")]
    public string Address { get; set; } = "";

    [Required(ErrorMessage = "Укажите телефон")]
    [Phone(ErrorMessage = "Некорректный телефон")]
    [StringLength(30)]
    [Display(Name = "Телефон")]
    public string Phone { get; set; } = "";

    [StringLength(500, ErrorMessage = "Комментарий слишком длинный")]
    [Display(Name = "Комментарий к заказу")]
    public string? Comment { get; set; }

    public CartViewModel Cart { get; set; } = new();
}
