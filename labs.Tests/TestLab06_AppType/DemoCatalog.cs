namespace labs.Tests.TestLab06_AppType;

using labs.Lab01_BuilderSingleton;
using labs.Lab02_Factories;
using labs.Lab03_AdapterBridge;
using labs.Lab04_CompositeDecorator;
using labs.Lab05_FacadeFlyweight;
using labs.Lab06_Proxy;
using labs.Lab07_CommandIterator;
using labs.Lab08_ChainOfResponsibility;
using labs.Lab09_MediatorMemento;
using labs.Lab10_ObserverState;
using labs.Lab11_StrategyTemplate;
using labs.Lab12_MVC;
using labs.Lab13_CQRS;
using labs.Lab14_RepositoryUoW;
using labs.Lab15_Concurrency;

/// <summary>
/// Карта консольного UI приложения «Недвижимость»: пункты меню Program.cs
/// (номер → заголовок → LabXXDemo.Run) и ожидаемые маркеры вывода каждой
/// демонстрации. Используется всеми тестовыми классами лабораторной 6.
/// </summary>
internal static class DemoCatalog
{
    /// <summary>Пункты меню (заголовки совпадают с Program.cs, порядок — как в меню).</summary>
    internal static readonly (int Number, string Title, Action Run)[] All =
    {
        (1, "Лаба 01: Строитель + Одиночка", Lab01Demo.Run),
        (2, "Лаба 02: Абстрактная фабрика + Прототип", Lab02Demo.Run),
        (3, "Лаба 03: Адаптер + Мост", Lab03Demo.Run),
        (4, "Лаба 04: Компоновщик + Декоратор", Lab04Demo.Run),
        (5, "Лаба 05: Фасад + Приспособленец", Lab05Demo.Run),
        (6, "Лаба 06: Заместитель", Lab06Demo.Run),
        (7, "Лаба 07: Команда + Итератор", Lab07Demo.Run),
        (8, "Лаба 08: Цепочка обязанностей", Lab08Demo.Run),
        (9, "Лаба 09: Посредник + Снимок", Lab09Demo.Run),
        (10, "Лаба 10: Наблюдатель + Состояние", Lab10Demo.Run),
        (11, "Лаба 11: Стратегия + Шаблонный метод", Lab11Demo.Run),
        (12, "Лаба 12: MVC", Lab12Demo.Run),
        (13, "Лаба 13: CQRS", Lab13Demo.Run),
        (14, "Лаба 14: Repository + Unit of Work", Lab14Demo.Run),
        (15, "Лаба 15: Producer/Consumer + Thread Pool", Lab15Demo.Run),
    };

    /// <summary>
    /// Ожидаемые маркеры вывода демонстрации: баннер «Лабораторная NN» (у лаб 02–15),
    /// заголовки разделов «ЧАСТЬ …» и итоговый «Вывод:» (у лаб 02–15).
    /// </summary>
    internal static readonly IReadOnlyDictionary<int, string[]> ExpectedMarkers =
        new Dictionary<int, string[]>
        {
            [1] = new[] { "ЧАСТЬ 1. Паттерн «Одиночка»", "ЧАСТЬ 2. Паттерн «Строитель»" },
            [2] = new[] { "Лабораторная 02", "ЧАСТЬ 1. PROTOTYPE", "ЧАСТЬ 2. ABSTRACT FACTORY", "Вывод:" },
            [3] = new[] { "Лабораторная 03", "ЧАСТЬ 1. ADAPTER", "ЧАСТЬ 2. BRIDGE", "Вывод:" },
            [4] = new[] { "Лабораторная 04", "ЧАСТЬ 1. COMPOSITE", "ЧАСТЬ 2. DECORATOR", "Вывод:" },
            [5] = new[] { "Лабораторная 05", "ЧАСТЬ 1. FLYWEIGHT", "ЧАСТЬ 2. FACADE", "Вывод:" },
            [6] = new[] { "Лабораторная 06", "ЧАСТЬ 1. БЕЗ ПРОКСИ", "ЧАСТЬ 2. PROXY", "ЧАСТЬ 3. WRITE-THROUGH", "Вывод:" },
            [7] = new[] { "Лабораторная 07", "ЧАСТЬ 1. COMMAND", "ЧАСТЬ 2. ITERATOR", "Вывод:" },
            [8] = new[] { "Лабораторная 08", "ЧАСТЬ 1. ПОЛНЫЙ ЗАПРОС", "ЧАСТЬ 2. ЧАСТИЧНЫЕ ЗАПРОСЫ", "ЧАСТЬ 3. ОТКЛОНЕНИЕ", "ЧАСТЬ 4. РАСШИРЕНИЕ", "Вывод:" },
            [9] = new[] { "Лабораторная 09", "ЧАСТЬ 1. ПОСРЕДНИК", "ЧАСТЬ 4. СНИМОК", "Вывод:" },
            [10] = new[] { "Лабораторная 10", "ЧАСТЬ 1. OBSERVER", "ЧАСТЬ 2. STATE", "ЧАСТЬ 3. ИНТЕГРАЦИЯ", "Вывод:" },
            [11] = new[] { "Лабораторная 11", "ЧАСТЬ 1. STRATEGY", "ЧАСТЬ 3. TEMPLATE METHOD", "Вывод:" },
            [12] = new[] { "Лабораторная 12", "ЧАСТЬ 1. ЧТЕНИЕ", "ЧАСТЬ 2. ЗАПИСЬ", "ЧАСТЬ 3. АГРЕГАТЫ", "Вывод:" },
            [13] = new[] { "Лабораторная 13", "ЧАСТЬ 1. ЧТЕНИЕ", "ЧАСТЬ 2. ЗАПИСЬ", "ЧАСТЬ 3. ЖУРНАЛ СОБЫТИЙ", "Вывод:" },
            [14] = new[] { "Лабораторная 14", "ЧАСТЬ 1. REPOSITORY", "ЧАСТЬ 2. UNIT OF WORK", "ЧАСТЬ 3. АТОМАРНОСТЬ", "Вывод:" },
            [15] = new[] { "Лабораторная 15", "ЧАСТЬ 1. THREAD POOL", "ЧАСТЬ 2. PRODUCER/CONSUMER", "ЧАСТЬ 4. ОТМЕНА", "Вывод:" },
        };

    /// <summary>Минимально допустимый объём вывода демонстрации, символов.</summary>
    internal const int MinOutputLength = 200;

    /// <summary>
    /// Эквивалент пункта меню: запускает демонстрацию с перенаправлением
    /// Console.Out в буфер (как это делает консоль при запуске приложения)
    /// и возвращает захваченный текст.
    /// </summary>
    internal static string Capture(Action run)
    {
        var original = Console.Out;
        var buffer = new StringWriter();
        Console.SetOut(buffer);
        try
        {
            run();
        }
        finally
        {
            Console.SetOut(original);
        }

        return buffer.ToString();
    }
}
