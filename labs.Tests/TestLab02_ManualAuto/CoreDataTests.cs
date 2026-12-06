using labs.Core;

namespace labs.Tests.TestLab02_ManualAuto;

/// <summary>
/// Автоматизированные сценарии TC-09 чек-листа лабораторной 02:
/// доменное ядро — состав и детерминизм SeedData, сохранение/загрузка JsonStore.
/// </summary>
public sealed class CoreDataTests
{
    [Fact(DisplayName = "TC-09a: SeedData.Categories возвращает 6 категорий с уникальными Id")]
    public void Categories_ReturnsSixWithUniqueIds()
    {
        var categories = SeedData.Categories();

        Assert.Equal(6, categories.Count);
        Assert.Equal(categories.Count, categories.Select(c => c.Id).Distinct().Count());
        Assert.Contains(categories, c => c.Name == "Квартира");
        Assert.Contains(categories, c => c.Name == "Гараж");
    }

    [Fact(DisplayName = "TC-09b: SeedData.Settlements возвращает 12 населённых пунктов с уникальными Id")]
    public void Settlements_ReturnsTwelveWithUniqueIds()
    {
        var settlements = SeedData.Settlements();

        Assert.Equal(12, settlements.Count);
        Assert.Equal(settlements.Count, settlements.Select(s => s.Id).Distinct().Count());
        Assert.All(settlements, s => Assert.True(s.Population > 0));
    }

    [Fact(DisplayName = "TC-09c: GenerateObjects по умолчанию создаёт 120 корректно заполненных объектов")]
    public void GenerateObjects_Default120_AllFieldsValid()
    {
        var items = SeedData.GenerateObjects();

        Assert.Equal(120, items.Count);
        var categoryIds = SeedData.Categories().Select(c => c.Id).ToHashSet();
        var settlementIds = SeedData.Settlements().Select(s => s.Id).ToHashSet();
        foreach (var item in items)
        {
            Assert.False(string.IsNullOrWhiteSpace(item.Title));
            Assert.NotNull(item.Category);
            Assert.NotNull(item.Settlement);
            Assert.True(categoryIds.Contains(item.Category.Id), $"Неизвестная категория у «{item.Title}»");
            Assert.True(settlementIds.Contains(item.Settlement.Id), $"Неизвестный посёлок у «{item.Title}»");
            Assert.True(item.Area > 0);
            Assert.True(item.Price > 0);
            Assert.True(item.Rooms >= 0);
            Assert.True(Enum.IsDefined(item.Status));
        }
    }

    [Fact(DisplayName = "TC-09d: GenerateObjects детерминирован — два вызова дают одинаковые данные")]
    public void GenerateObjects_IsDeterministic()
    {
        var first = SeedData.GenerateObjects();
        var second = SeedData.GenerateObjects();

        Assert.Equal(first.Count, second.Count);
        for (var i = 0; i < first.Count; i++)
        {
            Assert.Equal(first[i].Title, second[i].Title);
            Assert.Equal(first[i].Address, second[i].Address);
            Assert.Equal(first[i].Area, second[i].Area);
            Assert.Equal(first[i].Price, second[i].Price);
            Assert.Equal(first[i].Rooms, second[i].Rooms);
            Assert.Equal(first[i].Status, second[i].Status);
            Assert.Equal(first[i].Category.Id, second[i].Category.Id);
            Assert.Equal(first[i].Settlement.Id, second[i].Settlement.Id);
        }
    }

    [Fact(DisplayName = "TC-09e: JsonStore.Save/Load — сохранённый портфель загружается без потерь")]
    public void JsonStore_SaveLoad_RoundTrip_PreservesData()
    {
        var portfolio = SeedData.GenerateObjects(25);
        var dir = Fixtures.NewTempDir();
        try
        {
            var path = Path.Combine(dir, "store.json");

            JsonStore.Save(path, portfolio);
            var loaded = JsonStore.Load(path);

            Assert.True(File.Exists(path));
            Assert.Equal(portfolio.Count, loaded.Count);
            for (var i = 0; i < portfolio.Count; i++)
            {
                Assert.Equal(portfolio[i].Id, loaded[i].Id);
                Assert.Equal(portfolio[i].Title, loaded[i].Title);
                Assert.Equal(portfolio[i].Price, loaded[i].Price);
                Assert.Equal(portfolio[i].Status, loaded[i].Status);
                Assert.Equal(portfolio[i].Category, loaded[i].Category); // record — сравнение по значению
                Assert.Equal(portfolio[i].Settlement, loaded[i].Settlement);
            }
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact(DisplayName = "TC-09f: JsonStore.Load несуществующего файла возвращает пустой список")]
    public void JsonStore_Load_MissingFile_ReturnsEmptyList()
    {
        var path = Path.Combine(Fixtures.NewTempDir(), "no_such_file.json");

        Assert.Empty(JsonStore.Load(path));
    }
}
