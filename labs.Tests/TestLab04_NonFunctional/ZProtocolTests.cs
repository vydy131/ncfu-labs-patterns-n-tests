using System.Text;

namespace labs.Tests.TestLab04_NonFunctional;

/// <summary>
/// PF-00: сводная таблица протокола замеров. Имя класса начинается с «Z», чтобы
/// xUnit (алфавитный порядок тестовых классов) исполнил его последним — после
/// всех остальных замеров, когда журнал PerfProtocol уже собран полностью.
/// </summary>
[Collection(nameof(TestLab04SequentialCollection))]
public sealed class ZProtocolTests
{
    [Fact(DisplayName = "PF-00: сводная таблица всех замеров (протокол лабораторной)")]
    public void Print_MeasurementProtocol()
    {
        var rows = PerfProtocol.Snapshot();
        Assert.True(rows.Count > 0, "журнал протокола пуст — ни один замер не был выполнен");

        var sb = new StringBuilder();
        sb.AppendLine();
        sb.AppendLine("╔══════════════════════════════════════════════════════════════════════════════════════╗");
        sb.AppendLine("║   ПРОТОКОЛ ЗАМЕРОВ ЛАБОРАТОРНОЙ 4 — лучшее время из N прогонов (Stopwatch)           ║");
        sb.AppendLine("╠══════════════════════════════════════════════════════════════════════════════════════╣");
        sb.AppendLine($"║ {"Операция",-64} | {"Лучшее, мс",12} | {"Лимит, мс",10}");
        sb.AppendLine("╠══════════════════════════════════════════════════════════════════════════════════════╣");
        foreach (var row in rows)
            sb.AppendLine($"║ {row}");
        sb.AppendLine("╚══════════════════════════════════════════════════════════════════════════════════════╝");
        Console.Out.Write(sb.ToString());
    }
}
