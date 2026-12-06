using labs.Core;

namespace labs.Lab11_StrategyTemplate;

/// <summary>
/// Самодостаточная демонстрация лабораторной 11: Strategy — взаимозаменяемые
/// алгоритмы сортировки каталога и ценообразования, подменяемые на лету;
/// Template Method — единый каркас генерации отчётов с шагами в подклассах.
/// </summary>
public static class Lab11Demo
{
    public static void Run()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 11: Стратегия (Strategy) + Шаблонный метод (Template Method)           ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        var data = SeedData.GenerateObjects(); // 120 объектов, фиксированный seed 42
        Console.WriteLine(
            $"Источник: SeedData — {data.Count} объектов, {SeedData.Categories().Count} категорий, " +
            $"{SeedData.Settlements().Count} населённых пунктов (фиксированный seed 42).");
        Console.WriteLine();

        SortingPart(data);
        PricingPart(data);
        ReportsPart(data);

        Console.WriteLine("Вывод: Strategy превращает каждый алгоритм (критерий сортировки, правило цены) в");
        Console.WriteLine("самостоятельный взаимозаменяемый класс — контексты ListingSorter и PriceCalculator");
        Console.WriteLine("не знают деталей алгоритмов и подменяют их на лету, а новые правила добавляются");
        Console.WriteLine("новым классом без правки существующего кода. Template Method фиксирует каркас");
        Console.WriteLine("генерации отчёта (выборка → сводка → тело → подвал): общий код живёт в базовом");
        Console.WriteLine("классе один раз, вариации — только в шагах подклассов, а обязательные шаги нельзя");
        Console.WriteLine("пропустить. Связка паттернов: отчёты используют стратегии как строительные блоки");
        Console.WriteLine("шагов каркаса — CatalogReportTemplate делегирует сортировку ListingSorter,");
        Console.WriteLine("PriceImpactReportTemplate — пересчёт цен PriceCalculator.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 1. Strategy: сортировка каталога
    // ------------------------------------------------------------------
    private static void SortingPart(List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. STRATEGY: один контекст ListingSorter — разные критерии сортировки");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // Один и тот же контекст; алгоритм подменяется на лету — суть Strategy.
        var sorter = new ListingSorter(new PriceSortStrategy());
        Console.WriteLine("Контекст ListingSorter создан со стратегией «По цене (возрастание)»;");
        Console.WriteLine("далее алгоритм подменяется методом SetStrategy без изменения контекста.");
        Console.WriteLine();

        IListingSortStrategy[] strategies =
        [
            new PriceSortStrategy(),
            new PriceDescendingSortStrategy(),
            new AreaSortStrategy(),
            new PricePerSquareMeterSortStrategy(),
            new SettlementThenPriceSortStrategy(),
        ];

        foreach (var strategy in strategies)
        {
            sorter.SetStrategy(strategy);
            Console.WriteLine($"  ▶ {strategy.Name} ({strategy.Description}) — топ-3:");
            foreach (var item in sorter.Sort(data).Take(3))
                Console.WriteLine($"      • {item.Title,-20} {item.Settlement.Name,-18} {item.Price,15:N0} ₽");
            Console.WriteLine();
        }

        Console.WriteLine("Итог части: один и тот же объект-контекст выдал пять разных порядков — критерий");
        Console.WriteLine("сортировки инкапсулирован в стратегии, а не размазан if/switch по клиентскому коду.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. Strategy: ценообразование
    // ------------------------------------------------------------------
    private static void PricingPart(List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. STRATEGY: один контекст PriceCalculator — разные правила цены");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // По одному объекту каждой категории: правила стратегий по-разному влияют на них.
        var sample = new List<RealEstateObject>();
        foreach (var category in SeedData.Categories())
            sample.Add(data.First(o => o.Category.Id == category.Id));

        Console.WriteLine("Выборка для пересчёта — по одному объекту каждой из 6 категорий (базовые цены");
        Console.WriteLine("объектов не меняются: калькулятор возвращает котировки PriceQuote).");
        Console.WriteLine();

        var calculator = new PriceCalculator(new MarketRateStrategy());
        IPricingStrategy[] strategies =
        [
            new MarketRateStrategy(),
            new RegionalMarkupStrategy(),
            new FlashSaleStrategy(),
            new UrgentSaleStrategy(),
        ];

        foreach (var strategy in strategies)
        {
            calculator.SetStrategy(strategy);
            Console.WriteLine($"  ▶ {strategy.Name} ({strategy.Description}):");
            foreach (var quote in calculator.Recalculate(sample))
                Console.WriteLine(
                    $"      {quote.Item.Title,-22} {quote.BasePrice,15:N0} ₽ → {quote.FinalPrice,15:N0} ₽ " +
                    $"({quote.DeltaPercent:+0.0;-0.0;0.0} %)");
            Console.WriteLine();
        }

        Console.WriteLine("Итог части: правила ценообразования взаимозаменяемы и конфигурируемы (проценты и");
        Console.WriteLine("порог города — параметры конструктора); клиент не знает, какое правило активно.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 3. Template Method: отчёты с единым каркасом
    // ------------------------------------------------------------------
    private static void ReportsPart(List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 3. TEMPLATE METHOD: каркас отчёта Generate — шаги в подклассах");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // Три отчёта с одним и тем же каркасом «шапка → выборка → сводка → тело → подвал»;
        // выборка и тело различаются, а каталог и ценовой отчёт внутри шагов используют
        // стратегии из частей 1–2 (интеграция паттернов).
        List<ReportTemplate> reports =
        [
            new CatalogReportTemplate(new PricePerSquareMeterSortStrategy(), top: 5),
            new CategorySummaryReportTemplate(),
            new PriceImpactReportTemplate(new RegionalMarkupStrategy(), sample: 6),
        ];

        foreach (var report in reports)
            report.Generate(data);

        Console.WriteLine("Итог части: все три отчёта прошли один и тот же каркас Generate; различаются только");
        Console.WriteLine("шаги SelectData/PrintSummary/PrintRows, а подвал то берётся по умолчанию (каталог),");
        Console.WriteLine("то переопределяется как хук (сводка по категориям). Обязательные шаги каркаса нельзя");
        Console.WriteLine("пропустить: их объявление abstract гарантирует компилятор.");
        Console.WriteLine();
    }
}
