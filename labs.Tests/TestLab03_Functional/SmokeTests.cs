using labs.Core;
using labs.Lab05_FacadeFlyweight;
using labs.Lab14_RepositoryUoW;

namespace labs.Tests.TestLab03_Functional;

/// <summary>
/// SMOKE-тестирование: быстрый набор критических проверок после сборки.
/// Если хотя бы один дымовой тест падает — сборку имеет смысл не принимать:
/// сломана одна из критических функций (генерация данных, хранение, фасад,
/// транзакции, запуск демонстраций). Каждый тест выполняется за миллисекунды
/// и проверяет только «happy path» критической функции.
/// </summary>
public class SmokeTests
{
    [Fact(DisplayName = "FT-SM1: Smoke: ядро — генерация 120 объектов и JSON round-trip работают")]
    public void Smoke_Core_GenerateAndStore()
    {
        Fixtures.InTempDir(dir =>
        {
            var items = SeedData.GenerateObjects();           // критическая функция №1: генерация
            Assert.Equal(120, items.Count);

            var path = Path.Combine(dir, "smoke.json");       // критическая функция №2: хранение
            JsonStore.Save(path, items);
            Fixtures.AssertObjectsEqual(items, JsonStore.Load(path));
        });
    }

    [Fact(DisplayName = "FT-SM2: Smoke: фасад — добавление, поиск и экспорт JSON работают")]
    public void Smoke_Facade_AddSearchExport()
    {
        Fixtures.InTempDir(dir =>
        {
            var facade = new RealEstateFacade();

            var obj = facade.Add(new ListingSpec("Smoke объект", 1, 1, "ул. Smoke, д. 1", 55, 4_500_000m, 2));
            Assert.NotNull(facade.Find(obj.Id));
            Assert.Single(facade.Search(new SearchQuery { CategoryId = 1 }));

            var exported = facade.ExportJson(Path.Combine(dir, "smoke.json"));
            Assert.True(File.Exists(exported));
            Assert.Single(JsonStore.Load(exported));
        });
    }

    [Fact(DisplayName = "FT-SM3: Smoke: UnitOfWork — фиксация одной операции записи на диск")]
    public void Smoke_UnitOfWork_Commit()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "smoke.json");

            var uow = new JsonUnitOfWork(path);
            uow.RealEstates.Add(Fixtures.MakeObject());
            uow.Commit();

            Assert.Equal(1, uow.DiskWrites);
            Assert.Single(JsonStore.Load(path));
        });
    }

    [Fact(DisplayName = "FT-SM4: Smoke: демонстрации Lab05Demo.Run и Lab14Demo.Run выполняются без исключений и что-то печатают")]
    public void Smoke_Demos_RunWithoutExceptions()
    {
        var originalOut = Console.Out;
        try
        {
            using var buffer = new StringWriter();
            Console.SetOut(buffer);                           // Arrange: перехват вывода

            var exception = Record.Exception(() =>            // Act
            {
                Lab05Demo.Run();
                Lab14Demo.Run();
            });

            Console.SetOut(originalOut);
            Assert.Null(exception);                           // Assert
            Assert.NotEmpty(buffer.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }
}
