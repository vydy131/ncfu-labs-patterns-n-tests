using labs.Core;

namespace labs.Lab07_CommandIterator;

/// <summary>
/// <b>Command</b> (Команда) — интерфейс операции над объектами недвижимости:
/// знает, как выполнить изменение и как откатить его обратно.
/// Инкапсулирует вызов операции в объекте, поэтому историю изменений можно
/// хранить в стеке, а откат (undo) и повтор (redo) — выполнять без знания
/// деталей операций клиентом.
/// </summary>
public interface IUndoableCommand
{
    /// <summary>Человекочитаемое имя операции для журнала истории.</summary>
    string Name { get; }

    /// <summary>Выполняет операцию над получателем (Receiver).</summary>
    void Execute();

    /// <summary>Откатывает выполненную операцию, восстанавливая прежнее состояние.</summary>
    void Undo();
}

/// <summary>
/// <b>ConcreteCommand «Добавить»</b>: помещает новый объект недвижимости в
/// коллекцию-получатель. <see cref="Undo"/> удаляет его обратно.
/// Позиция вставки запоминается, но не критична: объект ищется по своему
/// <see cref="RealEstateObject.Id"/>, поэтому команда корректна при любом
/// состоянии коллекции.
/// </summary>
public sealed class AddCommand : IUndoableCommand
{
    private readonly RealEstateCollection _receiver;
    private readonly RealEstateObject _item;

    /// <summary>Создаёт команду добавления; сам объект пока не вставляется.</summary>
    public AddCommand(RealEstateCollection receiver, RealEstateObject item)
    {
        _receiver = receiver;
        _item = item;
    }

    public string Name => $"Add    : {_item.Title}";

    public void Execute()
    {
        _receiver.Add(_item);
    }

    public void Undo()
    {
        var index = _receiver.IndexOf(_item.Id);
        if (index >= 0)
            _receiver.RemoveAt(index);
    }
}

/// <summary>
/// <b>ConcreteCommand «Редактировать»</b>: изменяет цену и/или статус объекта.
/// Перед применением команда снимает снимок прежних значений (встроенный
/// мини-Memento), поэтому <see cref="Undo"/> восстанавливает их точно.
/// Аргументы <c>null</c> означают «это поле не трогаем».
/// </summary>
public sealed class EditCommand : IUndoableCommand
{
    /// <summary>Снимок изменяемых полей на момент Execute.</summary>
    private sealed record Snapshot(decimal Price, ObjectStatus Status);

    private readonly RealEstateCollection _receiver;
    private readonly Guid _targetId;
    private readonly decimal? _newPrice;
    private readonly ObjectStatus? _newStatus;
    private readonly string _targetTitle;
    private Snapshot? _before;

    public EditCommand(
        RealEstateCollection receiver,
        Guid targetId,
        decimal? newPrice = null,
        ObjectStatus? newStatus = null)
    {
        _receiver = receiver;
        _targetId = targetId;
        _newPrice = newPrice;
        _newStatus = newStatus;
        _targetTitle = receiver.Find(targetId)?.Title ?? targetId.ToString();
    }

    public string Name
    {
        get
        {
            var what = new List<string>();
            if (_newPrice is { } p) what.Add($"цена {p:N0} ₽");
            if (_newStatus is { } s) what.Add($"статус {s}");
            return $"Edit   : {_targetTitle} → {string.Join(", ", what)}";
        }
    }

    public void Execute()
    {
        var target = _receiver.Find(_targetId)
            ?? throw new InvalidOperationException(
                $"EditCommand: объект {_targetTitle} не найден в коллекции.");

        _before = new Snapshot(target.Price, target.Status);
        if (_newPrice is { } price) target.Price = price;
        if (_newStatus is { } status) target.Status = status;
    }

    public void Undo()
    {
        if (_before is not { } snapshot)
            return; // Undo без Execute — нечего откатывать.

        if (_receiver.Find(_targetId) is not { } target)
            return; // объект удалён другой командой — редактирование не восстановить.

        target.Price = snapshot.Price;
        target.Status = snapshot.Status;
    }
}

