using labs.Core;

namespace labs.Lab09_MediatorMemento;

// ==========================================================================
//  Паттерн Memento: снимки состояния карточки объекта недвижимости для
//  отката правок (undo/redo). Снимок непрозрачен для хранителя истории:
//  создать и прочитать его может только хозяин — ObjectEditor.
// ==========================================================================

/// <summary>
/// <b>Memento</b> — снимок состояния объекта недвижимости на момент правки.
/// Значения полей закрыты (<c>private readonly</c>); наружу отдаются только
/// метка и время создания, а записать состояние обратно в объект может лишь
/// <see cref="ObjectEditor"/> через internal-члены (в реальном проекте этот
/// доступ ограничивался бы отдельной сборкой-модулем редактора).
/// </summary>
public sealed class EditorMemento
{
    private readonly string _title;
    private readonly Category _category;
    private readonly Settlement _settlement;
    private readonly string _address;
    private readonly double _area;
    private readonly decimal _price;
    private readonly int _rooms;
    private readonly ObjectStatus _status;

    /// <summary>Метка — какая правка выполнялась после снимка.</summary>
    internal string Label { get; }

    /// <summary>Момент создания снимка.</summary>
    internal DateTimeOffset CreatedAt { get; }

    internal EditorMemento(string label, RealEstateObject source)
    {
        Label = label;
        CreatedAt = DateTimeOffset.Now;
        _title = source.Title;
        _category = source.Category;
        _settlement = source.Settlement;
        _address = source.Address;
        _area = source.Area;
        _price = source.Price;
        _rooms = source.Rooms;
        _status = source.Status;
    }

    /// <summary>Восстановить состояние в целевой объект (вызывает только Originator).</summary>
    internal void ApplyTo(RealEstateObject target)
    {
        target.Title = _title;
        target.Category = _category;
        target.Settlement = _settlement;
        target.Address = _address;
        target.Area = _area;
        target.Price = _price;
        target.Rooms = _rooms;
        target.Status = _status;
    }

    public override string ToString() => $"«{Label}» ({CreatedAt:HH:mm:ss})";
}

/// <summary>
/// <b>Originator</b> — редактор карточки объекта недвижимости. Умеет сохранить
/// своё состояние в снимок и восстановиться по снимку; устройство снимка
/// наружу не раскрывает, поэтому правки можно откатывать, не давая никому
/// доступ к полям объекта напрямую.
/// </summary>
public sealed class ObjectEditor
{
    /// <summary>Редактируемый объект ядра.</summary>
    public RealEstateObject Target { get; }

    public ObjectEditor(RealEstateObject target) => Target = target;

    /// <summary>Создать снимок текущего состояния (вызывается перед правкой).</summary>
    public EditorMemento SaveSnapshot(string label) => new(label, Target);

    /// <summary>Восстановить состояние из снимка.</summary>
    public void Restore(EditorMemento snapshot) => snapshot.ApplyTo(Target);
}

/// <summary>
/// <b>Caretaker</b> — история правок: хранит снимки и выдаёт их для Undo/Redo,
/// не имея доступа к их содержимому. Ограничивает глубину истории, вытесняя
/// самые старые снимки; новая правка сбрасывает ветку Redo.
/// </summary>
public sealed class SnapshotHistory
{
    private readonly List<EditorMemento> _undo = [];   // снимки для отката (последний — вершина)
    private readonly List<EditorMemento> _redo = [];   // снимки для повтора после Undo

    /// <summary>Максимальная глубина истории Undo.</summary>
    public int MaxDepth { get; }

    /// <summary>Сколько снимков доступно для Undo.</summary>
    public int Count => _undo.Count;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Последний вытесненный снимок (история переполнилась); сбрасывается при каждом Push.</summary>
    public EditorMemento? LastEvicted { get; private set; }

    public SnapshotHistory(int maxDepth = 10) => MaxDepth = maxDepth;

    /// <summary>Положить снимок в историю перед новой правкой.</summary>
    public void Push(EditorMemento snapshot)
    {
        LastEvicted = null;
        _undo.Add(snapshot);
        _redo.Clear();
        if (_undo.Count > MaxDepth)
        {
            LastEvicted = _undo[0];
            _undo.RemoveAt(0);
        }
    }

    /// <summary>Откат: вернуть снимок состояния до последней правки.</summary>
    public EditorMemento? Undo()
    {
        if (!CanUndo) return null;
        var snapshot = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add(snapshot);
        return snapshot;
    }

    /// <summary>Повтор: вернуть снимок, откат которого был отменён Undo.</summary>
    public EditorMemento? Redo()
    {
        if (!CanRedo) return null;
        var snapshot = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add(snapshot);
        return snapshot;
    }

    /// <summary>Хронология истории Undo — от старых снимков к новым.</summary>
    public IReadOnlyList<string> Trace() => _undo.Select(m => m.ToString()).ToList();
}
