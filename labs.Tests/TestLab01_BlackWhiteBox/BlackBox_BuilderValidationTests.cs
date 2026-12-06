using labs.Core;
using labs.Lab01_BuilderSingleton;
using Xunit;

namespace labs.Tests.TestLab01_BlackWhiteBox;

/// <summary>
/// ЧЁРНЫЙ ЯЩИК, часть 1: классы эквивалентности и граничные значения
/// для валидации <see cref="RealEstateBuilder.Build()"/>.
/// Внутренний код строителя не анализируется: тесты построены по
/// спецификации правил валидации (см. таблицу классов эквивалентности в README).
/// </summary>
public sealed class BlackBox_BuilderValidationTests
{
    /// <summary>Поля, которые строитель обязан проверять на комплектность.</summary>
    public enum Field { Title, Category, Settlement, Address, Area }

    /// <summary>Валидный «полный» набор шагов — база для граничных экспериментов.</summary>
    private static IRealEstateBuilder ValidBuilder() => new RealEstateBuilder()
        .WithTitle("Студия у метро")
        .WithCategory(Fixtures.Apartment)
        .WithSettlement(Fixtures.CentralCity)
        .WithAddress("ул. Ленина, д. 1")
        .WithArea(42.5)
        .WithRooms(1)
        .WithPrice(3_500_000m)
        .WithStatus(ObjectStatus.Published);

    // ------------------------------------------------------------------
    // 1. Классы эквивалентности: корректный путь
    // ------------------------------------------------------------------

    [Fact]
    public void Build_AllEquivalenceClassesValid_ReturnsConfiguredObject()
    {
        var built = ValidBuilder().Build();

        Assert.Equal("Студия у метро", built.Title);
        Assert.Equal(Fixtures.Apartment, built.Category);
        Assert.Equal(Fixtures.CentralCity, built.Settlement);
        Assert.Equal("ул. Ленина, д. 1", built.Address);
        Assert.Equal(42.5, built.Area);
        Assert.Equal(1, built.Rooms);
        Assert.Equal(3_500_000m, built.Price);
        Assert.Equal(ObjectStatus.Published, built.Status);
    }

    [Fact]
    public void WithTitle_TrimsSurroundingWhitespace()
    {
        var built = ValidBuilder().WithTitle("  Дом с участком  ").Build();

        Assert.Equal("Дом с участком", built.Title);
    }

    [Fact]
    public void WithAddress_TrimsSurroundingWhitespace()
    {
        var built = ValidBuilder().WithAddress("\t пер. Школьный, 5 ").Build();

        Assert.Equal("пер. Школьный, 5", built.Address);
    }

    [Fact]
    public void Build_TypicalValues_AcceptsEveryCategoryName()
    {
        // Категория — эквивалентный класс «любая существующая категория».
        var categories = new[]
        {
            new Category(1, "Квартира"), new Category(2, "Дом"),
            new Category(3, "Коммерческая"), new Category(4, "Земельный участок"),
            new Category(5, "Гараж"), new Category(6, "Офис"),
        };

        foreach (var category in categories)
        {
            var built = ValidBuilder().WithCategory(category).Build();
            Assert.Equal(category, built.Category);
        }
    }

