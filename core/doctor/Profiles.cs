using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using SdkManager;

namespace ProjectDoctor
{
    /// <summary>The Flutter, JDK and Android SDK that one project uses. An empty value means the normal one of this computer.</summary>
    public class Profile
    {
        public string Project { get; set; } = "";
        public string Flutter { get; set; } = "";
        public string Jdk { get; set; } = "";
        public string AndroidSdk { get; set; } = "";
        [System.Text.Json.Serialization.JsonIgnore] public bool Empty => Flutter.Length + Jdk.Length + AndroidSdk.Length == 0;
    }

    /// <summary>
    /// Profiles are kept with the settings of this tool and not in the project. Nothing here changes JAVA_HOME, the PATH or the
    /// settings of Flutter: a program that is started with a profile gets its own variables and its own copy of the settings.
    /// </summary>
    public class Profiles
    {
        static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        readonly string folder;
        public Profiles(string folder = null) { this.folder = folder ?? DefaultFolder; }
        public static string DefaultFolder => Path.Combine(Os.Local, "FlutterDevToolkit");
        string FilePath => Path.Combine(folder, "profiles.json");

        static string Key(string project) { return Os.Trim(Path.GetFullPath(project)); }

        public List<Profile> Load()
        {
            try { return File.Exists(FilePath) ? JsonSerializer.Deserialize<List<Profile>>(File.ReadAllText(FilePath)) ?? new() : new(); }
            catch (JsonException e) { throw new UserException(Lang.T("ملف الإعدادات تالف: ") + FilePath + "\n" + e.Message, e); } // not overwritten, because it holds the choices of every project
        }

        /// <summary>Never null.</summary>
        public Profile Get(string project) { return Load().FirstOrDefault(p => string.Equals(p.Project, Key(project), Os.PathCase)) ?? new Profile { Project = Key(project) }; }

        /// <summary>Saves the choice, after checking that each folder really holds the tool. An empty profile is removed.</summary>
        public void Save(Profile p)
        {
            p.Project = Key(p.Project);
            if (p.Flutter.Length > 0) p.Flutter = FlutterSdk.Read(p.Flutter, "")?.Root ?? throw new UserException(Lang.T("هذا المجلد لا يحتوي Flutter: ") + p.Flutter);
            if (p.Jdk.Length > 0) p.Jdk = JdkManager.Read(p.Jdk)?.Path ?? throw new UserException(Lang.T("هذا المجلد لا يحتوي JDK كاملًا: ") + p.Jdk);
            if (p.AndroidSdk.Length > 0) p.AndroidSdk = Directory.Exists(p.AndroidSdk) && Sdk.LooksLikeSdk(p.AndroidSdk) ? Key(p.AndroidSdk) : throw new UserException(Lang.T("هذا المجلد لا يحتوي Android SDK: ") + p.AndroidSdk);
            var all = Load(); all.RemoveAll(x => string.Equals(x.Project, p.Project, Os.PathCase));
            if (!p.Empty) all.Add(p); else Forget(p.Project);
            Atomic(FilePath, new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(all, Json)));
        }

        void Forget(string project)
        {
            var own = Path.Combine(folder, "projects", Id(project));
            // The links go first, so that nothing behind them is touched.
            foreach (var name in new[] { "dart", "git" }) { var link = Path.Combine(own, "config", name); if (Directory.Exists(link) && new DirectoryInfo(link).LinkTarget != null) Directory.Delete(link); }
            Files.TryDelete(own);
        }

        /// <summary>A file is either the old one or the complete new one, also when the computer stops in between.</summary>
        internal static void Atomic(string file, byte[] content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var temp = file + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            try { File.WriteAllBytes(temp, content); File.Move(temp, file, true); }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        internal static string Id(string project)
        {
            var key = Os.Windows ? Key(project).ToLowerInvariant() : Key(project);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).Substring(0, 16).ToLowerInvariant();
        }

        /// <summary>The variables for a program of this project.</summary>
        public Dictionary<string, string> Variables(Profile p)
        {
            var v = new Dictionary<string, string>(); var path = new List<string>();
            if (p.Flutter.Length > 0) path.Add(Path.Combine(p.Flutter, "bin"));
            if (p.Jdk.Length > 0) { path.Add(Path.Combine(p.Jdk, "bin")); v["JAVA_HOME"] = p.Jdk; }
            if (p.AndroidSdk.Length > 0) v["ANDROID_HOME"] = v["ANDROID_SDK_ROOT"] = p.AndroidSdk;
            if (path.Count > 0) v["PATH"] = string.Join(Path.PathSeparator, path.Append(Environment.GetEnvironmentVariable("PATH")));
            // "flutter config" is stronger than JAVA_HOME and ANDROID_HOME, and it is one file for all projects.
            if (p.Jdk.Length > 0 || p.AndroidSdk.Length > 0) v[Os.Windows ? "APPDATA" : "XDG_CONFIG_HOME"] = OwnSettings(p);
            return v;
        }

