using labs.Core;

namespace labs.Lab13_CQRS;

/// <summary>
/// Самодостаточная автоматическая демонстрация лабораторной 13: CQRS + простой журнал событий.
/// Сторона записи — RealEstateWriteStore и обработчики команд; сторона чтения —
/// RealEstateReadModel (проекция, построенная из событий) и обработчики запросов.
/// Обе стороны общаются с вызывающим кодом только через шину MessageBus
/// (IMediator-подобного посредника), а связаны между собой лишь журналом событий.
/// </summary>
public static class Lab13Demo
{
    public static void Run()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 13: CQRS — разделение записи (Command) и чтения (Query)                ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        Console.WriteLine("CQRS: сторона записи (команды → RealEstateWriteStore, доменные правила) отделена от");
        Console.WriteLine("стороны чтения (запросы → RealEstateReadModel, денормализованная проекция).");
        Console.WriteLine("Связь сторон — append-only журнал событий: write store дописывает факты, проекция");
        Console.WriteLine("применяет их у себя. Вызывающий код знает только сообщения и шину MessageBus");
        Console.WriteLine("(IMediator-подобного посредника), а не конкретные модели и обработчики.");
        Console.WriteLine();

        // ------------------------------------------------------------------
        //  Компоновка: журнал → проекция (подписка ДО загрузки данных) →
        //  write store (начальные данные попадают в журнал) → шина с обработчиками
        // ------------------------------------------------------------------
        var log = new InMemoryEventLog();
        var readModel = new RealEstateReadModel();
        log.Subscribe(readModel.Apply); // проекция узнаёт о каждом факте из журнала

        var seed = SeedData.GenerateObjects();
        var store = new RealEstateWriteStore(seed, SeedData.Categories(), SeedData.Settlements(), log);

        var bus = new MessageBus()
            .RegisterCommand<AddObjectCommand, CommandResult>(new AddObjectHandler(store))
            .RegisterCommand<ChangePriceCommand, CommandResult>(new ChangePriceHandler(store))
            .RegisterCommand<PublishObjectCommand, CommandResult>(new PublishObjectHandler(store))
            .RegisterCommand<RemoveFromSaleCommand, CommandResult>(new RemoveFromSaleHandler(store))
            .RegisterQuery<GetCatalogQuery, IReadOnlyList<EstateListItem>>(new GetCatalogHandler(readModel))
            .RegisterQuery<GetObjectDetailsQuery, EstateListItem?>(new GetObjectDetailsHandler(readModel))
            .RegisterQuery<GetStatisticsQuery, CatalogStatistics>(new GetStatisticsHandler(readModel));

        Console.WriteLine("Компоновка системы:");
        Console.WriteLine($"  SeedData (120 объектов, seed 42) → write store: {store.Count} объектов (система записи);");
        Console.WriteLine($"  начальная загрузка зафиксирована в журнале: {log.Count} событий ObjectAdded;");
        Console.WriteLine($"  проекция чтения построена из этих событий: {readModel.Count} записей;");
        Console.WriteLine($"  шина собрана: {bus.HandlersRegistered} обработчиков (4 команды + 3 запроса).");
        Console.WriteLine();

        ReadingPart(bus, seed);
        WritingPart(bus, log, seed);
        AuditPart(bus, log, readModel);

        Console.WriteLine("Вывод: запись идёт только через команды и write store (доменные правила отклоняют");
        Console.WriteLine("невалидные операции и пишут факты в журнал); чтение — только через запросы к проекции,");
        Console.WriteLine("которая оптимизирована под выборки (плоские DTO вместо ссылок на категорию/пункт).");
        Console.WriteLine("Стороны не знают друг о друге и связаны единственным каналом — журналом событий:");
        Console.WriteLine("проекцию можно пересобрать заново в любой момент, а журнал служит готовым аудитом.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 1. Чтение: только запросы через шину — read model отвечает
    //           из проекции, write store не затрагивается
    // ------------------------------------------------------------------
    private static void ReadingPart(MessageBus bus, List<RealEstateObject> seed)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. ЧТЕНИЕ: запросы через шину → проекция → данные");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");

        Console.WriteLine();
        Console.WriteLine("Запрос GetCatalogQuery: 5 самых дорогих объектов (MostExpensiveFirst = true):");
        RenderList(bus.SendQuery(new GetCatalogQuery(MostExpensiveFirst: true, Limit: 5)));

