using System.Globalization;
namespace CalTracker.Core;

public enum MealType { Завтрак, Обед, Ужин, Перекус }
public enum Sex { Женский, Мужской }
public enum Goal { Похудение, Поддержание, Набор }

public record Nutrition(double Kcal, double Protein, double Fat, double Carbs) // энергетическая ценность и состав продукта или блюда
{
    public static Nutrition Zero => new(0, 0, 0, 0);
    public static Nutrition operator +(Nutrition a, Nutrition b) => //
        new(a.Kcal + b.Kcal, a.Protein + b.Protein, a.Fat + b.Fat, a.Carbs + b.Carbs); 
    public Nutrition Scale(double k) => new(Kcal * k, Protein * k, Fat * k, Carbs * k); // масштабирование на коэффициент k
    public override string ToString() => $"{Kcal:0} ккал, Б {Protein:0.#} / Ж {Fat:0.#} / У {Carbs:0.#}"; // вывод в виде «123 ккал, Б 4.5 / Ж 6.7 / У 8.9»
}

public interface IFoodItem { string Name { get; } Nutrition Per100 { get; } } // интерфейс для продуктов и блюд. У них есть название и энергетическая ценность на 100 г

public abstract class FoodItem : IFoodItem // базовый класс для продуктов и блюд. У него есть название и энергетическая ценность на 100 г
{
    public string Name { get; set; } = "";
    public abstract Nutrition Per100 { get; }
    public override string ToString() => $"{Name} ({Per100} на 100 г)";
}

public class Product : FoodItem // продукт питания, у которого есть энергетическая ценность на 100 г
{
    public Nutrition Value { get; set; } = Nutrition.Zero;
    public override Nutrition Per100 => Value;
}

public class Dish : FoodItem // блюдо, состоящее из нескольких продуктов
{
    public List<FoodEntry> Ingredients { get; set; } = [];
    public override Nutrition Per100 =>
        Ingredients.Aggregate(Nutrition.Zero, (s, e) => s + e.Total)
                   .Scale(100 / Math.Max(1, Ingredients.Sum(e => e.Grams)));
    // В списке блюдо отмечено словом «блюдо», чтобы отличать его от продукта
    public override string ToString() => $"[блюдо] {Name} ({Per100} на 100 г)";
}

public record FoodEntry(DateOnly Date, MealType Meal, string Food, double Grams, Nutrition Total) // запись о съеденном продукте или блюде. Хранится в списке Entries. Дата, приём пищи, название продукта/блюда, количество граммов и энергетическая ценность
{
    public override string ToString() => $"{Meal}: {Food}, {Grams:0} г — {Total}"; 
}

public class UserProfile // профиль пользователя. Хранится в файле данных вместе с продуктами, блюдами и записями о съеденном
{
    public Sex Sex { get; set; }
    public int Age { get; set; } = 20;
    public double Height { get; set; } = 170;
    public double Weight { get; set; } = 60;
    public double Activity { get; set; } = 1.375;
    public Goal Goal { get; set; } = Goal.Поддержание;
}

// Пользовательские настройки. Хранятся в том же файле, что и данные.
public class AppSettings
{
    public bool DarkTheme { get; set; }
    // Цвет акцента в формате #RRGGBB
    public string AccentColor { get; set; } = "#7C3AED";
}

public class AppState // хранит все данные приложения в оперативной памяти
{
    public UserProfile Profile { get; set; } = new();
    public AppSettings Settings { get; set; } = new();
    public List<Product> Products { get; set; } = [];
    public List<Dish> Dishes { get; set; } = [];
    public List<FoodEntry> Entries { get; set; } = [];
}

public static class Num // вспомогательный класс для работы с числами
{
    // принимает и запятую, и точку
    public static double Parse(string s) =>
        double.TryParse(s.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
        && double.IsFinite(v) && v >= 0 ? v : throw new FormatException($"Неверное число: «{s}»");
}
