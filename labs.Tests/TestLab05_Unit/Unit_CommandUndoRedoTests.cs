using labs.Core;
using labs.Lab07_CommandIterator;
using Xunit;

namespace labs.Tests.TestLab05_Unit;

/// <summary>
/// UNIT-тесты команд undo/redo (Lab07_CommandIterator): ConcreteCommand
/// <see cref="AddCommand"/>, <see cref="EditCommand"/>, <see cref="DeleteCommand"/>
/// и Invoker <see cref="CommandInvoker"/> (стеки undo/redo, журнал, счётчики).
/// Каждая команда проверяется в изоляции на свежей коллекции-получателе;
/// каждая фаза сценария — Act — отделена комментариями AAA.
/// </summary>
public sealed class Unit_CommandUndoRedoTests
{
    // ==================================================================
    //  AddCommand: добавление и его откат
    // ==================================================================

    [Fact]
    public void Execute_AddsItemToCollection()
    {
        // Arrange — пустая коллекция и команда добавления
        var collection = Fixtures.Collection();
        var item = Fixtures.Obj("Новая квартира", 3_000_000m, 40.0);
        var command = new AddCommand(collection, item);

        // Act
        command.Execute();

        // Assert — объект найден в коллекции по своему Id
        Assert.Equal(1, collection.Count);
        Assert.Same(item, collection.Find(item.Id));
    }

    [Fact]
    public void Undo_AfterExecute_RemovesItemAgain()
    {
        // Arrange — команда выполнена: объект в коллекции
        var collection = Fixtures.Collection();
        var item = Fixtures.Obj("Временный объект", 1_000_000m, 30.0);
        var command = new AddCommand(collection, item);
        command.Execute();

        // Act
        command.Undo();

        // Assert — коллекция вернулась к исходному пустому состоянию
        Assert.Equal(0, collection.Count);
        Assert.Null(collection.Find(item.Id));
    }

    [Theory]
    [InlineData("Квартира с видом на парк")]
    [InlineData("Гараж-ракушка")]
    public void Name_ContainsOperationAndItemTitle(string title)
    {
        // Arrange
        var command = new AddCommand(Fixtures.Collection(), Fixtures.Obj(title, 1_000_000m, 20.0));

        // Act
        var name = command.Name;

        // Assert — журнальное имя несёт и операцию, и название объекта
        Assert.StartsWith("Add", name);
        Assert.EndsWith(title, name);
    }

    // ==================================================================
    //  EditCommand: точечное редактирование и точный откат
    // ==================================================================

    [Fact]
    public void Execute_PriceOnly_ChangesPriceAndKeepsStatus()
    {
        // Arrange
        var item = Fixtures.Obj("Квартира", 5_000_000m, 60.0, status: ObjectStatus.Published);
        var collection = Fixtures.Collection(item);
        var command = new EditCommand(collection, item.Id, newPrice: 4_250_000m);

        // Act
        command.Execute();

        // Assert — цена изменилась, статус не тронут (null-аргумент = «не менять»)
        Assert.Equal(4_250_000m, item.Price);
        Assert.Equal(ObjectStatus.Published, item.Status);
    }

    [Fact]
    public void Undo_PriceOnly_RestoresOriginalPrice()
    {
        // Arrange — правка цены выполнена
        var item = Fixtures.Obj("Квартира", 5_000_000m, 60.0, status: ObjectStatus.Published);
        var collection = Fixtures.Collection(item);
        var command = new EditCommand(collection, item.Id, newPrice: 4_250_000m);
        command.Execute();

        // Act
        command.Undo();

        // Assert — цена восстановлена, статус остался Published
        Assert.Equal(5_000_000m, item.Price);
        Assert.Equal(ObjectStatus.Published, item.Status);
    }

    [Fact]
    public void Execute_StatusOnly_ChangesStatusAndKeepsPrice()
    {
        // Arrange
        var item = Fixtures.Obj("Дом", 8_000_000m, 150.0, status: ObjectStatus.Draft);
        var collection = Fixtures.Collection(item);
        var command = new EditCommand(collection, item.Id, newStatus: ObjectStatus.Sold);

        // Act
        command.Execute();

        // Assert — статус изменился, цена не тронута
        Assert.Equal(ObjectStatus.Sold, item.Status);
        Assert.Equal(8_000_000m, item.Price);
    }

