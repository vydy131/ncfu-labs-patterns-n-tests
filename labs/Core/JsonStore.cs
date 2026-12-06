using System.Text.Json;
using System.Text.Json.Serialization;

namespace labs.Core;

/// <summary>
/// Сохранение/загрузка объектов недвижимости в JSON-файл.
/// </summary>
public static class JsonStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static void Save(string path, List<RealEstateObject> items)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, JsonSerializer.Serialize(items, Options));
    }

    public static List<RealEstateObject> Load(string path)
    {
        if (!File.Exists(path)) return [];
        return JsonSerializer.Deserialize<List<RealEstateObject>>(File.ReadAllText(path), Options) ?? [];
    }
}
