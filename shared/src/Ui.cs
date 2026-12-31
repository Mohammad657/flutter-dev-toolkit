using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

/// <summary>What all the apps share: loading windows, colors, dialogs. The styles are in Theme.xaml.</summary>
public static class Ui
{
    public static bool Dark { get; private set; }
    static string accentLight, accentDark;

    public static Stream Resource(string name)
    {
        var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (s == null) throw new InvalidOperationException("Missing resource " + name);
        return s;
    }

    public static object Xaml(string name) { using (var r = new StreamReader(Resource(name))) return XamlReader.Parse(Lang.Layout(r.ReadToEnd())); }

    /// <summary>Call once at the start. The accents are the color of the app in light and dark mode.</summary>
    public static Application Start(string light, string dark, string theme)
    {
        accentLight = light; accentDark = dark;
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary());
        app.Resources.MergedDictionaries.Add((ResourceDictionary)Xaml("Theme.xaml"));
        app.DispatcherUnhandledException += (s, e) =>
        {
            e.Handled = true;
            var error = e.Exception is AggregateException && e.Exception.InnerException != null ? e.Exception.InnerException : e.Exception;
            Message(app.MainWindow, Lang.T("حدث خطأ غير متوقع"), error.Message);
        };
        SetDark(theme == "dark" || theme != "light" && SystemDark());
        return app;
    }

    static bool SystemDark()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return k != null && (k.GetValue("AppsUseLightTheme") as int?) == 0;
    }

    public static void SetDark(bool dark)
    {
        Dark = dark;
        var c = dark
            ? "Bg=#14171A Side=#1A1E22 Surface=#1D2125 Raised=#2A3036 Sunken=#101316 Field=#171B1F Hover=#262C31 Line=#2A3035 LineStrong=#3B434A Track=#4A535B Text=#EEF1F3 Text2=#A9B3BB Text3=#7C868F Ok=#5CCB8B OkSoft=#17352A Warn=#F0B45A WarnSoft=#3A2D16 Bad=#FF8A80 BadSoft=#40211F Console=#0E1113 ConsoleText=#D5DCE1"
            : "Bg=#F6F7F8 Side=#FFFFFF Surface=#FFFFFF Raised=#FFFFFF Sunken=#E9ECEE Field=#FFFFFF Hover=#F0F2F4 Line=#E3E7EA LineStrong=#CBD2D7 Track=#BCC5CB Text=#171C20 Text2=#55616A Text3=#7D8891 Ok=#137A48 OkSoft=#DDF3E7 Warn=#8F5A00 WarnSoft=#FCEFD3 Bad=#B3261E BadSoft=#FBE3E1 Console=#171B1F ConsoleText=#DCE3E8";
        var d = new ResourceDictionary();
        foreach (var kv in c.Split(' ').Select(x => x.Split('='))) d[kv[0]] = Brush(kv[1]);
        var accent = (Color)ColorConverter.ConvertFromString(dark ? accentDark : accentLight);
        d["Accent"] = Frozen(accent);
        d["OnAccent"] = dark ? Brush("#0D1113") : Brushes.White;
        // The soft accent is the accent mixed into the surface.
        var s = ((SolidColorBrush)d["Surface"]).Color;
        var k = dark ? 0.18 : 0.11;
        d["AccentSoft"] = Frozen(Color.FromRgb((byte)(s.R + (accent.R - s.R) * k), (byte)(s.G + (accent.G - s.G) * k), (byte)(s.B + (accent.B - s.B) * k)));
        Application.Current.Resources.MergedDictionaries[0] = d;
    }

    public static Brush Brush(string hex) { return Frozen((Color)ColorConverter.ConvertFromString(hex)); }
    static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    public static Window Window(string resource)
    {
        var w = (Window)Xaml(resource);
        w.Style = (Style)Application.Current.Resources["AppWindow"];
        w.CommandBindings.Add(new CommandBinding(SystemCommands.CloseWindowCommand, (s, e) => w.Close()));
        w.CommandBindings.Add(new CommandBinding(SystemCommands.MinimizeWindowCommand, (s, e) => w.WindowState = WindowState.Minimized));
        w.CommandBindings.Add(new CommandBinding(SystemCommands.MaximizeWindowCommand, (s, e) => w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized));
        w.Icon = Icon();
        // Never larger than the screen, for small laptops with scaling.
        w.MaxHeight = w.SizeToContent == SizeToContent.Manual ? double.PositiveInfinity : SystemParameters.WorkArea.Height;
        if (w.SizeToContent == SizeToContent.Manual) { w.Width = Math.Min(w.Width, SystemParameters.WorkArea.Width * 0.96); w.Height = Math.Min(w.Height, SystemParameters.WorkArea.Height * 0.96); }
        return w;
    }

    public static BitmapFrame Icon() { using (var s = Resource("app.ico")) return BitmapDecoder.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.OrderByDescending(f => f.PixelWidth).First(); }

    public static T Find<T>(this FrameworkElement root, string name) where T : class
    {
        var e = root.FindName(name) as T;
        if (e == null) throw new InvalidOperationException("Missing element " + name);
        return e;
    }

    /// <summary>Handles buttons inside item templates. The Tag of a button names the action, its DataContext is the item.</summary>
    public static void OnAction(this UIElement list, Action<string, object> action)
    {
        list.AddHandler(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, new RoutedEventHandler((s, e) =>
        {
            var b = e.OriginalSource as System.Windows.Controls.Primitives.ButtonBase;
            var tag = b == null ? null : b.Tag as string;
            if (tag != null) action(tag, b.DataContext);
        }));
    }

    public static TextBlock Text(string text, string style, Thickness margin = default(Thickness))
    {
        var t = new TextBlock { Text = text, Margin = margin };
        t.SetResourceReference(FrameworkElement.StyleProperty, style);
        return t;
    }

    // ---- Dialogs ----

    public static void Message(Window owner, string title, string text) { Ask(owner, title, text, null, Lang.T("حسنًا"), false); }
    public static bool Confirm(Window owner, string title, string text, string yes, bool danger = false) { return Ask(owner, title, text, yes, Lang.T("إلغاء"), danger); }

    static bool Ask(Window owner, string title, string text, string yes, string no, bool danger)
    {
        var w = Window("Dialog.xaml");
        w.Title = title;
        w.Find<TextBlock>("Heading").Text = title;
        w.Find<TextBlock>("Body").Text = text;
        var ok = w.Find<Button>("Yes");
        ok.Content = yes;
        ok.Visibility = yes == null ? Visibility.Collapsed : Visibility.Visible;
        if (danger) ok.SetResourceReference(Control.BackgroundProperty, "Bad");
        w.Find<Button>("No").Content = no;
        w.Find<Button>("No").IsDefault = yes == null || danger; // Enter must not confirm a deletion
        ok.IsDefault = yes != null && !danger;
        var result = false;
        ok.Click += (s, e) => { result = true; w.Close(); };
        w.Find<Button>("No").Click += (s, e) => w.Close();
        Show(w, owner);
        return result;
    }

    public static void Show(Window w, Window owner)
    {
        if (owner != null && owner.IsLoaded) { w.Owner = owner; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; w.ShowInTaskbar = false; }
        w.ShowDialog();
    }

    // The folder window of Explorer, which .NET Framework does not offer.
    [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")] class FileOpenDialog { }
    [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog
    {
        [PreserveSig] int Show(IntPtr parent);
        void SetFileTypes(uint n, IntPtr p); void SetFileTypeIndex(uint i); void GetFileTypeIndex(out uint i); void Advise(IntPtr p, out uint c); void Unadvise(uint c);
        void SetOptions(uint o); void GetOptions(out uint o); void SetDefaultFolder(IShellItem i); void SetFolder(IShellItem i); void GetFolder(out IShellItem i); void GetCurrentSelection(out IShellItem i);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string n); void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string n); void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string t);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string t); void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string t); void GetResult(out IShellItem i);
    }
    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem { void BindToHandler(IntPtr b, ref Guid h, ref Guid i, out IntPtr p); void GetParent(out IShellItem i); void GetDisplayName(uint n, [MarshalAs(UnmanagedType.LPWStr)] out string s); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string path, IntPtr b, ref Guid id, out IShellItem item);

    public static string PickFolder(Window owner, string title, string start)
    {
        var d = (IFileDialog)new FileOpenDialog();
        d.SetOptions(0x20 | 0x40 | 0x800); // folders only, real paths only, must exist
        d.SetTitle(title);
        if (!string.IsNullOrEmpty(start) && Directory.Exists(start))
        {
            IShellItem folder; var id = typeof(IShellItem).GUID;
            SHCreateItemFromParsingName(start, IntPtr.Zero, ref id, out folder);
            d.SetFolder(folder);
        }
        if (d.Show(owner == null ? IntPtr.Zero : new WindowInteropHelper(owner).Handle) != 0) return null;
        IShellItem item; string path;
        d.GetResult(out item);
        item.GetDisplayName(0x80058000, out path);
        return path;
    }
}

