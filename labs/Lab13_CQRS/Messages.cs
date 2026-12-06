namespace labs.Lab13_CQRS;

/// <summary>
/// Маркер команды — сообщения, изменяющего состояние системы (сторона записи, Command).
/// Команда формулируется в повелительном наклонении (AddObject, ChangePrice, Publish)
/// и выражает намерение пользователя, а не вопрос.
/// </summary>
public interface ICommand
{
}

/// <summary>
/// Команда, возвращающая результат выполнения: наследует маркер <see cref="ICommand"/>
/// и параметризуется типом результата (для «системных» сценариев достаточно ICommand без результата).
/// </summary>
/// <typeparam name="TResult">Тип результата обработки команды.</typeparam>
public interface ICommand<TResult> : ICommand
{
}

/// <summary>
/// Маркер запроса — сообщения только для чтения (сторона чтения, Query).
/// Запрос возвращает данные и по контракту не изменяет состояние системы.
/// </summary>
/// <typeparam name="TResult">Тип возвращаемых данных.</typeparam>
public interface IQuery<TResult>
{
}

/// <summary>
/// Обработчик команды стороны записи: получает команду и решает, как изменить состояние.
/// </summary>
public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand
{
    TResult Handle(TCommand command);
}

/// <summary>
/// Обработчик запроса стороны чтения: получает запрос и возвращает данные.
/// </summary>
public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    TResult Handle(TQuery query);
}

/// <summary>
/// Контракт шины — IMediator-подобного посредника между отправителем сообщений и
/// их обработчиками. Отправитель знает только сообщение и шину; конкретные
/// обработчики и модели ему неизвестны.
/// </summary>
public interface IMessageBus
{
    /// <summary>Доставить команду зарегистрированному обработчику стороны записи.</summary>
    TResult SendCommand<TResult>(ICommand<TResult> command);

    /// <summary>Доставить запрос зарегистрированному обработчику стороны чтения.</summary>
    TResult SendQuery<TResult>(IQuery<TResult> query);
}

/// <summary>
/// MessageBus — реализация роли «Mediator» CQRS: реестр «тип сообщения → обработчик».
/// Команды и запросы регистрируются раздельно, поэтому отправитель физически не может
/// отправить запрос обработчику записи и наоборот — разделение сторон закреплено в шине.
/// </summary>
public sealed class MessageBus : IMessageBus
{
    private readonly Dictionary<Type, Func<object, object?>> _routes = [];

    /// <summary>Сколько обработчиков зарегистрировано (команды + запросы).</summary>
    public int HandlersRegistered => _routes.Count;

    /// <summary>Счётчик отправленных команд (для демонстрации нагрузки сторон).</summary>
    public int CommandsDispatched { get; private set; }

    /// <summary>Счётчик отправленных запросов.</summary>
    public int QueriesDispatched { get; private set; }

    /// <summary>Зарегистрировать обработчик команды (сторона записи).</summary>
    public MessageBus RegisterCommand<TCommand, TResult>(ICommandHandler<TCommand, TResult> handler)
        where TCommand : ICommand
    {
        _routes[typeof(TCommand)] = message => handler.Handle((TCommand)message);
        return this;
    }

    /// <summary>Зарегистрировать обработчик запроса (сторона чтения).</summary>
    public MessageBus RegisterQuery<TQuery, TResult>(IQueryHandler<TQuery, TResult> handler)
        where TQuery : IQuery<TResult>
    {
        _routes[typeof(TQuery)] = message => handler.Handle((TQuery)message);
        return this;
    }

    /// <inheritdoc />
    public TResult SendCommand<TResult>(ICommand<TResult> command)
    {
        var route = FindRoute(command.GetType(), $"команда {command.GetType().Name}");
        CommandsDispatched++;
        return (TResult)route(command)!;
    }

    /// <inheritdoc />
    public TResult SendQuery<TResult>(IQuery<TResult> query)
    {
        var route = FindRoute(query.GetType(), $"запрос {query.GetType().Name}");
        QueriesDispatched++;
        return (TResult)route(query)!;
    }

    private Func<object, object?> FindRoute(Type messageType, string description)
    {
        if (!_routes.TryGetValue(messageType, out var route))
            throw new InvalidOperationException(
                $"Шина не нашла обработчик: для {description} нет зарегистрированного обработчика.");
        return route;
    }
}
