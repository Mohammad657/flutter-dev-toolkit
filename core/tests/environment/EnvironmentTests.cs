using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FlutterEnvironment;
using ProjectDoctor;
using SdkManager;

/// <summary>Versions, devices, emulators and disk space, with pretend programs and folders. Nothing of this computer is touched.</summary>
static class EnvironmentTests
{
    static int passed, failed; static string work;
    static void Check(string name, bool ok, object info = null) { if (ok) passed++; else failed++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (ok ? "" : "   " + info)); }
    static async Task<string> Error(Func<Task> a) { try { await a(); return ""; } catch (UserException e) { return e.Message; } }
    static void Write(string file, string text = "x") { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, text); }

    /// <summary>Answers by the arguments, and remembers what it was asked.</summary>
    class Pretend : Shell
    {
        public readonly List<string> Asked = new(); public readonly List<string> Inputs = new(); public readonly Dictionary<string, (int, string)> Answers = new(); public readonly HashSet<string> Programs = new(); public Action<string> Then = _ => { };
        public override Task<(int Code, string Text)> Run(string file, IEnumerable<string> args, CancellationToken ct, int seconds = 60, string input = null, Action<string> line = null, string folder = null)
        {
            var all = Path.GetFileNameWithoutExtension(file) + " " + string.Join(" ", args); Asked.Add(all); Inputs.Add(input); Then(all); var hit = Answers.Where(a => all.Contains(a.Key)).OrderByDescending(a => a.Key.Length).Select(a => a.Value).DefaultIfEmpty((0, "")).First();
            if (line != null) foreach (var l in hit.Item2.Split('\n')) line(l); return Task.FromResult(hit);
        }
        public override void Detach(string file, IEnumerable<string> args) { Asked.Add("start " + string.Join(" ", args)); }
        public override bool Exists(string file) { return Programs.Contains("*") || Programs.Contains(Path.GetFileNameWithoutExtension(file)); }
        public override string Find(string name) { return Exists(name) ? name : null; }
    }

    static async Task<int> Main(string[] a)
    {
        Lang.Use("en"); work = Path.GetFullPath(a[0]); Directory.CreateDirectory(work); foreach (var v in new[] { "LOCALAPPDATA", "APPDATA" }) Environment.SetEnvironmentVariable(v, Path.Combine(work, "account")); var none = CancellationToken.None;
        var sdk = Path.Combine(work, "sdk"); var home = Path.Combine(work, "home"); var avds = Path.Combine(home, ".android", "avd");

        // Devices
        var devices = Adb.Parse("List of devices attached\nemulator-5554          device product:sdk model:Pixel_9 device:x transport_id:1\nR58M12ABC   unauthorized usb:1-1 transport_id:2\n192.168.1.20:37123 offline\nadb-R5-x (2)._adb-tls-connect._tcp device model:SM_G99\n0123 no permissions (user in plugdev group); see [http://x]\n\n");
        Check("devices are read", devices.Count == 5 && devices[0].Emulator && devices[0].Model == "Pixel 9" && devices[1].Hint.Contains("USB") && devices[2].Wireless && devices[3].Serial == "adb-R5-x (2)._adb-tls-connect._tcp" && devices[4].Hint.Length > 5, string.Join(" | ", devices));
        var log = LogLine.Parse("12-31 04:23:01.123  1234  5678 I flutter : hello: world"); Check("a log line", log is { Pid: 1234, Level: "I", Tag: "flutter", Text: "hello: world" } && LogLine.Parse("--------- beginning of main") == null);
        var filter = new LogFilter { Level = "W", Text = "LAMP" }; Check("log filters", !filter.Shows(log) && filter.Shows(new LogLine { Level = "E", Tag = "a", Text = "the lamp" }) && !filter.Shows(new LogLine { Level = "I", Text = "lamp" }) && !filter.Shows(new LogLine { Level = "E", Text = "x" }));
        Check("nearby phones", Adb.ParseServices("List of discovered mdns services\nadb-R5\t_adb-tls-connect._tcp\t192.168.1.20:37123\nstudio-x\t_adb-tls-pairing._tcp.\t192.168.1.20:40001\n") is { Count: 2 } near && near[1].Pairing && near[0].Address == "192.168.1.20:37123");

        var shell = new Pretend(); shell.Programs.Add("adb"); var adb = new Adb(sdk, shell); shell.Answers["devices -l"] = (0, "List of devices attached\nemulator-5554 device model:x\nR58 device model:Phone"); shell.Answers["emu avd name"] = (0, "My_Phone\nOK");
        Check("an emulator knows its name", (await adb.Devices(none))[0].Avd == "My_Phone");
        await adb.Pair("192.168.1.20:40001", " 123456 ", none); Check("the code is not in the arguments", shell.Asked.Last() == "adb pair 192.168.1.20:40001" && shell.Inputs.Last() == "123456\n");
        Check("wrong addresses and codes are refused", (await Error(() => adb.Pair("192.168.1.20", "123456", none))).Length > 5 && (await Error(() => adb.Pair("a:1", "12", none))).Length > 5 && (await Error(() => adb.Connect("a:1 -x", none))).Length > 5 && (await Error(() => adb.Connect("a:99999", none))).Length > 5);
        shell.Answers["connect"] = (0, "failed to connect to 192.168.1.20:1"); Check("adb says 0 but failed", (await Error(() => adb.Connect("192.168.1.20:1", none))).Contains("failed to connect")); shell.Answers["connect"] = (0, "connected to x");
        shell.Answers["wlan0"] = (0, "    inet 192.168.1.20/24 brd 192.168.1.255"); Check("without the cable", await adb.Unplug("R58", none) == "192.168.1.20:5555" && shell.Asked.Contains("adb -s R58 tcpip 5555")); shell.Answers["wlan0"] = (0, ""); Check("no Wi-Fi is explained", (await Error(() => adb.Unplug("R58", none))).Contains("Wi-Fi"));
        shell.Answers["logcat"] = (0, "12-31 04:23:01.123  1  5 E flutter : bad\n12-31 04:23:01.124  1  5 D flutter : fine"); shell.Answers["pidof"] = (0, "4321"); var lines = new List<LogLine>(); await adb.Logcat("R58", new LogFilter { Level = "W", Package = "com.example.app" }, lines.Add, none); Check("the log of one app", lines.Single().Text == "bad" && shell.Asked.Last().EndsWith("--pid=4321"));
        shell.Answers["pidof"] = (1, ""); Check("an app that does not run", (await Error(() => adb.Logcat("R58", new LogFilter { Package = "com.example.app" }, lines.Add, none))).Contains("com.example.app") && (await Error(() => adb.Logcat("R58", new LogFilter { Package = "a; rm x" }, lines.Add, none))).Length > 5);

        // Emulators
        void MakeAvd(string name, string image) { Write(Path.Combine(avds, name + ".ini"), "path=" + Path.Combine(avds, name + ".avd") + "\n"); Write(Path.Combine(avds, name + ".avd", "config.ini"), "avd.ini.displayname=" + name.Replace('_', ' ') + "\nabi.type=x86_64\nhw.device.name=pixel_9\nimage.sysdir.1=" + image.Replace(';', '\\') + "\\\n"); Write(Path.Combine(avds, name + ".avd", "userdata.img"), new string('d', 5000)); }
        void Package(string path, string revision = "1") { Write(Path.Combine(Os.Join(sdk, path.Replace(';', '/')), "source.properties"), "Pkg.Revision=" + revision + "\nPkg.Path=" + path + "\n"); Write(Path.Combine(Os.Join(sdk, path.Replace(';', '/')), "big.img"), new string('i', 9000)); }
        const string used = "system-images;android-36;google_apis;x86_64", unused = "system-images;android-35;google_apis;x86_64"; Package(used); Package(unused); MakeAvd("My_Phone", used); MakeAvd("Old", "system-images;android-30;x;x86"); shell.Programs.Add("emulator");
        var emulators = new Emulators(sdk, shell, avds); var list = emulators.List(await adb.Devices(none)); Check("emulators are read", list.Count == 2 && list[0] is { Name: "My_Phone", Title: "My Phone", Api: "android-36", Running: true, Broken: false } && list[1].Broken, string.Join(" | ", list.Select(x => x.Name + x.Api + x.Running + x.Broken)));
        emulators.Start("My_Phone", cold: true); Check("starting", shell.Asked.Last() == "start -avd My_Phone -no-snapshot-load"); Check("an emulator without its image", (await Error(() => { emulators.Start("Old"); return Task.CompletedTask; })).Contains("android-30") && (await Error(() => { emulators.Start("None"); return Task.CompletedTask; })).Length > 5);
        await emulators.Stop("emulator-5554", none); Check("stopping", shell.Asked.Last() == "adb -s emulator-5554 emu kill" && (await Error(() => emulators.Stop("R58", none))).Length > 5);
        Write(Path.Combine(sdk, "cmdline-tools", "latest", "bin", Os.Script("avdmanager"))); shell.Then = x => { if (x.Contains("create avd")) MakeAvd("New", used); }; await emulators.Create("New", used, "pixel_9", null, none); Check("creating", shell.Asked.Last() == "avdmanager --silent create avd -n New -k " + used + " -d pixel_9" && emulators.List().Any(x => x.Name == "New")); shell.Then = _ => { };
        Check("creating never writes over another one", (await Error(() => emulators.Create("New", used, "pixel_9", null, none))).Contains("New") && (await Error(() => emulators.Create("../x", used, "pixel_9", null, none))).Length > 5 && (await Error(() => emulators.Create("Ok", "system-images;android-1;x;y", "pixel_9", null, none))).Length > 5);
        Check("a running emulator is not deleted", (await Error(async () => emulators.Delete("My_Phone", await adb.Devices(none)))).Length > 5 && Directory.Exists(Path.Combine(avds, "My_Phone.avd"))); Check("the size before deleting", emulators.Weigh("New").Bytes > 5000); emulators.Delete("New", new List<Device>()); Check("deleting", !Directory.Exists(Path.Combine(avds, "New.avd")) && !File.Exists(Path.Combine(avds, "New.ini")) && emulators.List().Count == 2);
        var precious = Path.Combine(work, "precious"); Write(Path.Combine(precious, "photo.jpg")); Write(Path.Combine(avds, "Evil.ini"), "path=" + precious + "\n"); Check("a file that points to another folder deletes nothing", (await Error(() => { emulators.Delete("Evil", new List<Device>()); return Task.CompletedTask; })).Length > 5 && File.Exists(Path.Combine(precious, "photo.jpg"))); File.Delete(Path.Combine(avds, "Evil.ini"));

        // Flutter versions
        var cache = Path.Combine(work, "fvm"); var profiles = new Profiles(Path.Combine(work, "profiles")); var git = new Pretend(); git.Programs.Add("git"); var manager = new VersionManager(git, cache, profiles);
        void MakeFlutter(string root, string version) { Write(Path.Combine(root, "bin", Os.Script("flutter"))); Write(Path.Combine(root, "bin", "cache", "flutter.version.json"), "{\"flutterVersion\": \"" + version + "\", \"dartSdkVersion\": \"3.9.0\"}"); Write(Path.Combine(root, "big"), new string('f', 7000)); }
        git.Then = x => { if (x.Contains("clone")) MakeFlutter(Path.Combine(cache, "versions", ".partial-3.35.0"), "3.35.0"); }; var installed = await manager.Install("3.35.0", _ => { }, none);
        Check("installing a version", installed is { Name: "3.35.0", Managed: true } && git.Asked[0].Contains("--branch 3.35.0 https://github.com/flutter/flutter.git") && git.Asked[1] == "flutter --version", string.Join(" | ", git.Asked)); Check("not twice, and no strange names", (await Error(() => manager.Install("3.35.0", _ => { }, none))).Length > 5 && (await Error(() => manager.Install("--upload-pack=x", _ => { }, none))).Length > 5);
        git.Then = _ => { }; git.Answers["clone"] = (128, "fatal"); Check("a failed download leaves nothing", (await Error(() => manager.Install("9.9.9", _ => { }, none))).Contains("9.9.9") && Directory.GetDirectories(manager.Folder).Length == 1, string.Join(", ", Directory.GetDirectories(manager.Folder)));
        MakeFlutter(Path.Combine(work, "usual"), "3.50.4"); var all = manager.List(new[] { Path.Combine(work, "usual", "bin", Os.Script("flutter")) }); Check("the usual one comes first", all.Count == 2 && all[0] is { Default: true, Managed: false, Name: "3.50.4" } && !all[1].Default);
        var app = Path.Combine(work, "my_app"); Write(Path.Combine(app, "pubspec.yaml"), "name: my_app\n"); profiles.Save(new Profile { Project = app, Flutter = all[1].Root }); Check("a version that a project uses stays", (await Error(() => { manager.Remove("3.35.0"); return Task.CompletedTask; })).Contains("my_app") && (await Error(() => { manager.Remove("3.50.4"); return Task.CompletedTask; })).Length > 5);
        var fixer = new ProjectFixer(Path.Combine(work, "backups")); var pin = manager.Pin(app, "3.35.0"); Check("the change is shown first", !File.Exists(Path.Combine(app, ".fvmrc")) && pin.Files.Single().Diff().Any(l => l.Contains("3.35.0"))); fixer.Apply(pin); Check("a pinned project", File.ReadAllText(Path.Combine(app, ".fvmrc")).Contains("\"flutter\": \"3.35.0\"") && manager.Pin(app, "3.35.0").Files.Count == 0);
        File.WriteAllText(Path.Combine(app, ".fvmrc"), "{\n  \"flavors\": {\"dev\": \"3.1.0\"},\n  \"flutter\": \"3.35.0\"\n}\n"); fixer.Apply(manager.Pin(app, "3.50.4")); Check("other settings of FVM stay", File.ReadAllText(Path.Combine(app, ".fvmrc")) == "{\n  \"flavors\": {\"dev\": \"3.1.0\"},\n  \"flutter\": \"3.50.4\"\n}\n"); fixer.Undo(app); Check("undo of a change", File.ReadAllText(Path.Combine(app, ".fvmrc")).Contains("\"flutter\": \"3.35.0\"")); fixer.Undo(app, true); Check("undo of a new file", !File.Exists(Path.Combine(app, ".fvmrc")));

        // Disk space
        void Fill(string folder, int size = 3000) => Write(Path.Combine(folder, "data.bin"), new string('b', size)); var gradle = Path.Combine(home, ".gradle");
        Fill(Path.Combine(gradle, "wrapper", "dists", "gradle-8.14-all")); Fill(Path.Combine(gradle, "wrapper", "dists", "gradle-9.1.0-bin")); Fill(Path.Combine(gradle, "caches", "9.1.0")); Fill(Path.Combine(gradle, "caches", "modules-2"), 20000); Fill(Path.Combine(app, "build")); Write(Os.Join(app, "android/gradle/wrapper/gradle-wrapper.properties"), "distributionUrl=https\\://services.gradle.org/distributions/gradle-8.14-all.zip\n"); Write(Path.Combine(gradle, "gradle.properties"), "mine=1");
        var storage = new Storage(sdk, emulators, manager, () => new[] { app }, home); var space = await storage.Scan(null, none); StorageItem Item(string id) => space.FirstOrDefault(i => i.Id == id);
        Check("the biggest comes first", space[0].Id == "gradle-modules" && space[0].Bytes == 20000, string.Join(", ", space.Select(i => i.Id + " " + i.Bytes))); Check("what is in use is not offered", !Item("gradle-dist:gradle-8.14-all").CanDelete && Item("gradle-dist:gradle-9.1.0-bin").CanDelete && !Item("image:" + used).CanDelete && Item("image:" + unused).CanDelete && !Item("flutter:3.35.0").CanDelete && Item("build:" + app).CanDelete);
        Check("looking changes nothing", (await storage.Scan(null, none)).Sum(i => i.Bytes) == space.Sum(i => i.Bytes)); Check("what is inside", Storage.Inside(Item("gradle-modules")).Single() is { Name: "data.bin", Bytes: 20000 });
        // A link in a cache to the folder of the user
        var linked = false; try { Directory.CreateSymbolicLink(Path.Combine(gradle, "caches", "9.1.0", "link"), precious); linked = true; } catch (IOException) { } catch (UnauthorizedAccessException) { } File.SetAttributes(Path.Combine(gradle, "caches", "9.1.0", "data.bin"), FileAttributes.ReadOnly);
        var chosen = new[] { Item("gradle-cache:9.1.0"), Item("image:" + unused), Item("image:" + used), Item("gradle-dist:gradle-9.1.0-bin") }; Write(Os.Join(app, "android/gradle/wrapper/gradle-wrapper.properties"), "distributionUrl=https\\://services.gradle.org/distributions/gradle-9.1.0-bin.zip\n"); var (freed, problems) = await storage.Clean(chosen, null, none);
        Check("only what was chosen and is still free goes", !Directory.Exists(Path.Combine(gradle, "caches", "9.1.0")) && !Directory.Exists(Os.Join(sdk, unused.Replace(';', '/'))) && Directory.Exists(Os.Join(sdk, used.Replace(';', '/'))) && Directory.Exists(Path.Combine(gradle, "wrapper", "dists", "gradle-9.1.0-bin")) && Directory.Exists(Path.Combine(gradle, "caches", "modules-2")) && File.Exists(Path.Combine(gradle, "gradle.properties")) && problems.Count == 2 && freed > 9000, freed + " " + string.Join(" | ", problems)); Check("a link is removed and not followed" + (linked ? "" : " (no links on this computer)"), File.Exists(Path.Combine(precious, "photo.jpg")));

        // The other systems
        var mac = new Pretend(); foreach (var p in new[] { "xcode-select", "xcodebuild", "xcrun", "pod", "git" }) mac.Programs.Add(p); mac.Answers["xcode-select -p"] = (0, "/Applications/Xcode.app/Contents/Developer"); mac.Answers["xcodebuild -version"] = (0, "Xcode 26.1\nBuild version 17B55"); mac.Answers["simctl"] = (0, "{\"devices\":{\"com.apple.CoreSimulator.SimRuntime.iOS-26-1\":[{\"name\":\"iPhone 17\"}],\"com.apple.CoreSimulator.SimRuntime.tvOS-26\":[{}]}}"); mac.Answers["pod --version"] = (0, "1.16.2"); mac.Answers["git"] = (0, "git version 2.50.1 (Apple Git-155)");
        var tools = await new Toolchains(mac, "macosx").Run(none); Check("a Mac that is ready", tools.All(t => t.Ok) && tools.Single(t => t.Name == "Xcode").Found.StartsWith("26.1") && tools.Single(t => t.Name == "iOS Simulator").Found == "1", string.Join(" | ", tools.Select(t => t.Name + t.Ok + t.Found)));
        mac.Answers["xcode-select -p"] = (0, "/Library/Developer/CommandLineTools"); mac.Answers["xcodebuild -version"] = (1, "xcode-select: error"); mac.Answers["pod --version"] = (0, "1.11.0"); tools = await new Toolchains(mac, "macosx").Run(none); Check("a Mac with small tools only", !tools.Single(t => t.Name == "Xcode").Ok && tools.Single(t => t.Name == "Xcode").Fix.Contains("xcode-select -s") && tools.Single(t => t.Name == "CocoaPods").Fix.Contains("upgrade"));
        var linux = new Pretend(); foreach (var p in new[] { "clang++", "cmake", "ninja", "pkg-config", "git" }) linux.Programs.Add(p); linux.Answers["--version"] = (0, "tool version 3.28.3"); linux.Answers["gtk+-3.0"] = (1, ""); linux.Answers["liblzma"] = (0, "5.4.5"); tools = await new Toolchains(linux, "linux").Run(none); Check("Linux without GTK", tools.Where(t => !t.Ok && !t.Optional).Select(t => t.Name).SequenceEqual(new[] { "GTK 3" }) && tools.Single(t => t.Name == "GTK 3").Fix.Contains("libgtk-3-dev"), string.Join(" | ", tools.Select(t => t.Name + t.Ok)));
        var windows = new Pretend(); foreach (var p in new[] { "vswhere", "reg", "git" }) windows.Programs.Add(p); windows.Answers["-utf8"] = (0, "[{\"displayName\":\"Visual Studio Build Tools\",\"installationVersion\":\"17.14\"}]"); windows.Answers["-requires"] = (0, "[]"); windows.Answers["reg query"] = (0, "    AllowDevelopmentWithoutDevLicense    REG_DWORD    0x1"); tools = await new Toolchains(windows, "windows").Run(none); Check("Visual Studio without C++", !tools.Single(t => t.Name == "Visual Studio").Ok && tools.Single(t => t.Name == "Visual Studio").Fix.Contains("C++") && tools.Single(t => t.Name == "Developer Mode").Ok);

        // Another computer
        var here = new EnvironmentFile { Flutter = "3.50.4", Packages = { "platform-tools", used }, Jdks = { 21 }, Platforms = { ["web"] = true }, Emulators = { new SavedAvd { Name = "A", Image = used } } }; var file = Path.Combine(work, "env.json"); here.Save(file); var text = File.ReadAllText(file); Check("the file has no folders and no names of this user", !text.Contains(work) && !text.Contains(Environment.UserName) && !text.Contains("Nothing"));
        Check("the same computer misses nothing", EnvironmentFile.Load(file).Missing(here).Nothing); var other = new EnvironmentFile { Platforms = { ["web"] = false }, Packages = { "platform-tools" } }; var missing = EnvironmentFile.Load(file).Missing(other); Check("another one misses the rest", missing.Flutter == "3.50.4" && missing.Jdks.Single() == 21 && missing.Platforms["web"] && missing.Packages.Count == (Os.Arm ? 0 : 1) && missing.Emulators.Count == (Os.Arm ? 0 : 1));
        File.WriteAllText(file, "{\"Version\":1,\"Packages\":[\"x\\\" & del\"]}"); Check("a wrong file is refused", (await Error(() => { EnvironmentFile.Load(file); return Task.CompletedTask; })).Length > 5); File.WriteAllText(file, "{oops"); Check("a broken file is explained", (await Error(() => { EnvironmentFile.Load(file); return Task.CompletedTask; })).Length > 5);

        Check("values cannot leave their quotes", (await Error(() => new Shell().Run("adb", new[] { "a\" & calc" }, none))).Length > 5);
        Console.WriteLine("\n" + passed + " passed, " + failed + " failed"); return failed;
    }
}
