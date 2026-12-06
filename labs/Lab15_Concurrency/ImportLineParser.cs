using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using labs.Core;

namespace labs.Lab15_Concurrency;

/// <summary>
/// Стадия «разбор» конвейера: превращает сырую строку источника в
/// <see cref="ImportRecord"/> или обоснованно отклоняет её. Класс не имеет
/// изменяемого состояния — его безопасно вызывают несколько Consumer-потоков
/// параллельно.
/// </summary>
public sealed class ImportLineParser
{
    private readonly Dictionary<string, Category> _categories;
    private readonly Dictionary<string, Settlement> _settlements;

    public ImportLineParser()
    {
        _categories = SeedData.Categories().ToDictionary(c => c.Name);
        _settlements = SeedData.Settlements().ToDictionary(s => s.Name);
    }

    public bool TryParse(
        RawImportLine line,
        [NotNullWhen(true)] out ImportRecord? record,
        [NotNullWhen(false)] out string? reason)
    {
        record = null;
        reason = null;

        var parts = line.Text.Split(';');
        if (parts.Length != 8)
        {
            reason = $"ожидалось 8 полей, найдено {parts.Length}";
            return false;
        }
        if (!_categories.TryGetValue(parts[1], out var category))
        {
            reason = $"неизвестная категория «{parts[1]}»";
            return false;
        }
        if (!_settlements.TryGetValue(parts[2], out var settlement))
        {
            reason = $"неизвестный населённый пункт «{parts[2]}»";
            return false;
        }
        if (!double.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var area) || area <= 0)
        {
            reason = $"площадь «{parts[4]}» — не положительное число";
            return false;
        }
        if (!int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out var rooms) || rooms < 0)
        {
            reason = $"число комнат «{parts[5]}» — не целое число";
            return false;
        }
        if (!decimal.TryParse(parts[6], NumberStyles.Number, CultureInfo.InvariantCulture, out var price) || price <= 0)
        {
            reason = $"цена «{parts[6]}» — не положительное число";
            return false;
        }
        if (!Enum.TryParse<ObjectStatus>(parts[7], out var status))
        {
            reason = $"неизвестный статус «{parts[7]}»";
            return false;
        }

        record = new ImportRecord(
            line.FileNo, line.LineNo, parts[0], category, settlement, parts[3], area, rooms, price, status);
        return true;
    }
}
