using labs.Core;

namespace labs.Lab12_MVC;

/// <summary>
/// Самодостаточная автоматическая демонстрация лабораторной 12: мини-MVC.
/// Модель — ядро labs.Core (обёрнутое каталогом RealEstateModel), вид — ConsoleView,
/// контроллер — RealEstateController. Вместо интерактивного ввода демонстрация
/// последовательно «нажимает пункты меню»: каждый вызов метода контроллера —
/// одно действие пользователя, а вывод идёт только через View.
/// </summary>
public static class Lab12Demo
{
    public static void Run()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 12: Модель–Вид–Контроллер (MVC)                                        ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        Console.WriteLine("MVC-триада: Model = ядро labs.Core (RealEstateObject, SeedData) + каталог");
        Console.WriteLine("RealEstateModel; View = ConsoleView (только печать); Controller =");
        Console.WriteLine("RealEstateController (принимает действия пользователя, валидирует, выбирает вид).");
        Console.WriteLine("Демонстрация автоматическая: вместо Console.ReadLine имитируются нажатия пунктов меню.");
        Console.WriteLine();

        // Собираем триаду: модель строится на ядре (120 объектов, seed 42).
        var data = SeedData.GenerateObjects();
        Console.WriteLine(
            $"Модель загружена из SeedData: {data.Count} объектов, {SeedData.Categories().Count} категорий, " +
            $"{SeedData.Settlements().Count} населённых пунктов (фиксированный seed 42).");
        var model = new RealEstateModel(data);
        var view = new ConsoleView();
        var controller = new RealEstateController(model, view);

        ReadingPart(controller, data);
        WritingPart(controller, data);
        StatisticsPart(controller);

        Console.WriteLine("Вывод: контроллер — единственная точка, знающая и модель, и вид; модель хранит данные");
        Console.WriteLine("и доменные правила (отклоняет неположительную цену, публикацию не-черновика, удаление");
        Console.WriteLine("занятых объектов), вид пассивен — только печатает переданное и ничего не вводит.");
        Console.WriteLine("Благодаря этому модель можно переиспользовать с другим представлением (например, HTML),");
        Console.WriteLine("вид — с другим контроллером, а логику приложения тестировать без консоли.");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 1. Чтение: пользователь «выбирает пункты меню» — контроллер
    //           запрашивает модель и показывает данные через View
    // ------------------------------------------------------------------
    private static void ReadingPart(RealEstateController controller, List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. ЧТЕНИЕ: действия пользователя → контроллер → модель → вид");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");

        Console.WriteLine();
        Console.WriteLine("Пункт меню «1. Показать каталог»:");
        controller.ShowCatalog(6);

        Console.WriteLine();
        Console.WriteLine("Пункт меню «2. Фильтр по категории» — пользователь выбрал «Квартира»:");
        controller.ShowByCategory("Квартира", 5);

        // Самый «популярный» населённый пункт в выборке (детерминирован seed'ом 42).
        var settlement = SeedData.Settlements()
            .OrderByDescending(s => data.Count(o => o.Settlement.Id == s.Id))
            .First();
        Console.WriteLine();
        Console.WriteLine($"Пункт меню «3. Фильтр по населённому пункту» — пользователь выбрал «{settlement.Name}»:");
        controller.ShowBySettlement(settlement.Name, 5);

        // Бюджет = медианная цена опубликованных объектов (детерминирован seed'ом 42).
        var published = data.Where(o => o.Status == ObjectStatus.Published).OrderBy(o => o.Price).ToList();
        var budget = published[published.Count / 2].Price;
        Console.WriteLine();
        Console.WriteLine($"Пункт меню «4. Подборка по бюджету» — пользователь ввёл {budget:N0} ₽:");
        controller.ShowWithinBudget(budget, 5);

        Console.WriteLine();
        Console.WriteLine("Пункт меню «5. Карточка объекта» — пользователь открыл опубликованный объект:");
        controller.ShowDetails(published[0].Id);
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. Запись: контроллер валидирует «ввод», модель применяет
    //           доменные правила, вид показывает результат или ошибку
    // ------------------------------------------------------------------
    private static void WritingPart(RealEstateController controller, List<RealEstateObject> data)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. ЗАПИСЬ: операции с объектами через контроллер и модель");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");

        var listed = data.First(o => o.Status == ObjectStatus.Published);
        Console.WriteLine();
        Console.WriteLine($"Действие «изменить цену» для «{listed.Title}»: пользователь ввёл 90% от текущей цены —");
        Console.WriteLine("корректный ввод, модель выполняет операцию, вид показывает уведомление и карточку.");
        controller.ChangePrice(listed.Id, Math.Round(listed.Price * 0.9m));

        Console.WriteLine();
        Console.WriteLine($"Действие «изменить цену» для «{listed.Title}»: пользователь ввёл −1 000 000 ₽ —");
        Console.WriteLine("контроллер передаёт ввод модели, доменное правило отклоняет операцию.");
        controller.ChangePrice(listed.Id, -1_000_000m);

        var sold = data.First(o => o.Status == ObjectStatus.Sold);
        Console.WriteLine();
        Console.WriteLine($"Действие «изменить цену» для «{sold.Title}» (статус {sold.Status}) —");
        Console.WriteLine("доменное правило модели: цена проданного объекта неизменяема.");
        controller.ChangePrice(sold.Id, 1_000_000m);

        var draft = data.First(o => o.Status == ObjectStatus.Draft);
        Console.WriteLine();
        Console.WriteLine($"Действие «опубликовать» для «{draft.Title}» (черновик) — операция разрешена:");
        controller.Publish(draft.Id);

        Console.WriteLine();
        Console.WriteLine($"Повторное действие «опубликовать» для «{draft.Title}» — правило модели:");
        Console.WriteLine("публиковать можно только черновик; вид показывает ошибку.");
        controller.Publish(draft.Id);

        var archived = data.First(o => o.Status == ObjectStatus.Archived);
        Console.WriteLine();
        Console.WriteLine($"Действие «снять с продажи» для «{archived.Title}» (архив) — операция разрешена:");
        controller.RemoveFromSale(archived.Id);

        var reserved = data.First(o => o.Status == ObjectStatus.Reserved);
        Console.WriteLine();
        Console.WriteLine($"Действие «снять с продажи» для «{reserved.Title}» (статус {reserved.Status}) —");
        Console.WriteLine("доменное правило модели запрещает удаление занятых объектов.");
        controller.RemoveFromSale(reserved.Id);

        Console.WriteLine();
        Console.WriteLine("Действие «открыть карточку» по несуществующему идентификатору:");
        controller.ShowDetails(Guid.NewGuid());
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 3. Агрегаты: тот же контроллер и вид поверх той же модели
    // ------------------------------------------------------------------
    private static void StatisticsPart(RealEstateController controller)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 3. АГРЕГАТЫ: статистика каталога после операций записи");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();
        Console.WriteLine("Пункт меню «6. Статистика» — модель агрегирует данные, вид печатает сводку:");
        controller.ShowStatistics();
        Console.WriteLine();
        Console.WriteLine("Число объектов меньше исходного на единицу: архивный объект был снят с продажи в части 2.");
        Console.WriteLine();
    }
}
