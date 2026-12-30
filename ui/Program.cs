using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;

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
                RequestedThemeVariant = Variant(model.Theme);
                desktop.MainWindow = new MainWindow(model);
                if (desktop.Args is { Length: > 0 }) model.Open(desktop.Args[0]); // projectdoctor <folder>, or a folder dropped on the icon
            }
            base.OnFrameworkInitializationCompleted();
        }

        /// <summary>Without a choice the window follows the system.</summary>
        public static ThemeVariant Variant(string name) { return name == "dark" ? ThemeVariant.Dark : name == "light" ? ThemeVariant.Light : ThemeVariant.Default; }
    }

    /// <summary>{u:T 'Arabic text'} in a layout file gives the text in the chosen language.</summary>
    public class T : MarkupExtension
    {
        readonly string text;
        public T(string text) { this.text = text; }
        public override object ProvideValue(IServiceProvider services) { return Lang.T(text); }
    }
}