        Console.WriteLine();
        Console.WriteLine("Запрос GetCatalogQuery: фильтр по категории «Квартира» (первые 5, цена по возрастанию):");
        RenderList(bus.SendQuery(new GetCatalogQuery(CategoryName: "Квартира", Limit: 5)));

        // Бюджет = медианная цена опубликованных объектов (детерминировано seed'ом 42).
        var published = seed.Where(o => o.Status == ObjectStatus.Published).OrderBy(o => o.Price).ToList();
        var budget = published[published.Count / 2].Price;
        Console.WriteLine();
        Console.WriteLine($"Запрос GetCatalogQuery: опубликованные объекты в бюджете {budget:N0} ₽ (по возрастанию цены):");
        RenderList(bus.SendQuery(new GetCatalogQuery(Status: ObjectStatus.Published, MaxPrice: budget, Limit: 5)));

        Console.WriteLine();
        Console.WriteLine("Запрос GetObjectDetailsQuery: карточка опубликованного объекта по идентификатору:");
        RenderCard(bus.SendQuery(new GetObjectDetailsQuery(published[0].Id)));

        Console.WriteLine();
        Console.WriteLine("Запрос GetStatisticsQuery: агрегаты считает проекция чтения:");
        RenderStats(bus.SendQuery(new GetStatisticsQuery()));
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. Запись: только команды через шину → write store применяет
    //           доменные правила и дописывает факты; проекция обновляется
    // ------------------------------------------------------------------
    private static void WritingPart(MessageBus bus, InMemoryEventLog log, List<RealEstateObject> seed)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. ЗАПИСЬ: команды через шину → write store → журнал → проекция");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");

        var listed = seed.First(o => o.Status == ObjectStatus.Published);
        var result = Execute(log, $"ChangePriceCommand(«{listed.Title}», 90% от {listed.Price:N0} ₽) — валидна:",
            () => bus.SendCommand(new ChangePriceCommand(listed.Id, Math.Round(listed.Price * 0.9m))));
        var card = bus.SendQuery(new GetObjectDetailsQuery(listed.Id));
        Console.WriteLine($"  → контрольный запрос GetObjectDetailsQuery видит уже новую цену: {card!.Price:N0} ₽");
        Console.WriteLine("     (проекция обновилась событием PriceChanged, write store для чтения не нужен).");

        Execute(log, $"ChangePriceCommand(«{listed.Title}», −1 000 000 ₽) — доменное правило цены:",
            () => bus.SendCommand(new ChangePriceCommand(listed.Id, -1_000_000m)));

        var sold = seed.First(o => o.Status == ObjectStatus.Sold);
        Execute(log, $"ChangePriceCommand(«{sold.Title}», статус {sold.Status}) — цена занятого объекта неизменяема:",
            () => bus.SendCommand(new ChangePriceCommand(sold.Id, 1_000_000m)));

        var draft = seed.First(o => o.Status == ObjectStatus.Draft);
        Execute(log, $"PublishObjectCommand(«{draft.Title}», черновик) — переход разрешён:",
            () => bus.SendCommand(new PublishObjectCommand(draft.Id)));

        Execute(log, $"PublishObjectCommand(«{draft.Title}», уже опубликован) — публиковать можно только черновик:",
            () => bus.SendCommand(new PublishObjectCommand(draft.Id)));

        var reserved = seed.First(o => o.Status == ObjectStatus.Reserved);
        Execute(log, $"RemoveFromSaleCommand(«{reserved.Title}», статус {reserved.Status}) — объект занят:",
            () => bus.SendCommand(new RemoveFromSaleCommand(reserved.Id)));

        Execute(log, $"RemoveFromSaleCommand(«{listed.Title}», статус Published) — снятие с продажи разрешено:",
            () => bus.SendCommand(new RemoveFromSaleCommand(listed.Id)));

        Execute(log, "AddObjectCommand(«Студия у парка», категория 1 «Квартира», пункт 1 «Москва», 8 500 000 ₽):",
            () => bus.SendCommand(new AddObjectCommand(
                "Студия у парка", CategoryId: 1, SettlementId: 1,
                "ул. Лабораторная, д. 13", Area: 32.5, Price: 8_500_000m, Rooms: 1)));

        Execute(log, "AddObjectCommand(цена 0 ₽) — доменное правило цены отклоняет создание:",
            () => bus.SendCommand(new AddObjectCommand(
                "Объект без цены", CategoryId: 1, SettlementId: 1,
                "ул. Нулевая, д. 0", Area: 40, Price: 0m, Rooms: 2)));
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 3. Журнал: готовый аудит + перестройка проекции воспроизведением
    // ------------------------------------------------------------------
    private static void AuditPart(MessageBus bus, InMemoryEventLog log, RealEstateReadModel readModel)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 3. ЖУРНАЛ СОБЫТИЙ: аудит и перестройка проекции (Rebuild)");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");

        Console.WriteLine();
        Console.WriteLine($"Всего фактов в журнале: {log.Count} (120 ObjectAdded + операции части 2).");
        Console.WriteLine("Последние записи журнала — готовый аудит всех изменений и отказов:");
        foreach (var entry in log.Entries.TakeLast(12))
            Console.WriteLine($"  {entry}");

        Console.WriteLine();
        Console.WriteLine("Перестройка проекции: Rebuild очищает read model и воспроизводит журнал с нуля,");
        Console.WriteLine("не обращаясь к write store ни разу:");
        var before = bus.SendQuery(new GetStatisticsQuery());
        readModel.Rebuild(log);
        var after = bus.SendQuery(new GetStatisticsQuery());
        Console.WriteLine($"  до воспроизведения:    {before.TotalCount} объектов, суммарно {before.TotalValue:N0} ₽");
        Console.WriteLine($"  после воспроизведения: {after.TotalCount} объектов, суммарно {after.TotalValue:N0} ₽");
        Console.WriteLine($"  проекция восстановлена точно: {before.TotalCount == after.TotalCount && before.TotalValue == after.TotalValue} " +
                        $"({readModel.Count} записей из {log.Count} фактов).");

        Console.WriteLine();
        Console.WriteLine($"Счётчики шины: команд отправлено {bus.CommandsDispatched}, запросов отправлено {bus.QueriesDispatched} —");
        Console.WriteLine("стороны записи и чтения нагружаются разными сообщениями и масштабируются раздельно.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Вспомогательные методы вывода
    // ------------------------------------------------------------------

    /// <summary>Отправить команду через шину и напечатать вердикт вместе с последним фактом журнала.</summary>
    private static CommandResult Execute(InMemoryEventLog log, string intent, Func<CommandResult> action)
    {
        Console.WriteLine();
        Console.WriteLine($"Команда: {intent}");
        var result = action();
        Console.WriteLine($"  → {(result.Success ? "выполнена" : "ОТКАЗ")}: {result.Message}");
        var entry = log.Entries[^1];
        Console.WriteLine($"  → журнал: #{entry.Sequence:D3} {entry.Event.Name,-15} {entry.Event.Describe()}");
        return result;
    }

    private static void RenderList(IReadOnlyList<EstateListItem> items)
    {
        if (items.Count == 0)
        {
            Console.WriteLine("  (по условиям ничего не найдено)");
            return;
        }

        Console.WriteLine($"  {"№",-3} {"Название",-22} {"Категория",-17} {"Пункт",-16} {"Цена, ₽",14}");
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            Console.WriteLine($"  {i + 1,-3} {item.Title,-22} {item.CategoryName,-17} {item.SettlementName,-16} {item.Price,14:N0}");
        }
    }

    private static void RenderCard(EstateListItem? item)
    {
        if (item is null)
        {
            Console.WriteLine("  Объект не найден: запрос вернул null (идентификатора нет в проекции).");
            return;
        }

        Console.WriteLine($"  {item.Title} — {item.CategoryName}, {item.SettlementName}, {item.Address}");
        Console.WriteLine($"  {item.Area:F1} м², {item.Rooms} комн., {item.Price:N0} ₽, статус {item.Status} (идентификатор {item.Id.ToString()[..8]}…)");
    }

    private static void RenderStats(CatalogStatistics stats)
    {
        Console.WriteLine($"  Объектов: {stats.TotalCount}; суммарная стоимость: {stats.TotalValue:N0} ₽; средняя цена: {stats.AveragePrice:N0} ₽");
        Console.WriteLine("  По категориям:");
        foreach (var category in stats.Categories)
            Console.WriteLine($"    {category.Name,-17}: {category.Count,3} шт., средняя цена {category.AveragePrice,12:N0} ₽");
        Console.WriteLine("  По статусам жизненного цикла:");
        foreach (var status in stats.Statuses)
            Console.WriteLine($"    {status.Status,-10}: {status.Count,3} шт.");
    }
}
