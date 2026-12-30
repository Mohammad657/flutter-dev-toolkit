using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

/// <summary>Uses a real window without a screen: real clicks, real keys and pictures. Arguments: work-folder [picture-folder [ar|en [light|dark]]].</summary>
static class Harness
{
    static int passed, failed; public static string Work, Shots;
    public static void Check(string name, bool ok, string info = "") { if (ok) passed++; else failed++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (ok ? "" : "   " + info)); }
    public static AppBuilder Without<TApp>() where TApp : Application, new() { return AppBuilder.Configure<TApp>().UseSkia().UseHarfBuzz().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }); }

    /// <summary>Runs the test in both languages, light and dark, and ends the program.</summary>
    public static async Task Run(string[] a, Type setup, Func<string, bool, Task> test, Action other = null)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        Work = Path.GetFullPath(a[0]); Shots = a.Length > 1 ? Path.GetFullPath(a[1]) : null;
        SdkManager.Files.TryDelete(Work); Directory.CreateDirectory(Work); if (Shots != null) Directory.CreateDirectory(Shots);
        var session = HeadlessUnitTestSession.StartNew(setup);
        if (other != null && a.Length > 2 && a[2] == "icon") { await session.Dispatch(other, CancellationToken.None); Environment.Exit(0); }
        foreach (var language in a.Length > 2 ? new[] { a[2] } : new[] { "ar", "en" })
            foreach (var dark in a.Length > 3 ? new[] { a[3] == "dark" } : new[] { false, true })
                try
                {
                    await session.Dispatch(async () =>
                    {
                        Console.WriteLine("-- " + language + (dark ? "-dark" : "-light"));
                        Lang.Use(language); Application.Current.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
                        await test(language, dark); return true;
                    }, CancellationToken.None);
                }
                catch (Exception e) { Check(language + (dark ? " dark" : " light") + " ends without an error", false, e.ToString()); }
        Console.WriteLine("\n" + passed + " passed, " + failed + " failed");
        Environment.Exit(failed); // closing the session from its own thread would wait for itself
    }

    public static async Task Until(Func<bool> done, string what) { for (var i = 0; i < 400 && !done(); i++) await Task.Delay(25); if (!done()) throw new TimeoutException(what); }
    public static async Task Settle(Window w) { for (var i = 0; i < 4; i++) { Dispatcher.UIThread.RunJobs(); w.UpdateLayout(); await Task.Delay(10); } }
    public static bool Shown(Control c) { return c.IsEffectivelyVisible && c.Bounds.Width > 0; }

    /// <summary>By name or by the id for automation. A visible one is better than a hidden one.</summary>
    public static TControl Get<TControl>(Window w, string name) where TControl : Control
    {
        var all = w.GetVisualDescendants().OfType<TControl>().Where(c => c.Name == name || AutomationProperties.GetAutomationId(c) == name).ToList();
        return all.FirstOrDefault(Shown) ?? all.FirstOrDefault() ?? throw new InvalidOperationException("not in the window: " + name);
    }

    /// <summary>A real click with the mouse in the middle, so covered and hidden buttons fail.</summary>
    public static async Task Click(Window w, Control c)
    {
        c.BringIntoView(); await Settle(w);
        if (!Shown(c) || !c.IsEffectivelyEnabled) throw new InvalidOperationException("cannot be clicked: " + c.Name + " " + AutomationProperties.GetAutomationId(c));
        // The tip of the button under the mouse opens after a moment and can cover its neighbor. It closes when the mouse leaves.
        w.MouseMove(new Point(1, 1)); await Settle(w);
        Point Middle() => c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), w).Value;
        bool There(Point p) => w.InputHitTest(p) is Visual v && (v == c || c.IsVisualAncestorOf(v));
        var at = Middle(); for (var i = 0; i < 80 && !There(at); i++) { await Task.Delay(25); await Settle(w); at = Middle(); }
        if (!There(at)) throw new InvalidOperationException("covered or moving: " + c.Name + " " + AutomationProperties.GetAutomationId(c) + " at " + at);
        w.MouseMove(at); w.MouseDown(at, MouseButton.Left); w.MouseUp(at, MouseButton.Left); await Settle(w);
    }
    public static Task Click(Window w, string name) { return Click(w, Get<Control>(w, name)); }

    /// <summary>Types over the old text, as a person does.</summary>
    public static async Task Type(Window w, string name, string text)
    {
        var box = Get<TextBox>(w, name); if (!Shown(box) || !box.IsEffectivelyEnabled) throw new InvalidOperationException("cannot be typed in: " + name);
        box.Focus(); box.SelectAll(); await Settle(w);
        if (text.Length == 0) w.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null); else w.KeyTextInput(text);
        await Settle(w);
    }

    static List<string> Texts(Window w)
    {
        return w.GetVisualDescendants().OfType<Control>().Where(Shown).SelectMany(c => new[] { (c as TextBlock)?.Text, (c as ContentControl)?.Content as string, AutomationProperties.GetName(c), ToolTip.GetTip(c) as string, (c as TextBox)?.PlaceholderText }).Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
    }

    /// <summary>Checks that nothing sticks out and nothing is in the wrong language, and takes a picture.</summary>
    public static void Page(Window w, string name, string language, bool dark)
    {
        var button = language == "ar" ? "English" : "\u0627\u0644\u0639\u0631\u0628\u064A\u0629"; // names the other language in that language
        var wrong = Texts(w).FirstOrDefault(t => t != button && Regex.IsMatch(t, "[\u0600-\u06FF]"));
        if (language == "en") Check(name + ": no Arabic text", wrong == null, wrong);
        var out_ = w.GetVisualDescendants().OfType<Control>().Where(c => c is Button or TextBox or ComboBox).Where(Shown).Where(b => { var r = b.TransformToVisual(w)!.Value; var p1 = r.Transform(new Point(0, 0)); var p2 = r.Transform(new Point(b.Bounds.Width, 0)); return Math.Min(p1.X, p2.X) < -0.5 || Math.Max(p1.X, p2.X) > w.Bounds.Width + 0.5; }).ToList();
        Check(name + ": everything is inside the window", out_.Count == 0, string.Join(", ", out_.Select(b => b.Name + " " + (b as Button)?.Content)));
        if (Shots == null) return;
        using var frame = w.CaptureRenderedFrame(); frame?.Save(Path.Combine(Shots, language + (dark ? "-dark-" : "-light-") + name + ".png"), new PngBitmapEncoderOptions());
    }

    /// <summary>Clicks the language button and gives the new window.</summary>
    public static async Task<Window> OtherLanguage<TWindow>(Window w) where TWindow : Window
    {
        Window next = null;
        using (Window.WindowOpenedEvent.AddClassHandler<TWindow>((x, e) => next = x)) { await Click(w, "LanguageButton"); await Until(() => next != null, "window in the other language"); }
        await Settle(next); return next;
    }
}
