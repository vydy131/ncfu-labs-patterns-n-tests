using labs.Core;

namespace labs.Tests.TestLab03_Functional;

/// <summary>
/// МОДУЛЬНОЕ (компонентное) функциональное тестирование, часть 2.
/// Проверка единицы кода — статического класса <c>labs.Core.JsonStore</c>:
/// сохранение/загрузка List&lt;RealEstateObject&gt; в JSON-файл без потерь (round-trip).
/// Файловая система используется как реальный носитель — это часть контракта единицы.
/// </summary>
public class ModuleTests_JsonStore
{
    [Fact(DisplayName = "FT-U7: Save/Load round-trip — все поля объекта сохраняются без потерь (копейки цены, дробная площадь)")]
    public void SaveLoad_RoundTrip_PreservesAllFields()
    {
        Fixtures.InTempDir(dir =>
        {
            var original = Fixtures.MakeObject(            // Arrange
                title: "Объект с точностью",
                categoryId: 3,
                settlementId: 7,
                address: "ул. Прецизионная, д. 13/2",
                area: 123.456,
                price: 12_345_678.91m,
                rooms: 4,
                status: ObjectStatus.Reserved);

            var path = Path.Combine(dir, "roundtrip.json");
            JsonStore.Save(path, [original]);              // Act
            var loaded = Assert.Single(JsonStore.Load(path));

            Assert.Equal(original.Id, loaded.Id);          // Assert: поле в поле
            Assert.Equal(original.Title, loaded.Title);
            Assert.Equal(original.Category, loaded.Category); // record — по значению
            Assert.Equal(original.Settlement, loaded.Settlement);
            Assert.Equal(original.Address, loaded.Address);
            Assert.Equal(original.Area, loaded.Area);      // 123.456 без округления
            Assert.Equal(original.Price, loaded.Price);    // копейки сохранены
            Assert.Equal(original.Rooms, loaded.Rooms);
            Assert.Equal(original.Status, loaded.Status);
        });
    }

    [Fact(DisplayName = "FT-U8: Round-trip списка из 120 объектов сохраняет состав и порядок")]
    public void SaveLoad_RoundTrip_Of120Objects_KeepsOrderAndContent()
    {
        Fixtures.InTempDir(dir =>
        {
            var generated = SeedData.GenerateObjects();    // Arrange
            var path = Path.Combine(dir, "portfolio.json");

            JsonStore.Save(path, generated);               // Act

            Fixtures.AssertObjectsEqual(generated, JsonStore.Load(path)); // Assert
        });
    }

    [Fact(DisplayName = "FT-U9: Load несуществующего файла возвращает пустой список, а не исключение")]
    public void Load_MissingFile_ReturnsEmptyList()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "нет-такого-файла.json"); // Arrange

            var loaded = JsonStore.Load(path);                     // Act

            Assert.NotNull(loaded);                                // Assert
            Assert.Empty(loaded);
        });
    }

    [Fact(DisplayName = "FT-U10: Статус сериализуется строкой (JsonStringEnumConverter) и читается обратно")]
    public void Status_SerializedAsHumanReadableString_AndReloads()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "status.json");           // Arrange
            JsonStore.Save(path, [Fixtures.MakeObject(status: ObjectStatus.Reserved)]);

            var text = File.ReadAllText(path);                     // Act
            var loaded = JsonStore.Load(path);

            Assert.Contains("\"Reserved\"", text);                 // Assert: строка, а не число 2
            Assert.Single(loaded);
            Assert.Equal(ObjectStatus.Reserved, loaded[0].Status);
        });
    }

    [Fact(DisplayName = "FT-U11: Save создаёт недостающие каталоги по пути файла")]
    public void Save_CreatesMissingDirectories()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "nested", "deeper", "file.json"); // Arrange

            JsonStore.Save(path, [Fixtures.MakeObject()]);         // Act

            Assert.True(File.Exists(path));                        // Assert
            Assert.Single(JsonStore.Load(path));
        });
    }
}
