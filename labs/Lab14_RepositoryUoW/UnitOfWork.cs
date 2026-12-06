using labs.Core;

namespace labs.Lab14_RepositoryUoW;

/// <summary>Вид изменения, зарегистрированного в журнале <see cref="IUnitOfWork"/>.</summary>
public enum ChangeKind
{
    /// <summary>Новый объект будет добавлен при фиксации.</summary>
    Added,

    /// <summary>Существующий объект будет заменён при фиксации.</summary>
    Updated,

    /// <summary>Объект будет удалён при фиксации.</summary>
    Deleted,
}

/// <summary>
/// Запись журнала изменений: что сделано с объектом, каким было его состояние
/// до изменения (<see cref="Before"/>) и каким стало (<see cref="After"/>).
/// Хранятся копии, чтобы журнал не «поехал» вместе с мутациями состояния.
/// </summary>
public sealed record ChangeEntry(
    ChangeKind Kind,
    Guid Id,
    string Title,
    RealEstateObject? Before,
    RealEstateObject? After);

/// <summary>
/// <b>Unit of Work</b> (по М. Фаулеру) — координатор бизнес-транзакции:
/// собирает все изменения, сделанные через репозитории, в один список и
/// записывает их на носитель одной атомарной операцией <see cref="Commit"/>;
/// <see cref="Rollback"/> отменяет всё, что ещё не зафиксировано.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Репозиторий недвижимости, работающий в контексте этой единицы работы.</summary>
    IRealEstateRepository RealEstates { get; }

    /// <summary>Журнал ещё не зафиксированных изменений (в порядке регистрации).</summary>
    IReadOnlyList<ChangeEntry> ChangeLog { get; }

    /// <summary>Сколько изменений ждёт фиксации.</summary>
    int PendingChanges { get; }

    /// <summary>Сколько раз данные реально записывались на носитель (успешные Commit).</summary>
    int DiskWrites { get; }

    /// <summary>
    /// Атомарно зафиксировать все накопленные изменения: файл либо целиком
    /// получает новое состояние, либо (при сбое) остаётся ровно прежним.
    /// </summary>
    void Commit();

    /// <summary>Откатить незафиксированные изменения: состояние в памяти
    /// возвращается к снапшоту, журнал очищается, файл не трогается.</summary>
    void Rollback();
}

/// <summary>
/// Репозиторий, работающий <i>внутри</i> единицы работы: он выполняет операции
/// над общим состоянием в памяти и регистрирует каждое изменение в журнале
/// <see cref="JsonUnitOfWork"/>, ничего не записывая на диск. Запись делает
/// только <c>Commit</c> самой единицы работы — это и отличает его от
/// «автокоммитного» <see cref="JsonRealEstateRepository"/>.
/// </summary>
public class UnitOfWorkRealEstateRepository : IRealEstateRepository
{
    private readonly List<RealEstateObject> _state; // общий с UnitOfWork список
    private readonly Action<ChangeKind, RealEstateObject, RealEstateObject?> _record;
    private readonly Func<RealEstateObject, RealEstateObject> _clone;

    internal UnitOfWorkRealEstateRepository(
        List<RealEstateObject> state,
        Action<ChangeKind, RealEstateObject, RealEstateObject?> record,
        Func<RealEstateObject, RealEstateObject> clone)
    {
        _state = state;
        _record = record;
        _clone = clone;
    }

    public IReadOnlyList<RealEstateObject> GetAll() => _state;

    public RealEstateObject? GetById(Guid id) => _state.FirstOrDefault(o => o.Id == id);

    public void Add(RealEstateObject item)
    {
        _state.Add(item);
        _record(ChangeKind.Added, item, null);
    }

    public bool Update(RealEstateObject item)
    {
        var index = _state.FindIndex(o => o.Id == item.Id);
        if (index < 0) return false;
        var before = _clone(_state[index]);
        _state[index] = item;
        _record(ChangeKind.Updated, item, before);
        return true;
    }

