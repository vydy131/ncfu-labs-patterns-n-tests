namespace labs.Lab01_BuilderSingleton;

/// <summary>
/// Статический помощник над одиночкой <see cref="AppSettings"/>: единая точка
/// доступа к каталогу данных. Любой модуль приложения получает один и тот же
/// путь, потому что читает его из единственного экземпляра настроек.
/// </summary>
public static class DataDirectory
{
    /// <summary>Каталог данных из настроек-одиночки.</summary>
    public static string Root => AppSettings.Instance.DataPath;

    /// <summary>Полный путь к файлу в каталоге данных.</summary>
    public static string FileFor(string fileName) => Path.Combine(Root, fileName);

    /// <summary>Создаёт каталог данных (если его нет) и возвращает его путь.</summary>
    public static string EnsureExists()
    {
        Directory.CreateDirectory(Root);
        return Root;
    }
}
