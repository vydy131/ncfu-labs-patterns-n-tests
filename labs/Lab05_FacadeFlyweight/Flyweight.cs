using labs.Core;

namespace labs.Lab05_FacadeFlyweight;

// ============================================================================
//  ПАТТЕРН FLYWEIGHT (Приспособленец): разделяемые справочные данные.
//  Каждый объект недвижимости ссылается на категорию (Category) и населённый
//  пункт (Settlement). Вместо собственной копии в каждом объявлении все
//  объявления делят между собой несколько неизменяемых экземпляров, которые
//  по ключу (Id) выдаёт фабрика приспособленцев.
//  Category и Settlement из labs.Core — приспособленцы: это маленькие
//  неизменяемые record'ы, которые повторяются в каждом объявлении.
// ============================================================================

/// <summary>
/// Фабрика приспособленцев (FlyweightFactory): выдаёт по ключу (Id) общий
/// экземпляр категории или населённого пункта, создавая/кэшируя его не более
/// одного раза. Дополнительно ведёт статистику обращений, чтобы можно было
/// наглядно показать экономию от разделения экземпляров.
/// </summary>
public sealed class SharedReferenceFactory
{
    private readonly Dictionary<int, Category> _categories;
    private readonly Dictionary<int, Settlement> _settlements;
    private readonly HashSet<int> _requestedCategoryIds = [];
    private readonly HashSet<int> _requestedSettlementIds = [];
    private int _categoryRequests;
    private int _settlementRequests;

    public SharedReferenceFactory()
    {
        _categories = SeedData.Categories().ToDictionary(c => c.Id);
        _settlements = SeedData.Settlements().ToDictionary(s => s.Id);
    }

    /// <summary>Число уникальных экземпляров категорий (приспособленцев).</summary>
    public int UniqueCategories => _categories.Count;

    /// <summary>Число уникальных экземпляров населённых пунктов (приспособленцев).</summary>
    public int UniqueSettlements => _settlements.Count;

    /// <summary>Сколько раз всего запрашивали категории.</summary>
    public int CategoryRequests => _categoryRequests;

    /// <summary>Сколько раз всего запрашивали населённые пункты.</summary>
    public int SettlementRequests => _settlementRequests;

    /// <summary>
    /// Копий категорий НЕ создано благодаря кэшу: обращения минус число
    /// реально затребованных разных Id.
    /// </summary>
    public int CategoryCopiesAvoided => _categoryRequests - _requestedCategoryIds.Count;

    /// <summary>Копий населённых пунктов НЕ создано благодаря кэшу.</summary>
    public int SettlementCopiesAvoided => _settlementRequests - _requestedSettlementIds.Count;

    /// <summary>
    /// Возвращает разделяемый экземпляр категории по Id. Первый вызов мог бы
    /// создать экземпляр, все последующие — берут его из кэша.
    /// </summary>
    public Category GetCategory(int id)
    {
        _categoryRequests++;
        _requestedCategoryIds.Add(id);
        return _categories.TryGetValue(id, out var category)
            ? category
            : throw new KeyNotFoundException($"Категория с Id={id} не найдена в справочнике.");
    }

    /// <summary>Возвращает разделяемый экземпляр населённого пункта по Id.</summary>
    public Settlement GetSettlement(int id)
    {
        _settlementRequests++;
        _requestedSettlementIds.Add(id);
        return _settlements.TryGetValue(id, out var settlement)
            ? settlement
            : throw new KeyNotFoundException($"Населённый пункт с Id={id} не найден в справочнике.");
    }

    /// <summary>
    /// Создаёт объявление, привязывая его к разделяемым экземплярам категории
    /// и населённого пункта: уникальные для объявления поля (заголовок, адрес,
    /// цена…) хранятся в самом объекте, а справочные данные — общие.
    /// </summary>
    public RealEstateObject CreateListing(
        string title, int categoryId, int settlementId, string address,
        double area, decimal price, int rooms, ObjectStatus status = ObjectStatus.Draft)
    {
        return new RealEstateObject
        {
            Title = title,
            Category = GetCategory(categoryId),
            Settlement = GetSettlement(settlementId),
            Address = address,
            Area = area,
            Price = price,
            Rooms = rooms,
            Status = status,
        };
    }
}
