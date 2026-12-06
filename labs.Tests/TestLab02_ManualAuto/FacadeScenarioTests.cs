using labs.Core;
using labs.Lab05_FacadeFlyweight;

namespace labs.Tests.TestLab02_ManualAuto;

/// <summary>
/// Автоматизированные сценарии TC-01…TC-06 чек-листа лабораторной 02:
/// те же проверки, что выполнялись вручную через меню (пункт 5, Lab05 Facade),
/// но через public API фасада — CRUD, валидация, поиск, сводка, экспорт.
/// </summary>
public sealed class FacadeScenarioTests
{
    // ------------------------------------------------------------------ TC-01

    [Fact(DisplayName = "TC-01: Add с корректными данными увеличивает Count и возвращает Draft")]
    public void Add_ValidSpec_IncreasesCountAndReturnsDraft()
    {
        var facade = new RealEstateFacade();
        var spec = new ListingSpec("Квартира с балконом", 1, 1, "ул. Тестовая, д. 1",
            Area: 54.5, Price: 6_500_000m, Rooms: 2);

        var added = facade.Add(spec);

        Assert.Equal(1, facade.Count);
        Assert.NotEqual(Guid.Empty, added.Id);
        Assert.Equal("Квартира с балконом", added.Title);
        Assert.Equal(1, added.Category.Id);
        Assert.Equal(1, added.Settlement.Id);
        Assert.Equal("ул. Тестовая, д. 1", added.Address);
        Assert.Equal(54.5, added.Area);
        Assert.Equal(6_500_000m, added.Price);
        Assert.Equal(2, added.Rooms);
        Assert.Equal(ObjectStatus.Draft, added.Status); // статус по умолчанию
        Assert.Equal(added, facade.Find(added.Id));     // объявление доступно по Id
    }

    // ------------------------------------------------------------------ TC-02

