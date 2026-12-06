using labs.Core;

namespace labs.Lab09_MediatorMemento;

// ==========================================================================
//  Паттерн Mediator: посредник согласует поля формы редактирования карточки
//  объекта недвижимости. Виджеты-коллеги не держат ссылок друг на друга —
//  все правила совместного поведения собраны в одном классе FormMediator.
// ==========================================================================

/// <summary>
/// <b>Mediator</b> — интерфейс посредника. Коллеги уведомляют его о событиях
/// и запросах; прямых ссылок между виджетами нет.
/// </summary>
public interface IFormMediator
{
    /// <summary>Событие от виджета: изменилось значение поля.</summary>
    void Notify(FormWidget sender, string eventName);

    /// <summary>Запрос от виджета: пользователь пытался ввести значение в заблокированное поле.</summary>
    void NotifyLocked(FormWidget sender);
}

/// <summary>
/// Базовый <b>Colleague</b> — виджет формы. Хранит ссылку только на посредника
/// и сообщает ему обо всех изменениях через <see cref="Changed"/>; о других
/// виджетах ничего не знает. Доступность поля и причина блокировки назначаются
/// посредником, а не самим виджетом.
/// </summary>
public abstract class FormWidget
{
    /// <summary>Имя виджета — для журнала посредника и печати формы.</summary>
    public string Name { get; }

    /// <summary>Единственная ссылка виджета — на посредника.</summary>
    protected IFormMediator Mediator { get; }

    /// <summary>Поле доступно для ввода; управляется посредником.</summary>
    public bool Enabled { get; internal set; } = true;

    /// <summary>Почему поле заблокировано — для журнала и подсказок.</summary>
    public string LockReason { get; internal set; } = "поле заблокировано посредником";

    protected FormWidget(string name, IFormMediator mediator)
    {
        Name = name;
        Mediator = mediator;
    }

    /// <summary>Сообщить посреднику о событии в этом виджете.</summary>
    protected void Changed(string eventName) => Mediator.Notify(this, eventName);

    internal void Lock(string reason)
    {
        Enabled = false;
        LockReason = reason;
    }

    internal void Unlock()
    {
        Enabled = true;
        LockReason = "поле заблокировано посредником";
    }

    /// <summary>Суффикс для печати состояния виджета.</summary>
    protected string LockSuffix => Enabled ? string.Empty : $" [заблокировано — {LockReason}]";
}

/// <summary>Базовый однострочный текстовый виджет.</summary>
public abstract class TextField : FormWidget
{
    public string Value { get; private set; } = string.Empty;

    protected TextField(string name, IFormMediator mediator) : base(name, mediator) { }

    /// <summary>Пользователь изменил текст; ввод в заблокированное поле отклоняется.</summary>
    public void Set(string value)
    {
        if (!Enabled)
        {
            Mediator.NotifyLocked(this);
            return;
        }
        Value = value;
        Changed(EventName);
    }

    internal void LoadValue(string value) => Value = value;

    /// <summary>Имя события, которое виджет отправляет посреднику.</summary>
    protected virtual string EventName => "TextChanged";

    public override string ToString() => $"{Name}: «{Value}»{LockSuffix}";
}

/// <summary><b>ConcreteColleague</b> — поле «Название».</summary>
public sealed class TitleField : TextField
{
    public TitleField(IFormMediator mediator) : base("Название", mediator) { }
    protected override string EventName => "TitleChanged";
}

/// <summary><b>ConcreteColleague</b> — поле «Адрес».</summary>
public sealed class AddressField : TextField
{
    public AddressField(IFormMediator mediator) : base("Адрес", mediator) { }
    protected override string EventName => "AddressChanged";
}

/// <summary><b>ConcreteColleague</b> — список «Категория».</summary>
public sealed class CategoryBox : FormWidget
{
    private readonly List<Category> _options = [];

    public CategoryBox(IFormMediator mediator) : base("Категория", mediator) { }

    /// <summary>Заполнить список опциями (вызывается один раз при сборке формы).</summary>
    public void Load(IEnumerable<Category> options)
    {
        _options.Clear();
        _options.AddRange(options);
    }

    public int SelectedId { get; private set; }

    public Category Selected => _options.First(c => c.Id == SelectedId);

    public void Select(int id)
    {
        if (!Enabled)
        {
            Mediator.NotifyLocked(this);
            return;
        }
        if (SelectedId == id) return;
        SelectedId = id;
        Changed("CategoryChanged");
    }

    internal void LoadValue(int id) => SelectedId = id;

