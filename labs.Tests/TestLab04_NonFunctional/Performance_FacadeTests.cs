using System.Diagnostics;
using labs.Core;
using labs.Lab05_FacadeFlyweight;
using Xunit.Abstractions;

namespace labs.Tests.TestLab04_NonFunctional;

/// <summary>
/// PF-01…PF-05: производительность фасада Lab05 (единая точка CRUD + поиск + агрегация +
/// экспорт) на рабочей (120 объектов) и нагрузочной (10 000 объектов) выборках.
/// Замер — Stopwatch, лучший из N прогонов после прогрева JIT, мягкие пороги.
/// </summary>
[Collection(nameof(TestLab04SequentialCollection))]
public sealed class Performance_FacadeTests
{
    private readonly ITestOutputHelper _output;

    public Performance_FacadeTests(ITestOutputHelper output) => _output = output;

    [Fact(DisplayName = "PF-01: генерация данных SeedData — 120 и 10 000 объектов")]
    public void SeedData_Generation_BaselineAndLoad()
    {
        Perf.RunCase("Генерация SeedData: 120 объектов", 3, 200,
            () => Perf.Sink = SeedData.GenerateObjects(PerfData.BaselineCount), _output);
        Perf.RunCase("Генерация SeedData: 10 000 объектов", 3, 1_000,
            () => Perf.Sink = SeedData.GenerateObjects(PerfData.LoadCount), _output);
    }

    [Theory(DisplayName = "PF-02: поиск/фильтрация фасада — 120 и 10 000 объектов")]
    [InlineData(120, 100.0)]
    [InlineData(10_000, 500.0)]
    public void Facade_Search_Volumes(int count, double limitMs)
    {
        var facade = new RealEstateFacade(SeedData.GenerateObjects(count));
        var query = PerfData.ComplexFacadeQuery();

        Perf.RunCase($"Поиск/фильтрация фасада: {count:N0} объектов", Perf.MeasureRuns, limitMs,
            () => Perf.Sink = facade.Search(query), _output);

        // Корректность на детерминированных данных (seed 42): запрос даёт непустую,
        // но суженную выборку — фильтры реально работают, а не возвращают всё подряд.
        var found = facade.Search(query);
        Assert.True(found.Count > 0, "сложный запрос на детерминированных данных должен давать непустую выборку");
        Assert.True(found.Count < facade.Count, "фильтры должны сужать выборку");
        _output.WriteLine($"  проверка корректности: запрос «{query}» → {found.Count} из {facade.Count:N0} объектов");
    }

    [Theory(DisplayName = "PF-03: агрегация Summary — 120 и 10 000 объектов")]
    [InlineData(120, 100.0)]
    [InlineData(10_000, 500.0)]
    public void Facade_Summary_Volumes(int count, double limitMs)
    {
        var facade = new RealEstateFacade(SeedData.GenerateObjects(count));

        Perf.RunCase($"Агрегация Summary (группировки + суммы): {count:N0} объектов", Perf.MeasureRuns, limitMs,
            () => Perf.Sink = facade.Summary(), _output);

        var stats = facade.Summary();
        Assert.Equal(count, stats.Total);
        Assert.Equal(facade.Search(SearchQuery.All).Sum(o => o.Price), stats.TotalPrice);
        Assert.NotEmpty(stats.ByCategory);
        Assert.NotEmpty(stats.ByStatus);
    }

    [Fact(DisplayName = "PF-04: CRUD-пропускная способность фасада (Add ×2 000, UpdatePrice ×2 120)")]
    public void Facade_Crud_Throughput()
    {
        var facade = new RealEstateFacade(SeedData.GenerateObjects(PerfData.BaselineCount));

        Perf.RunCase("CRUD: Add через фасад ×2 000 объявлений", 3, 2_000, () =>
        {
            // Каждый прогон — на чистом фасаде: измеряем именно 2 000 добавлений,
            // а не накопленный эффект предыдущих прогонов.
            var fresh = new RealEstateFacade(SeedData.GenerateObjects(PerfData.BaselineCount));
            for (var i = 0; i < 2_000; i++)
                fresh.Add(new ListingSpec(
                    $"Тест-объект №{i}", CategoryId: 1, SettlementId: 1,
                    "ул. Нагрузочная, д. 1", Area: 50, Price: 5_000_000m + i, Rooms: 2));
            Perf.Sink = fresh.Count;
        }, _output);

        // Наполняем основной фасад (вне замера): 120 из SeedData + 2 000 добавленных.
        for (var i = 0; i < 2_000; i++)
            facade.Add(new ListingSpec(
                $"Тест-объект №{i}", CategoryId: 1, SettlementId: 1,
                "ул. Нагрузочная, д. 1", Area: 50, Price: 5_000_000m + i, Rooms: 2));

        var ids = facade.Search(SearchQuery.All).Select(o => o.Id).ToArray();
        Perf.RunCase($"CRUD: UpdatePrice ×{ids.Length:N0} операций", 3, 1_000, () =>
        {
            foreach (var id in ids)
                facade.UpdatePrice(id, 9_999_999m);
        }, _output);

        Assert.All(facade.Search(SearchQuery.All), o => Assert.Equal(9_999_999m, o.Price));
    }

    [Fact(DisplayName = "PF-05: экспорт портфеля 10 000 объектов в JSON")]
    public void Facade_ExportJson_LoadVolume()
    {
        var facade = new RealEstateFacade(SeedData.GenerateObjects(PerfData.LoadCount));
        var dir = Path.Combine(Path.GetTempPath(), "lab04-perf", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "portfolio.json");
            Perf.RunCase("Экспорт JSON: 10 000 объектов (I/O + сериализация)", 3, 5_000,
                () => facade.ExportJson(path), _output);

            Assert.True(File.Exists(path), "файл экспорта должен быть создан");
            Assert.True(new FileInfo(path).Length > 100_000, "JSON на 10 000 объектов должен весить сотни КБ");
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