    [Theory(DisplayName = "TC-02a: Add с пустым заголовком отклоняется исключением")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Add_BlankTitle_Throws(string? title)
    {
        var facade = new RealEstateFacade();
        var spec = new ListingSpec(title!, 1, 1, "адрес", 10, 100m, 1);

        Assert.ThrowsAny<ArgumentException>(() => facade.Add(spec));
    }

    [Theory(DisplayName = "TC-02b: Add с ценой ≤ 0 отклоняется ArgumentOutOfRangeException")]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-9_999_999)]
    public void Add_NonPositivePrice_Throws(int badPrice)
    {
        var facade = new RealEstateFacade();
        var spec = new ListingSpec("Объект", 1, 1, "адрес", 10, (decimal)badPrice, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => facade.Add(spec));
        Assert.Equal(0, facade.Count); // отклонённое объявление не попало в портфель
    }

    [Theory(DisplayName = "TC-02c: Add с площадью ≤ 0 отклоняется ArgumentOutOfRangeException")]
    [InlineData(0.0)]
    [InlineData(-2.5)]
    public void Add_NonPositiveArea_Throws(double badArea)
    {
        var facade = new RealEstateFacade();
        var spec = new ListingSpec("Объект", 1, 1, "адрес", badArea, 100m, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => facade.Add(spec));
        Assert.Equal(0, facade.Count);
    }

    // ------------------------------------------------------------------ TC-03

    [Fact(DisplayName = "TC-03a: UpdatePrice меняет цену существующего объявления")]
    public void UpdatePrice_ExistingId_ChangesPrice()
    {
        var item = Fixtures.MakeObject(price: 5_000_000m);
        var facade = new RealEstateFacade([item]);

        Assert.True(facade.UpdatePrice(item.Id, 7_250_000m));
        Assert.Equal(7_250_000m, facade.Find(item.Id)!.Price);
    }

    [Fact(DisplayName = "TC-03b: UpdatePrice по несуществующему Id возвращает false")]
    public void UpdatePrice_UnknownId_ReturnsFalse()
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio());

        Assert.False(facade.UpdatePrice(Guid.NewGuid(), 1m));
    }

    [Theory(DisplayName = "TC-03c: UpdatePrice с ценой ≤ 0 отклоняется исключением")]
    [InlineData(0)]
    [InlineData(-500)]
    public void UpdatePrice_NonPositive_Throws(int badPrice)
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio());
        var id = facade.Search()[0].Id;

        Assert.Throws<ArgumentOutOfRangeException>(() => facade.UpdatePrice(id, (decimal)badPrice));
    }

    [Fact(DisplayName = "TC-03d: UpdateStatus меняет статус существующего и возвращает false для неизвестного")]
    public void UpdateStatus_KnownAndUnknownIds()
    {
        var item = Fixtures.MakeObject(status: ObjectStatus.Draft);
        var facade = new RealEstateFacade([item]);

        Assert.True(facade.UpdateStatus(item.Id, ObjectStatus.Published));
        Assert.Equal(ObjectStatus.Published, facade.Find(item.Id)!.Status);
        Assert.False(facade.UpdateStatus(Guid.NewGuid(), ObjectStatus.Sold));
    }

    [Fact(DisplayName = "TC-03e: Delete удаляет существующее объявление и возвращает false для неизвестного")]
    public void Delete_KnownAndUnknownIds()
    {
        var item = Fixtures.MakeObject();
        var facade = new RealEstateFacade([item, Fixtures.MakeObject("Второй объект")]);

        Assert.True(facade.Delete(item.Id));
        Assert.Equal(1, facade.Count);
        Assert.Null(facade.Find(item.Id));
        Assert.False(facade.Delete(item.Id)); // повторное удаление того же Id
        Assert.False(facade.Delete(Guid.NewGuid()));
    }

    [Fact(DisplayName = "TC-03f: Find по несуществующему Id возвращает null")]
    public void Find_UnknownId_ReturnsNull()
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio());

        Assert.Null(facade.Find(Guid.NewGuid()));
    }

    // ------------------------------------------------------------------ TC-04

    [Fact(DisplayName = "TC-04a: Search без условий возвращает весь портфель")]
    public void Search_NoFilters_ReturnsWholePortfolio()
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio());

        Assert.Equal(3, facade.Search().Count);
        Assert.Equal(3, facade.Search(null).Count);
        Assert.Equal(3, facade.Search(SearchQuery.All).Count); // IsEmpty → все объекты
    }

    [Fact(DisplayName = "TC-04b: Search по категории возвращает только объекты этой категории")]
    public void Search_ByCategory_ReturnsOnlyMatching()
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio());

        var found = facade.Search(new SearchQuery { CategoryId = 1 });

        Assert.Equal(2, found.Count);
        Assert.All(found, o => Assert.Equal(1, o.Category.Id));
    }

    [Fact(DisplayName = "TC-04c: Search по цене — границы диапазона включаются в выборку")]
    public void Search_PriceBounds_AreInclusive()
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio()); // 5 / 6 / 9 млн

        // Ровно на границе 6 млн — объект с ценой 6 000 000 найден (граница включена).
        Assert.Equal("Дом у моря",
            Assert.Single(facade.Search(new SearchQuery { MinPrice = 6_000_000m, MaxPrice = 6_000_000m })).Title);
        // Значение чуть выше минимальной границы исключает объект за ней.
        Assert.Equal(2, facade.Search(new SearchQuery { MinPrice = 5_000_000.01m }).Count);
        Assert.Single(facade.Search(new SearchQuery { MaxPrice = 5_999_999.99m }));
        Assert.Empty(facade.Search(new SearchQuery { MaxPrice = 4_999_999.99m }));
        Assert.Empty(facade.Search(new SearchQuery { MinPrice = 9_000_000.01m }));
    }

    [Fact(DisplayName = "TC-04d: Search по тексту не зависит от регистра и ищет в заголовке и адресе")]
    public void Search_Text_IsCaseInsensitive_AndCoversAddress()
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio());

        Assert.Single(facade.Search(new SearchQuery { Text = "дом у моря" }));   // заголовок, ниже регистром
        Assert.Single(facade.Search(new SearchQuery { Text = "ленина" }));       // адрес, выше регистром
        Assert.Empty(facade.Search(new SearchQuery { Text = "юпитер" }));
    }

    [Fact(DisplayName = "TC-04e: Search объединяет условия по «И»")]
    public void Search_CombinedFilters_AreConjunctive()
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio());

        var found = facade.Search(new SearchQuery { CategoryId = 1, MinPrice = 7_000_000m });

        var item = Assert.Single(found);
        Assert.Equal("Квартира в центре", item.Title);
    }

    // ------------------------------------------------------------------ TC-05

    [Fact(DisplayName = "TC-05: Summary сводится с портфелем: итоги и разбивки по категориям и статусам")]
    public void Summary_TotalAndSlices_AggregatePortfolio()
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio()); // 5 + 6 + 9 = 20 млн, площадь 150

        var summary = facade.Summary();

        Assert.Equal(3, summary.Total);
        Assert.Equal(20_000_000m, summary.TotalPrice);
        Assert.Equal(150.0, summary.TotalArea, precision: 5);
        Assert.Equal(3, summary.ByCategory.Sum(c => c.Count));
        Assert.Equal(3, summary.ByStatus.Sum(s => s.Count));

        var apartments = Assert.Single(summary.ByCategory, c => c.Name == "Категория 1");
        Assert.Equal(2, apartments.Count);
        Assert.Equal(14_000_000m, apartments.TotalPrice);

        Assert.Single(summary.ByStatus, s => s.Status == ObjectStatus.Sold && s.Count == 1);
    }

    // ------------------------------------------------------------------ TC-06

    [Fact(DisplayName = "TC-06a: ExportJson создаёт файл, JSON перечитывается без потерь")]
    public void ExportJson_CreatesFile_RoundTripPreservesData()
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio());
        var dir = Fixtures.NewTempDir();
        try
        {
            var path = facade.ExportJson(Path.Combine(dir, "listings.json"));

            Assert.True(File.Exists(path));
            var loaded = JsonStore.Load(path);
            Assert.Equal(facade.Count, loaded.Count);
            var portfolio = facade.Search();
            for (var i = 0; i < portfolio.Count; i++)
            {
                Assert.Equal(portfolio[i].Title, loaded[i].Title);
                Assert.Equal(portfolio[i].Price, loaded[i].Price);
                Assert.Equal(portfolio[i].Status, loaded[i].Status);
                Assert.Equal(portfolio[i].Category.Id, loaded[i].Category.Id);
                Assert.Equal(portfolio[i].Settlement.Name, loaded[i].Settlement.Name);
            }
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact(DisplayName = "TC-06b: ExportTextReport создаёт отчёт с итогами и строками объектов")]
    public void ExportTextReport_CreatesFileWithTotals()
    {
        var facade = new RealEstateFacade(Fixtures.MakePortfolio());
        var dir = Fixtures.NewTempDir();
        try
        {
            var path = facade.ExportTextReport(Path.Combine(dir, "report.txt"));

            var text = File.ReadAllText(path);
            Assert.Contains("ОТЧЁТ ПО ОБЪЕКТАМ НЕДВИЖИМОСТИ", text);
            Assert.Contains("Всего объектов    : 3", text);
            Assert.Contains($"Суммарная стоимость: {20_000_000m:N0} ₽", text); // тот же формат, что в экспортёре
            Assert.Contains("ПО КАТЕГОРИЯМ", text);
            Assert.Contains("ПО СТАТУСАМ", text);
            Assert.Contains("Квартира на Невском", text);
            Assert.Contains("Дом у моря", text);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }
}
