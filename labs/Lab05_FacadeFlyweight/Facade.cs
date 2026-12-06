using labs.Core;

namespace labs.Lab05_FacadeFlyweight;

// ============================================================================
//  ПАТТЕРН FACADE (Фасад): RealEstateFacade — единая точка входа в подсистему
//  учёта недвижимости: CRUD + поиск + статистика + экспорт. Клиент (меню)
//  не знает ни про хранилище, ни про поисковый движок, ни про экспортёров,
//  ни про фабрику приспособленцев — он разговаривает только с фасадом.
//  Все подсистемы internal: за пределы фасада они не выходят.
// ============================================================================

/// <summary>Данные нового объявления. Id назначается фасадом автоматически.</summary>
public sealed record ListingSpec(
    string Title,
    int CategoryId,
    int SettlementId,
    string Address,
    double Area,
    decimal Price,
    int Rooms,
    ObjectStatus Status = ObjectStatus.Draft);

/// <summary>Фильтры поиска. Любое условие может быть не задано (null).</summary>
public sealed record SearchQuery
{
    /// <summary>Подстрока в заголовке или адресе.</summary>
    public string? Text { get; init; }

    /// <summary>Id категории недвижимости.</summary>
    public int? CategoryId { get; init; }

    /// <summary>Id населённого пункта.</summary>
    public int? SettlementId { get; init; }

    /// <summary>Статус объявления.</summary>
    public ObjectStatus? Status { get; init; }

    /// <summary>Нижняя граница цены (включительно).</summary>
    public decimal? MinPrice { get; init; }

    /// <summary>Верхняя граница цены (включительно).</summary>
    public decimal? MaxPrice { get; init; }

    /// <summary>Минимальная площадь (включительно).</summary>
    public double? MinArea { get; init; }

    /// <summary>Запрос без условий — выбираются все объекты.</summary>
    public static SearchQuery All { get; } = new();

    /// <summary>Ни одно условие не задано.</summary>
    public bool IsEmpty =>
        Text is null && CategoryId is null && SettlementId is null &&
        Status is null && MinPrice is null && MaxPrice is null && MinArea is null;

    /// <summary>Человекочитаемое описание активных условий запроса.</summary>
    public override string ToString()
    {
        if (IsEmpty) return "без условий — все объекты";
        var parts = new List<string>(7);
        if (Text is not null) parts.Add($"текст «{Text}»");
        if (CategoryId is not null) parts.Add($"категория Id={CategoryId}");
        if (SettlementId is not null) parts.Add($"населённый пункт Id={SettlementId}");
        if (Status is not null) parts.Add($"статус {Status}");
        if (MinPrice is not null) parts.Add($"цена ≥ {MinPrice:N0} ₽");
        if (MaxPrice is not null) parts.Add($"цена ≤ {MaxPrice:N0} ₽");
        if (MinArea is not null) parts.Add($"площадь ≥ {MinArea:N0} м²");
        return string.Join("; ", parts);
    }
}

/// <summary>Срез статистики по одной категории.</summary>
public sealed record CategorySlice(string Name, int Count, decimal TotalPrice);

/// <summary>Срез статистики по одному статусу.</summary>
public sealed record StatusSlice(ObjectStatus Status, int Count);

/// <summary>Агрегированная сводка по портфелю объявлений.</summary>
public sealed record ListingStatistics(
    int Total,
    decimal TotalPrice,
    double TotalArea,
    IReadOnlyList<CategorySlice> ByCategory,
    IReadOnlyList<StatusSlice> ByStatus);

/// <summary>
/// Подсистема 1 (скрыта фасадом): хранилище объявлений в памяти — список
/// плюс индекс по Id. Мутирует только через фасад.
/// </summary>
internal sealed class ListingStore
{
    private readonly List<RealEstateObject> _items = [];
    private readonly Dictionary<Guid, RealEstateObject> _index = [];

    public int Count => _items.Count;

