using labs.Core;

namespace labs.Lab10_ObserverState;

/// <summary>
/// Самодостаточная демонстрация лабораторной 10: Observer — подписчики доски
/// объявлений получают уведомления при изменении данных; State — машина
/// состояний жизненного цикла объекта Draft → Published → Reserved → Sold → Archived.
/// </summary>
public static class Lab10Demo
{
    private const string ClientSettlement = "Казань";
    private const decimal ClientBudget = 12_000_000m;

    public static void Run()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 10: Наблюдатель (Observer) + Состояние (State)                         ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        var data = SeedData.GenerateObjects(); // 120 объектов, фиксированный seed 42
        Console.WriteLine(
            $"Источник: SeedData — {data.Count} объектов, {SeedData.Categories().Count} категорий, " +
            $"{SeedData.Settlements().Count} населённых пунктов (фиксированный seed 42).");
        Console.WriteLine();

        ObserverPart(data);
        StatePart(data);
        CombinedPart(data);

        Console.WriteLine("Вывод: State инкапсулирует жизненный цикл статуса — каждое состояние само решает, какие");
        Console.WriteLine("действия разрешены и куда ведёт переход, поэтому недопустимые операции отклоняются явно,");
        Console.WriteLine("а не ветвлением if по enum в клиентском коде. Observer рассылает уведомления об изменении");
        Console.WriteLine("данных всем подписчикам, не зная их конкретных типов: аудит, клиентская подписка и");
        Console.WriteLine("статистика реагируют на одни и те же события по-разному и подключаются/отключаются на лету.");
        Console.WriteLine("Вместе: каждый переход состояний — событие, которое субъект автоматически доставляет");
        Console.WriteLine("наблюдателям, а состав наблюдателей не влияет на саму машину состояний.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 1. Observer: подписка, реакции, отписка
    // ------------------------------------------------------------------
    private static void ObserverPart(List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. OBSERVER: подписчики доски объявлений получают уведомления");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var board = new EstatePublisher("Доска объявлений агентства");
        var audit = new AuditLogObserver("Журнал аудита");
        var client = new SubscriberAlertObserver(
            $"Клиент Петров ({ClientSettlement}, бюджет до {ClientBudget:N0} ₽)",
            ClientSettlement, ClientBudget);
        var stats = new StatisticsObserver("Сборщик статистики");
        board.Attach(audit);
        board.Attach(client);
        board.Attach(stats);
        Console.WriteLine("Подписчики доски: журнал аудита (фиксирует всё), клиент (только публикации по своим");
        Console.WriteLine("критериям), сборщик статистики (счётчики по типам событий).");
        Console.WriteLine();

        var lot = data.First(o => o.Settlement.Name == ClientSettlement && o.Price <= ClientBudget);
        Console.WriteLine($"Событие 1: публикация «{lot.Title}» ({ClientSettlement}, {lot.Price:N0} ₽) —");
        Console.WriteLine("объект попадает в бюджет клиента: срабатывают все три наблюдателя.");
        board.Announce(EstateEventType.Published, lot,
            $"«{lot.Title}»: новый объект в продаже ({lot.Settlement.Name}, {lot.Price:N0} ₽)");
        PrintSubscribers(board, audit, client, stats);

        Console.WriteLine($"Событие 2: изменение цены «{lot.Title}» — клиент НЕ оповещён (подписан только");
        Console.WriteLine("на публикации), аудит и статистика сработали как обычно.");
        board.Announce(EstateEventType.PriceChanged, lot, $"«{lot.Title}»: цена пересмотрена продавцом");
        PrintSubscribers(board, audit, client, stats);

        Console.WriteLine("Событие 3: сборщик статистики отписан (Detach), затем объект забронирован —");
        Console.WriteLine("счётчики не изменились, журнал аудита пополнился.");
        board.Detach(stats);
        board.Announce(EstateEventType.Reserved, lot, $"«{lot.Title}»: объект забронирован покупателем");
        PrintSubscribers(board, audit, client, stats);

        Console.WriteLine("Итог части: одно изменение данных — много получателей; состав подписчиков меняется");
        Console.WriteLine("на лету, и субъект не знает о них ничего, кроме интерфейса INotificationObserver.");
        Console.WriteLine();
    }

    private static void PrintSubscribers(
        EstatePublisher board,
        AuditLogObserver audit,
        SubscriberAlertObserver client,
        StatisticsObserver stats)
    {
        Console.WriteLine("   Состояние подписчиков после рассылки:");
        foreach (var line in audit.Log)
            Console.WriteLine($"     • аудит:    {line}");
        foreach (var alert in client.Alerts)
            Console.WriteLine($"     • клиент:   {alert}");
        Console.WriteLine($"     • статистика: {stats.Summary()}");
        Console.WriteLine($"   Подписчиков на доске: {board.ObserverCount}.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. State: жизненный цикл и запрещённые переходы
    // ------------------------------------------------------------------
    private static void StatePart(List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. STATE: машина состояний Draft → Published → … → Archived");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // Доска без подписчиков: State работает и без Observer — паттерны независимы.
        var silent = new EstatePublisher("Доска без подписчиков");
        Console.WriteLine("Доска без наблюдателей (ObserverCount = 0): переходы состояний работают автономно.");
        Console.WriteLine();

        var deal = data.First(o => o.Status == ObjectStatus.Draft);
        var ctx = new RealEstateContext(deal, silent);
        Console.WriteLine($"Сценарий А — полный жизненный цикл «{deal.Title}» ({deal.Settlement.Name}):");
        Console.WriteLine("Publish → Reserve → Sell → Archive → Unarchive → Publish.");
        ctx.Publish();
        ctx.Reserve();
        ctx.Sell();
        ctx.Archive();
        ctx.Unarchive();
        ctx.Publish();
        PrintHistory(ctx, "   ");
        Console.WriteLine();

        var stubborn = data.Where(o => o.Status == ObjectStatus.Draft).ElementAt(1);
        var guarded = new RealEstateContext(stubborn, silent);
        Console.WriteLine($"Сценарий Б — запрещённые переходы для «{stubborn.Title}»:");
        Console.WriteLine("попытки: Sell и Reserve из черновика; повторный Publish; Sell без брони.");
        guarded.Sell();
        guarded.Reserve();
        guarded.Publish();
        guarded.Publish();
        guarded.Sell();
        PrintHistory(guarded, "   ");
        Console.WriteLine($"Итог сценария Б: состояние = {guarded.State.Name} (ObjectStatus.{guarded.Item.Status}) —");
        Console.WriteLine("недопустимые операции отклонены, объект остался в корректном состоянии.");
        Console.WriteLine();
    }

    private static void PrintHistory(RealEstateContext ctx, string indent)
    {
        Console.WriteLine($"{indent}История объекта «{ctx.Item.Title}»:");
        foreach (var line in ctx.History)
            Console.WriteLine($"{indent}  • {line}");
        Console.WriteLine($"{indent}Текущее состояние: {ctx.State.Name} (ObjectStatus.{ctx.Item.Status}).");
    }

    // ------------------------------------------------------------------
    //  Часть 3. Интеграция: переходы состояний порождают события
    // ------------------------------------------------------------------
    private static void CombinedPart(List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 3. ИНТЕГРАЦИЯ: переходы состояний порождают события наблюдателей");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var board = new EstatePublisher("Доска объявлений агентства");
        var audit = new AuditLogObserver("Журнал аудита");
        var client = new SubscriberAlertObserver(
            $"Клиент Петров ({ClientSettlement}, бюджет до {ClientBudget:N0} ₽)",
            ClientSettlement, ClientBudget);
        var stats = new StatisticsObserver("Сборщик статистики");
        board.Attach(audit);
        board.Attach(client);
        board.Attach(stats);

        var drafts = data.Where(o => o.Status == ObjectStatus.Draft).ToList();

        Console.WriteLine("Объект 1: Draft → (снижение цены) → Published → Reserved → Sold → Archived.");
        var first = drafts.First(o => o.Settlement.Name == ClientSettlement && o.Price <= ClientBudget);
        var c1 = new RealEstateContext(first, board);
        c1.ChangePrice(Math.Round(first.Price * 0.9m));
        c1.Publish();
        c1.Reserve();
        c1.Sell();
        c1.Archive();

        Console.WriteLine("Объект 2: Draft → Published → Reserved → (снятие брони) → Published.");
        var second = drafts.First(o => !ReferenceEquals(o, first));
        var c2 = new RealEstateContext(second, board);
        c2.Publish();
        c2.Reserve();
        c2.ReleaseReservation();

        Console.WriteLine("Объект 3: попытка продать черновик (отклонено) → Published → Archived.");
        var third = drafts.First(o => !ReferenceEquals(o, first) && !ReferenceEquals(o, second));
        var c3 = new RealEstateContext(third, board);
        c3.Sell();
        c3.Publish();
        c3.Archive();
        Console.WriteLine();

        Console.WriteLine("Итоги интеграции — один поток событий обработан тремя независимыми наблюдателями:");
        Console.WriteLine($"   • статистика: {stats.Summary()};");
        Console.WriteLine("   • оповещения клиента:");
        if (client.Alerts.Count == 0)
            Console.WriteLine("       – (объектов по критериям клиента не публиковалось)");
        foreach (var alert in client.Alerts)
            Console.WriteLine($"       – {alert}");
        Console.WriteLine("   • журнал аудита (все события в порядке поступления):");
        foreach (var line in audit.Log)
            Console.WriteLine($"       – {line}");
        Console.WriteLine();

        Console.WriteLine("Итоговые состояния обработанных объектов:");
        foreach (var ctx in new[] { c1, c2, c3 })
            Console.WriteLine($"   • {ctx.Item.Title}: {ctx.State.Name} (ObjectStatus.{ctx.Item.Status}).");
        Console.WriteLine();

        Console.WriteLine("Итог части: RealEstateContext делегирует операции текущему состоянию; каждый фактический");
        Console.WriteLine("переход и каждое отклонение публикуются наблюдателям автоматически — связка State + Observer");
        Console.WriteLine("даёт полный журнал жизненного цикла, расширяемый без правки существующего кода.");
        Console.WriteLine();
    }
}
