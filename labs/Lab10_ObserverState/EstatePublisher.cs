using labs.Core;

namespace labs.Lab10_ObserverState;

/// <summary>
/// Subject: доска объявлений агентства недвижимости. Хранит список подписчиков
/// и рассылает им события при изменении данных. О наблюдателях субъект знает
/// только через интерфейс <see cref="INotificationObserver"/> — конкретные типы
/// ему неизвестны, состав подписчиков меняется на лету (Attach/Detach).
/// </summary>
public sealed class EstatePublisher
{
    private readonly List<INotificationObserver> _observers = [];

    public string Title { get; }

    public EstatePublisher(string title) => Title = title;

    /// <summary>Текущее число подписчиков.</summary>
    public int ObserverCount => _observers.Count;

    /// <summary>Подписать наблюдателя (повторная подписка игнорируется).</summary>
    public void Attach(INotificationObserver observer)
    {
        if (!_observers.Contains(observer))
            _observers.Add(observer);
    }

    /// <summary>Отписать наблюдателя.</summary>
    public bool Detach(INotificationObserver observer) => _observers.Remove(observer);

    /// <summary>Создаёт событие и рассылает его всем текущим подписчикам.</summary>
    public RealEstateEvent Announce(EstateEventType type, RealEstateObject item, string message)
    {
        var e = new RealEstateEvent(type, item, message, DateTime.Now);
        foreach (var observer in _observers.ToArray())
            observer.OnEvent(e);
        return e;
    }
}
