using labs.Core;

namespace labs.Lab03_AdapterBridge;

/// <summary>
/// TARGET — целевой интерфейс, которым пользуется клиентский код
/// (меню, отчёты, импорт). Всё, что умеет выдавать объекты недвижимости,
/// обязано реализовать именно его.
/// </summary>
public interface IRealEstateSource
{
    /// <summary>Короткое имя источника для логов и меню.</summary>
    string SourceName { get; }

    /// <summary>Загрузить объекты недвижимости.</summary>
    IReadOnlyList<RealEstateObject> LoadObjects();
}

/// <summary>
/// ADAPTEE — «устаревшая система»: легаси-учёт недвижимости, который
/// не знает про labs.Core и отдаёт данные сырыми CSV-строками с точкой
/// с запятой в качестве разделителя, десятичной запятой в числах и
/// статусами на «человеческом» языке.
/// Формат строки: id;title;categoryId;categoryName;settlementId;settlementName;
///                region;population;address;area;price;rooms;statusWord
/// </summary>
public sealed class LegacyCsvSource
{
    /// <summary>Слова статусов в легаси-системе (индекс = значение ObjectStatus).</summary>
    private static readonly string[] LegacyStatusWords =
    [
        "ЧЕРНОВИК", "ОПУБЛИКОВАН", "ЗАБРОНИРОВАН", "ПРОДАН", "В_АРХИВЕ",
    ];

    private readonly string[] _rows;

    public LegacyCsvSource(IEnumerable<RealEstateObject> objects)
    {
        _rows = objects.Select(ToLegacyRow).ToArray();
    }

    /// <summary>Единственный «родной» API легаси-системы: сырые CSV-строки.</summary>
    public string[] FetchRawRows() => _rows;

    /// <summary>Экспорт данных в старом формате (числа с запятой, статус словом).</summary>
    private static string ToLegacyRow(RealEstateObject o) =>
        string.Join(';',
            o.Id,
            o.Title,
            o.Category.Id,
            o.Category.Name,
            o.Settlement.Id,
            o.Settlement.Name,
            o.Settlement.Region,
            o.Settlement.Population,
            o.Address,
            o.Area.ToString("F1").Replace('.', ','),
            o.Price.ToString("F2").Replace('.', ','),
            o.Rooms,
            LegacyStatusWords[(int)o.Status]);
}

/// <summary>
/// ADAPTER — переводит сырые CSV-строки легаси-системы в доменные
/// <see cref="RealEstateObject"/> и предъявляет их клиенту через
/// целевой интерфейс <see cref="IRealEstateSource"/>.
/// Композиция (adapter «оборачивает» adaptee) позволяет подменить источник
/// в рантайме и не зависит от деталей легаси-формата.
/// </summary>
public sealed class CsvLegacyAdapter : IRealEstateSource
{
    private readonly LegacyCsvSource _adaptee;

    public CsvLegacyAdapter(LegacyCsvSource adaptee) => _adaptee = adaptee;

    public string SourceName => $"CSV-легаси ({_adaptee.FetchRawRows().Length} строк)";

    public IReadOnlyList<RealEstateObject> LoadObjects()
    {
        var result = new List<RealEstateObject>();
        foreach (var line in _adaptee.FetchRawRows())
        {
            var parsed = ParseRow(line);
            if (parsed is not null)
                result.Add(parsed);
        }
        return result;
    }

    /// <summary>Разбор одной CSV-строки в доменный объект.</summary>
    private static RealEstateObject? ParseRow(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        var f = line.Split(';');
        if (f.Length != 13) return null;

        return new RealEstateObject
        {
            Id = Guid.Parse(f[0]),
            Title = f[1],
            Category = new Category(int.Parse(f[2]), f[3]),
            Settlement = new Settlement(int.Parse(f[4]), f[5], f[6], int.Parse(f[7])),
            Address = f[8],
            Area = ParseRu(f[9]),
            Price = (decimal)ParseRu(f[10]),
            Rooms = int.Parse(f[11]),
            Status = ParseStatus(f[12]),
        };
    }

    /// <summary>Легаси хранит числа с десятичной запятой — приводим к double.</summary>
    private static double ParseRu(string value) =>
        double.Parse(value.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);

    private static ObjectStatus ParseStatus(string word) => word switch
    {
        "ЧЕРНОВИК" => ObjectStatus.Draft,
        "ОПУБЛИКОВАН" => ObjectStatus.Published,
        "ЗАБРОНИРОВАН" => ObjectStatus.Reserved,
        "ПРОДАН" => ObjectStatus.Sold,
        "В_АРХИВЕ" => ObjectStatus.Archived,
        _ => ObjectStatus.Draft,
    };
}

/// <summary>
/// «Современный» источник поверх ядра (SeedData). Существует для того,
/// чтобы показать: клиентский код работает с любым <see cref="IRealEstateSource"/>
/// одинаково и не знает, что под ним — SeedData, JsonStore или адаптированный CSV.
/// </summary>
public sealed class SeedDataSource : IRealEstateSource
{
    private readonly List<RealEstateObject> _objects;

    public SeedDataSource() => _objects = SeedData.GenerateObjects();

    public string SourceName => $"SeedData ({_objects.Count} объектов)";

    public IReadOnlyList<RealEstateObject> LoadObjects() => _objects;
}
