using labs.Core;
using labs.Lab11_StrategyTemplate;
using Xunit;

namespace labs.Tests.TestLab05_Unit;

/// <summary>
/// UNIT-тесты стратегий сортировки каталога (Lab11_StrategyTemplate):
/// пять ConcreteStrategy и контекст <see cref="ListingSorter"/>.
/// Каждый тест работает с коротким детерминированным каталогом из 3–4
/// объектов — изолированная минимальная фикстура вместо общего SeedData.
/// </summary>
public sealed class Unit_SortStrategyTests
{
    /// <summary>
    /// Минимальный каталог с различными ценами и площадями
    /// (порядок вставки намеренно «случайный»: 1.5 млн → 4.2 млн → 3 млн).
    /// </summary>
    private static List<RealEstateObject> Catalog() => new()
    {
        Fixtures.Obj("Дешёвая студия", 1_500_000m, 24.0),
        Fixtures.Obj("Просторный дом", 4_200_000m, 140.0, category: Fixtures.House),
        Fixtures.Obj("Средняя квартира", 3_000_000m, 60.0),
    };

    /// <summary>Все стратегии сортировки — для параметризованных тестов контракта стратегии.</summary>
    public static TheoryData<IListingSortStrategy> AllSortStrategies => new()
    {
        new PriceSortStrategy(),
        new PriceDescendingSortStrategy(),
        new AreaSortStrategy(),
        new PricePerSquareMeterSortStrategy(),
        new SettlementThenPriceSortStrategy(),
    };

    // ------------------------------------------------------------------
    //  Каждая ConcreteStrategy: свой критерий упорядочивания
    // ------------------------------------------------------------------

    [Fact]
    public void PriceSort_ReturnsAscendingByPrice()
    {
        // Arrange — каталог 1.5 / 3.0 / 4.2 млн ₽
        var catalog = Catalog();
        var strategy = new PriceSortStrategy();

        // Act
        var sorted = strategy.Apply(catalog).ToList();

        // Assert — цены по возрастанию
        Assert.Equal(
            new[] { 1_500_000m, 3_000_000m, 4_200_000m },
            sorted.Select(o => o.Price));
    }

    [Fact]
    public void PriceDescendingSort_ReturnsDescendingByPrice()
    {
        // Arrange
        var catalog = Catalog();
        var strategy = new PriceDescendingSortStrategy();

        // Act
        var sorted = strategy.Apply(catalog).ToList();

        // Assert — цены по убыванию
        Assert.Equal(
            new[] { 4_200_000m, 3_000_000m, 1_500_000m },
            sorted.Select(o => o.Price));
    }

    [Fact]
    public void AreaSort_ReturnsDescendingByArea()
    {
        // Arrange — площади 24 / 60 / 140 м²
        var catalog = Catalog();
        var strategy = new AreaSortStrategy();

        // Act
        var sorted = strategy.Apply(catalog).ToList();

        // Assert — самые просторные первыми
        Assert.Equal(
            new[] { 140.0, 60.0, 24.0 },
            sorted.Select(o => o.Area));
    }

    [Fact]
    public void PricePerSquareMeterSort_ReturnsAscendingByPricePerSquareMeter()
    {
        // Arrange — специально подобранные цены/площади:
        // 1 760 000 / 80 = 22 000 ₽/м²; 2 400 000 / 100 = 24 000; 900 000 / 30 = 30 000
        var catalog = new List<RealEstateObject>
        {
            Fixtures.Obj("Люкс", 2_400_000m, 100.0),
            Fixtures.Obj("Крошка", 900_000m, 30.0),
            Fixtures.Obj("Оптимум", 1_760_000m, 80.0),
        };
        var strategy = new PricePerSquareMeterSortStrategy();

        // Act
        var sorted = strategy.Apply(catalog).ToList();

        // Assert — упорядочивание по производному критерию цена/м², не по цене
        Assert.Equal(
            new[] { "Оптимум", "Люкс", "Крошка" },
            sorted.Select(o => o.Title));
    }