    public override string ToString() => $"{Name}: {Selected.Name}{LockSuffix}";
}

/// <summary><b>ConcreteColleague</b> — список «Населённый пункт».</summary>
public sealed class SettlementBox : FormWidget
{
    private readonly List<Settlement> _options = [];

    public SettlementBox(IFormMediator mediator) : base("Посёлок", mediator) { }

    public void Load(IEnumerable<Settlement> options)
    {
        _options.Clear();
        _options.AddRange(options);
    }

    public int SelectedId { get; private set; }

    public Settlement Selected => _options.First(c => c.Id == SelectedId);

    public void Select(int id)
    {
        if (!Enabled)
        {
            Mediator.NotifyLocked(this);
            return;
        }
        if (SelectedId == id) return;
        SelectedId = id;
        Changed("SettlementChanged");
    }

    internal void LoadValue(int id) => SelectedId = id;

    public override string ToString() => $"{Name}: {Selected}{LockSuffix}";
}

/// <summary><b>ConcreteColleague</b> — числовое поле «Площадь».</summary>
public sealed class AreaField : FormWidget
{
    public AreaField(IFormMediator mediator) : base("Площадь", mediator) { }

    public double Value { get; private set; }

    public void Set(double value)
    {
        if (!Enabled)
        {
            Mediator.NotifyLocked(this);
            return;
        }
        Value = value;
        Changed("AreaChanged");
    }

    internal void LoadValue(double value) => Value = value;

    public override string ToString() => $"{Name}: {Value:F1} м²{LockSuffix}";
}

/// <summary><b>ConcreteColleague</b> — числовое поле «Комнат».</summary>
public sealed class RoomsField : FormWidget
{
    public RoomsField(IFormMediator mediator) : base("Комнат", mediator) { }

    public int Value { get; private set; }

    public void Set(int value)
    {
        if (!Enabled)
        {
            Mediator.NotifyLocked(this);
            return;
        }
        Value = value;
        Changed("RoomsChanged");
    }

    internal void LoadValue(int value) => Value = value;

    /// <summary>Посредник очищает поле при смене категории на «безкомнатную».</summary>
    internal void Clear() => Value = 0;

    public override string ToString() => $"{Name}: {Value}{LockSuffix}";
}

/// <summary><b>ConcreteColleague</b> — денежное поле «Цена, ₽».</summary>
public sealed class PriceField : FormWidget
{
    public PriceField(IFormMediator mediator) : base("Цена, ₽", mediator) { }

    public decimal Value { get; private set; }

    /// <summary>Цена введена пользователем вручную — автоподсказки посредника отключены.</summary>
    public bool Manual { get; private set; }

    /// <summary>Пояснение происхождения цены (авторасчёт / введена пользователем / причина блокировки).</summary>
    public string Hint { get; private set; } = string.Empty;

    public void SetManual(decimal value)
    {
        if (!Enabled)
        {
            Mediator.NotifyLocked(this);
            return;
        }
        Value = value;
        Manual = true;
        Hint = "введена пользователем";
        Changed("PriceChanged");
    }

    /// <summary>Посредник подставляет расчётную цену-подсказку (только пока цена не введена вручную).</summary>
    internal void Suggest(decimal value, string hint)
    {
        Value = value;
        Manual = false;
        Hint = hint;
    }

    internal void LockPrice(string reason)
    {
        Lock(reason);
        Hint = reason;
    }

    internal void UnlockPrice()
    {
        Unlock();
        Hint = Manual ? "введена пользователем" : string.Empty;
    }

    internal void LoadValue(decimal value) => Value = value;

    internal void ResetManual()
    {
        Manual = false;
        Hint = string.Empty;
    }

    public override string ToString() =>
        $"{Name}: {Value:N0} ₽{(Hint.Length > 0 ? $" ({Hint})" : string.Empty)}{LockSuffix}";
}

/// <summary><b>ConcreteColleague</b> — список «Статус» объекта.</summary>
public sealed class StatusBox : FormWidget
{
    public StatusBox(IFormMediator mediator) : base("Статус", mediator) { }

    public ObjectStatus Selected { get; private set; }

    public void Select(ObjectStatus status)
    {
        if (!Enabled)
        {
            Mediator.NotifyLocked(this);
            return;
        }
        if (Selected == status) return;
        Selected = status;
        Changed("StatusChanged");
    }

    internal void LoadValue(ObjectStatus status) => Selected = status;

    public override string ToString() => $"{Name}: {Selected}{LockSuffix}";
}

