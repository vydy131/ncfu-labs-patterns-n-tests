namespace labs.Tests.TestLab06_AppType;

using Xunit;

/// <summary>
/// Все тесты лабораторной 6 перехватывают Console.Out/SetIn (глобальные
/// статические потоки процесса), поэтому обязаны выполняться строго
/// последовательно: коллекция с DisableParallelization не допускает
/// параллельного прогона с другими коллекциями и внутри себя.
/// </summary>
[CollectionDefinition("TestLab06_AppType", DisableParallelization = true)]
public sealed class Lab06AppTypeCollection;
