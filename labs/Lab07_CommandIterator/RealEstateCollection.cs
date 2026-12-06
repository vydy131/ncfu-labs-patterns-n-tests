using labs.Core;

namespace labs.Lab07_CommandIterator;

/// <summary>
/// Совмещает две роли:
/// <list type="number">
/// <item><b>Receiver</b> (Получатель) для паттерна <b>Command</b> — хранит
/// объекты недвижимости и выполняет «механические» примитивы
/// (<see cref="Add"/>, <see cref="Insert"/>, <see cref="RemoveAt"/>),
/// из которых собраны команды Add/Edit/Delete;</item>
/// <item><b>Aggregate</b> (Агрегат) для паттерна <b>Iterator</b> — создаёт
/// отфильтрованные итераторы по своей коллекции
/// (<see cref="CreateFilteredIterator"/>).</item>
/// </list>
/// Сама коллекция не знает ни про команды, ни про историю откатов — она лишь
/// предоставляет примитивы; вся «умная» логика живёт в командах.
/// </summary>
public sealed class RealEstateCollection
{
    private readonly List<RealEstateObject> _items;

    /// <summary>Создаёт коллекцию; начальные данные копируются.</summary>
    public RealEstateCollection(IEnumerable<RealEstateObject>? initial = null) =>
        _items = initial?.ToList() ?? [];

    /// <summary>Число объектов в коллекции.</summary>
    public int Count => _items.Count;

    /// <summary>Поиск объекта по идентификатору (или null).</summary>
    public RealEstateObject? Find(Guid id) =>
        _items.FirstOrDefault(o => o.Id == id);

    /// <summary>Позиция объекта по идентификатору (или −1).</summary>
    public int IndexOf(Guid id) =>
        _items.FindIndex(o => o.Id == id);

    /// <summary>Примитив Receiver: добавить объект в конец.</summary>
    public void Add(RealEstateObject item) => _items.Add(item);

    /// <summary>Примитив Receiver: вставить объект в указанную позицию.</summary>
    public void Insert(int index, RealEstateObject item) =>
        _items.Insert(Math.Clamp(index, 0, _items.Count), item);

    /// <summary>Примитив Receiver: удалить объект в позиции и вернуть его.</summary>
    public RealEstateObject RemoveAt(int index)
    {
        var item = _items[index];
        _items.RemoveAt(index);
        return item;
    }

    /// <summary>
    /// Примитив Aggregate: создать итератор по коллекции; фильтр может
    /// отсутствовать (тогда итератор обходит все элементы подряд).
    /// </summary>
    public IFilteredIterator<RealEstateObject> CreateFilteredIterator(
        Func<RealEstateObject, bool>? filter = null) =>
        new FilteredIterator<RealEstateObject>(_items, filter);
}