    public bool Delete(Guid id)
    {
        var index = _state.FindIndex(o => o.Id == id);
        if (index < 0) return false;
        var removed = _state[index];
        var before = _clone(removed);
        _state.RemoveAt(index);
        _record(ChangeKind.Deleted, removed, before);
        return true;
    }

    public int Count => _state.Count;
}

/// <summary>
/// <b>Concrete Unit of Work</b> поверх JSON-файла (<see cref="JsonStore"/>).
/// При создании читает данные с диска и делает снапшот (копии объектов) —
/// он нужен для отката. <see cref="Commit"/> устроен как двухфазная запись:
/// сначала полное новое состояние пишется во временный файл, и только потом
/// временный файл атомарно переименовывается в основной. Если на любом шаге
/// случается сбой, основной файл не был затронут, а состояние в памяти
/// откатывается к снапшоту — получается «всё или ничего», как у транзакции БД.
/// </summary>
public class JsonUnitOfWork : IUnitOfWork
{
    private readonly string _path;
    private readonly string _tempPath;
    private readonly List<RealEstateObject> _state = []; // текущее (изменяемое) состояние сессии
    private List<RealEstateObject> _snapshot = [];       // «точка отката»: состояние без изменений сессии
    private readonly List<ChangeEntry> _changeLog = [];
    private readonly UnitOfWorkRealEstateRepository _repository;

    /// <summary>
    /// Только для демонстрации: если задан, вызывается <see cref="Commit"/>-ом
    /// между записью временного файла и его переносом; бросок исключения здесь
    /// имитирует сбой носителя и показывает атомарность фиксации.
    /// </summary>
    public Action? CommitFailureHook { get; set; }

    public JsonUnitOfWork(string path)
    {
        _path = path;
        _tempPath = path + ".tmp";
        // Сессия начинается с честного чтения диска и снапшота для отката.
        var loaded = JsonStore.Load(path);
        _snapshot = loaded.Select(Clone).ToList();
        _state.AddRange(loaded);
        _repository = new UnitOfWorkRealEstateRepository(_state, RecordChange, Clone);
    }

    public IRealEstateRepository RealEstates => _repository;

    public IReadOnlyList<ChangeEntry> ChangeLog => _changeLog;

    public int PendingChanges => _changeLog.Count;

    public int DiskWrites { get; private set; }

    private void RecordChange(ChangeKind kind, RealEstateObject after, RealEstateObject? before) =>
        _changeLog.Add(new ChangeEntry(kind, after.Id, after.Title, before, Clone(after)));

    public void Commit()
    {
        if (_changeLog.Count == 0) return; // фиксировать нечего — диск не трогаем

        try
        {
            // Фаза 1: готовим полное новое состояние во временном файле.
            JsonStore.Save(_tempPath, _state);
            // Точка сбоя: основной файл ещё прежний.
            CommitFailureHook?.Invoke();
            // Фаза 2: атомарный перенос — файл меняется целиком, «серединок» не бывает.
            File.Move(_tempPath, _path, overwrite: true);
        }
        catch
        {
            // Никаких «половинных» состояний: убираем мусор и откатываем сессию.
            if (File.Exists(_tempPath)) File.Delete(_tempPath);
            Rollback();
            throw;
        }

        DiskWrites++;
        _changeLog.Clear();
        _snapshot = _state.Select(Clone).ToList(); // новая точка отката
    }

    public void Rollback()
    {
        // Восстанавливаем состояние в ТЕМ ЖЕ экземпляре списка, чтобы
        // репозиторий (разделяющий его ссылку) сразу увидел откат.
        _state.Clear();
        _state.AddRange(_snapshot.Select(Clone));
        _changeLog.Clear();
    }

    private static RealEstateObject Clone(RealEstateObject o) => new()
    {
        Id = o.Id,
        Title = o.Title,
        Category = o.Category,
        Settlement = o.Settlement,
        Address = o.Address,
        Area = o.Area,
        Price = o.Price,
        Rooms = o.Rooms,
        Status = o.Status,
    };
}
