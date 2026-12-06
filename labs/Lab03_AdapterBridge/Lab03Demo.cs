using labs.Core;

namespace labs.Lab03_AdapterBridge;

/// <summary>
/// Самодостаточная демонстрация лабораторной 03:
/// Adapter — доступ к устаревшему CSV-источнику через единый интерфейс;
/// Bridge — независимые оси «вид отчёта» × «формат вывода».
/// </summary>
public static class Lab03Demo
{
    public static void Run()
    {
        Console.WriteLine("╔════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 03: Адаптер + Мост                                   ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        var seedObjects = SeedData.GenerateObjects(); // 120 объектов, фиксированный seed 42
        Console.WriteLine($"Ядро (SeedData): {SeedData.Categories().Count} категорий, {SeedData.Settlements().Count} населённых пунктов, {seedObjects.Count} объектов.");
        Console.WriteLine();

        AdapterPart(seedObjects);
        BridgePart(seedObjects);
    }

    // ------------------------------------------------------------------
    //  Часть 1. ADAPTER
    // ------------------------------------------------------------------
    private static void AdapterPart(List<RealEstateObject> seedObjects)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. ADAPTER — устаревший CSV-источник под единым интерфейсом");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // 1. Легаси-система (adaptee) отдаёт сырые CSV-строки: ';'-разделитель,
        //    десятичная запятая, статусы словами. Клиент такой формат не понимает.
        const int legacyCount = 8;
        var legacy = new LegacyCsvSource(seedObjects.Take(legacyCount));
        Console.WriteLine($"Легаси-система отдаёт {legacy.FetchRawRows().Length} сырых строк (формат: id;title;catId;catName;setId;setName;region;popul;addr;area;price;rooms;status):");
        foreach (var raw in legacy.FetchRawRows().Take(3))
            Console.WriteLine("  RAW: " + raw);
        Console.WriteLine("  …");
        Console.WriteLine();

        // 2. Адаптер превращает легаси-данные в доменные RealEstateObject.
        var adapter = new CsvLegacyAdapter(legacy);

        // 3. Клиентский код работает с любым IRealEstateSource одинаково —
        //    ему неважно, что под интерфейсом: SeedData или CSV-легаси.
        IRealEstateSource modern = new SeedDataSource();
        IRealEstateSource fromLegacy = adapter;

        foreach (var source in new[] { modern, fromLegacy })
            PrintSource(source);

        // 4. Контроль качества адаптации: доменные данные совпали с исходными.
        var adapted = fromLegacy.LoadObjects();
        var original = seedObjects.Take(legacyCount).ToList();
        Console.WriteLine("Проверка адаптации (первые " + legacyCount + " объектов SeedData против CSV-легаси):");
        var mismatches = adapted.Count(a =>
            !original.Any(o => o.Id == a.Id && o.Title == a.Title && o.Price == a.Price && o.Status == a.Status));
        Console.WriteLine(mismatches == 0
            ? "  OK: все Id, названия, цены и статусы совпали — данные не искажены."
            : $"  ВНИМАНИЕ: расхождений — {mismatches}.");
        Console.WriteLine();

        // 5. Мостовая комбинация: отчёт по данным из легаси-источника.
        Console.WriteLine("Источник данных можно подставить в любой потребитель интерфейса:");
        Console.WriteLine($"  Отчёт по объектам из «{fromLegacy.SourceName}» построен: {adapted.Count} адаптированных объектов, сумма {adapted.Sum(o => o.Price):N0} ₽.");
        Console.WriteLine();
    }

    private static void PrintSource(IRealEstateSource source)
    {
        var items = source.LoadObjects();
        Console.WriteLine($"[{source.SourceName}] клиент получил {items.Count} объектов RealEstateObject; первые два:");
        foreach (var item in items.Take(2))
            Console.WriteLine("  " + item);
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. BRIDGE
    // ------------------------------------------------------------------
    private static void BridgePart(List<RealEstateObject> objects)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. BRIDGE — вид отчёта × формат вывода независимо");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // 2 × 2 комбинации: две абстракции (вид отчёта) × две реализации (формат).
        // Классов нужно 4, а не 4 «парных» (ShortConsoleReport, ShortHtmlReport, …).
        var combinations = new (string caption, Report report)[]
        {
            ("FullReport  × ConsoleReportRenderer", new FullReport(new ConsoleReportRenderer())),
            ("FullReport  × HtmlReportRenderer",    new FullReport(new HtmlReportRenderer())),
            ("ShortReport × ConsoleReportRenderer", new ShortReport(new ConsoleReportRenderer())),
            ("ShortReport × HtmlReportRenderer",    new ShortReport(new HtmlReportRenderer())),
        };

        foreach (var (caption, report) in combinations)
        {
            var text = report.Render(objects);
            Console.WriteLine($">>> {caption}");
            Console.WriteLine(text);
        }

        Console.WriteLine("Вывод: оси «что печатать» (Report и его наследники) и «как печатать»");
        Console.WriteLine("(IReportRenderer и его реализации) изменяются независимо: добавление");
        Console.WriteLine("нового формата или вида отчёта не требует переопределять существующие классы.");
        Console.WriteLine();
    }
}
