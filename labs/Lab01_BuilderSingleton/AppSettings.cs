using System.Text.Json;
using System.Text.Json.Serialization;

namespace labs.Lab01_BuilderSingleton;

/// <summary>
/// Паттерн «Одиночка» (Singleton): единственный экземпляр пользовательских
/// настроек приложения «Недвижимость».
/// Закрытый конструктор + статическое поле <see cref="Instance"/> гарантируют,
/// что второй экземпляр создать невозможно. Ленивая потокобезопасная
/// инициализация обеспечивается <see cref="Lazy{T}"/>.
/// Роль паттерна: Singleton.
/// </summary>
public sealed class AppSettings
{
    /// <summary>Лениво создаваемый единственный экземпляр (потокобезопасно).</summary>
    private static readonly Lazy<AppSettings> SingleInstance = new(() => new AppSettings());

    /// <summary>Точка доступа к единственному экземпляру настроек.</summary>
    public static AppSettings Instance => SingleInstance.Value;

    /// <summary>Каталог данных приложения (файлы объектов, настроек, журналов).</summary>
    public string DataPath { get; set; } = Path.Combine(AppContext.BaseDirectory, "Data");

    /// <summary>Имя файла пользовательских настроек.</summary>
    public string SettingsFileName { get; set; } = "settings.json";

    /// <summary>Валюта отображения цен.</summary>
    public string Currency { get; set; } = "RUB";

    /// <summary>Курс валюты к базовой (RUB).</summary>
    public decimal ExchangeRate { get; set; } = 1.0m;

    /// <summary>Количество объектов на страницу таблиц/отчётов.</summary>
    public int PageSize { get; set; } = 10;

    /// <summary>Автоматически сохранять данные после изменений.</summary>
    public bool AutoSave { get; set; } = true;

    /// <summary>Язык интерфейса.</summary>
    public string Language { get; set; } = "ru-RU";

    /// <summary>Имя файла журнала событий.</summary>
    public string LogFileName { get; set; } = "app.log";

    /// <summary>Процент наценки «премиум» при публикации объекта.</summary>
    public int PremiumMarkupPercent { get; set; } = 10;

    /// <summary>Закрытый конструктор — ключевой элемент «Одиночки».</summary>
    [JsonConstructor]
    private AppSettings()
    {
    }

    /// <summary>Полный путь к файлу настроек.</summary>
    public string SettingsFilePath => Path.Combine(DataPath, SettingsFileName);

    /// <summary>Сохраняет текущие настройки единственного экземпляра в JSON-файл.</summary>
    public void Save()
    {
        Directory.CreateDirectory(DataPath);
        var options = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(SettingsFilePath, JsonSerializer.Serialize(this, options));
    }

    /// <summary>
    /// Загружает настройки из JSON-файла. Сам экземпляр-одиночку заменить
    /// нельзя, поэтому значения копируются в единственный экземпляр.
    /// </summary>
    public void Load()
    {
        if (!File.Exists(SettingsFilePath))
            throw new FileNotFoundException("Файл настроек не найден.", SettingsFilePath);

        var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFilePath))
                     ?? throw new InvalidOperationException("Не удалось прочитать настройки из файла.");

        DataPath = loaded.DataPath;
        SettingsFileName = loaded.SettingsFileName;
        Currency = loaded.Currency;
        ExchangeRate = loaded.ExchangeRate;
        PageSize = loaded.PageSize;
        AutoSave = loaded.AutoSave;
        Language = loaded.Language;
        LogFileName = loaded.LogFileName;
        PremiumMarkupPercent = loaded.PremiumMarkupPercent;
    }

    public override string ToString() =>
        $"AppSettings #{GetHashCode()}: DataPath = \"{DataPath}\"; файл настроек = \"{SettingsFileName}\"; " +
        $"валюта = {Currency} (курс {ExchangeRate:0.00}); страниц по {PageSize} объектов; " +
        $"автосохранение = {(AutoSave ? "вкл" : "выкл")}; язык = {Language}; журнал = \"{LogFileName}\"; " +
        $"наценка «премиум» = {PremiumMarkupPercent}%.";
}