/// <summary>
/// <b>ConcreteCommand «Удалить»</b>: удаляет объект из коллекции.
/// Перед удалением команда запоминает и сам объект, и его позицию, поэтому
/// <see cref="Undo"/> вставляет объект ровно на прежнее место.
/// </summary>
public sealed class DeleteCommand : IUndoableCommand
{
    private readonly RealEstateCollection _receiver;
    private readonly Guid _targetId;
    private readonly string _targetTitle;
    private int _removedIndex = -1;
    private RealEstateObject? _removed;

    public DeleteCommand(RealEstateCollection receiver, Guid targetId)
    {
        _receiver = receiver;
        _targetId = targetId;
        _targetTitle = receiver.Find(targetId)?.Title ?? targetId.ToString();
    }

    public string Name => $"Delete : {_targetTitle}";

    public void Execute()
    {
        _removedIndex = _receiver.IndexOf(_targetId);
        if (_removedIndex < 0)
            throw new InvalidOperationException(
                $"DeleteCommand: объект {_targetTitle} не найден в коллекции.");

        _removed = _receiver.RemoveAt(_removedIndex);
    }

    public void Undo()
    {
        if (_removed is null)
            return; // Undo без Execute — нечего откатывать.

        // Вставляем на прежнюю позицию (защита от выхода за границы).
        _receiver.Insert(Math.Clamp(_removedIndex, 0, _receiver.Count), _removed);
        _removed = null;
    }
}

/// <summary>
/// <b>Invoker</b> (Инициатор) — единственная точка выполнения команд.
/// Хранит историю выполнения в двух стеках (undo/redo), ведёт журнал операций
/// и счётчики. Клиент и получатель не знают друг о друге: инициатор работает
/// только с интерфейсом <see cref="IUndoableCommand"/>.
/// </summary>
public sealed class CommandInvoker
{
    private readonly Stack<IUndoableCommand> _undoStack = new();
    private readonly Stack<IUndoableCommand> _redoStack = new();
    private readonly List<string> _log = [];

    /// <summary>Сколько команд было выполнено (без учёта redo).</summary>
    public int ExecutedCount { get; private set; }

    /// <summary>Сколько раз вызывался undo.</summary>
    public int UndoneCount { get; private set; }

    /// <summary>Сколько раз вызывался redo.</summary>
    public int RedoneCount { get; private set; }

    /// <summary>Журнал операций в хронологическом порядке.</summary>
    public IReadOnlyList<string> Log => _log;

    /// <summary>Есть ли команды, которые можно откатить.</summary>
    public bool CanUndo => _undoStack.Count > 0;

    /// <summary>Есть ли команды, которые можно повторить.</summary>
    public bool CanRedo => _redoStack.Count > 0;

    /// <summary>
    /// Выполняет команду, кладёт её в стек undo и очищает стек redo:
    /// после новой операции «повторить» старые откаты уже невозможны.
    /// </summary>
    public void Execute(IUndoableCommand command)
    {
        command.Execute();
        _undoStack.Push(command);
        _redoStack.Clear();
        ExecutedCount++;
        _log.Add($"EXEC  {command.Name}");
    }

    /// <summary>Откатывает последнюю выполненную команду.</summary>
    public bool Undo()
    {
        if (!CanUndo)
            return false;

        var command = _undoStack.Pop();
        command.Undo();
        _redoStack.Push(command);
        UndoneCount++;
        _log.Add($"UNDO  {command.Name}");
        return true;
    }

    /// <summary>Повторяет последнюю откатенную команду.</summary>
    public bool Redo()
    {
        if (!CanRedo)
            return false;

        var command = _redoStack.Pop();
        command.Execute();
        _undoStack.Push(command);
        RedoneCount++;
        _log.Add($"REDO  {command.Name}");
        return true;
    }
}
