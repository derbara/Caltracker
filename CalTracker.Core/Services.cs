using System.Text.Encodings.Web;
using System.Text.Json;
namespace CalTracker.Core;

public interface INormCalculator { Nutrition Calculate(UserProfile p); } // интерфейс для расчёта нормы КБЖУ по профилю пользователя

public class MifflinStJeorCalculator : INormCalculator // реализация интерфейса расчёта нормы КБЖУ по формуле Миффлина-Сан Жеора
{
    public Nutrition Calculate(UserProfile p)
    {
        double bmr = 10 * p.Weight + 6.25 * p.Height - 5 * p.Age + (p.Sex == Sex.Мужской ? 5 : -161);
        double k = p.Goal switch { Goal.Похудение => 0.85, Goal.Набор => 1.15, _ => 1 };
        double kcal = bmr * p.Activity * k;
        return new(kcal, kcal * 0.30 / 4, kcal * 0.30 / 9, kcal * 0.40 / 4); // 30% белков, 30% жиров, 40% углеводов
    }
}


public interface IStateStorage { void Save(AppState s, string path); AppState Load(string path); } // интерфейс для сохранения и загрузки состояния приложения (AppState) в файл

public class JsonStateStorage : IStateStorage // реализация интерфейса сохранения и загрузки состояния приложения (AppState) в JSON-файл
{
    static readonly JsonSerializerOptions Options = new()
    { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // Сначала пишем во временный файл, потом подменяем основной.
    // Так при сбое записи старый файл с данными не портится.
    public void Save(AppState s, string path)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var tmp = full + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(s, Options)); // пересоздаем файл, чтобы не оставались старые данные в конце файла
        File.Move(tmp, full, overwrite: true);
    }

    public AppState Load(string path) => // загружаем состояние приложения из JSON-файла
        JsonSerializer.Deserialize<AppState>(File.ReadAllText(path), Options)
        ?? throw new InvalidDataException("Пустой файл состояния");
}

public class Tracker(IStateStorage? storage = null, INormCalculator? calculator = null) // основной сервис приложения, который хранит состояние и предоставляет методы для работы с ним
{
    readonly IStateStorage _storage = storage ?? new JsonStateStorage(); 
    readonly INormCalculator _calc = calculator ?? new MifflinStJeorCalculator();

    public AppState State { get; private set; } = CreateDefault(); //
    public event EventHandler? Changed; // событие, которое вызывается при изменении состояния приложения
    public event EventHandler<DateOnly>? LimitExceeded; // событие, которое вызывается, когда суммарная калорийность за день превышает норму. Аргумент — дата, за которую превышена норма

    public Nutrition Norm => _calc.Calculate(State.Profile);
    public IEnumerable<FoodItem> Foods => State.Products.Cast<FoodItem>().Concat(State.Dishes).OrderBy(f => f.Name);
    public IEnumerable<FoodEntry> Day(DateOnly d) => State.Entries.Where(e => e.Date == d).OrderBy(e => e.Meal);
    public Nutrition Total(DateOnly d) => Day(d).Aggregate(Nutrition.Zero, (s, e) => s + e.Total);

    FoodItem? Find(string name) => Foods.FirstOrDefault(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    void CheckName(string name) // проверяет, что название продукта или блюда не пустое и не повторяется
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Введите название");
        if (Find(name) != null) throw new ArgumentException("Такое название уже есть");
    }

    public void AddProduct(string name, Nutrition per100) // добавляет новый продукт в список продуктов
    {
        CheckName(name);
        State.Products.Add(new Product { Name = name.Trim(), Value = per100 });
        OnChanged();
    }

    public void AddEntry(DateOnly date, MealType meal, string food, double grams) // добавляет запись в дневник питания
    {
        var item = Find(food) ?? throw new ArgumentException($"Продукт «{food}» не найден");
        if (grams <= 0) throw new ArgumentException("Масса должна быть больше 0");
        State.Entries.Add(new(date, meal, item.Name, grams, item.Per100.Scale(grams / 100)));
        OnChanged();
        if (Total(date).Kcal > Norm.Kcal) LimitExceeded?.Invoke(this, date);
    }

    public void RemoveEntry(FoodEntry e) { if (State.Entries.Remove(e)) OnChanged(); }

    // Удаляет продукт или блюдо из списка. Записи дневника не трогаем:
    // они хранят свою копию названия и КБЖУ.
    public void RemoveFood(FoodItem f)
    {
        bool removed = f switch
        {
            Product p => State.Products.Remove(p),
            Dish d => State.Dishes.Remove(d),
            _ => false
        };
        if (removed) OnChanged();
    }

    public void CreateDish(string name, DateOnly date, MealType meal) // создаёт блюдо из всех продуктов, которые были съедены в указанном приёме пищи
    {
        CheckName(name);
        var parts = Day(date).Where(e => e.Meal == meal).ToList();
        if (parts.Count == 0) throw new ArgumentException("В этом приёме пищи нет записей");
        State.Dishes.Add(new Dish { Name = name.Trim(), Ingredients = parts });
        OnChanged();
    }

    public void Save(string path) => _storage.Save(State, path);
    public void Load(string path) { State = _storage.Load(path); OnChanged(); }
    public void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    static AppState CreateDefault() => new() // создаём состояние приложения с набором продуктов по умолчанию
    {
        Products =
        [
            new() { Name = "Овсянка", Value = new(352, 12.3, 6.1, 59.5) },
            new() { Name = "Куриная грудка", Value = new(113, 23.6, 1.9, 0.4) },
            new() { Name = "Рис отварной", Value = new(116, 2.2, 0.5, 24.9) },
            new() { Name = "Яблоко", Value = new(47, 0.4, 0.4, 9.8) },
        ]
    };
}
