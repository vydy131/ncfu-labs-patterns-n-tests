using labs.Core;
using labs.Lab11_StrategyTemplate;
using Xunit;

namespace labs.Tests.TestLab05_Unit;

/// <summary>
/// UNIT-тесты стратегий ценообразования (Lab11_StrategyTemplate):
/// четыре ConcreteStrategy, структура <see cref="PriceQuote"/> и контекст
/// <see cref="PriceCalculator"/>. Все тесты — на маленьких ручных объектах
/// с точно вычисленными ожиданиями (AAA, изоляция, параметризация).
/// </summary>
public sealed class Unit_PricingStrategyTests
{
    // ------------------------------------------------------------------
    //  MarketRateStrategy: цена = площадь × ставка категории
    // ------------------------------------------------------------------

    [Theory]
    [InlineData("Коммерческая", 50.0, 12_500_000)]      // ставка коммерции 250 000 ₽/м²
    [InlineData("Офис", 20.0, 5_000_000)]               // офис — тоже 250 000 ₽/м²
    [InlineData("Квартира", 50.0, 6_000_000)]           // обычная ставка 120 000 ₽/м²
    [InlineData("Дом", 100.0, 12_000_000)]
    [InlineData("Гараж", 18.0, 2_160_000)]
    [InlineData("Земельный участок", 10.0, 1_200_000)]
    public void Calculate_MarketRate_IsAreaTimesCategoryRate(
        string categoryName, double area, int expected)
    {
        // Arrange — базовая цена намеренно «неправильная»: стратегия её игнорирует
        var item = Fixtures.Obj("Объект", 999_999m, area, category: new Category(9, categoryName));
        var strategy = new MarketRateStrategy();

        // Act
        var price = strategy.Calculate(item, 999_999m);

        // Assert — цена пересчитана с нуля по площади и категории
        Assert.Equal((decimal)expected, price);
    }

