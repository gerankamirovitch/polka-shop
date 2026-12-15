using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using Shop.Models;

namespace Shop.Infrastructure;

/// <summary>Форматирование для отображения (рубли, даты, статусы).</summary>
public static class Fmt
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    public static string Price(decimal value) =>
        (value % 1 == 0 ? value.ToString("#,0", Ru) : value.ToString("#,0.00", Ru)) + " ₽";

    public static string Date(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm", Ru);

    public static string Status(OrderStatus status) =>
        typeof(OrderStatus).GetField(status.ToString())?
            .GetCustomAttribute<DisplayAttribute>()?.GetName() ?? status.ToString();

    public static string StatusCss(OrderStatus status) => status switch
    {
        OrderStatus.New => "badge-new",
        OrderStatus.Processing => "badge-proc",
        OrderStatus.Shipped => "badge-ship",
        OrderStatus.Completed => "badge-ok",
        _ => "badge-off"
    };

    /// <summary>Оттенок для заглушки картинки товара (стабильный для одного id).</summary>
    public static int Hue(int id) => (id * 47 + 20) % 360;
}
