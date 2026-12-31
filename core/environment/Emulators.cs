using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SdkManager;

namespace FlutterEnvironment
{
    public class Avd
    {
        public string Name = "", Title = "", Folder = "", Image = "", Device = "", Api = "", Abi = ""; /// <summary>Of a running one.</summary>
        public string Serial = ""; public bool Running => Serial.Length > 0;
        /// <summary>The system image is not installed any more.</summary>
        public bool Broken;
        public string Detail => string.Join(", ", new[] { Api, Abi, Device }.Where(x => x.Length > 0));
    }

    /// <summary>The virtual phones of the user.</summary>
    public class Emulators
    {
        readonly Shell shell; readonly string sdk; readonly string home;
        public Emulators(string sdk, Shell shell = null, string home = null) { this.sdk = sdk; this.shell = shell ?? new Shell(); this.home = home ?? Home; }

        public static string Home
        {
            get
            {
                foreach (var (v, below) in new[] { ("ANDROID_AVD_HOME", ""), ("ANDROID_USER_HOME", "avd"), ("ANDROID_EMULATOR_HOME", "avd") }) { var p = Environment.GetEnvironmentVariable(v); if (!string.IsNullOrWhiteSpace(p)) return Path.Combine(p, below); }
                return Path.Combine(Os.Home, ".android", "avd");
            }
        }

        string Program => Path.Combine(sdk, "emulator", Os.Program("emulator")); public bool Installed => shell.Exists(Program);