    [Fact]
    public void Undo_StatusOnly_RestoresOriginalStatus()
    {
        // Arrange — правка статуса выполнена
        var item = Fixtures.Obj("Дом", 8_000_000m, 150.0, status: ObjectStatus.Draft);
        var collection = Fixtures.Collection(item);
        var command = new EditCommand(collection, item.Id, newStatus: ObjectStatus.Sold);
        command.Execute();

        // Act
        command.Undo();

        // Assert — статус восстановлен, цена осталась прежней
        Assert.Equal(ObjectStatus.Draft, item.Status);
        Assert.Equal(8_000_000m, item.Price);
    }

    [Fact]
    public void Execute_PriceAndStatus_ChangesBothFields()
    {
        // Arrange
        var item = Fixtures.Obj("Гараж", 900_000m, 18.0, status: ObjectStatus.Draft);
        var collection = Fixtures.Collection(item);
        var command = new EditCommand(collection, item.Id, 750_000m, ObjectStatus.Reserved);

        // Act
        command.Execute();

        // Assert — применены оба поля
        Assert.Equal(750_000m, item.Price);
        Assert.Equal(ObjectStatus.Reserved, item.Status);
    }

    [Fact]
    public void Undo_PriceAndStatus_RestoresBothFields()
    {
        // Arrange — правка двух полей выполнена
        var item = Fixtures.Obj("Гараж", 900_000m, 18.0, status: ObjectStatus.Draft);
        var collection = Fixtures.Collection(item);
        var command = new EditCommand(collection, item.Id, 750_000m, ObjectStatus.Reserved);
        command.Execute();

        // Act
        command.Undo();

        // Assert — встроенный мини-Memento восстановил оба поля точно
        Assert.Equal(900_000m, item.Price);
        Assert.Equal(ObjectStatus.Draft, item.Status);
    }

    [Theory]
    [InlineData(null, ObjectStatus.Sold)]       // null-цена: поле цены не тронуто
    [InlineData(7_000_000, null)]               // null-статус: поле статуса не тронуто
    [InlineData(null, null)]                    // оба null: команда ничего не меняет
    public void Execute_NullArgument_MeansFieldIsUntouched(int? newPrice, ObjectStatus? newStatus)
    {
        // Arrange — int-параметр конвертируется в decimal-аргумент команды
        var item = Fixtures.Obj("Квартира", 5_000_000m, 60.0, status: ObjectStatus.Draft);
        var collection = Fixtures.Collection(item);
        var command = new EditCommand(collection, item.Id, (decimal?)newPrice, newStatus);

        // Act
        command.Execute();

        // Assert — null-аргументы не меняют «своё» поле, ненулевые применяются
        Assert.Equal(newPrice is null ? 5_000_000m : (decimal)newPrice, item.Price);
        Assert.Equal(newStatus ?? ObjectStatus.Draft, item.Status);
    }

    [Fact]
    public void Undo_BeforeExecute_IsSafeNoOp()
    {
        // Arrange — команда создана, но не выполнялась
        var item = Fixtures.Obj("Квартира", 5_000_000m, 60.0);
        var collection = Fixtures.Collection(item);
        var command = new EditCommand(collection, item.Id, 9_000_000m);

        // Act — откат без снимка (снимка ещё нет)
        command.Undo();

        // Assert — ни исключения, ни изменения состояния
        Assert.Equal(5_000_000m, item.Price);
    }

    [Fact]
    public void Execute_MissingTarget_ThrowsInvalidOperationException()
    {
        // Arrange — целевой Id в коллекции отсутствует
        var collection = Fixtures.Collection(Fixtures.Obj("Другой объект", 1_000_000m, 30.0));
        var command = new EditCommand(collection, Guid.NewGuid(), 2_000_000m);

        // Act + Assert — редактирование несуществующего объекта отклонено
        Assert.Throws<InvalidOperationException>(() => command.Execute());
    }

