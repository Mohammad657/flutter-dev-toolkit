using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Toolkit;

namespace ProjectDoctorApp
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args) { return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args); }
        public static AppBuilder BuildAvaloniaApp() { return AppBuilder.Configure<App>().UsePlatformDetect(); }
    }

    public class App : Application
    {
        public override void Initialize() { AvaloniaXamlLoader.Load(this); }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                var model = new MainModel();
                RequestedThemeVariant = ToolWindow.Variant(model.Theme);
                desktop.MainWindow = new MainWindow(model);
                if (desktop.Args is { Length: > 0 }) model.Open(desktop.Args[0]); // a folder on the command line, or dropped on the icon
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
