using labs.Core;

namespace labs.Lab13_CQRS;

/// <summary>
/// DTO стороны чтения: денормализованная строка каталога. Ссылки на Category/Settlement
/// заменены на их имена — проекция отвечает на запросы без обращения к write model.
/// </summary>
public sealed record EstateListItem(
    Guid Id,
    string Title,
    string CategoryName,
    string SettlementName,
    string Address,
    double Area,
    int Rooms,
    decimal Price,
    ObjectStatus Status);

// ---------------------------------------------------------------------------
//  Запросы (сторона чтения): вопросы к данным без изменения состояния
// ---------------------------------------------------------------------------

/// <summary>Запрос «выборка каталога» с необязательными фильтрами и сортировкой.</summary>
public sealed record GetCatalogQuery(
    string? CategoryName = null,
    string? SettlementName = null,
    decimal? MaxPrice = null,
    ObjectStatus? Status = null,
    bool MostExpensiveFirst = false,
    int Limit = 5) : IQuery<IReadOnlyList<EstateListItem>>;

/// <summary>Запрос «карточка объекта по идентификатору».</summary>
public sealed record GetObjectDetailsQuery(Guid ObjectId) : IQuery<EstateListItem?>;

/// <summary>Запрос «агрегированная статистика каталога».</summary>
public sealed record GetStatisticsQuery() : IQuery<CatalogStatistics>;

/// <summary>Сводка по одной категории.</summary>
public sealed record CategorySummary(string Name, int Count, decimal AveragePrice);

/// <summary>Сводка по одному статусу жизненного цикла.</summary>
public sealed record StatusSummary(ObjectStatus Status, int Count);

/// <summary>DTO-агрегат статистики каталога.</summary>
public sealed record CatalogStatistics(
    int TotalCount,
    decimal TotalValue,
    decimal AveragePrice,
    IReadOnlyList<CategorySummary> Categories,
    IReadOnlyList<StatusSummary> Statuses);

/// <summary>
/// Read model — сторона чтения CQRS: денормализованная проекция каталога, построенная
/// ТОЛЬКО из событий журнала. Она не знает о write model и командах; меняется единственным
/// способом — применением фактов (<see cref="Apply"/>), а значит в любой момент может быть
/// заново построена полным воспроизведением журнала (<see cref="Rebuild"/>).
/// </summary>
public sealed class RealEstateReadModel
{
    private readonly Dictionary<Guid, EstateListItem> _items = [];

    /// <summary>Число записей проекции.</summary>
    public int Count => _items.Count;

    /// <summary>
    /// Проекция события — единственная точка изменения read model. Отказ команды
    /// (<see cref="CommandRejectedEvent"/>) состояние не меняет и игнорируется.
    /// </summary>
    public void Apply(LogEntry entry)
    {
        switch (entry.Event)
        {
            case ObjectAddedEvent added:
                _items[added.ObjectId] = new EstateListItem(
                    added.ObjectId, added.Title, added.CategoryName, added.SettlementName,
                    added.Address, added.Area, added.Rooms, added.Price, added.Status);
                break;
            case PriceChangedEvent changed when _items.ContainsKey(changed.ObjectId):
                _items[changed.ObjectId] = _items[changed.ObjectId] with { Price = changed.NewPrice };
                break;
            case ObjectPublishedEvent published when _items.ContainsKey(published.ObjectId):
                _items[published.ObjectId] = _items[published.ObjectId] with { Status = ObjectStatus.Published };
                break;
            case SaleRemovedEvent removed when _items.ContainsKey(removed.ObjectId):
                _items[removed.ObjectId] = _items[removed.ObjectId] with { Status = ObjectStatus.Archived };
                break;
        }
    }

    /// <summary>Полная перестройка проекции: воспроизведение журнала с нуля.</summary>
    public void Rebuild(IEventLog log)
    {
        _items.Clear();
        foreach (var entry in log.Entries)
            Apply(entry);
    }

    /// <summary>Выполнить запрос выборки (только чтение словаря проекции).</summary>
    public IReadOnlyList<EstateListItem> Query(GetCatalogQuery query)
    {
        IEnumerable<EstateListItem> items = _items.Values;

        if (!string.IsNullOrWhiteSpace(query.CategoryName))
            items = items.Where(i => i.CategoryName.Equals(query.CategoryName, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(query.SettlementName))
            items = items.Where(i => i.SettlementName.Equals(query.SettlementName, StringComparison.OrdinalIgnoreCase));
        if (query.MaxPrice is { } maxPrice)
            items = items.Where(i => i.Price <= maxPrice);
        if (query.Status is { } status)
            items = items.Where(i => i.Status == status);

        items = query.MostExpensiveFirst
            ? items.OrderByDescending(i => i.Price)
            : items.OrderBy(i => i.Price);

        return items.Take(query.Limit).ToList();
    }

    /// <summary>Найти запись проекции по идентификатору.</summary>
    public EstateListItem? Find(Guid id) => _items.GetValueOrDefault(id);

    /// <summary>Агрегаты по категориям и статусам (считаются по проекции, а не по write model).</summary>
    public CatalogStatistics Statistics()
    {
        var items = _items.Values.ToList();

        var categories = items
            .GroupBy(i => i.CategoryName)
            .Select(g => new CategorySummary(g.Key, g.Count(), Math.Round(g.Average(i => i.Price), 0)))
            .OrderByDescending(c => c.Count)
            .ToList();

        var statuses = items
            .GroupBy(i => i.Status)
            .Select(g => new StatusSummary(g.Key, g.Count()))
            .OrderBy(s => s.Status)
            .ToList();

        return new CatalogStatistics(
            items.Count,
            items.Sum(i => i.Price),
            items.Count == 0 ? 0 : Math.Round(items.Average(i => i.Price), 0),
            categories,
            statuses);
    }
}

// ---------------------------------------------------------------------------
//  Обработчики запросов: единственное назначение — прочитать проекцию
// ---------------------------------------------------------------------------

/// <summary>Обработчик GetCatalogQuery.</summary>
public sealed class GetCatalogHandler : IQueryHandler<GetCatalogQuery, IReadOnlyList<EstateListItem>>
{
    private readonly RealEstateReadModel _model;

    public GetCatalogHandler(RealEstateReadModel model) =>
        _model = model ?? throw new ArgumentNullException(nameof(model));

    public IReadOnlyList<EstateListItem> Handle(GetCatalogQuery query) => _model.Query(query);
}

/// <summary>Обработчик GetObjectDetailsQuery.</summary>
public sealed class GetObjectDetailsHandler : IQueryHandler<GetObjectDetailsQuery, EstateListItem?>
{
    private readonly RealEstateReadModel _model;

    public GetObjectDetailsHandler(RealEstateReadModel model) =>
        _model = model ?? throw new ArgumentNullException(nameof(model));

    public EstateListItem? Handle(GetObjectDetailsQuery query) => _model.Find(query.ObjectId);
}

/// <summary>Обработчик GetStatisticsQuery.</summary>
public sealed class GetStatisticsHandler : IQueryHandler<GetStatisticsQuery, CatalogStatistics>
{
    private readonly RealEstateReadModel _model;

    public GetStatisticsHandler(RealEstateReadModel model) =>
        _model = model ?? throw new ArgumentNullException(nameof(model));

    public CatalogStatistics Handle(GetStatisticsQuery query) => _model.Statistics();
}
