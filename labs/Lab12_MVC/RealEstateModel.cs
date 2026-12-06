using labs.Core;

namespace labs.Lab12_MVC;

/// <summary>Итог доменной операции модели: успех/отказ и пояснение для представления.</summary>
/// <param name="Success">Выполнена ли операция.</param>
/// <param name="Message">Сообщение пользователю (для View).</param>
public sealed record ModelResult(bool Success, string Message);

/// <summary>Сводная статистика каталога недвижимости (результат запроса модели).</summary>
public sealed record CatalogStatistics(
    int TotalCount,
    decimal TotalValue,
    decimal AveragePrice,
    IReadOnlyList<CategorySummary> Categories,
    IReadOnlyList<StatusSummary> Statuses);

/// <summary>Срез статистики по одной категории недвижимости.</summary>
public sealed record CategorySummary(string Name, int Count, decimal AveragePrice);

/// <summary>Срез статистики по одному статусу жизненного цикла.</summary>
public sealed record StatusSummary(ObjectStatus Status, int Count);

/// <summary>
/// Model (M) мини-MVC. Доменную суть несут типы ядра <c>labs.Core</c>
/// (<see cref="RealEstateObject"/>, <see cref="Category"/>, <see cref="Settlement"/>,
/// <see cref="SeedData"/>) — «модель = ядро» по SPEC.md. <see cref="RealEstateModel"/> —
/// каталог поверх ядра: хранит список объектов, выполняет запросы (чтение) и операции
/// записи, применяя доменные правила. Модель не знает ни о View, ни о Controller и
/// ничего не выводит на консоль.
/// </summary>
public sealed class RealEstateModel
{
    private readonly List<RealEstateObject> _items;

    /// <summary>Создаёт каталог на основе готового набора объектов ядра (SeedData).</summary>
    public RealEstateModel(List<RealEstateObject> items) =>
        _items = items ?? throw new ArgumentNullException(nameof(items));

    /// <summary>Все объекты каталога (запрос модели).</summary>
    public IReadOnlyList<RealEstateObject> All => _items;

    /// <summary>Число объектов в каталоге.</summary>
    public int Count => _items.Count;

    /// <summary>Поиск объекта по идентификатору (запрос модели).</summary>
    public RealEstateObject? FindById(Guid id) =>
        _items.FirstOrDefault(o => o.Id == id);

    /// <summary>Фильтрация объектов по произвольному предикату (запрос модели).</summary>
    public IEnumerable<RealEstateObject> Where(Func<RealEstateObject, bool> predicate) =>
        _items.Where(predicate);

    /// <summary>
    /// Операция записи: изменить цену. Доменные правила: цена положительна;
    /// у проданных и архивных объектов цена неизменяема.
    /// </summary>
    public ModelResult ChangePrice(Guid id, decimal newPrice)
    {
        var item = FindById(id);
        if (item is null)
            return new ModelResult(false, $"Объект с идентификатором {id} не найден.");
        if (newPrice <= 0)
            return new ModelResult(false, "Новая цена должна быть положительным числом.");
        if (item.Status is ObjectStatus.Sold or ObjectStatus.Archived)
            return new ModelResult(false, $"«{item.Title}»: цена неизменяема — статус объекта: {item.Status}.");

        var oldPrice = item.Price;
        item.Price = newPrice;
        return new ModelResult(true, $"«{item.Title}»: цена изменена {oldPrice:N0} ₽ → {newPrice:N0} ₽.");
    }

    /// <summary>Операция записи: опубликовать объект. Правило: публиковать можно только черновик.</summary>
    public ModelResult Publish(Guid id)
    {
        var item = FindById(id);
        if (item is null)
            return new ModelResult(false, $"Объект с идентификатором {id} не найден.");
        if (item.Status != ObjectStatus.Draft)
            return new ModelResult(false, $"«{item.Title}»: публиковать можно только черновик (текущий статус: {item.Status}).");

        item.Status = ObjectStatus.Published;
        return new ModelResult(true, $"«{item.Title}» ({item.Settlement.Name}) опубликован.");
    }

    /// <summary>Операция записи: снять объект с продажи. Правило: удалять можно только черновик или архив.</summary>
    public ModelResult RemoveFromSale(Guid id)
    {
        var item = FindById(id);
        if (item is null)
            return new ModelResult(false, $"Объект с идентификатором {id} не найден.");
        if (item.Status is not (ObjectStatus.Draft or ObjectStatus.Archived))
            return new ModelResult(false, $"«{item.Title}»: удалить можно только черновик или архивный объект (текущий статус: {item.Status}).");

        _items.Remove(item);
        return new ModelResult(true, $"«{item.Title}» снят с продажи и удалён из каталога (осталось {_items.Count}).");
    }

    /// <summary>Агрегатная статистика каталога (запрос модели).</summary>
    public CatalogStatistics Statistics()
    {
        var byCategory = _items
            .GroupBy(o => o.Category.Name)
            .OrderBy(g => g.Key)
            .Select(g => new CategorySummary(g.Key, g.Count(), Math.Round(g.Average(o => o.Price))))
            .ToList();
        var byStatus = Enum.GetValues<ObjectStatus>()
            .Select(s => new StatusSummary(s, _items.Count(o => o.Status == s)))
            .ToList();

        return new CatalogStatistics(
            _items.Count,
            _items.Sum(o => o.Price),
            _items.Count == 0 ? 0m : Math.Round(_items.Average(o => o.Price)),
            byCategory,
            byStatus);
    }
}
