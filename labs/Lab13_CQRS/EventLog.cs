using labs.Core;

namespace labs.Lab13_CQRS;

/// <summary>
/// Доменное событие — атомарный факт о том, что уже произошло (имя в прошедшем времени,
/// запись неизменяема). События не содержат команд и не подлежат «отмене»: журнал — только дописывается.
/// </summary>
public interface IDomainEvent
{
    /// <summary>Имя события (тип факта), например «PriceChanged».</summary>
    string Name { get; }

    /// <summary>Идентификатор объекта недвижимости, к которому относится факт.</summary>
    Guid ObjectId { get; }

    /// <summary>Человекочитаемое описание факта для аудита.</summary>
    string Describe();
}

/// <summary>Факт: объект добавлен в каталог (ими же фиксируется начальная загрузка данных).</summary>
public sealed record ObjectAddedEvent(
    Guid ObjectId,
    string Title,
    string CategoryName,
    string SettlementName,
    string Address,
    double Area,
    int Rooms,
    decimal Price,
    ObjectStatus Status) : IDomainEvent
{
    public string Name => "ObjectAdded";

    public string Describe() =>
        $"Объект «{Title}» добавлен ({CategoryName}, {SettlementName}, {Price:N0} ₽, статус {Status}).";
}

/// <summary>Факт: у объекта изменилась цена. Событие самодостаточно: содержит и старое, и новое значение.</summary>
public sealed record PriceChangedEvent(Guid ObjectId, string Title, decimal OldPrice, decimal NewPrice)
    : IDomainEvent
{
    public string Name => "PriceChanged";

    public string Describe() => $"Цена «{Title}» изменена: {OldPrice:N0} ₽ → {NewPrice:N0} ₽.";
}

/// <summary>Факт: объект опубликован (переход статуса Draft → Published).</summary>
public sealed record ObjectPublishedEvent(Guid ObjectId, string Title) : IDomainEvent
{
    public string Name => "ObjectPublished";

    public string Describe() => $"Объект «{Title}» опубликован (Draft → Published).";
}

/// <summary>Факт: объект снят с продажи (переход статуса в Archived).</summary>
public sealed record SaleRemovedEvent(Guid ObjectId, string Title) : IDomainEvent
{
    public string Name => "SaleRemoved";

    public string Describe() => $"Объект «{Title}» снят с продажи (→ Archived).";
}

/// <summary>Факт: команда отклонена доменным правилом. Состояние не изменяет — это запись аудита.</summary>
public sealed record CommandRejectedEvent(Guid ObjectId, string CommandType, string Reason) : IDomainEvent
{
    public string Name => "CommandRejected";

    public string Describe() => $"Команда {CommandType} отклонена: {Reason}";
}

/// <summary>
/// Запись журнала — «конверт», в который упаковано событие: порядковый номер
/// (непрерывная нумерация) и момент записи. Само событие ничего не знает о журнале.
/// </summary>
public sealed record LogEntry(int Sequence, DateTimeOffset LoggedAt, IDomainEvent Event)
{
    public override string ToString() => $"#{Sequence:D3} [{LoggedAt:HH:mm:ss.fff}] {Event.Name,-15} {Event.Describe()}";
}

/// <summary>
/// Контракт журнала событий: append-only источник фактов. Сторона записи только
/// дописывает события; сторона чтения подписывается на новые записи и может
/// перестроить проекцию полным воспроизведением журнала.
/// </summary>
public interface IEventLog
{
    /// <summary>Дописать событие в конец журнала и уведомить подписчиков.</summary>
    void Append(IDomainEvent @event);

    /// <summary>Все записи журнала по порядку (снимок).</summary>
    IReadOnlyList<LogEntry> Entries { get; }

    /// <summary>Подписаться на новые записи (так проекция чтения узнаёт о фактах).</summary>
    void Subscribe(Action<LogEntry> observer);

    /// <summary>Число записей в журнале.</summary>
    int Count { get; }
}

/// <summary>
/// Простой in-memory журнал событий. Единственная операция изменения — Append:
/// запись получает следующий номер, сохраняется и рассылается подписчикам.
/// Никакие потребители не могут изменить или удалить уже записанный факт.
/// </summary>
public sealed class InMemoryEventLog : IEventLog
{
    private readonly List<LogEntry> _entries = [];
    private readonly List<Action<LogEntry>> _subscribers = [];
    private readonly object _gate = new();

    /// <inheritdoc />
    public int Count
    {
        get { lock (_gate) return _entries.Count; }
    }

    /// <inheritdoc />
    public IReadOnlyList<LogEntry> Entries
    {
        get { lock (_gate) return _entries.ToArray(); }
    }

    /// <inheritdoc />
    public void Subscribe(Action<LogEntry> observer)
    {
        _subscribers.Add(observer);
    }

    /// <inheritdoc />
    public void Append(IDomainEvent @event)
    {
        LogEntry entry;
        lock (_gate)
        {
            entry = new LogEntry(_entries.Count + 1, DateTimeOffset.Now, @event);
            _entries.Add(entry);
        }

        // Уведомление вне блокировки: подписчики (проекция чтения) применяют факт у себя.
        foreach (var subscriber in _subscribers)
            subscriber(entry);
    }
}
