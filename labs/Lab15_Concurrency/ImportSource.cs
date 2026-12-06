using System.Globalization;
using labs.Core;

namespace labs.Lab15_Concurrency;

/// <summary>
/// Имитация «устаревшего» внешнего источника для массового импорта: несколько
/// CSV-«файлов», строки которых собраны из объектов ядра (SeedData, seed 42 —
/// детерминированно) плюс «битые» строки. Чтение имитирует медленный носитель
/// (пауза на каждую десятую строку) — именно поэтому источник вынесен в
/// отдельного Producer: пока он читает, потребители не простаивают.
/// </summary>
public sealed class CsvImportSource
{
    private static readonly string[] MalformedRows =
    [
        "Квартира №?;;Москва;ул. Битая, д. 1;60.0;2;7500000;Published",               // пустая категория
        "Дом №?;Дом;Атлантида;ул. Битая, д. 2;150.0;5;12000000;Published",            // неизвестный посёлок
        "Гараж №?;Гараж;Казань;ул. Битая, д. 3;нечто;0;300000;Draft",                 // площадь — не число
        "Офис №?;Офис;Уфа;ул. Битая, д. 4;88.0;0;десять_миллионов;Published",         // цена — не число
        "Участок №?;Земельный участок;Пермь;ул. Битая, д. 5;900.0;0;4500000;Продано", // неизвестный статус
        "Квартира №?;Квартира;Сочи;ул. Битая, д. 6;55.0;1;6900000",                   // слишком мало полей
    ];

    private readonly List<RealEstateObject> _catalog;

    public int Files { get; }
    public int RowsPerFile { get; }
    public int BadRowsPerFile { get; }

    /// <summary>Всего строк во всех «файлах» источника.</summary>
    public int TotalLines => Files * (RowsPerFile + BadRowsPerFile);

    public CsvImportSource(int files = 2, int rowsPerFile = 120, int badRowsPerFile = 5)
    {
        Files = files;
        RowsPerFile = rowsPerFile;
        BadRowsPerFile = badRowsPerFile;
        _catalog = SeedData.GenerateObjects(files * rowsPerFile); // ядро: фиксированный seed 42
    }

    /// <summary>Перебор всех строк всех «файлов» — Producer отдаёт их по одной.</summary>
    public IEnumerable<RawImportLine> ReadLines()
    {
        var badStep = (RowsPerFile + BadRowsPerFile) / BadRowsPerFile;
        for (var file = 1; file <= Files; file++)
        {
            var offset = (file - 1) * RowsPerFile; // каждый «файл» — свой срез каталога, без повторов
            var data = 0;
            for (var line = 1; line <= RowsPerFile + BadRowsPerFile; line++)
            {
                if (line % 10 == 0) Thread.Sleep(10); // имитация «медленного диска»
                if (line % badStep == 0)
                {
                    yield return new RawImportLine(file, line, MalformedRows[(file + line) % MalformedRows.Length]);
                }
                else
                {
                    var o = _catalog[offset + data++];
                    yield return new RawImportLine(file, line, string.Create(
                        CultureInfo.InvariantCulture,
                        $"{o.Title};{o.Category.Name};{o.Settlement.Name};{o.Address};{o.Area:F1};{o.Rooms};{o.Price:0};{o.Status}"));
                }
            }
        }
    }
}