/// <summary>
/// <b>ConcreteMediator</b> — посредник формы редактирования карточки объекта
/// недвижимости. Создаёт все виджеты, знает их и реализует правила согласования:
/// наличие комнат по категории, авторасчёт цены по площади и категории,
/// блокировки полей по статусу, контроль ввода в заблокированные поля.
/// Виджеты об этих правилах ничего не знают.
/// </summary>
public sealed class FormMediator : IFormMediator
{
    /// <summary>Ставка стоимости квадратного метра по категориям (для авторасчёта цены).</summary>
    private static readonly IReadOnlyDictionary<string, decimal> RatePerM2 =
        new Dictionary<string, decimal>
        {
            ["Квартира"] = 120_000m,
            ["Дом"] = 120_000m,
            ["Коммерческая"] = 250_000m,
            ["Офис"] = 250_000m,
            ["Гараж"] = 60_000m,
            ["Земельный участок"] = 25_000m,
        };

    /// <summary>Категории, для которых комнаты обязательны.</summary>
    private static readonly IReadOnlySet<string> RoomsRequired =
        new HashSet<string> { "Квартира", "Дом" };

    public TitleField Title { get; }
    public AddressField Address { get; }
    public CategoryBox Category { get; }
    public SettlementBox Settlement { get; }
    public AreaField Area { get; }
    public RoomsField Rooms { get; }
    public PriceField Price { get; }
    public StatusBox Status { get; }

    /// <summary>Журнал решений посредника — для демонстрации и отладки.</summary>
    public List<string> Log { get; } = [];

    public FormMediator()
    {
        Title = new TitleField(this);
        Address = new AddressField(this);
        Category = new CategoryBox(this);
        Settlement = new SettlementBox(this);
        Area = new AreaField(this);
        Rooms = new RoomsField(this);
        Price = new PriceField(this);
        Status = new StatusBox(this);
    }

    /// <summary>Заполнить форму из объекта ядра и применить правила согласования.</summary>
    public void Load(RealEstateObject source)
    {
        foreach (var widget in Widgets) widget.Unlock();
        Title.LoadValue(source.Title);
        Address.LoadValue(source.Address);
        Category.LoadValue(source.Category.Id);
        Settlement.LoadValue(source.Settlement.Id);
        Area.LoadValue(source.Area);
        Rooms.LoadValue(source.Rooms);
        Price.ResetManual();
        Price.LoadValue(source.Price);
        Status.LoadValue(source.Status);
        Log.Clear();
        Log.Add($"посредник: форма заполнена из объекта «{source.Title}», применяю правила согласования");
        ApplyStatusRules();
    }

    /// <summary>Обработка событий виджетов: посредник сам решает, на что это влияет.</summary>
    public void Notify(FormWidget sender, string eventName)
    {
        switch (eventName)
        {
            case "CategoryChanged":
                Log.Add($"посредник: «{sender.Name}» → {Category.Selected.Name}");
                ApplyCategoryRules(recalculatePrice: true);
                break;
            case "SettlementChanged":
                Log.Add($"посредник: «{sender.Name}» → {Settlement.Selected} (с остальными полями согласовать нечего)");
                break;
            case "TitleChanged":
            case "AddressChanged":
                Log.Add($"посредник: «{sender.Name}» обновлено (на правила формы не влияет)");
                break;
            case "AreaChanged":
                Log.Add($"посредник: «{sender.Name}» → {Area.Value:F1} м²");
                SuggestPrice($"площадь {Area.Value:F0} м²");
                break;
            case "RoomsChanged":
                Log.Add($"посредник: «{sender.Name}» → {Rooms.Value}");
                CheckRooms();
                break;
            case "PriceChanged":
                Log.Add($"посредник: цена введена вручную ({Price.Value:N0} ₽) — авторасчёт цены отключён");
                break;
            case "StatusChanged":
                Log.Add($"посредник: «{sender.Name}» → {Status.Selected}");
                ApplyStatusRules();
                break;
        }
    }

    /// <summary>Ввод в заблокированное поле отклоняется — посредник поясняет причину.</summary>
    public void NotifyLocked(FormWidget sender) =>
        Log.Add($"посредник: ввод в «{sender.Name}» отклонён — {sender.LockReason}");