    public IReadOnlyList<RealEstateObject> All => _items;

    public void Add(RealEstateObject item)
    {
        if (!_index.TryAdd(item.Id, item))
            throw new InvalidOperationException($"Объявление с Id={item.Id} уже есть в хранилище.");
        _items.Add(item);
    }

    public RealEstateObject? Find(Guid id) =>
        _index.TryGetValue(id, out var item) ? item : null;

    public bool Update(Guid id, Action<RealEstateObject> mutate)
    {
        if (!_index.TryGetValue(id, out var item)) return false;
        mutate(item);
        return true;
    }

    public bool Delete(Guid id)
    {
        if (!_index.Remove(id, out var item)) return false;
        _items.Remove(item);
        return true;
    }
}

/// <summary>
/// Подсистема 2 (скрыта фасадом): фильтрация объявлений по условиям запроса.
/// Условия применяются по цепочке: каждое сужает выборку предыдущего шага.
/// </summary>
internal sealed class ListingSearchEngine
{
    public IReadOnlyList<RealEstateObject> Apply(IEnumerable<RealEstateObject> source, SearchQuery query)
    {
        IEnumerable<RealEstateObject> items = source;
        if (query.Text is { } text)
            items = items.Where(o =>
                o.Title.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                o.Address.Contains(text, StringComparison.OrdinalIgnoreCase));
        if (query.CategoryId is { } categoryId)
            items = items.Where(o => o.Category.Id == categoryId);
        if (query.SettlementId is { } settlementId)
            items = items.Where(o => o.Settlement.Id == settlementId);
        if (query.Status is { } status)
            items = items.Where(o => o.Status == status);
        if (query.MinPrice is { } minPrice)
            items = items.Where(o => o.Price >= minPrice);
        if (query.MaxPrice is { } maxPrice)
            items = items.Where(o => o.Price <= maxPrice);
        if (query.MinArea is { } minArea)
            items = items.Where(o => o.Area >= minArea);
        return items.ToList();
    }
}

/// <summary>
/// Подсистема 3 (скрыта фасадом): экспорт объявлений в JSON-файл (через
/// Core.JsonStore) и в текстовый отчёт со сводками по категориям и статусам.
/// </summary>
internal sealed class ListingExporter
{
    public string ExportJson(IReadOnlyList<RealEstateObject> items, string path)
    {
        JsonStore.Save(path, [.. items]);
        return path;
    }

    public string ExportTextReport(IReadOnlyList<RealEstateObject> items, string path, string title)
    {
        var lines = new List<string>
        {
            title,
            new string('=', 90),
            $"Всего объектов    : {items.Count}",
            $"Суммарная стоимость: {items.Sum(o => o.Price):N0} ₽",
            $"Суммарная площадь  : {items.Sum(o => o.Area):N0} м²",
            string.Empty,
            "ПО КАТЕГОРИЯМ",
            new string('-', 90),
        };
        foreach (var group in items.GroupBy(o => o.Category.Name).OrderByDescending(g => g.Count()))
            lines.Add($"  {group.Key,-20} {group.Count(),4} шт.  {group.Sum(o => o.Price),18:N0} ₽");
        lines.Add(string.Empty);
        lines.Add("ПО СТАТУСАМ");
        lines.Add(new string('-', 90));
        foreach (var group in items.GroupBy(o => o.Status).OrderBy(g => g.Key))
            lines.Add($"  {group.Key,-12} {group.Count(),4} шт.");
        lines.Add(string.Empty);
        lines.Add("ОБЪЕКТЫ");
        lines.Add(new string('-', 90));
        foreach (var o in items)
            lines.Add($"  {o.Title,-28} | {o.Category.Name,-18} | {o.Settlement.Name,-17} | {o.Price,15:N0} ₽ | {o.Status}");

        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllLines(path, lines);
        return path;
    }
}

