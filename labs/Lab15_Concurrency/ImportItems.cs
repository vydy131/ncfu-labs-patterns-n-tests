using labs.Core;

namespace labs.Lab15_Concurrency;

/// <summary>
/// Сырая строка «устаревшего» CSV-источника — элемент потока данных
/// между Producer (чтение) и Consumer (разбор).
/// </summary>
public readonly record struct RawImportLine(int FileNo, int LineNo, string Text);

/// <summary>Разобранная и провалидированная запись импорта — то, что уходит на пересчёт цены.</summary>
public sealed record ImportRecord(
    int FileNo,
    int LineNo,
    string Title,
    Category Category,
    Settlement Settlement,
    string Address,
    double Area,
    int Rooms,
    decimal OldPrice,
    ObjectStatus Status);

/// <summary>Отклонённая строка: не прошла валидацию на стадии «разбор».</summary>
public sealed record ImportRejection(int FileNo, int LineNo, string Text, string Reason);

/// <summary>Результат пересчёта цены одного объекта: старая цена, новая цена, изменилась ли.</summary>
public sealed record RecalcResult(RealEstateObject Object, decimal OldPrice, decimal NewPrice, bool Changed);
