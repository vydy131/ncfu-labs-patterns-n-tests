using labs.Core;
using labs.Lab07_CommandIterator;

namespace labs.Tests.TestLab02_ManualAuto;

/// <summary>
/// Автоматизированные сценарии TC-08 чек-листа лабораторной 02:
/// отфильтрованный итератор (Lab07) — фильтры, цепочка And, Reset, счётчики.
/// </summary>
public sealed class FilteredIteratorTests
{
    /// <summary>
    /// Агрегат из 5 объектов: 2 Published (2 и 9 млн) и 3 Draft (1, 3, 20 млн).
    /// </summary>
    private static RealEstateCollection MakeCollection() => new(
    [
        Fixtures.MakeObject("Объект №1", price: 1_000_000m, status: ObjectStatus.Draft),
        Fixtures.MakeObject("Объект №2", price: 2_000_000m, status: ObjectStatus.Published),
        Fixtures.MakeObject("Объект №3", price: 3_000_000m, status: ObjectStatus.Draft),
        Fixtures.MakeObject("Объект №4", price: 9_000_000m, status: ObjectStatus.Published),
        Fixtures.MakeObject("Объект №5", price: 20_000_000m, status: ObjectStatus.Draft),
    ]);

    private static List<RealEstateObject> Collect(IFilteredIterator<RealEstateObject> iterator)
    {
        var result = new List<RealEstateObject>();
        while (iterator.MoveNext()) result.Add(iterator.Current!);
        return result;
    }

    [Fact(DisplayName = "TC-08a: Current до первого MoveNext равно default (null)")]
    public void Current_BeforeFirstMoveNext_IsNull()
    {
        var iterator = MakeCollection().CreateFilteredIterator();

        Assert.Null(iterator.Current);
    }

    [Fact(DisplayName = "TC-08b: без фильтра итератор выдаёт все элементы, Examined = Matched")]
    public void NoFilter_YieldsAllItems_CountersEqual()
    {
        var iterator = MakeCollection().CreateFilteredIterator();

        var items = Collect(iterator);

        Assert.Equal(5, items.Count);
        Assert.Equal(5, iterator.Examined);
        Assert.Equal(5, iterator.Matched);
        Assert.Equal(0, iterator.FilterCount);
    }

    [Fact(DisplayName = "TC-08c: одиночный фильтр выдаёт только подходящие элементы")]
    public void SingleFilter_YieldsOnlyMatching()
    {
        var iterator = MakeCollection().CreateFilteredIterator(o => o.Status == ObjectStatus.Published);

        var items = Collect(iterator);

        Assert.Equal(2, items.Count);
        Assert.All(items, o => Assert.Equal(ObjectStatus.Published, o.Status));
        Assert.Equal(5, iterator.Examined); // просмотрены все элементы источника
        Assert.Equal(2, iterator.Matched);
        Assert.Equal(1, iterator.FilterCount);
    }

    [Fact(DisplayName = "TC-08d: цепочка And объединяет условия по «И»")]
    public void AndChain_CombinesFiltersConjunctively()
    {
        var iterator = MakeCollection()
            .CreateFilteredIterator(o => o.Status == ObjectStatus.Draft)
            .And(o => o.Price >= 3_000_000m);

        var items = Collect(iterator);

        Assert.Equal(2, items.Count); // Объект №3 (3 млн) и Объект №5 (20 млн)
        Assert.All(items, o =>
        {
            Assert.Equal(ObjectStatus.Draft, o.Status);
            Assert.True(o.Price >= 3_000_000m);
        });
        Assert.Equal(2, iterator.FilterCount);
    }

    [Fact(DisplayName = "TC-08e: And с заведомо ложным условием выдаёт пустой результат")]
    public void AndChain_ImpossibleFilter_YieldsNothing()
    {
        var iterator = MakeCollection()
            .CreateFilteredIterator(o => o.Price > 0)
            .And(o => o.Price < 0);

        Assert.Empty(Collect(iterator));
        Assert.Equal(0, iterator.Matched);
        Assert.Equal(5, iterator.Examined);
    }

    [Fact(DisplayName = "TC-08f: Reset возвращает итератор в начало и обнуляет счётчики")]
    public void Reset_RestartsIterationAndClearsCounters()
    {
        var iterator = MakeCollection().CreateFilteredIterator(o => o.Status == ObjectStatus.Published);

        var firstPass = Collect(iterator);
        Assert.Equal(2, iterator.Matched);

        iterator.Reset();
        Assert.Equal(0, iterator.Examined);
        Assert.Equal(0, iterator.Matched);
        Assert.Null(iterator.Current);

        var secondPass = Collect(iterator);

        Assert.Equal(firstPass.Select(o => o.Id), secondPass.Select(o => o.Id)); // тот же порядок
        Assert.Equal(5, iterator.Examined); // счётчики считались заново с нуля
        Assert.Equal(2, iterator.Matched);
    }

    [Fact(DisplayName = "TC-08g: итератор читает содержимое агрегата в актуальном состоянии")]
    public void Collection_Iterator_ReflectsCurrentContent()
    {
        var collection = MakeCollection();
        collection.Add(Fixtures.MakeObject("Новый объект", status: ObjectStatus.Published));

        var published = Collect(collection.CreateFilteredIterator(o => o.Status == ObjectStatus.Published));

        Assert.Equal(3, published.Count); // 2 из исходных + добавленный
        Assert.Contains(published, o => o.Title == "Новый объект");
    }
}
