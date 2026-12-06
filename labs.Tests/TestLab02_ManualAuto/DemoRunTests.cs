namespace labs.Tests.TestLab02_ManualAuto;

using labs.Lab01_BuilderSingleton;
using labs.Lab02_Factories;
using labs.Lab03_AdapterBridge;
using labs.Lab04_CompositeDecorator;
using labs.Lab05_FacadeFlyweight;
using labs.Lab06_Proxy;
using labs.Lab07_CommandIterator;
using labs.Lab08_ChainOfResponsibility;
using labs.Lab09_MediatorMemento;
using labs.Lab10_ObserverState;
using labs.Lab11_StrategyTemplate;
using labs.Lab12_MVC;
using labs.Lab13_CQRS;
using labs.Lab14_RepositoryUoW;
using labs.Lab15_Concurrency;

/// <summary>
/// Автоматизированные аналоги ручных сценариев MC-06…MC-08 чек-листа:
/// меню вызывает LabXXDemo.Run(), поэтому те же демонстрации прогоняются
/// в тестах с перенаправлением Console.Out (UI-меню остаётся ручным).
/// </summary>
public sealed class DemoRunTests
{
    /// <summary>Запускает демонстрацию с перехватом стандартного вывода.</summary>
    private static string Capture(Action run)
    {
        var original = Console.Out;
        var buffer = new StringWriter();
        Console.SetOut(buffer);
        try
        {
            run();
        }
        finally
        {
            Console.SetOut(original);
        }

        return buffer.ToString();
    }

    [Fact(DisplayName = "MC-07 (авто): Lab05Demo.Run печатает разделы Flyweight и Facade")]
    public void Lab05Demo_Run_PrintsFlyweightAndFacadeSections()
    {
        var output = Capture(Lab05Demo.Run);

        Assert.NotEmpty(output);
        Assert.Contains("FLYWEIGHT", output);
        Assert.Contains("FACADE", output);
        Assert.Contains("Summary()", output);
        Assert.Contains("ExportJson", output);
        Assert.DoesNotContain("Ошибка:", output);
    }

    [Fact(DisplayName = "MC-08 (авто): Lab07Demo.Run печатает разделы Command/Iterator и журнал EXEC/UNDO/REDO")]
    public void Lab07Demo_Run_PrintsCommandAndIteratorSections()
    {
        var output = Capture(Lab07Demo.Run);

        Assert.NotEmpty(output);
        Assert.Contains("COMMAND", output);
        Assert.Contains("ITERATOR", output);
        Assert.Contains("EXEC", output);
        Assert.Contains("UNDO", output);
        Assert.Contains("REDO", output);
        Assert.DoesNotContain("Ошибка:", output);
    }

    [Fact(DisplayName = "MC-06 (авто): все 15 демонстраций выполняются без исключений (smoke)")]
    public void AllFifteenDemos_RunWithoutThrowing()
    {
        var demos = new (string Title, Action Run)[]
        {
            ("Лаба 01", Lab01Demo.Run), ("Лаба 02", Lab02Demo.Run), ("Лаба 03", Lab03Demo.Run),
            ("Лаба 04", Lab04Demo.Run), ("Лаба 05", Lab05Demo.Run), ("Лаба 06", Lab06Demo.Run),
            ("Лаба 07", Lab07Demo.Run), ("Лаба 08", Lab08Demo.Run), ("Лаба 09", Lab09Demo.Run),
            ("Лаба 10", Lab10Demo.Run), ("Лаба 11", Lab11Demo.Run), ("Лаба 12", Lab12Demo.Run),
            ("Лаба 13", Lab13Demo.Run), ("Лаба 14", Lab14Demo.Run), ("Лаба 15", Lab15Demo.Run),
        };

        var failures = new List<string>();
        foreach (var (title, run) in demos)
        {
            string output;
            try
            {
                output = Capture(run);
            }
            catch (Exception ex)
            {
                failures.Add($"{title}: исключение {ex.GetType().Name}: {ex.Message}");
                continue;
            }

            if (output.Trim().Length < 100)
                failures.Add($"{title}: вывод подозрительно короткий ({output.Length} символов)");
        }

        Assert.True(failures.Count == 0,
            "Демонстрации завершились с проблемами:\n" + string.Join("\n", failures));
    }
}
