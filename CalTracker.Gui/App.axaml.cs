using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace CalTracker.Gui; 

public partial class App : Application // основной класс приложения Avalonia. В нём указываем, что при запуске нужно открыть главное окно MainWindow
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted() // вызывается после инициализации фреймворка Avalonia. Здесь мы создаём главное окно приложения
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();
        base.OnFrameworkInitializationCompleted();
    }
}
