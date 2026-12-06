namespace labs.Tests.TestLab06_AppType;

/// <summary>
/// Автоматизированное тестирование консольного UI по типу приложения
/// «десктоп/консоль»: каждый пункт меню Program.cs вызывает публичный
/// LabXXDemo.Run(), поэтому UI-сценарий «выбрал пункт → получил вывод»
/// воспроизводится в тестах с перенаправлением Console.Out в буфер
/// (stdout консоли). Проверяются: непустой осмысленный вывод, отсутствие
/// исключений и маркеров ошибок, наличие ожидаемых разделов.
/// </summary>
[Collection(nameof(Lab06AppTypeCollection))]
public sealed class DemoUiTests
{
    /// <summary>Номера пунктов меню 1…15 для параметризации.</summary>
    public static TheoryData<int> MenuNumbers()
    {
        var data = new TheoryData<int>();
        foreach (var demo in DemoCatalog.All)
            data.Add(demo.Number);
        return data;
    }

    [Theory(DisplayName = "DT-01…DT-15: пункт меню печатает баннер, разделы «ЧАСТЬ» и итог «Вывод:»")]
    [MemberData(nameof(MenuNumbers))]
    public void Demo_Run_PrintsExpectedUiOutput(int number)
    {
        var demo = DemoCatalog.All.Single(d => d.Number == number); // Arrange: пункт меню

        var output = DemoCatalog.Capture(demo.Run);                  // Act: выбор пункта = запуск демо

        Assert.NotEmpty(output.Trim());                              // Assert: вывод непустой…
        Assert.True(output.Length >= DemoCatalog.MinOutputLength,    // …и осмысленный по объёму
            $"Вывод пункта {number} короче {DemoCatalog.MinOutputLength} символов: {output.Length}");
        foreach (var marker in DemoCatalog.ExpectedMarkers[number])  // …содержит ожидаемые маркеры
            Assert.Contains(marker, output);
        Assert.DoesNotContain("Ошибка:", output);                    // …без сообщений об ошибке
    }

    [Fact(DisplayName = "DT-16: smoke — все 15 пунктов меню выполняются без исключений и дают содержательный вывод")]
    public void AllFifteenMenuItems_RunWithoutExceptions()
    {
        var failures = new List<string>();                          // Arrange: карта меню

        foreach (var (number, title, run) in DemoCatalog.All)        // Act: «нажать» каждый пункт
        {
            string output;
            try
            {
                output = DemoCatalog.Capture(run);
            }
            catch (Exception ex)
            {
                failures.Add($"пункт {number} ({title}): исключение {ex.GetType().Name}: {ex.Message}");
                continue;
            }

            if (output.Trim().Length < DemoCatalog.MinOutputLength)
                failures.Add($"пункт {number} ({title}): вывод короткий ({output.Length} символов)");
            if (output.Contains("Ошибка:", StringComparison.Ordinal))
                failures.Add($"пункт {number} ({title}): вывод содержит «Ошибка:»");
        }

        Assert.True(failures.Count == 0,                             // Assert: ни один пункт не упал
            "Пункты меню завершились с проблемами:\n" + string.Join("\n", failures));
    }
}
