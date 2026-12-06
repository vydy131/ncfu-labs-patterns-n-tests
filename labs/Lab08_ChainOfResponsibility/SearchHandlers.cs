using labs.Core;

namespace labs.Lab08_ChainOfResponsibility;

/// <summary>
/// ConcreteHandler 1 — <b>валидация</b>: проверяет согласованность и
/// неотрицательность границ цены, площади и числа комнат. Некорректный запрос
/// отклоняется — звенья после валидации не выполняются (право вето первого звена).
/// </summary>
public sealed class ValidationHandler : SearchHandler
{
    public ValidationHandler() : base("Валидация") { }

    protected override void Process(SearchContext ctx)
    {
        var r = ctx.Request;

        if (r.MinPrice is < 0 || r.MaxPrice is < 0)
        {
            ctx.Reject(Name, "цена не может быть отрицательной");
            return;
        }
        if (r.MinPrice is { } minP && r.MaxPrice is { } maxP && minP > maxP)
        {
            ctx.Reject(Name, $"MinPrice ({minP:N0} ₽) больше MaxPrice ({maxP:N0} ₽)");
            return;
        }
        if (r.MinArea is < 0 || r.MaxArea is < 0)
        {
            ctx.Reject(Name, "площадь не может быть отрицательной");
            return;
        }
        if (r.MinArea is { } minA && r.MaxArea is { } maxA && minA > maxA)
        {
            ctx.Reject(Name, $"MinArea ({minA:F0} м²) больше MaxArea ({maxA:F0} м²)");
            return;
        }
        if (r.MinRooms is < 0)
        {
            ctx.Reject(Name, "число комнат не может быть отрицательным");
            return;
        }

        ctx.LogStep(Name, "запрос корректен — передаю дальше");
    }
}

/// <summary>
/// ConcreteHandler 2 — <b>фильтр цены</b>: убирает кандидатов вне диапазона
/// MinPrice/MaxPrice. Если цена в запросе не задана, звену нечего делать и оно
/// передаёт запрос дальше без изменений.
/// </summary>
public sealed class PriceFilterHandler : SearchHandler
{
    public PriceFilterHandler() : base("Фильтр цены") { }

    protected override void Process(SearchContext ctx)
    {
        var r = ctx.Request;
        if (r.MinPrice is null && r.MaxPrice is null)
        {
            ctx.LogStep(Name, "цена не задана — пропуск, запрос без изменений");
            return;
        }

        var before = ctx.Candidates.Count;
        ctx.Candidates.RemoveAll(o =>
            (r.MinPrice is { } lo && o.Price < lo) ||
            (r.MaxPrice is { } hi && o.Price > hi));
        ctx.LogStep(Name, $"{Range(r.MinPrice, r.MaxPrice)}: кандидатов {before} → {ctx.Candidates.Count}");
    }

    private static string Range(decimal? min, decimal? max) => (min, max) switch
    {
        ( { } lo, { } hi ) => $"цена {lo:N0}–{hi:N0} ₽",
        ( { } lo, null ) => $"цена от {lo:N0} ₽",
        ( null, { } hi ) => $"цена до {hi:N0} ₽",
        _ => "любая цена",
    };
}

/// <summary>
/// ConcreteHandler 3 — <b>фильтр площади</b>: убирает кандидатов вне диапазона
/// MinArea/MaxArea. Незаданный критерий — пропуск без изменений.
/// </summary>
public sealed class AreaFilterHandler : SearchHandler
{
    public AreaFilterHandler() : base("Фильтр площади") { }

    protected override void Process(SearchContext ctx)
    {
        var r = ctx.Request;
        if (r.MinArea is null && r.MaxArea is null)
        {
            ctx.LogStep(Name, "площадь не задана — пропуск, запрос без изменений");
            return;
        }

        var before = ctx.Candidates.Count;
        ctx.Candidates.RemoveAll(o =>
            (r.MinArea is { } lo && o.Area < lo) ||
            (r.MaxArea is { } hi && o.Area > hi));
        ctx.LogStep(Name, $"{Range(r.MinArea, r.MaxArea)}: кандидатов {before} → {ctx.Candidates.Count}");
    }

    private static string Range(double? min, double? max) => (min, max) switch
    {
        ( { } lo, { } hi ) => $"площадь {lo:F0}–{hi:F0} м²",
        ( { } lo, null ) => $"площадь от {lo:F0} м²",
        ( null, { } hi ) => $"площадь до {hi:F0} м²",
        _ => "любая площадь",
    };
}

/// <summary>
/// ConcreteHandler (расширение) — <b>фильтр комнат</b>: не входит в стандартную
/// цепочку, но подключается клиентом при её сборке. Демонстрирует открытость
/// цепочки: новый критерий поиска — новый обработчик без правки существующих звеньев.
/// </summary>
public sealed class RoomsFilterHandler : SearchHandler
{
    public RoomsFilterHandler() : base("Фильтр комнат") { }

    protected override void Process(SearchContext ctx)
    {
        if (ctx.Request.MinRooms is not { } minRooms)
        {
            ctx.LogStep(Name, "число комнат не задано — пропуск, запрос без изменений");
            return;
        }

        var before = ctx.Candidates.Count;
        ctx.Candidates.RemoveAll(o => o.Rooms < minRooms);
        ctx.LogStep(Name, $"комнат не меньше {minRooms}: кандидатов {before} → {ctx.Candidates.Count}");
    }
}

/// <summary>
/// ConcreteHandler 4 — <b>фильтр статуса</b>: оставляет только объекты в заданном
/// статусе (например, только Published — то, что реально показывается клиентам).
/// Завершающее звено стандартной цепочки.
/// </summary>
public sealed class StatusFilterHandler : SearchHandler
{
    public StatusFilterHandler() : base("Фильтр статуса") { }

    protected override void Process(SearchContext ctx)
    {
        if (ctx.Request.Status is not { } status)
        {
            ctx.LogStep(Name, "статус не задан — пропуск, запрос без изменений");
            return;
        }

        var before = ctx.Candidates.Count;
        ctx.Candidates.RemoveAll(o => o.Status != status);
        ctx.LogStep(Name, $"статус = {status}: кандидатов {before} → {ctx.Candidates.Count}");
    }
}
