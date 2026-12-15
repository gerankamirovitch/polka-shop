using System.Text.Json;

namespace Shop.Infrastructure;

/// <summary>
/// Корзина хранится в сессии в виде словаря «Id товара → количество».
/// </summary>
public static class Cart
{
    private const string Key = "cart";

    public static Dictionary<int, int> Get(ISession session)
    {
        var json = session.GetString(Key);
        if (string.IsNullOrEmpty(json)) return new();
        try { return JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? new(); }
        catch (JsonException) { return new(); }
    }

    public static void Save(ISession session, Dictionary<int, int> cart) =>
        session.SetString(Key, JsonSerializer.Serialize(cart));

    public static void Clear(ISession session) => session.Remove(Key);

    public static int Count(ISession session) => Get(session).Values.Sum();
}
