using labs.Core;

namespace labs.Lab14_RepositoryUoW;

/// <summary>
/// Самодостаточная демонстрация лабораторной 14: Repository — репозиторий
/// недвижимости поверх JsonStore; Unit of Work — транзакционное сохранение
/// набора связанных изменений (атомарный Commit + Rollback).
/// </summary>
public static class Lab14Demo
{
    private static readonly string DataPath =
        Path.Combine(Path.GetTempPath(), "labs_lab14_repository_uow", "realestate.json");

    public static void Run()
    {
        Console.WriteLine("╔════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 14: Репозиторий (Repository) + Единица работы (UoW)  ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        // Готовим «базу данных»: 120 объектов ядра в JSON-файле.
        if (File.Exists(DataPath)) File.Delete(DataPath);
        var seed = SeedData.GenerateObjects(); // 120 объектов, фиксированный seed 42
        JsonStore.Save(DataPath, seed);
        Console.WriteLine(
            $"Хранилище: {DataPath}{Environment.NewLine}" +
            $"Данные ядра: {seed.Count} объектов, {SeedData.Categories().Count} категорий, {SeedData.Settlements().Count} населённых пунктов.");
        Console.WriteLine();

        RepositoryPart(seed);
        UnitOfWorkPart(seed);
        AtomicityPart();

        Console.WriteLine("Вывод: Repository отделяет домен от деталей хранения, представляя");
        Console.WriteLine("JSON-файл как коллекцию с CRUD-операциями. Unit of Work дополняет его");
        Console.WriteLine("транзакционностью: связанные изменения копятся в журнале и попадают на");
        Console.WriteLine("диск одним атомарным Commit (временный файл + перенос) — либо целиком,");
        Console.WriteLine("либо никак; Rollback возвращает сессию к снапшоту без записи на диск.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 1. Репозиторий с автокоммитом: CRUD над JSON-файлом
    // ------------------------------------------------------------------
    private static void RepositoryPart(List<RealEstateObject> seed)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. REPOSITORY — JSON-файл как коллекция (каждая операция —");
        Console.WriteLine("          отдельные чтение/запись файла, режим «автокоммита»)");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var repo = new JsonRealEstateRepository(DataPath);
        Console.WriteLine($"GetAll()   → {repo.GetAll().Count} объектов (1 чтение файла)");
        Console.WriteLine($"GetById(…) → «{repo.GetById(seed[0].Id)!.Title}» (ещё 1 чтение файла)");

        var fresh = NewPenthouse("Пентхаус «Башня» (добавлен репозиторием)");
        repo.Add(fresh);
        Console.WriteLine($"Add(…)     → «{fresh.Title}» (чтение + запись файла)");

        var pricey = Copy(fresh);
        pricey.Price = Math.Round(pricey.Price * 1.10m, 0);
        repo.Update(pricey);
        Console.WriteLine($"Update(…)  → цена стала {pricey.Price:N0} ₽ (чтение + запись файла)");

        Console.WriteLine($"Delete(…)  → {repo.Delete(fresh.Id)} (чтение + запись файла)");
        Console.WriteLine(
            $"Метрики репозитория: дисковых чтений {repo.DiskReads}, записей {repo.DiskWrites}.");
        Console.WriteLine();
        Console.WriteLine("Итог части: CRUD спрятан за интерфейсом «коллекции», но 3 модификации —");
        Console.WriteLine("это 3 отдельные записи файла, и сбой между ними оставил бы данные");
        Console.WriteLine("в «полусостоянии». Для связанных изменений нужна единица работы.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. Unit of Work: журнал изменений, Rollback и Commit
    // ------------------------------------------------------------------
    private static void UnitOfWorkPart(List<RealEstateObject> seed)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. UNIT OF WORK — бизнес-транзакция «каталог после сделки»");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var uow = new JsonUnitOfWork(DataPath);
        Console.WriteLine(
            $"Сессия открыта: репозиторий UoW загрузил {uow.RealEstates.Count} объектов " +
            $"(одно чтение файла, снапшот для отката снят).");
        Console.WriteLine("Клиент регистрирует связанные изменения (только в памяти!):");
        foreach (var line in ApplyCatalogChanges(uow.RealEstates))
            Console.WriteLine("  · " + line);
        Console.WriteLine();
        Console.WriteLine($"Журнал изменений Unit of Work ({uow.PendingChanges} незаконченных):");
        PrintChangeLog(uow.ChangeLog);
        Console.WriteLine($"Записей на диск: {uow.DiskWrites} — данные пока существуют только в памяти.");
        Console.WriteLine();

        Console.WriteLine("Rollback(): клиент передумал — откат к снапшоту без записи на диск:");
        uow.Rollback();
        var fileCount = new JsonRealEstateRepository(DataPath).Count;
        Console.WriteLine(
            $"  в памяти снова {uow.RealEstates.Count} объектов (было {seed.Count}), " +
            $"незаконченных изменений {uow.PendingChanges}, записей на диск {uow.DiskWrites};");
        Console.WriteLine(
            $"  файл не тронут: в нём по-прежнему {fileCount} записей — незафиксированное «продано»,");
        Console.WriteLine(
            $"  в файле так и осталось {JsonStore.Load(DataPath).Count(o => o.Status == ObjectStatus.Sold)} проданных.");
        Console.WriteLine();

        Console.WriteLine("Commit() на пустом журнале (после отката):");
        uow.Commit();
        Console.WriteLine(
            $"  фиксировать нечего → записей на диск {uow.DiskWrites}, файл не перезаписывался.");
        Console.WriteLine();

        Console.WriteLine("Повторяем те же операции и фиксируем одной транзакцией:");
        foreach (var _ in ApplyCatalogChanges(uow.RealEstates)) { }
        var soldInFile = JsonStore.Load(DataPath).Count(o => o.Status == ObjectStatus.Sold);
        uow.Commit();
        var after = JsonStore.Load(DataPath);
        Console.WriteLine(
            $"  Commit() перезаписал файл ровно {uow.DiskWrites} раз (автокоммит в части 1 — 3 раза);");
        Console.WriteLine(
            $"  проверка по файлу: объектов {after.Count} (было {seed.Count}, +1 новый), " +
            $"проданных {after.Count(o => o.Status == ObjectStatus.Sold)} (было {soldInFile}, +1).");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 3. Атомарность: сбой при Commit() — «всё или ничего»
    // ------------------------------------------------------------------
    private static void AtomicityPart()
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 3. АТОМАРНОСТЬ — сбой носителя в середине Commit()");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var uow = new JsonUnitOfWork(DataPath);
        var cheap = uow.RealEstates.GetAll().OrderBy(o => o.Price).First();
        var doubled = Copy(cheap);
        doubled.Price *= 2;
        uow.RealEstates.Update(doubled);
        var gone = uow.RealEstates.GetAll()[5];
        uow.RealEstates.Delete(gone.Id);
        var fresh = NewPenthouse("Пентхаус (транзакция с аварией)");
        uow.RealEstates.Add(fresh);
        Console.WriteLine($"Транзакция из {uow.PendingChanges} изменений готова; " +
                          $"состояние файла до неё: {JsonStore.Load(DataPath).Count} объектов.");
        Console.WriteLine();

        // Имитация сбоя: Commit уже записал временный файл, но «упал» перед
        // переносом его на место основного.
        uow.CommitFailureHook = () => throw new IOException("Имитация сбоя носителя перед переносом файла");
        try
        {
            uow.Commit();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Commit() упал: {ex.Message}");
        }

        var file = JsonStore.Load(DataPath);
        var cheapInFile = file.First(o => o.Id == cheap.Id);
        Console.WriteLine("  файл НЕ изменился («всё или ничего»):");
        Console.WriteLine(
            $"    объектов {file.Count} (не было ни добавления, ни удаления), " +
            $"«{cheapInFile.Title}» всё ещё стоит {cheapInFile.Price:N0} ₽;");
        Console.WriteLine("  сессия откатилась к снапшоту:");
        Console.WriteLine(
            $"    в памяти {uow.RealEstates.Count} объектов, незаконченных изменений {uow.PendingChanges} " +
            $"(журнал очищен), удачных записей на диск {uow.DiskWrites};");
        Console.WriteLine(
            $"    временный файл убран: {(!File.Exists(DataPath + ".tmp") ? "да" : "нет (остался мусор!)")}.");
        Console.WriteLine();

        Console.WriteLine("Повторяем ту же транзакцию уже без «аварии»:");
        var cheapCopy2 = Copy(uow.RealEstates.GetById(cheap.Id)!);
        cheapCopy2.Price *= 2;
        uow.RealEstates.Update(cheapCopy2);
        uow.RealEstates.Delete(gone.Id);
        uow.RealEstates.Add(NewPenthouse("Пентхаус (транзакция с аварией)"));
        uow.CommitFailureHook = null;
        uow.Commit();
        var final = JsonStore.Load(DataPath);
        var cheapFinal = final.First(o => o.Id == cheap.Id);
        Console.WriteLine(
            $"  Commit() выполнен: записей на диск {uow.DiskWrites}, в файле {final.Count} объектов, " +
            $"«{cheapFinal.Title}» теперь стоит {cheapFinal.Price:N0} ₽ — новая точка отката снята.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Вспомогательное
    // ------------------------------------------------------------------

    /// <summary>Бизнес-сценарий «каталог после сделки»: детерминированный набор
    /// связанных изменений, регистрируемых через репозиторий.</summary>
    private static List<string> ApplyCatalogChanges(IRealEstateRepository repo)
    {
        var changes = new List<string>();

        var sold = repo.GetAll().First(o => o.Status == ObjectStatus.Published);
        var soldCopy = Copy(sold);
        soldCopy.Status = ObjectStatus.Sold;
        repo.Update(soldCopy);
        changes.Add($"продан «{soldCopy.Title}» ({soldCopy.Price:N0} ₽): Published → Sold");

        var toPublish = repo.GetAll()
            .Where(o => o.Status is ObjectStatus.Draft or ObjectStatus.Reserved)
            .Take(2)
            .ToList();
        foreach (var item in toPublish)
        {
            var copy = Copy(item);
            copy.Status = ObjectStatus.Published;
            repo.Update(copy);
        }

        changes.Add(
            "опубликованы: " +
            string.Join(", ", toPublish.Select(o => $"«{o.Title}» ({o.Status} → Published)")));

        var fresh = NewPenthouse("Пентхаус «Башня» (из транзакции UoW)");
        repo.Add(fresh);
        changes.Add($"добавлен «{fresh.Title}» ({fresh.Price:N0} ₽)");

        return changes;
    }

    private static void PrintChangeLog(IReadOnlyList<ChangeEntry> log)
    {
        var i = 0;
        foreach (var e in log)
        {
            i++;
            var detail = e.Kind switch
            {
                ChangeKind.Added =>
                    $"новый объект, {e.After!.Price:N0} ₽, статус {e.After.Status}",
                ChangeKind.Updated when e.Before!.Status != e.After!.Status &&
                                        e.Before.Price != e.After!.Price =>
                    $"{e.Before.Status} → {e.After.Status}, цена {e.Before.Price:N0} → {e.After.Price:N0} ₽",
                ChangeKind.Updated when e.Before!.Status != e.After!.Status =>
                    $"{e.Before.Status} → {e.After.Status}",
                ChangeKind.Updated =>
                    $"цена {e.Before!.Price:N0} → {e.After!.Price:N0} ₽",
                _ => $"убран из каталога (был {e.Before!.Status}, {e.Before.Price:N0} ₽)",
            };
            var kind = e.Kind switch
            {
                ChangeKind.Added => "Добавлен",
                ChangeKind.Updated => "Изменён ",
                _ => "Удалён  ",
            };
            Console.WriteLine($"  {i}) {kind} «{e.Title}»: {detail}");
        }
    }

    private static RealEstateObject NewPenthouse(string title) => new()
    {
        Title = title,
        Category = SeedData.Categories()[0],     // Квартира
        Settlement = SeedData.Settlements()[0],  // первый населённый пункт ядра
        Address = "ул. Транзакционная, д. 1",
        Area = 150,
        Rooms = 4,
        Price = 45_000_000m,
        Status = ObjectStatus.Draft,
    };

    /// <summary>Копия объекта: правки делаем в клоне, чтобы репозиторий
    /// зафиксировал в журнале честное состояние «до».</summary>
    private static RealEstateObject Copy(RealEstateObject o) => new()
    {
        Id = o.Id,
        Title = o.Title,
        Category = o.Category,
        Settlement = o.Settlement,
        Address = o.Address,
        Area = o.Area,
        Price = o.Price,
        Rooms = o.Rooms,
        Status = o.Status,
    };
}
