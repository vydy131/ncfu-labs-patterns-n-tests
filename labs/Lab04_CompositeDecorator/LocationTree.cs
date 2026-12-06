using labs.Core;

namespace labs.Lab04_CompositeDecorator;

// ============================================================================
//  ПАТТЕРН COMPOSITE: дерево локаций «Регион → Город → Район → Объект».
//  Клиент работает с листом (объект недвижимости) и группой (регион/город/
//  район) через один интерфейс ILocationComponent; группы агрегируют
//  результаты детей рекурсивно.
// ============================================================================

/// <summary>Уровень узла дерева локаций.</summary>
public enum LocationLevel
{
    Root,
    Region,
    City,
    District,
    Object,
}

/// <summary>
/// Компонент (Component): общий интерфейс для листа и группы. Операции
/// подсчёта стоимости/площади и обход рекурсивно агрегируются по дереву.
/// </summary>
public interface ILocationComponent
{
    /// <summary>Название узла (для листа — заголовок объявления).</summary>
    string Name { get; }

    /// <summary>Уровень узла (регион/город/район/объект).</summary>
    LocationLevel Level { get; }

    /// <summary>Число объектов в поддереве (для листа — 1).</summary>
    int ObjectCount { get; }

    /// <summary>Суммарная стоимость объектов поддерева (для листа — цена объекта).</summary>
    decimal TotalPrice { get; }

    /// <summary>Суммарная площадь объектов поддерева (для листа — площадь объекта).</summary>
    double TotalArea { get; }

    /// <summary>Перечисляет все объекты поддерева (для листа — сам объект).</summary>
    IEnumerable<RealEstateObject> GetObjects();

    /// <summary>Печатает поддерево с отступом (рекурсивный обход).</summary>
    void Display(int indent = 0);
}

/// <summary>
/// Лист (Leaf): объект недвижимости. Детей не имеет — все операции отвечают
/// только собственными данными.
/// </summary>
public sealed class RealEstateLeaf : ILocationComponent
{
    private readonly RealEstateObject _item;

    public RealEstateLeaf(RealEstateObject item) => _item = item;

    public string Name => _item.Title;
    public LocationLevel Level => LocationLevel.Object;
    public int ObjectCount => 1;
    public decimal TotalPrice => _item.Price;
    public double TotalArea => _item.Area;

    public IEnumerable<RealEstateObject> GetObjects()
    {
        yield return _item;
    }

    public void Display(int indent = 0) =>
        Console.WriteLine(
            $"{new string(' ', indent)}🏠 {_item.Title,-30} {_item.Area,6:F0} м², {_item.Price,14:N0} ₽ ({_item.Status})");
}

/// <summary>
/// Компоновщик (Composite): регион, город или район — контейнер дочерних
/// компонентов. Дети могут быть и листьями, и другими группами, поэтому
/// иерархия может быть произвольной глубины. Управление составом (Add/Remove)
/// определено только здесь — листья не получают бессмысленных операций.
/// </summary>
public sealed class LocationGroup : ILocationComponent
{
    private readonly List<ILocationComponent> _children = [];

    public LocationGroup(LocationLevel level, string name)
    {
        Level = level;
        Name = name;
    }

    public LocationLevel Level { get; }

    public string Name { get; }

    /// <summary>Дочерние компоненты (только чтение снаружи).</summary>
    public IReadOnlyList<ILocationComponent> Children => _children;

    /// <summary>Добавляет дочерний компонент — лист или группу.</summary>
    public void Add(ILocationComponent child) => _children.Add(child);

    /// <summary>Удаляет дочерний компонент.</summary>
    public bool Remove(ILocationComponent child) => _children.Remove(child);

    // Агрегаты считаются рекурсивно по детям: группе всё равно, лист или
    // группа находится внутри — вызывается один и тот же интерфейс.
    public int ObjectCount => _children.Sum(c => c.ObjectCount);

    public decimal TotalPrice => _children.Sum(c => c.TotalPrice);

    public double TotalArea => _children.Sum(c => c.TotalArea);

    public IEnumerable<RealEstateObject> GetObjects() =>
        _children.SelectMany(c => c.GetObjects());

    public void Display(int indent = 0)
    {
        var label = Level switch
        {
            LocationLevel.Root => "Корень",
            LocationLevel.Region => "Регион",
            LocationLevel.City => "Город",
            LocationLevel.District => "Район",
            _ => "Объект",
        };
        Console.WriteLine(
            $"{new string(' ', indent)}{Icon} {Name} [{label}] — объектов: {ObjectCount}, {TotalArea:N0} м², {TotalPrice:N0} ₽");
        foreach (var child in _children)
            child.Display(indent + 4);
    }

    private string Icon => Level switch
    {
        LocationLevel.Root => "🗺",
        LocationLevel.Region => "🌍",
        LocationLevel.City => "🏙",
        LocationLevel.District => "📍",
        _ => "🏠",
    };
}

/// <summary>
/// Клиент компоновщика: строит дерево «Регион → Город → Район → Объект»
/// из плоского списка объектов ядра. Район выводится детерминированно
/// из Id объекта (Guid.GetHashCode стабилен между запусками).
/// </summary>
public static class LocationTreeBuilder
{
    private static readonly string[] DistrictNames =
        ["Центральный", "Северный", "Южный", "Западный", "Восточный"];

    /// <summary>Строит дерево локаций с корнем, содержащим все регионы.</summary>
    public static LocationGroup Build(IEnumerable<RealEstateObject> objects)
    {
        var root = new LocationGroup(LocationLevel.Root, "Портфель недвижимости");
        foreach (var regionItems in objects.GroupBy(o => o.Settlement.Region).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var region = new LocationGroup(LocationLevel.Region, regionItems.Key);
            foreach (var cityItems in regionItems.GroupBy(o => o.Settlement.Name).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var city = new LocationGroup(LocationLevel.City, cityItems.Key);
                foreach (var districtItems in cityItems.GroupBy(DistrictOf).OrderBy(g => g.Key, StringComparer.Ordinal))
                {
                    var district = new LocationGroup(LocationLevel.District, districtItems.Key);
                    foreach (var item in districtItems.OrderBy(o => o.Title, StringComparer.Ordinal))
                        district.Add(new RealEstateLeaf(item));
                    city.Add(district);
                }
                region.Add(city);
            }
            root.Add(region);
        }
        return root;
    }

    /// <summary>Детерминированный «район» по Id объекта.</summary>
    private static string DistrictOf(RealEstateObject item) =>
        DistrictNames[(item.Id.GetHashCode() & 0x7FFFFFFF) % DistrictNames.Length];
}
