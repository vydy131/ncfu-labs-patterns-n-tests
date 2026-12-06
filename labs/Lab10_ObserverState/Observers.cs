namespace labs.Lab10_ObserverState;

/// <summary>
/// ConcreteObserver: журнал аудита. Реагирует на каждое событие без фильтрации —
/// ведёт полный хронологический список изменений данных.
/// </summary>
public sealed class AuditLogObserver : INotificationObserver
{
    private readonly List<string> _log = [];

    public string Name { get; }

    public AuditLogObserver(string name) => Name = name;

    /// <summary>Накопленные записи журнала.</summary>
    public IReadOnlyList<string> Log => _log;

    public void OnEvent(RealEstateEvent e) =>
        _log.Add($"{e.Moment:HH:mm:ss}  {e.Type,-19}  {e.Message}");
}

/// <summary>
/// ConcreteObserver: клиент-подписчик. Реагирует только на публикации объектов
/// в интересующем населённом пункте и в рамках бюджета — наблюдатель сам решает,
/// какие события для него значимы (классическая свобода ConcreteObserver).
/// </summary>
public sealed class SubscriberAlertObserver : INotificationObserver
{
    private readonly string _settlement;
    private readonly decimal _maxBudget;
    private readonly List<string> _alerts = [];

    public string Name { get; }

    public SubscriberAlertObserver(string name, string settlement, decimal maxBudget)
    {
        Name = name;
        _settlement = settlement;
        _maxBudget = maxBudget;
    }

    /// <summary>Оповещения о подходящих объектах.</summary>
    public IReadOnlyList<string> Alerts => _alerts;

    public void OnEvent(RealEstateEvent e)
    {
        if (e.Type == EstateEventType.Published &&
            e.Item.Settlement.Name == _settlement &&
            e.Item.Price <= _maxBudget)
        {
            _alerts.Add(
                $"{e.Item.Title} — {e.Item.Settlement.Name}, {e.Item.Area:F0} м², " +
                $"{e.Item.Rooms} комн., {e.Item.Price:N0} ₽, {e.Item.Address}");
        }
    }
}

/// <summary>
/// ConcreteObserver: аналитика. Копит счётчики событий по типам,
/// не мешая остальным наблюдателям.
/// </summary>
public sealed class StatisticsObserver : INotificationObserver
{
    private readonly Dictionary<EstateEventType, int> _counts = [];

    public string Name { get; }

    public StatisticsObserver(string name) => Name = name;

    public void OnEvent(RealEstateEvent e) =>
        _counts[e.Type] = _counts.GetValueOrDefault(e.Type) + 1;

    /// <summary>Сводка «тип события = число» по всем полученным событиям.</summary>
    public string Summary() =>
        _counts.Count == 0
            ? "событий не зафиксировано"
            : string.Join("; ", Enum.GetValues<EstateEventType>()
                .Where(t => _counts.TryGetValue(t, out var n) && n > 0)
                .Select(t => $"{t} = {_counts[t]}"));
}
