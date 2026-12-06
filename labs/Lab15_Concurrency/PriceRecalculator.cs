using labs.Core;

namespace labs.Lab15_Concurrency;

/// <summary>
/// Стадия «пересчёт цен»: детерминированная функция над записью импорта —
/// региональный коэффициент (по населённости пункта) × категорийный
/// коэффициент. Проданные и архивные объекты цены не меняют. Состояния нет —
/// потокобезопасен, безопасно распределяется по нескольким Consumer-потокам.
/// </summary>
public sealed class PriceRecalculator
{
    private static readonly Dictionary<string, decimal> CategoryFactors = new()
    {
        ["Квартира"] = 1.05m,
        ["Дом"] = 1.03m,
        ["Коммерческая"] = 1.08m,
        ["Земельный участок"] = 1.02m,
        ["Гараж"] = 0.98m,
        ["Офис"] = 1.06m,
    };

    private const decimal MaxRegionUplift = 0.15m;
    private const int RegionBaselinePopulation = 13_000_000;

    public RecalcResult Recalculate(ImportRecord rec)
    {
        var regionFactor = 1m + MaxRegionUplift
            * Math.Min(rec.Settlement.Population, RegionBaselinePopulation) / RegionBaselinePopulation;
        var categoryFactor = CategoryFactors.GetValueOrDefault(rec.Category.Name, 1m);

        var newPrice = rec.Status is ObjectStatus.Sold or ObjectStatus.Archived
            ? rec.OldPrice
            : Math.Round(rec.OldPrice * categoryFactor * regionFactor, 0);

        var obj = new RealEstateObject
        {
            Title = rec.Title,
            Category = rec.Category,
            Settlement = rec.Settlement,
            Address = rec.Address,
            Area = rec.Area,
            Rooms = rec.Rooms,
            Price = newPrice,
            Status = rec.Status,
        };
        return new RecalcResult(obj, rec.OldPrice, newPrice, Changed: newPrice != rec.OldPrice);
    }
}
