using labs.Core;

namespace labs.Lab09_MediatorMemento;

/// <summary>
/// Самодостаточная демонстрация лабораторной 09: Mediator — посредник
/// согласует поля формы редактирования карточки объекта; Memento — снимки
/// состояния объекта для отката правок (undo/redo).
/// </summary>
public static class Lab09Demo
{
    public static void Run()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 09: Посредник (Mediator) + Снимок (Memento)                            ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        var data = SeedData.GenerateObjects(); // 120 объектов, фиксированный seed 42
        Console.WriteLine(
            $"Источник: SeedData — {data.Count} объектов, {SeedData.Categories().Count} категорий, " +
            $"{SeedData.Settlements().Count} населённых пунктов (фиксированный seed 42).");
        Console.WriteLine();

        CategoryRulesPart(data);
        PricePart(data);
        StatusAndValidationPart(data);
        UndoRedoPart(data);
        CombinedPart(data);

        Console.WriteLine("Вывод: посредник заменил сетку прямых связей «каждый виджет ↔ каждый виджет» на звезду:");
        Console.WriteLine("правила согласования полей собраны в FormMediator, а виджеты остались простыми и");
        Console.WriteLine("независимыми друг от друга. Снимок позволил хранителю истории откатывать правки карточки,");
        Console.WriteLine("не зная её устройства: создать и прочитать снимок может только ObjectEditor, а");
        Console.WriteLine("SnapshotHistory лишь складывает его в стек. Вместе паттерны дают типичный редактор:");
        Console.WriteLine("форма согласует поля, история откатывает уже принятые правки.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 1. Медиатор: смена категории согласует поля формы
    // ------------------------------------------------------------------
    private static void CategoryRulesPart(List<RealEstateObject> data)
    {
        Header(" ЧАСТЬ 1. ПОСРЕДНИК: смена категории согласует поля формы");

        var form = BuildForm();
        var source = data.FirstOrDefault(o => o.Category.Name == "Квартира" && o.Status == ObjectStatus.Published)
                     ?? data.First(o => o.Category.Name == "Квартира");
        form.Load(source);
        var shown = 0;
        PrintForm(form);
        shown = PrintLog(form, shown);

        var garage = SeedData.Categories().First(c => c.Name == "Гараж");
        Console.WriteLine($"Пользователь: в списке «Категория» выбирает «{garage.Name}».");
        form.Category.Select(garage.Id);
        shown = PrintLog(form, shown);
        PrintForm(form);

        Console.WriteLine("Итог части: виджет «Категория» не знает ни о «Комнатах», ни о «Цене» — посредник сам");
        Console.WriteLine("очистил и заблокировал комнаты и пересчитал цену-подсказку по ставке новой категории.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. Медиатор: авторасчёт цены и ручная фиксация
    // ------------------------------------------------------------------
    private static void PricePart(List<RealEstateObject> data)
    {
        Header(" ЧАСТЬ 2. ПОСРЕДНИК: авторасчёт цены и ручная фиксация");

        var form = BuildForm();
        var source = data.FirstOrDefault(o => o.Category.Name == "Дом" && o.Status == ObjectStatus.Draft)
                     ?? data.First(o => o.Category.Name == "Дом");
        form.Load(source);
        PrintForm(form);

        Console.WriteLine("Пользователь: меняет площадь — посредник пересчитывает цену-подсказку.");
        form.Area.Set(75);
        PrintLog(form, 2);
        PrintForm(form);

        Console.WriteLine("Пользователь: вводит цену вручную, затем снова меняет площадь.");
        form.Price.SetManual(9_500_000m);
        form.Area.Set(90);
        PrintLog(form, 4);
        PrintForm(form);

        Console.WriteLine("Итог части: пока цена не введена вручную, площадь и категория управляют ценой-подсказкой;");
        Console.WriteLine("после ручного ввода посредник перестаёт её трогать — правило одно, живёт в одном месте.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 3. Медиатор: статус управляет доступностью + валидация
    // ------------------------------------------------------------------
    private static void StatusAndValidationPart(List<RealEstateObject> data)
    {
        Header(" ЧАСТЬ 3. ПОСРЕДНИК: статус управляет доступностью полей, валидация перед сохранением");

        var form = BuildForm();
        var source = data.FirstOrDefault(o =>
                (o.Category.Name == "Квартира" || o.Category.Name == "Дом") &&
                o.Status == ObjectStatus.Published)
            ?? data.First(o => o.Category.Name is "Квартира" or "Дом");
        form.Load(source);
        var shown = 0;

        Console.WriteLine("Пользователь: переводит объект в статус Reserved и пытается ввести цену.");
        form.Status.Select(ObjectStatus.Reserved);
        form.Price.SetManual(1_000_000m);
        shown = PrintLog(form, shown);

        Console.WriteLine("Пользователь: переводит объект в статус Sold и пытается вписать новое название.");
        form.Status.Select(ObjectStatus.Sold);
        form.Title.Set("Попытка правки проданного");
        shown = PrintLog(form, shown);
        PrintForm(form);

        Console.WriteLine("Пользователь: возвращает статус Draft, обнуляет комнаты и жмёт «Сохранить».");
        form.Status.Select(ObjectStatus.Draft);
        form.Rooms.Set(0);
        var errors = form.Validate();
        Console.WriteLine(errors.Count == 0
            ? "   Validate(): ошибок нет."
            : $"   Validate(): {ErrorsSummary(errors)}.");
        shown = PrintLog(form, shown);

        Console.WriteLine("Пользователь: исправляет комнаты и жмёт «Сохранить» снова.");
        form.Rooms.Set(2);
        errors = form.Validate();
        Console.WriteLine(errors.Count == 0
            ? "   Validate(): ошибок нет — форма согласована, можно сохранять."
            : $"   Validate(): ещё есть ошибки — {string.Join("; ", errors)}.");
        Console.WriteLine();

        Console.WriteLine("Итог части: доступность полей и проверка согласованности — обязанность посредника;");
        Console.WriteLine("виджеты лишь сообщают о событиях и сами не пускают ввод в заблокированные поля.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 4. Мементо: undo/redo с ограничением глубины истории
    // ------------------------------------------------------------------
    private static void UndoRedoPart(List<RealEstateObject> data)
    {
        Header(" ЧАСТЬ 4. СНИМОК: undo/redo правок карточки, глубина истории ограничена");

        var target = data.FirstOrDefault(o => o.Status is ObjectStatus.Draft or ObjectStatus.Published)
                     ?? data[0];
        var editor = new ObjectEditor(target);
        var history = new SnapshotHistory(maxDepth: 3);
        PrintState("Объект до правок", target);
        Console.WriteLine($"История: глубина {history.MaxDepth}.");
        Console.WriteLine();

        var edits = new (string Label, string Action, Action<RealEstateObject> Apply)[]
        {
            ("до переименования", "название → «Элитный пентхаус»", o => o.Title = "Элитный пентхаус"),
            ("до подорожания", "цена → +10%", o => o.Price = Math.Round(o.Price * 1.10m, 0)),
            ("до бронирования", "статус → Reserved", o => o.Status = ObjectStatus.Reserved),
            ("до уточнения площади", "площадь → 61,5 м²", o => o.Area = 61.5),
        };

        foreach (var edit in edits)
        {
            history.Push(editor.SaveSnapshot(edit.Label));
            if (history.LastEvicted is { } evicted)
                Console.WriteLine($"   История переполнена: снимок {evicted} вытеснен.");
            edit.Apply(editor.Target);
            Console.WriteLine($"   Правка: {edit.Action}");
        }
        Console.WriteLine();
        Console.WriteLine($"История Undo ({history.Count}/{history.MaxDepth}), от старых к новым:");
        foreach (var line in history.Trace())
            Console.WriteLine($"   • {line}");
        Console.WriteLine();

        Console.WriteLine("Откат по шагам (Undo):");
        while (history.CanUndo)
        {
            var snapshot = history.Undo()!;
            editor.Restore(snapshot);
            Console.WriteLine($"   Undo {snapshot}");
            PrintState("     восстановлено", editor.Target);
        }
        Console.WriteLine();

        Console.WriteLine("Повтор (Redo) — отмена последнего Undo:");
        if (history.CanRedo)
        {
            var snapshot = history.Redo()!;
            editor.Restore(snapshot);
            Console.WriteLine($"   Redo {snapshot}");
            PrintState("     восстановлено", editor.Target);
        }
        Console.WriteLine();

        Console.WriteLine("Итог части: хранитель истории работает со снимками как с «чёрными ящиками» — он умеет");
        Console.WriteLine("их складывать и выдавать, но не может прочитать или подменить состояние. Глубина");
        Console.WriteLine("ограничена: самый старый снимок вытесняется, а Redo после Undo возвращает правку назад.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 5. Мементо + медиатор: правки через форму с откатом
    // ------------------------------------------------------------------
    private static void CombinedPart(List<RealEstateObject> data)
    {
        Header(" ЧАСТЬ 5. СНИМОК + ПОСРЕДНИК: форма согласует поля, история откатывает правки");

        var target = data[20];
        var editor = new ObjectEditor(target);
        var history = new SnapshotHistory();
        var form = BuildForm();
        form.Load(target);
        PrintState("Объект до правок", target);
        Console.WriteLine();

        Console.WriteLine("Пользователь: в форме выбирает «Дом», ставит 4 комнаты и цену 12 000 000 ₽.");
        form.Category.Select(SeedData.Categories().First(c => c.Name == "Дом").Id);
        form.Rooms.Set(4);
        form.Price.SetManual(12_000_000m);
        PrintLog(form, 2);
        var errors = form.Validate();
        if (errors.Count == 0)
        {
            history.Push(editor.SaveSnapshot("до правки №1 через форму"));
            form.CopyTo(editor.Target);
            Console.WriteLine("   Правка №1 принята: форма согласована, снимок сделан, значения перенесены в объект.");
        }
        PrintState("     объект", editor.Target);
        Console.WriteLine();

        Console.WriteLine("Пользователь: обнуляет комнаты и жмёт «Сохранить».");
        form.Rooms.Set(0);
        errors = form.Validate();
        Console.WriteLine($"   Validate(): правка ОТКЛОНЕНА — {string.Join("; ", errors)}.");
        Console.WriteLine("   Посредник не дал сохранить несогласованную форму, снимок не создавался.");
        Console.WriteLine();

        Console.WriteLine("Откат принятой правки №1 (Undo):");
        if (history.CanUndo)
        {
            var snapshot = history.Undo()!;
            editor.Restore(snapshot);
            Console.WriteLine($"   Undo {snapshot}");
            PrintState("     объект", editor.Target);
            Console.WriteLine("   Форма при этом осталась в отредактированном состоянии — снимки живут отдельно от виджетов.");
        }
        Console.WriteLine();

        Console.WriteLine("Итог части: медиатор гарантирует, что в объект попадают только согласованные значения");
        Console.WriteLine("и перед каждой принятой правкой остаётся снимок; мементо откатывает принятые правки,");
        Console.WriteLine("не вмешиваясь в работу формы.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Сборка формы: списки опций из SeedData
    // ------------------------------------------------------------------
    private static FormMediator BuildForm()
    {
        var form = new FormMediator();
        form.Category.Load(SeedData.Categories());
        form.Settlement.Load(SeedData.Settlements());
        return form;
    }

    // ------------------------------------------------------------------
    //  Печать состояния формы, журнала посредника и объекта
    // ------------------------------------------------------------------
    private static void PrintForm(FormMediator form)
    {
        Console.WriteLine("   Форма редактирования:");
        Console.WriteLine($"     {form.Title}");
        Console.WriteLine($"     {form.Address}");
        Console.WriteLine($"     {form.Category}");
        Console.WriteLine($"     {form.Settlement}");
        Console.WriteLine($"     {form.Area}");
        Console.WriteLine($"     {form.Rooms}");
        Console.WriteLine($"     {form.Price}");
        Console.WriteLine($"     {form.Status}");
        Console.WriteLine();
    }

    private static int PrintLog(FormMediator form, int fromIndex)
    {
        Console.WriteLine("   Журнал посредника (новые записи):");
        for (var i = fromIndex; i < form.Log.Count; i++)
            Console.WriteLine($"   {form.Log[i]}");
        Console.WriteLine();
        return form.Log.Count;
    }

    /// <summary>Формулировка результата валидации с русским склонением слова «ошибка».</summary>
    private static string ErrorsSummary(IReadOnlyList<string> errors) =>
        $"{Plural(errors.Count, "ошибка", "ошибки", "ошибок")} — {string.Join("; ", errors)}";

    /// <summary>Русское склонение существительного по числу (1 ошибка, 2 ошибки, 5 ошибок).</summary>
    private static string Plural(int n, string one, string few, string many)
    {
        if (n % 100 is >= 11 and <= 14) return many;
        return (n % 10) switch
        {
            1 => one,
            2 or 3 or 4 => few,
            _ => many,
        };
    }

    private static void PrintState(string label, RealEstateObject obj) =>
        Console.WriteLine($"   {label}: {obj}");

    private static void Header(string title)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(title);
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();
    }
}
