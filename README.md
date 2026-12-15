# Комар Ярослава, гр. 241-3211
# CalTracker

Учёт питания, подсчёт калорий и анализ КБЖУ. C# / .NET 10.

## Структура
- `CalTracker.Core` — библиотека классов (модели, расчёт нормы, сохранение), не зависит от интерфейса
- `CalTracker.Gui` — графический интерфейс на Avalonia (macOS, Windows, Linux)
- `CalTracker.Cli` — командная строка

## Запуск
Нужен .NET 10 SDK. На macOS F1 — это Fn+F1, вместо Ctrl в сочетаниях можно нажимать Cmd.

    dotnet run --project CalTracker.Gui
    
    dotnet run --project CalTracker.Cli -- help

## Пример для демонстрации
    dotnet run --project CalTracker.Cli -- --file demo.json add-product Банан 96 1.5 0.2 21
    dotnet run --project CalTracker.Cli -- --file demo.json add Банан 120 Завтрак
    dotnet run --project CalTracker.Cli -- --file demo.json report
    dotnet run --project CalTracker.Gui -- --file demo.json

## Возможности C#
Наследование: `FoodItem` → `Product`, `Dish`. Интерфейсы: `IFoodItem`, `INormCalculator`, `IStateStorage`.
События: `Changed`, `LimitExceeded`. Коллекции и LINQ, record, перегрузка оператора `+`.

## Формула
Миффлина — Сан-Жеора × коэффициент активности; цель: −15 % / 0 / +15 %. Б/Ж/У = 30/30/40 % калорий.
Расчёт учебный, для взрослых; не является медицинской рекомендацией.

## Проверка
- [ ] добавить продукт и запись, увидеть итог за день
- [ ] удалить запись
- [ ] создать блюдо из приёма пищи
- [ ] изменить профиль и режим — норма пересчитывается
- [ ] превысить норму — предупреждение, красная шкала
- [ ] сменить тему, сохранить, перезапустить, загрузить
- [ ] ввести неверное число — сообщение об ошибке
