using labs.Core;

namespace labs.Lab13_CQRS;

/// <summary>
/// Результат выполнения команды: успех/отказ, идентификатор объекта и готовое
/// человечеческое сообщение. Write model возвращает только этот контракт —
/// наружу доменные сущности со стороны записи не отдаются.
/// </summary>
public sealed record CommandResult(bool Success, Guid ObjectId, string Message)
{
    public static CommandResult Ok(Guid objectId, string message) => new(true, objectId, message);

    public static CommandResult Fail(Guid objectId, string message) => new(false, objectId, message);
}

// ---------------------------------------------------------------------------
//  Команды (сторона записи): намерения изменить состояние каталога
// ---------------------------------------------------------------------------

/// <summary>Команда «добавить объект в каталог» (создаётся в статусе Draft).</summary>
public sealed record AddObjectCommand(
    string Title,
    int CategoryId,
    int SettlementId,
    string Address,
    double Area,
    decimal Price,
    int Rooms) : ICommand<CommandResult>;

/// <summary>Команда «изменить цену объекта».</summary>
public sealed record ChangePriceCommand(Guid ObjectId, decimal NewPrice) : ICommand<CommandResult>;

/// <summary>Команда «опубликовать объект» (Draft → Published).</summary>
public sealed record PublishObjectCommand(Guid ObjectId) : ICommand<CommandResult>;

/// <summary>Команда «снять объект с продажи» (→ Archived).</summary>
public sealed record RemoveFromSaleCommand(Guid ObjectId) : ICommand<CommandResult>;

/// <summary>
/// Write model — сторона записи CQRS. Хранит единственное «истинное» состояние
/// каталога (доменные сущности labs.Core), применяет команды, проверяет доменные
/// правила и после каждого факта дописывает событие в журнал. Read model ей
/// неизвестна: связь сторон — только через журнал событий.
/// </summary>
public sealed class RealEstateWriteStore
{
    private readonly List<RealEstateObject> _objects = [];
    private readonly IReadOnlyList<Category> _categories;
    private readonly IReadOnlyList<Settlement> _settlements;
    private readonly IEventLog _log;

    /// <summary>
    /// Начальное состояние тоже попадает в журнал как факты <see cref="ObjectAddedEvent"/>:
    /// проекция чтения строится из событий, а не копирует write model напрямую.
    /// </summary>
    public RealEstateWriteStore(
        IEnumerable<RealEstateObject> seedObjects,
        IReadOnlyList<Category> categories,
        IReadOnlyList<Settlement> settlements,
        IEventLog log)
    {
        _categories = categories ?? throw new ArgumentNullException(nameof(categories));
        _settlements = settlements ?? throw new ArgumentNullException(nameof(settlements));
        _log = log ?? throw new ArgumentNullException(nameof(log));

        foreach (var obj in seedObjects)
        {
            _objects.Add(obj);
            _log.Append(new ObjectAddedEvent(
                obj.Id, obj.Title, obj.Category.Name, obj.Settlement.Name,
                obj.Address, obj.Area, obj.Rooms, obj.Price, obj.Status));
        }
    }

    /// <summary>Число объектов в «системе записи».</summary>
    public int Count => _objects.Count;

    /// <summary>Категории (для команд, адресующихся по идентификатору).</summary>
    public IReadOnlyList<Category> Categories => _categories;

    /// <summary>Населённые пункты (для команд, адресующихся по идентификатору).</summary>
    public IReadOnlyList<Settlement> Settlements => _settlements;

