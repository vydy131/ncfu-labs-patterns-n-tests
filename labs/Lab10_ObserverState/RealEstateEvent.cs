using labs.Core;

namespace labs.Lab10_ObserverState;

/// <summary>Тип события жизненного цикла объекта недвижимости.</summary>
public enum EstateEventType
{
    Published,
    Reserved,
    ReservationReleased,
    Sold,
    Archived,
    Unarchived,
    PriceChanged,
    Rejected,
}

/// <summary>
/// Уведомление об изменении данных: субъект (<see cref="EstatePublisher"/>)
/// создаёт его и рассылает наблюдателям через <see cref="INotificationObserver.OnEvent"/>.
/// </summary>
public sealed record RealEstateEvent(
    EstateEventType Type,
    RealEstateObject Item,
    string Message,
    DateTime Moment)
{
    public override string ToString() => $"{Moment:HH:mm:ss}  {Type,-19}  {Message}";
}