    // ------------------------------------------------------------------
    // 2. Классы эквивалентности «поле не задано»
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(Field.Title, "не задано название")]
    [InlineData(Field.Category, "не задана категория")]
    [InlineData(Field.Settlement, "не задан населённый пункт")]
    [InlineData(Field.Address, "не задан адрес")]
    [InlineData(Field.Area, "площадь должна быть положительной")]
    public void Build_MissingRequiredField_RejectedWithSpecificMessage(Field omitted, string expectedError)
    {
        var builder = new RealEstateBuilder();

        // Задаём всё, кроме поля omitted (его значение остаётся «по умолчанию»).
        if (omitted != Field.Title) builder.WithTitle("Объект");
        if (omitted != Field.Category) builder.WithCategory(Fixtures.Apartment);
        if (omitted != Field.Settlement) builder.WithSettlement(Fixtures.CentralCity);
        if (omitted != Field.Address) builder.WithAddress("ул. Ленина, д. 1");
        if (omitted != Field.Area) builder.WithArea(42.5);

        var ex = Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Contains(expectedError, ex.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n ")]
    public void Build_TitleEmptyOrWhitespace_Rejected(string title)
    {
        var builder = ValidBuilder().WithTitle(title);

        var ex = Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Contains("не задано название", ex.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Build_AddressEmptyOrWhitespace_Rejected(string address)
    {
        var builder = ValidBuilder().WithAddress(address);

        var ex = Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Contains("не задан адрес", ex.Message);
    }

    [Fact]
    public void Build_CategoryNull_Rejected()
    {
        var fresh = new RealEstateBuilder()
            .WithTitle("Объект")
            .WithSettlement(Fixtures.CentralCity)
            .WithAddress("адрес")
            .WithArea(10)
            .WithPrice(1m);

        var ex = Assert.Throws<InvalidOperationException>(() => fresh.Build());
        Assert.Contains("не задана категория", ex.Message);
    }

    [Fact]
    public void Build_SettlementNull_Rejected()
    {
        var fresh = new RealEstateBuilder()
            .WithTitle("Объект")
            .WithCategory(Fixtures.Apartment)
            .WithAddress("адрес")
            .WithArea(10)
            .WithPrice(1m);

        var ex = Assert.Throws<InvalidOperationException>(() => fresh.Build());
        Assert.Contains("не задан населённый пункт", ex.Message);
    }

    // ------------------------------------------------------------------
    // 3. Граничные значения: площадь (допустимо строго > 0)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(-1.0, false)]   // за нижней границей
    [InlineData(-0.001, false)] // сразу за границей
    [InlineData(0.0, false)]    // сама граница — отклоняется
    [InlineData(0.001, true)]   // чуть выше границы — допустимо
    [InlineData(1.0, true)]     // типичное значение
    [InlineData(1_000_000.0, true)] // верхняя «разумная» граница
    public void Build_AreaBoundaries(double area, bool shouldBeAccepted)
    {
        var builder = ValidBuilder().WithArea(area);

        if (shouldBeAccepted)
        {
            var built = builder.Build();
            Assert.Equal(area, built.Area);
        }
        else
        {
            var ex = Assert.Throws<InvalidOperationException>(() => builder.Build());
            Assert.Contains("площадь должна быть положительной", ex.Message);
        }
    }

    // ------------------------------------------------------------------
    // 4. Граничные значения: цена (допустимо >= 0, нулевая цена легальна)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(-0.01, false)]  // за нижней границей
    [InlineData(-1.0, false)]   // явно отрицательная
    [InlineData(0.0, true)]     // граница: нулевая цена ДОПУСТИМА
    [InlineData(0.01, true)]
    [InlineData(1.0, true)]
    public void Build_PriceBoundaries(double price, bool shouldBeAccepted)
    {
        var builder = ValidBuilder().WithPrice((decimal)price);

        if (shouldBeAccepted)
        {
            var built = builder.Build();
            Assert.Equal((decimal)price, built.Price);
        }
        else
        {
            var ex = Assert.Throws<InvalidOperationException>(() => builder.Build());
            Assert.Contains("цена не может быть отрицательной", ex.Message);
        }
    }

    // ------------------------------------------------------------------
    // 5. Агрегация ошибок и повторное использование строителя
    // ------------------------------------------------------------------

    [Fact]
    public void Build_AllRequiredFieldsMissing_AggregatesAllErrors()
    {
        // Новый строитель: не заданы название, категория, населённый пункт,
        // адрес; площадь по умолчанию 0 — тоже ошибочна. Цена 0 допустима.
        var ex = Assert.Throws<InvalidOperationException>(
            () => new RealEstateBuilder().Build());

        Assert.Contains("не задано название", ex.Message);
        Assert.Contains("не задана категория", ex.Message);
        Assert.Contains("не задан населённый пункт", ex.Message);
        Assert.Contains("не задан адрес", ex.Message);
        Assert.Contains("площадь должна быть положительной", ex.Message);
        // Цена не должна попасть в отчёт об ошибках:
        Assert.DoesNotContain("цена", ex.Message);
    }

    [Fact]
    public void Reset_ClearsPreviousSteps_NextBuildRequiresFullInput()
    {
        var builder = ValidBuilder();

        builder.Reset();

        // После сброса строитель «пуст»: все обязательные шаги потеряны.
        var ex = Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Contains("не задано название", ex.Message);

        // Повторное использование после Reset работает как обычно.
        var built = builder
            .WithTitle("Второй объект")
            .WithCategory(Fixtures.Apartment)
            .WithSettlement(Fixtures.CentralCity)
            .WithAddress("пр. Мира, 10")
            .WithArea(75)
            .WithRooms(3)
            .WithPrice(9_000_000m)
            .Build();

        Assert.Equal("Второй объект", built.Title);
        Assert.Equal(75, built.Area);
    }

    // ------------------------------------------------------------------
    // 6. Наблюдение чёрного ящика: Rooms валидацией Build не проверяется
    // ------------------------------------------------------------------

    [Fact]
    public void Build_NegativeRooms_DocumentedBehaviour_NotValidated()
    {
        // Спецификация Build() не содержит правила для Rooms.
        // Фиксируем фактическое поведение как контракт (замечание в README:
        // валидация комнат живёт в цепочке Lab08, а не в строителе).
        var built = ValidBuilder().WithRooms(-1).Build();

        Assert.Equal(-1, built.Rooms);
    }
}
