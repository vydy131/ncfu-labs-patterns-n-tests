using labs.Core;

namespace labs.Lab05_FacadeFlyweight;

/// <summary>
/// Самодостаточная демонстрация лабораторной 05:
/// Flyweight — фабрика SharedReferenceFactory выдаёт всем объявлениям общие
/// экземпляры Category/Settlement (18 экземпляров вместо 240 копий);
/// Facade — RealEstateFacade как единая точка CRUD + поиск + экспорт,
/// скрывающая хранилище, поисковый движок и экспортёров.
/// </summary>
public static class Lab05Demo
{
    public static void Run()
    {
        Console.WriteLine("╔════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 05: Фасад + Приспособленец                           ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        // Портфель строится через фабрику приспособленцев из тех же данных
        // ядра: идентификаторы категорий и посёлков те же, экземпляры — общие.
        var factory = new SharedReferenceFactory();
        var seed = SeedData.GenerateObjects(); // 120 объектов, фиксированный seed 42
        var listings = seed
            .Select(o => factory.CreateListing(
                o.Title, o.Category.Id, o.Settlement.Id, o.Address,
                o.Area, o.Price, o.Rooms, o.Status))
            .ToList();
        Console.WriteLine(
            $"Ядро (SeedData): {listings.Count} объектов, {factory.UniqueCategories} категорий, " +
            $"{factory.UniqueSettlements} населённых пунктов — все созданы через фабрику приспособленцев.");
        Console.WriteLine();

        FlyweightPart(factory, listings);
        FacadePart(listings);
    }

    // ------------------------------------------------------------------
    //  Часть 1. FLYWEIGHT
    // ------------------------------------------------------------------
    private static void FlyweightPart(SharedReferenceFactory factory, List<RealEstateObject> listings)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. FLYWEIGHT — разделяемые Category/Settlement");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        Console.WriteLine(
            $"{listings.Count} объявлений получили справочные данные из фабрики: " +
            $"обращений за категориями {factory.CategoryRequests}, за посёлками {factory.SettlementRequests}.");
        Console.WriteLine(
            $"Уникальных экземпляров в кэше: категорий {factory.UniqueCategories}, посёлков {factory.UniqueSettlements} " +
            $"(итого {factory.UniqueCategories + factory.UniqueSettlements} вместо {2 * listings.Count} копий).");
        Console.WriteLine(
            $"Копий НЕ создано: категорий {factory.CategoryCopiesAvoided}, посёлков {factory.SettlementCopiesAvoided}.");
        Console.WriteLine();

        // Разделение видно по ссылкам: все объявления одной категории указывают
        // на один и тот же экземпляр (ReferenceEquals), а не на равные копии.
        var category = listings[0].Category;
        var sameCategory = listings.Where(o => o.Category.Id == category.Id).ToList();
        Console.WriteLine(
            $"Категория «{category.Name}» (Id={category.Id}) встречается в {sameCategory.Count} объявлениях; " +
            $"все ссылки на один экземпляр: {sameCategory.All(o => ReferenceEquals(o.Category, listings[0].Category))}");
        var settlement = listings[0].Settlement;
        var sameSettlement = listings.Where(o => o.Settlement.Id == settlement.Id).ToList();
        Console.WriteLine(
            $"Посёлок «{settlement.Name}» (Id={settlement.Id}) встречается в {sameSettlement.Count} объявлениях; " +
            $"все ссылки на один экземпляр: {sameSettlement.All(o => ReferenceEquals(o.Settlement, listings[0].Settlement))}");
        Console.WriteLine("Разные Id дают разные экземпляры, но ссылочную общность внутри одного Id:");
        var other = listings.First(o => o.Category.Id != category.Id).Category;
        Console.WriteLine(
            $"  разные Id: ReferenceEquals(«{category.Name}», «{other.Name}») = {ReferenceEquals(category, other)} " +
            $"(разные экземпляры), record-равенство по значению = {category.Equals(other)}");
        Console.WriteLine();

