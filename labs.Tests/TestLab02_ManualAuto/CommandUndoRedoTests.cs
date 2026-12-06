using labs.Core;
using labs.Lab07_CommandIterator;

namespace labs.Tests.TestLab02_ManualAuto;

/// <summary>
/// Автоматизированные сценарии TC-07 чек-листа лабораторной 02:
/// команды Add/Edit/Delete с Undo/Redo (Lab07) — тот же сценарий, что
/// прогонялся вручную через пункт меню 7 (демонстрация Lab07Demo).
/// </summary>
public sealed class CommandUndoRedoTests
{
    /// <summary>Коллекция из трёх объектов «Объект №1..№3» с ценами 1/2/3 млн.</summary>
    private static RealEstateCollection MakeCollection() => new(
    [
        Fixtures.MakeObject("Объект №1", price: 1_000_000m, status: ObjectStatus.Draft),
        Fixtures.MakeObject("Объект №2", price: 2_000_000m, status: ObjectStatus.Draft),
        Fixtures.MakeObject("Объект №3", price: 3_000_000m, status: ObjectStatus.Draft),
    ]);

    /// <summary>Находит объект по заголовку через отфильтрованный итератор.</summary>
    private static RealEstateObject FindByTitle(RealEstateCollection collection, string title)
    {
        var iterator = collection.CreateFilteredIterator(o => o.Title == title);
        Assert.True(iterator.MoveNext(), $"Объект «{title}» не найден в коллекции");
        return collection.Find(iterator.Current!.Id)!;
    }

    [Fact(DisplayName = "TC-07a: AddCommand добавляет объект, Undo удаляет его")]
    public void AddCommand_ExecuteAdds_UndoRemoves()
    {
        var collection = MakeCollection();
        var extra = Fixtures.MakeObject("Пентхаус", price: 10_000_000m);
        var command = new AddCommand(collection, extra);

        command.Execute();
        Assert.Equal(4, collection.Count);
        Assert.Equal(extra, collection.Find(extra.Id));

        command.Undo();
        Assert.Equal(3, collection.Count);
        Assert.Null(collection.Find(extra.Id));
    }

    [Fact(DisplayName = "TC-07b: EditCommand меняет цену и статус, Undo восстанавливает снимок")]
    public void EditCommand_ExecuteChanges_UndoRestores()
    {
        var collection = MakeCollection();
        var target = FindByTitle(collection, "Объект №2");
        var command = new EditCommand(collection, target.Id, 5_500_000m, ObjectStatus.Published);

        command.Execute();
        Assert.Equal(5_500_000m, target.Price);
        Assert.Equal(ObjectStatus.Published, target.Status);

        command.Undo();
        Assert.Equal(2_000_000m, target.Price);
        Assert.Equal(ObjectStatus.Draft, target.Status);
    }

    [Fact(DisplayName = "TC-07c: EditCommand c частичным изменением не трогает остальные поля")]
    public void EditCommand_PartialEdit_KeepsOtherFields()
    {
        var collection = MakeCollection();
        var target = FindByTitle(collection, "Объект №1");
        var command = new EditCommand(collection, target.Id, newPrice: 9_999_999m);

        command.Execute();
        Assert.Equal(9_999_999m, target.Price);
        Assert.Equal(ObjectStatus.Draft, target.Status); // статус не задан — не изменился
    }

    [Fact(DisplayName = "TC-07d: Undo без Execute и без объекта-получателя — безопасные no-op")]
    public void EditCommand_UndoWithoutExecute_IsNoOp()
    {
        var collection = MakeCollection();
        var target = FindByTitle(collection, "Объект №3");
        var command = new EditCommand(collection, target.Id, 4_000_000m);

        command.Undo(); // Execute не вызывался — состояние не меняется
        Assert.Equal(3_000_000m, target.Price);
    }

    [Fact(DisplayName = "TC-07e: EditCommand по несуществующему Id бросает исключение")]
    public void EditCommand_UnknownTarget_Throws()
    {
        var collection = MakeCollection();
        var command = new EditCommand(collection, Guid.NewGuid(), 1m);

        Assert.Throws<InvalidOperationException>(command.Execute);
    }

    [Fact(DisplayName = "TC-07f: DeleteCommand удаляет объект, Undo возвращает его на прежнюю позицию")]
    public void DeleteCommand_ExecuteRemoves_UndoRestoresAtSamePosition()
    {
        var collection = MakeCollection();
        var middle = FindByTitle(collection, "Объект №2");
        var command = new DeleteCommand(collection, middle.Id);

        command.Execute();
        Assert.Equal(2, collection.Count);
        Assert.Null(collection.Find(middle.Id));

        command.Undo();
        Assert.Equal(3, collection.Count);
        Assert.Equal(1, collection.IndexOf(middle.Id)); // ровно прежняя позиция
    }

