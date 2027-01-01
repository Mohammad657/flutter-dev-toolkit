using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;

namespace Toolkit
{
    /// <summary>{u:T 'Arabic text'} in a layout file gives the text in the chosen language.</summary>
    public class T : MarkupExtension
    {
        readonly string text;
        public T(string text) { this.text = text; }
        public override object ProvideValue(IServiceProvider services) { return Lang.T(text); }
    }

    public class Notify : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected void Raise(params string[] names) { foreach (var n in names) PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n)); }
        protected bool Set<TValue>(ref TValue field, TValue value, [CallerMemberName] string name = null) { if (EqualityComparer<TValue>.Default.Equals(field, value)) return false; field = value; Raise(name); return true; }
    }

    public class DiffLine { public string Text { get; set; } public bool Added => Text.StartsWith('+'); public bool Removed => Text.StartsWith('-'); }

    /// <summary>A question or message over the window.</summary>
    public class Dialog
    {
        public string Title { get; set; } = ""; public string Text { get; set; } = ""; public string Long { get; set; } = "";
        public List<DiffLine> Lines { get; set; } = new(); public string Accept { get; set; } public string Cancel { get; set; }
        /// <summary>A second way to say yes. TookOther tells whether it was chosen.</summary>
        public string Other { get; set; } public bool HasOther => Other != null; public bool TookOther { get; internal set; }
        public bool HasText => Text.Length > 0; public bool HasLong => Long.Length > 0; public bool HasLines => Lines.Count > 0; public bool HasAccept => Accept != null;
        internal readonly TaskCompletionSource<bool> Result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>The logic of a window that asks questions. The Questions control shows them.</summary>
    public class Asking : Notify
    {
        Dialog dialog;
        public Dialog Dialog { get => dialog; private set { if (Set(ref dialog, value)) Raise(nameof(HasDialog)); } }
        public bool HasDialog => dialog != null;
        protected Task<bool> Ask(Dialog d) { Dialog = d; return d.Result.Task; }
        public void AnswerOther() { if (Dialog != null) Dialog.TookOther = true; Answer(true); }
        public void Answer(bool yes) { var d = Dialog; Dialog = null; d?.Result.TrySetResult(yes); }
    }

    /// <summary>A window with the direction of the language, and buttons for the language and for light or dark.</summary>
    public class ToolWindow : Window
    {
        Button themeButton;
        bool Dark => ActualThemeVariant == ThemeVariant.Dark;
        /// <summary>True when this window closes only because the other language takes its place.</summary>
        protected bool Replaced { get; private set; }

        static ToolWindow() { Bidi.Start(); }
        public ToolWindow() { FlowDirection = Lang.Arabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight; }

        /// <summary>Without a choice the window follows the system.</summary>
        public static ThemeVariant Variant(string name) { return name == "dark" ? ThemeVariant.Dark : name == "light" ? ThemeVariant.Light : ThemeVariant.Default; }

        /// <summary>save gets "light" or "dark". again makes the same window with the same contents.</summary>
        protected void Buttons(Button theme, Button language, Action<string> save, Func<ToolWindow> again)
        {
            themeButton = theme; ActualThemeVariantChanged += (s, e) => ShowTheme(); ShowTheme();
            theme.Click += (s, e) => { var name = Dark ? "light" : "dark"; Application.Current.RequestedThemeVariant = Variant(name); save(name); };
            language.Content = Lang.Arabic ? "English" : "\u0627\u0644\u0639\u0631\u0628\u064A\u0629";
            language.Click += (s, e) =>
            {
                Lang.Use(Lang.Arabic ? "en" : "ar");
                try { Lang.Save(Lang.Code); } catch (Exception x) when (x is IOException || x is UnauthorizedAccessException) { } // it stays for this time only
                var next = again(); next.Width = Width; next.Height = Height; next.WindowStartupLocation = WindowStartupLocation.Manual; next.Position = Position;
                Replaced = true;
                if (Application.Current.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d) d.MainWindow = next;
                next.Show(); Close();
            };
        }
        void ShowTheme() { themeButton.Content = Dark ? Lang.T("الوضع الفاتح") : Lang.T("الوضع الداكن"); }
    }

    /// <summary>The light or dark choice that the generator and the servers share with their windows for Windows.</summary>
    public static class SharedTheme
    {
        static string FilePath => Path.Combine(Os.Config, "FlutterAuthGen", "theme.txt");
        public static string Read() { try { return File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : ""; } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return ""; } }
        public static void Save(string name) { try { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)); File.WriteAllText(FilePath, name); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } }
    }
}
