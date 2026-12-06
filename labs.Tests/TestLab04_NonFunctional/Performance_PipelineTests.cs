using System.Diagnostics;
using labs.Lab15_Concurrency;
using Xunit.Abstractions;

namespace labs.Tests.TestLab04_NonFunctional;

/// <summary>
/// PF-11: нагрузочное тестирование конвейера Lab15 (Producer/Consumer + пул потоков)
/// на увеличенном объёме: 5 «файлов» × 300 строк + 25 битых = 1 525 строк.
/// Проверяются: полнота обработки, параллелизм стадий, время и пропускная способность.
/// </summary>
[Collection(nameof(TestLab04SequentialCollection))]
public sealed class Performance_PipelineTests
{
    private readonly ITestOutputHelper _output;

    public Performance_PipelineTests(ITestOutputHelper output) => _output = output;

    [Fact(DisplayName = "PF-11: конвейер Lab15 на увеличенном объёме — 1 525 строк")]
    public async Task Pipeline_EnlargedVolume_CompletesWithinSoftLimit()
    {
        const int files = 5;
        const int rowsPerFile = 300;
        const int badRowsPerFile = 5;

        var source = new CsvImportSource(files, rowsPerFile, badRowsPerFile);
        var pipeline = new ImportPipeline(new PipelineConfig
        {
            Name = "нагрузочный импорт",
            ParserWorkers = 2,
            RecalcWorkers = 3,
            BufferCapacity = 128,
        });

        var wall = Stopwatch.StartNew();
        var report = await pipeline.Run(source);
        wall.Stop();

        var throughput = report.LinesRead / wall.Elapsed.TotalSeconds;
        _output.WriteLine(
            $"конвейер «{report.Pipeline}»: строк {report.LinesRead} (разобрано {report.LinesParsed}, " +
            $"отклонено {report.LinesRejected}), пересчитано {report.ObjectsRecalculated}, " +
            $"цен изменилось {report.PriceChanged}, потоков пула {report.ThreadsUsed}, " +
            $"время конвейера {report.Elapsed.TotalMilliseconds:F0} мс, wall-clock {wall.Elapsed.TotalMilliseconds:F0} мс, " +
            $"пропускная способность {throughput:F0} строк/с");

        // Полнота обработки: каждая строка либо разобрана, либо отклонена; каждая
        // разобранная запись дошла до пересчёта цен.
        Assert.Equal(files * (rowsPerFile + badRowsPerFile), report.LinesRead);
        Assert.Equal(files * rowsPerFile, report.LinesParsed);
        Assert.Equal(files * badRowsPerFile, report.LinesRejected);
        Assert.Equal(files * rowsPerFile, report.ObjectsRecalculated);
        Assert.False(report.Cancelled, "конвейер не должен отменяться без токена отмены");
        Assert.True(report.ThreadsUsed >= 3, $"конвейер должен задействовать несколько потоков пула, использовано {report.ThreadsUsed}");

        PerfProtocol.Add("Конвейер Lab15: 1 525 строк (wall-clock)", wall.Elapsed.TotalMilliseconds, 30_000);
        Assert.True(wall.Elapsed.TotalMilliseconds <= 30_000,
            $"конвейер на 1 525 строк занял {wall.Elapsed.TotalMilliseconds:F0} мс — мягкий лимит 30 000 мс превышен");
        Assert.True(throughput > 50,
            $"пропускная способность {throughput:F0} строк/с ниже разумного минимума 50 строк/с");
    }
}
