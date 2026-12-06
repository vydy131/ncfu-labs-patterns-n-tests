namespace labs.Lab07_CommandIterator;

/// <summary>
/// <b>Iterator</b> (Итератор) — интерфейс последовательного доступа к элементам
/// агрегата с фильтрацией. Клиент работает только с <c>MoveNext</c>/<c>Current</c>
/// и не знает, как элементы хранятся внутри коллекции; фильтр отсеивает
/// «неинтересные» элементы прямо внутри обхода.
/// </summary>
/// <typeparam name="T">Тип элементов обхода.</typeparam>
public interface IFilteredIterator<out T>
{
    /// <summary>Текущий элемент (до первого <see cref="MoveNext"/> и после конца — default).</summary>
    T? Current { get; }

    /// <summary>Переходит к следующему элементу, удовлетворяющему фильтру.</summary>
    bool MoveNext();

    /// <summary>Возвращает итератор к началу для повторного обхода.</summary>
    void Reset();

    /// <summary>Сколько элементов источника просмотрено при обходах.</summary>
    int Examined { get; }

    /// <summary>Сколько элементов прошло фильтр и было выдано клиенту.</summary>
    int Matched { get; }

    /// <summary>Сколько условий фильтра сейчас активны.</summary>
    int FilterCount { get; }

    /// <summary>Добавляет ещё одно условие фильтра (все условия объединяются по «И»).</summary>
    IFilteredIterator<T> And(Func<T, bool> predicate);
}

/// <summary>
/// <b>ConcreteIterator</b> (Конкретный итератор) — реализует обход
/// <see cref="IReadOnlyList{T}"/> с одним или несколькими фильтрами
/// (все условия объединяются логическим «И»).
/// Ведёт счётчики <see cref="Examined"/> (просмотрено элементов) и
/// <see cref="Matched"/> (выдано клиенту), чтобы продемонстрировать,
/// что фильтрация выполняется на уровне итератора, а не клиента.
/// </summary>
/// <typeparam name="T">Тип элементов обхода.</typeparam>
public sealed class FilteredIterator<T> : IFilteredIterator<T>
{
    private readonly IReadOnlyList<T> _source;
    private readonly List<Func<T, bool>> _filters = [];
    private int _position = -1; // -1 = «до первого элемента»

    /// <summary>Создаёт итератор по источнику; фильтр может отсутствовать.</summary>
    public FilteredIterator(IReadOnlyList<T> source, Func<T, bool>? filter = null)
    {
        _source = source;
        if (filter is not null)
            _filters.Add(filter);
    }

    /// <summary>Сколько элементов источника было просмотрено при обходах.</summary>
    public int Examined { get; private set; }

    /// <summary>Сколько элементов прошло фильтр и было выдано клиенту.</summary>
    public int Matched { get; private set; }

    /// <summary>Сколько условий фильтра сейчас активны.</summary>
    public int FilterCount => _filters.Count;

    /// <summary>
    /// Добавляет ещё одно условие фильтра; возвращает самого себя,
    /// чтобы работали цепочки вида <c>iterator.And(...).And(...)</c>.
    /// </summary>
    public IFilteredIterator<T> And(Func<T, bool> predicate)
    {
        _filters.Add(predicate);
        return this;
    }

    /// <inheritdoc/>
    public T? Current =>
        _position is >= 0 && _position < _source.Count ? _source[_position] : default;

    /// <inheritdoc/>
    public bool MoveNext()
    {
        while (++_position < _source.Count)
        {
            Examined++;

            var passes = true;
            foreach (var filter in _filters)
            {
                if (filter(_source[_position]))
                    continue;
                passes = false;
                break;
            }

            if (!passes)
                continue;

            Matched++;
            return true;
        }

        return false;
    }

    /// <inheritdoc/>
    /// <remarks>Счётчики сбрасываются вместе с позицией — каждый обход «с нуля».</remarks>
    public void Reset()
    {
        _position = -1;
        Examined = 0;
        Matched = 0;
    }
}
