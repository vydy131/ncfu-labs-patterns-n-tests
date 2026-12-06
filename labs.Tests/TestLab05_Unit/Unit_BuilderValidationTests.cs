using labs.Core;
using labs.Lab01_BuilderSingleton;
using Xunit;

namespace labs.Tests.TestLab05_Unit;

/// <summary>
/// UNIT-тесты валидации <see cref="RealEstateBuilder"/> (Lab01_BuilderSingleton).
/// Классический изолированный unit-набор: каждый тест следует шаблону
/// Arrange–Act–Assert, проверяет ровно один сценарий (один assert-концепт),
/// выполняется быстро и не зависит ни от других тестов, ни от внешних
/// ресурсов (файлы, сеть, глобальное состояние отсутствуют).
/// </summary>
public sealed class Unit_BuilderValidationTests
{
    /// <summary>Обязательные (проверяемые Build'ом) поля строителя — для параметризации.</summary>
    public enum RequiredField { Title, Category, Settlement, Address, Area }

    // ------------------------------------------------------------------
    //  Счастливый путь: полный набор валидных шагов
    // ------------------------------------------------------------------

    [Theory]
    [InlineData("Студия у метро", 21.5, 1, 2_500_000, ObjectStatus.Draft)]
    [InlineData("Дом с участком", 120.0, 5, 8_500_000, ObjectStatus.Published)]
    [InlineData("Гараж в центре", 18.0, 0, 900_000, ObjectStatus.Reserved)]
    public void Build_AllStepsValid_ReturnsObjectWithExactlyThoseValues(
        string title, double area, int rooms, int price, ObjectStatus status)
    {
        // Arrange — строитель прошёл все шаги с валидными значениями
        var builder = new RealEstateBuilder()
            .WithTitle(title)
            .WithCategory(Fixtures.Apartment)
            .WithSettlement(Fixtures.SmallTown)
            .WithAddress("ул. Тестовая, 1")
            .WithArea(area)
            .WithRooms(rooms)
            .WithPrice((decimal)price)
            .WithStatus(status);

        // Act — завершаем построение
        var built = builder.Build();

        // Assert — все поля продукта в точности соответствуют шагам строителя
        Assert.Equal(title, built.Title);
        Assert.Equal(Fixtures.Apartment, built.Category);
        Assert.Equal(Fixtures.SmallTown, built.Settlement);
        Assert.Equal("ул. Тестовая, 1", built.Address);
        Assert.Equal(area, built.Area);
        Assert.Equal(rooms, built.Rooms);
        Assert.Equal((decimal)price, built.Price);
        Assert.Equal(status, built.Status);
    }

    [Fact]
    public void Build_TwiceFromSameSteps_ReturnsIndependentInstances()
    {
        // Arrange — один строитель, полный валидный набор шагов
        IRealEstateBuilder builder = new RealEstateBuilder()
            .WithTitle("Повторяемый рецепт")
            .WithCategory(Fixtures.Apartment)
            .WithSettlement(Fixtures.MegaCity)
            .WithAddress("ул. Тестовая, 2")
            .WithArea(35.0)
            .WithRooms(1)
            .WithPrice(4_000_000m);

        // Act — два построения без промежуточных шагов
        var first = builder.Build();
        var second = builder.Build();

        // Assert — это два разных объекта, а не один и тот же экземпляр
        Assert.NotSame(first, second);
    }

    [Fact]
    public void WithSteps_ReturnSameBuilderInstance_FluentChainContract()
    {
        // Arrange
        var builder = new RealEstateBuilder();

        // Act — каждый шаг fluent-цепочки
        // Assert — все With*-методы возвращают тот же экземпляр (контракт Builder)
        Assert.Same(builder, builder.WithTitle("Квартира"));
        Assert.Same(builder, builder.WithCategory(Fixtures.Apartment));
        Assert.Same(builder, builder.WithSettlement(Fixtures.SmallTown));
        Assert.Same(builder, builder.WithAddress("ул. Тестовая, 3"));
        Assert.Same(builder, builder.WithArea(50.0));
        Assert.Same(builder, builder.WithRooms(2));
        Assert.Same(builder, builder.WithPrice(6_000_000m));
        Assert.Same(builder, builder.WithStatus(ObjectStatus.Draft));
        Assert.Same(builder, builder.Reset());
    }

