using labs.Core;

namespace labs.Tests.TestLab01_BlackWhiteBox;

/// <summary>
/// Общие фабрики тестовых данных для ЛАБОРАТОРНОЙ 1 (чёрный/белый ящик).
/// Значения подобраны так, чтобы можно было точно управлять граничными
/// точками цены, площади, числа комнат и статуса.
/// </summary>
internal static class Fixtures
{
    public static readonly Category Apartment = new(1, "Квартира");
    public static readonly Settlement CentralCity = new(1, "Центральный", "Московская обл.", 1_000_000);

    /// <summary>Объект недвижимости с явно заданными граничнозначными полями.</summary>
    public static RealEstateObject Obj(
        string title,
        decimal price,
        double area,
        int rooms,
        ObjectStatus status) => new()
    {
        Title = title,
        Category = Apartment,
        Settlement = CentralCity,
        Address = "ул. Тестовая, д. 1",
        Area = area,
        Price = price,
        Rooms = rooms,
        Status = status,
    };

    /// <summary>Пара «дешёвый/дорогой» для проверки фильтров цены.</summary>
    public static List<RealEstateObject> PriceSample() =>
    [
        Obj("Дешёвая",          price: 999_999m,   area: 30, rooms: 1, status: ObjectStatus.Published),
        Obj("Ровно минимум",    price: 1_000_000m, area: 30, rooms: 1, status: ObjectStatus.Published),
        Obj("Посередине",       price: 1_500_000m, area: 40, rooms: 2, status: ObjectStatus.Published),
        Obj("Ровно максимум",   price: 2_000_000m, area: 50, rooms: 3, status: ObjectStatus.Published),
        Obj("Дорогая",          price: 2_000_001m, area: 60, rooms: 4, status: ObjectStatus.Published),
    ];

    /// <summary>Выборка для проверки фильтра площади (границы 40 и 60 м²).</summary>
    public static List<RealEstateObject> AreaSample() =>
    [
        Obj("Слишком малая",  price: 1_000_000m, area: 39.9, rooms: 1, status: ObjectStatus.Published),
        Obj("Ровно минимум",  price: 1_000_000m, area: 40,   rooms: 1, status: ObjectStatus.Published),
        Obj("Посередине",     price: 1_500_000m, area: 50,   rooms: 2, status: ObjectStatus.Published),
        Obj("Ровно максимум", price: 2_000_000m, area: 60,   rooms: 3, status: ObjectStatus.Published),
        Obj("Слишком большая", price: 3_000_000m, area: 60.1, rooms: 4, status: ObjectStatus.Published),
    ];

    /// <summary>Выборка со всеми пятью статусами для фильтра статуса.</summary>
    public static List<RealEstateObject> StatusSample() =>
    [
        Obj("Черновик",    price: 1_000_000m, area: 40, rooms: 1, status: ObjectStatus.Draft),
        Obj("Опубликовано", price: 2_000_000m, area: 50, rooms: 2, status: ObjectStatus.Published),
        Obj("Забронировано", price: 3_000_000m, area: 60, rooms: 3, status: ObjectStatus.Reserved),
        Obj("Продано",     price: 4_000_000m, area: 70, rooms: 4, status: ObjectStatus.Sold),
        Obj("В архиве",    price: 5_000_000m, area: 80, rooms: 5, status: ObjectStatus.Archived),
    ];
}
