using labs.Core;
using labs.Lab14_RepositoryUoW;

namespace labs.Tests.TestLab03_Functional;

/// <summary>
/// ИНТЕГРАЦИОННОЕ функциональное тестирование, часть 1: Лаба 14 (Repository + Unit of Work).
/// Проверяется взаимодействие компонентов через реальный JSON-файл:
/// репозиторий внутри JsonUnitOfWork накапливает изменения в памяти, Commit
/// атомарно переносит их на носитель, Rollback возвращает снапшот, сбой при
/// фиксации оставляет файл «байт в байт» прежним («всё или ничего»).
/// Дополнительно — автокоммитный JsonRealEstateRepository: два экземпляра
/// обмениваются данными только через файл.
/// </summary>
public class IntegrationTests_RepositoryUoW
{
    [Fact(DisplayName = "FT-I1a: Commit — добавление фиксируется в JSON-файле ровно одной записью на диск")]
    public void Commit_Add_PersistedToFileInSingleWrite()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "store.json");       // Arrange
            JsonStore.Save(path, []);
            var uow = new JsonUnitOfWork(path);
            Assert.Equal(0, uow.RealEstates.Count);

            uow.RealEstates.Add(Fixtures.MakeObject("Добавленный объект")); // Act
            Assert.Equal(1, uow.PendingChanges);
            uow.Commit();

            Assert.Equal(0, uow.PendingChanges);              // Assert
            Assert.Equal(1, uow.DiskWrites);
            var onDisk = JsonStore.Load(path);
            Assert.Single(onDisk);
            Assert.Equal("Добавленный объект", onDisk[0].Title);
            Assert.False(File.Exists(path + ".tmp"));         // временный файл убран
        });
    }

    [Fact(DisplayName = "FT-I1b: Commit — Update и Delete переносятся в файл")]
    public void Commit_UpdateAndDelete_PersistedToFile()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "store.json");       // Arrange
            var a = Fixtures.MakeObject("Объект А", price: 1_000_000m);
            var b = Fixtures.MakeObject("Объект Б", price: 2_000_000m);
            JsonStore.Save(path, [a, b]);

            var uow = new JsonUnitOfWork(path);
            Assert.Equal(2, uow.RealEstates.Count);

            Assert.True(uow.RealEstates.Update(Fixtures.Copy(a, price: 1_500_000m))); // Act
            Assert.True(uow.RealEstates.Delete(b.Id));
            uow.Commit();

            var onDisk = JsonStore.Load(path);                // Assert
            Assert.Single(onDisk);
            Assert.Equal(a.Id, onDisk[0].Id);
            Assert.Equal(1_500_000m, onDisk[0].Price);
            Assert.Equal(1, uow.DiskWrites);
        });
    }

    [Fact(DisplayName = "FT-I1c: Rollback — сессия возвращается к снапшоту, файл на диске не меняется")]
    public void Rollback_RestoresSnapshot_FileUntouched()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "store.json");       // Arrange
            var a = Fixtures.MakeObject("Объект А", price: 1_000_000m);
            var b = Fixtures.MakeObject("Объект Б", price: 2_000_000m);
            JsonStore.Save(path, [a, b]);

            var uow = new JsonUnitOfWork(path);
            uow.RealEstates.Add(Fixtures.MakeObject("Черновик-новодел"));  // Act
            Assert.True(uow.RealEstates.Update(Fixtures.Copy(a, price: 9_999_999m)));
            Assert.True(uow.RealEstates.Delete(b.Id));
            Assert.Equal(3, uow.PendingChanges);
            uow.Rollback();

            Assert.Equal(0, uow.PendingChanges);              // Assert: состояние в памяти
            Assert.Equal(2, uow.RealEstates.Count);
            Assert.Equal(1_000_000m, uow.RealEstates.GetById(a.Id)!.Price);
            Assert.NotNull(uow.RealEstates.GetById(b.Id));
            Assert.DoesNotContain(uow.RealEstates.GetAll(), o => o.Title == "Черновик-новодел");

            var onDisk = JsonStore.Load(path);                // Assert: файл на диске
            Assert.Equal(2, onDisk.Count);
            Assert.Equal(1_000_000m, onDisk.First(o => o.Id == a.Id).Price);
            Assert.Equal(0, uow.DiskWrites);
        });
    }

    [Fact(DisplayName = "FT-I1d: Сбой при Commit — «всё или ничего»: файл прежний байт в байт, сессия откатилась, temp-файл удалён")]
    public void CommitFailure_LeavesFileAndStateUntouched()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "store.json");       // Arrange
            var a = Fixtures.MakeObject("Объект А");
            var b = Fixtures.MakeObject("Объект Б");
            JsonStore.Save(path, [a, b]);
            var beforeCommit = File.ReadAllText(path);

            var uow = new JsonUnitOfWork(path);
            uow.RealEstates.Add(Fixtures.MakeObject("Новый"));
            Assert.True(uow.RealEstates.Update(Fixtures.Copy(a, price: 42m)));
            uow.CommitFailureHook = () => throw new IOException("имитация сбоя носителя");

            Assert.Throws<IOException>(uow.Commit);           // Act

            Assert.Equal(0, uow.DiskWrites);                  // Assert: файл не тронут
            Assert.Equal(beforeCommit, File.ReadAllText(path));
            Assert.Equal(0, uow.PendingChanges);              // сессия откатилась к снапшоту
            Assert.Equal(2, uow.RealEstates.Count);
            Assert.Equal(a.Price, uow.RealEstates.GetById(a.Id)!.Price);
            Assert.False(File.Exists(path + ".tmp"));
        });
    }

    [Fact(DisplayName = "FT-I1e: Commit без изменений не пишет на диск и не создаёт файл")]
    public void Commit_WithNoChanges_DoesNotTouchDisk()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "absent.json");      // Arrange: файла ещё нет
            var uow = new JsonUnitOfWork(path);

            uow.Commit();                                     // Act

            Assert.Equal(0, uow.DiskWrites);                  // Assert
            Assert.False(File.Exists(path));
        });
    }

    [Fact(DisplayName = "FT-I1f: Журнал изменений — порядок Added/Updated/Deleted и снимки Before/After; три изменения — одна запись на диск")]
    public void ChangeLog_RecordsOrderAndSnapshots()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "store.json");       // Arrange
            JsonStore.Save(path, []);
            var uow = new JsonUnitOfWork(path);
            var obj = Fixtures.MakeObject("Журналируемый", price: 100m);

            uow.RealEstates.Add(obj);                         // Act
            uow.RealEstates.Update(Fixtures.Copy(obj, price: 200m));
            uow.RealEstates.Delete(obj.Id);

            Assert.Equal(3, uow.ChangeLog.Count);             // Assert: порядок и снимки
            Assert.Equal([ChangeKind.Added, ChangeKind.Updated, ChangeKind.Deleted],
                uow.ChangeLog.Select(e => e.Kind).ToList());
            Assert.All(uow.ChangeLog, e => Assert.Equal(obj.Id, e.Id));
            Assert.Null(uow.ChangeLog[0].Before);
            Assert.Equal(100m, uow.ChangeLog[0].After!.Price);
            Assert.Equal(100m, uow.ChangeLog[1].Before!.Price);
            Assert.Equal(200m, uow.ChangeLog[1].After!.Price);
            Assert.Equal(200m, uow.ChangeLog[2].Before!.Price);
            Assert.Equal(200m, uow.ChangeLog[2].After!.Price); // журнал хранит снимок удалённого объекта

            uow.Commit();                                     // Assert: одна запись на диск
            Assert.Empty(JsonStore.Load(path));
            Assert.Equal(1, uow.DiskWrites);
        });
    }

    [Fact(DisplayName = "FT-I1g: Автокоммит-репозитории обмениваются данными только через JSON-файл")]
    public void AutocommitRepositories_ExchangeDataThroughFile()
    {
        Fixtures.InTempDir(dir =>
        {
            var path = Path.Combine(dir, "store.json");       // Arrange: два «клиента» одного файла
            var writer = new JsonRealEstateRepository(path);
            var reader = new JsonRealEstateRepository(path);

            var obj = Fixtures.MakeObject("Через файл");
            writer.Add(obj);                                  // Act: запись первым
            Assert.Equal(1, writer.DiskWrites);

            var found = reader.GetById(obj.Id);               // Assert: второй видит через файл
            Assert.NotNull(found);
            Assert.Equal("Через файл", found.Title);

            Assert.True(writer.Update(Fixtures.Copy(obj, price: 777_777m)));
            Assert.Equal(777_777m, reader.GetById(obj.Id)!.Price);

            Assert.True(reader.Delete(obj.Id));               // удаление видно обоим
            Assert.False(writer.Delete(obj.Id));
            Assert.Null(writer.GetById(obj.Id));
            Assert.Equal(0, reader.Count);
            Assert.Equal(2, writer.DiskWrites);               // Add + Update
        });
    }
}
