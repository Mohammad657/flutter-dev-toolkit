using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

/// <summary>
/// Per-user installer for all the apps. setup.txt says what to install. The copy named uninstall.exe in the install folder removes the app.
/// Options: /silent, /nodesktop, /filesonly (no shortcuts and no registration), /dir="C:\path".
/// </summary>
public static class Setup
{
    const string Uninstaller = "uninstall.exe";
    static readonly List<KeyValuePair<string, string>> lines = ReadDescription();
    static string Get(string key) { return lines.First(l => l.Key == key).Value; }
    static string Name { get { return Get("Name"); } }
    static string RegPath { get { return @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Get("Id"); } }

    /// <summary>Shortcut name and program.</summary>
    static string[][] Shortcuts { get { return lines.Where(l => l.Key == "Shortcut").Select(l => l.Value.Split('|')).ToArray(); } }
    /// <summary>A large app is in one archive, and its uninstaller is a small program of its own.</summary>
    const string Package = "package.zip", FileList = "files.txt";
    static bool Has(string resource) { return Assembly.GetExecutingAssembly().GetManifestResourceNames().Contains(resource); }
    static string[] Payload { get { return Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(n => n.StartsWith("payload/")).Select(n => n.Substring(8)).ToArray(); } }

    static List<KeyValuePair<string, string>> ReadDescription()
    {
        using (var r = new StreamReader(Ui.Resource("setup.txt")))
            return r.ReadToEnd().Split('\n').Where(l => l.Contains("=")).Select(l => new KeyValuePair<string, string>(l.Substring(0, l.IndexOf('=')).Trim(), l.Substring(l.IndexOf('=') + 1).Trim())).ToList();
    }

    static bool Expected(Exception e) { return e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException; }
    static string Explain(Exception e) { return Lang.T("لم تكتمل العملية. أغلق الأداة إن كانت مفتوحة ثم حاول مجددًا.\n") + e.Message; }

    [STAThread]
    public static int Main(string[] args)
    {
        var silent = args.Contains("/silent");
        var self = Assembly.GetExecutingAssembly().Location;
        var removing = string.Equals(Path.GetFileName(self), Uninstaller, StringComparison.OrdinalIgnoreCase);
        try
        {
            if (silent)
            {
                if (removing) { Uninstall(Path.GetDirectoryName(self)); return 0; }
                var given = args.Where(a => a.StartsWith("/dir=")).Select(a => a.Substring(5).Trim('"')).FirstOrDefault();
                Install(Path.GetFullPath(given ?? DefaultDir()), !args.Contains("/nodesktop"), args.Contains("/filesonly"));
                return 0;
            }
        }
        catch (Exception e) { if (!Expected(e)) throw; Console.Error.WriteLine(e.Message); return 1; }

        var app = Ui.Start(Get("Accent"), Get("AccentDark"), "");
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        if (!removing) { ShowInstaller(); return 0; }
        if (!Ui.Confirm(null, Lang.T("إلغاء تثبيت ") + Name + Lang.T("؟"), Lang.T(Get("Keeps")), Lang.T("إلغاء التثبيت"), true)) return 0;
        try { Uninstall(Path.GetDirectoryName(self)); }
        catch (Exception e) { if (!Expected(e)) throw; Ui.Message(null, Lang.T("لم يُلغَ التثبيت"), Explain(e)); return 1; }
        Ui.Message(null, Lang.T("أُلغي التثبيت"), Lang.T("حُذفت ملفات ") + Name + Lang.T(" واختصاراته."));
        return 0;
    }

