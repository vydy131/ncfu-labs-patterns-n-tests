using System.Globalization;
using labs.Core;

namespace labs.Lab02_Factories;

// ============================================================================
//  ПАТТЕРН ABSTRACT FACTORY: семейство частей отчёта (шапка / строка / итог),
//  согласованных по формату. Две конкретные фабрики: текстовый и CSV-отчёт.
// ============================================================================

#region Абстрактные продукты

/// <summary>Абстрактный продукт: шапка отчёта.</summary>
public interface IReportHeader
{
    /// <summary>Формирует текст шапки по заголовку отчёта.</summary>
    string Render(string title);
}

/// <summary>Абстрактный продукт: строка отчёта с одним объектом недвижимости.</summary>
public interface IReportRow
{
    /// <summary>Формирует текст строки по объекту недвижимости.</summary>
    string Render(RealEstateObject item);
}

/// <summary>Абстрактный продукт: итоговая часть отчёта.</summary>
public interface IReportFooter
{
    /// <summary>Формирует текст итога по количеству объектов и их суммарной стоимости.</summary>
    string Render(int objectCount, decimal totalPrice);
}

#endregion

#region Абстрактная фабрика

/// <summary>
/// Абстрактная фабрика: создаёт семейство согласованных частей отчёта
/// (шапка + строка + итог) в едином формате представления.
/// </summary>
public interface IReportFactory
{
    /// <summary>Название формата (для вывода в демонстрации).</summary>
    string FormatName { get; }

    IReportHeader CreateHeader();
    IReportRow CreateRow();
    IReportFooter CreateFooter();
}

#endregion

#region Конкретные продукты: текстовый отчёт

/// <summary>Конкретный продукт: текстовая шапка с разделителями.</summary>
public sealed class TextReportHeader : IReportHeader
{
    public string Render(string title)
    {
        var line = new string('=', 110);
        return $"{line}\n {title.ToUpperInvariant()}\n Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\n{line}";
    }
}

/// <summary>Конкретный продукт: строка текстового отчёта в выровненных колонках.</summary>
public sealed class TextReportRow : IReportRow
{
    public string Render(RealEstateObject item) =>
        $" {item.Title,-38} | {item.Category.Name,-17} | {item.Settlement.Name,-17} | " +
        $"{item.Area,8:F1} м² | {item.Rooms} комн. | {item.Price,14:N0} ₽ | {item.Status}";
}

/// <summary>Конкретный продукт: текстовый итог отчёта.</summary>
public sealed class TextReportFooter : IReportFooter
{
    public string Render(int objectCount, decimal totalPrice)
    {
        var line = new string('=', 110);
        return $"{line}\n Объектов в отчёте: {objectCount}. Суммарная стоимость: {totalPrice:N0} ₽\n{line}";
    }
}

#endregion

#region Конкретные продукты: CSV-отчёт

/// <summary>Конкретный продукт: шапка CSV-отчёта (строка заголовка + строка колонок).</summary>
public sealed class CsvReportHeader : IReportHeader
{
    public string Render(string title) =>
        $"{CsvFormat.Escape(title)};Сформировано;{DateTime.Now:yyyy-MM-dd HH:mm:ss}\n" +
        "Title;Category;Settlement;Address;Area;Rooms;Price;Status";
}

/// <summary>Конкретный продукт: строка CSV-отчёта с экранированием спецсимволов.</summary>
public sealed class CsvReportRow : IReportRow
{
    public string Render(RealEstateObject item) =>
        string.Join(';',
            CsvFormat.Escape(item.Title),
            CsvFormat.Escape(item.Category.Name),
            CsvFormat.Escape(item.Settlement.Name),
            CsvFormat.Escape(item.Address),
            item.Area.ToString("F1", CultureInfo.InvariantCulture),
            item.Rooms.ToString(CultureInfo.InvariantCulture),
            item.Price.ToString("0", CultureInfo.InvariantCulture),
            item.Status.ToString());
}

/// <summary>Конкретный продукт: итог CSV-отчёта.</summary>
public sealed class CsvReportFooter : IReportFooter
{
    public string Render(int objectCount, decimal totalPrice) =>
        $"Итого объектов;{objectCount.ToString(CultureInfo.InvariantCulture)};Суммарная стоимость;{totalPrice:0}";
}

/// <summary>Вспомогательные правила CSV-формата (кавычки и экранирование).</summary>
internal static class CsvFormat
{
    public static string Escape(string? value)
    {
        value ??= string.Empty;
        var mustQuote = value.Contains(';') || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
        return mustQuote ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}

#endregion

#region Конкретные фабрики

/// <summary>Конкретная фабрика: семейство частей текстового отчёта.</summary>
public sealed class TextReportFactory : IReportFactory
{
    public string FormatName => "Текстовый";
    public IReportHeader CreateHeader() => new TextReportHeader();
    public IReportRow CreateRow() => new TextReportRow();
    public IReportFooter CreateFooter() => new TextReportFooter();
}

/// <summary>Конкретная фабрика: семейство частей CSV-отчёта.</summary>
public sealed class CsvReportFactory : IReportFactory
{
    public string FormatName => "CSV";
    public IReportHeader CreateHeader() => new CsvReportHeader();
    public IReportRow CreateRow() => new CsvReportRow();
    public IReportFooter CreateFooter() => new CsvReportFooter();
}

#endregion

#region Клиент абстрактной фабрики

/// <summary>
/// Клиент абстрактной фабрики. Работает исключительно с абстрактными продуктами
/// (IReportHeader/IReportRow/IReportFooter), поэтому не зависит ни от одного
/// конкретного формата: смена фабрики не требует изменения кода клиента.
/// </summary>
public sealed class ReportGenerator
{
    private readonly IReportFactory _factory;

    public ReportGenerator(IReportFactory factory) => _factory = factory;

    /// <summary>Собирает отчёт по набору объектов недвижимости.</summary>
    public string Generate(string title, IReadOnlyCollection<RealEstateObject> objects)
    {
        // Семейство продуктов создаётся одной фабрикой => части всегда согласованы по формату.
        var header = _factory.CreateHeader();
        var row = _factory.CreateRow();
        var footer = _factory.CreateFooter();

        var builder = new System.Text.StringBuilder();
        builder.AppendLine(header.Render(title));
        foreach (var item in objects)
            builder.AppendLine(row.Render(item));
        builder.Append(footer.Render(objects.Count, objects.Sum(o => o.Price)));
        return builder.ToString();
    }
}

#endregion