    /// <summary>Правило: наличие и значение комнат зависят от категории.</summary>
    private void ApplyCategoryRules(bool recalculatePrice)
    {
        if (RoomsRequired.Contains(Category.Selected.Name))
        {
            if (!Rooms.Enabled)
                Log.Add("посредник: «Комнат» доступно — категория подразумевает комнаты");
            Rooms.Unlock();
        }
        else
        {
            if (Rooms.Enabled)
            {
                if (Rooms.Value != 0)
                    Log.Add($"посредник: «Комнат» очищено (было {Rooms.Value}) — для «{Category.Selected.Name}» комнат не бывает");
                else
                    Log.Add($"посредник: «Комнат» заблокировано — для «{Category.Selected.Name}» комнат не бывает");
                Rooms.Clear();
                Rooms.Lock($"для «{Category.Selected.Name}» комнат не бывает");
            }
            else if (Rooms.Value != 0)
            {
                Rooms.Clear();
            }
        }
        if (recalculatePrice)
            SuggestPrice($"категория «{Category.Selected.Name}»");
    }

    /// <summary>Правило: цена-подсказка = площадь × ставка категории, пока пользователь не ввёл цену сам.</summary>
    private void SuggestPrice(string reason)
    {
        if (Price.Manual)
        {
            Log.Add("посредник: цена зафиксирована пользователем — подсказка не применяется");
            return;
        }
        if (!RatePerM2.TryGetValue(Category.Selected.Name, out var rate)) return;
        var suggested = Math.Round((decimal)Area.Value * rate, 0);
        Price.Suggest(suggested, $"авторасчёт: {Area.Value:F0} м² × {rate:N0} ₽/м², {reason}");
        Log.Add($"посредник: цена-подсказка обновлена → {suggested:N0} ₽ ({reason})");
    }

    /// <summary>Правило: комнаты обязательны для квартир и домов.</summary>
    private void CheckRooms()
    {
        if (RoomsRequired.Contains(Category.Selected.Name) && Rooms.Value <= 0)
            Log.Add("посредник: внимание — для квартиры/дома число комнат должно быть больше нуля");
        else
            Log.Add("посредник: значение «Комнат» согласовано с категорией");
    }

    /// <summary>Правило: статус объекта управляет доступностью полей формы.</summary>
    private void ApplyStatusRules()
    {
        switch (Status.Selected)
        {
            case ObjectStatus.Reserved:
                foreach (var widget in Widgets)
                {
                    if (ReferenceEquals(widget, Price)) Price.LockPrice("объект зарезервирован — цена заморожена");
                    else widget.Unlock();
                }
                Log.Add("посредник: «Цена» заблокирована — зарезервированный объект нельзя переоценить");
                ApplyCategoryRules(recalculatePrice: false);
                break;
            case ObjectStatus.Sold:
            case ObjectStatus.Archived:
                foreach (var widget in Widgets)
                    if (!ReferenceEquals(widget, Status))
                        widget.Lock("объект продан или в архиве — форма только для чтения");
                Log.Add("посредник: все поля заблокированы, кроме «Статус» — форма в режиме просмотра");
                break;
            default: // Draft, Published — правка разрешена
                foreach (var widget in Widgets)
                {
                    if (ReferenceEquals(widget, Price)) Price.UnlockPrice();
                    else widget.Unlock();
                }
                Log.Add("посредник: поля формы разблокированы (статус допускает правку)");
                ApplyCategoryRules(recalculatePrice: false);
                break;
        }
    }

    /// <summary>Согласованная проверка формы перед сохранением.</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Title.Value))
            errors.Add("не заполнено название");
        if (string.IsNullOrWhiteSpace(Address.Value))
            errors.Add("не заполнен адрес");
        if (Area.Value <= 0)
            errors.Add("площадь должна быть положительной");
        if (Price.Value <= 0)
            errors.Add("цена должна быть положительной");
        if (RoomsRequired.Contains(Category.Selected.Name) && Rooms.Value <= 0)
            errors.Add($"для категории «{Category.Selected.Name}» укажите число комнат");
        return errors;
    }

    /// <summary>
    /// Служебный метод демонстрации: перенос согласованных значений формы
    /// в объект ядра. Вызывается только после успешной <see cref="Validate"/>.
    /// </summary>
    public void CopyTo(RealEstateObject target)
    {
        target.Title = Title.Value;
        target.Address = Address.Value;
        target.Category = Category.Selected;
        target.Settlement = Settlement.Selected;
        target.Area = Area.Value;
        target.Rooms = Rooms.Value;
        target.Price = Price.Value;
        target.Status = Status.Selected;
    }

    /// <summary>Все виджеты, которыми управляет посредник.</summary>
    private FormWidget[] Widgets =>
        [Title, Address, Category, Settlement, Area, Rooms, Price, Status];
}
