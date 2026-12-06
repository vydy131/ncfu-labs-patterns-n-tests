using labs.Core;

namespace labs.Lab01_BuilderSingleton;

/// <summary>
/// Самодостаточная демонстрация Лабы 01: «Одиночка» (AppSettings/DataDirectory)
/// и «Строитель» (IRealEstateBuilder/RealEstateBuilder/RealEstateDirector).
/// </summary>
public static class Lab01Demo
{
    public static void Run()
    {
        SingletonPart();
        Console.WriteLine();
        BuilderPart();
    }

    // ───────────────────────────── Часть 1: Singleton ─────────────────────────────

    private static void SingletonPart()
    {
        Console.WriteLine("ЧАСТЬ 1. Паттерн «Одиночка» — AppSettings / DataDirectory");
        Console.WriteLine(new string('─', 72));

        // 1.1. Единственность экземпляра.
        var s1 = ReportService.Settings;
        var s2 = ImportService.Settings;
        Console.WriteLine("\n[1.1] Два «сервиса» приложения получают настройки через AppSettings.Instance:");
        Console.WriteLine($"  ReferenceEquals(s1, s2) = {ReferenceEquals(s1, s2)}");
        Console.WriteLine($"  хэш-коды совпадают: {s1.GetHashCode() == s2.GetHashCode()} (#{s1.GetHashCode()})");

        // 1.2. Состав настроек (по заданию — более 5).
        Console.WriteLine($"\n[1.2] Пользовательских настроек: {CountSettings()} шт. (по заданию нужно > 5):");
        Console.WriteLine("  " + s1.ToString()?.Replace("\n", "\n  "));

        // 1.3. Общее состояние для всех потребителей.
        Console.WriteLine("\n[1.3] Сервис импорта меняет настройки — сервис отчётов сразу видит изменения:");
        var reports = new ReportService();
        var importer = new ImportService();
        importer.ApplyImportProfile();
        reports.PrintSnapshot();
        importer.RestoreDefaultProfile();

        // 1.4. Сохранение/загрузка пользовательских настроек в JSON.
        Console.WriteLine("\n[1.4] Сохранение и загрузка настроек в JSON (пользовательские настройки):");
        DataDirectory.EnsureExists();
        Console.WriteLine($"  Каталог данных: {DataDirectory.Root}");
        var settings = AppSettings.Instance;
        settings.Save();
        var file = new FileInfo(settings.SettingsFilePath);
        Console.WriteLine($"  Сохранено: {file.FullName} ({file.Length} байт)");
        settings.PageSize = 99;
        settings.AutoSave = false;
        Console.WriteLine($"  Испортили настройки: PageSize = {settings.PageSize}, AutoSave = {settings.AutoSave}");
        settings.Load();
        Console.WriteLine($"  Загрузили из файла:  PageSize = {settings.PageSize}, AutoSave = {settings.AutoSave}");
    }

    private static int CountSettings() =>
        typeof(AppSettings).GetProperties()
            .Count(p => p.CanWrite && p.GetGetMethod()!.IsPublic);

    // ───────────────────────────── Часть 2: Builder ─────────────────────────────

