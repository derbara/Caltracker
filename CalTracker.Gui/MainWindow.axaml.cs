using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using CalTracker.Core;

namespace CalTracker.Gui;

public partial class MainWindow : Window
{
    // Палитра акцентных цветов для настроек
    static readonly (string Name, string Hex)[] Accents =
    [
        ("Фиолетовый", "#7C3AED"),
        ("Синий", "#2563EB"),
        ("Зелёный", "#15803D"),
        ("Оранжевый", "#EA580C"),
        ("Розовый", "#DB2777"),
    ];

    readonly Tracker _t = new();
    string _path = "caltracker.json";
    DateOnly _date = DateOnly.FromDateTime(DateTime.Today); // выбранная дата в календаре. По умолчанию — сегодня
    DateOnly Date => _date;
    MealType Meal => (MealType)MealBox.SelectedItem!;

    public MainWindow() // конструктор окна. Здесь инициализируем элементы управления, подписываемся на события и загружаем файл данных
    {
        InitializeComponent();
        MealBox.ItemsSource = Enum.GetValues<MealType>(); MealBox.SelectedIndex = 0;
        SexBox.ItemsSource = Enum.GetValues<Sex>();
        GoalBox.ItemsSource = Enum.GetValues<Goal>();
        AccentBox.ItemsSource = Accents.Select(a => a.Name).ToList();

        // Любое изменение состояния обновляет экран и сразу сохраняет файл
        _t.Changed += (_, _) => { Refresh(); AutoSave(); };
        _t.LimitExceeded += async (_, d) => await Message($"Превышена норма калорий за {d}");

        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "--file");
        if (i >= 0 && i + 1 < args.Length) _path = args[i + 1];
        Opened += async (_, _) => await Try(() => { if (File.Exists(_path)) _t.Load(_path); });
        Refresh();
    }

    // Автосохранение в текущий файл. Ошибку показываем, но не падаем.
    void AutoSave()
    {
        try { _t.Save(_path); }
        catch (Exception ex) { _ = Message("Не удалось сохранить файл: " + ex.Message); }
    }

    // В Avalonia нет MessageBox, поэтому небольшое своё окно
    Task<bool> Message(string text, bool confirm = false)
    {
        var ok = new Button { Content = "OK", IsDefault = true };
        var cancel = new Button { Content = "Отмена", IsCancel = true, IsVisible = confirm };
        var buttons = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 8 };
        buttons.Children.Add(ok); buttons.Children.Add(cancel);
        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 12 };
        panel.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(buttons);
        var w = new Window { Title = "CalTracker", Width = 400, SizeToContent = SizeToContent.Height,
            Content = panel, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        ok.Click += (_, _) => w.Close(true);
        cancel.Click += (_, _) => w.Close(false);
        return w.ShowDialog<bool>(this);
    }

    async Task Try(Action action) // обёртка для вызова метода с обработкой исключений. Ошибку показываем в MessageBox
    {
        try { action(); }
        catch (Exception ex) { await Message("Ошибка: " + ex.Message); }
    }

    void Refresh() // обновляет экран, перечитывая данные из сервиса Tracker. Вызывается после любого изменения состояния приложения
    {
        var selected = FoodBox.SelectedItem as string;
        var foods = _t.Foods.ToList();
        var names = foods.Select(f => f.Name).ToList();
        FoodBox.ItemsSource = names; FoodList.ItemsSource = foods;
        FoodBox.SelectedItem = names.Contains(selected ?? "") ? selected : names.FirstOrDefault();
        EntryList.ItemsSource = _t.Day(Date).ToList();

        DrawDay();
        DrawCalendar();
        var p = _t.State.Profile;
        SexBox.SelectedItem = p.Sex; GoalBox.SelectedItem = p.Goal;
        AgeBox.Text = $"{p.Age}"; HeightBox.Text = $"{p.Height}";
        WeightBox.Text = $"{p.Weight}"; ActivityBox.Text = $"{p.Activity}";
        ProfileInfo.Text = $"Возраст {p.Age} лет, рост {p.Height} см, вес {p.Weight} кг\nЦель: {p.Goal}\nНорма: {_t.Norm}";

        ApplySettings();
    }

    // Применяет тему и цвет акцента из настроек
    void ApplySettings()
    {
        var s = _t.State.Settings;
        Application.Current!.RequestedThemeVariant = s.DarkTheme ? ThemeVariant.Dark : ThemeVariant.Light;
        var accent = Brush.Parse(s.AccentColor);
        AddButton.Background = accent;
        AddButton.Foreground = Brushes.White;
        AccentBox.SelectedIndex = Math.Max(0, Array.FindIndex(Accents, a => a.Hex == s.AccentColor));
        FileInfo.Text = $"Файл: {Path.GetFileName(_path)}";
        ThemeInfo.Text = s.DarkTheme ? "Сейчас: тёмная тема" : "Сейчас: светлая тема";
    }

    void DrawDay() // рисует карточки с суммарной калорийностью и КБЖУ за день, а также прогресс-бары
    {
        Nutrition total = _t.Total(Date), norm = _t.Norm;
        DayTitle.Text = Date.ToString("d MMMM, dddd", Ru);
        Cards.Children.Clear();
        Cards.Children.Add(Card("Калории", total.Kcal, norm.Kcal, "ккал", "#EA580C"));
        Cards.Children.Add(Card("Белки", total.Protein, norm.Protein, "г", "#DB2777"));
        Cards.Children.Add(Card("Жиры", total.Fat, norm.Fat, "г", "#15803D"));
        Cards.Children.Add(Card("Углеводы", total.Carbs, norm.Carbs, "г", "#2563EB"));
    }

    static Border Card(string title, double eaten, double norm, string unit, string color) // создаёт карточку с прогресс-баром и текстом. Аргументы: заголовок, съедено, норма, единица измерения, цвет
    {
        var panel = new StackPanel { Spacing = 4 };
        void Text(string text, double size) => panel.Children.Add(
            new TextBlock { Text = text, FontSize = size, Foreground = Brushes.White });
        Text($"{title} · {eaten / norm:P0}", 14);
        Text($"{eaten:0} из {norm:0} {unit}", 22);
        panel.Children.Add(new ProgressBar { Maximum = norm, Value = Math.Min(eaten, norm), Height = 10,
            Foreground = Brushes.White, Background = Brush.Parse("#55000000") });
        Text(eaten <= norm ? $"Осталось {norm - eaten:0} {unit}" : $"Сверх нормы {eaten - norm:0} {unit}", 13);
        return new Border { Background = Brush.Parse(color), CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8), Margin = new Thickness(3), Child = panel };
    }

    void DrawCalendar()
    {
        var first = new DateOnly(Date.Year, Date.Month, 1);
        MonthTitle.Text = first.ToString("MMMM yyyy", Ru);
        CalendarGrid.Children.Clear();
        foreach (var d in new[] { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" })
            CalendarGrid.Children.Add(new TextBlock { Text = d, FontWeight = FontWeight.Bold,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center });
        for (int i = 0; i < ((int)first.DayOfWeek + 6) % 7; i++) CalendarGrid.Children.Add(new Panel());

        for (var day = first; day.Month == first.Month; day = day.AddDays(1))
        {
            var target = day;
            double ratio = _t.Total(day).Kcal / _t.Norm.Kcal;
            var color = !_t.Day(day).Any() ? "#E5E7EB" : ratio < 0.9 ? "#FDE047" : ratio <= 1.05 ? "#86EFAC" : "#FCA5A5";
            var button = new Button
            {
                Content = day.Day, Width = 42, Height = 42, Margin = new Thickness(2),
                CornerRadius = new CornerRadius(21), Background = Brush.Parse(color), Foreground = Brushes.Black,
                BorderThickness = new Thickness(3), BorderBrush = Brush.Parse(day == Date ? _t.State.Settings.AccentColor : "#00000000"),
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            button.Click += (_, _) => { _date = target; Refresh(); };
            CalendarGrid.Children.Add(button);
        }
    }

    static readonly System.Globalization.CultureInfo Ru = new("ru-RU");

    void PrevMonth(object? s, RoutedEventArgs e) { _date = _date.AddMonths(-1); Refresh(); }
    void NextMonth(object? s, RoutedEventArgs e) { _date = _date.AddMonths(1); Refresh(); }

    async void AddClick(object? s, RoutedEventArgs e) => await Try(() => // добавление записи в дневник питания. Аргументы: дата, приём пищи, название продукта/блюда, количество граммов
        _t.AddEntry(Date, Meal, FoodBox.SelectedItem as string ?? "", Num.Parse(GramsBox.Text ?? "")));

    void DeleteClick(object? s, RoutedEventArgs e)
    { if (EntryList.SelectedItem is FoodEntry entry) _t.RemoveEntry(entry); }

    // Удаление выбранного продукта или блюда из списка
    void DeleteProductClick(object? s, RoutedEventArgs e)
    { if (FoodList.SelectedItem is FoodItem food) _t.RemoveFood(food); }

    async void DishClick(object? s, RoutedEventArgs e) // создаёт блюдо из всех записей выбранного приёма пищи за день. Аргументы: дата, приём пищи, название блюда
    {
        try
        {
            var name = (DishBox.Text ?? "").Trim();
            var parts = _t.Day(Date).Count(x => x.Meal == Meal);
            _t.CreateDish(name, Date, Meal);
            DishBox.Text = "";
            await Message($"Блюдо «{name}» создано из записей приёма «{Meal}» за {Date:d} ({parts} шт.).\n" +
                "Оно появилось во вкладке «Продукты» с пометкой [блюдо]. " +
                "Чтобы добавить его в дневник, выберите его в поле «продукт» на вкладке «Дневник», укажите граммы и нажмите «Добавить».");
        }
        catch (Exception ex) { await Message("Не удалось создать блюдо: " + ex.Message); }
    }

    async void ProductClick(object? s, RoutedEventArgs e) => await Try(() => _t.AddProduct(PName.Text ?? "", // добавление нового продукта в список продуктов. Аргументы: название продукта, энергетическая ценность на 100 г
        new(Num.Parse(PKcal.Text ?? ""), Num.Parse(PProt.Text ?? ""),
            Num.Parse(PFat.Text ?? ""), Num.Parse(PCarb.Text ?? ""))));

    async void ProfileClick(object? s, RoutedEventArgs e) => await Try(() => // обновление профиля пользователя. Аргументы: возраст, рост, вес, коэффициент активности, пол, цель
    {
        int age = int.Parse(AgeBox.Text ?? "");
        double h = Num.Parse(HeightBox.Text ?? ""), w = Num.Parse(WeightBox.Text ?? ""),
               act = Num.Parse(ActivityBox.Text ?? "");
        if (age is < 18 or > 100 || h is < 100 or > 250 || w is < 30 or > 300 || act is < 1.2 or > 1.9)
            throw new ArgumentException("Проверьте: возраст 18–100, рост 100–250, вес 30–300, активность 1,2–1,9");
        _t.State.Profile = new() { Age = age, Height = h, Weight = w, Activity = act,
            Sex = (Sex)SexBox.SelectedItem!, Goal = (Goal)GoalBox.SelectedItem! };
        _t.OnChanged();
    });

    static readonly FilePickerFileType[] Json = [new("JSON") { Patterns = ["*.json"] }];

    // «Сохранить как…»: выбрать новый файл и переключиться на него
    async void SaveClick(object? s, RoutedEventArgs e)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new()
        { SuggestedFileName = Path.GetFileName(_path), FileTypeChoices = Json });
        if (file?.TryGetLocalPath() is { } path) await Try(() => { _t.Save(path); _path = path; Refresh(); });
    }

    async void OpenClick(object? s, RoutedEventArgs e) // открыть другой файл с данными и переключиться на него
    {
        var files = await StorageProvider.OpenFilePickerAsync(new() { FileTypeFilter = Json });
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path)
            await Try(() => { _t.Load(path); _path = path; Refresh(); });
    }

    void ThemeClick(object? s, RoutedEventArgs e)
    { _t.State.Settings.DarkTheme = !_t.State.Settings.DarkTheme; _t.OnChanged(); }

    // Выбор цвета акцента из списка
    void AccentChanged(object? s, SelectionChangedEventArgs e)
    {
        int i = AccentBox.SelectedIndex;
        if (i < 0 || i >= Accents.Length || Accents[i].Hex == _t.State.Settings.AccentColor) return;
        _t.State.Settings.AccentColor = Accents[i].Hex;
        _t.OnChanged();
    }

    async void HelpClick(object? s, RoutedEventArgs e) => await Message(
        "Горячие клавиши:\n" +
        "F1 — справка\n" +
        "Ctrl/⌘+S — сохранить как…\n" +
        "Ctrl/⌘+O — открыть…\n" +
        "Ctrl/⌘+T — переключить тему\n" +
        "Enter в поле граммов — добавить запись\n" +
        "Delete — удалить выбранную запись\n\n" +
        "Параметры командной строки:\n" +
        "--file <путь> — файл данных (по умолчанию caltracker.json)\n\n" +
        "Пример: dotnet run --project CalTracker.Gui -- --file demo.json\n" +
        "Консоль: dotnet run --project CalTracker.Cli -- help");

    void OnKey(object? s, KeyEventArgs e) // горячие клавиши для быстрого доступа к функциям приложения. Аргументы: нажатая клавиша, модификаторы
    {
        bool cmd = e.KeyModifiers is KeyModifiers.Meta or KeyModifiers.Control;
        if (e.Key == Key.F1) HelpClick(s, e);
        else if (cmd && e.Key == Key.S) SaveClick(s, e);
        else if (cmd && e.Key == Key.O) OpenClick(s, e);
        else if (cmd && e.Key == Key.T) ThemeClick(s, e);
        else if (e.Key == Key.Enter && GramsBox.IsFocused) AddClick(s, e);
        else if (e.Key is Key.Back or Key.Delete && EntryList.IsKeyboardFocusWithin) DeleteClick(s, e);
    }
}
