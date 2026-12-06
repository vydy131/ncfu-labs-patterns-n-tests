using labs.Core;
using labs.Lab04_CompositeDecorator;
using Xunit;

namespace labs.Tests.TestLab05_Unit;

/// <summary>
/// UNIT-тесты декораторов цены (Lab04_CompositeDecorator): базовый компонент
/// <see cref="BasePrice"/>, конкретные декораторы <see cref="CommissionDecorator"/>,
/// <see cref="TaxDecorator"/>, <see cref="DiscountDecorator"/> и их композиция.
/// Каждый тест изолирован: один небольшой источник данных, один вызов,
/// одна проверяемая идея (AAA, один assert-концепт).
/// </summary>
public sealed class Unit_PriceDecoratorTests
{
    /// <summary>Источник данных с заданной базовой ценой (единственный параметр сценария).</summary>
    private static RealEstateObject Source(decimal price) =>
        Fixtures.Obj("Квартира-образец", price, 45.0);

    // ------------------------------------------------------------------
    //  Конкретный компонент BasePrice
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(1_000_000)]
    [InlineData(999)]
    [InlineData(0)]
    public void BasePrice_ReturnsSourcePriceUntouched(int price)
    {
        // Arrange — базовый компонент без декораторов
        var component = new BasePrice(Source((decimal)price));

        // Act
        var final = component.GetFinalPrice();

        // Assert — итоговая цена совпадает с базовой без изменений
        Assert.Equal((decimal)price, final);
    }

    [Fact]
    public void BasePrice_Describe_MentionsBasePrice()
    {
        // Arrange
        var component = new BasePrice(Source(1_250_000m));

        // Act
        var description = component.Describe();

        // Assert
        Assert.Contains("базовая цена", description);
    }

    // ------------------------------------------------------------------
    //  Конкретные декораторы: арифметика каждого правила
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(1_000_000, 5, 1_050_000.0)]
    [InlineData(2_000_000, 3, 2_060_000.0)]
    [InlineData(999, 5, 1048.95)]     // дробный результат без округления
    [InlineData(0, 5, 0.0)]           // граница: нулевая базовая цена
    public void Commission_AddsPercentOfInnerPrice(int basePrice, int ratePercent, double expected)
    {
        // Arrange
        var component = new CommissionDecorator(
            new BasePrice(Source((decimal)basePrice)), (decimal)ratePercent / 100m);

        // Act
        var final = component.GetFinalPrice();

        // Assert — базовая цена × (1 + ставка)
        Assert.Equal((decimal)expected, final);
    }

    [Theory]
    [InlineData(1_000_000, 1, 1_010_000.0)]
    [InlineData(999_999, 2, 1019998.98)]  // дробный результат без округления
    [InlineData(500_000, 0, 500_000.0)]   // граница: нулевая ставка
    [InlineData(1_000_000, 10, 1_100_000.0)]
    public void Tax_AddsPercentOfInnerPrice(int basePrice, int ratePercent, double expected)
    {
        // Arrange
        var component = new TaxDecorator(
            new BasePrice(Source((decimal)basePrice)), (decimal)ratePercent / 100m);

        // Act
        var final = component.GetFinalPrice();

        // Assert — базовая цена × (1 + ставка)
        Assert.Equal((decimal)expected, final);
    }

    [Theory]
    [InlineData(1_000_000, 10, 900_000.0)]
    [InlineData(999, 10, 899.1)]        // дробный результат без округления
    [InlineData(400_000, 25, 300_000.0)]
    [InlineData(5_000, 100, 0.0)]       // граница: скидка 100 % обнуляет цену
    [InlineData(5_000, 0, 5_000.0)]     // граница: нулевая ставка — цена без изменений
    public void Discount_SubtractsPercentOfInnerPrice(int basePrice, int ratePercent, double expected)
    {
        // Arrange
        var component = new DiscountDecorator(
            new BasePrice(Source((decimal)basePrice)), (decimal)ratePercent / 100m);

        // Act
        var final = component.GetFinalPrice();

        // Assert — базовая цена × (1 − ставка)
        Assert.Equal((decimal)expected, final);
    }

    // ------------------------------------------------------------------
    //  Ставки по умолчанию (контракт конструкторов без аргументов)
    // ------------------------------------------------------------------

    [Fact]
    public void Commission_DefaultConstructor_UsesFivePercent()
    {
        // Arrange
        var component = new CommissionDecorator(new BasePrice(Source(200_000m)));

        // Act + Assert — 200 000 + 5 % = 210 000
        Assert.Equal(210_000m, component.GetFinalPrice());
    }

    [Fact]
    public void Tax_DefaultConstructor_UsesOnePercent()
    {
        // Arrange
        var component = new TaxDecorator(new BasePrice(Source(200_000m)));

        // Act + Assert — 200 000 + 1 % = 202 000
        Assert.Equal(202_000m, component.GetFinalPrice());
    }

    [Fact]
    public void Discount_DefaultConstructor_UsesTenPercent()
    {
        // Arrange
        var component = new DiscountDecorator(new BasePrice(Source(200_000m)));

        // Act + Assert — 200 000 − 10 % = 180 000
        Assert.Equal(180_000m, component.GetFinalPrice());
    }

    // ------------------------------------------------------------------
    //  Describe(): человекочитаемое описание правила
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(5, "комиссия 5%")]
    [InlineData(15, "комиссия 15%")]
    public void Commission_Describe_MentionsOwnRate(int ratePercent, string expectedFragment)
    {
        // Arrange
        var component = new CommissionDecorator(
            new BasePrice(Source(100_000m)), (decimal)ratePercent / 100m);

        // Act
        var description = component.Describe();

        // Assert — описание содержит ставку конкретного декоратора
        Assert.Contains(expectedFragment, description);
    }

    // ------------------------------------------------------------------
    //  Композиция декораторов (суть паттерна Decorator)
    // ------------------------------------------------------------------

    [Fact]
    public void Composition_CommissionThenTax_AppliesRulesSequentially()
    {
        // Arrange — базовая цена 100 000 → +5 % = 105 000 → +1 % = 106 050
        var component = new TaxDecorator(
            new CommissionDecorator(new BasePrice(Source(100_000m)), 0.05m), 0.01m);

        // Act
        var final = component.GetFinalPrice();

        // Assert
        Assert.Equal(106_050m, final);
    }

    [Fact]
    public void Composition_ThreeDecorators_AppliesAllThreeRules()
    {
        // Arrange — 200 000 ×1.05 ×1.01 ×0.9 = 190 890
        var component = new DiscountDecorator(
            new TaxDecorator(
                new CommissionDecorator(new BasePrice(Source(200_000m)), 0.05m), 0.01m),
            0.10m);

        // Act
        var final = component.GetFinalPrice();

        // Assert
        Assert.Equal(190_890m, final);
    }

    [Theory]
    [InlineData(200_000)]
    [InlineData(777_777)]
    public void Composition_RuleOrder_DoesNotChangeMultiplicativeResult(int basePrice)
    {
        // Arrange — две цепочки из одних и тех же правил в разном порядке
        var source = Source((decimal)basePrice);
        var commissionFirst = new DiscountDecorator(
            new TaxDecorator(new CommissionDecorator(new BasePrice(source), 0.05m), 0.01m), 0.10m);
        var discountFirst = new CommissionDecorator(
            new TaxDecorator(new DiscountDecorator(new BasePrice(source), 0.10m), 0.01m), 0.05m);

        // Act
        var first = commissionFirst.GetFinalPrice();
        var second = discountFirst.GetFinalPrice();

        // Assert — правила чисто мультипликативны: порядок не влияет на итог
        Assert.Equal(first, second);
    }

    [Fact]
    public void Composition_SourceFlowsThroughWholeChain()
    {
        // Arrange
        var source = Source(100_000m);
        var component = new DiscountDecorator(
            new CommissionDecorator(new BasePrice(source), 0.05m), 0.10m);

        // Act + Assert — свойство Source пробрасывается сквозь всю цепочку
        Assert.Same(source, component.Source);
    }

    [Fact]
    public void Composition_Describe_ListsAllRulesInApplicationOrder()
    {
        // Arrange — цепочка «базовая цена → комиссия → скидка»
        var component = new DiscountDecorator(
            new CommissionDecorator(new BasePrice(Source(200_000m)), 0.05m), 0.20m);

        // Act
        var description = component.Describe();

        // Assert — описание перечисляет правила в порядке наложения
        Assert.StartsWith("базовая цена", description.TrimStart());
        Assert.Contains("комиссия", description);
        Assert.Contains("скидка", description);
        Assert.True(
            description.IndexOf("базовая цена", StringComparison.Ordinal)
            < description.IndexOf("комиссия", StringComparison.Ordinal)
            && description.IndexOf("комиссия", StringComparison.Ordinal)
            < description.IndexOf("скидка", StringComparison.Ordinal),
            "порядок описания: базовая цена → комиссия → скидка");
    }
}
