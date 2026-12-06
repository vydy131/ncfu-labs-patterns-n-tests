using labs.Core;

namespace labs.Tests.TestLab03_Functional;

/// <summary>
/// Общие фабрики тестовых данных и помощники функционального тестирования (Лаба 03).
/// Данные детерминированы; файлы пишутся в уникальные временные каталоги.
/// </summary>
internal static class Fixtures
{
    /// <summary>Создаёт полностью заполненный объект недвижимости с уникальным Id.</summary>
    public static RealEstateObject MakeObject(
        string title = "Тестовый объект",
        int categoryId = 1,
        int settlementId = 1,
        string address = "ул. Тестовая, д. 1",
        double area = 50,
        decimal price = 5_000_000m,
        int rooms = 2,
        ObjectStatus status = ObjectStatus.Draft) => new()
    {
        Title = title,
        Category = new Category(categoryId, $"Категория {categoryId}"),
        Settlement = new Settlement(settlementId, $"Посёлок {settlementId}", "Тестовый регион", 100_000),
        Address = address,
        Area = area,
        Price = price,
        Rooms = rooms,
        Status = status,
    };

    /// <summary>Копия объекта с заменой отдельных полей — для Update-сценариев репозитория.</summary>
    public static RealEstateObject Copy(
        RealEstateObject o,
        decimal? price = null,
        ObjectStatus? status = null) => new()
    {
        Id = o.Id,
        Title = o.Title,
        Category = o.Category,
        Settlement = o.Settlement,
        Address = o.Address,
        Area = o.Area,
        Price = price ?? o.Price,
        Rooms = o.Rooms,
        Status = status ?? o.Status,
    };

    /// <summary>Уникальный временный каталог для файлов теста.</summary>
    public static string NewTempDir() =>
        Path.Combine(Path.GetTempPath(), "labs_testlab03", Guid.NewGuid().ToString("N"));

    /// <summary>Выполняет тело теста в уникальном временном каталоге с очисткой после прогона.</summary>
    public static void InTempDir(Action<string> body)
    {
        var dir = NewTempDir();
        Directory.CreateDirectory(dir);
        try
        {
            body(dir);
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// Сравнивает один объект по всем доменным полям (значениями, не по ссылке).
    /// compareIds = false — для проверки детерминизма генерации: Id назначается
    /// Guid.NewGuid() и в детерминизм доменных данных не входит.
    /// </summary>
    public static void AssertObjectEqual(RealEstateObject expected, RealEstateObject actual, bool compareIds = true)
    {
        if (compareIds)
            Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.Title, actual.Title);
        Assert.Equal(expected.Category, actual.Category);     // record — сравнение по значению
        Assert.Equal(expected.Settlement, actual.Settlement);
        Assert.Equal(expected.Address, actual.Address);
        Assert.Equal(expected.Area, actual.Area);
        Assert.Equal(expected.Price, actual.Price);
        Assert.Equal(expected.Rooms, actual.Rooms);
        Assert.Equal(expected.Status, actual.Status);
    }

    /// <summary>Сравнивает две последовательности объектов: состав, порядок и все поля.</summary>
    public static void AssertObjectsEqual(
        IReadOnlyList<RealEstateObject> expected,
        IReadOnlyList<RealEstateObject> actual,
        bool compareIds = true)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var i = 0; i < expected.Count; i++)
            AssertObjectEqual(expected[i], actual[i], compareIds);
    }
}
