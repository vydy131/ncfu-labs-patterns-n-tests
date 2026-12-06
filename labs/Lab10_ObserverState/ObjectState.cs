using labs.Core;

namespace labs.Lab10_ObserverState;

/// <summary>
/// State: абстрактное состояние объекта недвижимости. Каждое состояние само
/// решает, какие операции жизненного цикла в нём допустимы, и само назначает
/// следующее состояние — переходы инкапсулированы в состояниях, а не размазаны
/// по клиентскому коду ветвлениями по enum.
/// По умолчанию любая операция запрещена: конкретное состояние переопределяет
/// только разрешённые действия.
/// </summary>
public abstract class ObjectState
{
    /// <summary>Человекочитаемое имя состояния (для журналов и демонстрации).</summary>
    public abstract string Name { get; }

    /// <summary>Соответствующий статус доменного объекта labs.Core.</summary>
    public abstract ObjectStatus StatusValue { get; }

    public virtual void Publish(RealEstateContext ctx) => ctx.Reject(this, "публикация");

    public virtual void Reserve(RealEstateContext ctx) => ctx.Reject(this, "бронирование");

    public virtual void ReleaseReservation(RealEstateContext ctx) => ctx.Reject(this, "снятие брони");

    public virtual void Sell(RealEstateContext ctx) => ctx.Reject(this, "продажа");

    public virtual void Archive(RealEstateContext ctx) => ctx.Reject(this, "архивация");

    public virtual void Unarchive(RealEstateContext ctx) => ctx.Reject(this, "возврат в работу");

    public virtual void ChangePrice(RealEstateContext ctx, decimal newPrice) =>
        ctx.Reject(this, "изменение цены");
}
