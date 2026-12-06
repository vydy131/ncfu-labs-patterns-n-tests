using labs.Core;
using labs.Lab08_ChainOfResponsibility;
using Xunit;

namespace labs.Tests.TestLab01_BlackWhiteBox;

/// <summary>
/// ЧЁРНЫЙ ЯЩИК, часть 2: классы эквивалентности и граничные значения
/// для обработчиков поисковой цепочки Lab08_ChainOfResponsibility.
/// Проверяется внешнее поведение: отклонение запроса валидацией,
/// включённость границ диапазонов в фильтрах, пропуск незаданных критериев,
/// порядок прохождения звеньев. Внутренний код звеньев не анализируется.
/// </summary>
public sealed class BlackBox_ChainFilterTests
{
    private static SearchContext Run(SearchHandler chain, SearchRequest request,
        IReadOnlyList<RealEstateObject> source) =>
        SearchPipeline.Execute(chain, request, source);

    private static SearchHandler DefaultChain() => SearchPipeline.BuildDefault();

    // ------------------------------------------------------------------
    // 1. Валидация: классы эквивалентности «некорректный запрос»
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(-1.0, null, null, null, "цена не может быть отрицательной")]        // MinPrice < 0
    [InlineData(null, -0.01, null, null, "цена не может быть отрицательной")]       // MaxPrice < 0
    [InlineData(null, null, -1.0, null, "площадь не может быть отрицательной")]     // MinArea < 0
    [InlineData(null, null, null, -0.5, "площадь не может быть отрицательной")]     // MaxArea < 0
    public void Validation_NegativeBoundaries_Rejected(
        double? minPrice, double? maxPrice, double? minArea, double? maxArea, string expectedReason)
    {
        var request = new SearchRequest
        {
            MinPrice = (decimal?)minPrice, MaxPrice = (decimal?)maxPrice,
            MinArea = minArea, MaxArea = maxArea,
        };

        var ctx = Run(DefaultChain(), request, Fixtures.PriceSample());

        Assert.True(ctx.Rejected);
        Assert.Contains(expectedReason, ctx.RejectionReason);
    }

    [Theory]
    [InlineData(2_000_000.0, 1_000_000.0, "больше MaxPrice")]  // MinPrice > MaxPrice
    [InlineData(60.0, 40.0, "больше MaxArea")]                 // MinArea > MaxArea
    public void Validation_InvertedRanges_Rejected(double first, double second, string expectedReason)
    {
        // first/second трактуются по сценарию: для цены — MinPrice/MaxPrice
        // (в десятичных рублях), для площади — MinArea/MaxArea в м².
        var request = expectedReason == "больше MaxPrice"
            ? new SearchRequest { MinPrice = (decimal)first, MaxPrice = (decimal)second }
            : new SearchRequest { MinArea = first, MaxArea = second };

        var ctx = Run(DefaultChain(), request, Fixtures.PriceSample());

        Assert.True(ctx.Rejected);
        Assert.Contains(expectedReason, ctx.RejectionReason);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Validation_NegativeRooms_Rejected(int minRooms)
    {
        var ctx = Run(DefaultChain(), new SearchRequest { MinRooms = minRooms },
            Fixtures.PriceSample());

        Assert.True(ctx.Rejected);
        Assert.Contains("число комнат не может быть отрицательным", ctx.RejectionReason);
    }

    // ------------------------------------------------------------------
    // 2. Валидация: граничные значения «на границе» — корректный запрос
    // ------------------------------------------------------------------

    [Fact]
    public void Validation_ZeroBoundaries_Accepted()
    {
        // Граница «0»: нулевые цена/площадь/комнаты отрицательными не считаются.
        var ctx = Run(DefaultChain(), new SearchRequest
        {
            MinPrice = 0, MaxPrice = 0, MinArea = 0, MaxArea = 0, MinRooms = 0,
        }, Fixtures.PriceSample());

        Assert.False(ctx.Rejected);
    }

    [Fact]
    public void Validation_MinEqualsMax_Accepted()
    {
        // Равные границы — валидный запрос «точного совпадения».
        var ctx = Run(DefaultChain(), new SearchRequest
        {
            MinPrice = 1_000_000, MaxPrice = 1_000_000, MinArea = 30, MaxArea = 30, MinRooms = 1,
        }, Fixtures.PriceSample());

        Assert.False(ctx.Rejected);
        // После фильтров остаётся только объект на обеих границах.
        var survivor = Assert.Single(ctx.Candidates);
        Assert.Equal("Ровно минимум", survivor.Title);
    }

    [Fact]
    public void Validation_AllCriteriaNull_AcceptedAndPassedThroughWholeChain()
    {
        var source = Fixtures.StatusSample();

        var ctx = Run(DefaultChain(), new SearchRequest(), source);

        Assert.False(ctx.Rejected);
        // Все 4 звена отработали (валидация + три «пропуска»).
        Assert.Equal(4, ctx.Log.Count);
        Assert.Equal(source.Count, ctx.Candidates.Count);
    }

    // ------------------------------------------------------------------
    // 3. Право вето первого звена: отклонённый запрос дальше не идёт
    // ------------------------------------------------------------------

    [Fact]
    public void Chain_RejectedAtValidation_FiltersNeverRun()
    {
        var source = Fixtures.PriceSample();

        var ctx = Run(DefaultChain(), new SearchRequest { MinPrice = -5 }, source);

        Assert.True(ctx.Rejected);
        Assert.Equal(1, ctx.Log.Count);           // сработало только звено «Валидация»
        Assert.Contains("Валидация", ctx.Log[0]);
        Assert.Equal(source.Count, ctx.Candidates.Count); // кандидаты не тронуты
    }

    // ------------------------------------------------------------------
    // 4. Фильтр цены: включённость границ (граничные значения)
    // ------------------------------------------------------------------

    [Fact]
    public void PriceFilter_BothBoundsSet_KeepsObjectsOnBoundaries()
    {
        var ctx = Run(DefaultChain(), new SearchRequest
        {
            MinPrice = 1_000_000, MaxPrice = 2_000_000,
        }, Fixtures.PriceSample());

        Assert.Equal(
            ["Ровно минимум", "Посередине", "Ровно максимум"],
            ctx.Candidates.Select(o => o.Title).ToArray());
    }

    [Fact]
    public void PriceFilter_OnlyMinSet_FiltersFromBelow()
    {
        var ctx = Run(DefaultChain(), new SearchRequest { MinPrice = 1_500_000 },
            Fixtures.PriceSample());

        Assert.Equal(["Посередине", "Ровно максимум", "Дорогая"],
            ctx.Candidates.Select(o => o.Title).ToArray());
    }

    [Fact]
    public void PriceFilter_OnlyMaxSet_FiltersFromAbove()
    {
        var ctx = Run(DefaultChain(), new SearchRequest { MaxPrice = 1_000_000 },
            Fixtures.PriceSample());

        Assert.Equal(["Дешёвая", "Ровно минимум"],
            ctx.Candidates.Select(o => o.Title).ToArray());
    }

    [Fact]
    public void PriceFilter_NoCriteria_LogsSkip()
    {
        var ctx = Run(DefaultChain(), new SearchRequest { MinArea = 40 },
            Fixtures.PriceSample());

        Assert.False(ctx.Rejected);
        Assert.Contains(ctx.Log, l => l.Contains("Фильтр цены") && l.Contains("цена не задана"));
    }

    // ------------------------------------------------------------------
    // 5. Фильтр площади: включённость границ
    // ------------------------------------------------------------------

    [Fact]
    public void AreaFilter_BothBoundsSet_KeepsObjectsOnBoundaries()
    {
        var ctx = Run(DefaultChain(), new SearchRequest { MinArea = 40, MaxArea = 60 },
            Fixtures.AreaSample());

        Assert.Equal(["Ровно минимум", "Посередине", "Ровно максимум"],
            ctx.Candidates.Select(o => o.Title).ToArray());
    }

    [Fact]
    public void AreaFilter_NoCriteria_LogsSkip()
    {
        var ctx = Run(DefaultChain(), new SearchRequest { MaxPrice = 2_000_000 },
            Fixtures.AreaSample());

        Assert.False(ctx.Rejected);
        Assert.Contains(ctx.Log, l => l.Contains("Фильтр площади") && l.Contains("площадь не задана"));
    }

    // ------------------------------------------------------------------
    // 6. Фильтр статуса
    // ------------------------------------------------------------------

    [Fact]
    public void StatusFilter_OnlyPublishedKept()
    {
        var ctx = Run(DefaultChain(), new SearchRequest { Status = ObjectStatus.Published },
            Fixtures.StatusSample());

        var survivor = Assert.Single(ctx.Candidates);
        Assert.Equal("Опубликовано", survivor.Title);
        Assert.Equal(ObjectStatus.Published, survivor.Status);
    }

    [Fact]
    public void StatusFilter_NoStatus_LogsSkipAndKeepsAll()
    {
        var source = Fixtures.StatusSample();

        var ctx = Run(DefaultChain(), new SearchRequest { MinPrice = 0 }, source);

        Assert.False(ctx.Rejected);
        Assert.Contains(ctx.Log, l => l.Contains("Фильтр статуса") && l.Contains("статус не задан"));
        Assert.Equal(source.Count, ctx.Candidates.Count);
    }

    // ------------------------------------------------------------------
    // 7. Расширение цепочки: фильтр комнат (подключается клиентом)
    // ------------------------------------------------------------------

    [Fact]
    public void RoomsFilter_MinRoomsSet_RemovesSmallerRooms()
    {
        var chain = new ValidationHandler();
        chain.SetNext(new PriceFilterHandler())
            .SetNext(new AreaFilterHandler())
            .SetNext(new RoomsFilterHandler())
            .SetNext(new StatusFilterHandler());

        var ctx = Run(chain, new SearchRequest { MinRooms = 2 }, Fixtures.PriceSample());

        Assert.Equal(["Посередине", "Ровно максимум", "Дорогая"],
            ctx.Candidates.Select(o => o.Title).ToArray());
    }

    [Fact]
    public void RoomsFilter_NoRooms_LogsSkip()
    {
        var chain = new ValidationHandler();
        chain.SetNext(new RoomsFilterHandler());

        var ctx = Run(chain, new SearchRequest(), Fixtures.PriceSample());

        Assert.False(ctx.Rejected);
        Assert.Contains(ctx.Log, l => l.Contains("Фильтр комнат") && l.Contains("число комнат не задано"));
    }

    // ------------------------------------------------------------------
    // 8. Сквозной сценарий: полный конвейер по всем критериям
    // ------------------------------------------------------------------

    [Fact]
    public void FullPipeline_AllCriteria_AppliedInOrder()
    {
        var source = new List<RealEstateObject>
        {
            Fixtures.Obj("Подходит",      price: 1_500_000m, area: 50, rooms: 2, status: ObjectStatus.Published),
            Fixtures.Obj("Дешёвая",       price: 500_000m,   area: 50, rooms: 2, status: ObjectStatus.Published),
            Fixtures.Obj("Малая",         price: 1_500_000m, area: 20, rooms: 2, status: ObjectStatus.Published),
            Fixtures.Obj("Однушка",       price: 1_500_000m, area: 50, rooms: 1, status: ObjectStatus.Published),
            Fixtures.Obj("Забронирована", price: 1_500_000m, area: 50, rooms: 2, status: ObjectStatus.Reserved),
        };

        // Клиент собирает расширенную цепочку с фильтром комнат.
        var chain = new ValidationHandler();
        chain.SetNext(new PriceFilterHandler())
            .SetNext(new AreaFilterHandler())
            .SetNext(new RoomsFilterHandler())
            .SetNext(new StatusFilterHandler());

        var ctx = Run(chain, new SearchRequest
        {
            MinPrice = 1_000_000,
            MaxPrice = 2_000_000,
            MinArea = 40,
            MaxArea = 60,
            MinRooms = 2,
            Status = ObjectStatus.Published,
        }, source);

        Assert.False(ctx.Rejected);
        var survivor = Assert.Single(ctx.Candidates);
        Assert.Equal("Подходит", survivor.Title);
        // Порядок звеньев собранной цепочки: 5 записей журнала.
        Assert.Equal(5, ctx.Log.Count);
        Assert.StartsWith("Валидация", ctx.Log[0].Trim());
        Assert.StartsWith("Фильтр цены", ctx.Log[1].Trim());
        Assert.StartsWith("Фильтр площади", ctx.Log[2].Trim());
        Assert.StartsWith("Фильтр комнат", ctx.Log[3].Trim());
        Assert.StartsWith("Фильтр статуса", ctx.Log[4].Trim());
    }
}
