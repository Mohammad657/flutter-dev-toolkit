using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SdkManager;

namespace FlutterEnvironment
{
    public class ToolCheck { public string Name = "", Found = "", Fix = ""; public bool Ok, Optional; }

    /// <summary>What building for iOS, macOS, Linux and Windows needs. Everything is only read.</summary>
    public class Toolchains
    {
        readonly Shell shell; readonly string system;
        /// <summary>system: windows, macosx or linux.</summary>
        public Toolchains(Shell shell = null, string system = null) { this.shell = shell ?? new Shell(); this.system = system ?? Os.AndroidName; }

        /// <summary>The kinds of apps that can be built on this system, beside Android and web.</summary>
        public string Target => system == "macosx" ? "iOS / macOS" : system == "linux" ? "Linux" : "Windows";

        public async Task<List<ToolCheck>> Run(CancellationToken ct)
        {
            var list = system == "macosx" ? await Apple(ct).ConfigureAwait(false) : system == "linux" ? await Linux(ct).ConfigureAwait(false) : await Windows(ct).ConfigureAwait(false);
            var git = await Version("git", "--version", @"(\d+\.\d+[\w.]*)", ct).ConfigureAwait(false); list.Insert(0, new ToolCheck { Name = "Git", Ok = git != null, Found = git ?? "", Fix = Lang.T("ثبّت Git من git-scm.com.") });
            return list;
        }

        async Task<string> Ask(string program, IEnumerable<string> args, CancellationToken ct)
        {
            var file = Path.IsPathRooted(program) ? (shell.Exists(program) ? program : null) : shell.Find(program); if (file == null) return null;
            try { var (code, text) = await shell.Run(file, args, ct, 40).ConfigureAwait(false); return code == 0 ? text : null; } catch (UserException) { return null; }
        }

        async Task<string> Version(string program, string arg, string pattern, CancellationToken ct) { var t = await Ask(program, new[] { arg }, ct).ConfigureAwait(false); if (t == null) return null; var m = Regex.Match(t, pattern); return m.Success ? m.Groups[1].Value : t.Split('\n')[0]; }

        async Task<List<ToolCheck>> Apple(CancellationToken ct)
        {
            var list = new List<ToolCheck>(); var where = (await Ask("xcode-select", new[] { "-p" }, ct).ConfigureAwait(false) ?? "").Trim(); var xcode = await Version("xcodebuild", "-version", @"Xcode ([\d.]+)", ct).ConfigureAwait(false);
            // The small command line tools have the same programs, but they cannot build an app.
            var full = xcode != null && !where.Contains("CommandLineTools");
            list.Add(new ToolCheck { Name = "Xcode", Ok = full, Found = full ? xcode + "  " + where : where, Fix = where.Contains("CommandLineTools") ? Lang.T("Command Line Tools وحدها لا تكفي. ثبّت Xcode من App Store ثم شغّل: ") + "sudo xcode-select -s /Applications/Xcode.app/Contents/Developer" : Lang.T("ثبّت Xcode من App Store ثم شغّل: ") + "sudo xcodebuild -runFirstLaunch" });
            if (full)
            {
                var sims = await Ask("xcrun", new[] { "simctl", "list", "devices", "available", "-j" }, ct).ConfigureAwait(false); var count = 0;
                try { if (sims != null) using (var d = JsonDocument.Parse(sims)) count = d.RootElement.GetProperty("devices").EnumerateObject().Where(r => r.Name.Contains("iOS")).Sum(r => r.Value.GetArrayLength()); } catch (Exception e) when (e is JsonException || e is KeyNotFoundException || e is InvalidOperationException) { }
                list.Add(new ToolCheck { Name = "iOS Simulator", Ok = count > 0, Found = count > 0 ? count + "" : "", Fix = Lang.T("نزّل محاكي iOS: ") + "xcodebuild -downloadPlatform iOS" });
            }
            var pod = await Version("pod", "--version", @"(\d+\.\d+[\w.]*)", ct).ConfigureAwait(false); var old = pod != null && Revision.Parse(pod) is { } r && r.CompareTo(new Revision(new long[] { 1, 16, 0 }, 0)) < 0;
            list.Add(new ToolCheck { Name = "CocoaPods", Ok = pod != null && !old, Found = pod ?? "", Fix = old ? Lang.T("هذا الإصدار قديم. حدّثه: ") + "brew upgrade cocoapods" : Lang.T("تحتاجه الإضافات التي لا تدعم Swift Package Manager: ") + "brew install cocoapods" }); return list;
        }

