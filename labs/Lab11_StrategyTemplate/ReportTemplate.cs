using labs.Core;

namespace labs.Lab11_StrategyTemplate;

/// <summary>
/// <b>Template Method</b> (AbstractClass) — каркас генерации отчёта о недвижимости.
/// Метод <see cref="Generate"/> — шаблонный: он фиксирует порядок шагов
/// «выборка → сводка → тело → подвал» и не предназначен для переопределения;
/// сами шаги реализуют подклассы (абстрактные) или доопределяют (хук-подвал).
/// </summary>
public abstract class ReportTemplate
{
    /// <summary>Название отчёта (выводится в шапке).</summary>
    public string Title { get; }

    protected ReportTemplate(string title) => Title = title;

    /// <summary>
    /// Шаблонный метод: порядок шагов зафиксирован здесь. Подклассы переопределяют
    /// шаги, но не саму последовательность (метод не virtual).
    /// </summary>
    public void Generate(List<RealEstateObject> data)
    {
        Console.WriteLine($"──── Отчёт «{Title}» ────");

        var rows = SelectData(data).ToList();   // шаг 1: какие строки попадают в отчёт
        Console.WriteLine($"Строк в отчёте: {rows.Count}.");
        Console.WriteLine();

        PrintSummary(rows);                     // шаг 2: сводка по выбранным строкам
        Console.WriteLine();
        PrintRows(rows);                        // шаг 3: тело отчёта
        Console.WriteLine();
        PrintFooter(rows);                      // шаг 4: подвал (хук с реализацией по умолчанию)
        Console.WriteLine();
    }

    /// <summary>Шаг каркаса: выборка строк отчёта (реализуют только подклассы).</summary>
    protected abstract IEnumerable<RealEstateObject> SelectData(List<RealEstateObject> data);

    /// <summary>Шаг каркаса: сводка/заголовочная информация по выборке.</summary>
    protected abstract void PrintSummary(IReadOnlyList<RealEstateObject> rows);

    /// <summary>Шаг каркаса: тело отчёта — сами строки.</summary>
    protected abstract void PrintRows(IReadOnlyList<RealEstateObject> rows);

    /// <summary>Hook: подвал отчёта; базовая реализация — стандартная завершающая строка.</summary>
    protected virtual void PrintFooter(IReadOnlyList<RealEstateObject> rows) =>
        Console.WriteLine("— конец отчёта —");
}

/// <summary>
/// <b>ConcreteClass</b>: каталог объектов — топ-N строк по выбранной стратегии
/// сортировки (интеграция с паттерном Strategy через <see cref="ListingSorter"/>).
/// Подвал не переопределяется — используется реализация по умолчанию.
/// </summary>
public sealed class CatalogReportTemplate : ReportTemplate
{
    private readonly ListingSorter _sorter;
    private readonly int _top;

    public CatalogReportTemplate(IListingSortStrategy strategy, int top = 5)
        : base($"Каталог объектов ({strategy.Name})")
    {
        _sorter = new ListingSorter(strategy);
        _top = top;
    }

    protected override IEnumerable<RealEstateObject> SelectData(List<RealEstateObject> data) =>
        _sorter.Sort(data).Take(_top);

    protected override void PrintSummary(IReadOnlyList<RealEstateObject> rows) =>
        Console.WriteLine($"Критерий сортировки: {_sorter.Strategy.Description}. Показаны первые {rows.Count}.");

    protected override void PrintRows(IReadOnlyList<RealEstateObject> rows)
    {
        for (var i = 0; i < rows.Count; i++)
            Console.WriteLine($"  {i + 1,2}. {rows[i]}");
    }
}

/// <summary>
/// <b>ConcreteClass</b>: сводка по категориям — агрегаты (количество, средняя,
/// минимальная и максимальная цена). Переопределяет хук-подвал: итоговая строка
/// с числом категорий и медианной ценой.
/// </summary>
public sealed class CategorySummaryReportTemplate : ReportTemplate
{
    public CategorySummaryReportTemplate()
        : base("Сводка по категориям недвижимости")
    {
    }

    protected override IEnumerable<RealEstateObject> SelectData(List<RealEstateObject> data) => data;

    protected override void PrintSummary(IReadOnlyList<RealEstateObject> rows) =>
        Console.WriteLine(
            $"Всего объектов: {rows.Count}; суммарная стоимость: {rows.Sum(o => o.Price):N0} ₽.");

    protected override void PrintRows(IReadOnlyList<RealEstateObject> rows)
    {
        Console.WriteLine(
            $"  {"Категория",-20}{"Шт.",6}{"Ср. цена ₽",16}{"Мин. цена ₽",16}{"Макс. цена ₽",16}");
        foreach (var group in rows.GroupBy(o => o.Category.Name).OrderBy(g => g.Key))
        {
            Console.WriteLine(
                $"  {group.Key,-20}{group.Count(),6}" +
                $"{group.Average(o => o.Price),16:N0}{group.Min(o => o.Price),16:N0}{group.Max(o => o.Price),16:N0}");
        }
    }

    protected override void PrintFooter(IReadOnlyList<RealEstateObject> rows) =>
        Console.WriteLine(
            $"Итог: {rows.Count} объектов в {rows.Select(o => o.Category.Name).Distinct().Count()} категориях; " +
            $"медианная цена {Median(rows):N0} ₽.");

    private static decimal Median(IReadOnlyList<RealEstateObject> rows)
    {
        var prices = rows.Select(o => o.Price).OrderBy(p => p).ToList();
        if (prices.Count == 0)
            return 0m;
        return prices.Count % 2 == 1
            ? prices[prices.Count / 2]
            : (prices[prices.Count / 2 - 1] + prices[prices.Count / 2]) / 2m;
    }
}

/// <summary>
/// <b>ConcreteClass</b>: влияние стратегии ценообразования — сравнение базовых цен
/// с ценами после применения выбранной стратегии (интеграция со Strategy через
/// <see cref="PriceCalculator"/>); показывает объекты с наибольшим изменением цены.
/// </summary>
public sealed class PriceImpactReportTemplate : ReportTemplate
{
    private readonly PriceCalculator _calculator;
    private readonly int _sample;

    public PriceImpactReportTemplate(IPricingStrategy strategy, int sample = 6)
        : base($"Влияние стратегии «{strategy.Name}» на цены")
    {
        _calculator = new PriceCalculator(strategy);
        _sample = sample;
    }

    protected override IEnumerable<RealEstateObject> SelectData(List<RealEstateObject> data) =>
        _calculator.Recalculate(data)
            .OrderByDescending(q => Math.Abs(q.DeltaPercent))
            .Take(_sample)
            .Select(q => q.Item);

    protected override void PrintSummary(IReadOnlyList<RealEstateObject> rows) =>
        Console.WriteLine(
            $"Правило пересчёта: {_calculator.Strategy.Description}. " +
            "Показаны объекты с наибольшим изменением цены (база → итог).");

    protected override void PrintRows(IReadOnlyList<RealEstateObject> rows)
    {
        foreach (var quote in _calculator.Recalculate(rows))
            Console.WriteLine(
                $"  {quote.Item.Title,-22} {quote.BasePrice,15:N0} ₽ → {quote.FinalPrice,15:N0} ₽ " +
                $"({quote.DeltaPercent:+0.0;-0.0;0.0} %)");
    }
}
