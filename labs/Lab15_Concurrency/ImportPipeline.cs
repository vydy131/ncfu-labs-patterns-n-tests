using System.Collections.Concurrent;
using System.Diagnostics;

namespace labs.Lab15_Concurrency;

/// <summary>Настройки конвейера: имя, число рабочих на стадиях, ёмкость буферов.</summary>
public sealed record PipelineConfig
{
    public string Name { get; init; } = "импорт";
    public int ParserWorkers { get; init; } = 2;
    public int RecalcWorkers { get; init; } = 3;
    public int BufferCapacity { get; init; } = 64;
}

/// <summary>Снимок прогресса одной стадии — то, что публикуется через IProgress&lt;T&gt;.</summary>
public sealed record ImportProgress(string Pipeline, string Stage, int Done, int Total);

/// <summary>Итоговый отчёт конвейера — значение Future (Task&lt;ImportReport&gt;).</summary>
public sealed record ImportReport
{
    public required string Pipeline { get; init; }
    public required int LinesRead { get; init; }
    public required int LinesParsed { get; init; }
    public required int LinesRejected { get; init; }
    public required int ObjectsRecalculated { get; init; }
    public required int PriceChanged { get; init; }
    public required decimal OldPriceTotal { get; init; }
    public required decimal NewPriceTotal { get; init; }
    public required IReadOnlyList<ImportRejection> Rejections { get; init; }
    public required IReadOnlyList<RecalcResult> Results { get; init; }
    public required int ThreadsUsed { get; init; }
    public required bool Cancelled { get; init; }
    public required TimeSpan Elapsed { get; init; }
}

/// <summary>
/// Конвейер массового импорта и пересчёта цен — паттерны Producer/Consumer и
/// Thread Pool / Future:
///
///   Producer (чтение источника) ─▶ [буфер строк] ─▶ N× парсер ─▶ [буфер записей] ─▶ M× пересчёт цен
///
/// Все стадии — рабочие элементы пула потоков (<see cref="Task.Run"/>), связаны
/// ограниченными буферами <see cref="BoundedBuffer{T}"/>. Метод <see cref="Run"/>
/// немедленно возвращает Future (Task&lt;ImportReport&gt;), который заполняется
/// через TaskCompletionSource, а прогресс публикуется через IProgress&lt;ImportProgress&gt;.
/// </summary>
public sealed class ImportPipeline
{
    private readonly PipelineConfig _config;

    public ImportPipeline(PipelineConfig? config = null) => _config = config ?? new PipelineConfig();

    /// <summary>
    /// Запускает конвейер и немедленно возвращает Future с итоговым отчётом.
    /// Безопасен из синхронного контекста: исключений наружу не бросает,
    /// отчёт (в том числе частичный после отмены) всегда попадает в Future.
    /// </summary>
    public Task<ImportReport> Run(
        CsvImportSource source,
        IProgress<ImportProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        // Future создаётся сразу, но значение появится позже — его положит
        // оркестратор, когда конвейер закончит работу.
        var future = new TaskCompletionSource<ImportReport>(TaskCreationOptions.RunContinuationsAsynchronously);

        // Оркестратор живёт на выделенном (LongRunning) потоке пула: он
        // координирует стадии и блокируется на их завершении, не занимая
        // рабочие потоки пула.
        Task.Factory.StartNew(
            () => Execute(source, progress, cancellationToken, future),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);

        return future.Task;
    }

