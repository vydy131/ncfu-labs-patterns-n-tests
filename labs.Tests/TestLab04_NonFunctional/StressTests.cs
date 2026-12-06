using System.Diagnostics;
using labs.Core;
using labs.Lab05_FacadeFlyweight;
using labs.Lab08_ChainOfResponsibility;
using labs.Lab11_StrategyTemplate;
using labs.Lab15_Concurrency;
using Xunit.Abstractions;

namespace labs.Tests.TestLab04_NonFunctional;

/// <summary>
/// ST-01…ST-06: стресс-тестирование — определение пределов работоспособности:
/// рампа объёмов (50k → 400k), тяжёлые операции на 200 000 объектах, граничные
/// данные (0 и 1 объект, decimal.MaxValue), минимальный и увеличенный конвейер,
/// длительная повторяющаяся нагрузка.
/// </summary>
[Collection(nameof(TestLab04SequentialCollection))]
public sealed class StressTests
{
    private readonly ITestOutputHelper _output;

    public StressTests(ITestOutputHelper output) => _output = output;

    [Theory(DisplayName = "ST-01: стресс-рампа объёмов — поиск и агрегация на 50k/100k/200k/400k")]
    [InlineData(50_000, 1_500.0)]
    [InlineData(100_000, 2_000.0)]
    [InlineData(200_000, 3_000.0)]
    [InlineData(400_000, 5_000.0)]
    public void Stress_Facade_VolumeRamp(int count, double limitMs)
    {
        var generation = Stopwatch.StartNew();
        var facade = new RealEstateFacade(SeedData.GenerateObjects(count));
        generation.Stop();

        var query = PerfData.ComplexFacadeQuery();
        Perf.RunCase($"СТРЕСС поиск/фильтрация: {count:N0} объектов", 3, limitMs,
            () => Perf.Sink = facade.Search(query), _output);
        Perf.RunCase($"СТРЕСС агрегация Summary: {count:N0} объектов", 3, limitMs,
            () => Perf.Sink = facade.Summary(), _output);

        _output.WriteLine($"  подготовка (генерация + загрузка фасада {count:N0} объектов): {generation.Elapsed.TotalMilliseconds:F0} мс");
        Assert.Equal(count, facade.Count);
    }

    [Fact(DisplayName = "ST-02: стресс — цепочка Lab08 и стратегии Lab11 на 200 000 объектах")]
    public void Stress_ChainAndStrategies_200k()
    {
        var data = SeedData.GenerateObjects(200_000);
        var chain = SearchPipeline.BuildDefault();
        var request = PerfData.ComplexChainRequest();
        var sorter = new ListingSorter(new PriceSortStrategy());
        var calculator = new PriceCalculator(new MarketRateStrategy());

        Perf.RunCase("СТРЕСС цепочка ответственности: 200 000 объектов", 3, 5_000,
            () => Perf.Sink = SearchPipeline.Execute(chain, request, data), _output);
        Perf.RunCase("СТРЕСС сортировка стратегии: 200 000 объектов", 3, 8_000,
            () => Perf.Sink = sorter.Sort(data), _output);
        Perf.RunCase("СТРЕСС пересчёт цен стратегии: 200 000 объектов", 3, 8_000,
            () => Perf.Sink = calculator.Recalculate(data), _output);

        var context = SearchPipeline.Execute(chain, request, data);
        Assert.Equal(200_000, context.Total);
        Assert.True(context.Candidates.Count > 0);
        Assert.Equal(200_000, calculator.Recalculate(data).Count);
    }

