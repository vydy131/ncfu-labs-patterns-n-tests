using labs.Core;

namespace labs.Lab07_CommandIterator;

/// <summary>
/// Самодостаточная демонстрация лабораторной 07:
/// <b>Command</b> — команды Add/Edit/Delete с откатом (undo/redo) над
/// коллекцией недвижимости; <b>Iterator</b> — <see cref="IFilteredIterator"/>,
/// обход объектов по фильтру; часть 3 объединяет оба паттерна:
/// итератор находит кандидатов, команды изменяют их с возможностью отката.
/// </summary>
public static class Lab07Demo
{
    public static void Run()
    {
        Console.WriteLine("╔════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 07: Команда (Command) + Итератор (Iterator)          ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        var collection = new RealEstateCollection(SeedData.GenerateObjects());
        Console.WriteLine(
            $"Данные ядра: {collection.Count} объектов, " +
            $"{SeedData.Categories().Count} категорий, " +
            $"{SeedData.Settlements().Count} населённых пунктов (seed 42, детерминированно).");
        Console.WriteLine();

        CommandsPart(collection);
        IteratorPart(collection);
        CombinedPart(collection);

        Console.WriteLine("Вывод: команды инкапсулируют операции Add/Edit/Delete вместе с их откатом,");
        Console.WriteLine("поэтому инициатор (CommandInvoker) умеет Undo/Redo, не зная деталей операций.");
        Console.WriteLine("Итератор (IFilteredIterator) обходит агрегат по фильтру, не раскрывая его");
        Console.WriteLine("внутреннее устройство, а в совместном сценарии именно он находит кандидатов,");
        Console.WriteLine("которых затем изменяют команды — каждое изменение обратимо.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 1. Команды Add/Edit/Delete с Undo и Redo
    // ------------------------------------------------------------------
    private static void CommandsPart(RealEstateCollection collection)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. COMMAND — Add/Edit/Delete через инициатор с Undo/Redo");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var invoker = new CommandInvoker();
        Console.WriteLine($"Начальное состояние: {collection.Count} объектов.");
        Console.WriteLine();

        // ADD: новый объект добавляется командой.
        var penthouse = new RealEstateObject
        {
            Title = "Пентхаус «Москва-Сити»",
            Category = SeedData.Categories()[5], // Офис
            Settlement = SeedData.Settlements()[0], // Москва
            Address = "ул. Пресненская набережная, д. 12",
            Area = 280,
            Rooms = 4,
            Price = 120_000_000m,
            Status = ObjectStatus.Draft,
        };
        invoker.Execute(new AddCommand(collection, penthouse));
        Console.WriteLine($"Add → «{penthouse.Title}» добавлен, объектов: {collection.Count}.");
        Console.WriteLine();

        // EDIT: самый дорогой объект (найден итератором!) дорожает на 10 % и резервируется.
        var expensive = FindMostExpensive(collection);
        var newPrice = Math.Round(expensive.Price * 1.10m, 0);
        Console.WriteLine($"Самый дорогой объект: {Short(expensive)}");
        invoker.Execute(new EditCommand(collection, expensive.Id, newPrice, ObjectStatus.Reserved));
        Console.WriteLine($"Edit → теперь {Short(expensive)}");
        Console.WriteLine();

        // DELETE: первый попавшийся архивный объект удаляется командой.
        var archived = FindFirst(collection, o => o.Status == ObjectStatus.Archived);
        Console.WriteLine($"К удалению: {Short(archived)}");
        invoker.Execute(new DeleteCommand(collection, archived.Id));
        Console.WriteLine($"Delete → объектов осталось: {collection.Count}.");
        Console.WriteLine();

        PrintLog(invoker, "Журнал после трёх команд:");

        // UNDO: откатываем все три команды в обратном порядке (LIFO).
        Console.WriteLine();
        Console.WriteLine("Undo ×3 — откат в обратном порядке:");
        while (invoker.Undo()) { }
        Console.WriteLine($"  объектов: {collection.Count} (удалённый вернулся на свою позицию).");
        var expensiveAfterUndo = FindFirst(collection, o => o.Id == expensive.Id)!;
        Console.WriteLine(
            $"  у «{expensiveAfterUndo.Title}» восстановлены цена {expensiveAfterUndo.Price:N0} ₽ " +
            $"и статус {expensiveAfterUndo.Status}.");
        Console.WriteLine(
            $"  «{penthouse.Title}» присутствует: {collection.Find(penthouse.Id) is not null}.");

        // REDO: повторяем все три команды (стек redo, LIFO).
        Console.WriteLine();
        Console.WriteLine("Redo ×3 — повтор откатенных команд:");
        while (invoker.Redo()) { }
        Console.WriteLine($"  объектов: {collection.Count}, цена лидера: {expensive.Price:N0} ₽, статус {expensive.Status}.");
        PrintLog(invoker, "Полный журнал (EXEC/UNDO/REDO):");
        Console.WriteLine(
            $"  Счётчики инициатора: выполнено {invoker.ExecutedCount}, откатов {invoker.UndoneCount}, " +
            $"повторов {invoker.RedoneCount}.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. Итератор по фильтру
    // ------------------------------------------------------------------
    private static void IteratorPart(RealEstateCollection collection)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. ITERATOR — IFilteredIterator: обход по фильтру");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // Без фильтра: просмотрено = выдано = размер коллекции.
        var all = collection.CreateFilteredIterator();
        var total = 0;
        while (all.MoveNext()) total++;
        Console.WriteLine($"Без фильтра: просмотрено {all.Examined}, выдано {all.Matched} (объектов: {total}).");
        Console.WriteLine();

        // Фильтр 1: только опубликованные (превью 5 шт., затем досчитываем до конца).
        var published = collection.CreateFilteredIterator(o => o.Status == ObjectStatus.Published);
        Console.WriteLine("Фильтр «статус = Published»: первые найденные:");
        var shown = 0;
        while (published.MoveNext())
        {
            if (shown < 5)
                Console.WriteLine($"  → {Short(published.Current!)}");
            shown++;
        }
        Console.WriteLine(
            $"  всего найдено {published.Matched} из просмотренных {published.Examined} " +
            $"(фильтр отсеивает прямо в MoveNext, клиент фильтрацию не пишет).");
        Console.WriteLine();

        // Фильтр 2 + доп. условия через And (объединение по «И»).
        var cheapGarages = collection
            .CreateFilteredIterator(o => o.Category.Name == "Гараж")
            .And(o => o.Price < 5_000_000m)
            .And(o => o.Status is not (ObjectStatus.Sold or ObjectStatus.Archived));
        Console.WriteLine($"Комбинированный фильтр ({cheapGarages.FilterCount} условия по «И»): гараж дешевле 5 млн ₽, не продан и не в архиве:");
        while (cheapGarages.MoveNext())
            Console.WriteLine($"  → {Short(cheapGarages.Current!)}");
        Console.WriteLine(
            $"  найдено {cheapGarages.Matched} из просмотренных {cheapGarages.Examined}.");
        Console.WriteLine();

        // Reset: итератор можно пройти заново с нуля.
        var again = 0;
        cheapGarages.Reset();
        while (cheapGarages.MoveNext()) again++;
        Console.WriteLine(
            $"Reset() + повторный обход: снова найдено {again} (счётчики обнулены: " +
            $"просмотрено {cheapGarages.Examined}).");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 3. Итератор находит кандидатов, команды изменяют с откатом
    // ------------------------------------------------------------------
    private static void CombinedPart(RealEstateCollection collection)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 3. ITERATOR × COMMAND — публикация черновиков пакетом с Undo");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var invoker = new CommandInvoker();
        var drafts = collection.CreateFilteredIterator(o => o.Status == ObjectStatus.Draft);

        Console.WriteLine("Итератор отобрал первые 3 черновика; по каждому выполняется EditCommand:");
        Console.WriteLine("(цена +25 % и статус → Published):");
        var processed = 0;
        var originals = new List<RealEstateObject>();
        while (drafts.MoveNext() && processed < 3)
        {
            var draft = drafts.Current!;
            originals.Add(draft);
            invoker.Execute(new EditCommand(
                collection, draft.Id,
                Math.Round(draft.Price * 1.25m, 0), ObjectStatus.Published));
            Console.WriteLine($"  {Short(draft)}");
            processed++;
        }

        Console.WriteLine();
        PrintLog(invoker, "Журнал пакетной публикации:");

        Console.WriteLine();
        Console.WriteLine("Undo ×3 — все черновики вернулись в исходное состояние:");
        while (invoker.Undo()) { }
        foreach (var original in originals)
            Console.WriteLine($"  {Short(original)}");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Вспомогательные методы (клиент работает только с интерфейсом итератора)
    // ------------------------------------------------------------------
    private static RealEstateObject FindMostExpensive(RealEstateCollection collection)
    {
        var iterator = collection.CreateFilteredIterator();
        RealEstateObject? best = null;
        while (iterator.MoveNext())
            if (best is null || iterator.Current!.Price > best.Price)
                best = iterator.Current;
        return best!;
    }

    private static RealEstateObject FindFirst(
        RealEstateCollection collection, Func<RealEstateObject, bool> filter)
    {
        var iterator = collection.CreateFilteredIterator(filter);
        iterator.MoveNext();
        return iterator.Current!;
    }

    private static string Short(RealEstateObject o) =>
        $"{o.Title} ({o.Category.Name}, {o.Settlement.Name}, {o.Price:N0} ₽, {o.Status})";

    private static void PrintLog(CommandInvoker invoker, string title)
    {
        Console.WriteLine(title);
        foreach (var line in invoker.Log)
            Console.WriteLine($"  {line}");
    }
}
