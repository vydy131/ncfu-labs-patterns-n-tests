using System.IO;
using labs.Core;
using labs.Lab11_StrategyTemplate;
using Xunit.Abstractions;

namespace labs.Tests.TestLab04_NonFunctional;

/// <summary>
/// PF-08…PF-10: производительность стратегий Lab11 — сортировка каталога с подменой
/// алгоритма на лету, пересчёт цен каталога, генерация отчётов шаблонным методом —
/// на 120 и 10 000 объектах.
/// </summary>
[Collection(nameof(TestLab04SequentialCollection))]
public sealed class Performance_StrategyTests
{
    private readonly ITestOutputHelper _output;

    public Performance_StrategyTests(ITestOutputHelper output) => _output = output;

    [Theory(DisplayName = "PF-08: стратегии сортировки с подменой алгоритма — 120 и 10 000 объектов")]
    [InlineData(120, 100.0)]
    [InlineData(10_000, 500.0)]
    public void Strategy_Sort_Volumes(int count, double limitMs)
    {
        var data = SeedData.GenerateObjects(count);
        var sorter = new ListingSorter(new PriceSortStrategy());

        Perf.RunCase($"Сортировка + смена стратегии на лету: {count:N0} объектов", Perf.MeasureRuns, limitMs, () =>
        {
            var ascending = sorter.Sort(data);              // Strategy: цена по возрастанию
            sorter.SetStrategy(new AreaSortStrategy());     // подмена алгоритма — суть Strategy
            var descending = sorter.Sort(data);             // площадь по убыванию
            sorter.SetStrategy(new PriceSortStrategy());
            Perf.Sink = ascending.Count + descending.Count;
        }, _output);

        // Корректность: порядок по цене и по площади соблюдается после подмены стратегии.
        var cheapest = sorter.Sort(data)[0];
        var mostSpacious = new AreaSortStrategy().Apply(data).First();
        Assert.Equal(data.Min(o => o.Price), cheapest.Price);
        Assert.Equal(data.Max(o => o.Area), mostSpacious.Area);
        _output.WriteLine($"  проверка корректности: минимум цены {cheapest.Price:N0} ₽, максимум площади {mostSpacious.Area:N0} м²");
    }

    [Theory(DisplayName = "PF-09: стратегии ценообразования (пересчёт каталога) — 120 и 10 000 объектов")]
    [InlineData(120, 100.0)]
    [InlineData(10_000, 500.0)]
    public void Strategy_Pricing_Volumes(int count, double limitMs)
    {
        var data = SeedData.GenerateObjects(count);
        var calculator = new PriceCalculator(new MarketRateStrategy());

        Perf.RunCase($"Пересчёт цен двумя стратегиями: {count:N0} объектов", Perf.MeasureRuns, limitMs, () =>
        {
            var market = calculator.Recalculate(data);      // рыночная ставка
            calculator.SetStrategy(new FlashSaleStrategy(15m)); // «горящая» распродажа
            var sale = calculator.Recalculate(data);
            Perf.Sink = market.Count + sale.Count;
        }, _output);

        var quotes = calculator.Recalculate(data);
        Assert.Equal(count, quotes.Count);
        Assert.All(quotes, q => Assert.True(q.FinalPrice > 0, "цена после пересчёта должна оставаться положительной"));
    }

    [Fact(DisplayName = "PF-10: генерация отчётов шаблонным методом на 10 000 объектах")]
    public void Template_Report_LoadVolume()
    {
        var data = SeedData.GenerateObjects(PerfData.LoadCount);
        var catalog = new CatalogReportTemplate(new PricePerSquareMeterSortStrategy(), top: 10);
        var summary = new CategorySummaryReportTemplate();

        Perf.RunCase("Отчёт-каталог (Template Method): 10 000 объектов", Perf.MeasureRuns, 2_000,
            () => GenerateQuietly(catalog, data), _output);
        Perf.RunCase("Отчёт-сводка по категориям (Template Method): 10 000 объектов", Perf.MeasureRuns, 2_000,
            () => GenerateQuietly(summary, data), _output);
    }

    /// <summary>Генерация отчёта с перенаправлением Console.Out — вывод не замусоривает протокол.</summary>
    private static void GenerateQuietly(ReportTemplate template, List<RealEstateObject> data)
    {
        var original = Console.Out;
        using var silence = new StringWriter();
        Console.SetOut(silence);
        try
        {
            template.Generate(data);
        }
        finally
        {
            Console.SetOut(original);
        }
    }
}
