using System.Collections.Concurrent;

namespace labs.Lab15_Concurrency;

/// <summary>
/// Ограниченный буфер — «канал» между Producer и Consumer (паттерн
/// Producer/Consumer) поверх <see cref="BlockingCollection{T}"/>:
/// Producer блокируется при заполненном буфере (обратное давление,
/// backpressure — источник не «затопит» потребителей), Consumer блокируется
/// при пустом буфере до сигнала <see cref="Complete"/> («конец потока данных»).
/// </summary>
public sealed class BoundedBuffer<T>
{
    private readonly BlockingCollection<T> _items;

    public BoundedBuffer(int capacity) =>
        _items = new BlockingCollection<T>(capacity);

    /// <summary>Вместимость буфера (ограничение по памяти).</summary>
    public int Capacity => _items.BoundedCapacity;

    /// <summary>Сколько элементов лежит в буфере прямо сейчас.</summary>
    public int Count => _items.Count;

    /// <summary>Producer: положить элемент; блокируется, пока буфер полон.
    /// Прерывается по токену отмены (иначе Producer мог бы зависнуть в полном
    /// буфере после того, как потребители уже остановились).</summary>
    public void Produce(T item, CancellationToken cancellationToken = default) =>
        _items.Add(item, cancellationToken);

    /// <summary>
    /// Consumer: последовательность элементов «пока не придёт Complete()»;
    /// блокируется на пустом буфере. Поддерживает отмену ожидания
    /// (бросает <see cref="OperationCanceledException"/>).
    /// </summary>
    public IEnumerable<T> Consume(CancellationToken cancellationToken = default) =>
        _items.GetConsumingEnumerable(cancellationToken);

    /// <summary>Producer: новых элементов не будет — потребители корректно завершатся.</summary>
    public void Complete() => _items.CompleteAdding();
}
