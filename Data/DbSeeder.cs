using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shop.Models;

namespace Shop.Data;

/// <summary>
/// Применяет миграции при запуске и заполняет БД начальными данными:
/// роли, администратор, категории и несколько товаров.
/// </summary>
public static class DbSeeder
{
    public const string AdminEmail = "admin@shop.local";
    public const string AdminPassword = "admin123";

    public static async Task SeedAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();   // создаёт БД и применяет все миграции из папки Migrations

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        var userManager = sp.GetRequiredService<UserManager<AppUser>>();
        if (await userManager.FindByEmailAsync(AdminEmail) is null)
        {
            var admin = new AppUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                FullName = "Администратор"
            };
            var result = await userManager.CreateAsync(admin, AdminPassword);
            if (result.Succeeded)
                await userManager.AddToRolesAsync(admin, new[] { Roles.Admin, Roles.User });
        }

        if (!await db.Categories.AnyAsync())
        {
            var electronics = new Category { Name = "Электроника" };
            var books = new Category { Name = "Книги" };
            var home = new Category { Name = "Дом и кухня" };
            var clothes = new Category { Name = "Одежда" };
            var sport = new Category { Name = "Спорт" };
            db.Categories.AddRange(electronics, books, home, clothes, sport);

            db.Products.AddRange(
                P("Беспроводные наушники", "Bluetooth 5.3, активное шумоподавление, до 30 часов работы.", 5990, 25, electronics, "wireless-headphones.jpg"),
                P("Механическая клавиатура", "Тактильные переключатели, подсветка, раскладка RU/EN.", 7490, 12, electronics, "mechanical-keyboard.jpg"),
                P("Портативная колонка", "Влагозащита IPX7, мощность 20 Вт.", 3290, 40, electronics, "portable-speaker.jpg"),
                P("Мастер и Маргарита", "М. А. Булгаков. Твёрдый переплёт, 480 страниц.", 690, 60, books, "master-and-margarita.jpg"),
                P("Чистый код", "Р. Мартин. Классика о том, как писать понятный код.", 1450, 18, books, "clean-code.jpg"),
                P("C# и .NET для профессионалов", "Подробное руководство по платформе .NET.", 2890, 9, books, "csharp-dotnet-book.jpg"),
                P("Френч-пресс 1 л", "Жаропрочное стекло, стальной фильтр.", 1190, 30, home, "french-press.jpg"),
                P("Набор ножей", "5 ножей из нержавеющей стали и подставка.", 4590, 7, home, "knife-set.jpg"),
                P("Плед из шерсти", "Размер 150×200, мягкий и тёплый.", 2990, 15, home, "wool-blanket.jpg"),
                P("Худи оверсайз", "Хлопок 80%, размеры S–XXL.", 3490, 22, clothes, "oversize-hoodie.jpg"),
                P("Кроссовки беговые", "Лёгкая амортизирующая подошва.", 6990, 10, sport, "running-shoes.jpg"),
                P("Коврик для йоги", "Нескользящий, толщина 6 мм.", 1590, 35, sport, "yoga-mat.jpg")
            );
            await db.SaveChangesAsync();
        }

        // Заполняем фото у уже созданных демо-товаров, не меняя пользовательские картинки.
        var productImages = new Dictionary<string, string>
        {
            ["Беспроводные наушники"] = "wireless-headphones.jpg",
            ["Механическая клавиатура"] = "mechanical-keyboard.jpg",
            ["Портативная колонка"] = "portable-speaker.jpg",
            ["Мастер и Маргарита"] = "master-and-margarita.jpg",
            ["Чистый код"] = "clean-code.jpg",
            ["C# и .NET для профессионалов"] = "csharp-dotnet-book.jpg",
            ["Френч-пресс 1 л"] = "french-press.jpg",
            ["Набор ножей"] = "knife-set.jpg",
            ["Плед из шерсти"] = "wool-blanket.jpg",
            ["Худи оверсайз"] = "oversize-hoodie.jpg",
            ["Кроссовки беговые"] = "running-shoes.jpg",
            ["Коврик для йоги"] = "yoga-mat.jpg"
        };
        var existingProducts = await db.Products
            .Where(p => p.ImageUrl == null && productImages.Keys.Contains(p.Name))
            .ToListAsync();
        foreach (var product in existingProducts)
            product.ImageUrl = $"/images/products/{productImages[product.Name]}";
        if (existingProducts.Count > 0)
            await db.SaveChangesAsync();
    }

    private static Product P(string name, string desc, decimal price, int stock, Category cat, string imageFile) =>
        new() { Name = name, Description = desc, Price = price, Stock = stock, Category = cat, ImageUrl = $"/images/products/{imageFile}", IsActive = true };
}
