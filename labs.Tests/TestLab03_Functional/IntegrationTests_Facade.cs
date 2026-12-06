using labs.Core;
using labs.Lab05_FacadeFlyweight;

namespace labs.Tests.TestLab03_Functional;

/// <summary>
/// ИНТЕГРАЦИОННОЕ функциональное тестирование, часть 2: Лаба 05 (Facade + Flyweight).
/// Проверяется взаимодействие подсистем фасада: валидация → фабрика приспособленцев →
/// хранилище → поисковый движок → экспортёры. Клиент общается только с фасадом;
/// сквозная цепочка «CRUD → поиск → экспорт» проходит через одну точку входа.
/// </summary>
public class IntegrationTests_Facade
{
    [Fact(DisplayName = "FT-I2a: Фасад: сквозная цепочка CRUD → поиск → экспорт работает через единую точку входа")]
    public void Facade_CrudSearchExport_ChainWorks()
    {
        Fixtures.InTempDir(dir =>
        {
            var facade = new RealEstateFacade();                          // Arrange
            var flat = facade.Add(new ListingSpec(
                "Квартира у парка", 1, 1, "ул. Невская, д. 1", 64, 8_500_000m, 3, ObjectStatus.Published));
            var house = facade.Add(new ListingSpec(
                "Дом с участком", 2, 4, "ул. Лесная, д. 7", 180, 12_000_000m, 5, ObjectStatus.Draft));
            var garage = facade.Add(new ListingSpec(
                "Гараж в центре", 5, 8, "ул. Гаражная, д. 2", 20, 900_000m, 0, ObjectStatus.Published));
            Assert.Equal(3, facade.Count);

            // Поиск: по категории, статусу, тексту (без учёта регистра), диапазону цены
            Assert.Single(facade.Search(new SearchQuery { CategoryId = 1 }));
            Assert.Equal(2, facade.Search(new SearchQuery { Status = ObjectStatus.Published }).Count);
            Assert.Single(facade.Search(new SearchQuery { Text = "ДОМ" }));
            Assert.Single(facade.Search(new SearchQuery { Text = "лесная" }));
            Assert.Single(facade.Search(new SearchQuery { MinPrice = 9_000_000m, MaxPrice = 13_000_000m })); // только дом 12 млн

            // Update: цена и статус, поиск видит изменения
            Assert.True(facade.UpdatePrice(flat.Id, 9_900_000m));
            Assert.Equal(9_900_000m, facade.Find(flat.Id)!.Price);
            Assert.True(facade.UpdateStatus(house.Id, ObjectStatus.Published));
            Assert.Equal(ObjectStatus.Published, facade.Find(house.Id)!.Status);
            Assert.Equal(2, facade.Search(new SearchQuery { MinPrice = 9_900_000m }).Count);
            Assert.Single(facade.Search(new SearchQuery { MinPrice = 9_900_000m, CategoryId = 1 })); // новая цена видна в поиске

            // Delete: удалённый объект исчезает из поиска
            Assert.True(facade.Delete(garage.Id));
            Assert.Equal(2, facade.Count);
            Assert.Null(facade.Find(garage.Id));
            Assert.Equal(2, facade.Search(SearchQuery.All).Count);

            // Экспорт: JSON round-trip + текстовый отчёт
            var jsonPath = facade.ExportJson(Path.Combine(dir, "portfolio.json"));
            var reloaded = JsonStore.Load(jsonPath);
            Assert.Equal(2, reloaded.Count);
            Assert.Contains(reloaded, o => o.Id == flat.Id);
            Assert.Contains(reloaded, o => o.Id == house.Id);
            Assert.DoesNotContain(reloaded, o => o.Id == garage.Id);

            var reportPath = facade.ExportTextReport(Path.Combine(dir, "report.txt"));
            var text = File.ReadAllText(reportPath);
            Assert.Contains("Всего объектов", text);
            Assert.Contains(flat.Title, text);
            Assert.Contains(house.Title, text);
            Assert.DoesNotContain(garage.Title, text);
        });
    }

    [Fact(DisplayName = "FT-I2b: Фасад и фабрика приспособленцев: объявления ссылаются на разделяемые экземпляры Category/Settlement")]
    public void Facade_Add_ResolvesSharedFlyweights()
    {
        var facade = new RealEstateFacade();                              // Arrange

        var a = facade.Add(new ListingSpec("Объект А", 1, 1, "адрес", 40, 3_000_000m, 1)); // Act
        var b = facade.Add(new ListingSpec("Объект Б", 1, 1, "адрес", 60, 4_000_000m, 2));
        var c = facade.Add(new ListingSpec("Объект В", 6, 12, "адрес", 90, 9_000_000m, 0));

        Assert.Same(a.Category, b.Category);                              // Assert: разделяемый экземпляр
        Assert.Same(a.Settlement, b.Settlement);
        Assert.NotSame(a.Category, c.Category);
        Assert.NotSame(a.Settlement, c.Settlement);
        Assert.Equal(SeedData.Categories()[0], a.Category);               // значения — из справочников Core
        Assert.Equal(SeedData.Settlements()[11], c.Settlement);
    }

    [Fact(DisplayName = "FT-I2c: Фасад централизованно отклоняет некорректные данные и неизвестные справочники")]
    public void Facade_RejectsInvalidSpecs_AndUnknownReferences()
    {
        var facade = new RealEstateFacade();                              // Arrange

        Assert.ThrowsAny<ArgumentException>(() =>                         // Act + Assert
            facade.Add(new ListingSpec("", 1, 1, "адрес", 40, 100m, 1)));
        Assert.ThrowsAny<ArgumentException>(() =>
            facade.Add(new ListingSpec("   ", 1, 1, "адрес", 40, 100m, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            facade.Add(new ListingSpec("X", 1, 1, "адрес", 40, 0m, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            facade.Add(new ListingSpec("X", 1, 1, "адрес", 40, -5m, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            facade.Add(new ListingSpec("X", 1, 1, "адрес", 0, 100m, 1)));
        Assert.Throws<KeyNotFoundException>(() =>                         // неизвестный приспособленец
            facade.Add(new ListingSpec("X", 999, 1, "адрес", 40, 100m, 1)));
        Assert.Throws<KeyNotFoundException>(() =>
            facade.Add(new ListingSpec("X", 1, 999, "адрес", 40, 100m, 1)));

        Assert.Equal(0, facade.Count);                                    // хранилище не засорено
    }
}
