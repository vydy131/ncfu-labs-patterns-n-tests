using labs.Core;
using labs.Lab05_FacadeFlyweight;
using labs.Lab14_RepositoryUoW;

namespace labs.Tests.TestLab03_Functional;

/// <summary>
/// ПРИЁМОЧНОЕ тестирование (критерии приёмки из спецификации проверяются «глазами заказчика»)
/// и РЕГРЕССИОННОЕ тестирование (контрольный набор: ранее работавшее поведение не сломалось).
/// </summary>
public class AcceptanceRegressionTests
{
    // ---------------------------------------------------------------------
    //  ПРИЁМОЧНОЕ ТЕСТИРОВАНИЕ
    // ---------------------------------------------------------------------

    [Fact(DisplayName = "FT-A1: Приёмочный: критерии приёмки — 120 объектов, 6 категорий, 12 посёлков, полные реквизиты, формируется отчёт")]
    public void Acceptance_SystemMeetsAcceptanceCriteria()
    {
        // Критерий 1: справочники заполнены согласно спецификации
        var categories = SeedData.Categories();
        var settlements = SeedData.Settlements();
        var items = SeedData.GenerateObjects();
        Assert.Equal(6, categories.Count);
        Assert.True(settlements.Count > 10, "требование: населённых пунктов больше 10");
        Assert.Equal(120, items.Count);

        // Критерий 2: у каждого объекта заполнены обязательные реквизиты
        Assert.All(items, o =>
        {
            Assert.False(string.IsNullOrWhiteSpace(o.Title));
            Assert.False(string.IsNullOrWhiteSpace(o.Address));
            Assert.NotNull(o.Category);
            Assert.NotNull(o.Settlement);
            Assert.True(o.Area > 0);
            Assert.True(o.Price > 0);
            Assert.True(o.Rooms >= 0);
            Assert.True(Enum.IsDefined(o.Status));
        });

        // Критерий 3: ссылки на справочники корректны («внешние ключи» резолвятся)
        Assert.All(items, o => Assert.Contains(categories, c => c.Id == o.Category.Id));
        Assert.All(items, o => Assert.Contains(settlements, s => s.Id == o.Settlement.Id));

        // Критерий 4: отчёт по портфелю формируется и содержит сводные разделы
        Fixtures.InTempDir(dir =>
        {
            var facade = new RealEstateFacade(items);
            var reportPath = facade.ExportTextReport(Path.Combine(dir, "приёмка.txt"));
            var text = File.ReadAllText(reportPath);
            Assert.Contains("Всего объектов", text);
            Assert.Contains("ПО КАТЕГОРИЯМ", text);
            Assert.Contains("ПО СТАТУСАМ", text);
            Assert.Contains("ОБЪЕКТЫ", text);
        });
    }

    [Fact(DisplayName = "FT-A2: Приёмочный: пользовательский путь «открыл портфель → подобрал варианты → выгрузил подборку» выполняется целиком")]
    public void Acceptance_UserJourney_SaveFindExport()
    {
        Fixtures.InTempDir(dir =>
        {
            // Пользователь открывает сохранённый портфель
            var path = Path.Combine(dir, "portfolio.json");
            JsonStore.Save(path, SeedData.GenerateObjects());
            var facade = new RealEstateFacade(JsonStore.Load(path));
            Assert.Equal(120, facade.Count);

            // Подбирает варианты: опубликованные, не дороже средней цены портфеля
            var stats = facade.Summary();
            var budget = stats.TotalPrice / stats.Total;
            var found = facade.Search(new SearchQuery { MaxPrice = budget, Status = ObjectStatus.Published });
            Assert.NotEmpty(found);
            Assert.All(found, o => Assert.True(o.Price <= budget && o.Status == ObjectStatus.Published));

            // Выгружает подборку: отчёт + JSON, файлы непустые и согласованы
            var finder = new RealEstateFacade(found);
            var reportPath = finder.ExportTextReport(Path.Combine(dir, "подборка.txt"), "ПОДБОРКА ДЛЯ КЛИЕНТА");
            var jsonPath = finder.ExportJson(Path.Combine(dir, "подборка.json"));
            Assert.True(new FileInfo(reportPath).Length > 0);
            Assert.True(new FileInfo(jsonPath).Length > 0);
            Assert.Contains("ПОДБОРКА ДЛЯ КЛИЕНТА", File.ReadAllText(reportPath));
            Fixtures.AssertObjectsEqual(found, JsonStore.Load(jsonPath));
        });
    }

    // ---------------------------------------------------------------------
    //  РЕГРЕССИОННОЕ ТЕСТИРОВАНИЕ
    // ---------------------------------------------------------------------

    [Fact(DisplayName = "FT-R1: Регрессионный: формат JSON стабилен — enum строкой, повторные циклы Save/Load не меняют ни байта")]
    public void Regression_JsonFormatStable_AcrossReloadCycles()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "format.json");      // Arrange
            var sample = new List<RealEstateObject>
            {
                Fixtures.MakeObject("Регресс-объект", categoryId: 2, settlementId: 5,
                    price: 1_234_567.89m, status: ObjectStatus.Published),
            };
            JsonStore.Save(path, sample);

            var text1 = File.ReadAllText(path);               // Act
            JsonStore.Save(Path.Combine(dir, "cycle1.json"), JsonStore.Load(path));
            var text2 = File.ReadAllText(Path.Combine(dir, "cycle1.json"));
            JsonStore.Save(Path.Combine(dir, "cycle2.json"), JsonStore.Load(Path.Combine(dir, "cycle1.json")));
            var text3 = File.ReadAllText(Path.Combine(dir, "cycle2.json"));

            Assert.Contains("\"Published\"", text1);          // Assert: человекочитаемый enum сохранён
            Assert.Equal(text1, text2);                       // формат не «плывёт» между версиями
            Assert.Equal(text2, text3);
        });
    }

    [Fact(DisplayName = "FT-R2: Регрессионный: контрольный набор (детерминизм генерации + commit/rollback) даёт результаты, идентичные базовым")]
    public void Regression_ControlSuite_MatchesBaseline()
    {
        Fixtures.InTempDir(dir =>
        {
            // Базовый прогон («до изменений»)
            var baseline = SeedData.GenerateObjects();
            var baselinePath = Path.Combine(dir, "baseline.json");
            JsonStore.Save(baselinePath, baseline);

            // Повторный прогон («после изменений»: новая сборка, тот же seed 42)
            var rerun = SeedData.GenerateObjects();
            Fixtures.AssertObjectsEqual(baseline, rerun, compareIds: false); // Id вне детерминизма

            // Commit пишет ровно столько, сколько должен; Rollback файл не трогает
            var uowPath = Path.Combine(dir, "uow.json");
            JsonStore.Save(uowPath, baseline.Take(10).ToList());

            var uow1 = new JsonUnitOfWork(uowPath);
            uow1.RealEstates.Add(Fixtures.MakeObject("Контрольный объект"));
            uow1.Commit();
            Assert.Equal(11, JsonStore.Load(uowPath).Count);
            Assert.Equal(1, uow1.DiskWrites);

            var uow2 = new JsonUnitOfWork(uowPath);
            uow2.RealEstates.Add(Fixtures.MakeObject("Ещё объект"));
            uow2.Rollback();
            Assert.Equal(11, uow2.RealEstates.GetAll().Count);
            Assert.Equal(11, JsonStore.Load(uowPath).Count);  // транзакции: поведение прежнее
        });
    }
}