    [Fact(DisplayName = "ST-03: граничные данные — 0 и 1 объект, decimal.MaxValue в фильтрах")]
    public void Stress_Boundary_MinimalData()
    {
        // --- 0 объектов: пустой портфель — операции не должны падать. ---
        var empty = new RealEstateFacade(SeedData.GenerateObjects(0));
        Assert.Empty(empty.Search(SearchQuery.All));
        var emptyStats = empty.Summary();
        Assert.Equal(0, emptyStats.Total);
        Assert.Equal(0m, emptyStats.TotalPrice);
        Assert.Empty(emptyStats.ByCategory);
        Assert.Empty(emptyStats.ByStatus);

        // --- 1 объект: минимальная содержательная нагрузка. ---
        var single = new RealEstateFacade(SeedData.GenerateObjects(1));
        Assert.Single(single.Search(SearchQuery.All));
        Assert.Equal(1, single.Summary().Total);

        // --- Цепочка на минимальных объёмах. ---
        var chain = SearchPipeline.BuildDefault();
        var ctxEmpty = SearchPipeline.Execute(chain, new SearchRequest { MinPrice = 0m }, SeedData.GenerateObjects(0));
        Assert.Equal(0, ctxEmpty.Total);
        Assert.False(ctxEmpty.Rejected);

        var ctxSingle = SearchPipeline.Execute(chain, new SearchRequest { MinRooms = 0 }, SeedData.GenerateObjects(1));
        Assert.Equal(1, ctxSingle.Total);
        Assert.False(ctxSingle.Rejected);

        // --- Экстремальные значения фильтров: decimal.MaxValue, double.MaxValue. ---
        var facade = new RealEstateFacade(SeedData.GenerateObjects(PerfData.BaselineCount));
        var hugePrice = new SearchQuery { MinPrice = decimal.MaxValue, MaxPrice = decimal.MaxValue };
        Assert.Empty(facade.Search(hugePrice)); // цены не дотягивают до MaxValue — пусто, без исключений

        var fullRange = new SearchQuery { MinPrice = 0m, MaxPrice = decimal.MaxValue };
        Assert.Equal(facade.Count, facade.Search(fullRange).Count); // весь диапазон — все объекты

        var chainHuge = SearchPipeline.Execute(chain,
            new SearchRequest { MinPrice = decimal.MaxValue, MaxPrice = decimal.MaxValue, MinArea = 0, MaxArea = double.MaxValue },
            facade.Search(SearchQuery.All));
        Assert.False(chainHuge.Rejected);   // min ≤ max — запрос корректен
        Assert.Empty(chainHuge.Candidates); // но ни одна цена не проходит

        var badRange = SearchPipeline.Execute(chain, new SearchRequest { MinPrice = 10m, MaxPrice = 5m }, facade.Search(SearchQuery.All));
        Assert.True(badRange.Rejected, "MinPrice > MaxPrice должно отклоняться валидацией цепочки");

        Perf.RunCase("ГРАНИЦА: нулевой/единичный объём + decimal.MaxValue", 3, 2_000, () =>
        {
            Perf.Sink = empty.Summary().Total + single.Summary().Total + facade.Search(hugePrice).Count;
        }, _output);
    }

    [Fact(DisplayName = "ST-04: минимальный конвейер (1+1 строка, буфер = 1) не зависает и не теряет строки")]
    public async Task Stress_Pipeline_MinimalSource()
    {
        var pipeline = new ImportPipeline(new PipelineConfig
        {
            Name = "минимальный импорт",
            ParserWorkers = 1,
            RecalcWorkers = 1,
            BufferCapacity = 1, // минимальная ёмкость — предельный backpressure
        });

        var minimal = await pipeline.Run(new CsvImportSource(files: 1, rowsPerFile: 1, badRowsPerFile: 1));
        Assert.Equal(2, minimal.LinesRead);
        Assert.Equal(1, minimal.LinesParsed);
        Assert.Equal(1, minimal.LinesRejected);
        Assert.Equal(1, minimal.ObjectsRecalculated);
        Assert.False(minimal.Cancelled);

        // Нулевой каталог: единственная строка источника — битая, ни одной записи на пересчёт.
        var emptyCatalog = await pipeline.Run(new CsvImportSource(files: 1, rowsPerFile: 0, badRowsPerFile: 1));
        Assert.Equal(1, emptyCatalog.LinesRead);
        Assert.Equal(0, emptyCatalog.LinesParsed);
        Assert.Equal(1, emptyCatalog.LinesRejected);
        Assert.Equal(0, emptyCatalog.ObjectsRecalculated);
    }

