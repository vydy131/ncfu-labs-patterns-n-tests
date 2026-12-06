using labs.Core;

namespace labs.Lab11_StrategyTemplate;

/// <summary>
/// <b>Strategy</b> — контракт стратегии сортировки каталога недвижимости.
/// Каждая стратегия инкапсулирует один критерий упорядочивания; контекст
/// (<see cref="ListingSorter"/>) работает только через этот интерфейс.
/// </summary>
public interface IListingSortStrategy
{
    /// <summary>Короткое имя стратегии (для заголовков и логов).</summary>
    string Name { get; }

    /// <summary>Пояснение критерия сортировки.</summary>
    string Description { get; }

    /// <summary>Возвращает объекты, упорядоченные по критерию стратегии.</summary>
    IOrderedEnumerable<RealEstateObject> Apply(IEnumerable<RealEstateObject> items);
}

/// <summary><b>ConcreteStrategy</b>: цена по возрастанию — «самые доступные предложения».</summary>
public sealed class PriceSortStrategy : IListingSortStrategy
{
    public string Name => "По цене (возрастание)";
    public string Description => "дешёвые объекты первыми";
    public IOrderedEnumerable<RealEstateObject> Apply(IEnumerable<RealEstateObject> items) =>
        items.OrderBy(o => o.Price);
}

/// <summary><b>ConcreteStrategy</b>: цена по убыванию — «премиальные предложения».</summary>
public sealed class PriceDescendingSortStrategy : IListingSortStrategy
{
    public string Name => "По цене (убывание)";
    public string Description => "самые дорогие объекты первыми";
    public IOrderedEnumerable<RealEstateObject> Apply(IEnumerable<RealEstateObject> items) =>
        items.OrderByDescending(o => o.Price);
}

/// <summary><b>ConcreteStrategy</b>: площадь по убыванию — «самые просторные объекты».</summary>
public sealed class AreaSortStrategy : IListingSortStrategy
{
    public string Name => "По площади (убывание)";
    public string Description => "самые просторные объекты первыми";
    public IOrderedEnumerable<RealEstateObject> Apply(IEnumerable<RealEstateObject> items) =>
        items.OrderByDescending(o => o.Area);
}

/// <summary><b>ConcreteStrategy</b>: цена за квадратный метр по возрастанию — «выгодность».</summary>
public sealed class PricePerSquareMeterSortStrategy : IListingSortStrategy
{
    public string Name => "По цене за м² (возрастание)";
    public string Description => "выгодные предложения (минимальная цена за м²) первыми";
    public IOrderedEnumerable<RealEstateObject> Apply(IEnumerable<RealEstateObject> items) =>
        items.OrderBy(o => o.Price / (decimal)o.Area);
}

/// <summary><b>ConcreteStrategy</b>: населённый пункт (по алфавиту), затем цена по возрастанию.</summary>
public sealed class SettlementThenPriceSortStrategy : IListingSortStrategy
{
    public string Name => "По населённому пункту, затем цене";
    public string Description => "группировка по городам внутри алфавитного порядка, в городе — от дешёвых";
    public IOrderedEnumerable<RealEstateObject> Apply(IEnumerable<RealEstateObject> items) =>
        items.OrderBy(o => o.Settlement.Name).ThenBy(o => o.Price);
}

/// <summary>
/// <b>Context</b> стратегии сортировки: хранит текущую стратегию и делегирует ей
/// упорядочивание каталога. Алгоритм можно заменить на лету методом <see cref="SetStrategy"/>.
/// </summary>
public sealed class ListingSorter
{
    public IListingSortStrategy Strategy { get; private set; }

    public ListingSorter(IListingSortStrategy strategy) =>
        Strategy = strategy;

    /// <summary>Подмена алгоритма в рантайме — суть паттерна Strategy.</summary>
    public void SetStrategy(IListingSortStrategy strategy) =>
        Strategy = strategy;

    /// <summary>Сортировка делегируется текущей стратегии.</summary>
    public List<RealEstateObject> Sort(IEnumerable<RealEstateObject> items) =>
        Strategy.Apply(items).ToList();
}
