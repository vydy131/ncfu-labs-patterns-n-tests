using labs.Core;
using labs.Lab10_ObserverState;
using Xunit;

namespace labs.Tests.TestLab01_BlackWhiteBox;

/// <summary>Операция жизненного цикла для таблицы решений state-машины.</summary>
public enum LifecycleAction
{
    Publish,
    Reserve,
    ReleaseReservation,
    Sell,
    Archive,
    Unarchive,
    ChangePrice,
}

/// <summary>
/// БЕЛЫЙ ЯЩИК: покрытие ветвей state-машины статуса (Lab10_ObserverState).
/// Каждая строка таблицы решений «состояние × операция» (5 состояний × 7
/// операций = 35 ветвей) покрывает либо разрешённый переход
/// (<see cref="RealEstateContext.TransitionTo"/>), либо запрещённое действие
/// (<see cref="RealEstateContext.Reject"/>), либо правку цены
/// (<see cref="RealEstateContext.ChangePriceInternal"/>).
/// Тесты опираются на знание внутренней структуры: конкретные состояния
/// переопределяют только разрешённые операции, базовый класс всё отклоняет.
/// </summary>
public sealed class WhiteBox_StateMachineTests
{
    private const decimal OldPrice = 5_000_000m;
    private const decimal NewPrice = 7_000_000m;

    /// <summary>Тестовый наблюдатель: запоминает все события субъекта.</summary>
    private sealed class RecordingObserver : INotificationObserver
    {
        public string Name => "Тест-рекордер";
        public List<RealEstateEvent> Events { get; } = [];
        public void OnEvent(RealEstateEvent e) => Events.Add(e);
        public void Clear() => Events.Clear();
    }

    /// <summary>Контекст, доведённый до заданного состояния разрешённым маршрутом.</summary>
    private static (RealEstateContext Ctx, RecordingObserver Recorder) CreateDrivenTo(ObjectStatus target)
    {
        var item = Fixtures.Obj("Тестовый объект", price: OldPrice, area: 50, rooms: 2,
            status: ObjectStatus.Published);
        var publisher = new EstatePublisher("Тестовая доска объявлений");
        var recorder = new RecordingObserver();
        publisher.Attach(recorder);

        var ctx = new RealEstateContext(item, publisher);

        switch (target)
        {
            case ObjectStatus.Draft:
                break;
            case ObjectStatus.Published:
                ctx.Publish();
                break;
            case ObjectStatus.Reserved:
                ctx.Publish();
                ctx.Reserve();
                break;
            case ObjectStatus.Sold:
                ctx.Publish();
                ctx.Reserve();
                ctx.Sell();
                break;
            case ObjectStatus.Archived:
                ctx.Publish();
                ctx.Archive();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(target), target, "Неизвестный статус");
        }

