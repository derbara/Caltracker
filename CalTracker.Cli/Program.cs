using CalTracker.Core;

Console.OutputEncoding = System.Text.Encoding.UTF8;
const string Help = """
caltracker [--file state.json] <команда>
  products                               список продуктов
  add-product <имя> <ккал> <б> <ж> <у>   новый продукт (на 100 г)
  add <имя> <граммы> [приём] [дата]      запись в дневник (дата: 2026-12-11)
  dish <имя> [приём] [дата]              блюдо из записей приёма пищи за день
  remove <номер> [дата]                  удалить запись
  report [дата]                          отчёт КБЖУ за день
  help                                   справка
""";

try // точка входа в приложение. Разбирает аргументы командной строки и вызывает соответствующие методы сервиса Tracker
{
    var a = args.ToList();
    var file = "caltracker.json";
    int i = a.IndexOf("--file");
    if (i >= 0) { file = a[i + 1]; a.RemoveRange(i, 2); }

    var t = new Tracker();
    if (File.Exists(file)) t.Load(file);
    var today = DateOnly.FromDateTime(DateTime.Today); // текущая дата, чтобы по умолчанию использовать её в командах, где дата не указана
    DateOnly Date(int n) => a.Count > n ? DateOnly.Parse(a[n]) : today;
    t.LimitExceeded += (_, d) => Console.WriteLine($"Внимание: превышена норма калорий за {d}");

    switch (a.FirstOrDefault()?.ToLower())  // выбираем команду из аргументов командной строки и вызываем соответствующий метод сервиса Tracker
    {
        case "products": foreach (var f in t.Foods) Console.WriteLine(f); break;
        case "add-product":
            t.AddProduct(a[1], new(Num.Parse(a[2]), Num.Parse(a[3]), Num.Parse(a[4]), Num.Parse(a[5])));
            t.Save(file); break;
        case "add":
            var meal = a.Count > 3 ? Enum.Parse<MealType>(a[3], true) : MealType.Перекус;
            t.AddEntry(Date(4), meal, a[1], Num.Parse(a[2]));
            t.Save(file); break;
        case "dish":
            // Блюдо собирается из всех записей выбранного приёма пищи за день
            var dishMeal = a.Count > 2 ? Enum.Parse<MealType>(a[2], true) : MealType.Перекус;
            t.CreateDish(a[1], Date(3), dishMeal);
            t.Save(file); break;
        case "remove":
            t.RemoveEntry(t.Day(Date(2)).ElementAt(int.Parse(a[1]) - 1));
            t.Save(file); break;
        case "report":
            int n = 1;
            foreach (var e in t.Day(Date(1))) Console.WriteLine($"{n++}. {e}");
            Console.WriteLine($"Итого: {t.Total(Date(1))}\nНорма: {t.Norm}");
            break;
        default: Console.WriteLine(Help); break;
    }
}
catch (Exception ex) // ловим все исключения, чтобы не показывать пользователю стек вызовов
{
    Console.Error.WriteLine("Ошибка: " + ex.Message);
    Environment.ExitCode = 1;
}