    private static void BuilderPart()
    {
        Console.WriteLine("ЧАСТЬ 2. Паттерн «Строитель» — RealEstateBuilder / RealEstateDirector");
        Console.WriteLine(new string('─', 72));

        var categories = SeedData.Categories();
        var settlements = SeedData.Settlements();

        // 2.1. Пошаговое построение.
        Console.WriteLine("\n[2.1] Пошаговое построение объекта недвижимости:");
        var builder = new RealEstateBuilder();
        Console.WriteLine("  шаг 1: WithTitle(\"Трёхкомнатная квартира с видом на озеро\")");
        builder.WithTitle("Трёхкомнатная квартира с видом на озеро");
        Console.WriteLine("  шаг 2: WithCategory(Квартира)");
        builder.WithCategory(categories[0]);
        Console.WriteLine("  шаг 3: WithSettlement(Казань)");
        builder.WithSettlement(settlements[4]);
        Console.WriteLine("  шаг 4: WithAddress(\"ул. Баумана, д. 15\")");
        builder.WithAddress("ул. Баумана, д. 15");
        Console.WriteLine("  шаг 5: WithArea(78) → WithRooms(3) → WithPrice(17_160_000) → WithStatus(Published)");
        builder.WithArea(78)
            .WithRooms(3)
            .WithPrice(17_160_000m)
            .WithStatus(ObjectStatus.Published);
        Console.WriteLine("  Build() → " + builder.Build());

        // 2.2. Валидация незавершённого построения.
        Console.WriteLine("\n[2.2] Попытка собрать «недостроенный» объект — Build() проверяет комплектность:");
        try
        {
            _ = new RealEstateBuilder().WithTitle("Объект без деталей").Build();
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine("  " + ex.Message);
        }

        // 2.3. Готовые рецепты директора.
        Console.WriteLine("\n[2.3] Директор (RealEstateDirector) собирает объекты по готовым рецептам:");
        var director = new RealEstateDirector(new RealEstateBuilder());
        var kazan = settlements[4];
        var moscow = settlements[0];
        var krasnodar = settlements[7];
        Console.WriteLine("  " + director.BuildCityApartment(categories[0], kazan, "ул. Пушкина, д. 4", 64, 2, 215_000m));
        Console.WriteLine("  " + director.BuildCountryHouse(categories[1], krasnodar, "пер. Дачный, д. 7", 180, 5, 95_000m));
        Console.WriteLine("  " + director.BuildCommercialSpace(categories[5], moscow, "ул. Тверская, д. 1", 240, 310_000m));

        // 2.4. Переиспользование строителя (Reset) на данных из SeedData + настройка из одиночки.
        Console.WriteLine("\n[2.4] Конвейер: один строитель с Reset() перестраивает объекты из SeedData");
        Console.WriteLine($"      с наценкой «премиум» из одиночки ({AppSettings.Instance.PremiumMarkupPercent}%):");
        var seed = SeedData.GenerateObjects(120);
        var markup = AppSettings.Instance.PremiumMarkupPercent;
        var conveyor = new RealEstateBuilder();
        foreach (var source in seed.Take(3))
        {
            var premium = conveyor.Reset()
                .WithTitle($"{source.Title} «Премиум»")
                .WithCategory(source.Category)
                .WithSettlement(source.Settlement)
                .WithAddress(source.Address)
                .WithArea(source.Area)
                .WithRooms(source.Rooms)
                .WithPrice(Math.Round(source.Price * (1 + markup / 100m), 0))
                .WithStatus(ObjectStatus.Published)
                .Build();
            Console.WriteLine("  " + premium);
        }
    }

    // ─────────────── «Компоненты» приложения — потребители одиночки ───────────────

    /// <summary>Условный сервис отчётов: читает настройки через одиночку.</summary>
    private sealed class ReportService
    {
        public static AppSettings Settings => AppSettings.Instance;

        public void PrintSnapshot() =>
            Console.WriteLine($"  [Отчёты]   видит: PageSize = {Settings.PageSize}, " +
                              $"валюта = {Settings.Currency}, курс = {Settings.ExchangeRate:0.00}");
    }

    /// <summary>Условный сервис импорта: изменяет настройки через тот же одиночку.</summary>
    private sealed class ImportService
    {
        public static AppSettings Settings => AppSettings.Instance;

        public void ApplyImportProfile()
        {
            Settings.PageSize = 25;
            Settings.Currency = "USD";
            Settings.ExchangeRate = 92.50m;
            Console.WriteLine("  [Импорт]   изменил настройки: PageSize = 25, валюта = USD, курс = 92.50");
        }

        public void RestoreDefaultProfile()
        {
            Settings.PageSize = 10;
            Settings.Currency = "RUB";
            Settings.ExchangeRate = 1.0m;
            Console.WriteLine("  [Импорт]   вернул настройки по умолчанию: PageSize = 10, валюта = RUB");
        }
    }
}