        async Task<List<ToolCheck>> Linux(CancellationToken ct)
        {
            var list = new List<ToolCheck>(); const string all = "sudo apt install clang cmake ninja-build pkg-config libgtk-3-dev liblzma-dev";
            foreach (var (program, name) in new[] { ("clang++", "Clang"), ("cmake", "CMake"), ("ninja", "Ninja"), ("pkg-config", "pkg-config") }) { var v = await Version(program, "--version", @"(\d+\.\d+[\w.]*)", ct).ConfigureAwait(false); list.Add(new ToolCheck { Name = name, Ok = v != null, Found = v ?? "", Fix = Lang.T("على Ubuntu وDebian: ") + all }); }
            foreach (var (library, name, needed) in new[] { ("gtk+-3.0", "GTK 3", true), ("liblzma", "liblzma", false) }) { var v = await Ask("pkg-config", new[] { "--modversion", library }, ct).ConfigureAwait(false); list.Add(new ToolCheck { Name = name, Ok = v != null, Optional = !needed, Found = v ?? "", Fix = Lang.T("على Ubuntu وDebian: ") + all }); }
            var kvm = shell.Exists("/dev/kvm"); list.Add(new ToolCheck { Name = "KVM", Ok = kvm, Optional = true, Found = kvm ? "/dev/kvm" : "", Fix = Lang.T("بدونه يعمل محاكي Android ببطء شديد. فعّل المحاكاة الافتراضية في BIOS.") }); return list;
        }

        async Task<List<ToolCheck>> Windows(CancellationToken ct)
        {
            var list = new List<ToolCheck>(); var where = Path.Combine(Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? @"C:\Program Files (x86)", "Microsoft Visual Studio", "Installer", "vswhere.exe"); string name = "", missing = "";
            // The same parts that Flutter asks for.
            var text = await Ask(where, new[] { "-latest", "-prerelease", "-products", "*", "-format", "json", "-utf8", "-requires", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64", "Microsoft.VisualStudio.Component.VC.CMake.Project" }, ct).ConfigureAwait(false);
            if (Entry(text) is { } good) name = good; else { var any = Entry(await Ask(where, new[] { "-latest", "-prerelease", "-products", "*", "-format", "json", "-utf8" }, ct).ConfigureAwait(false)); if (any != null) { name = any; missing = Lang.T("ينقص الجزء Desktop development with C++. أضفه من Visual Studio Installer."); } }
            list.Add(new ToolCheck { Name = "Visual Studio", Ok = name.Length > 0 && missing.Length == 0, Found = name, Fix = missing.Length > 0 ? missing : Lang.T("ثبّت Visual Studio Build Tools مع Desktop development with C++.") });
            var kits = Path.Combine(Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? "", "Windows Kits", "10", "Include"); var kit = Directory.Exists(kits) ? Directory.GetDirectories(kits, "10.*").Select(Path.GetFileName).OrderByDescending(x => Revision.Parse(x)).FirstOrDefault() : null;
            list.Add(new ToolCheck { Name = "Windows SDK", Ok = kit != null, Found = kit ?? "", Fix = Lang.T("أضف Windows SDK من Visual Studio Installer.") });
            var developer = await Ask("reg", new[] { "query", @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock", "/v", "AllowDevelopmentWithoutDevLicense" }, ct).ConfigureAwait(false); var on = developer != null && Regex.IsMatch(developer, @"0x0*1\b");
            list.Add(new ToolCheck { Name = "Developer Mode", Ok = on, Found = on ? "on" : "", Fix = Lang.T("تحتاجه الإضافات لإنشاء الروابط الرمزية. فعّله من: ") + "start ms-settings:developers" }); return list;
        }

        static string Entry(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { using var d = JsonDocument.Parse(json); return d.RootElement.EnumerateArray().Select(x => x.GetProperty("displayName").GetString() + " " + x.GetProperty("installationVersion").GetString()).FirstOrDefault(); }
            catch (Exception e) when (e is JsonException || e is KeyNotFoundException || e is InvalidOperationException) { return null; }
        }
    }
}
