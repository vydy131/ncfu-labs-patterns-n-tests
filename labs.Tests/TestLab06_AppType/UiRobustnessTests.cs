namespace labs.Tests.TestLab06_AppType;

/// <summary>
/// Тесты устойчивости и удобства консольного UI (десктоп-приложение):
/// повторяемость запуска пунктов, независимость UI от stdin (демонстрации
/// не должны требовать интерактивного ввода), гигиена вывода (нет стековых
/// трасс и сообщений об ошибках), целостность карты меню и отзывчивость.
/// </summary>
[Collection(nameof(Lab06AppTypeCollection))]
public sealed class UiRobustnessTests
{
    [Fact(DisplayName = "DT-17: повторный запуск каждого пункта меню завершается и снова даёт ожидаемый вывод")]
    public void EveryMenuItem_IsRepeatable()
    {
        var failures = new List<string>();

        foreach (var (number, title, run) in DemoCatalog.All)       // Arrange: два «нажатия» каждого пункта
        {
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                string output;
                try
                {
                    output = DemoCatalog.Capture(run);               // Act
                }
                catch (Exception ex)
                {
                    failures.Add($"пункт {number} ({title}), запуск {attempt}: {ex.GetType().Name}: {ex.Message}");
                    continue;
                }

                if (output.Trim().Length < DemoCatalog.MinOutputLength) // Assert: оба запуска успешны
                    failures.Add($"пункт {number} ({title}), запуск {attempt}: вывод короткий ({output.Length})");
                foreach (var marker in DemoCatalog.ExpectedMarkers[number])
                    if (!output.Contains(marker, StringComparison.Ordinal))
                        failures.Add($"пункт {number} ({title}), запуск {attempt}: нет маркера «{marker}»");
            }
        }

        Assert.True(failures.Count == 0,
            "Повторные запуски завершились с проблемами:\n" + string.Join("\n", failures));
    }

    [Fact(DisplayName = "DT-18: демонстрации не читают stdin — работают, когда Console.In ни на что не отвечает")]
    public void Demos_DoNotRequireInteractiveInput()
    {
        var originalIn = Console.In;                                 // Arrange: stdin «сломан» намеренно —
        Console.SetIn(new ThrowingReader());                         // любой Read означает обращение к вводу
        var failures = new List<string>();
        try
        {
            foreach (var (number, title, run) in DemoCatalog.All)
            {
                string output;
                try
                {
                    output = DemoCatalog.Capture(run);               // Act: чтение stdin уронило бы тест
                }
                catch (InvalidOperationException)
                {
                    failures.Add($"пункт {number} ({title}): пытается читать Console.In");
                    continue;
                }
                catch (Exception ex)
                {
                    failures.Add($"пункт {number} ({title}): {ex.GetType().Name}: {ex.Message}");
                    continue;
                }

                if (output.Trim().Length < DemoCatalog.MinOutputLength)
                    failures.Add($"пункт {number} ({title}): вывод короткий ({output.Length})");
            }
        }
        finally
        {
            Console.SetIn(originalIn);
        }

        Assert.True(failures.Count == 0,                             // Assert: UI автономен по вводу
            "Демонстрации зависят от интерактивного ввода:\n" + string.Join("\n", failures));
    }

    [Fact(DisplayName = "DT-19: вывод всех пунктов без стековых трасс и маркеров сбоев («Ошибка:», Exception, at labs.)")]
    public void DemoOutput_IsFreeOfFailureMarkers()
    {
        var violations = new List<string>();

        foreach (var (number, title, run) in DemoCatalog.All)
        {
            var output = DemoCatalog.Capture(run);

            if (output.Contains("Ошибка:", StringComparison.Ordinal))
                violations.Add($"пункт {number} ({title}): содержит «Ошибка:»");
            if (output.Contains("Exception", StringComparison.Ordinal))
                violations.Add($"пункт {number} ({title}): содержит «Exception»");
            if (output.Contains("at labs.", StringComparison.Ordinal))
                violations.Add($"пункт {number} ({title}): содержит стековый кадр «at labs.»");
            if (string.IsNullOrWhiteSpace(output))
                violations.Add($"пункт {number} ({title}): пустой вывод");
        }

        Assert.True(violations.Count == 0,
            "Маркеры сбоев в выводе UI:\n" + string.Join("\n", violations));
    }

    [Fact(DisplayName = "DT-20: карта меню целостна — 15 пунктов с номерами 1…15, уникальными заголовками и делегатами")]
    public void MenuMap_IsCompleteAndConsistent()
    {
        Assert.Equal(15, DemoCatalog.All.Length);                    // столько же пунктов, сколько в меню

        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 },
            DemoCatalog.All.Select(d => d.Number).ToArray());        // номера 1…15 без пропусков и дублей

        Assert.All(DemoCatalog.All, d =>
        {
            Assert.False(string.IsNullOrWhiteSpace(d.Title), $"пункт {d.Number}: пустой заголовок");
            Assert.NotNull(d.Run);                                   // каждый пункт ведёт на демонстрацию
            Assert.NotEmpty(DemoCatalog.ExpectedMarkers[d.Number]);  // и имеет ожидаемые маркеры вывода
        });
    }

    [Fact(DisplayName = "DT-21: отзывчивость — каждая демонстрация завершается быстрее 15 секунд")]
    public void EveryDemo_CompletesWithinResponsivenessBudget()
    {
        const double budgetSeconds = 15.0;
        var slow = new List<string>();

        foreach (var (number, title, run) in DemoCatalog.All)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            DemoCatalog.Capture(run);
            stopwatch.Stop();

            if (stopwatch.Elapsed.TotalSeconds > budgetSeconds)
                slow.Add($"пункт {number} ({title}): {stopwatch.Elapsed.TotalSeconds:F1} с > {budgetSeconds:F0} с");
        }

        Assert.True(slow.Count == 0,
            "Пункты меню вне бюджета отзывчивости:\n" + string.Join("\n", slow));
    }

    /// <summary>Читатель, который падает при любой попытке чтения — «мертвый» stdin.</summary>
    private sealed class ThrowingReader : TextReader
    {
        private static InvalidOperationException Dead() =>
            new("UI не должен читать Console.In: демонстрации должны быть автономными");

        public override int Peek() => throw Dead();
        public override int Read() => throw Dead();
        public override int Read(char[] buffer, int index, int count) => throw Dead();
        public override string ReadLine() => throw Dead();
        public override string ReadToEnd() => throw Dead();
    }
}
