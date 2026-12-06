using labs.Core;

namespace labs.Lab11_StrategyTemplate;

/// <summary>
/// <b>Strategy</b> — контракт стратегии ценообразования: по базовой цене объекта
/// вычисляет итоговую цену. Контекст (<see cref="PriceCalculator"/>) работает
/// только через этот интерфейс, алгоритмы взаимозаменяемы.
/// </summary>
public interface IPricingStrategy
{
    /// <summary>Короткое имя стратегии.</summary>
    string Name { get; }

    /// <summary>Пояснение правила пересчёта цены.</summary>
    string Description { get; }

    /// <summary>Итоговая цена объекта при заданной базовой цене.</summary>
    decimal Calculate(RealEstateObject item, decimal basePrice);
}

/// <summary>
/// <b>ConcreteStrategy</b>: рыночная ставка — «справедливая» цена пересчитывается
/// с нуля по площади и категории (те же ставки, что в генераторе SeedData).
/// </summary>
public sealed class MarketRateStrategy : IPricingStrategy
{
    public string Name => "Рыночная ставка";
    public string Description =>
        "цена = площадь × ставка категории (250 тыс. ₽/м² для коммерции и офисов, 120 тыс. ₽/м² для остальных)";

    public decimal Calculate(RealEstateObject item, decimal basePrice)
    {
        var rate = item.Category.Name is "Коммерческая" or "Офис" ? 250_000m : 120_000m;
        return Math.Round((decimal)item.Area * rate, 0);
    }
}

/// <summary>
/// <b>ConcreteStrategy</b>: региональная поправка — надбавка для крупных городов
/// (население выше порога) и скидка для остальных населённых пунктов.
/// </summary>
public sealed class RegionalMarkupStrategy : IPricingStrategy
{
    private readonly decimal _markupPercent;
    private readonly decimal _discountPercent;
    private readonly int _populationThreshold;

    public RegionalMarkupStrategy(
        decimal markupPercent = 12m,
        decimal discountPercent = 5m,
        int populationThreshold = 1_500_000)
    {
        _markupPercent = markupPercent;
        _discountPercent = discountPercent;
        _populationThreshold = populationThreshold;
    }

    public string Name => "Региональная поправка";
    public string Description =>
        $"+{_markupPercent:0}% для городов с населением от {_populationThreshold:N0} чел., −{_discountPercent:0}% для остальных";

    public decimal Calculate(RealEstateObject item, decimal basePrice) =>
        item.Settlement.Population >= _populationThreshold
            ? Math.Round(basePrice * (1 + _markupPercent / 100m), 0)
            : Math.Round(basePrice * (1 - _discountPercent / 100m), 0);
}

/// <summary>
/// <b>ConcreteStrategy</b>: «горящая» распродажа — скидка только на гаражи
/// и земельные участки, остальные категории продаются по базовой цене.
/// </summary>
public sealed class FlashSaleStrategy : IPricingStrategy
{
    private readonly decimal _discountPercent;

    public FlashSaleStrategy(decimal discountPercent = 10m) =>
        _discountPercent = discountPercent;

    public string Name => "«Горящая» распродажа";
    public string Description =>
        $"скидка {_discountPercent:0}% только на гаражи и земельные участки";

    public decimal Calculate(RealEstateObject item, decimal basePrice) =>
        item.Category.Name is "Гараж" or "Земельный участок"
            ? Math.Round(basePrice * (1 - _discountPercent / 100m), 0)
            : basePrice;
}

/// <summary>
/// <b>ConcreteStrategy</b>: срочная продажа — фиксированная скидка на весь каталог.
/// </summary>
public sealed class UrgentSaleStrategy : IPricingStrategy
{
    private readonly decimal _discountPercent;

    public UrgentSaleStrategy(decimal discountPercent = 18m) =>
        _discountPercent = discountPercent;

    public string Name => "Срочная продажа";
    public string Description => $"скидка {_discountPercent:0}% на все объекты каталога";

    public decimal Calculate(RealEstateObject item, decimal basePrice) =>
        Math.Round(basePrice * (1 - _discountPercent / 100m), 0);
}

/// <summary>
/// Результат пересчёта цены одного объекта: базовая цена, итоговая цена
/// и относительное изменение в процентах.
/// </summary>
public readonly record struct PriceQuote(RealEstateObject Item, decimal BasePrice, decimal FinalPrice)
{
    /// <summary>Относительное изменение цены в процентах (со знаком).</summary>
    public decimal DeltaPercent =>
        BasePrice == 0m ? 0m : Math.Round((FinalPrice - BasePrice) / BasePrice * 100m, 1);
}

/// <summary>
/// <b>Context</b> стратегии ценообразования: калькулятор хранит текущую стратегию
/// и пересчитывает каталог, не меняя исходные объекты (возвращает котировки).
/// </summary>
public sealed class PriceCalculator
{
    public IPricingStrategy Strategy { get; private set; }

    public PriceCalculator(IPricingStrategy strategy) =>
        Strategy = strategy;

    /// <summary>Подмена алгоритма в рантайме — суть паттерна Strategy.</summary>
    public void SetStrategy(IPricingStrategy strategy) =>
        Strategy = strategy;

    /// <summary>Пересчёт списка объектов по текущей стратегии.</summary>
    public IReadOnlyList<PriceQuote> Recalculate(IEnumerable<RealEstateObject> items) =>
        items.Select(o => new PriceQuote(o, o.Price, Strategy.Calculate(o, o.Price))).ToList();
}
