using labs.Core;

namespace labs.Lab08_ChainOfResponsibility;

/// <summary>
/// Самодостаточная демонстрация лабораторной 08: Chain of Responsibility —
/// цепочка обработчиков поискового запроса: валидация → фильтр цены →
/// фильтр площади → фильтр статуса.
/// </summary>
public static class Lab08Demo
{
    public static void Run()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 08: Цепочка обязанностей (Chain of Responsibility)                     ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        var data = SeedData.GenerateObjects(); // 120 объектов, фиксированный seed 42
        Console.WriteLine(
            $"Источник: SeedData — {data.Count} объектов, {SeedData.Categories().Count} категорий, " +
            $"{SeedData.Settlements().Count} населённых пунктов (фиксированный seed 42).");
        Console.WriteLine();

        FullPipelinePart(data);
        PassThroughPart(data);
        RejectionPart(data);
        ExtensionPart(data);

        Console.WriteLine("Вывод: запрос последовательно движется по цепочке, и каждое звено независимо решает —");
        Console.WriteLine("обработать его (сузить список кандидатов или отклонить запрос целиком) или передать");
        Console.WriteLine("дальше без изменений. Клиент знает только первое звено и не зависит от состава цепочки:");
        Console.WriteLine("новый критерий поиска — это новый обработчик, вставленный при сборке цепочки.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 1. Полный поисковый запрос по стандартной цепочке
    // ------------------------------------------------------------------
    private static void FullPipelinePart(List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. ПОЛНЫЙ ЗАПРОС: валидация → цена → площадь → статус");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var chain = SearchPipeline.BuildDefault();
        var request = new SearchRequest
        {
            MinPrice = 10_000_000m,
            MaxPrice = 40_000_000m,
            MinArea = 50,
            MaxArea = 200,
            Status = ObjectStatus.Published,
        };

        Console.WriteLine($"Запрос: {request}.");
        Console.WriteLine("Цепочка: ValidationHandler → PriceFilterHandler → AreaFilterHandler → StatusFilterHandler.");
        Console.WriteLine("Журнал прохождения цепочки:");
        PrintReport(SearchPipeline.Execute(chain, request, data));
    }

    // ------------------------------------------------------------------
    //  Часть 2. Частичные запросы: звено без работы передаёт запрос дальше
    // ------------------------------------------------------------------
    private static void PassThroughPart(List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. ЧАСТИЧНЫЕ ЗАПРОСЫ: звено, которому нечего делать, пропускает");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var chain = SearchPipeline.BuildDefault(); // та же цепочка, что и в части 1

        var byStatus = new SearchRequest { Status = ObjectStatus.Reserved };
        Console.WriteLine($"Запрос А: {byStatus} (цена и площадь не заданы).");
        PrintReport(SearchPipeline.Execute(chain, byStatus, data));

        var byArea = new SearchRequest { MinArea = 150 };
        Console.WriteLine($"Запрос Б: {byArea} (цена и статус не заданы).");
        PrintReport(SearchPipeline.Execute(chain, byArea, data));

        Console.WriteLine("Итог части: одна и та же цепочка обслуживает разные запросы — звенья, чей критерий");
        Console.WriteLine("в запросе не задан, передают запрос дальше, не трогая список кандидатов.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 3. Отклонение: некорректный запрос не доходит до фильтров
    // ------------------------------------------------------------------
    private static void RejectionPart(List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 3. ОТКЛОНЕНИЕ: валидация останавливает некорректный запрос");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var chain = SearchPipeline.BuildDefault();

        var crossed = new SearchRequest { MinPrice = 50_000_000m, MaxPrice = 10_000_000m };
        Console.WriteLine($"Запрос А: {crossed} (границы цены перепутаны местами).");
        PrintReport(SearchPipeline.Execute(chain, crossed, data));

        var negative = new SearchRequest { MinArea = -10 };
        Console.WriteLine($"Запрос Б: {negative} (отрицательная площадь).");
        PrintReport(SearchPipeline.Execute(chain, negative, data));

        Console.WriteLine("Итог части: валидация — звено с правом вето. Отклонённый запрос останавливается в");
        Console.WriteLine("первом звене: фильтры не выполняются, клиент получает внятную причину отказа.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 4. Расширение: новое звено без изменения существующих
    // ------------------------------------------------------------------
    private static void ExtensionPart(List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 4. РАСШИРЕНИЕ: фильтр комнат вставлен в цепочку при сборке");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        // Цепочку собирает клиент: RoomsFilterHandler добавлен между ценой и площадью.
        // Существующие обработчики при этом не изменились ни на строку.
        var head = new ValidationHandler();
        head.SetNext(new PriceFilterHandler())
            .SetNext(new RoomsFilterHandler())
            .SetNext(new AreaFilterHandler())
            .SetNext(new StatusFilterHandler());

        var request = new SearchRequest
        {
            MaxPrice = 25_000_000m,
            MinRooms = 3,
            Status = ObjectStatus.Published,
        };

        Console.WriteLine($"Запрос: {request}.");
        Console.WriteLine("Цепочка: ValidationHandler → Price → Rooms (новое звено) → Area → Status.");
        Console.WriteLine("Журнал прохождения цепочки:");
        PrintReport(SearchPipeline.Execute(head, request, data));

        Console.WriteLine("Итог части: цепочка открыта для расширения — новый критерий поиска это новый");
        Console.WriteLine("обработчик в цепочке, а не правка старых звеньев или клиента.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Печать отчёта: журнал цепочки + итог поиска
    // ------------------------------------------------------------------
    private static void PrintReport(SearchContext result, int sample = 4)
    {
        foreach (var line in result.Log)
            Console.WriteLine(line);

        Console.WriteLine();
        if (result.Rejected)
        {
            Console.WriteLine($"Итог: поиск НЕ выполнялся — запрос отклонён, причина: {result.RejectionReason}.");
        }
        else
        {
            Console.WriteLine($"Итог: найдено {result.Candidates.Count} из {result.Total} объектов:");
            foreach (var item in result.Candidates.Take(sample))
                Console.WriteLine($"   • {item}");
            if (result.Candidates.Count > sample)
                Console.WriteLine($"   … и ещё {result.Candidates.Count - sample} объектов");
        }
        Console.WriteLine();
    }
}
