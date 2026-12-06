using labs.Core;
using labs.Lab07_CommandIterator;

namespace labs.Tests.TestLab05_Unit;

/// <summary>
/// Минимальные детерминированные фабрики тестовых данных для изолированных
/// unit-тестов Лабы 5. Каждый тест создаёт ровно те объекты, которые ему
/// нужны: никакого глобального состояния, файловой системы, сети и
/// случайности — реализация принципа изолированности из FIRST.
/// </summary>
internal static class Fixtures
{
    // Категории ядра (id соответствуют SeedData.Categories()).
    public static readonly Category Apartment = new(1, "Квартира");
    public static readonly Category House = new(2, "Дом");
    public static readonly Category Commercial = new(3, "Коммерческая");
    public static readonly Category Land = new(4, "Земельный участок");
    public static readonly Category Garage = new(5, "Гараж");
    public static readonly Category Office = new(6, "Офис");

    // Населённые пункты с управляемыми характеристиками.
    // MegaCity — над порогом региональной стратегии по умолчанию (1 500 000 чел.).
    public static readonly Settlement MegaCity = new(1, "Мегаполис", "Центральный регион", 2_100_000);
    public static readonly Settlement SmallTown = new(2, "Провинция", "Южный регион", 80_000);

    // Пары поселений с гарантированным алфавитным порядком имён (А < Б) —
    // для проверки стратегии сортировки «по населённому пункту».
    public static readonly Settlement AlfaCity = new(3, "Альфа", "Первый регион", 1_000_000);
    public static readonly Settlement BetaCity = new(4, "Бета", "Второй регион", 500_000);

    /// <summary>
    /// Фабрика объекта недвижимости с разумными значениями по умолчанию:
    /// тест переопределяет только те поля, которые участвуют в проверяемом
    /// сценарии (минимализм входных данных unit-теста).
    /// </summary>
    public static RealEstateObject Obj(
        string title,
        decimal price,
        double area,
        Category? category = null,
        Settlement? settlement = null,
        ObjectStatus status = ObjectStatus.Published,
        int rooms = 1) =>
        new()
        {
            Title = title,
            Price = price,
            Area = area,
            Category = category ?? Apartment,
            Settlement = settlement ?? SmallTown,
            Address = "ул. Тестовая, 1",
            Rooms = rooms,
            Status = status,
        };

    /// <summary>Коллекция-получатель (Receiver) для тестов команд Lab07.</summary>
    public static RealEstateCollection Collection(params RealEstateObject[] items) => new(items);
}