    // ------------------------------------------------------------------
    //  RegionalMarkupStrategy: порог населения решает знак поправки
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(2_100_000, 1_000_000, 12, 5, 1_500_000, 1_120_000)] // крупный город: +12 %
    [InlineData(80_000, 1_000_000, 12, 5, 1_500_000, 950_000)]      // малый город: −5 %
    [InlineData(1_500_000, 2_000_000, 12, 5, 1_500_000, 2_240_000)] // граница: население == порог → надбавка
    [InlineData(80_000, 1_000_000, 10, 4, 1_000_000, 960_000)]      // кастомные ставки: −4 %
    [InlineData(2_000_000, 1_000_000, 10, 4, 1_000_000, 1_100_000)] // кастомные ставки: +10 %
    public void Calculate_RegionalMarkup_DependsOnPopulationThreshold(
        int population, int basePrice, int markupPercent, int discountPercent,
        int threshold, int expected)
    {
        // Arrange
        var settlement = new Settlement(7, "Город", "Регион", population);
        var item = Fixtures.Obj("Объект", (decimal)basePrice, 50.0, settlement: settlement);
        var strategy = new RegionalMarkupStrategy(markupPercent, discountPercent, threshold);

        // Act
        var price = strategy.Calculate(item, (decimal)basePrice);

        // Assert — поправка выбрана по порогу населения
        Assert.Equal((decimal)expected, price);
    }

    // ------------------------------------------------------------------
    //  FlashSaleStrategy: скидка только на гаражи и земельные участки
    // ------------------------------------------------------------------

    [Theory]
    [InlineData("Гараж", 200_000, 180_000)]                // −10 %
    [InlineData("Земельный участок", 1_000_000, 900_000)]  // −10 %
    [InlineData("Квартира", 200_000, 200_000)]             // без скидки
    [InlineData("Коммерческая", 200_000, 200_000)]
    [InlineData("Офис", 200_000, 200_000)]
    public void Calculate_FlashSale_DiscountsOnlyGarageAndLand(
        string categoryName, int basePrice, int expected)
    {
        // Arrange
        var item = Fixtures.Obj("Объект", (decimal)basePrice, 20.0, category: new Category(9, categoryName));
        var strategy = new FlashSaleStrategy();

        // Act
        var price = strategy.Calculate(item, (decimal)basePrice);

        // Assert — скидка зависит только от категории
        Assert.Equal((decimal)expected, price);
    }

    [Theory]
    [InlineData(25, 400_000, 300_000)]  // кастомная скидка 25 %
    [InlineData(0, 400_000, 400_000)]   // граница: нулевая скидка
    public void Calculate_FlashSale_CustomDiscountPercent(int discountPercent, int basePrice, int expected)
    {
        // Arrange — категория «Гараж» попадает под скидку при любой ставке
        var item = Fixtures.Obj("Гараж-объект", (decimal)basePrice, 20.0, category: Fixtures.Garage);
        var strategy = new FlashSaleStrategy(discountPercent);

        // Act
        var price = strategy.Calculate(item, (decimal)basePrice);

        // Assert
        Assert.Equal((decimal)expected, price);
    }

    // ------------------------------------------------------------------
    //  UrgentSaleStrategy: единая скидка на весь каталог
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(18, 1_000_000, 820_000)]
    [InlineData(50, 1_000_000, 500_000)]
    [InlineData(0, 1_000_000, 1_000_000)]  // граница: скидка 0 %
    [InlineData(18, 250, 205)]             // небольшая цена: 250 × 0.82 = 205
    public void Calculate_UrgentSale_AppliesDiscountToWholeCatalog(
        int discountPercent, int basePrice, int expected)
    {
        // Arrange
        var item = Fixtures.Obj("Объект", (decimal)basePrice, 40.0);
        var strategy = new UrgentSaleStrategy(discountPercent);

        // Act
        var price = strategy.Calculate(item, (decimal)basePrice);

        // Assert — скидка применяется независимо от категории и населённого пункта
        Assert.Equal((decimal)expected, price);
    }

    // ------------------------------------------------------------------
    //  PriceQuote: относительное изменение цены
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(1_000, 1_100, 10.0)]
    [InlineData(1_000, 950, -5.0)]
    [InlineData(1_000, 1_000, 0.0)]
    [InlineData(300, 400, 33.3)]   // округление до одного знака
    [InlineData(0, 500, 0.0)]      // граница: нулевая база → 0 %, деления нет
    public void DeltaPercent_IsSignedRelativeChangeRoundedToTenth(
        int basePrice, int finalPrice, double expectedPercent)
    {
        // Arrange
        var quote = new PriceQuote(
            Fixtures.Obj("Объект", (decimal)basePrice, 40.0), (decimal)basePrice, (decimal)finalPrice);

        // Act
        var delta = quote.DeltaPercent;

        // Assert
        Assert.Equal(expectedPercent, (double)delta, precision: 4);
    }

    // ------------------------------------------------------------------
    //  Контекст PriceCalculator
    // ------------------------------------------------------------------

    [Fact]
    public void Recalculate_ReturnsQuoteForEachItem_WithBasePriceFromSource()
    {
        // Arrange
        var items = new List<RealEstateObject>
        {
            Fixtures.Obj("Квартира", 2_000_000m, 50.0),
            Fixtures.Obj("Дом", 5_000_000m, 120.0),
        };
        var calculator = new PriceCalculator(new UrgentSaleStrategy(10));

        // Act
        var quotes = calculator.Recalculate(items);

        // Assert — по котировке на объект; база — текущая цена объекта
        Assert.Equal(2, quotes.Count);
        Assert.All(quotes, q => Assert.Equal(q.Item.Price, q.BasePrice));
    }

    [Fact]
    public void Recalculate_FinalPriceComesFromCurrentStrategy()
    {
        // Arrange — скидка 10 % на весь каталог
        var item = Fixtures.Obj("Квартира", 1_000_000m, 50.0);
        var calculator = new PriceCalculator(new UrgentSaleStrategy(10));

        // Act
        var quote = calculator.Recalculate(new[] { item }).Single();

        // Assert — 1 000 000 − 10 % = 900 000
        Assert.Equal(900_000m, quote.FinalPrice);
    }

    [Fact]
    public void Recalculate_DoesNotMutateSourceItems()
    {
        // Arrange
        var items = new List<RealEstateObject>
        {
            Fixtures.Obj("Квартира", 2_000_000m, 50.0),
            Fixtures.Obj("Дом", 5_000_000m, 120.0),
        };
        var calculator = new PriceCalculator(new UrgentSaleStrategy(50));

        // Act
        _ = calculator.Recalculate(items);

        // Assert — исходные объекты не изменились (результат — отдельные котировки)
        Assert.Equal(2_000_000m, items[0].Price);
        Assert.Equal(5_000_000m, items[1].Price);
    }

    [Fact]
    public void SetStrategy_ChangesResultsOfNextRecalculation()
    {
        // Arrange — калькулятор с «срочной продажей»
        var item = Fixtures.Obj("Квартира", 1_000_000m, 50.0);
        var calculator = new PriceCalculator(new UrgentSaleStrategy(10));
        var before = calculator.Recalculate(new[] { item }).Single().FinalPrice;

        // Act — подменяем стратегию в рантайме на рыночную ставку
        calculator.SetStrategy(new MarketRateStrategy());
        var after = calculator.Recalculate(new[] { item }).Single().FinalPrice;

        // Assert — пересчёт идёт уже по новой стратегии: 50 м² × 120 000 = 6 000 000
        Assert.Equal(6_000_000m, after);
        Assert.NotEqual(before, after);
    }
}