    private void Execute(
        CsvImportSource source,
        IProgress<ImportProgress>? progress,
        CancellationToken ct,
        TaskCompletionSource<ImportReport> future)
    {
        var watch = Stopwatch.StartNew();
        var total = source.TotalLines;
        var parser = new ImportLineParser();
        var recalculator = new PriceRecalculator();

        // Ограниченные буферы между стадиями (backpressure).
        var raw = new BoundedBuffer<RawImportLine>(_config.BufferCapacity);
        var parsed = new BoundedBuffer<ImportRecord>(_config.BufferCapacity);

        var rejections = new ConcurrentQueue<ImportRejection>();
        var results = new ConcurrentQueue<RecalcResult>();
        var threads = new ConcurrentDictionary<int, byte>();
        var totalsGate = new object();

        long read = 0, handled = 0, parsedOk = 0, rejected = 0, recalced = 0, changed = 0, cancels = 0;
        decimal oldTotal = 0, newTotal = 0;

        void Track() => threads[Environment.CurrentManagedThreadId] = 1;

        // --- Стадия 1. Producer: читает источник, кладёт строки в буфер 1. ---
        var producer = Task.Run(() =>
        {
            Track();
            try
            {
                foreach (var line in source.ReadLines())
                {
                    ct.ThrowIfCancellationRequested();
                    raw.Produce(line, ct); // блокируется при полном буфере, прерывается по токену
                    var done = Interlocked.Increment(ref read);
                    progress?.Report(new ImportProgress(_config.Name, "чтение", (int)done, total));
                }
            }
            catch (OperationCanceledException) { Interlocked.Increment(ref cancels); }
            finally { raw.Complete(); } // конец потока данных — обязателен даже при отмене
        });

        // --- Стадия 2. Парсеры: Consumer буфера 1 и одновременно Producer буфера 2. ---
        var parsersLeft = _config.ParserWorkers;
        var parsers = Enumerable.Range(0, _config.ParserWorkers).Select(_ => Task.Run(() =>
        {
            Track();
            try
            {
                foreach (var line in raw.Consume(ct))
                {
                    if (parser.TryParse(line, out var record, out var reason))
                    {
                        parsed.Produce(record, ct); // блокируется при полном буфере, прерывается по токену
                        Interlocked.Increment(ref parsedOk);
                    }
                    else
                    {
                        rejections.Enqueue(new ImportRejection(line.FileNo, line.LineNo, line.Text, reason));
                        Interlocked.Increment(ref rejected);
                    }
                    var done = Interlocked.Increment(ref handled);
                    progress?.Report(new ImportProgress(_config.Name, "разбор", (int)done, total));
                }
            }
            catch (OperationCanceledException) { Interlocked.Increment(ref cancels); }
            finally
            {
                // Последний закончивший парсер закрывает буфер 2 — иначе
                // потребители следующей стадии зависнут навсегда.
                if (Interlocked.Decrement(ref parsersLeft) == 0) parsed.Complete();
            }
        })).ToArray();

        // --- Стадия 3. Пересчёт цен: конечные Consumer буфера 2. ---
        var recalcs = Enumerable.Range(0, _config.RecalcWorkers).Select(_ => Task.Run(() =>
        {
            Track();
            try
            {
                foreach (var rec in parsed.Consume(ct))
                {
                    Thread.Sleep(2); // имитация «тяжёлого» пересчёта
                    var result = recalculator.Recalculate(rec);
                    results.Enqueue(result);
                    var done = Interlocked.Increment(ref recalced);
                    if (result.Changed) Interlocked.Increment(ref changed);
                    lock (totalsGate)
                    {
                        oldTotal += result.OldPrice;
                        newTotal += result.NewPrice;
                    }
                    progress?.Report(new ImportProgress(_config.Name, "пересчёт", (int)done, total));
                }
            }
            catch (OperationCanceledException) { Interlocked.Increment(ref cancels); }
        })).ToArray();

        // Оркестратор дожидается всех стадий и заполняет Future значением отчёта.
        Task.WaitAll([producer, .. parsers, .. recalcs]);
        watch.Stop();

        future.SetResult(new ImportReport
        {
            Pipeline = _config.Name,
            LinesRead = (int)Interlocked.Read(ref read),
            LinesParsed = (int)Interlocked.Read(ref parsedOk),
            LinesRejected = (int)Interlocked.Read(ref rejected),
            ObjectsRecalculated = (int)Interlocked.Read(ref recalced),
            PriceChanged = (int)Interlocked.Read(ref changed),
            OldPriceTotal = oldTotal,
            NewPriceTotal = newTotal,
            Rejections = rejections.OrderBy(r => r.FileNo).ThenBy(r => r.LineNo).ToArray(),
            Results = results.OrderBy(r => r.Object.Title, StringComparer.Ordinal).ToArray(),
            ThreadsUsed = threads.Count,
            Cancelled = Interlocked.Read(ref cancels) > 0,
            Elapsed = watch.Elapsed,
        });
    }
}