    [Fact]
    public void Undo_WhenTargetRemovedAfterExecute_IsSafeNoOp()
    {
        // Arrange — правка выполнена, затем объект удалён из коллекции напрямую
        var item = Fixtures.Obj("Квартира", 5_000_000m, 60.0);
        var collection = Fixtures.Collection(item);
        var command = new EditCommand(collection, item.Id, 6_000_000m);
        command.Execute();
        collection.RemoveAt(0);

        // Act — попытка отката отсутствующего объекта
        command.Undo();

        // Assert — защитная ветвь: без исключений; объект не resurrect
        Assert.Equal(0, collection.Count);
    }

    [Fact]
    public void Name_MentionsTargetTitle()
    {
        // Arrange
        var item = Fixtures.Obj("Пентхаус на набережной", 25_000_000m, 120.0);
        var command = new EditCommand(Fixtures.Collection(item), item.Id, 24_000_000m);

        // Act
        var name = command.Name;

        // Assert
        Assert.StartsWith("Edit", name);
        Assert.Contains("Пентхаус на набережной", name);
    }

    // ==================================================================
    //  DeleteCommand: удаление с восстановлением точной позиции
    // ==================================================================

    [Fact]
    public void Execute_RemovesTargetFromCollection()
    {
        // Arrange — три объекта, удаляется средний
        var a = Fixtures.Obj("Апартаменты", 1_000_000m, 30.0);
        var b = Fixtures.Obj("Бунгало", 2_000_000m, 60.0);
        var c = Fixtures.Obj("Вилла", 3_000_000m, 90.0);
        var collection = Fixtures.Collection(a, b, c);
        var command = new DeleteCommand(collection, b.Id);

        // Act
        command.Execute();

        // Assert — остался ровно объект b
        Assert.Equal(2, collection.Count);
        Assert.Null(collection.Find(b.Id));
    }

    [Fact]
    public void Undo_RestoresItemAtOriginalPosition()
    {
        // Arrange — удалён объект на позиции 1; после удаления коллекция росла
        var a = Fixtures.Obj("Апартаменты", 1_000_000m, 30.0);
        var b = Fixtures.Obj("Бунгало", 2_000_000m, 60.0);
        var c = Fixtures.Obj("Вилла", 3_000_000m, 90.0);
        var collection = Fixtures.Collection(a, b, c);
        var command = new DeleteCommand(collection, b.Id);
        command.Execute();                                  // [А, В]
        collection.Add(Fixtures.Obj("Дуплекс", 4_000_000m, 120.0)); // [А, В, Д]

        // Act
        command.Undo();

        // Assert — Бунгало вернулось ровно на позицию 1 из четырёх
        Assert.Equal(4, collection.Count);
        Assert.Equal(1, collection.IndexOf(b.Id));
    }

    [Fact]
    public void Undo_Twice_SecondUndoIsNoOp()
    {
        // Arrange — удаление выполнено и уже откачено один раз
        var item = Fixtures.Obj("Объект", 1_000_000m, 30.0);
        var collection = Fixtures.Collection(item);
        var command = new DeleteCommand(collection, item.Id);
        command.Execute();
        command.Undo();

        // Act — повторный откат
        command.Undo();

        // Assert — объект не задублирован и не исчез
        Assert.Equal(1, collection.Count);
        Assert.Same(item, collection.Find(item.Id));
    }

    [Fact]
    public void Execute_WhenTargetAbsent_ThrowsInvalidOperationException()
    {
        // Arrange — целевой Id в коллекции отсутствует
        var collection = Fixtures.Collection(Fixtures.Obj("Другой объект", 1_000_000m, 30.0));
        var command = new DeleteCommand(collection, Guid.NewGuid());

        // Act + Assert
        Assert.Throws<InvalidOperationException>(() => command.Execute());
    }

    [Fact]
    public void Undo_WithoutExecute_IsSafeNoOp()
    {
        // Arrange — команда создана, но удаление не выполнялось
        var item = Fixtures.Obj("Объект", 1_000_000m, 30.0);
        var collection = Fixtures.Collection(item);
        var command = new DeleteCommand(collection, item.Id);

        // Act
        command.Undo();

        // Assert — коллекция не изменилась
        Assert.Equal(1, collection.Count);
    }

