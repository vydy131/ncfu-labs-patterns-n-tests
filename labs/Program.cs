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

var demos = new (string Title, Action Run)[]
{
    ("Лаба 01: Строитель + Одиночка", Lab01Demo.Run),
    ("Лаба 02: Абстрактная фабрика + Прототип", Lab02Demo.Run),
    ("Лаба 03: Адаптер + Мост", Lab03Demo.Run),
    ("Лаба 04: Компоновщик + Декоратор", Lab04Demo.Run),
    ("Лаба 05: Фасад + Приспособленец", Lab05Demo.Run),
    ("Лаба 06: Заместитель", Lab06Demo.Run),
    ("Лаба 07: Команда + Итератор", Lab07Demo.Run),
    ("Лаба 08: Цепочка обязанностей", Lab08Demo.Run),
    ("Лаба 09: Посредник + Снимок", Lab09Demo.Run),
    ("Лаба 10: Наблюдатель + Состояние", Lab10Demo.Run),
    ("Лаба 11: Стратегия + Шаблонный метод", Lab11Demo.Run),
    ("Лаба 12: MVC", Lab12Demo.Run),
    ("Лаба 13: CQRS", Lab13Demo.Run),
    ("Лаба 14: Repository + Unit of Work", Lab14Demo.Run),
    ("Лаба 15: Producer/Consumer + Thread Pool", Lab15Demo.Run),
};

Console.OutputEncoding = System.Text.Encoding.UTF8;
while (true)
{
    Console.Clear();
    Console.WriteLine("╔══════════════════════════════════════════════════╗");
    Console.WriteLine("║   Проект «Недвижимость» — Паттерны проектирования ║");
    Console.WriteLine("╚══════════════════════════════════════════════════╝");
    for (var i = 0; i < demos.Length; i++)
        Console.WriteLine($"  {i + 1,2}. {demos[i].Title}");
    Console.WriteLine("   0. Выход");
    Console.Write("\nВыберите пункт: ");
    var input = Console.ReadLine();
    if (input is null || input.Trim() == "0") break;
    if (!int.TryParse(input, out var n) || n < 1 || n > demos.Length)
    {
        Console.WriteLine("Неверный выбор. Нажмите Enter...");
        Console.ReadLine();
        continue;
    }
    Console.Clear();
    Console.WriteLine($"=== {demos[n - 1].Title} ===\n");
    try
    {
        demos[n - 1].Run();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Ошибка: {ex.Message}");
    }
    Console.WriteLine("\nНажмите Enter для возврата в меню...");
    Console.ReadLine();
}
