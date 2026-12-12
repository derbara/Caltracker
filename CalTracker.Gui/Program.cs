using Avalonia;

AppBuilder.Configure<CalTracker.Gui.App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args); // точка входа в приложение. Avalonia сама разберёт аргументы командной строки и вызовет соответствующие методы сервиса Tracker
