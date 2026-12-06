using labs.Core;

namespace labs.Lab10_ObserverState;

/// <summary>
/// ConcreteState «Черновик»: объект готовится к публикации.
/// Разрешены правка цены и публикация.
/// </summary>
public sealed class DraftState : ObjectState
{
    public static DraftState Instance { get; } = new();
    private DraftState() { }

    public override string Name => "Черновик";
    public override ObjectStatus StatusValue => ObjectStatus.Draft;

    public override void Publish(RealEstateContext ctx) =>
        ctx.TransitionTo(PublishedState.Instance, EstateEventType.Published, "объект опубликован");

    public override void ChangePrice(RealEstateContext ctx, decimal newPrice) =>
        ctx.ChangePriceInternal(newPrice);
}

/// <summary>
/// ConcreteState «Опубликовано»: объект в продаже.
/// Разрешены бронирование, архивация и правка цены.
/// </summary>
public sealed class PublishedState : ObjectState
{
    public static PublishedState Instance { get; } = new();
    private PublishedState() { }

    public override string Name => "Опубликовано";
    public override ObjectStatus StatusValue => ObjectStatus.Published;

    public override void Reserve(RealEstateContext ctx) =>
        ctx.TransitionTo(ReservedState.Instance, EstateEventType.Reserved, "объект забронирован покупателем");

    public override void Archive(RealEstateContext ctx) =>
        ctx.TransitionTo(ArchivedState.Instance, EstateEventType.Archived, "объект снят с публикации");

    public override void ChangePrice(RealEstateContext ctx, decimal newPrice) =>
        ctx.ChangePriceInternal(newPrice);
}

/// <summary>
/// ConcreteState «Забронирован»: объект закреплён за покупателем.
/// Разрешены продажа и снятие брони.
/// </summary>
public sealed class ReservedState : ObjectState
{
    public static ReservedState Instance { get; } = new();
    private ReservedState() { }

    public override string Name => "Забронирован";
    public override ObjectStatus StatusValue => ObjectStatus.Reserved;

    public override void Sell(RealEstateContext ctx) =>
        ctx.TransitionTo(SoldState.Instance, EstateEventType.Sold, "сделка завершена, объект продан");

    public override void ReleaseReservation(RealEstateContext ctx) =>
        ctx.TransitionTo(PublishedState.Instance, EstateEventType.ReservationReleased, "бронь снята, объект снова в продаже");
}

/// <summary>
/// ConcreteState «Продан»: сделка закрыта. Разрешена только архивация.
/// </summary>
public sealed class SoldState : ObjectState
{
    public static SoldState Instance { get; } = new();
    private SoldState() { }

    public override string Name => "Продан";
    public override ObjectStatus StatusValue => ObjectStatus.Sold;

    public override void Archive(RealEstateContext ctx) =>
        ctx.TransitionTo(ArchivedState.Instance, EstateEventType.Archived, "сделка закрыта, объект отправлен в архив");
}

/// <summary>
/// ConcreteState «Архив»: терминальное состояние.
/// Разрешён только возврат в работу (Unarchive → черновик).
/// </summary>
public sealed class ArchivedState : ObjectState
{
    public static ArchivedState Instance { get; } = new();
    private ArchivedState() { }

    public override string Name => "Архив";
    public override ObjectStatus StatusValue => ObjectStatus.Archived;

    public override void Unarchive(RealEstateContext ctx) =>
        ctx.TransitionTo(DraftState.Instance, EstateEventType.Unarchived, "объект возвращён в работу как черновик");
}
