using labs.Core;

namespace labs.Lab04_CompositeDecorator;

/// <summary>
/// Самодостаточная демонстрация лабораторной 04:
/// Composite — дерево локаций Регион → Город → Район → Объект;
/// Decorator — цепочки надбавок/скидок поверх базовой цены объекта.
/// </summary>
public static class Lab04Demo
{
    public static void Run()
    {
        Console.WriteLine("╔════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║  Лабораторная 04: Компоновщик + Декоратор                          ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        var objects = SeedData.GenerateObjects(); // 120 объектов, фиксированный seed 42
        Console.WriteLine(
            $"Ядро (SeedData): {objects.Count} объектов недвижимости, {SeedData.Settlements().Count} населённых пунктов, {SeedData.Categories().Count} категорий.");
        Console.WriteLine();

        CompositePart(objects);
        DecoratorPart(objects);
    }

    // ------------------------------------------------------------------
    //  Часть 1. COMPOSITE
    // ------------------------------------------------------------------
    private static void CompositePart(List<RealEstateObject> objects)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 1. COMPOSITE — дерево локаций Регион → Город → Район → Объект");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var root = LocationTreeBuilder.Build(objects);

        // Клиент не знает устройство узлов: он лишь запрашивает агрегаты у
        // ILocationComponent, а группы сами рекурсивно опрашивают детей.
        Console.WriteLine("Сводка по регионам (агрегаты каждая группа считает по своим детям):");
        foreach (var region in root.Children.OfType<LocationGroup>())
            Console.WriteLine(
                $"  {region.Name,-6} городов: {region.Children.Count,2}, объектов: {region.ObjectCount,3}, " +
                $"площадь: {region.TotalArea,8:N0} м², стоимость: {region.TotalPrice,16:N0} ₽");
        Console.WriteLine();
        Console.WriteLine(
            $"Итого по корню (та же операция ILocationComponent): регионов {root.Children.Count}, " +
            $"объектов {root.ObjectCount}, стоимость {root.TotalPrice:N0} ₽.");
        Console.WriteLine(
            $"Плоский обход GetObjects() по всему дереву: {root.GetObjects().Count()} объектов.");
        Console.WriteLine();

        // Полная печать самого компактного поддерева — рекурсивный Display.
        var smallest = root.Children.OfType<LocationGroup>().OrderBy(r => r.ObjectCount).First();
        Console.WriteLine($"Полное поддерево региона «{smallest.Name}» (Display с рекурсией):");
        smallest.Display(2);
        Console.WriteLine();

        // Единообразие: лист и группа отвечают на одни и те же запросы.
        var city = (LocationGroup)smallest.Children[0];
        var district = (LocationGroup)city.Children[0];
        ILocationComponent leaf = district.Children[0];
        Console.WriteLine("Лист и группа обрабатываются одним и тем же кодом клиента:");
        Console.WriteLine($"  лист   «{leaf.Name}»: объектов {leaf.ObjectCount}, цена {leaf.TotalPrice:N0} ₽");
        Console.WriteLine(
            $"  группа «{district.Name}» ({city.Name}): объектов {district.ObjectCount}, " +
            $"суммарная цена {district.TotalPrice:N0} ₽");
        Console.WriteLine();

        // Состав дерева можно менять в рантайме: Add/Remove работают с
        // любым узлом-компоновщиком, агрегаты пересчитываются сами.
        Console.WriteLine("Add/Remove: состав дерева меняется в рантайме без изменения клиента:");
        var extraItem = objects.First(o => o.Settlement.Region != smallest.Name);
        var extra = new RealEstateLeaf(extraItem);
        Console.WriteLine($"  до            : в «{district.Name}» объектов {district.ObjectCount}");
        district.Add(extra);
        Console.WriteLine(
            $"  Add(«{extraItem.Title}») → объектов {district.ObjectCount}, стоимость {district.TotalPrice:N0} ₽");
        district.Remove(extra);
        Console.WriteLine($"  Remove(…)     → объектов {district.ObjectCount}");
        Console.WriteLine();
    }

    // ------------------------------------------------------------------
    //  Часть 2. DECORATOR
    // ------------------------------------------------------------------
    private static void DecoratorPart(List<RealEstateObject> objects)
    {
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine(" ЧАСТЬ 2. DECORATOR — комиссия, налог и скидка поверх базовой цены");
        Console.WriteLine("──────────────────────────────────────────────────────────────────────");
        Console.WriteLine();

        var item = objects.OrderByDescending(o => o.Price).First();
        Console.WriteLine($"Объект: {item}");
        Console.WriteLine();

        // Пошаговое наложение правил: каждый декоратор оборачивает всю
        // предыдущую цепочку, клиент вызывает один и тот же интерфейс.
        Console.WriteLine("Пошаговое наложение правил ценообразования:");
        IPriceComponent price = new BasePrice(item);
        Console.WriteLine($"  шаг 0 (BasePrice)          : {price.GetFinalPrice(),14:N0} ₽");
        price = new TaxDecorator(price);
        Console.WriteLine($"  шаг 1 (+ Tax 1%)           : {price.GetFinalPrice(),14:N0} ₽");
        price = new CommissionDecorator(price);
        Console.WriteLine($"  шаг 2 (+ Комиссия 5%)      : {price.GetFinalPrice(),14:N0} ₽");
        price = new DiscountDecorator(price);
        Console.WriteLine($"  шаг 3 (− Скидка 10%)       : {price.GetFinalPrice(),14:N0} ₽");
        Console.WriteLine();
        Console.WriteLine($"Полная цепочка Describe(): {price.Describe()}.");
        Console.WriteLine();

        // Процентные правила коммутативны: (1+5%)·(1+1%) = (1+1%)·(1+5%),
        // поэтому порядок их наложения не меняет итог. Для правил с фикс.
        // суммой (не процентом) порядок в стеке уже был бы важен.
        var commissionThenTax = new TaxDecorator(new CommissionDecorator(new BasePrice(item)));
        var taxThenCommission = new CommissionDecorator(new TaxDecorator(new BasePrice(item)));
        Console.WriteLine("Порядок процентных правил в стеке не влияет на итог (умножение коммутативно):");
        Console.WriteLine($"  Комиссия 5% → Налог 1% : {commissionThenTax.GetFinalPrice():N0} ₽");
        Console.WriteLine($"  Налог 1% → Комиссия 5% : {taxThenCommission.GetFinalPrice():N0} ₽");
        Console.WriteLine();

        // Один и тот же стек правил применяется к любому объекту без создания
        // подклассов («цена с комиссией и скидкой» и т.п. не понадобились).
        Console.WriteLine("Один и тот же стек правил (+налог 1% → +комиссия 5% → −скидка 10%) для выборки объектов:");
        foreach (var obj in objects.OrderByDescending(o => o.Price).Take(3))
        {
            var decorated = new DiscountDecorator(
                new CommissionDecorator(
                    new TaxDecorator(new BasePrice(obj))));
            Console.WriteLine(
                $"  {obj.Title,-32} база: {obj.Price,14:N0} ₽ → итог: {decorated.GetFinalPrice(),14:N0} ₽");
        }

        Console.WriteLine();
        Console.WriteLine("Вывод: правила цены комбинируются динамически (3 класса декораторов вместо");
        Console.WriteLine("2^3 подклассов цен), а дерево локаций обрабатывается единым кодом через");
        Console.WriteLine("ILocationComponent независимо от того, лист это или целая группа.");
        Console.WriteLine();
    }
}
