using System.Text;
using labs.Core;

namespace labs.Lab03_AdapterBridge;

/// <summary>
/// IMPLEMENTOR (мост) — «движок» отрисовки фрагментов отчёта.
/// От абстракции (вид отчёта) отделена реализация (формат вывода):
/// каждая из них развивается независимо.
/// </summary>
public interface IReportRenderer
{
    /// <summary>Название формата для логов и заголовков.</summary>
    string FormatName { get; }

    /// <summary>Заголовок отчёта.</summary>
    string RenderHeader(string title);

    /// <summary>Строка данных по одному объекту.</summary>
    string RenderRow(RealEstateObject item);

    /// <summary>Итог: количество объектов и суммарная цена.</summary>
    string RenderFooter(int objectCount, decimal totalPrice);
}

/// <summary>CONCRETE IMPLEMENTOR: вывод в консоль (простой текст).</summary>
public sealed class ConsoleReportRenderer : IReportRenderer
{
    public string FormatName => "Console";

    public string RenderHeader(string title) => $"=== {title} ===";

    public string RenderRow(RealEstateObject o) =>
        $"  {Truncate(o.Title, 28)} | {o.Category.Name,-18} | {o.Settlement.Name,-16} | {o.Area,8:F1} м² | {o.Price,15:N0} ₽ | {o.Status}";

    public string RenderFooter(int objectCount, decimal totalPrice) =>
        $"Итого объектов: {objectCount}, суммарная цена: {totalPrice:N0} ₽";

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..(max - 1)] + "…";
}

/// <summary>CONCRETE IMPLEMENTOR: вывод в HTML.</summary>
public sealed class HtmlReportRenderer : IReportRenderer
{
    public string FormatName => "Html";

    public string RenderHeader(string title) =>
        $"<html><head><title>{Escape(title)}</title></head><body><h1>{Escape(title)}</h1><table border=\"1\">";

    public string RenderRow(RealEstateObject o) =>
        $"  <tr><td>{Escape(o.Title)}</td><td>{Escape(o.Category.Name)}</td><td>{Escape(o.Settlement.Name)}</td>" +
        $"<td>{o.Area:F1}</td><td>{o.Price:N0}</td><td>{o.Status}</td></tr>";

    public string RenderFooter(int objectCount, decimal totalPrice) =>
        $"</table><p>Итого объектов: {objectCount}, суммарная цена: {totalPrice:N0} ₽</p></body></html>";

    private static string Escape(string s) =>
        s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}

/// <summary>
/// ABSTRACTION (мост) — «каким должен быть отчёт»: какие объекты включить
/// и как назвать. Держит ссылку на <see cref="IReportRenderer"/> и делегирует
/// ему отрисовку каждого фрагмента. Клиент может комбинировать любой вид
/// отчёта с любым форматом вывода — 2 × 2 класса вместо 4 «парных» классов.
/// </summary>
public abstract class Report
{
    protected readonly IReportRenderer Renderer;

    protected Report(IReportRenderer renderer) => Renderer = renderer;

    /// <summary>Сформировать отчёт в формате, заданном рендерером.</summary>
    public string Render(IReadOnlyList<RealEstateObject> allObjects)
    {
        var items = SelectObjects(allObjects);

        var sb = new StringBuilder();
        sb.AppendLine(Renderer.RenderHeader(Title));
        foreach (var item in items)
            sb.AppendLine(Renderer.RenderRow(item));
        sb.AppendLine(Renderer.RenderFooter(items.Count, items.Sum(o => o.Price)));
        return sb.ToString();
    }

    /// <summary>Заголовок конкретного вида отчёта.</summary>
    protected abstract string Title { get; }

    /// <summary>Отбор объектов для конкретного вида отчёта.</summary>
    protected abstract IReadOnlyList<RealEstateObject> SelectObjects(IReadOnlyList<RealEstateObject> allObjects);
}

/// <summary>REFINED ABSTRACTION: полный реестр — все объекты подряд.</summary>
public sealed class FullReport : Report
{
    public FullReport(IReportRenderer renderer) : base(renderer) { }

    protected override string Title => "Полный реестр объектов недвижимости";

    protected override IReadOnlyList<RealEstateObject> SelectObjects(IReadOnlyList<RealEstateObject> allObjects) =>
        allObjects;
}

/// <summary>REFINED ABSTRACTION: краткая сводка — первые 5 опубликованных объектов.</summary>
public sealed class ShortReport : Report
{
    private const int Take = 5;

    public ShortReport(IReportRenderer renderer) : base(renderer) { }

    protected override string Title => $"Краткая сводка: первые {Take} опубликованных объектов";

    protected override IReadOnlyList<RealEstateObject> SelectObjects(IReadOnlyList<RealEstateObject> allObjects) =>
        allObjects.Where(o => o.Status == ObjectStatus.Published).Take(Take).ToList();
}