/// <summary>The button that changes the language. The window has to start again, so it asks first.</summary>
public static class LanguageChoice
{
    public static void Attach(Button b, Window w)
    {
        b.Content = Lang.Arabic ? "English" : "\u0627\u0644\u0639\u0631\u0628\u064A\u0629";
        b.Click += (s, e) =>
        {
            if (!Ui.Confirm(w, Lang.T("تغيير اللغة؟"), Lang.T("تُفتح الأداة من جديد باللغة الأخرى. ما لم تحفظه يضيع، والسيرفرات العاملة تتوقف."), Lang.T("تغيير وإعادة الفتح"))) return;
            var closed = false;
            EventHandler done = (o, x) => closed = true;
            w.Closed += done;
            w.Close();
            if (!closed) { w.Closed -= done; return; } // running operations, and the user chose to stay
            try { Lang.Save(Lang.Arabic ? "en" : "ar"); }
            catch (IOException x) { Ui.Message(null, Lang.T("لم تُحفظ اللغة"), x.Message); return; }
            catch (UnauthorizedAccessException x) { Ui.Message(null, Lang.T("لم تُحفظ اللغة"), x.Message); return; }
            System.Diagnostics.Process.Start(Assembly.GetExecutingAssembly().Location);
        };
    }
}

/// <summary>Remembers the light or dark choice of the smaller apps in one text file.</summary>
public static class ThemeChoice
{
    static string FilePath { get { return Path.Combine(Environment.GetEnvironmentVariable("APPDATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"FlutterAuthGen\theme.txt"); } }
    public static string Read() { try { return File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : ""; } catch (IOException) { return ""; } }

    public static void Attach(Button b)
    {
        Action label = () => b.Content = Ui.Dark ? Lang.T("الوضع الفاتح") : Lang.T("الوضع الداكن");
        label();
        b.Click += (s, e) =>
        {
            Ui.SetDark(!Ui.Dark);
            label();
            try { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)); File.WriteAllText(FilePath, Ui.Dark ? "dark" : "light"); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        };
    }
}
