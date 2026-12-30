using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace SdkManager
{
    public class DoctorSection
    {
        public string Title { get; set; }
        /// <summary>ok, partial or missing.</summary>
        public string Status { get; set; }
        public string Details { get; set; }
        /// <summary>The page of this app that can fix the problem: browser, visualstudio, android, or empty.</summary>
        public string Fix { get; set; }
    }

    public class FlutterPlatform
    {
        public string Id, Setting;
        public string Title { get; set; }
        public string Description { get; set; }
        public bool Enabled { get; set; }
    }

    public class FlutterNeeds { public string CompileSdk, Ndk, MinSdk, TargetSdk; }

    /// <summary>The Flutter program on this computer.</summary>
    public class Flutter
    {
        public readonly string Bat;
        readonly SemaphoreSlim one = new SemaphoreSlim(1); // Flutter locks itself, so run one command at a time

        public Flutter(string bat) { Bat = bat; }
        public string Root { get { return Path.GetDirectoryName(Path.GetDirectoryName(Bat)); } }

        public static string Find() { return Os.FindFlutter(true); }

        public string Version
        {
            get
            {
                var f = Path.Combine(Root, "bin", "cache", "flutter.version.json");
                return File.Exists(f) ? Regex.Match(File.ReadAllText(f), "\"flutterVersion\"\\s*:\\s*\"([^\"]+)").Groups[1].Value : "";
            }
        }

        public async Task<int> Run(string args, Action<string> line, CancellationToken ct)
        {
            await one.WaitAsync(ct).ConfigureAwait(false);
            try { return await Task.Run(() => Proc.Run(Bat, "--no-version-check " + args, null, line, ct), ct).ConfigureAwait(false); }
            finally { one.Release(); }
        }

        async Task Config(string args, CancellationToken ct)
        {
            var output = new List<string>();
            var code = await Run("config " + args, output.Add, ct).ConfigureAwait(false);
            if (code != 0) throw new UserException(Lang.T("فشل ضبط Flutter: ") + string.Join(" ", output.Where(l => l.Trim().Length > 0).Take(3)));
        }

        public Task LinkSdk(string path, CancellationToken ct) { return Config("--android-sdk \"" + Os.Trim(path) + "\"", ct); }
        public Task LinkJdk(string path, CancellationToken ct) { return Config("--jdk-dir \"" + Os.Trim(path) + "\"", ct); }

        // ---- Settings ----

        /// <summary>The same rules as in packages/flutter_tools/lib/src/base/config.dart.</summary>
        public static string SettingsFile
        {
            get
            {
                string folder;
                if (Os.Windows) return Path.Combine(Proc.Environment.TryGetValue("APPDATA", out folder) ? folder : Folders.Roaming, ".flutter_settings");
                var old = Path.Combine(Os.Home, ".flutter_settings");
                if (File.Exists(old)) return old;
                // Flutter puts its file directly into this folder, without a folder of its own.
                if (!Proc.Environment.TryGetValue("XDG_CONFIG_HOME", out folder)) folder = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") ?? Path.Combine(Os.Home, ".config", "flutter");
                return Path.Combine(folder, "settings");
            }
        }

        /// <summary>The settings that Flutter saved. Reading the file is instant, unlike starting Flutter.</summary>
        public static Dictionary<string, object> Settings()
        {
            var f = SettingsFile;
            try { if (File.Exists(f)) return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(f)) ?? new Dictionary<string, object>(); }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            catch (IOException) { }
            return new Dictionary<string, object>();
        }

        public static string Setting(string name) { object v; return Settings().TryGetValue(name, out v) ? v as string : null; }

        public static List<FlutterPlatform> Platforms()
        {
            var s = Settings();
            var list = new List<FlutterPlatform>
            {
                new FlutterPlatform { Id = "android", Setting = "enable-android", Title = "Android", Description = Lang.T("يحتاج Android SDK وJDK") },
                new FlutterPlatform { Id = "ios", Setting = "enable-ios", Title = "iOS", Description = Lang.T("البناء يحتاج جهاز Mac") },
                new FlutterPlatform { Id = "web", Setting = "enable-web", Title = "Web", Description = Lang.T("يحتاج Chrome أو متصفح Chromium") },
                new FlutterPlatform { Id = "windows", Setting = "enable-windows-desktop", Title = "Windows", Description = Lang.T("يحتاج Visual Studio مع C++") },
                new FlutterPlatform { Id = "macos", Setting = "enable-macos-desktop", Title = "macOS", Description = Lang.T("البناء يحتاج جهاز Mac") },
                new FlutterPlatform { Id = "linux", Setting = "enable-linux-desktop", Title = "Linux", Description = Lang.T("البناء يحتاج جهاز Linux") }
            };
            object v;
            foreach (var p in list) p.Enabled = !(s.TryGetValue(p.Setting, out v) && v is bool && !(bool)v); // on unless switched off
            return list;
        }

        public Task SetPlatform(FlutterPlatform p, bool on, CancellationToken ct) { return Config("--" + (on ? "" : "no-") + p.Setting, ct); }

        // ---- What this Flutter version needs ----

        public FlutterNeeds Needs()
        {
            var dir = Path.Combine(Root, "packages", "flutter_tools", "gradle");
            if (!Directory.Exists(dir)) return null;
            foreach (var f in Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories).Where(f => Regex.IsMatch(Path.GetFileName(f), @"^(FlutterExtension\.(kt|groovy)|flutter\.groovy)$")))
            {
                var n = ParseNeeds(File.ReadAllText(f));
                if (n != null) return n;
            }
            return null;
        }

        public static FlutterNeeds ParseNeeds(string source)
        {
            var sdk = Regex.Match(source, @"\bcompileSdkVersion\b[^=\r\n]*=\s*(\d+)");
            var ndk = Regex.Match(source, "\\bndkVersion\\b[^=\r\n]*=\\s*[\"']([\\d.]+)[\"']");
            Func<string, string> number = name => { var m = Regex.Match(source, @"\b" + name + @"\b[^=\r\n]*=\s*(\d+)"); return m.Success ? m.Groups[1].Value : null; };
            return sdk.Success ? new FlutterNeeds { CompileSdk = sdk.Groups[1].Value, Ndk = ndk.Success ? ndk.Groups[1].Value : null, MinSdk = number("minSdkVersion"), TargetSdk = number("targetSdkVersion") } : null;
        }

        // ---- Doctor ----

        public static List<DoctorSection> ParseDoctor(IEnumerable<string> lines)
        {
            var result = new List<DoctorSection>();
            foreach (var raw in lines)
            {
                var m = Regex.Match(raw, @"^\s?\[(.)\]\s+(.*)$");
                if (m.Success)
                {
                    var c = m.Groups[1].Value[0];
                    var title = m.Groups[2].Value.Trim();
                    var s = new DoctorSection { Title = title, Details = "", Fix = "", Status = c == '✓' || c == '√' || c == '+' ? "ok" : c == '!' ? "partial" : "missing" };
                    if (s.Status != "ok") s.Fix = title.StartsWith("Chrome") ? "browser" : title.StartsWith("Visual Studio") ? "visualstudio" : title.StartsWith("Android toolchain") ? "android" : "";
                    result.Add(s);
                }
                else if (result.Count > 0 && Regex.IsMatch(raw, @"^\s+\S")) result.Last().Details += (result.Last().Details.Length > 0 ? "\n" : "") + raw.Trim();
            }
            return result;
        }
    }

    public class Browser
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public bool Active { get; set; }
    }

    /// <summary>Flutter web starts any Chromium browser that CHROME_EXECUTABLE points to.</summary>
    public static class Browsers
    {
        static IEnumerable<string> Paths()
        {
            if (Os.Mac) return new[] { "Google Chrome", "Brave Browser", "Microsoft Edge", "Vivaldi", "Chromium", "Opera" }.SelectMany(n => new[] { "/Applications/", Os.Home + "/Applications/" }.Select(d => d + n + ".app/Contents/MacOS/" + n));
            if (!Os.Windows) return new[] { "google-chrome", "google-chrome-stable", "chromium", "chromium-browser", "brave-browser", "microsoft-edge", "vivaldi", "opera" }
                .SelectMany(n => Os.PathFolders(EnvironmentVariableTarget.Process).Select(d => Path.Combine(d, n))).Where(File.Exists);
            var pf = Environment.GetEnvironmentVariable("ProgramW6432") ?? ""; var x86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            var local = Folders.Local;
            var paths = new List<string>();
            foreach (var root in new[] { pf, x86, local })
                foreach (var p in new[] { @"Google\Chrome\Application\chrome.exe", @"BraveSoftware\Brave-Browser\Application\brave.exe", @"Microsoft\Edge\Application\msedge.exe", @"Vivaldi\Application\vivaldi.exe",
                    @"Chromium\Application\chrome.exe", @"Thorium\Application\thorium.exe", @"Yandex\YandexBrowser\Application\browser.exe", @"Programs\Opera\opera.exe", @"Programs\Opera GX\opera.exe", @"CentBrowser\Application\chrome.exe" }) paths.Add(Path.Combine(root, p));
            foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
                using (var h = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
                using (var k = h.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet"))
                    if (k != null) foreach (var n in k.GetSubKeyNames())
                            using (var c = k.OpenSubKey(n + @"\shell\open\command")) if (c != null) paths.Add(Regex.Match(c.GetValue("") as string ?? "", "^\"?(.+?\\.exe)", RegexOptions.IgnoreCase).Groups[1].Value);
            return paths;
        }

        public static List<Browser> Detect()
        {
            var paths = Paths().ToList();
            var active = Active;
            if (!string.IsNullOrEmpty(active)) paths.Add(active);
            return paths.Where(p => p.Length > 0 && IsChromium(p)).Distinct(Os.PathComparer)
                .Select(p => new Browser { Path = p, Name = NameOf(p), Active = string.Equals(p, active, Os.PathCase) }).ToList();
        }

        public static string Active { get { return UserEnv.Get("CHROME_EXECUTABLE"); } }

        /// <summary>On Windows all Chromium builds ship this resource file next to the program or in its version folder. Elsewhere the known names have to do, because the program is often a script.</summary>
        public static bool IsChromium(string exe)
        {
            try
            {
                if (!File.Exists(exe) || !Os.Windows) return File.Exists(exe);
                var dir = Path.GetDirectoryName(exe);
                return new[] { dir }.Concat(Directory.GetDirectories(dir)).Any(d => Directory.EnumerateFiles(d, "*_100_percent.pak").Any());
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (ArgumentException) { return false; }
        }

        static string NameOf(string exe)
        {
            if (!Os.Windows) return Path.GetFileName(exe);
            var n = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe).ProductName;
            return string.IsNullOrWhiteSpace(n) ? Path.GetFileNameWithoutExtension(exe) : n;
        }

        /// <summary>Null goes back to the normal search for Chrome.</summary>
        public static void Use(string exe)
        {
            if (exe != null && !IsChromium(exe)) throw new UserException(Lang.T("هذا البرنامج لا يبدو متصفحًا مبنيًا على Chromium: ") + exe);
            UserEnv.Set("CHROME_EXECUTABLE", exe);
        }
    }

    /// <summary>The settings of this app.</summary>
    public class Settings
    {
        public string SdkPath = "", FlutterPath = "", Theme = "", JdkRoot = "";
        public bool Previews = false, UseGoogleTools = false;
        public List<string> ExtraJdks = new List<string>();

        public static string Folder { get { return Path.Combine(Folders.Local, "FlutterSdkManager"); } }
        static string FilePath { get { return Path.Combine(Folder, "settings.json"); } }

        public static Settings Load()
        {
            try { if (File.Exists(FilePath)) return new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings(); }
            catch (IOException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            return new Settings();
        }

        public void Save()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(this), new UTF8Encoding(false));
        }
    }
}