    /// <summary>Команда AddObject: валидация ввода, создание черновика, факт ObjectAdded.</summary>
    public CommandResult AddObject(AddObjectCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.Title))
            return Reject(command, Guid.Empty, "название объекта не может быть пустым");
        if (command.Price <= 0)
            return Reject(command, Guid.Empty, $"цена должна быть положительной (получено {command.Price:N0} ₽)");

        var category = _categories.FirstOrDefault(c => c.Id == command.CategoryId);
        var settlement = _settlements.FirstOrDefault(s => s.Id == command.SettlementId);
        if (category is null)
            return Reject(command, Guid.Empty, $"категория с идентификатором {command.CategoryId} не найдена");
        if (settlement is null)
            return Reject(command, Guid.Empty, $"населённый пункт с идентификатором {command.SettlementId} не найден");

        var created = new RealEstateObject
        {
            Title = command.Title.Trim(),
            Category = category,
            Settlement = settlement,
            Address = command.Address,
            Area = command.Area,
            Rooms = command.Rooms,
            Price = command.Price,
            Status = ObjectStatus.Draft,
        };
        _objects.Add(created);
        _log.Append(new ObjectAddedEvent(
            created.Id, created.Title, category.Name, settlement.Name,
            created.Address, created.Area, created.Rooms, created.Price, created.Status));
        return CommandResult.Ok(created.Id, $"Объект «{created.Title}» добавлен в каталог (черновик).");
    }

    /// <summary>Команда ChangePrice: цена положительна, объект не Sold/Archived; факт PriceChanged.</summary>
    public CommandResult ChangePrice(ChangePriceCommand command)
    {
        var obj = Find(command.ObjectId);
        if (obj is null)
            return Reject(command, command.ObjectId, "объект не найден");
        if (command.NewPrice <= 0)
            return Reject(command, obj.Id, $"новая цена должна быть положительной (получено {command.NewPrice:N0} ₽)");
        if (obj.Status is ObjectStatus.Sold or ObjectStatus.Archived)
            return Reject(command, obj.Id, $"цена объекта в статусе {obj.Status} неизменяема");

        var oldPrice = obj.Price;
        obj.Price = command.NewPrice;
        _log.Append(new PriceChangedEvent(obj.Id, obj.Title, oldPrice, command.NewPrice));
        return CommandResult.Ok(obj.Id, $"Цена «{obj.Title}» изменена: {oldPrice:N0} ₽ → {command.NewPrice:N0} ₽.");
    }

    /// <summary>Команда PublishObject: публиковать можно только черновик; факт ObjectPublished.</summary>
    public CommandResult Publish(PublishObjectCommand command)
    {
        var obj = Find(command.ObjectId);
        if (obj is null)
            return Reject(command, command.ObjectId, "объект не найден");
        if (obj.Status != ObjectStatus.Draft)
            return Reject(command, obj.Id, $"публиковать можно только черновик (текущий статус — {obj.Status})");

        obj.Status = ObjectStatus.Published;
        _log.Append(new ObjectPublishedEvent(obj.Id, obj.Title));
        return CommandResult.Ok(obj.Id, $"Объект «{obj.Title}» опубликован.");
    }

    /// <summary>Команда RemoveFromSale: нельзя снять занятые (Reserved/Sold) и уже архивные; факт SaleRemoved.</summary>
    public CommandResult RemoveFromSale(RemoveFromSaleCommand command)
    {
        var obj = Find(command.ObjectId);
        if (obj is null)
            return Reject(command, command.ObjectId, "объект не найден");
        if (obj.Status is ObjectStatus.Reserved or ObjectStatus.Sold)
            return Reject(command, obj.Id, $"объект занят (статус {obj.Status}), снятие с продажи невозможно");
        if (obj.Status == ObjectStatus.Archived)
            return Reject(command, obj.Id, "объект уже в архиве");

        obj.Status = ObjectStatus.Archived;
        _log.Append(new SaleRemovedEvent(obj.Id, obj.Title));
        return CommandResult.Ok(obj.Id, $"Объект «{obj.Title}» снят с продажи (архив).");
    }

    private RealEstateObject? Find(Guid id) => _objects.FirstOrDefault(o => o.Id == id);

    /// <summary>Единая точка отказа: факт CommandRejected пишется в журнал (аудит), состояние не меняется.</summary>
    private CommandResult Reject(ICommand command, Guid objectId, string reason)
    {
        _log.Append(new CommandRejectedEvent(objectId, command.GetType().Name, reason));
        return CommandResult.Fail(objectId, reason);
    }
}

// ---------------------------------------------------------------------------
//  Обработчики команд: единственное назначение — передать команду write model
// ---------------------------------------------------------------------------

/// <summary>Обработчик AddObjectCommand.</summary>
public sealed class AddObjectHandler : ICommandHandler<AddObjectCommand, CommandResult>
{
    private readonly RealEstateWriteStore _store;

    public AddObjectHandler(RealEstateWriteStore store) =>
        _store = store ?? throw new ArgumentNullException(nameof(store));

    public CommandResult Handle(AddObjectCommand command) => _store.AddObject(command);
}

/// <summary>Обработчик ChangePriceCommand.</summary>
public sealed class ChangePriceHandler : ICommandHandler<ChangePriceCommand, CommandResult>
{
    private readonly RealEstateWriteStore _store;

    public ChangePriceHandler(RealEstateWriteStore store) =>
        _store = store ?? throw new ArgumentNullException(nameof(store));

    public CommandResult Handle(ChangePriceCommand command) => _store.ChangePrice(command);
}

/// <summary>Обработчик PublishObjectCommand.</summary>
public sealed class PublishObjectHandler : ICommandHandler<PublishObjectCommand, CommandResult>
{
    private readonly RealEstateWriteStore _store;

    public PublishObjectHandler(RealEstateWriteStore store) =>
        _store = store ?? throw new ArgumentNullException(nameof(store));

    public CommandResult Handle(PublishObjectCommand command) => _store.Publish(command);
}

/// <summary>Обработчик RemoveFromSaleCommand.</summary>
public sealed class RemoveFromSaleHandler : ICommandHandler<RemoveFromSaleCommand, CommandResult>
{
    private readonly RealEstateWriteStore _store;

    public RemoveFromSaleHandler(RealEstateWriteStore store) =>
        _store = store ?? throw new ArgumentNullException(nameof(store));

    public CommandResult Handle(RemoveFromSaleCommand command) => _store.RemoveFromSale(command);
}