    // ==================================================================
    //  CommandInvoker: стеки undo/redo, журнал, счётчики
    // ==================================================================

    [Fact]
    public void Undo_OnFreshInvoker_ReturnsFalse()
    {
        // Arrange — новый invoker без истории
        var invoker = new CommandInvoker();

        // Act
        var undone = invoker.Undo();

        // Assert
        Assert.False(undone);
    }

    [Fact]
    public void Redo_OnFreshInvoker_ReturnsFalse()
    {
        // Arrange — новый invoker без истории
        var invoker = new CommandInvoker();

        // Act
        var redone = invoker.Redo();

        // Assert
        Assert.False(redone);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void FullCycle_ExecuteUndoRedo_RestoresAndReappliesState(int commandsCount)
    {
        // Arrange — N команд добавления выполнены через invoker
        var collection = Fixtures.Collection();
        var invoker = new CommandInvoker();
        foreach (var i in Enumerable.Range(0, commandsCount))
        {
            invoker.Execute(new AddCommand(
                collection, Fixtures.Obj($"Объект-{i}", 1_000_000m + i, 40.0)));
        }

        // Act — полный цикл: все undo, затем все redo
        var undoResults = Enumerable.Range(0, commandsCount).Select(_ => invoker.Undo()).ToList();
        var sizeAfterUndo = collection.Count;
        var redoResults = Enumerable.Range(0, commandsCount).Select(_ => invoker.Redo()).ToList();
        var sizeAfterRedo = collection.Count;

        // Assert — состояние откатилось и затем повторилось полностью
        Assert.All(undoResults, r => Assert.True(r));
        Assert.Equal(0, sizeAfterUndo);
        Assert.All(redoResults, r => Assert.True(r));
        Assert.Equal(commandsCount, sizeAfterRedo);
    }

    [Fact]
    public void Execute_AfterUndo_ClearsRedoBranch()
    {
        // Arrange — выполнено и откачено; redo доступен
        var collection = Fixtures.Collection();
        var invoker = new CommandInvoker();
        invoker.Execute(new AddCommand(collection, Fixtures.Obj("Первый", 1_000_000m, 20.0)));
        invoker.Undo();

        // Act — выполняем НОВУЮ команду
        invoker.Execute(new AddCommand(collection, Fixtures.Obj("Второй", 2_000_000m, 30.0)));

        // Assert — старую ветку redo затёрло: повтор отменённого невозможен
        Assert.False(invoker.CanRedo);
        Assert.False(invoker.Redo());
    }

    [Fact]
    public void Counters_TrackExecutedUndoneRedoneIndependently()
    {
        // Arrange
        var collection = Fixtures.Collection();
        var invoker = new CommandInvoker();

        // Act — 2 EXEC, UNDO, REDO, UNDO
        invoker.Execute(new AddCommand(collection, Fixtures.Obj("Первый", 1_000_000m, 20.0)));
        invoker.Execute(new AddCommand(collection, Fixtures.Obj("Второй", 2_000_000m, 30.0)));
        invoker.Undo();
        invoker.Redo();
        invoker.Undo();

        // Assert — счётчики операций ведутся независимо
        Assert.Equal(2, invoker.ExecutedCount);
        Assert.Equal(2, invoker.UndoneCount);
        Assert.Equal(1, invoker.RedoneCount);
    }

    [Fact]
    public void Log_RecordsOperationsInChronologicalOrder()
    {
        // Arrange
        var collection = Fixtures.Collection();
        var invoker = new CommandInvoker();
        var command = new AddCommand(collection, Fixtures.Obj("Лог-объект", 1_000_000m, 20.0));

        // Act — EXEC, затем UNDO, затем REDO
        invoker.Execute(command);
        invoker.Undo();
        invoker.Redo();

        // Assert — журнал хронологичен и знает имя команды
        Assert.Equal(3, invoker.Log.Count);
        Assert.StartsWith("EXEC", invoker.Log[0]);
        Assert.StartsWith("UNDO", invoker.Log[1]);
        Assert.StartsWith("REDO", invoker.Log[2]);
        Assert.All(invoker.Log, entry => Assert.Contains("Лог-объект", entry));
    }
}
