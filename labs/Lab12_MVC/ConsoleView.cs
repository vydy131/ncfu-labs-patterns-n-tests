using labs.Core;

namespace labs.Lab12_MVC;

/// <summary>
/// View (V) мини-MVC: пассивное консольное представление. Умеет только форматировать
/// и печатать те данные, которые ей передаёт контроллер. View не знает о модели,
/// ничего не вводит (демонстрация автоматическая, без Console.ReadLine) и не хранит
/// состояния — её можно заменить на другое представление, не трогая модель и контроллер.
/// </summary>
public sealed class ConsoleView
{
    // Ширины колонок таблицы (символов).
    private const int TitleWidth = 24;
    private const int CategoryWidth = 17;
    private const int SettlementWidth = 15;
    private const int AreaWidth = 11;   // "1234567,8 м²"
    private const int RoomsWidth = 4;
    private const int PriceWidth = 16;  // "999 999 999 ₽"
    private const int StatusWidth = 9;

    /// <summary>Заголовок раздела (рамка-строка).</summary>
    public void RenderTitle(string title)
    {
        Console.WriteLine();
        Console.WriteLine($"── {title} ".PadRight(114, '─'));
    }

    /// <summary>Таблица объектов недвижимости: шапка, строки, разделители, счётчик записей.</summary>
    public void RenderTable(string caption, IReadOnlyList<RealEstateObject> items)
    {
        RenderTitle(caption);
        Console.WriteLine(TableHeader());
        Console.WriteLine(TableSeparator());
        foreach (var item in items)
            Console.WriteLine(TableRow(item));
        Console.WriteLine(TableSeparator());
        Console.WriteLine($"Записей в выборке: {items.Count}.");
    }

    /// <summary>Подробная карточка одного объекта.</summary>
    public void RenderDetails(RealEstateObject item)
    {
        RenderTitle($"Карточка объекта: {item.Title}");
        Console.WriteLine($"  Идентификатор : {item.Id}");
        Console.WriteLine($"  Категория     : {item.Category.Name}");
        Console.WriteLine($"  Нас. пункт    : {item.Settlement.Name} ({item.Settlement.Region}), население {item.Settlement.Population:N0}");
        Console.WriteLine($"  Адрес         : {item.Address}");
        Console.WriteLine($"  Площадь       : {item.Area:F1} м²");
        Console.WriteLine($"  Комнат        : {item.Rooms}");
        Console.WriteLine($"  Цена          : {item.Price:N0} ₽ ({item.Price / (decimal)item.Area:N0} ₽/м²)");
        Console.WriteLine($"  Статус        : {item.Status}");
    }

    /// <summary>Уведомление об успешной операции.</summary>
    public void RenderMessage(string message) =>
        Console.WriteLine($"  ✔ {message}");

    /// <summary>Уведомление об ошибке (отклонённая операция или пустая выборка).</summary>
    public void RenderError(string error) =>
        Console.WriteLine($"  ✖ ОШИБКА: {error}");

    /// <summary>Сводная статистика каталога.</summary>
    public void RenderStatistics(CatalogStatistics stats)
    {
        RenderTitle("Статистика каталога");
        Console.WriteLine($"  Объектов: {stats.TotalCount}; суммарная стоимость: {stats.TotalValue:N0} ₽; средняя цена: {stats.AveragePrice:N0} ₽.");
        Console.WriteLine("  По категориям:");
        foreach (var c in stats.Categories)
            Console.WriteLine($"    • {c.Name,-17} объектов: {c.Count,3}; средняя цена: {c.AveragePrice,15:N0} ₽");
        Console.WriteLine("  По статусам жизненного цикла:");
        foreach (var s in stats.Statuses)
            Console.WriteLine($"    • {s.Status,-9} объектов: {s.Count,3}");
    }

    // ------------------------------------------------------------------
    //  Форматирование таблицы (внутренние детали представления)
    // ------------------------------------------------------------------

    private static string TableHeader() =>
        "| " + "Название".PadRight(TitleWidth)
        + " | " + "Категория".PadRight(CategoryWidth)
        + " | " + "Нас. пункт".PadRight(SettlementWidth)
        + " | " + "Площадь".PadLeft(AreaWidth)
        + " | " + "Комн".PadLeft(RoomsWidth)
        + " | " + "Цена, ₽".PadLeft(PriceWidth)
        + " | " + "Статус".PadRight(StatusWidth)
        + " |";

    private static string TableSeparator() =>
        "+" + Dash(TitleWidth + 2)
        + "+" + Dash(CategoryWidth + 2)
        + "+" + Dash(SettlementWidth + 2)
        + "+" + Dash(AreaWidth + 2)
        + "+" + Dash(RoomsWidth + 2)
        + "+" + Dash(PriceWidth + 2)
        + "+" + Dash(StatusWidth + 2)
        + "+";

    private static string TableRow(RealEstateObject o) =>
        "| " + Cell(o.Title, TitleWidth)
        + " | " + Cell(o.Category.Name, CategoryWidth)
        + " | " + Cell(o.Settlement.Name, SettlementWidth)
        + " | " + o.Area.ToString("F1").PadLeft(AreaWidth - 3) + " м²"
        + " | " + o.Rooms.ToString().PadLeft(RoomsWidth)
        + " | " + o.Price.ToString("N0").PadLeft(PriceWidth - 2) + " ₽"
        + " | " + Cell(o.Status.ToString(), StatusWidth)
        + " |";

    /// <summary>Ячейка фиксированной ширины: длинный текст обрезается с многоточием.</summary>
    private static string Cell(string value, int width)
    {
        const string ellipsis = "…";
        if (value.Length > width)
            value = value[..(width - ellipsis.Length)] + ellipsis;
        return value.PadRight(width);
    }

    private static string Dash(int count) => new('─', count);
}