    [Fact]
    public void SettlementThenPriceSort_GroupsBySettlementNameThenSortsByPrice()
    {
        // Arrange — два объекта в каждом посёлке; порядок вставки перемешан
        var catalog = new List<RealEstateObject>
        {
            Fixtures.Obj("Б-дом", 10_000_000m, 100.0, settlement: Fixtures.BetaCity),
            Fixtures.Obj("А-дом", 5_000_000m, 100.0, settlement: Fixtures.AlfaCity),
            Fixtures.Obj("Б-квартира", 3_000_000m, 50.0, settlement: Fixtures.BetaCity),
            Fixtures.Obj("А-квартира", 2_000_000m, 50.0, settlement: Fixtures.AlfaCity),
        };
        var strategy = new SettlementThenPriceSortStrategy();

        // Act
        var sorted = strategy.Apply(catalog).ToList();

        // Assert — «Альфа» (2 млн, 5 млн) перед «Бета» (3 млн, 10 млн)
        Assert.Equal(
            new[] { "А-квартира", "А-дом", "Б-квартира", "Б-дом" },
            sorted.Select(o => o.Title));
    }

    [Fact]
    public void PriceSort_EqualPrices_PreservesOriginalRelativeOrder()
    {
        // Arrange — два объекта с одинаковой ценой в «неестественном» порядке
        var first = Fixtures.Obj("Первый", 2_000_000m, 40.0);
        var second = Fixtures.Obj("Второй", 2_000_000m, 40.0);
        var catalog = new List<RealEstateObject> { second, first };
        var strategy = new PriceSortStrategy();

        // Act
        var sorted = strategy.Apply(catalog).ToList();

        // Assert — сортировка стабильна: равные ключи сохраняют исходный порядок
        Assert.Same(second, sorted[0]);
        Assert.Same(first, sorted[1]);
    }

    // ------------------------------------------------------------------
    //  Общий контракт любой стратегии (параметризация набором стратегий)
    // ------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(AllSortStrategies))]
    public void Sort_EmptyInput_ReturnsEmptyList(IListingSortStrategy strategy)
    {
        // Arrange — пустой каталог
        var empty = new List<RealEstateObject>();

        // Act
        var sorted = strategy.Apply(empty).ToList();

        // Assert — никаких исключений и пустой результат
        Assert.Empty(sorted);
    }

    [Theory]
    [MemberData(nameof(AllSortStrategies))]
    public void Strategy_HasNonEmptyNameAndDescription(IListingSortStrategy strategy)
    {
        // Act
        var name = strategy.Name;
        var description = strategy.Description;

        // Assert — контракт самопрезентации стратегии
        Assert.False(string.IsNullOrWhiteSpace(name));
        Assert.False(string.IsNullOrWhiteSpace(description));
    }

    // ------------------------------------------------------------------
    //  Контекст ListingSorter: делегирование и подмена стратегии на лету
    // ------------------------------------------------------------------

    [Fact]
    public void Sorter_UsesStrategyGivenInConstructor()
    {
        // Arrange
        var catalog = Catalog();
        var sorter = new ListingSorter(new PriceSortStrategy());

        // Act
        var sorted = sorter.Sort(catalog);

        // Assert — делегирование: самая дешёвая квартира первой
        Assert.Equal(1_500_000m, sorted[0].Price);
    }

    [Fact]
    public void SetStrategy_ReplacesAlgorithmAtRuntime()
    {
        // Arrange — сортер с возрастанием цены
        var catalog = Catalog();
        var sorter = new ListingSorter(new PriceSortStrategy());

        // Act — подменяем алгоритм в рантайме (суть паттерна Strategy)
        sorter.SetStrategy(new PriceDescendingSortStrategy());
        var sorted = sorter.Sort(catalog);

        // Assert — результат соответствует НОВОЙ стратегии
        Assert.IsType<PriceDescendingSortStrategy>(sorter.Strategy);
        Assert.Equal(4_200_000m, sorted[0].Price);
    }

    [Fact]
    public void Sort_DoesNotMutateSourceCollection()
    {
        // Arrange
        var catalog = Catalog();
        var originalOrder = catalog.Select(o => o.Title).ToList();
        var sorter = new ListingSorter(new PriceSortStrategy());

        // Act
        _ = sorter.Sort(catalog);

        // Assert — исходная коллекция осталась в прежнем порядке
        Assert.Equal(originalOrder, catalog.Select(o => o.Title));
    }
}