        string OwnSettings(Profile p)
        {
            var real = SdkManager.Flutter.SettingsFile;
            if (!Os.Windows && real == Path.Combine(Os.Home, ".flutter_settings")) throw new UserException(Lang.T("يستخدم Flutter ملف إعدادات قديمًا لا يمكن فصله لمشروع واحد: ") + real);
            var own = Path.Combine(folder, "projects", Id(p.Project), "config");
            Directory.CreateDirectory(own);
            var settings = SdkManager.Flutter.Settings();
            if (p.Jdk.Length > 0) settings["jdk-dir"] = p.Jdk;
            if (p.AndroidSdk.Length > 0) settings["android-sdk"] = p.AndroidSdk;
            Atomic(Path.Combine(own, Path.GetFileName(real)), new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(settings, Json)));
            var normal = Os.Windows ? Os.Config : Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") ?? Path.Combine(Os.Home, ".config");
            // The answer to "may Flutter send statistics" stays the same.
            var consent = Path.Combine(normal, ".dart-tool", "dart-flutter-telemetry.config");
            if (Os.Windows && File.Exists(consent)) Atomic(Path.Combine(own, ".dart-tool", Path.GetFileName(consent)), File.ReadAllBytes(consent));
            // Sign-ins to private package servers and the settings of Git are shared through a link.
            foreach (var name in new[] { "dart", "git" }) Share(Path.Combine(normal, name), Path.Combine(own, name));
            return own;
        }

        static void Share(string from, string to)
        {
            if (!Directory.Exists(from) || Directory.Exists(to)) return;
            // Windows allows a junction without administrator rights, but not a symbolic link.
            if (Os.Windows) Proc.Run("cmd.exe", "/d /c mklink /J \"" + to + "\" \"" + from + "\"", null, _ => { }, default);
            else Directory.CreateSymbolicLink(to, from);
        }

        /// <summary>Starts a program in the project with its profile. The input and output are the ones of this terminal.</summary>
        public int Run(Profile p, string program, IEnumerable<string> args)
        {
            var file = Find(p, program); var list = args.ToList();
            ProcessStartInfo info;
            if (Os.Windows && (file.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase)))
            {
                // cmd.exe would run a part of such a text as a command of its own.
                var bad = list.FirstOrDefault(a => a.IndexOfAny("\"%&|<>^!\r\n".ToCharArray()) >= 0);
                if (bad != null) throw new UserException(Lang.T("هذه القيمة تحتوي رمزًا لا يمكن تمريره إلى ملف .bat بأمان: ") + bad);
                info = new ProcessStartInfo("cmd.exe", "/d /s /c \"\"" + file + "\" " + string.Join(" ", list.Select(a => "\"" + a + "\"")) + "\"");
            }
            else { info = new ProcessStartInfo(file); foreach (var a in list) info.ArgumentList.Add(a); }
            info.WorkingDirectory = p.Project; info.UseShellExecute = false;
            Os.AddGit(info);
            foreach (var v in Variables(p)) info.Environment[v.Key] = v.Value;
            try { using var run = Process.Start(info); run.WaitForExit(); return run.ExitCode; }
            catch (System.ComponentModel.Win32Exception e) { throw new UserException(Lang.T("تعذّر تشغيل ") + program + ": " + e.Message, e); }
        }

        static string Find(Profile p, string program)
        {
            if (Path.IsPathRooted(program)) return program;
            var names = Os.Windows && Path.GetExtension(program).Length == 0 ? new[] { program + ".exe", program + ".bat", program + ".cmd" } : new[] { program };
            // The PATH of the profile, because Windows looks into the PATH of this program.
            var folders = new[] { p.Flutter, p.Jdk }.Where(f => f.Length > 0).Select(f => Path.Combine(f, "bin")).Concat(Os.PathFolders(EnvironmentVariableTarget.Process));
            return folders.SelectMany(f => names.Select(n => Path.Combine(f, n))).FirstOrDefault(File.Exists) ?? throw new UserException(Lang.T("لم أجد البرنامج: ") + program);
        }

        /// <summary>Puts the choices of a profile into the picture of this computer, so that the check looks at the same tools.</summary>
        public static void Apply(Profile p, Machine m)
        {
            if (p.Flutter.Length > 0)
            {
                m.ProfileFlutter = FlutterSdk.Read(p.Flutter, "Profile");
                if (m.ProfileFlutter == null) m.BrokenProfile.Add(p.Flutter);
                else { m.Flutters.RemoveAll(f => string.Equals(f.Root, m.ProfileFlutter.Root, Os.PathCase)); m.Flutters.Add(m.ProfileFlutter); }
            }
            if (p.Jdk.Length > 0)
            {
                var jdk = JdkManager.Read(p.Jdk);
                if (jdk == null) m.BrokenProfile.Add(p.Jdk);
                else { m.FlutterJdk = jdk; m.FlutterJdkSource = "Environment Profile"; m.BrokenJdk = null; if (!m.Jdks.Any(j => string.Equals(j.Path, jdk.Path, Os.PathCase))) m.Jdks.Add(jdk); }
            }
            if (p.AndroidSdk.Length > 0)
            {
                if (!Directory.Exists(p.AndroidSdk)) m.BrokenProfile.Add(p.AndroidSdk);
                else { m.AndroidSdk = p.AndroidSdk; m.AndroidSdkSource = "Environment Profile"; m.ProfileSdk = true; }
            }
        }
    }
}
