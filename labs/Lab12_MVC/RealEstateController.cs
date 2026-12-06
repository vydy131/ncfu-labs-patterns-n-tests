using labs.Core;

namespace labs.Lab12_MVC;

/// <summary>
/// Controller (C) мини-MVC: интерпретирует действия «пользователя», валидирует вход,
/// выполняет операции над моделью и решает, какие представления показать.
/// В интерактивном GUI методы контроллера вызывались бы из обработчиков меню;
/// в этой лабораторной их вызывает <see cref="Lab12Demo.Run()"/>, имитируя выбор
/// пунктов меню без Console.ReadLine. Контроллер — единственная точка связи
/// View и Model: он знает оба компонента, но они друг о друге — нет.
/// </summary>
public sealed class RealEstateController
{
    /// <summary>Размер выборки «по умолчанию» для списочных действий.</summary>
    public const int DefaultPageSize = 8;

    private readonly RealEstateModel _model;
    private readonly ConsoleView _view;

    public RealEstateController(RealEstateModel model, ConsoleView view)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _view = view ?? throw new ArgumentNullException(nameof(view));
    }

    // ------------------------------------------------------------------
    //  Действия чтения (запросы модели → выбор представления)
    // ------------------------------------------------------------------

    /// <summary>Показать начало каталога.</summary>
    public void ShowCatalog(int limit = DefaultPageSize)
    {
        var items = _model.All.Take(limit).ToList();
        _view.RenderTable($"Каталог недвижимости (первые {items.Count} из {_model.Count})", items);
    }

    /// <summary>Показать объекты одной категории.</summary>
    public void ShowByCategory(string categoryName, int limit = DefaultPageSize)
    {
        var items = _model
            .Where(o => o.Category.Name.Equals(categoryName, StringComparison.OrdinalIgnoreCase))
            .Take(limit)
            .ToList();
        RenderSelection($"Объекты категории «{categoryName}»", items);
    }

    /// <summary>Показать объекты одного населённого пункта.</summary>
    public void ShowBySettlement(string settlementName, int limit = DefaultPageSize)
    {
        var items = _model
            .Where(o => o.Settlement.Name.Equals(settlementName, StringComparison.OrdinalIgnoreCase))
            .Take(limit)
            .ToList();
        RenderSelection($"Объекты в населённом пункте «{settlementName}»", items);
    }

    /// <summary>Подборка опубликованных объектов в рамках бюджета, по возрастанию цены.</summary>
    public void ShowWithinBudget(decimal maxPrice, int limit = DefaultPageSize)
    {
        var items = _model
            .Where(o => o.Price <= maxPrice && o.Status == ObjectStatus.Published)
            .OrderBy(o => o.Price)
            .Take(limit)
            .ToList();
        RenderSelection($"Подборка: опубликованные объекты дешевле {maxPrice:N0} ₽ (по возрастанию цены)", items);
    }

    /// <summary>Показать карточку объекта по идентификатору.</summary>
    public void ShowDetails(Guid id)
    {
        var item = _model.FindById(id);
        if (item is null)
            _view.RenderError($"Объект с идентификатором {id} не найден.");
        else
            _view.RenderDetails(item);
    }

    /// <summary>Показать сводную статистику каталога.</summary>
    public void ShowStatistics() =>
        _view.RenderStatistics(_model.Statistics());

    // ------------------------------------------------------------------
    //  Действия записи (операции модели → выбор представления)
    // ------------------------------------------------------------------

    /// <summary>Изменить цену объекта; при успехе — уведомление и обновлённая карточка.</summary>
    public void ChangePrice(Guid id, decimal newPrice)
    {
        var result = _model.ChangePrice(id, newPrice);
        if (result.Success)
        {
            _view.RenderMessage(result.Message);
            ShowDetails(id);
        }
        else
        {
            _view.RenderError(result.Message);
        }
    }

    /// <summary>Опубликовать черновик; при успехе — уведомление и обновлённая карточка.</summary>
    public void Publish(Guid id)
    {
        var result = _model.Publish(id);
        if (result.Success)
        {
            _view.RenderMessage(result.Message);
            ShowDetails(id);
        }
        else
        {
            _view.RenderError(result.Message);
        }
    }

    /// <summary>Снять объект с продажи; при успехе — уведомление и краткая сводка каталога.</summary>
    public void RemoveFromSale(Guid id)
    {
        var result = _model.RemoveFromSale(id);
        if (result.Success)
            _view.RenderMessage(result.Message);
        else
            _view.RenderError(result.Message);
    }

    // ------------------------------------------------------------------
    //  Вспомогательные методы
    // ------------------------------------------------------------------

    /// <summary>Единая точка выбора представления для списочных действий: таблица или сообщение о пустой выборке.</summary>
    private void RenderSelection(string caption, IReadOnlyList<RealEstateObject> items)
    {
        if (items.Count == 0)
            _view.RenderMessage("По заданным условиям ничего не найдено.");
        else
            _view.RenderTable(caption, items);
    }
}
