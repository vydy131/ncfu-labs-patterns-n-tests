namespace labs.Lab10_ObserverState;

/// <summary>
/// Observer: наблюдатель за изменением данных. Субъект уведомляет его методом
/// <see cref="OnEvent"/> о каждом событии; конкретные наблюдатели сами решают,
/// что для них значимо и как реагировать.
/// </summary>
public interface INotificationObserver
{
    /// <summary>Имя наблюдателя (для журналов и демонстрации).</summary>
    string Name { get; }

    /// <summary>Уведомление о событии — единственный канал связи с субъектом.</summary>
    void OnEvent(RealEstateEvent e);
}