    [Fact(DisplayName = "ST-05: длительная нагрузка — 20 повторов «поиск + агрегация» на 10 000 объектах")]
    public void Stress_SustainedLoad_TwentyIterations()
    {
        var facade = new RealEstateFacade(SeedData.GenerateObjects(PerfData.LoadCount));
        var query = PerfData.ComplexFacadeQuery();

        var total = Stopwatch.StartNew();
        var iterations = new TimeSpan[20];
        for (var i = 0; i < iterations.Length; i++)
        {
            var sw = Stopwatch.StartNew();
            var found = facade.Search(query);
            var stats = facade.Summary();
            sw.Stop();
            iterations[i] = sw.Elapsed;
            Assert.True(found.Count > 0);
            Assert.Equal(PerfData.LoadCount, stats.Total);
        }
        total.Stop();

        var worst = iterations.Max();
        var average = iterations.Average(t => t.TotalMilliseconds);
        var all = string.Join(" | ", iterations.Select(t => $"{t.TotalMilliseconds:F1}"));
        _output.WriteLine($"20 итераций на {PerfData.LoadCount:N0} объектах: [{all}] мс");
        _output.WriteLine($"средняя {average:F2} мс, худшая {worst.TotalMilliseconds:F2} мс, суммарно {total.Elapsed.TotalMilliseconds:F0} мс");

        PerfProtocol.Add("Длительная нагрузка: 20×(поиск+агрегация) на 10 000 (худшая)", worst.TotalMilliseconds, 500);
        Assert.True(worst.TotalMilliseconds <= 500,
            $"худшая итерация {worst.TotalMilliseconds:F2} мс превысила мягкий лимит 500 мс");
        Assert.True(total.Elapsed.TotalMilliseconds <= 10_000,
            "20 итераций поиска и агрегации не должны занимать дольше 10 с");
    }

    [Fact(DisplayName = "ST-06: стресс конвейера — увеличенный поток 10×500 строк (5 050)")]
    public async Task Stress_Pipeline_EnlargedStream()
    {
        var pipeline = new ImportPipeline(new PipelineConfig
        {
            Name = "стресс-импорт",
            ParserWorkers = 3,
            RecalcWorkers = 4,
            BufferCapacity = 256,
        });

        var wall = Stopwatch.StartNew();
        var report = await pipeline.Run(new CsvImportSource(files: 10, rowsPerFile: 500, badRowsPerFile: 5));
        wall.Stop();

        var throughput = report.LinesRead / wall.Elapsed.TotalSeconds;
        _output.WriteLine(
            $"конвейер «{report.Pipeline}»: строк {report.LinesRead} (разобрано {report.LinesParsed}, " +
            $"отклонено {report.LinesRejected}), пересчитано {report.ObjectsRecalculated}, " +
            $"потоков пула {report.ThreadsUsed}, wall-clock {wall.Elapsed.TotalMilliseconds:F0} мс, " +
            $"пропускная способность {throughput:F0} строк/с");

        Assert.Equal(5_050, report.LinesRead);
        Assert.Equal(5_000, report.LinesParsed);
        Assert.Equal(50, report.LinesRejected);
        Assert.Equal(5_000, report.ObjectsRecalculated);
        Assert.False(report.Cancelled);

        PerfProtocol.Add("СТРЕСС конвейер: 5 050 строк (wall-clock)", wall.Elapsed.TotalMilliseconds, 60_000);
        Assert.True(wall.Elapsed.TotalMilliseconds <= 60_000,
            $"стресс-конвейер на 5 050 строк занял {wall.Elapsed.TotalMilliseconds:F0} мс — мягкий лимит 60 000 мс превышен");
    }
}
