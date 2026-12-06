using labs.Core;

namespace labs.Lab06_Proxy;

/// <summary>
/// <b>Subject</b> ( SUBJECT ) — единый интерфейс репозитория недвижимости.
/// С ним работает клиент; неважно, напрямую ли это JSON-репозиторий или
/// кэширующий заместитель.
/// </summary>
public interface IRealEstateRepository
{
    /// <summary>Все объекты недвижимости.</summary>
    IReadOnlyList<RealEstateObject> GetAll();

    /// <summary>Поиск объекта по идентификатору (или <c>null</c>).</summary>
    RealEstateObject? GetById(Guid id);

    /// <summary>Добавить новый объект.</summary>
    void Add(RealEstateObject item);

    /// <summary>Заменить существующий объект (по <see cref="RealEstateObject.Id"/>). false — если его нет.</summary>
    bool Update(RealEstateObject item);

    /// <summary>Удалить объект по идентификатору. false — если его не было.</summary>
    bool Delete(Guid id);

    /// <summary>Количество объектов в хранилище.</summary>
    int Count { get; }
}

/// <summary>
/// <b>RealSubject</b> ( REAL SUBJECT ) — «настоящий» репозиторий поверх JSON-файла
/// (см. <see cref="JsonStore"/> из ядра). Класс нарочно сделан «тупым» и
/// stateless: он ничего не кэширует, поэтому каждый вызов операции — это
/// полноценный цикл чтения/парсинга файла, а каждая модификация — ещё и запись
/// файла. Именно такую дорогую операцию и должен щадить заместитель.
/// </summary>
public class JsonRealEstateRepository : IRealEstateRepository
{
    private readonly string _path;

    /// <summary>Сколько раз файл реально читался с диска.</summary>
    public int DiskReads { get; private set; }

    /// <summary>Сколько раз файл реально записывался на диск.</summary>
    public int DiskWrites { get; private set; }

    public JsonRealEstateRepository(string path) => _path = path;

    private List<RealEstateObject> LoadFromDisk()
    {
        DiskReads++;
        return JsonStore.Load(_path);
    }

    private void SaveToDisk(List<RealEstateObject> items)
    {
        DiskWrites++;
        JsonStore.Save(_path, items);
    }

    public IReadOnlyList<RealEstateObject> GetAll() => LoadFromDisk();

    public RealEstateObject? GetById(Guid id) => LoadFromDisk().FirstOrDefault(o => o.Id == id);

    public void Add(RealEstateObject item)
    {
        var items = LoadFromDisk();
        items.Add(item);
        SaveToDisk(items);
    }

    public bool Update(RealEstateObject item)
    {
        var items = LoadFromDisk();
        var index = items.FindIndex(o => o.Id == item.Id);
        if (index < 0) return false;
        items[index] = item;
        SaveToDisk(items);
        return true;
    }

    public bool Delete(Guid id)
    {
        var items = LoadFromDisk();
        if (items.RemoveAll(o => o.Id == id) == 0) return false;
        SaveToDisk(items);
        return true;
    }

    public int Count => LoadFromDisk().Count;
}