    /// <summary>An update goes to the folder of the installed copy.</summary>
    static string DefaultDir()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RegPath))
        {
            var old = k == null ? null : k.GetValue("InstallLocation") as string;
            if (!string.IsNullOrEmpty(old) && Directory.Exists(old)) return old;
        }
        return Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\" + Get("Id"));
    }

    static void ShowInstaller()
    {
        var w = Ui.Window("SetupWindow.xaml");
        w.Title = Lang.T("تثبيت ") + Name;
        w.Find<Image>("Logo").Source = Ui.Icon();
        w.Find<TextBlock>("AppTitle").Text = Name;
        w.Find<TextBlock>("VersionText").Text = Lang.T("الإصدار ") + Get("Version") + Lang.T("   •   لحسابك فقط، دون صلاحيات المدير");
        var older = Older();
        w.Find<TextBlock>("About").Text = Lang.T(Get("About")) + (older.Count == 0 ? "" : "\n\n" + Lang.T("يحل محل الأدوات القديمة، وتبقى إعداداتك: ") + string.Join(Lang.T("، "), older.Select(a => a.Key)));
        var path = w.Find<TextBox>("InstallDir");
        path.Text = DefaultDir();
        w.Find<Button>("Browse").Click += (s, e) => { var p = Ui.PickFolder(w, Lang.T("اختر مكان التثبيت"), null); if (p != null) path.Text = Path.Combine(p, Get("Id")); };
        w.Find<Button>("Cancel").Click += (s, e) => w.Close();
        w.Find<Button>("Install").Click += (s, e) =>
        {
            var error = w.Find<TextBlock>("Error");
            try
            {
                if (!Path.IsPathRooted(path.Text.Trim())) throw new ArgumentException(Lang.T("اكتب مسارًا كاملًا، مثل C:\\Tools\\") + Get("Id"));
                var dir = Path.GetFullPath(path.Text.Trim());
                var left = Install(dir, w.Find<CheckBox>("Desktop").IsChecked == true, false);
                if (left.Count > 0) Ui.Message(w, Lang.T("بقيت أداة قديمة"), Lang.T("أغلقها ثم أزلها من إعدادات Windows: ") + string.Join(Lang.T("، "), left));
                w.Find<UIElement>("Options").Visibility = Visibility.Collapsed;
                w.Find<UIElement>("Finished").Visibility = Visibility.Visible;
                var launch = w.Find<StackPanel>("Launch");
                foreach (var link in Shortcuts.Where(l => l.Length < 3))
                {
                    var exe = Path.Combine(dir, link[1]);
                    var b = new Button { Content = Lang.T("تشغيل ") + link[0], Margin = new Thickness(0, 0, 10, 0), MinHeight = 42 };
                    if (launch.Children.Count == 0) b.SetResourceReference(FrameworkElement.StyleProperty, "Primary");
                    b.Click += (o, x) => { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = dir }); w.Close(); };
                    launch.Children.Add(b);
                }
                var close = new Button { Content = Lang.T("إغلاق"), MinHeight = 42, IsCancel = true };
                close.Click += (o, x) => w.Close();
                launch.Children.Add(close);
            }
            catch (Exception x)
            {
                if (!Expected(x)) throw;
                error.Text = Explain(x);
                error.Visibility = Visibility.Visible;
            }
        };
        w.ShowDialog();
    }

    static string LinkFile(Environment.SpecialFolder folder, string name) { return Path.Combine(Environment.GetFolderPath(folder), name + ".lnk"); }

    /// <summary>The files that an earlier copy wrote here. A name that leaves the folder is ignored.</summary>
    static List<string> Written(string dir)
    {
        var list = Path.Combine(dir, FileList); if (!File.Exists(list)) return Payload.ToList();
        var root = Path.GetFullPath(dir).TrimEnd('\\') + "\\";
        return File.ReadAllLines(list).Where(l => l.Length > 0 && !Path.IsPathRooted(l) && Path.GetFullPath(Path.Combine(dir, l)).StartsWith(root, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    static void InstallPackage(string dir)
    {
        using (var stream = Ui.Resource(Package))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
        {
            var files = zip.Entries.Where(e => e.Name.Length > 0).ToList(); var old = File.Exists(Path.Combine(dir, FileList)) ? Written(dir) : new List<string>();
            // A program that is still open would leave a mix of two versions, so this is known before the first file changes.
            foreach (var f in files.Select(e => e.FullName).Concat(old).Distinct(StringComparer.OrdinalIgnoreCase).Select(n => Path.Combine(dir, n)).Where(File.Exists)) using (File.Open(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            File.WriteAllLines(Path.Combine(dir, FileList), files.Select(e => e.FullName.Replace('/', '\\')).Concat(old).Distinct(StringComparer.OrdinalIgnoreCase));
            foreach (var e in files) { var to = Path.Combine(dir, e.FullName); Directory.CreateDirectory(Path.GetDirectoryName(to)); e.ExtractToFile(to, true); }
            var now = new HashSet<string>(files.Select(e => e.FullName.Replace('/', '\\')), StringComparer.OrdinalIgnoreCase);
            foreach (var f in old.Where(f => !now.Contains(f))) File.Delete(Path.Combine(dir, f));
            File.WriteAllLines(Path.Combine(dir, FileList), now);
        }
    }

    /// <summary>The older apps that this one takes the place of, with their folders.</summary>
    static List<KeyValuePair<string, string>> Older()
    {
        var found = new List<KeyValuePair<string, string>>();
        foreach (var l in lines.Where(l => l.Key == "Replaces"))
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + l.Value))
            {
                var folder = k == null ? null : k.GetValue("InstallLocation") as string;
                if (!string.IsNullOrEmpty(folder) && File.Exists(Path.Combine(folder, Uninstaller))) found.Add(new KeyValuePair<string, string>(k.GetValue("DisplayName") as string ?? l.Value, folder));
            }
        return found;
    }

    /// <summary>Their own uninstallers remove them and keep settings and projects. Gives the names of those that stayed.</summary>
    static List<string> RemoveOlder()
    {
        var left = new List<string>();
        foreach (var a in Older())
            using (var p = Process.Start(new ProcessStartInfo(Path.Combine(a.Value, Uninstaller), "/silent") { UseShellExecute = false })) if (!p.WaitForExit(60000) || p.ExitCode != 0) left.Add(a.Key);
        return left;
    }

    /// <summary>Shortcuts in the Start menu from copies that had no uninstaller. Only those whose program is gone.</summary>
    static void RemoveLeftovers()
    {
        foreach (var l in lines.Where(l => l.Key == "Leftover"))
        {
            var link = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), l.Value); if (!File.Exists(link) || File.Exists((string)Shell().CreateShortcut(link).TargetPath)) continue;
            File.Delete(link); var folder = Path.GetDirectoryName(link); if (!Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
        }
    }

    static List<string> Install(string dir, bool desktop, bool filesOnly)
    {
        Directory.CreateDirectory(dir);
        if (Has(Package)) InstallPackage(dir);
        foreach (var name in Payload)
            using (var from = Ui.Resource("payload/" + name))
            using (var to = File.Create(Path.Combine(dir, name)))
                from.CopyTo(to);
        var uninstall = Path.Combine(dir, Uninstaller);
        if (Has(Uninstaller)) using (var from = Ui.Resource(Uninstaller)) using (var to = File.Create(uninstall)) from.CopyTo(to);
        else File.Copy(Assembly.GetExecutingAssembly().Location, uninstall, true);
        if (filesOnly) return new List<string>();
        foreach (var s in Shortcuts)
        {
            Link(LinkFile(Environment.SpecialFolder.Programs, s[0]), Path.Combine(dir, s[1]), dir);
            if (desktop && s.Length < 3) Link(LinkFile(Environment.SpecialFolder.DesktopDirectory, s[0]), Path.Combine(dir, s[1]), dir);
        }
        RemoveLeftovers();
        using (var k = Registry.CurrentUser.CreateSubKey(RegPath))
        {
            k.SetValue("DisplayName", Name);
            k.SetValue("DisplayVersion", Get("Version"));
            k.SetValue("DisplayIcon", Path.Combine(dir, Shortcuts[0][1]));
            k.SetValue("InstallLocation", dir);
            k.SetValue("UninstallString", "\"" + uninstall + "\"");
            k.SetValue("QuietUninstallString", "\"" + uninstall + "\" /silent");
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        return RemoveOlder();
    }

    static dynamic Shell() { return Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); }

    static void Link(string file, string target, string dir)
    {
        var link = Shell().CreateShortcut(file);
        link.TargetPath = target;
        link.WorkingDirectory = dir;
        link.Save();
    }

    static bool Same(string a, string b) { return a != null && string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }

    /// <summary>Removes only what Install wrote. Other files in the folder stay.</summary>
    static void Uninstall(string dir)
    {
        var written = Written(dir);
        foreach (var name in written) File.Delete(Path.Combine(dir, name));
        foreach (var folder in written.Select(Path.GetDirectoryName).Where(d => d.Length > 0).Distinct().OrderByDescending(d => d.Length).Select(d => Path.Combine(dir, d))) if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
        File.Delete(Path.Combine(dir, FileList));
        // Another copy in a different folder keeps its shortcuts and registration.
        foreach (var s in Shortcuts)
            foreach (var folder in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.DesktopDirectory })
            {
                var link = LinkFile(folder, s[0]);
                if (File.Exists(link) && Same((string)Shell().CreateShortcut(link).TargetPath, Path.Combine(dir, s[1]))) File.Delete(link);
            }
        using (var k = Registry.CurrentUser.OpenSubKey(RegPath))
            if (k != null && Same(k.GetValue("InstallLocation") as string, dir)) Registry.CurrentUser.DeleteSubKeyTree(RegPath, false);
        // A running program cannot delete itself, so cmd does it after a moment. rmdir keeps a folder that is not empty.
        var self = Path.Combine(dir, Uninstaller);
        Process.Start(new ProcessStartInfo("cmd.exe", "/d /s /c \"ping -n 3 127.0.0.1 >nul & del \"" + self + "\" & rmdir \"" + dir + "\"\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() });
    }
}
