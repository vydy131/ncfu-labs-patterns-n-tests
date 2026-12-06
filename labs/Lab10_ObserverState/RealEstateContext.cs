using labs.Core;

namespace labs.Lab10_ObserverState;

/// <summary>
/// Context машины состояний: хранит доменный объект и текущее состояние и
/// делегирует ему операции жизненного цикла. При каждом фактическом переходе
/// синхронизирует <see cref="RealEstateObject.Status"/> и публикует событие
/// наблюдателям через <see cref="EstatePublisher"/> — так State и Observer
/// работают в связке. Запрещённые действия фиксируются и отклоняются явно.
/// </summary>
public sealed class RealEstateContext
{
    private readonly EstatePublisher _publisher;
    private readonly List<string> _history = [];

    /// <summary>Доменный объект, чей статус управляется машиной состояний.</summary>
    public RealEstateObject Item { get; }

    /// <summary>Текущее состояние.</summary>
    public ObjectState State { get; private set; }

    /// <summary>Хронология переходов и отклонённых действий.</summary>
    public IReadOnlyList<string> History => _history;

    public RealEstateContext(RealEstateObject item, EstatePublisher publisher)
    {
        Item = item;
        _publisher = publisher;
        State = DraftState.Instance;
        Item.Status = State.StatusValue;
        _history.Add($"[{State.Name}] объект принят в работу, статус = {Item.Status}.");
    }

    public void Publish() => State.Publish(this);

    public void Reserve() => State.Reserve(this);

    public void ReleaseReservation() => State.ReleaseReservation(this);

    public void Sell() => State.Sell(this);

    public void Archive() => State.Archive(this);

    public void Unarchive() => State.Unarchive(this);

    public void ChangePrice(decimal newPrice) => State.ChangePrice(this, newPrice);

    internal void TransitionTo(ObjectState next, EstateEventType type, string reason)
    {
        var prev = State;
        State = next;
        Item.Status = next.StatusValue;
        _history.Add($"[{prev.Name} → {next.Name}] {reason}, статус = {Item.Status}.");
        _publisher.Announce(type, Item, $"«{Item.Title}»: {prev.Name} → {next.Name} — {reason}");
    }

    internal void Reject(ObjectState from, string action)
    {
        _history.Add($"[{from.Name}] действие «{action}» запрещено.");
        _publisher.Announce(EstateEventType.Rejected, Item,
            $"«{Item.Title}»: действие «{action}» из состояния «{from.Name}» отклонено");
    }

    internal void ChangePriceInternal(decimal newPrice)
    {
        var old = Item.Price;
        Item.Price = newPrice;
        _history.Add($"[{State.Name}] цена {old:N0} ₽ → {newPrice:N0} ₽.");
        _publisher.Announce(EstateEventType.PriceChanged, Item,
            $"«{Item.Title}»: цена изменена {old:N0} ₽ → {newPrice:N0} ₽");
    }
}
