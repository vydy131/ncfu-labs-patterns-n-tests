using System.Collections.Concurrent;
using System.Diagnostics;
using labs.Core;
using labs.Lab05_FacadeFlyweight;
using labs.Lab08_ChainOfResponsibility;
using Xunit.Abstractions;

namespace labs.Tests.TestLab04_NonFunctional;

/// <summary>
/// Общая последовательная коллекция всех тестов Лабы 4: замеры времени не должны
/// исполняться параллельно друг с другом — нагрузка от соседнего теста искажает
/// чужие timings (сборка мусора, конкуренция за ядра).
/// </summary>
[CollectionDefinition("TestLab04-Sequential", DisableParallelization = true)]
public sealed class TestLab04SequentialCollection
{
}

/// <summary>
/// Журнал протокола замеров: каждая проверка добавляет строку «операция | лучшее время | лимит».
/// В конце прогона сводка печатается тестом PF-00 (класс ZProtocolTests — исполняется последним).
/// </summary>
internal static class PerfProtocol
{
    private static readonly ConcurrentQueue<string> Rows = new();

    public static void Add(string operation, double bestMs, double limitMs) =>
        Rows.Enqueue($"{operation,-64} | {bestMs,12:F3} | {limitMs,10:0}");

    public static IReadOnlyList<string> Snapshot() => Rows.ToList();
}

/// <summary>
/// Инструменты замера производительности: прогрев JIT перед измерением, повторные
/// прогоны Stopwatch с выбором лучшего времени (минимум шума от GC/планировщика),
/// мягкая проверка порога и sink-приёмник результата против «съедания» работы.
/// </summary>
internal static class Perf
{
    /// <summary>Приёмник результатов измерений — не даёт JIT избавиться от работы.</summary>
    public static object? Sink;

    /// <summary>Прогревочных прогонов перед измерением (компиляция JIT, прогрев кэшей).</summary>
    public const int WarmupRuns = 2;

    /// <summary>Число измеряемых прогонов по умолчанию.</summary>
    public const int MeasureRuns = 5;

    public static TimeSpan[] Measure(Action action, int iterations)
    {
        var times = new TimeSpan[iterations];
        for (var i = 0; i < iterations; i++)
        {
            var sw = Stopwatch.StartNew();
            action();
            sw.Stop();
            times[i] = sw.Elapsed;
        }
        return times;
    }

    /// <summary>
    /// Полный цикл: прогрев → N прогонов → журнал протокола → мягкая проверка лимита
    /// по лучшему времени. Пороги сознательно завышены в десятки раз относительно
    /// типичного времени — тесты проверяют «разумность», а не compete с железом.
    /// </summary>
    public static void RunCase(string label, int iterations, double limitMs, Action action, ITestOutputHelper output)
    {
        for (var i = 0; i < WarmupRuns; i++) action();

        var times = Measure(action, iterations);
        var best = times.Min();
        var all = string.Join(" | ", times.Select(t => $"{t.TotalMilliseconds:F2}"));

        output.WriteLine($"{label}: лучший {best.TotalMilliseconds:F3} мс из {iterations}; прогоны [{all}] мс; мягкий лимит {limitMs:0} мс");
        PerfProtocol.Add(label, best.TotalMilliseconds, limitMs);
        Assert.True(best.TotalMilliseconds <= limitMs,
            $"{label}: лучшее время {best.TotalMilliseconds:F3} мс превысило мягкий лимит {limitMs:0} мс");
    }
}

/// <summary>Стандартные объёмы данных и запросы для сценариев производительности.</summary>
internal static class PerfData
{
    /// <summary>Рабочая нагрузка проекта — стандартный каталог SeedData.</summary>
    public const int BaselineCount = 120;

    /// <summary>Нагрузочная выборка — «10 000 объявлений в портфеле».</summary>
    public const int LoadCount = 10_000;

    /// <summary>Сложный запрос фасада (Lab05): текст + диапазон цены + минимальная площадь.</summary>
    public static SearchQuery ComplexFacadeQuery() => new()
    {
        Text = "№",
        MinPrice = 1_000_000m,
        MaxPrice = 60_000_000m,
        MinArea = 30,
    };

    /// <summary>Сложный запрос цепочки (Lab08): цена + площадь + комнаты + статус.</summary>
    public static SearchRequest ComplexChainRequest() => new()
    {
        MinPrice = 1_000_000m,
        MaxPrice = 60_000_000m,
        MinArea = 30,
        MaxArea = 3_000,
        MinRooms = 1,
        Status = ObjectStatus.Published,
    };
}
