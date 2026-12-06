namespace labs.Core;

/// <summary>
/// Детерминированный генератор исходных данных: 6 категорий, 12 населённых пунктов, 120+ объектов.
/// </summary>
public static class SeedData
{
    public static List<Category> Categories() =>
    [
        new Category(1, "Квартира"),
        new Category(2, "Дом"),
        new Category(3, "Коммерческая"),
        new Category(4, "Земельный участок"),
        new Category(5, "Гараж"),
        new Category(6, "Офис"),
    ];

    public static List<Settlement> Settlements() =>
    [
        new Settlement(1, "Москва", "ЦФО", 13_000_000),
        new Settlement(2, "Санкт-Петербург", "СЗФО", 5_600_000),
        new Settlement(3, "Новосибирск", "СФО", 1_630_000),
        new Settlement(4, "Екатеринбург", "УФО", 1_540_000),
        new Settlement(5, "Казань", "ПФО", 1_300_000),
        new Settlement(6, "Нижний Новгород", "ПФО", 1_220_000),
        new Settlement(7, "Самара", "ПФО", 1_170_000),
        new Settlement(8, "Краснодар", "ЮФО", 1_100_000),
        new Settlement(9, "Воронеж", "ЦФО", 1_050_000),
        new Settlement(10, "Пермь", "ПФО", 1_030_000),
        new Settlement(11, "Волгоград", "ЮФО", 1_020_000),
        new Settlement(12, "Уфа", "ПФО", 1_140_000),
    ];

    public static List<RealEstateObject> GenerateObjects(int count = 120)
    {
        var rnd = new Random(42);
        var categories = Categories();
        var settlements = Settlements();
        var statuses = Enum.GetValues<ObjectStatus>();
        var list = new List<RealEstateObject>(count);
        for (var i = 0; i < count; i++)
        {
            var cat = categories[rnd.Next(categories.Count)];
            var area = cat.Name is "Земельный участок" ? rnd.Next(400, 2500)
                : cat.Name is "Гараж" ? rnd.Next(18, 40)
                : rnd.Next(25, 220);
            var pricePerM2 = cat.Name is "Коммерческая" or "Офис" ? 250_000 : 120_000;
            list.Add(new RealEstateObject
            {
                Title = $"{cat.Name} №{i + 1}",
                Category = cat,
                Settlement = settlements[rnd.Next(settlements.Count)],
                Address = $"ул. Примерная, д. {rnd.Next(1, 200)}",
                Area = area,
                Rooms = cat.Name is "Квартира" or "Дом" ? rnd.Next(1, 6) : 0,
                Price = Math.Round(area * pricePerM2 * (decimal)(0.7 + rnd.NextDouble() * 0.8), 0),
                Status = statuses[rnd.Next(statuses.Length)],
            });
        }
        return list;
    }
}