        MeasureAllocation(factory, listings);
        Console.WriteLine();
    }

    /// <summary>
    /// Количественная демонстрация экономии: замер аллокаций при массовом
    /// создании объявлений наивно (своя копия Category/Settlement на каждое)
    /// и через фабрику приспособленцев.
    /// </summary>
    private static void MeasureAllocation(SharedReferenceFactory factory, List<RealEstateObject> source)
    {
        const int n = 5000;
        long before = GC.GetTotalAllocatedBytes(precise: true);
        var naive = new RealEstateObject[n];
        for (var i = 0; i < n; i++) naive[i] = CloneNaive(source[i % source.Count]);
        var naiveBytes = GC.GetTotalAllocatedBytes(precise: true) - before;

        before = GC.GetTotalAllocatedBytes(precise: true);
        var shared = new RealEstateObject[n];
        for (var i = 0; i < n; i++) shared[i] = CloneShared(factory, source[i % source.Count]);
        var sharedBytes = GC.GetTotalAllocatedBytes(precise: true) - before;

        Console.WriteLine($"Замер аллокаций при создании {n} объявлений (GC.GetTotalAllocatedBytes):");
        Console.WriteLine(
            $"  наивно (копия справочников на каждое) : {naiveBytes / n,4} Б/объект, всего {naiveBytes,12:N0} Б");
        Console.WriteLine(
            $"  приспособленец (общие экземпляры)     : {sharedBytes / n,4} Б/объект, всего {sharedBytes,12:N0} Б");
        Console.WriteLine(
            $"  экономия: {100.0 * (1.0 - (double)sharedBytes / naiveBytes):F1}% аллокаций на том же пути создания.");
    }

    /// <summary>Наивный путь: каждое объявление получает собственные копии справочников.</summary>
    private static RealEstateObject CloneNaive(RealEstateObject src) => new()
    {
        Title = src.Title,
        Category = new Category(src.Category.Id, src.Category.Name),
        Settlement = new Settlement(src.Settlement.Id, src.Settlement.Name, src.Settlement.Region, src.Settlement.Population),
        Address = src.Address,
        Area = src.Area,
        Price = src.Price,
        Rooms = src.Rooms,
        Status = src.Status,
    };

    /// <summary>Путь с приспособленцем: ссылки на разделяемые экземпляры из фабрики.</summary>
    private static RealEstateObject CloneShared(SharedReferenceFactory factory, RealEstateObject src) => new()
    {
        Title = src.Title,
        Category = factory.GetCategory(src.Category.Id),
        Settlement = factory.GetSettlement(src.Settlement.Id),
        Address = src.Address,
        Area = src.Area,
        Price = src.Price,
        Rooms = src.Rooms,
        Status = src.Status,
    };

    // ------------------------------------------------------------------
    //  Часть 2. FACADE
    // ------------------------------------------------------------------
    private static void FacadePart(List<RealEstateObject> listings)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. FACADE — единая точка CRUD + поиск + экспорт");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // Клиент видит только фасад: хранилище, поиск, экспорт и фабрика
        // приспособленцев остались internal-подсистемами.
        var facade = new RealEstateFacade(listings);
        Console.WriteLine($"Фасад принял портфель: {facade.Count} объявлений. Клиент вызывает только его методы.");
        Console.WriteLine();

        var stats = facade.Summary();
        Console.WriteLine($"Summary(): всего {stats.Total} объектов, стоимость {stats.TotalPrice:N0} ₽, площадь {stats.TotalArea:N0} м².");
        Console.WriteLine("  по категориям (топ-3):");
        foreach (var slice in stats.ByCategory.Take(3))
            Console.WriteLine($"    {slice.Name,-20} {slice.Count,3} шт.  {slice.TotalPrice,16:N0} ₽");
        Console.WriteLine("  по статусам:");
        foreach (var slice in stats.ByStatus)
            Console.WriteLine($"    {slice.Status,-12} {slice.Count,3} шт.");
        Console.WriteLine();

        // ADD: валидация и разрешение приспособленцев внутри фасада.
        var added = facade.Add(new ListingSpec(
            "Квартира №121 (новостройка)", CategoryId: 1, SettlementId: 5,
            "ул. Строителей, д. 1", Area: 78.5, Price: 9_900_000m, Rooms: 2));
        Console.WriteLine($"Add(ListingSpec) → Id={added.Id:N}");
        Console.WriteLine($"  Find(Id) находит объявление: {facade.Find(added.Id) is not null}; " +
                          $"категория — разделяемый приспособленец «{added.Category}» (Id={added.Category.Id}).");
        Console.WriteLine();

        // SEARCH: клиент описывает условия SearchQuery, фасад сам строит цепочку фильтров.
        Console.WriteLine("Search(SearchQuery):");
        SearchAndPrint(facade, new SearchQuery { Text = "гараж", MaxPrice = 3_000_000m }, preview: 3);
        SearchAndPrint(facade, new SearchQuery { CategoryId = 4, SettlementId = 5 }, preview: 3);
        SearchAndPrint(facade, new SearchQuery { Status = ObjectStatus.Published, MinArea = 100, MinPrice = 5_000_000m }, preview: 3);

        // UPDATE: цена и статус меняются через те же две операции фасада.
        var before = facade.Find(added.Id)!;
        var (oldPrice, oldStatus) = (before.Price, before.Status);
        facade.UpdatePrice(added.Id, 9_450_000m);
        facade.UpdateStatus(added.Id, ObjectStatus.Published);
        var after = facade.Find(added.Id)!;
        Console.WriteLine("UpdatePrice/UpdateStatus того же объявления:");
        Console.WriteLine($"  было : {oldPrice,13:N0} ₽ | {oldStatus}");
        Console.WriteLine($"  стало: {after.Price,13:N0} ₽ | {after.Status}");
        Console.WriteLine();

        // DELETE: удаление проданного объекта.
        var sold = facade.Search(new SearchQuery { Status = ObjectStatus.Sold });
        var victim = sold.Count > 0 ? sold[^1] : facade.Search()[0];
        Console.WriteLine($"Delete(Id «{victim.Title}») → удалено: {facade.Delete(victim.Id)}, " +
                          $"в портфеле осталось {facade.Count}; повторный Find вернул null: {facade.Find(victim.Id) is null}");
        Console.WriteLine();

        // EXPORT: JSON через Core.JsonStore и текстовый отчёт — оба за одним методом фасада.
        var dir = Path.Combine(Path.GetTempPath(), "labs_lab05_demo");
        var jsonPath = facade.ExportJson(Path.Combine(dir, "listings.json"));
        var reportPath = facade.ExportTextReport(Path.Combine(dir, "report.txt"));
        var reloaded = JsonStore.Load(jsonPath);
        Console.WriteLine("ExportJson / ExportTextReport:");
        Console.WriteLine($"  {jsonPath} ({new FileInfo(jsonPath).Length:N0} Б); контрольная загрузка JsonStore.Load → {reloaded.Count} объектов (совпадает с портфелем: {reloaded.Count == facade.Count}).");
        Console.WriteLine($"  {reportPath} ({File.ReadAllLines(reportPath).Length} строк отчёта).");
        Console.WriteLine();

        Console.WriteLine("Вывод: клиент не знает о хранилище, поисковом движке, экспортёрах и фабрике");
        Console.WriteLine("приспособленцев — все подсистемы скрыты за RealEstateFacade, а 120 объявлений");
        Console.WriteLine("разделяют всего 18 экземпляров справочных данных вместо 240 копий.");
        Console.WriteLine();
    }

    /// <summary>Печатает условия запроса, число найденного и несколько примеров.</summary>
    private static void SearchAndPrint(RealEstateFacade facade, SearchQuery query, int preview)
    {
        var found = facade.Search(query);
        Console.WriteLine($"  [{query}]");
        Console.WriteLine($"    найдено: {found.Count}");
        foreach (var o in found.Take(preview))
            Console.WriteLine(
                $"      • {o.Title,-28} | {o.Category.Name,-18} | {o.Settlement.Name,-17} | {o.Price,13:N0} ₽ | {o.Status}");
        Console.WriteLine();
    }
}
