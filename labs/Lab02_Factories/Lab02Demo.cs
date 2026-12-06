using labs.Core;

namespace labs.Lab02_Factories;

/// <summary>
/// Самодостаточная демонстрация лабораторной 02:
/// Prototype — клонирование типовых шаблонов объявлений;
/// Abstract Factory — генерация отчётов (текстовый и CSV) без изменения клиента.
/// </summary>
public static class Lab02Demo
{
    public static void Run()
    {
        Console.WriteLine("╔════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 02: Абстрактная фабрика + Прототип                   ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        var categories = SeedData.Categories();
        var settlements = SeedData.Settlements();
        var objects = SeedData.GenerateObjects(); // 120 объектов, фиксированный seed 42

        Console.WriteLine($"Ядро (SeedData): {categories.Count} категорий, {settlements.Count} населённых пунктов, {objects.Count} объектов недвижимости.");
        Console.WriteLine();

        PrototypePart(categories, settlements);
        FactoryPart(objects);
    }

    // ------------------------------------------------------------------
    //  Часть 1. PROTOTYPE
    // ------------------------------------------------------------------
    private static void PrototypePart(List<Category> categories, List<Settlement> settlements)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. PROTOTYPE — библиотека типовых шаблонов объявлений");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // 1. Регистрируем прототипы, построенные на справочниках ядра (SeedData).
        var registry = new PrototypeRegistry();
        registry.Register(new RealEstateTemplate(new RealEstateObject
        {
            Title = "Типовая 2-комнатная квартира",
            Category = categories.First(c => c.Name == "Квартира"),
            Settlement = settlements.First(s => s.Name == "Казань"),
            Address = "ул. Шаблонная, д. 1",
            Area = 54.0,
            Price = 6_480_000m,
            Rooms = 2,
        }) { Name = "Квартира-2к" });

        registry.Register(new RealEstateTemplate(new RealEstateObject
        {
            Title = "Загородный дом (типовой проект)",
            Category = categories.First(c => c.Name == "Дом"),
            Settlement = settlements.First(s => s.Name == "Волгоград"),
            Address = "с. Шаблонное, ул. Лесная, д. 1",
            Area = 120.0,
            Price = 7_900_000m,
            Rooms = 4,
        }) { Name = "Дом-типовой" });

        registry.Register(new RealEstateTemplate(new RealEstateObject
        {
            Title = "Офис в бизнес-центре (класс B)",
            Category = categories.First(c => c.Name == "Офис"),
            Settlement = settlements.First(s => s.Name == "Новосибирск"),
            Address = "ул. Офисная, д. 10",
            Area = 85.0,
            Price = 16_150_000m,
            Rooms = 0,
        }) { Name = "Офис-B" });

        Console.WriteLine("Зарегистрированные прототипы:");
        foreach (var name in new[] { "Квартира-2к", "Дом-типовой", "Офис-B" })
            Console.WriteLine("  " + registry.Get(name));
        Console.WriteLine();

        // 2. Clone(): копия шаблона «как есть», новый Id — новая сущность.
        var prototype = registry.Get("Квартира-2к");
        var clone = prototype.Clone().Unwrap();
        Console.WriteLine("Clone(): копия шаблона «Квартира-2к» без правок:");
        Console.WriteLine($"  Id прототипа: {prototype.TemplateId}");
        Console.WriteLine($"  Id копии    : {clone.Id}");
        Console.WriteLine($"  Клон — новая сущность (Id ≠ Id прототипа), статус копии: {clone.Status}");
        Console.WriteLine();

        // 3. CloneWith(...): клонирование с донастройкой — типовой сценарий агентства.
        var customized = registry.CreateFrom("Дом-типовой", obj =>
        {
            obj.Title = "Дом 120 м² на ул. Садовая";
            obj.Address = "с. Садовое, ул. Садовая, д. 14";
            obj.Price = 8_250_000m;
            obj.Status = ObjectStatus.Published;
        });
        Console.WriteLine("CloneWith(...): копия «Дом-типовой», донастроенная агентом:");
        Console.WriteLine("  " + customized);
        Console.WriteLine();

        // 4. Копия независима от прототипа: правки клона не затрагивают шаблон.
        Console.WriteLine("Прототип «Дом-типовой» после мутации копии не изменился:");
        Console.WriteLine("  " + registry.Get("Дом-типовой").Unwrap());
        Console.WriteLine();

        // 5. Пакет черновиков из шаблонов — создание объявлений одним вызовом.
        var drafts = new List<RealEstateObject>
        {
            registry.CreateFrom("Квартира-2к", o => o.Address = "ул. Ленина, д. 25, кв. 12"),
            registry.CreateFrom("Квартира-2к", o => o.Address = "пр. Мира, д. 3, кв. 88"),
            registry.CreateFrom("Офис-B", o =>
            {
                o.Address = "ул. Офисная, д. 10, оф. 301";
                o.Area = 96.0;
                o.Price = 18_240_000m;
            }),
        };
        Console.WriteLine($"Пакет из {drafts.Count} черновиков, созданных клонированием шаблонов:");
        foreach (var draft in drafts)
            Console.WriteLine("  " + draft);
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. ABSTRACT FACTORY
    // ------------------------------------------------------------------
    private static void FactoryPart(List<RealEstateObject> objects)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. ABSTRACT FACTORY — отчёты в двух форматах");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // Небольшая согласованная выборка из сгенерированных ядром данных.
        var selection = objects
            .Where(o => o.Status is ObjectStatus.Published)
            .Take(5)
            .ToList();

        Console.WriteLine($"Выборка для отчёта: {selection.Count} опубликованных объектов из {objects.Count}.");
        Console.WriteLine("Клиент (ReportGenerator) один и тот же — меняется только фабрика:");
        Console.WriteLine();

        const string title = "Отчёт по опубликованным объектам недвижимости";

        // Клиент работает только с абстракцией IReportFactory.
        var textReport = new ReportGenerator(new TextReportFactory())
            .Generate(title, selection);
        Console.WriteLine(">>> Формат: Текстовый");
        Console.WriteLine(textReport);
        Console.WriteLine();

        var csvReport = new ReportGenerator(new CsvReportFactory())
            .Generate(title, selection);
        Console.WriteLine(">>> Формат: CSV");
        Console.WriteLine(csvReport);
        Console.WriteLine();

        Console.WriteLine("Вывод: замена IReportFactory.TextReportFactory -> CsvReportFactory меняет");
        Console.WriteLine("формат всего отчёта, а код клиента (ReportGenerator) остаётся неизменным.");
        Console.WriteLine();
    }
}
