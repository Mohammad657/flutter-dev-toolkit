using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SdkManager;

namespace ProjectDoctor
{
    /// <summary>One Flutter on this computer, with the limits that its Gradle plugin enforces.</summary>
    public class FlutterSdk
    {
        public string Root, Version = "", Dart = "", Source = "";
        public FlutterNeeds Needs;
        /// <summary>Gradle, AGP, KGP, Java and MinSdk: below error the build stops, below warn it warns.</summary>
        public readonly Dictionary<string, Revision> Error = new(), Warn = new();
        public string Program => Path.Combine(Root, "bin", Os.Script("flutter"));
        public override string ToString() { return Version + "   " + Root; }

        public static FlutterSdk Read(string root, string source)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(root)) return null;
                root = Os.Real(Os.Trim(Path.GetFullPath(root)));
                if (!File.Exists(Path.Combine(root, "bin", Os.Script("flutter")))) return null;
                var s = new FlutterSdk { Root = root, Source = source };
                var json = Path.Combine(root, "bin", "cache", "flutter.version.json");
                if (File.Exists(json)) { var text = File.ReadAllText(json); s.Version = Field(text, "flutterVersion"); s.Dart = Field(text, "dartSdkVersion").Split(' ')[0]; }
                // Older versions write only these two files.
                var version = Path.Combine(root, "version"); var dart = Path.Combine(root, "bin", "cache", "dart-sdk", "version");
                if (s.Version.Length == 0 && File.Exists(version)) s.Version = File.ReadAllText(version).Trim();
                if (s.Dart.Length == 0 && File.Exists(dart)) s.Dart = File.ReadAllText(dart).Trim();
                s.Needs = new Flutter(s.Program).Needs();
                s.ReadLimits();
                return s;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { return null; }
        }

        static string Field(string json, string name) { return Regex.Match(json, "\"" + name + "\"\\s*:\\s*\"([^\"]*)").Groups[1].Value; }

        void ReadLimits()
        {
            var dir = Path.Combine(Root, "packages", "flutter_tools", "gradle", "src", "main");
            if (!Directory.Exists(dir)) return;
            var file = Directory.EnumerateFiles(dir, "*.kt", SearchOption.AllDirectories).FirstOrDefault(f => Regex.IsMatch(Path.GetFileName(f), "^(DependencyVersionChecker|dependency_version_checker)", RegexOptions.IgnoreCase));
            if (file != null) ParseLimits(File.ReadAllText(file));
        }

        public void ParseLimits(string source)
        {
            foreach (Match m in Regex.Matches(source, @"\b(warn|error)(Gradle|Java|AGP|KGP|MinSdk)Version\b[^=\n]*=\s*(?:\w+\(([\d,\s]+)\)|JavaVersion\.VERSION_(?:1_)?(\d+)|(\d+))"))
                (m.Groups[1].Value == "warn" ? Warn : Error)[m.Groups[2].Value] = Revision.Parse(Regex.Replace(m.Groups[3].Value + m.Groups[4].Value + m.Groups[5].Value, @"\s*,\s*", "."));
        }
    }

    public class FlutterRelease { public string Version, Dart, Hash, Channel; }

    /// <summary>Everything on this computer that the project can use. The tests fill it by hand.</summary>
    public class Machine
    {
        /// <summary>The first one is the one that a new terminal starts.</summary>
        public List<FlutterSdk> Flutters = new();
        public string FvmCache = "";
        /// <summary>The Flutter that the profile of the project chose, or null.</summary>
        public FlutterSdk ProfileFlutter;
        /// <summary>The profile chose the Android SDK, and Flutter writes it into local.properties in the next run.</summary>
        public bool ProfileSdk;
        /// <summary>Folders of the profile that do not exist any more.</summary>
        public readonly List<string> BrokenProfile = new();
        public List<JdkInfo> Jdks = new();
        /// <summary>The JDK that Flutter gives to Gradle, and why.</summary>
        public JdkInfo FlutterJdk; public string FlutterJdkSource = "";
        /// <summary>The setting names a folder without a JDK.</summary>
        public string BrokenJdk;
        public string AndroidSdk; public string AndroidSdkSource = "";
        public Func<string, List<LocalPackage>> Packages = root => new Sdk(root).Scan();
        /// <summary>org.gradle.java.home of the user, which wins over the one of the project.</summary>
        public string UserGradleJavaHome;
        /// <summary>Official Flutter releases, newest first. Empty without a connection.</summary>
        public List<FlutterRelease> Releases = new();

        /// <summary>The same computer, but the project uses this Flutter. With null only a copy.</summary>
        public Machine With(FlutterSdk f)
        {
            var m = (Machine)MemberwiseClone(); m.Flutters = Flutters.ToList(); m.Jdks = Jdks.ToList();
            if (f != null) { m.ProfileFlutter = f; if (!m.Flutters.Contains(f)) m.Flutters.Add(f); }
            return m;
        }

        public static Machine Detect(ProjectInfo project, IEnumerable<string> extraJdks = null)
        {
            var m = new Machine();
            void Add(string root, string source) { var f = FlutterSdk.Read(root, source); if (f != null && !m.Flutters.Any(x => string.Equals(x.Root, f.Root, Os.PathCase))) m.Flutters.Add(f); }
            foreach (var f in Os.AllFlutter(true)) Add(Path.GetDirectoryName(Path.GetDirectoryName(f)), "PATH");
            if (project != null) Add(project.LocalFlutter?.Value, "local.properties");
            m.FvmCache = Environment.GetEnvironmentVariable("FVM_CACHE_PATH") ?? Environment.GetEnvironmentVariable("FVM_HOME") ?? Path.Combine(Os.Home, "fvm");
            var versions = Path.Combine(m.FvmCache, "versions");
            try { if (Directory.Exists(versions)) foreach (var d in Directory.GetDirectories(versions)) Add(d, "FVM"); } catch (UnauthorizedAccessException) { }
            if (project != null) Add(Path.Combine(project.Root, ".fvm", "flutter_sdk"), "FVM");

            var studio = Studio();
            var linked = Flutter.Setting("jdk-dir"); var home = Os.SavedVariable("JAVA_HOME") ?? Environment.GetEnvironmentVariable("JAVA_HOME");
            m.UserGradleJavaHome = UserGradle();
            var settings = Settings.Load();
            var extra = settings.ExtraJdks.Concat(extraJdks ?? Array.Empty<string>()).Concat(new[] { linked, studio, home, m.UserGradleJavaHome, project?.GradleJavaHome?.Value });
            m.Jdks = new JdkManager(settings.JdkRoot.Length > 0 ? settings.JdkRoot : Path.Combine(Settings.Folder, "jdk")).Detect(extra);

            // The order of packages/flutter_tools/lib/src/android/java.dart.
            foreach (var (path, source) in new[] { (linked, "flutter config --jdk-dir"), (studio, "Android Studio"), (home, "JAVA_HOME"), (OnPath(), "PATH") })
            {
                if (string.IsNullOrWhiteSpace(path)) continue;
                m.FlutterJdk = JdkManager.Read(path); m.FlutterJdkSource = source;
                if (m.FlutterJdk == null) m.BrokenJdk = path;
                break;
            }

            // The order of android_sdk.dart.
            var sdks = new[] { (Flutter.Setting("android-sdk"), "flutter config --android-sdk"), (Os.SavedVariable("ANDROID_HOME"), "ANDROID_HOME"), (Os.SavedVariable("ANDROID_SDK_ROOT"), "ANDROID_SDK_ROOT") }
                .Concat(Sdk.Detect(null).Select(p => (p, "")));
            (m.AndroidSdk, m.AndroidSdkSource) = sdks.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s.Item1) && Directory.Exists(s.Item1));
            return m;
        }

        /// <summary>The JDK inside Android Studio, or null.</summary>
        static string Studio()
        {
            var roots = new List<string> { Flutter.Setting("android-studio-dir") };
            if (Os.Windows)
            {
                var google = Path.Combine(Os.Local, "Google");
                // Android Studio writes its folder into a file of this name.
                try { if (Directory.Exists(google)) foreach (var d in Directory.GetDirectories(google, "AndroidStudio*").OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase)) { var f = Path.Combine(d, ".home"); if (File.Exists(f)) roots.Add(File.ReadAllText(f).Trim()); } }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                roots.Add(Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432") ?? "", "Android", "Android Studio"));
            }
            else if (Os.Mac) roots.AddRange(new[] { "/Applications/Android Studio.app/Contents", Os.Home + "/Applications/Android Studio.app/Contents" });
            else roots.AddRange(new[] { "/opt/android-studio", Os.Home + "/android-studio" });
            return roots.Where(r => !string.IsNullOrWhiteSpace(r)).SelectMany(r => new[] { Path.Combine(r, "jbr"), Path.Combine(r, "jre") }).FirstOrDefault(d => JdkManager.Read(d) != null);
        }

        static string OnPath()
        {
            foreach (var d in Os.PathFolders(EnvironmentVariableTarget.Process))
                try { var java = Path.Combine(d, Os.Program("java")); if (File.Exists(java)) return Path.GetDirectoryName(Path.GetDirectoryName(Os.Real(java))); } catch (ArgumentException) { }
            return null;
        }

        static string UserGradle()
        {
            var f = Path.Combine(Environment.GetEnvironmentVariable("GRADLE_USER_HOME") ?? Path.Combine(Os.Home, ".gradle"), "gradle.properties");
            try { return File.Exists(f) ? Properties.Parse(new TextFile(f, File.ReadAllText(f))).GetValueOrDefault("org.gradle.java.home")?.Value : null; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
        }

        /// <summary>The official list of Flutter releases. Nothing about the project is sent. A copy is kept for a day.</summary>
        public static async Task<List<FlutterRelease>> LoadReleases(bool offline, CancellationToken ct)
        {
            var name = "releases_" + (Os.Windows ? "windows" : Os.Mac ? "macos" : "linux") + ".json";
            var file = Path.Combine(Settings.Folder, "cache", "flutter_" + name);
            string text = null;
            if (!offline && !(File.Exists(file) && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < TimeSpan.FromDays(1)))
                try
                {
                    text = await Http.Client.GetStringAsync("https://storage.googleapis.com/flutter_infra_release/releases/" + name, ct).ConfigureAwait(false);
                    var list = ParseReleases(text);
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    File.WriteAllText(file, text);
                    return list;
                }
                catch (Exception e) when (!ct.IsCancellationRequested && (e is System.Net.Http.HttpRequestException || e is OperationCanceledException || e is IOException || e is JsonException || e is UnauthorizedAccessException || e is KeyNotFoundException || e is InvalidOperationException)) { }
            try { return File.Exists(file) ? ParseReleases(File.ReadAllText(file)) : new(); }
            catch (Exception e) when (e is IOException || e is JsonException || e is KeyNotFoundException || e is InvalidOperationException) { return new(); }
        }

        public static List<FlutterRelease> ParseReleases(string json)
        {
            using var d = JsonDocument.Parse(json);
            return d.RootElement.GetProperty("releases").EnumerateArray().Select(r => new FlutterRelease
            {
                Version = r.GetProperty("version").GetString().TrimStart('v'), Hash = r.GetProperty("hash").GetString(), Channel = r.GetProperty("channel").GetString(),
                Dart = r.TryGetProperty("dart_sdk_version", out var v) ? v.GetString().Split(' ')[0] : ""
            }).ToList();
        }
    }
}
