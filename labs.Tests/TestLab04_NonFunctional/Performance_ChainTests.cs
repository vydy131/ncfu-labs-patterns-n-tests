using System.Diagnostics;
using labs.Core;
using labs.Lab08_ChainOfResponsibility;
using Xunit.Abstractions;

namespace labs.Tests.TestLab04_NonFunctional;

/// <summary>
/// PF-06…PF-07: производительность и стабильность поисковой цепочки Lab08
/// (валидация → фильтр цены → фильтр площади → фильтр статуса) на 120 и 10 000
/// объектах: полное прохождение запроса по всем звеньям под нагрузкой.
/// </summary>
[Collection(nameof(TestLab04SequentialCollection))]
public sealed class Performance_ChainTests
{
    private readonly ITestOutputHelper _output;

    public Performance_ChainTests(ITestOutputHelper output) => _output = output;

    [Theory(DisplayName = "PF-06: прогон запроса по цепочке — 120 и 10 000 объектов")]
    [InlineData(120, 100.0)]
    [InlineData(10_000, 500.0)]
    public void Chain_Execute_Volumes(int count, double limitMs)
    {
        var data = SeedData.GenerateObjects(count);
        var chain = SearchPipeline.BuildDefault();
        var request = PerfData.ComplexChainRequest();

        Perf.RunCase($"Цепочка ответственности: прогон по {count:N0} объектам", Perf.MeasureRuns, limitMs,
            () => Perf.Sink = SearchPipeline.Execute(chain, request, data), _output);

        // Корректность: запрос прошёл все 4 звена, выборка сужена, журнал полный.
        var context = SearchPipeline.Execute(chain, request, data);
        Assert.False(context.Rejected);
        Assert.Equal(count, context.Total);
        Assert.Equal(4, context.Log.Count);
        Assert.True(context.Candidates.Count > 0, "фильтры не должны опустошать детерминированную выборку");
        Assert.True(context.Candidates.Count < count, "фильтры должны сужать выборку");
        _output.WriteLine($"  проверка корректности: кандидатов {context.Candidates.Count} из {context.Total:N0}, записей журнала {context.Log.Count}");
    }

    [Fact(DisplayName = "PF-07: стабильность под нагрузкой — 10 повторных прогонов цепочки на 10 000")]
    public void Chain_Stability_TenRuns()
    {
        var data = SeedData.GenerateObjects(PerfData.LoadCount);
        var chain = SearchPipeline.BuildDefault();
        var request = PerfData.ComplexChainRequest();

        for (var i = 0; i < Perf.WarmupRuns; i++)
            SearchPipeline.Execute(chain, request, data);

        var times = new TimeSpan[10];
        for (var i = 0; i < times.Length; i++)
        {
            var sw = Stopwatch.StartNew();
            var context = SearchPipeline.Execute(chain, request, data);
            sw.Stop();
            times[i] = sw.Elapsed;
            Assert.True(context.Candidates.Count > 0);
        }

        var best = times.Min();
        var worst = times.Max();
        var spread = worst.TotalMilliseconds / Math.Max(best.TotalMilliseconds, 0.01);
        var all = string.Join(" | ", times.Select(t => $"{t.TotalMilliseconds:F2}"));
        _output.WriteLine($"10 прогонов на {PerfData.LoadCount:N0} объектах: [{all}] мс");
        _output.WriteLine($"лучший {best.TotalMilliseconds:F2} мс, худший {worst.TotalMilliseconds:F2} мс, разброс ×{spread:F1}");

        PerfProtocol.Add("Стабильность: 10 прогонов цепочки на 10 000 (худший)", worst.TotalMilliseconds, 500);
        Assert.True(worst.TotalMilliseconds <= 500,
            $"худший из 10 прогонов {worst.TotalMilliseconds:F2} мс превысил мягкий лимит 500 мс");
    }
}