/// <summary>
/// ФАСАД: единая точка входа в подсистему учёта недвижимости.
/// Скрывает хранилище, поиск, экспорт и фабрику приспособленцев за коротким
/// набором операций: CRUD, поиск, сводка, экспорт. Централизует валидацию.
/// </summary>
public sealed class RealEstateFacade
{
    private readonly ListingStore _store = new();
    private readonly SharedReferenceFactory _flyweights = new();
    private readonly ListingSearchEngine _search = new();
    private readonly ListingExporter _exporter = new();

    /// <param name="initial">Начальный портфель объявлений (например, из SeedData).</param>
    public RealEstateFacade(IEnumerable<RealEstateObject>? initial = null)
    {
        if (initial is null) return;
        foreach (var item in initial) _store.Add(item);
    }

    /// <summary>Общее число объявлений в портфеле.</summary>
    public int Count => _store.Count;

    /// <summary>
    /// Добавляет объявление. Категория и населённый пункт разрешаются через
    /// фабрику приспособленцев — объявление получает разделяемые экземпляры.
    /// </summary>
    public RealEstateObject Add(ListingSpec spec)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(spec.Title);
        if (spec.Price <= 0)
            throw new ArgumentOutOfRangeException(nameof(spec), spec.Price, "Цена должна быть положительной.");
        if (spec.Area <= 0)
            throw new ArgumentOutOfRangeException(nameof(spec), spec.Area, "Площадь должна быть положительной.");

        var item = _flyweights.CreateListing(
            spec.Title, spec.CategoryId, spec.SettlementId, spec.Address,
            spec.Area, spec.Price, spec.Rooms, spec.Status);
        _store.Add(item);
        return item;
    }

    /// <summary>Меняет цену объявления. Возвращает false, если Id не найден.</summary>
    public bool UpdatePrice(Guid id, decimal newPrice)
    {
        if (newPrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(newPrice), newPrice, "Цена должна быть положительной.");
        return _store.Update(id, o => o.Price = newPrice);
    }

    /// <summary>Меняет статус объявления. Возвращает false, если Id не найден.</summary>
    public bool UpdateStatus(Guid id, ObjectStatus newStatus) =>
        _store.Update(id, o => o.Status = newStatus);

    /// <summary>Удаляет объявление. Возвращает true, если оно было найдено.</summary>
    public bool Delete(Guid id) => _store.Delete(id);

    /// <summary>Ищет объявление по Id (или null).</summary>
    public RealEstateObject? Find(Guid id) => _store.Find(id);

    /// <summary>Поиск по фильтрам запроса; без условий возвращает весь портфель.</summary>
    public IReadOnlyList<RealEstateObject> Search(SearchQuery? query = null) =>
        query is null || query.IsEmpty ? _store.All : _search.Apply(_store.All, query);

    /// <summary>Сводка по портфелю: totals, разбивки по категориям и статусам.</summary>
    public ListingStatistics Summary()
    {
        var all = _store.All;
        var byCategory = all
            .GroupBy(o => o.Category.Name)
            .OrderByDescending(g => g.Count())
            .Select(g => new CategorySlice(g.Key, g.Count(), g.Sum(o => o.Price)))
            .ToList();
        var byStatus = all
            .GroupBy(o => o.Status)
            .OrderBy(g => g.Key)
            .Select(g => new StatusSlice(g.Key, g.Count()))
            .ToList();
        return new ListingStatistics(all.Count, all.Sum(o => o.Price), all.Sum(o => o.Area), byCategory, byStatus);
    }

    /// <summary>Экспортирует портфель в JSON-файл, возвращает путь.</summary>
    public string ExportJson(string path) => _exporter.ExportJson(_store.All, path);

    /// <summary>Экспортирует текстовый отчёт по портфелю, возвращает путь.</summary>
    public string ExportTextReport(string path, string title = "ОТЧЁТ ПО ОБЪЕКТАМ НЕДВИЖИМОСТИ") =>
        _exporter.ExportTextReport(_store.All, path, title);
}
