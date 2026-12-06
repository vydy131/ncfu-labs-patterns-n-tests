using labs.Core;

namespace labs.Lab08_ChainOfResponsibility;

/// <summary>
/// Запрос клиента (роль <b>Request</b>): критерии поиска недвижимости.
/// Любой критерий может быть не задан (null) — тогда звено цепочки, отвечающее
/// за этот критерий, пропускает запрос дальше без изменений.
/// </summary>
public sealed record SearchRequest
{
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public double? MinArea { get; init; }
    public double? MaxArea { get; init; }
    public int? MinRooms { get; init; }
    public ObjectStatus? Status { get; init; }

    public override string ToString()
    {
        var parts = new List<string>();
        if (MinPrice is { } loP && MaxPrice is { } hiP) parts.Add($"цена {loP:N0}–{hiP:N0} ₽");
        else if (MinPrice is { } minP) parts.Add($"цена от {minP:N0} ₽");
        else if (MaxPrice is { } maxP) parts.Add($"цена до {maxP:N0} ₽");
        if (MinArea is { } loA && MaxArea is { } hiA) parts.Add($"площадь {loA:F0}–{hiA:F0} м²");
        else if (MinArea is { } minA) parts.Add($"площадь от {minA:F0} м²");
        else if (MaxArea is { } maxA) parts.Add($"площадь до {maxA:F0} м²");
        if (MinRooms is { } rooms) parts.Add($"комнат ≥ {rooms}");
        if (Status is { } status) parts.Add($"статус {status}");
        return parts.Count > 0 ? string.Join(", ", parts) : "без критериев";
    }
}

/// <summary>
/// Контекст обработки — сопровождает запрос по всей цепочке: текущий список
/// кандидатов, журнал шагов (что сделало каждое звено) и признак отклонения.
/// </summary>
public sealed class SearchContext
{
    public SearchContext(SearchRequest request, IReadOnlyList<RealEstateObject> source)
    {
        Request = request;
        Total = source.Count;
        Candidates = [.. source];
    }

    /// <summary>Исходный запрос — звенья его не изменяют.</summary>
    public SearchRequest Request { get; }

    /// <summary>Сколько объектов было в исходной выборке.</summary>
    public int Total { get; }

    /// <summary>Кандидаты: каждое звено сужает этот список.</summary>
    public List<RealEstateObject> Candidates { get; }

    /// <summary>Запрос отклонён одним из звеньев — по цепочке дальше не идёт.</summary>
    public bool Rejected { get; private set; }

    /// <summary>Причина отклонения (для отчёта клиенту).</summary>
    public string? RejectionReason { get; private set; }

    /// <summary>Журнал прохождения цепочки — по строке на каждое сработавшее звено.</summary>
    public List<string> Log { get; } = [];

    /// <summary>Отклонить запрос: цепочка останавливается, следующие звенья не работают.</summary>
    public void Reject(string handler, string reason)
    {
        Rejected = true;
        RejectionReason = reason;
        LogStep(handler, $"решение: ОТКЛОНИТЬ запрос — {reason}");
    }

    /// <summary>Добавить запись в журнал от имени звена.</summary>
    public void LogStep(string handler, string message) =>
        Log.Add($"  {handler,-14} | {message}");
}

/// <summary>
/// <b>Handler</b> — базовый обработчик цепочки обязанностей.
/// Хранит ссылку на преемника и задаёт каркас прохождения запроса:
/// сначала собственная обработка <see cref="Process"/>, затем — если запрос
/// не отклонён — передача преемнику. Конкретные звенья друг о друге не знают.
/// </summary>
public abstract class SearchHandler
{
    private SearchHandler? _next;

    /// <summary>Имя звена — для журнала и отчётов.</summary>
    public string Name { get; }

    protected SearchHandler(string name) => Name = name;

    /// <summary>
    /// Связать звено с преемником; возвращает преемника, поэтому цепочку
    /// удобно собирать подряд идущими вызовами SetNext.
    /// </summary>
    public SearchHandler SetNext(SearchHandler next)
    {
        _next = next;
        return next;
    }

    /// <summary>
    /// Точка входа звена: собственная обработка, затем (пока запрос не отклонён)
    /// передача следующему звену. Отклонённый запрос дальше по цепочке не идёт.
    /// </summary>
    public void Handle(SearchContext context)
    {
        Process(context);
        if (context.Rejected) return;
        _next?.Handle(context);
    }

    /// <summary>Собственная обязанность звена — реализуется конкретными обработчиками.</summary>
    protected abstract void Process(SearchContext context);
}

/// <summary>Сборка и запуск поисковой цепочки (вспомогательный сборщик на стороне клиента).</summary>
public static class SearchPipeline
{
    /// <summary>Стандартная цепочка по заданию: валидация → фильтр цены → фильтр площади → фильтр статуса.</summary>
    public static SearchHandler BuildDefault()
    {
        var head = new ValidationHandler();
        head.SetNext(new PriceFilterHandler())
            .SetNext(new AreaFilterHandler())
            .SetNext(new StatusFilterHandler());
        return head;
    }

    /// <summary>Прогнать запрос по цепочке: создать контекст и передать его первому звену.</summary>
    public static SearchContext Execute(SearchHandler chain, SearchRequest request,
        IReadOnlyList<RealEstateObject> source)
    {
        var context = new SearchContext(request, source);
        chain.Handle(context);
        return context;
    }
}
