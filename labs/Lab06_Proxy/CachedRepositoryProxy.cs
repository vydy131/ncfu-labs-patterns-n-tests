using labs.Core;

namespace labs.Lab06_Proxy;

/// <summary>
/// <b>Proxy</b> ( PROXY ) — кэширующий и ленивый заместитель над
/// <see cref="IRealEstateRepository"/>.
///
/// Обязанности заместителя:
/// <list type="number">
/// <item><b>Ленивость (Lazy/Virtual Proxy)</b>: реальный субъект создаётся
/// фабрикой только при первом обращении — до этого прокси работает без него.</item>
/// <item><b>Кэширование (Caching Proxy)</b>: результат <see cref="GetAll"/> (и
/// построенный по нему индекс по Id) хранится в памяти; повторные чтения
/// отдаются из кэша, реальные вызовы субъекта и дисковые операции не выполняются.</item>
/// <item><b>Write-through с инвалидацией</b>: модификации прозрачна для клиента —
/// прокси передаёт их реальному субъекту (он пишет файл) и сбрасывает кэш,
/// чтобы следующее чтение увидело актуальное состояние.</item>
/// </list>
/// Клиент работает с прокси ровно через тот же интерфейс <see cref="IRealEstateRepository"/>,
/// что и с настоящим репозиторием, — подмена прозрачна.
/// </summary>
public class CachedRepositoryProxy : IRealEstateRepository
{
    private readonly Func<IRealEstateRepository> _subjectFactory;

    /// <summary>Реальный субъект; создаётся лениво при первом обращении.</summary>
    private IRealEstateRepository? _subject;

    /// <summary>Кэш полного списка объектов (снимок последнего чтения).</summary>
    private IReadOnlyList<RealEstateObject>? _cache;

    /// <summary>Индекс «Id → объект», построенный по кэшу для быстрых GetById.</summary>
    private Dictionary<Guid, RealEstateObject>? _index;

    public CachedRepositoryProxy(Func<IRealEstateRepository> subjectFactory) =>
        _subjectFactory = subjectFactory;

    /// <summary>Ленивая инициализация: субъект появляется только здесь.</summary>
    private IRealEstateRepository Subject
    {
        get
        {
            if (_subject is null)
                _subject = _subjectFactory();
            return _subject;
        }
    }

    // ---------------- Метрики заместителя (для демонстрации) ----------------

    /// <summary>Сколько операций дошло до реального субъекта.</summary>
    public int SubjectCalls { get; private set; }

    /// <summary>Сколько чтений обслужено из кэша, без субъекта.</summary>
    public int CacheHits { get; private set; }

    /// <summary>Сколько раз кэш сбрасывался после модификаций.</summary>
    public int Invalidations { get; private set; }

    /// <summary>Создан ли реальный субъект (визуализация ленивости).</summary>
    public bool IsSubjectCreated => _subject is not null;

    /// <summary>Дисковые чтения реального субъекта (0, пока субъект не создан).
    /// Метрики знает только JSON-реализация, поэтому приводим тип безопасно.</summary>
    public int DiskReads => (_subject as JsonRealEstateRepository)?.DiskReads ?? 0;

    /// <summary>Дисковые записи реального субъекта (0, пока субъект не создан).</summary>
    public int DiskWrites => (_subject as JsonRealEstateRepository)?.DiskWrites ?? 0;

    // --------------------------- Реализация ---------------------------

    private void Invalidate()
    {
        if (_cache is not null || _index is not null) Invalidations++;
        _cache = null;
        _index = null;
    }

    /// <summary>Чтение из кэша; при промахе — единственное обращение к субъекту.</summary>
    public IReadOnlyList<RealEstateObject> GetAll()
    {
        if (_cache is not null)
        {
            CacheHits++;
            return _cache;
        }

        SubjectCalls++;
        _cache = Subject.GetAll();
        _index = _cache.ToDictionary(o => o.Id);
        return _cache;
    }

    /// <summary>Поиск по индексу; при пустом кэше он наполняется одним GetAll.</summary>
    public RealEstateObject? GetById(Guid id)
    {
        if (_index is null)
        {
            SubjectCalls++;
            _cache = Subject.GetAll();
            _index = _cache.ToDictionary(o => o.Id);
        }
        else
        {
            CacheHits++;
        }

        return _index.TryGetValue(id, out var item) ? item : null;
    }

    /// <summary>Write-through: добавление уходит в субъект (он пишет файл), кэш сбрасывается.</summary>
    public void Add(RealEstateObject item)
    {
        SubjectCalls++;
        Subject.Add(item);
        Invalidate();
    }

    /// <summary>Write-through: обновление уходит в субъект, кэш сбрасывается.</summary>
    public bool Update(RealEstateObject item)
    {
        SubjectCalls++;
        var updated = Subject.Update(item);
        Invalidate();
        return updated;
    }

    /// <summary>Write-through: удаление уходит в субъект, кэш сбрасывается.</summary>
    public bool Delete(Guid id)
    {
        SubjectCalls++;
        var deleted = Subject.Delete(id);
        Invalidate();
        return deleted;
    }

    /// <summary>Count отвечает из кэша; если кэша нет, он наполняется (через GetAll).</summary>
    public int Count => GetAll().Count;
}
