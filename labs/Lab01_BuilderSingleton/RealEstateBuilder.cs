using labs.Core;

namespace labs.Lab01_BuilderSingleton;

/// <summary>
/// Паттерн «Строитель» (Builder): контракт пошагового конструирования
/// объекта недвижимости <see cref="RealEstateObject"/>.
/// Роль паттерна: Builder.
/// </summary>
public interface IRealEstateBuilder
{
    IRealEstateBuilder WithTitle(string title);

    IRealEstateBuilder WithCategory(Category category);

    IRealEstateBuilder WithSettlement(Settlement settlement);

    IRealEstateBuilder WithAddress(string address);

    IRealEstateBuilder WithArea(double area);

    IRealEstateBuilder WithRooms(int rooms);

    IRealEstateBuilder WithPrice(decimal price);

    IRealEstateBuilder WithStatus(ObjectStatus status);

    /// <summary>Сбрасывает строителя к исходному состоянию (для повторного использования).</summary>
    IRealEstateBuilder Reset();

    /// <summary>Завершает построение: возвращает готовый объект или бросает исключение о незавершённых шагах.</summary>
    RealEstateObject Build();
}

/// <summary>
/// Конкретный строитель объекта недвижимости: накапливает шаги и в финале
/// проверяет комплектность построения.
/// Роль паттерна: ConcreteBuilder.
/// </summary>
public sealed class RealEstateBuilder : IRealEstateBuilder
{
    private string _title = string.Empty;
    private Category? _category;
    private Settlement? _settlement;
    private string _address = string.Empty;
    private double _area;
    private int _rooms;
    private decimal _price;
    private ObjectStatus _status = ObjectStatus.Draft;

    public IRealEstateBuilder WithTitle(string title)
    {
        _title = title.Trim();
        return this;
    }

    public IRealEstateBuilder WithCategory(Category category)
    {
        _category = category;
        return this;
    }

    public IRealEstateBuilder WithSettlement(Settlement settlement)
    {
        _settlement = settlement;
        return this;
    }

    public IRealEstateBuilder WithAddress(string address)
    {
        _address = address.Trim();
        return this;
    }

    public IRealEstateBuilder WithArea(double area)
    {
        _area = area;
        return this;
    }

    public IRealEstateBuilder WithRooms(int rooms)
    {
        _rooms = rooms;
        return this;
    }

    public IRealEstateBuilder WithPrice(decimal price)
    {
        _price = price;
        return this;
    }

    public IRealEstateBuilder WithStatus(ObjectStatus status)
    {
        _status = status;
        return this;
    }

    public IRealEstateBuilder Reset()
    {
        _title = string.Empty;
        _category = null;
        _settlement = null;
        _address = string.Empty;
        _area = 0;
        _rooms = 0;
        _price = 0;
        _status = ObjectStatus.Draft;
        return this;
    }

    public RealEstateObject Build()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(_title)) errors.Add("не задано название");
        if (_category is null) errors.Add("не задана категория");
        if (_settlement is null) errors.Add("не задан населённый пункт");
        if (string.IsNullOrWhiteSpace(_address)) errors.Add("не задан адрес");
        if (_area <= 0) errors.Add("площадь должна быть положительной");
        if (_price < 0) errors.Add("цена не может быть отрицательной");

        if (errors.Count > 0)
            throw new InvalidOperationException(
                "Построение объекта отклонено: " + string.Join("; ", errors) + ".");

        return new RealEstateObject
        {
            Title = _title,
            Category = _category!,
            Settlement = _settlement!,
            Address = _address,
            Area = _area,
            Rooms = _rooms,
            Price = _price,
            Status = _status,
        };
    }
}

/// <summary>
/// Директор: знает «рецепты» сборки типовых объектов недвижимости и
/// поручает пошаговое построение строителю.
/// Роль паттерна: Director.
/// </summary>
public sealed class RealEstateDirector
{
    private readonly IRealEstateBuilder _builder;

    public RealEstateDirector(IRealEstateBuilder builder) => _builder = builder;

    /// <summary>Рецепт «городская квартира»: сразу публикуется в листинге.</summary>
    public RealEstateObject BuildCityApartment(
        Category apartmentCategory, Settlement city, string address,
        double area, int rooms, decimal pricePerSquareMeter) =>
        _builder.Reset()
            .WithTitle($"{apartmentCategory.Name} — {city.Name}, {address}")
            .WithCategory(apartmentCategory)
            .WithSettlement(city)
            .WithAddress(address)
            .WithArea(area)
            .WithRooms(rooms)
            .WithPrice(SquarePrice(area, pricePerSquareMeter))
            .WithStatus(ObjectStatus.Published)
            .Build();

    /// <summary>Рецепт «загородный дом»: остаётся черновиком до согласования.</summary>
    public RealEstateObject BuildCountryHouse(
        Category houseCategory, Settlement village, string address,
        double area, int rooms, decimal pricePerSquareMeter) =>
        _builder.Reset()
            .WithTitle($"{houseCategory.Name} — {village.Name}, {address}")
            .WithCategory(houseCategory)
            .WithSettlement(village)
            .WithAddress(address)
            .WithArea(area)
            .WithRooms(rooms)
            .WithPrice(SquarePrice(area, pricePerSquareMeter))
            .WithStatus(ObjectStatus.Draft)
            .Build();

    /// <summary>Рецепт «коммерческое помещение»: без жилых комнат, сразу в листинг.</summary>
    public RealEstateObject BuildCommercialSpace(
        Category commercialCategory, Settlement city, string address,
        double area, decimal pricePerSquareMeter) =>
        _builder.Reset()
            .WithTitle($"{commercialCategory.Name} — {city.Name}, {address}")
            .WithCategory(commercialCategory)
            .WithSettlement(city)
            .WithAddress(address)
            .WithArea(area)
            .WithRooms(0)
            .WithPrice(SquarePrice(area, pricePerSquareMeter))
            .WithStatus(ObjectStatus.Published)
            .Build();

    private static decimal SquarePrice(double area, decimal pricePerSquareMeter) =>
        Math.Round((decimal)area * pricePerSquareMeter, 0);
}
