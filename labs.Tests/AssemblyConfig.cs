using Xunit;

// Тесты нескольких лабораторных перенаправляют глобальный Console.Out/Console.In.
// Чтобы коллекции разных лаб не гонялись за консоль, параллелизация отключена
// на уровне всей тестовой сборки (последовательное выполнение).
[assembly: CollectionBehavior(DisableTestParallelization = true)]
