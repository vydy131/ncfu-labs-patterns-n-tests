using System.Diagnostics;

namespace labs.Lab15_Concurrency;

/// <summary>
/// Самодостаточная демонстрация лабораторной 15: конвейер Producer/Consumer
/// на BlockingCollection для массового импорта и пересчёта цен; стадии —
/// рабочие элементы пула потоков (Thread Pool), результат — Future
/// (Task&lt;ImportReport&gt;), прогресс — сообщения ImportProgress через
/// IProgress&lt;T&gt;. Метод Run синхронный и безопасен при вызове из
/// консольного меню: await не используется, ожидание — блокирующее.
/// </summary>
public static class Lab15Demo
{
    private static readonly string[] StageOrder = ["чтение", "разбор", "пересчёт"];

    private static readonly long CompletedAtStart = ThreadPool.CompletedWorkItemCount;

    public static void Run()
    {
        Console.WriteLine("╔════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 15: Producer/Consumer + Thread Pool (Future / Task)  ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        Console.WriteLine("  Конвейер:  Producer ─▶ [буфер строк] ─▶ парсеры ─▶ [буфер записей] ─▶ пересчёт цен");
        Console.WriteLine();

        ThreadPoolPart();
        SinglePipelinePart();
        ParallelPipelinesPart();
        CancellationPart();

        Console.WriteLine("Вывод: Producer/Consumer на BlockingCollection связывает стадии конвейера");
        Console.WriteLine("ограниченными буферами — медленный источник не затопляет потребителей, а");
        Console.WriteLine("«битые» строки отсеиваются параллельно с пересчётом. Thread Pool исполняет");
        Console.WriteLine("стадии без ручного создания потоков, Task<T> играет роль Future: Run() сразу");
        Console.WriteLine("возвращает «обещание» отчёта, прогресс приходит через IProgress<T>, а итог");
        Console.WriteLine("кладётся в Future через TaskCompletionSource; отмена — кооперативная,");
        Console.WriteLine("через CancellationToken, без зависших потребителей (CompleteAdding в finally).");
        Console.WriteLine(
            $"  За демонстрацию пул выполнил рабочих элементов: {ThreadPool.CompletedWorkItemCount - CompletedAtStart}.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 1. Thread Pool: исполнитель стадий, Future как «обещание»
    // ------------------------------------------------------------------
    private static void ThreadPoolPart()
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. THREAD POOL — пул потоков как исполнитель рабочих элементов");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();
        ThreadPool.GetMinThreads(out var minWorkers, out _);
        ThreadPool.GetMaxThreads(out var maxWorkers, out _);
        Console.WriteLine(
            $"  Пул потоков: минимум {minWorkers}, максимум {maxWorkers} рабочих потоков (растёт по нагрузке);");
        Console.WriteLine(
            $"  выполнено рабочих элементов с момента старта приложения: {ThreadPool.CompletedWorkItemCount}.");
        Console.WriteLine("  Каждая стадия конвейера — Task.Run(...): постановка работы в очередь пула;");
        Console.WriteLine("  Task<T> — это Future: «обещание» результата, значение которого появится позже.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. Конвейер импорта: Producer → парсеры → пересчёт + прогресс
    // ------------------------------------------------------------------
    private static void SinglePipelinePart()
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. PRODUCER/CONSUMER — массовый импорт и пересчёт цен в конвейере");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var source = new CsvImportSource(files: 2, rowsPerFile: 120); // 250 строк, 10 из них «битые»
        var pipeline = new ImportPipeline(new PipelineConfig
        {
            Name = "импорт-каталога",
            ParserWorkers = 2,
            RecalcWorkers = 3,
            BufferCapacity = 64,
        });
        var reporter = new ConsoleProgressReporter();

        var wall = Stopwatch.StartNew();
        var future = pipeline.Run(source, reporter); // Future выдан немедленно
        Console.WriteLine($"  Источник: {source.TotalLines} строк (2 «файла» по 120 объектов + «битые»).");
        Console.WriteLine(
            $"  Статус Future сразу после запуска: {future.Status} — результата ещё нет,");
        Console.WriteLine(
            "  но главный поток уже свободен: печатает прогресс, пока конвейер живёт в пуле потоков.");

        while (!future.IsCompleted)
        {
            Thread.Sleep(200); // «полезная работа» главного потока, пока Future не готов
            reporter.PrintSnapshot();
        }
        future.Wait(); // синхронное ожидание Future (Run вызывается из синхронного контекста)
        wall.Stop();

        PrintReport(future.Result, wall.Elapsed); // .Result — значение Future
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 3. Task.WhenAll: два независимых импорта параллельно
    // ------------------------------------------------------------------
    private static void ParallelPipelinesPart()
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 3. TASK.WHENALL — два импорта параллельно на одном пуле потоков");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var branchA = new ImportPipeline(new PipelineConfig { Name = "импорт: филиал А", ParserWorkers = 2, RecalcWorkers = 2 });
        var branchB = new ImportPipeline(new PipelineConfig { Name = "импорт: филиал Б", ParserWorkers = 2, RecalcWorkers = 2 });

        var wall = Stopwatch.StartNew();
        var both = Task.WhenAll( // комбинатор Future: одно ожидание на два результата
            branchA.Run(new CsvImportSource(2, 120)),
            branchB.Run(new CsvImportSource(2, 120)));
        both.Wait();
        wall.Stop();

        foreach (var report in both.Result)
            Console.WriteLine(
                $"  «{report.Pipeline}»: разобрано {report.LinesParsed}/{report.LinesRead}, " +
                $"пересчитано {report.ObjectsRecalculated} объектов за {report.Elapsed.TotalMilliseconds:F0} мс.");
        var sum = both.Result.Sum(r => r.Elapsed.TotalMilliseconds);
        Console.WriteLine(
            $"  Сумма «чистых» времён конвейеров: {sum:F0} мс; реальное время (шли параллельно): {wall.Elapsed.TotalMilliseconds:F0} мс.");
        Console.WriteLine("  → конвейеры делили один пул потоков и выполнялись одновременно.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 4. Отмена: CancellationToken останавливает конвейер без зависаний
    // ------------------------------------------------------------------
    private static void CancellationPart()
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 4. ОТМЕНА — кооперативная остановка конвейера по токену");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var pipeline = new ImportPipeline(new PipelineConfig { Name = "импорт-с-отменой", ParserWorkers = 1, RecalcWorkers = 1 });
        var expected = new CsvImportSource(3, 120).TotalLines;
        using var cts = new CancellationTokenSource();
        var future = pipeline.Run(new CsvImportSource(3, 120), null, cts.Token);
        cts.CancelAfter(250); // «оператор» прерывает массовый импорт
        future.Wait();        // Future завершается и при отмене — возвращает частичный отчёт

        var report = future.Result;
        Console.WriteLine($"  Отмена после ~250 мс: конвейер остановлен = {(report.Cancelled ? "да" : "нет")};");
        Console.WriteLine(
            $"    успели: прочитано {report.LinesRead} из {expected} строк, разобрано {report.LinesParsed}, " +
            $"пересчитано {report.ObjectsRecalculated};");
        Console.WriteLine(
            "    потребители завершились корректно (CompleteAdding в finally) — ни один поток не завис.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Вспомогательное
    // ------------------------------------------------------------------

    private static void PrintReport(ImportReport report, TimeSpan wallTime)
    {
        var growth = report.OldPriceTotal == 0
            ? 0m
            : (report.NewPriceTotal - report.OldPriceTotal) / report.OldPriceTotal;
        Console.WriteLine(
            $"  Отчёт «{report.Pipeline}» (Future готов через {wallTime.TotalMilliseconds:F0} мс ожидания, " +
            $"конвейер работал {report.Elapsed.TotalMilliseconds:F0} мс):");
        Console.WriteLine($"    прочитано строк .......... {report.LinesRead}");
        Console.WriteLine($"    разобрано ................ {report.LinesParsed} (отклонено {report.LinesRejected})");
        Console.WriteLine(
            $"    пересчитано объектов ..... {report.ObjectsRecalculated}, цена изменилась у {report.PriceChanged}");
        Console.WriteLine(
            $"    суммарная стоимость ...... {report.OldPriceTotal:N0} ₽ → {report.NewPriceTotal:N0} ₽ ({growth:+0.0%;-0.0%})");
        Console.WriteLine(
            $"    потоков пула задействовано: {report.ThreadsUsed}; отменён: {(report.Cancelled ? "да" : "нет")}");
        if (report.Rejections.Count > 0)
        {
            Console.WriteLine("    отклонённые строки (валидация на стадии «разбор»):");
            foreach (var r in report.Rejections.Take(4))
                Console.WriteLine($"      файл {r.FileNo}, строка {r.LineNo}: {r.Reason}");
        }
        Console.WriteLine("    примеры пересчитанных объектов:");
        foreach (var res in report.Results.Take(3))
            Console.WriteLine(
                $"      «{res.Object.Title}» ({res.Object.Settlement.Name}): " +
                $"{res.OldPrice:N0} ₽ → {res.NewPrice:N0} ₽{(res.Changed ? "" : " (Sold/Archived — цена не менялась)")}");
    }

    /// <summary>
    /// Потокобезопасный приёмник прогресса (IProgress&lt;ImportProgress&gt;):
    /// стадии Report()-ят из разных потоков пула, а главный поток, пока Future
    /// не готов, печатает снимки прогресса — Task-based прогресс в действии.
    /// </summary>
    private sealed class ConsoleProgressReporter : IProgress<ImportProgress>
    {
        private readonly object _gate = new();
        private readonly Dictionary<string, (int Done, int Total)> _stages = new();
        private string _lastSnapshot = string.Empty;

        public void Report(ImportProgress progress)
        {
            lock (_gate)
            {
                _stages[progress.Stage] = (progress.Done, progress.Total);
            }
        }

        /// <summary>Печатает снимок прогресса, если он изменился с прошлой печати.</summary>
        public void PrintSnapshot()
        {
            string snapshot;
            lock (_gate)
            {
                snapshot = string.Join(" · ", StageOrder.Where(_stages.ContainsKey).Select(StageLine));
                if (snapshot.Length == 0 || snapshot == _lastSnapshot) return;
                _lastSnapshot = snapshot;
            }
            Console.WriteLine("  прогресс: " + snapshot);
        }

        private string StageLine(string stage)
        {
            var (done, total) = _stages[stage];
            return $"{stage} {done}/{total} ({100.0 * done / Math.Max(total, 1):F0}%)";
        }
    }
}