    [Fact(DisplayName = "TC-07g: DeleteCommand по несуществующему Id бросает исключение")]
    public void DeleteCommand_UnknownTarget_Throws()
    {
        var collection = MakeCollection();
        var command = new DeleteCommand(collection, Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(command.Execute);
    }

    [Fact(DisplayName = "TC-07h: Invoker.Undo на пустой истории возвращает false")]
    public void Invoker_UndoOnEmptyHistory_ReturnsFalse()
    {
        var invoker = new CommandInvoker();

        Assert.False(invoker.CanUndo);
        Assert.False(invoker.CanRedo);
        Assert.False(invoker.Undo());
        Assert.False(invoker.Redo());
    }

    [Fact(DisplayName = "TC-07i: Invoker.Redo после Undo повторяет операцию")]
    public void Invoker_RedoAfterUndo_ReappliesEffect()
    {
        var collection = MakeCollection();
        var invoker = new CommandInvoker();
        var command = new AddCommand(collection, Fixtures.MakeObject("Пентхаус"));

        invoker.Execute(command);
        Assert.True(invoker.Undo());
        Assert.Equal(3, collection.Count);
        Assert.True(invoker.Redo());
        Assert.Equal(4, collection.Count);
        Assert.False(invoker.CanRedo); // redo-стек опустел
    }

    [Fact(DisplayName = "TC-07j: новая команда очищает стек redo — повтор старых откатов невозможен")]
    public void Invoker_Execute_ClearsRedoStack()
    {
        var collection = MakeCollection();
        var invoker = new CommandInvoker();

        invoker.Execute(new AddCommand(collection, Fixtures.MakeObject("Первый")));
        Assert.True(invoker.Undo());
        Assert.True(invoker.CanRedo);

        invoker.Execute(new AddCommand(collection, Fixtures.MakeObject("Второй")));
        Assert.False(invoker.CanRedo);
        Assert.False(invoker.Redo());
    }

    [Fact(DisplayName = "TC-07k: полный цикл Add/Edit/Delete + Undo×3 + Redo×3 (сценарий ручного MC-08)")]
    public void FullCycle_AddEditDelete_UndoThree_RedoThree()
    {
        var collection = MakeCollection();
        var invoker = new CommandInvoker();
        var first = FindByTitle(collection, "Объект №1");
        var third = FindByTitle(collection, "Объект №3");
        var extra = Fixtures.MakeObject("Пентхаус", price: 10_000_000m);

        invoker.Execute(new AddCommand(collection, extra));                              // 4
        invoker.Execute(new EditCommand(collection, first.Id, 1_250_000m, ObjectStatus.Published));
        invoker.Execute(new DeleteCommand(collection, third.Id));                        // 3

        // Undo в обратном порядке
        Assert.True(invoker.Undo());
        Assert.Equal(4, collection.Count);
        Assert.Equal(2, collection.IndexOf(third.Id));
        Assert.True(invoker.Undo());
        Assert.Equal(1_000_000m, first.Price);
        Assert.Equal(ObjectStatus.Draft, first.Status);
        Assert.True(invoker.Undo());
        Assert.Equal(3, collection.Count);
        Assert.Null(collection.Find(extra.Id));
        Assert.False(invoker.CanUndo);

        // Redo повторяет всё в исходном порядке
        Assert.True(invoker.Redo());
        Assert.True(invoker.Redo());
        Assert.True(invoker.Redo());
        Assert.Equal(3, collection.Count);           // add + edit + delete → снова 3
        Assert.Equal(1_250_000m, first.Price);
        Assert.Equal(ObjectStatus.Published, first.Status);
        Assert.Null(collection.Find(third.Id));
        Assert.False(invoker.CanRedo);

        Assert.Equal(3, invoker.ExecutedCount);
        Assert.Equal(3, invoker.UndoneCount);
        Assert.Equal(3, invoker.RedoneCount);
    }

    [Fact(DisplayName = "TC-07l: журнал Invoker фиксирует EXEC/UNDO/REDO в хронологическом порядке")]
    public void Invoker_Log_RecordsOperationsInOrder()
    {
        var collection = MakeCollection();
        var invoker = new CommandInvoker();
        var command = new AddCommand(collection, Fixtures.MakeObject("Пентхаус"));

        invoker.Execute(command);
        invoker.Undo();
        invoker.Redo();

        Assert.Equal(3, invoker.Log.Count);
        Assert.StartsWith("EXEC", invoker.Log[0]);
        Assert.StartsWith("UNDO", invoker.Log[1]);
        Assert.StartsWith("REDO", invoker.Log[2]);
        Assert.Contains("Пентхаус", invoker.Log[0]);
        Assert.All(invoker.Log, line => Assert.Contains("Пентхаус", line));
    }
}
