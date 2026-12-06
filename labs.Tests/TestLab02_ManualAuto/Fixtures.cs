using labs.Core;

namespace labs.Tests.TestLab02_ManualAuto;

/// <summary>
/// Общие фабрики тестовых данных для сценариев чек-листа лабораторной 02.
/// Данные детерминированы: тесты не зависят от SeedData-случайности.
/// </summary>
internal static class Fixtures
{
    /// <summary>Создаёт полностью заполненный объект недвижимости с уникальным Id.</summary>
    public static RealEstateObject MakeObject(
        string title = "Тестовый объект",
        int categoryId = 1,
        int settlementId = 1,
        string address = "ул. Тестовая, д. 1",
        double area = 50,
        decimal price = 5_000_000m,
        int rooms = 2,
        ObjectStatus status = ObjectStatus.Draft) => new()
    {
        Title = title,
        Category = new Category(categoryId, $"Категория {categoryId}"),
        Settlement = new Settlement(settlementId, $"Посёлок {settlementId}", "Тестовый регион", 100_000),
        Address = address,
        Area = area,
        Price = price,
        Rooms = rooms,
        Status = status,
    };

    /// <summary>
    /// Портфель из трёх объектов с разными категориями, ценами и статусами —
    /// база для сценариев поиска, сводки и экспорта.
    /// </summary>
    public static List<RealEstateObject> MakePortfolio() =>
    [
        MakeObject("Квартира на Невском", categoryId: 1, area: 50, price: 5_000_000m,
            status: ObjectStatus.Draft, address: "ул. Невская, д. 1"),
        MakeObject("Дом у моря", categoryId: 2, area: 50, price: 6_000_000m,
            status: ObjectStatus.Published, address: "ул. ЛЕНИНА, д. 5"),
        MakeObject("Квартира в центре", categoryId: 1, area: 50, price: 9_000_000m,
            status: ObjectStatus.Sold, address: "пр. Центральный, д. 10"),
    ];

    /// <summary>Уникальный временный каталог для файлов экспорта.</summary>
    public static string NewTempDir() =>
        Path.Combine(Path.GetTempPath(), "labs_testlab02", Guid.NewGuid().ToString("N"));
}