        return (ctx, recorder);
    }

    private static void Apply(RealEstateContext ctx, LifecycleAction action)
    {
        switch (action)
        {
            case LifecycleAction.Publish: ctx.Publish(); break;
            case LifecycleAction.Reserve: ctx.Reserve(); break;
            case LifecycleAction.ReleaseReservation: ctx.ReleaseReservation(); break;
            case LifecycleAction.Sell: ctx.Sell(); break;
            case LifecycleAction.Archive: ctx.Archive(); break;
            case LifecycleAction.Unarchive: ctx.Unarchive(); break;
            case LifecycleAction.ChangePrice: ctx.ChangePrice(NewPrice); break;
            default: throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }
    }

    /// <summary>
    /// Таблица решений: все 35 ветвей «начальное состояние × операция».
    /// expectedEndStatus — итоговый статус; expectedEvent — тип последнего
    /// события (Rejected для запрещённых операций).
    /// </summary>
    public static TheoryData<ObjectStatus, LifecycleAction, ObjectStatus, EstateEventType> DecisionTable() => new()
    {
        // --- Черновик: разрешены Publish и ChangePrice ---
        { ObjectStatus.Draft, LifecycleAction.Publish, ObjectStatus.Published, EstateEventType.Published },
        { ObjectStatus.Draft, LifecycleAction.ChangePrice, ObjectStatus.Draft, EstateEventType.PriceChanged },
        { ObjectStatus.Draft, LifecycleAction.Reserve, ObjectStatus.Draft, EstateEventType.Rejected },
        { ObjectStatus.Draft, LifecycleAction.ReleaseReservation, ObjectStatus.Draft, EstateEventType.Rejected },
        { ObjectStatus.Draft, LifecycleAction.Sell, ObjectStatus.Draft, EstateEventType.Rejected },
        { ObjectStatus.Draft, LifecycleAction.Archive, ObjectStatus.Draft, EstateEventType.Rejected },
        { ObjectStatus.Draft, LifecycleAction.Unarchive, ObjectStatus.Draft, EstateEventType.Rejected },

        // --- Опубликовано: разрешены Reserve, Archive и ChangePrice ---
        { ObjectStatus.Published, LifecycleAction.Reserve, ObjectStatus.Reserved, EstateEventType.Reserved },
        { ObjectStatus.Published, LifecycleAction.Archive, ObjectStatus.Archived, EstateEventType.Archived },
        { ObjectStatus.Published, LifecycleAction.ChangePrice, ObjectStatus.Published, EstateEventType.PriceChanged },
        { ObjectStatus.Published, LifecycleAction.Publish, ObjectStatus.Published, EstateEventType.Rejected },
        { ObjectStatus.Published, LifecycleAction.ReleaseReservation, ObjectStatus.Published, EstateEventType.Rejected },
        { ObjectStatus.Published, LifecycleAction.Sell, ObjectStatus.Published, EstateEventType.Rejected },
        { ObjectStatus.Published, LifecycleAction.Unarchive, ObjectStatus.Published, EstateEventType.Rejected },

        // --- Забронирован: разрешены Sell и ReleaseReservation ---
        { ObjectStatus.Reserved, LifecycleAction.Sell, ObjectStatus.Sold, EstateEventType.Sold },
        { ObjectStatus.Reserved, LifecycleAction.ReleaseReservation, ObjectStatus.Published, EstateEventType.ReservationReleased },
        { ObjectStatus.Reserved, LifecycleAction.Publish, ObjectStatus.Reserved, EstateEventType.Rejected },
        { ObjectStatus.Reserved, LifecycleAction.Reserve, ObjectStatus.Reserved, EstateEventType.Rejected },
        { ObjectStatus.Reserved, LifecycleAction.Archive, ObjectStatus.Reserved, EstateEventType.Rejected },
        { ObjectStatus.Reserved, LifecycleAction.Unarchive, ObjectStatus.Reserved, EstateEventType.Rejected },
        { ObjectStatus.Reserved, LifecycleAction.ChangePrice, ObjectStatus.Reserved, EstateEventType.Rejected },

        // --- Продан: разрешена только Archive ---
        { ObjectStatus.Sold, LifecycleAction.Archive, ObjectStatus.Archived, EstateEventType.Archived },
        { ObjectStatus.Sold, LifecycleAction.Publish, ObjectStatus.Sold, EstateEventType.Rejected },
        { ObjectStatus.Sold, LifecycleAction.Reserve, ObjectStatus.Sold, EstateEventType.Rejected },
        { ObjectStatus.Sold, LifecycleAction.ReleaseReservation, ObjectStatus.Sold, EstateEventType.Rejected },
        { ObjectStatus.Sold, LifecycleAction.Sell, ObjectStatus.Sold, EstateEventType.Rejected },
        { ObjectStatus.Sold, LifecycleAction.Unarchive, ObjectStatus.Sold, EstateEventType.Rejected },
        { ObjectStatus.Sold, LifecycleAction.ChangePrice, ObjectStatus.Sold, EstateEventType.Rejected },

        // --- Архив: разрешён только Unarchive (возврат в черновик) ---
        { ObjectStatus.Archived, LifecycleAction.Unarchive, ObjectStatus.Draft, EstateEventType.Unarchived },
        { ObjectStatus.Archived, LifecycleAction.Publish, ObjectStatus.Archived, EstateEventType.Rejected },
        { ObjectStatus.Archived, LifecycleAction.Reserve, ObjectStatus.Archived, EstateEventType.Rejected },
        { ObjectStatus.Archived, LifecycleAction.ReleaseReservation, ObjectStatus.Archived, EstateEventType.Rejected },
        { ObjectStatus.Archived, LifecycleAction.Sell, ObjectStatus.Archived, EstateEventType.Rejected },
        { ObjectStatus.Archived, LifecycleAction.Archive, ObjectStatus.Archived, EstateEventType.Rejected },
        { ObjectStatus.Archived, LifecycleAction.ChangePrice, ObjectStatus.Archived, EstateEventType.Rejected },
    };

    [Theory]
    [MemberData(nameof(DecisionTable))]
    public void StateMachine_DecisionTable_CoversEveryBranch(
        ObjectStatus start, LifecycleAction action, ObjectStatus expectedEnd, EstateEventType expectedEvent)
    {
        var (ctx, recorder) = CreateDrivenTo(start);
        recorder.Clear();
        var historyBefore = ctx.History.Count;

        Apply(ctx, action);

        // Итоговый статус синхронизирован и в состоянии, и в доменном объекте.
        Assert.Equal(expectedEnd, ctx.State.StatusValue);
        Assert.Equal(expectedEnd, ctx.Item.Status);
        // Последнее событие соответствует ожидаемой ветви.
        var last = recorder.Events[^1];
        Assert.Equal(expectedEvent, last.Type);
        // Ровно одна запись журнала на одну операцию.
        Assert.Equal(historyBefore + 1, ctx.History.Count);

        if (action == LifecycleAction.ChangePrice)
        {
            if (expectedEvent == EstateEventType.PriceChanged)
                Assert.Equal(NewPrice, ctx.Item.Price);   // ветвь ChangePriceInternal: цена обновлена
            else
                Assert.Equal(OldPrice, ctx.Item.Price);   // ветвь Reject: цена не тронута
        }
    }

    // ------------------------------------------------------------------
    // Покрытие отдельных ветвей, не видных из таблицы целиком
    // ------------------------------------------------------------------

    [Fact]
    public void Constructor_AlwaysStartsInDraft_AndSyncsItemStatus()
    {
        // Доменный объект создан «опубликованным», но контекст принудительно
        // начинает с Draft — ветвь инициализации конструктора.
        var item = Fixtures.Obj("Объект", price: OldPrice, area: 50, rooms: 2,
            status: ObjectStatus.Published);
        var publisher = new EstatePublisher("Доска");
        publisher.Attach(new RecordingObserver());

        var ctx = new RealEstateContext(item, publisher);

        Assert.Same(DraftState.Instance, ctx.State);
        Assert.Equal(ObjectStatus.Draft, item.Status);
        Assert.Single(ctx.History); // стартовая запись журнала
    }

    [Fact]
    public void FullLifecycle_DraftToArchived_FollowsOnlyAllowedRoute()
    {
        var (ctx, recorder) = CreateDrivenTo(ObjectStatus.Draft);

        ctx.Publish();
        ctx.Reserve();
        ctx.Sell();
        ctx.Archive();

        // Итог: архив; маршрут прошёл через все пять состояний.
        Assert.Equal(ObjectStatus.Archived, ctx.Item.Status);
        Assert.Equal(
            [EstateEventType.Published, EstateEventType.Reserved, EstateEventType.Sold, EstateEventType.Archived],
            recorder.Events.Select(e => e.Type).ToArray());
        Assert.Contains(ctx.History, h => h.Contains("Черновик → Опубликовано"));
        Assert.Contains(ctx.History, h => h.Contains("Опубликовано → Забронирован"));
        Assert.Contains(ctx.History, h => h.Contains("Забронирован → Продан"));
        Assert.Contains(ctx.History, h => h.Contains("Продан → Архив"));
    }

    [Fact]
    public void ReturnLoop_ArchivedToDraft_ThenRepublished()
    {
        var (ctx, recorder) = CreateDrivenTo(ObjectStatus.Archived);
        recorder.Clear();

        ctx.Unarchive();   // Архив → Черновик
        ctx.Publish();     // Черновик → Опубликовано (повторный цикл жизни)

        Assert.Equal(ObjectStatus.Published, ctx.Item.Status);
        Assert.Equal(
            [EstateEventType.Unarchived, EstateEventType.Published],
            recorder.Events.Select(e => e.Type).ToArray());
        Assert.Contains(ctx.History, h => h.Contains("Архив → Черновик"));
        Assert.Contains(ctx.History, h => h.Contains("Черновик → Опубликовано"));
    }

    [Fact]
    public void ChangePrice_InDraftAndPublished_UpdatesPriceAndHistory()
    {
        var (draftCtx, draftRecorder) = CreateDrivenTo(ObjectStatus.Draft);
        draftCtx.ChangePrice(6_500_000m);
        Assert.Equal(6_500_000m, draftCtx.Item.Price);
        Assert.Equal(EstateEventType.PriceChanged, draftRecorder.Events[^1].Type);
        // Ветвь ChangePriceInternal добавила запись об изменении цены.
        Assert.Contains(draftCtx.History, h => h.Contains("[Черновик]") && h.Contains("цена"));

        var (publishedCtx, publishedRecorder) = CreateDrivenTo(ObjectStatus.Published);
        publishedCtx.ChangePrice(8_000_000m);
        Assert.Equal(8_000_000m, publishedCtx.Item.Price);
        Assert.Equal(EstateEventType.PriceChanged, publishedRecorder.Events[^1].Type);
        // Состояние не изменилось: правка цены — не переход.
        Assert.Equal(ObjectStatus.Published, publishedCtx.Item.Status);
    }
}
