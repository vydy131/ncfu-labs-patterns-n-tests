using labs.Core;

namespace labs.Tests.TestLab03_Functional;

/// <summary>
/// МОДУЛЬНОЕ (компонентное) функциональное тестирование, часть 1.
/// Проверка единицы кода — статического класса <c>labs.Core.SeedData</c> — в изоляции
/// от остальных модулей. Ключевое функциональное требование к генератору —
/// детерминизм (фиксированный Random seed 42): одинаковый вызов даёт одинаковые данные.
/// </summary>
public class ModuleTests_SeedData
{
    [Fact(DisplayName = "FT-U1: SeedData.Categories — ровно 6 категорий с уникальными Id и специфицированными названиями")]
    public void Categories_ReturnsSixUniqueCategories()
    {
        var categories = SeedData.Categories(); // Act

        Assert.Equal(6, categories.Count);      // Assert
        Assert.Equal(categories.Select(c => c.Id), categories.Select(c => c.Id).Distinct());
        Assert.All(categories, c => Assert.False(string.IsNullOrWhiteSpace(c.Name)));
        Assert.Equal(["Квартира", "Дом", "Коммерческая", "Земельный участок", "Гараж", "Офис"],
            categories.Select(c => c.Name));
    }

    [Fact(DisplayName = "FT-U2: SeedData.Settlements — 12 населённых пунктов (>10 по спецификации) с уникальными Id и корректными полями")]
    public void Settlements_ReturnsTwelveUniqueSettlements()
    {
        var settlements = SeedData.Settlements(); // Act

        Assert.Equal(12, settlements.Count);      // Assert
        Assert.True(settlements.Count > 10, "спецификация: населённых пунктов больше 10");
        Assert.Equal(settlements.Select(s => s.Id), settlements.Select(s => s.Id).Distinct());
        Assert.All(settlements, s =>
        {
            Assert.False(string.IsNullOrWhiteSpace(s.Name));
            Assert.False(string.IsNullOrWhiteSpace(s.Region));
            Assert.True(s.Population > 0);
        });
    }

    [Fact(DisplayName = "FT-U3: GenerateObjects без аргументов создаёт ровно 120 объектов")]
    public void GenerateObjects_DefaultCount_Is120()
    {
        Assert.Equal(120, SeedData.GenerateObjects().Count); // Act + Assert
    }

    [Fact(DisplayName = "FT-U4: GenerateObjects детерминирован — два вызова подряд дают идентичные последовательности")]
    public void GenerateObjects_IsDeterministic_SameSequenceEachCall()
    {
        var first = SeedData.GenerateObjects();   // Act
        var second = SeedData.GenerateObjects();

        Assert.Equal(first.Count, second.Count);  // Assert: те же данные, поле в поле
        Fixtures.AssertObjectsEqual(first, second, compareIds: false); // Id = Guid.NewGuid(), вне детерминизма
    }

    [Theory(DisplayName = "FT-U5: GenerateObjects(count) создаёт ровно count объектов с валидными полями")]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(120)]
    [InlineData(500)]
    public void GenerateObjects_RespectsCount_AndFieldsAreValid(int count)
    {
        var items = SeedData.GenerateObjects(count); // Act

        Assert.Equal(count, items.Count);            // Assert
        Assert.All(items, o =>
        {
            Assert.False(string.IsNullOrWhiteSpace(o.Title));
            Assert.False(string.IsNullOrWhiteSpace(o.Address));
            Assert.True(o.Area > 0);
            Assert.True(o.Price > 0);
            Assert.True(o.Rooms >= 0);
            Assert.True(Enum.IsDefined(o.Status));
            Assert.Contains(SeedData.Categories(), c => c.Id == o.Category.Id);
            Assert.Contains(SeedData.Settlements(), s => s.Id == o.Settlement.Id);
        });
    }

    [Theory(DisplayName = "FT-U6: GenerateObjects детерминирован при любом count — повторный вызов даёт те же данные")]
    [InlineData(10)]
    [InlineData(50)]
    public void GenerateObjects_IsDeterministic_ForAnyCount(int count)
    {
        var first = SeedData.GenerateObjects(count);   // Act
        var second = SeedData.GenerateObjects(count);

        Assert.Equal(count, first.Count);              // Assert
        Fixtures.AssertObjectsEqual(first, second, compareIds: false); // Id вне детерминизма
    }
}
