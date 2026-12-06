using System.Diagnostics;
using labs.Core;

namespace labs.Lab06_Proxy;

/// <summary>
/// Самодостаточная демонстрация лабораторной 06: Proxy — кэширующий/ленивый
/// заместитель над JSON-репозиторием недвижимости.
/// </summary>
public static class Lab06Demo
{
    private static readonly string DataPath =
        Path.Combine(Path.GetTempPath(), "labs_lab06_proxy", "realestate.json");

    public static void Run()
    {
        Console.WriteLine("╔════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 06: Заместитель (Proxy)                              ║");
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

        DirectPart(seed);
        LazyCachingPart();
        WriteThroughPart();

        Console.WriteLine("Вывод: заместитель реализует тот же интерфейс IRealEstateRepository, что и");
        Console.WriteLine("настоящий репозиторий, поэтому подмена незаметна клиенту: чтения обслуживаются");
        Console.WriteLine("кэшем (ленивая загрузка при первом обращении), а модификации прозрачно проходят");
        Console.WriteLine("насквозь (write-through) со сбросом кэша — данные не устаревают.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 1. Прямой доступ к JSON-репозиторию (без заместителя)
    // ------------------------------------------------------------------
    private static void DirectPart(List<RealEstateObject> seed)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. БЕЗ ПРОКСИ — каждый вызов это полный цикл чтения JSON-файла");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var repo = new JsonRealEstateRepository(DataPath);
        var firstId = seed[0].Id;

        Console.WriteLine("Клиент читает данные 7 раз (3×GetAll, 3×GetById, Count):");
        Console.WriteLine($"  GetAll()[0..2] : {string.Join("; ", repo.GetAll().Take(3).Select(o => o.Title))}");
        repo.GetAll();
        repo.GetAll();
        repo.GetById(firstId);
        repo.GetById(firstId);
        repo.GetById(firstId);
        Console.WriteLine($"  Count          : {repo.Count}");
        Console.WriteLine($"  Реальный субъект отработал: дисковых чтений {repo.DiskReads}, записей {repo.DiskWrites}.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. Прокси: ленивая загрузка + кэш чтений
    // ------------------------------------------------------------------
    private static void LazyCachingPart()
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. PROXY — ленивое создание субъекта и кэширование чтений");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // Прокси получает фабрику реального субъекта и создаёт его только при
        // первом обращении — до этого ни файл не открыт, ни память не занята.
        var proxy = new CachedRepositoryProxy(() => new JsonRealEstateRepository(DataPath));
        Console.WriteLine($"Прокси создан. Субъект создан: {(proxy.IsSubjectCreated ? "да" : "нет")} (ленивая инициализация).");
        Console.WriteLine();

        var sw = Stopwatch.StartNew();
        var items = proxy.GetAll(); // первый вызов: создание субъекта + чтение файла
        sw.Stop();
        Console.WriteLine("Первый GetAll() — промах кэша, субъект создаётся, файл читается один раз:");
        Console.WriteLine($"  получено {items.Count} объектов, время {sw.Elapsed.TotalMicroseconds:F0} мкс");
        Console.WriteLine($"  субъект создан: {(proxy.IsSubjectCreated ? "да" : "нет")}, дисковых чтений: {proxy.DiskReads}");
        Console.WriteLine();

        Console.WriteLine("Повторные чтения — из кэша, субъект и диск не трогаются:");
        sw = Stopwatch.StartNew();
        proxy.GetAll();
        var byId = proxy.GetById(items[0].Id);
        var missing = proxy.GetById(Guid.NewGuid()); // отсутствие — тоже закэшированный ответ
        var count = proxy.Count;
        sw.Stop();
        Console.WriteLine($"  GetById(существующий) : {byId!.Title}");
        Console.WriteLine(
            $"  GetById(несуществующий): {(missing is null ? "null (ответ из кэша, без диска)" : missing.Title)}");
        Console.WriteLine($"  Count                 : {count}");
        Console.WriteLine($"  4 вызова суммарно     : {sw.Elapsed.TotalMicroseconds:F0} мкс");
        Console.WriteLine(
            $"  Метрики прокси: обращений к субъекту {proxy.SubjectCalls}, попаданий в кэш {proxy.CacheHits}, " +
            $"дисковых чтений {proxy.DiskReads}.");
        Console.WriteLine();
        Console.WriteLine("Итог части: 5 чтений клиента → 1 обращение к субъекту → 1 дисковое чтение");
        Console.WriteLine("(те же 5 чтений напрямую стоили бы 5 полных чтений файла — см. часть 1).");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 3. Write-through: модификации идут в субъект, кэш сбрасывается
    // ------------------------------------------------------------------
    private static void WriteThroughPart()
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 3. WRITE-THROUGH — записи идут в субъект, кэш инвалидируется");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var proxy = new CachedRepositoryProxy(() => new JsonRealEstateRepository(DataPath));
        proxy.GetAll(); // прогрев кэша

        // ADD: прозрачно уходит в JSON-файл…
        var fresh = new RealEstateObject
        {
            Title = "Пентхаус (добавлен через прокси)",
            Category = SeedData.Categories()[0],
            Settlement = SeedData.Settlements()[0],
            Address = "ул. Демонстрационная, д. 1",
            Area = 150,
            Rooms = 4,
            Price = 45_000_000m,
            Status = ObjectStatus.Published,
        };
        proxy.Add(fresh);
        Console.WriteLine($"Add(«{fresh.Title}») → записей на диск: {proxy.DiskWrites}, инвалидаций кэша: {proxy.Invalidations}.");
        var found = proxy.GetById(fresh.Id); // кэш пуст → честная перезагрузка из файла
        Console.WriteLine($"GetById(нового) → «{found!.Title}», объектов в базе: {proxy.Count} (было 120).");
        Console.WriteLine();

        // UPDATE: самое дорогое объявление дорожает на 10 %.
        var expensive = proxy.GetAll().OrderByDescending(o => o.Price).First();
        expensive.Price = Math.Round(expensive.Price * 1.10m, 0);
        proxy.Update(expensive);
        var reread = proxy.GetById(expensive.Id)!; // после инвалидации читаем актуальное
        Console.WriteLine(
            $"Update(цена +10 % «{reread.Title}») → в файле теперь {reread.Price:N0} ₽ " +
            $"(записей на диск: {proxy.DiskWrites}).");
        Console.WriteLine();

        // DELETE: убираем добавленный объект и показываем честный ответ при промахе.
        var deleted = proxy.Delete(fresh.Id);
        var deletedAgain = proxy.Delete(fresh.Id);
        Console.WriteLine(
            $"Delete(нового) → {deleted}; повторно → {deletedAgain} (субъект отвечает сам, кэш не врёт).");
        proxy.GetAll();
        Console.WriteLine($"GetAll() после удаления → объектов: {proxy.Count} (файл снова содержит 120 записей).");
        Console.WriteLine(
            $"  Метрики прокси: обращений к субъекту {proxy.SubjectCalls}, попаданий в кэш {proxy.CacheHits}, " +
            $"инвалидаций {proxy.Invalidations}, дисковых чтений {proxy.DiskReads}, записей {proxy.DiskWrites}.");
        Console.WriteLine();
        Console.WriteLine("Итог части: прокси не кэширует «в обход» записи — каждая модификация доходит до");
        Console.WriteLine("JSON-файла, а кэш после неё сбрасывается, поэтому следующее чтение всегда актуально.");
        Console.WriteLine();
    }
}
