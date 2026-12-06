using labs.Core;
using labs.Lab05_FacadeFlyweight;
using labs.Lab14_RepositoryUoW;

namespace labs.Tests.TestLab03_Functional;

/// <summary>
/// СИСТЕМНОЕ функциональное тестирование: сквозные сценарии, объединяющие несколько
/// модулей системы (SeedData → JsonStore → JsonUnitOfWork → RealEstateFacade → экспортёры)
/// и проверяющие систему целиком на соответствие требованиям.
/// </summary>
public class SystemTests_EndToEnd
{
    [Fact(DisplayName = "FT-S1: Системный сценарий: генерация 120 объектов → сохранение → фильтрация → отчёт")]
    public void System_Generate120_Filter_Report()
    {
        Fixtures.InTempDir(dir =>
        {
            // Шаг 1. Генерация 120 объектов недвижимости
            var generated = SeedData.GenerateObjects();
            Assert.Equal(120, generated.Count);

            // Шаг 2. Сохранение и загрузка через файл (персистентный слой)
            var dataPath = Path.Combine(dir, "portfolio.json");
            JsonStore.Save(dataPath, generated);
            var facade = new RealEstateFacade(JsonStore.Load(dataPath));
            Assert.Equal(120, facade.Count);

            // Шаг 3. Фильтрация: самый populous-статус + комбинированный фильтр с ценой
            var targetStatus = generated.GroupBy(o => o.Status)
                .OrderByDescending(g => g.Count()).First().Key;
            var subset = facade.Search(new SearchQuery { Status = targetStatus });
            Assert.Equal(generated.Count(o => o.Status == targetStatus), subset.Count);
            Assert.All(subset, o => Assert.Equal(targetStatus, o.Status));

            var avgPrice = generated.Average(o => (double)o.Price);
            var refined = facade.Search(new SearchQuery { Status = targetStatus, MinPrice = (decimal)avgPrice });
            Assert.All(refined, o => Assert.True(o.Price >= (decimal)avgPrice));
            Assert.All(refined, o => Assert.Equal(targetStatus, o.Status));
            Assert.True(refined.Count <= subset.Count);

            // Шаг 4. Отчёт по отфильтрованной выборке
            var subsetFacade = new RealEstateFacade(refined);
            var reportPath = subsetFacade.ExportTextReport(Path.Combine(dir, "report.txt"), $"ОТЧЁТ: {targetStatus}");
            var text = File.ReadAllText(reportPath);
            Assert.Contains($"ОТЧЁТ: {targetStatus}", text);
            var totalLine = Assert.Single(File.ReadAllLines(reportPath), l => l.StartsWith("Всего объектов"));
            Assert.Contains(refined.Count.ToString(), totalLine);
            Assert.Contains("ПО КАТЕГОРИЯМ", text);
            Assert.Contains("ПО СТАТУСАМ", text);
            Assert.Contains("ОБЪЕКТЫ", text);
            Assert.All(refined, o => Assert.Contains(o.Title, text));
            var outsider = generated.First(o => o.Status != targetStatus); // названия уникальны («Категория №i»)
            Assert.DoesNotContain(outsider.Title, text);

            // Шаг 5. Выгрузка выборки в JSON: round-trip без потерь
            var subsetPath = Path.Combine(dir, "subset.json");
            JsonStore.Save(subsetPath, [.. refined]);
            Fixtures.AssertObjectsEqual(refined, JsonStore.Load(subsetPath));

            // Шаг 6. Сводка согласована с выборкой
            var stats = subsetFacade.Summary();
            Assert.Equal(refined.Count, stats.Total);
            Assert.Equal(refined.Sum(o => o.Price), stats.TotalPrice);
            Assert.Equal(refined.Count, stats.ByCategory.Sum(s => s.Count));
            Assert.Equal(refined.Count, stats.ByStatus.Sum(s => s.Count));
        });
    }

    [Fact(DisplayName = "FT-S2: Системный сценарий: транзакционные изменения переживают перезапуск сессии, откат — нет")]
    public void System_TransactionPersistsAcrossSessions_RollbackDoesNot()
    {
        Fixtures.InTempDir(dir =>
        {
            // Подготовка: 120 объектов в файле
            var path = Path.Combine(dir, "portfolio.json");
            var generated = SeedData.GenerateObjects();
            JsonStore.Save(path, generated);

            // Сессия 1: публикация черновиков + новый объект → Commit
            var session1 = new JsonUnitOfWork(path);
            var drafts = session1.RealEstates.GetAll()
                .Where(o => o.Status == ObjectStatus.Draft).ToList();
            foreach (var draft in drafts)
                Assert.True(session1.RealEstates.Update(Fixtures.Copy(draft, status: ObjectStatus.Published)));
            var extra = Fixtures.MakeObject("Новый объект сделки", price: 3_300_000m,
                status: ObjectStatus.Published); // Published: после Commit черновиков быть не должно
            session1.RealEstates.Add(extra);
            Assert.Equal(drafts.Count + 1, session1.PendingChanges);
            session1.Commit();

            // Перезапуск: файл содержит зафиксированное состояние (121 объект, черновиков нет)
            var afterCommit = JsonStore.Load(path);
            Assert.Equal(121, afterCommit.Count);
            Assert.DoesNotContain(afterCommit, o => o.Status == ObjectStatus.Draft);
            Assert.Contains(afterCommit, o => o.Id == extra.Id);

            // Сессия 2: правки → Rollback → файл не изменился
            var session2 = new JsonUnitOfWork(path);
            var first = session2.RealEstates.GetAll()[0];
            Assert.True(session2.RealEstates.Update(Fixtures.Copy(first, price: first.Price + 111_111m)));
            Assert.True(session2.RealEstates.Delete(extra.Id));
            session2.Rollback();
            Assert.Equal(121, session2.RealEstates.GetAll().Count);
            Assert.NotNull(session2.RealEstates.GetById(extra.Id));
            Assert.Equal(0, session2.DiskWrites);
            var afterRollback = JsonStore.Load(path);
            Assert.Equal(121, afterRollback.Count);
            Assert.Equal(first.Price, afterRollback.First(o => o.Id == first.Id).Price);

            // Сессия 3: удаление → Commit → файл снова 120 объектов
            var session3 = new JsonUnitOfWork(path);
            Assert.True(session3.RealEstates.Delete(extra.Id));
            session3.Commit();
            Assert.Equal(120, JsonStore.Load(path).Count);

            // Перезапуск: удаление пережило перезапуск
            var session4 = new JsonUnitOfWork(path);
            Assert.Equal(120, session4.RealEstates.GetAll().Count);
            Assert.Null(session4.RealEstates.GetById(extra.Id));
        });
    }
}