    // ------------------------------------------------------------------
    //  Пропуск обязательного поля — по одному представителю каждого класса
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(RequiredField.Title, "не задано название")]
    [InlineData(RequiredField.Category, "не задана категория")]
    [InlineData(RequiredField.Settlement, "не задан населённый пункт")]
    [InlineData(RequiredField.Address, "не задан адрес")]
    [InlineData(RequiredField.Area, "площадь должна быть положительной")]
    public void Build_RequiredFieldOmitted_RejectedWithConcreteMessage(
        RequiredField omitted, string expectedMessage)
    {
        // Arrange — заполняем всё, КРОМЕ поля omitted (оно остаётся по умолчанию)
        var builder = new RealEstateBuilder();
        if (omitted != RequiredField.Title) builder.WithTitle("Объект без одного поля");
        if (omitted != RequiredField.Category) builder.WithCategory(Fixtures.Apartment);
        if (omitted != RequiredField.Settlement) builder.WithSettlement(Fixtures.MegaCity);
        if (omitted != RequiredField.Address) builder.WithAddress("ул. Тестовая, 4");
        if (omitted != RequiredField.Area) builder.WithArea(40.0);
        builder.WithPrice(1_000_000m); // цена — необязательное поле (0 допустим)

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        // Assert — сообщение называет конкретный пропущенный шаг
        Assert.Contains(expectedMessage, exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t \n")]
    public void Build_TitleBlank_Rejected(string title)
    {
        // Arrange — все шаги валидны, кроме пустого/пробельного названия
        var builder = ValidSteps().WithTitle(title);

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        // Assert
        Assert.Contains("не задано название", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \t ")]
    public void Build_AddressBlank_Rejected(string address)
    {
        // Arrange
        var builder = ValidSteps().WithAddress(address);

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        // Assert
        Assert.Contains("не задан адрес", exception.Message);
    }

    // ------------------------------------------------------------------
    //  Граничные значения: площадь > 0 (строго)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(-100.0, false)]     // далеко за границей
    [InlineData(-0.001, false)]     // шаг ниже границы
    [InlineData(0.0, false)]        // сама граница — отклоняется
    [InlineData(0.001, true)]       // шаг выше границы — допустимо
    [InlineData(56.7, true)]        // типичное значение
    public void Build_AreaBoundaries(double area, bool shouldBeAccepted)
    {
        // Arrange
        var builder = ValidSteps().WithArea(area);

        // Act + Assert — единый сценарий «граница площади», две ветви исхода
        if (shouldBeAccepted)
        {
            var built = builder.Build();
            Assert.Equal(area, built.Area);
        }
        else
        {
            var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());
            Assert.Contains("площадь должна быть положительной", exception.Message);
        }
    }

    // ------------------------------------------------------------------
    //  Граничные значения: цена >= 0 (нулевая цена легальна)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(-1.0, false)]
    [InlineData(-0.01, false)]
    [InlineData(0.0, true)]         // граница: нулевая цена ДОПУСТИМА
    [InlineData(1.0, true)]
    public void Build_PriceBoundaries(double price, bool shouldBeAccepted)
    {
        // Arrange
        var builder = ValidSteps().WithPrice((decimal)price);

        // Act + Assert
        if (shouldBeAccepted)
        {
            var built = builder.Build();
            Assert.Equal((decimal)price, built.Price);
        }
        else
        {
            var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());
            Assert.Contains("цена не может быть отрицательной", exception.Message);
        }
    }

    // ------------------------------------------------------------------
    //  Агрегация ошибок и повторное использование строителя
    // ------------------------------------------------------------------

    [Fact]
    public void Build_AllRequiredFieldsOmitted_AggregatesAllErrorsInOneMessage()
    {
        // Arrange — «пустой» строитель: нет названия, категории, населённого
        // пункта, адреса; площадь по умолчанию 0 тоже ошибочна
        var builder = new RealEstateBuilder();

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());

        // Assert — сообщение агрегирует ВСЕ ошибки, цена не упоминается (0 легален)
        Assert.Contains("не задано название", exception.Message);
        Assert.Contains("не задана категория", exception.Message);
        Assert.Contains("не задан населённый пункт", exception.Message);
        Assert.Contains("не задан адрес", exception.Message);
        Assert.Contains("площадь должна быть положительной", exception.Message);
        Assert.DoesNotContain("цена", exception.Message);
    }

    [Fact]
    public void Reset_ClearsAccumulatedSteps_NextBuildStartsFromScratch()
    {
        // Arrange — строитель с полным валидным набором шагов
        var builder = ValidSteps();

        // Act — сброс к исходному состоянию
        builder.Reset();

        // Assert — накопленные шаги потеряны, валидация снова отклоняет Build
        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Contains("не задано название", exception.Message);
    }

    // ------------------------------------------------------------------
    //  Документированное поведение: Rooms валидацией Build не проверяется
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(-3)]
    [InlineData(0)]
    [InlineData(7)]
    public void Build_RoomsPassedThroughWithoutValidation(int rooms)
    {
        // Arrange — все шаги валидны, комнаты за пределами «логичного» диапазона
        var builder = ValidSteps().WithRooms(rooms);

        // Act
        var built = builder.Build();

        // Assert — фактический контракт: Rooms не валидируется строителем,
        // проверка комнат живёт в цепочке Lab08
        Assert.Equal(rooms, built.Rooms);
    }

    /// <summary>Полный валидный набор шагов — база для точечных экспериментов.</summary>
    private static IRealEstateBuilder ValidSteps() => new RealEstateBuilder()
        .WithTitle("Объект-образец")
        .WithCategory(Fixtures.Apartment)
        .WithSettlement(Fixtures.SmallTown)
        .WithAddress("ул. Тестовая, 1")
        .WithArea(45.0)
        .WithRooms(2)
        .WithPrice(5_000_000m)
        .WithStatus(ObjectStatus.Published);
}
