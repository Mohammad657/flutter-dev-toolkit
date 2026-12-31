using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Toolkit;

namespace AuthServersApp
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
                RequestedThemeVariant = ToolWindow.Variant(SharedTheme.Read());
                var model = new ServersModel();
                desktop.MainWindow = new MainWindow(model);
                desktop.Exit += (s, e) => model.StopAll();
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
