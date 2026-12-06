using labs.Core;

namespace labs.Lab04_CompositeDecorator;

// ============================================================================
//  ПАТТЕРН DECORATOR: динамические правила ценообразования поверх базовой
//  цены объявления — комиссия агентства, налог/сбор, скидка. Декораторы
//  стекуются в любом порядке, каждый оборачивает предыдущую цепочку.
// ============================================================================

/// <summary>
/// Компонент (Component): поставщик итоговой цены объекта недвижимости.
/// </summary>
public interface IPriceComponent
{
    /// <summary>Объект недвижимости, к которому относится цена.</summary>
    RealEstateObject Source { get; }

    /// <summary>Итоговая цена с учётом всех наложенных правил.</summary>
    decimal GetFinalPrice();

    /// <summary>Человекочитаемое описание цепочки ценообразования.</summary>
    string Describe();
}

/// <summary>Конкретный компонент: базовая цена объявления без надбавок.</summary>
public sealed class BasePrice : IPriceComponent
{
    public BasePrice(RealEstateObject source) => Source = source;

    public RealEstateObject Source { get; }

    public decimal GetFinalPrice() => Source.Price;

    public string Describe() => $"базовая цена {Source.Price:N0} ₽";
}

/// <summary>
/// Базовый декоратор (Decorator): хранит обёрнутый компонент и наследует его
/// интерфейс. Конкретные декораторы переопределяют расчёт цены и дополняют
/// описание цепочки.
/// </summary>
public abstract class PriceDecorator : IPriceComponent
{
    protected PriceDecorator(IPriceComponent inner) => Inner = inner;

    /// <summary>Обёрнутый компонент — следующее звено цепочки.</summary>
    public IPriceComponent Inner { get; }

    public RealEstateObject Source => Inner.Source;

    public abstract decimal GetFinalPrice();

    public abstract string Describe();
}

/// <summary>Конкретный декоратор: комиссия агентства, процент от цены.</summary>
public sealed class CommissionDecorator : PriceDecorator
{
    private readonly decimal _rate;

    public CommissionDecorator(IPriceComponent inner, decimal rate = 0.05m) : base(inner) => _rate = rate;

    public override decimal GetFinalPrice() => Inner.GetFinalPrice() * (1m + _rate);

    public override string Describe()
    {
        var fee = Inner.GetFinalPrice() * _rate;
        return $"{Inner.Describe()} + комиссия {_rate * 100m:0}% ({fee:N0} ₽)";
    }
}

/// <summary>Конкретный декоратор: налог/сбор с суммы, процент от цены.</summary>
public sealed class TaxDecorator : PriceDecorator
{
    private readonly decimal _rate;

    public TaxDecorator(IPriceComponent inner, decimal rate = 0.01m) : base(inner) => _rate = rate;

    public override decimal GetFinalPrice() => Inner.GetFinalPrice() * (1m + _rate);

    public override string Describe()
    {
        var fee = Inner.GetFinalPrice() * _rate;
        return $"{Inner.Describe()} + налог {_rate * 100m:0}% ({fee:N0} ₽)";
    }
}

/// <summary>Конкретный декоратор: скидка, вычитает процент из цены.</summary>
public sealed class DiscountDecorator : PriceDecorator
{
    private readonly decimal _rate;

    public DiscountDecorator(IPriceComponent inner, decimal rate = 0.10m) : base(inner) => _rate = rate;

    public override decimal GetFinalPrice() => Inner.GetFinalPrice() * (1m - _rate);

    public override string Describe()
    {
        var saved = Inner.GetFinalPrice() * _rate;
        return $"{Inner.Describe()} − скидка {_rate * 100m:0}% (−{saved:N0} ₽)";
    }
}
