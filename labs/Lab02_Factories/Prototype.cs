using labs.Core;

namespace labs.Lab02_Factories;

// ============================================================================
//  ПАТТЕРН PROTOTYPE: библиотека типовых шаблонов объявлений о недвижимости.
//  Новый объект создаётся не «с нуля», а клонированием заранее настроенного
//  прототипа с последующей донастройкой.
// ============================================================================

/// <summary>Обобщённый интерфейс прототипа: умеет порождать копию самого себя.</summary>
public interface IPrototype<TSelf> where TSelf : IPrototype<TSelf>
{
    /// <summary>Создаёт копию объекта.</summary>
    TSelf Clone();
}

/// <summary>
/// Конкретный прототип: типовой шаблон объявления.
/// <para>
/// Семантика клонирования: изменяемые поля (название, адрес, площадь, цена,
/// комнаты, статус) копируются в новый экземпляр <see cref="RealEstateObject"/>,
/// который получает собственный <see cref="RealEstateObject.Id"/> — клон является
/// новой сущностью, а не ссылкой на прототип. Неизменяемые record-ссылки
/// <see cref="Category"/> и <see cref="Settlement"/> сознательно разделяются:
/// их состояние изменить нельзя, поэтому копирование им не требуется.
/// Клон всегда получает статус Draft — публикацией управляет агент.
/// </para>
/// </summary>
public sealed class RealEstateTemplate : IPrototype<RealEstateTemplate>
{
    private readonly RealEstateObject _template;

    /// <param name="template">Типовой объект-образец, из которого клонируются копии.</param>
    public RealEstateTemplate(RealEstateObject template) => _template = template;

    /// <summary>Имя шаблона в библиотеке прототипов.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Идентификатор объекта-образца (для демонстрации независимости копий).</summary>
    public Guid TemplateId => _template.Id;

    /// <inheritdoc />
    public RealEstateTemplate Clone()
    {
        var copy = new RealEstateObject
        {
            Title = _template.Title,
            Category = _template.Category,     // неизменяемый record — разделяем
            Settlement = _template.Settlement, // неизменяемый record — разделяем
            Address = _template.Address,
            Area = _template.Area,
            Price = _template.Price,
            Rooms = _template.Rooms,
            Status = ObjectStatus.Draft, // копия начинает жизнь как черновик
        };
        return new RealEstateTemplate(copy) { Name = Name };
    }

    /// <summary>
    /// Клонирование с донастройкой — типовой сценарий «шаблон + правки агента»:
    /// сначала создаётся копия прототипа, затем к ней применяется делегат.
    /// </summary>
    public RealEstateTemplate CloneWith(Action<RealEstateObject> configure)
    {
        var clone = Clone();
        configure(clone._template);
        return clone;
    }

    /// <summary>Извлекает объект недвижимости, представленный этим шаблоном/копией.</summary>
    public RealEstateObject Unwrap() => _template;

    public override string ToString() => $"{Name}: {_template}";
}

/// <summary>
/// Реестр прототипов: библиотека типовых шаблонов объявлений. Клиенты берут
/// из неё готовый прототип и клонируют его одним вызовом, не зная деталей
/// внутреннего состояния шаблона.
/// </summary>
public sealed class PrototypeRegistry
{
    private readonly Dictionary<string, RealEstateTemplate> _templates =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Регистрирует (или заменяет) шаблон по его имени.</summary>
    public void Register(RealEstateTemplate template) =>
        _templates[template.Name] = template;

    /// <summary>Возвращает зарегистрированный прототип по имени.</summary>
    public RealEstateTemplate Get(string name) =>
        _templates.TryGetValue(name, out var template)
            ? template
            : throw new KeyNotFoundException($"Шаблон «{name}» не зарегистрирован.");

    /// <summary>Создаёт настроенную копию шаблона из реестра одним вызовом.</summary>
    public RealEstateObject CreateFrom(string name, Action<RealEstateObject>? configure = null)
    {
        var clone = Get(name).CloneWith(configure ?? (_ => { }));
        return clone.Unwrap();
    }
}