        public List<Avd> List(IEnumerable<Device> devices = null)
        {
            var result = new List<Avd>(); if (!Directory.Exists(home)) return result;
            foreach (var ini in Directory.GetFiles(home, "*.ini").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                try
                {
                    var top = Read(ini); var a = new Avd { Name = Path.GetFileNameWithoutExtension(ini), Folder = top.GetValueOrDefault("path") ?? "" };
                    if (!Directory.Exists(a.Folder)) a.Folder = Path.Combine(home, a.Name + ".avd"); if (!Directory.Exists(a.Folder)) continue;
                    var c = Read(Path.Combine(a.Folder, "config.ini")); a.Title = c.GetValueOrDefault("avd.ini.displayname") ?? a.Name.Replace('_', ' '); a.Device = c.GetValueOrDefault("hw.device.name") ?? ""; a.Abi = c.GetValueOrDefault("abi.type") ?? "";
                    a.Image = string.Join(";", (c.GetValueOrDefault("image.sysdir.1") ?? "").Split('\\', '/').Where(x => x.Length > 0)); a.Api = Regex.Match(a.Image, @"android-([\w.]+)").Value; a.Broken = a.Image.Length > 0 && !Directory.Exists(Os.Join(sdk, a.Image.Replace(';', '/')));
                    a.Serial = devices?.FirstOrDefault(d => d.Avd == a.Name)?.Serial ?? ""; result.Add(a);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return result;
        }

        static Dictionary<string, string> Read(string file) { return File.Exists(file) ? File.ReadAllLines(file).Select(l => l.Split('=', 2)).Where(p => p.Length == 2).GroupBy(p => p[0].Trim()).ToDictionary(g => g.Key, g => g.Last()[1].Trim()) : new(); }

        Avd Need(string name) { return List().FirstOrDefault(a => a.Name == name) ?? throw new UserException(Lang.T("لا يوجد محاكٍ بهذا الاسم: ") + name); }

        /// <summary>cold: starts Android again and not from the saved state. wipe: like a new phone. test: without a window and without changing the emulator.</summary>
        public void Start(string name, bool cold = false, bool wipe = false, bool test = false)
        {
            if (!Installed) throw new UserException(Lang.T("برنامج Android Emulator غير مثبت. ثبّت الحزمة emulator."));
            var a = Need(name); if (a.Broken) throw new UserException(Lang.T("صورة النظام لهذا المحاكي غير مثبتة: ") + a.Image);
            var args = new List<string> { "-avd", name }; if (cold) args.Add("-no-snapshot-load"); if (wipe) args.Add("-wipe-data"); if (test) args.AddRange(new[] { "-no-window", "-no-audio", "-read-only", "-no-snapshot", "-no-boot-anim" });
            shell.Detach(Program, args);
        }

        public async Task Stop(string serial, CancellationToken ct)
        {
            if (!Regex.IsMatch(serial ?? "", @"\Aemulator-\d+\z")) throw new UserException(Lang.T("رقم الجهاز غير صحيح: ") + serial);
            var (code, text) = await shell.Run(Path.Combine(sdk, "platform-tools", Os.Program("adb")), new[] { "-s", serial, "emu", "kill" }, ct, 30).ConfigureAwait(false); if (code != 0) throw new UserException(text);
        }

        /// <summary>Waits until Android has started.</summary>
        public async Task<string> Wait(string name, Adb adb, CancellationToken ct)
        {
            for (var i = 0; i < 180; i++)
            {
                var d = (await adb.Devices(ct).ConfigureAwait(false)).FirstOrDefault(x => x.Avd == name);
                if (d != null) { var (code, text) = await shell.Run(Path.Combine(sdk, "platform-tools", Os.Program("adb")), new[] { "-s", d.Serial, "shell", "getprop", "sys.boot_completed" }, ct, 10).ConfigureAwait(false); if (code == 0 && text.Trim() == "1") return d.Serial; }
                await Task.Delay(1000, ct).ConfigureAwait(false);
            }
            throw new UserException(Lang.T("لم يكتمل تشغيل المحاكي: ") + name);
        }

        /// <summary>The kinds of phones that avdmanager always knows.</summary>
        public static readonly string[] Models = { "pixel_9", "pixel_8", "pixel_7", "pixel_6", "pixel_5", "pixel_tablet", "pixel_fold", "medium_phone", "small_phone", "medium_tablet" };

        /// <summary>The system images that are installed and fit this computer, the newest first.</summary>
        public List<LocalPackage> Images() { return new Sdk(sdk).Scan().Where(p => p.Path.StartsWith("system-images;")).OrderByDescending(p => Revision.Parse(Regex.Match(p.Path, @"android-([\d.]+)").Groups[1].Value) ?? new Revision(new long[] { 0 }, 0)).ToList(); }

        /// <summary>java: the folder of a JDK, because avdmanager is a Java program.</summary>
        public async Task Create(string name, string image, string model, string java, CancellationToken ct)
        {
            if (!Regex.IsMatch(name ?? "", @"\A[A-Za-z0-9_.-]{1,60}\z") || name.StartsWith('.') || name.StartsWith('-')) throw new UserException(Lang.T("اسم المحاكي: أحرف إنجليزية وأرقام و _ فقط."));
            if (File.Exists(Path.Combine(home, name + ".ini")) || Directory.Exists(Path.Combine(home, name + ".avd"))) throw new UserException(Lang.T("يوجد محاكٍ بهذا الاسم، ولن أكتب فوقه: ") + name);
            if (!Regex.IsMatch(image ?? "", @"\Asystem-images;[\w.;-]+\z") || !Directory.Exists(Os.Join(sdk, image.Replace(';', '/')))) throw new UserException(Lang.T("صورة النظام غير مثبتة: ") + image);
            if (!Regex.IsMatch(model ?? "", @"\A[\w .()-]+\z")) throw new UserException(Lang.T("نوع الجهاز غير صحيح: ") + model);
            var tool = Tool(); if (tool == null) throw new UserException(Lang.T("Android Command-line Tools غير مثبتة في هذا المسار. ثبّتها أولًا من صفحة ANDROID FLUTTER."));
            var before = Proc.Environment.GetValueOrDefault("JAVA_HOME"); if (java != null) Proc.Environment["JAVA_HOME"] = java;
            try
            {
                // "no": the question about a custom hardware profile.
                var (code, text) = await shell.Run(tool, new[] { "--silent", "create", "avd", "-n", name, "-k", image, "-d", model }, ct, 120, "no\n").ConfigureAwait(false);
                if (code != 0 || !File.Exists(Path.Combine(home, name + ".ini"))) throw new UserException(Lang.T("لم يُنشأ المحاكي. ") + (text.Split('\n').LastOrDefault(l => Regex.IsMatch(l, "error|exception|invalid", RegexOptions.IgnoreCase)) ?? text));
            }
            finally { if (before == null) Proc.Environment.Remove("JAVA_HOME"); else Proc.Environment["JAVA_HOME"] = before; }
        }

        string Tool()
        {
            var dir = Path.Combine(sdk, "cmdline-tools"); if (!Directory.Exists(dir)) return null;
            return new[] { Path.Combine(dir, "latest") }.Concat(Directory.GetDirectories(dir).OrderByDescending(d => d, StringComparer.Ordinal)).Select(d => Path.Combine(d, "bin", Os.Script("avdmanager"))).FirstOrDefault(File.Exists);
        }

        /// <summary>What Delete removes, to show it before.</summary>
        public (string Folder, long Bytes) Weigh(string name) { var a = Need(name); return (a.Folder, Disk.Size(a.Folder).Bytes); }

        /// <summary>Deletes the phone with its apps and data. The caller has shown Weigh and has asked.</summary>
        public void Delete(string name, IEnumerable<Device> devices)
        {
            var a = Need(name); if (devices.Any(d => d.Avd == name)) throw new UserException(Lang.T("أوقف المحاكي أولًا."));
            // Only a folder with the marks of an emulator, wherever its file points to.
            if (!a.Folder.EndsWith(".avd", StringComparison.OrdinalIgnoreCase) || !File.Exists(Path.Combine(a.Folder, "config.ini"))) throw new UserException(Lang.T("هذا المجلد ليس محاكيًا، ولن أحذفه: ") + a.Folder);
            Disk.Delete(a.Folder); File.Delete(Path.Combine(home, name + ".ini"));
        }
    }
}
