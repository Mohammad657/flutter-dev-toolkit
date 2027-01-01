using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using FlutterEnvironment;
using ProjectDoctor;
using SdkManager;

/// <summary>Flutter Environment Manager for the terminal.</summary>
static class Program
{
    const string Help = """
        flutterenv - the Flutter versions, devices and disk space of this computer

          flutterenv versions [--available]          the Flutter versions here, or the official ones
          flutterenv install <version>               downloads one beside the others, for example 3.35.0
          flutterenv use <version> --project <folder> [--yes]
                                                     shows the change of .fvmrc, and writes it with --yes
          flutterenv remove <version> [--yes]        deletes one from the folder of FVM

          flutterenv devices                         phones and emulators that adb sees
          flutterenv nearby                          phones in this network that wait for a connection
          flutterenv pair <address:port>             asks for the code that the phone shows (Android 11 and later)
          flutterenv connect <address:port>    flutterenv disconnect <device>
          flutterenv unplug <device>                 goes on without the cable
          flutterenv logs [--device <device>] [--app <package>] [--level <V|D|I|W|E|F>] [--find <text>]

          flutterenv emulators
          flutterenv start <name> [--cold] [--test]     flutterenv stop <name>
                                                     --test: without a window, and nothing in it is kept
          flutterenv create <name> --image <package> [--model <model>]
          flutterenv delete <name> [--yes]           with its apps and data

          flutterenv check                           what apps for this system need: Xcode, Visual Studio, GTK and others
          flutterenv space [--project <folder>]...   what can be deleted, with its size. Deletes nothing
          flutterenv clean <id>... [--project <folder>]... [--yes]
                                                     shows the folders, and deletes them with --yes

          flutterenv export <file>                   versions, packages and emulators, without folders and names of projects
          flutterenv import <file>                   what is missing here, with the commands for it. Installs nothing

        Options: --sdk <folder>
        FDT_LANG=ar or en chooses the language of the messages. Exit codes: 0 done, 1 failed, 2 wrong usage, 3 something is missing.
        """;

    class Usage : Exception { public Usage(string m) : base(m) { } }
    static readonly Dictionary<string, List<string>> options = new(); static CancellationToken ct;
    static string Option(string name) => options.GetValueOrDefault(name)?.LastOrDefault(); static bool Yes => options.ContainsKey("--yes");

    static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false); using var stop = new CancellationTokenSource(); ct = stop.Token;
        Console.CancelKeyPress += (s, e) => { if (stop.IsCancellationRequested) return; e.Cancel = true; stop.Cancel(); };
        if (args.Length == 0 || args[0] is "help" or "--help" or "-h") { Console.WriteLine(Help); return args.Length == 0 ? 2 : 0; }
        try
        {
            var rest = new List<string>();
            for (var i = 1; i < args.Length; i++)
            {
                if (!args[i].StartsWith("--")) { rest.Add(args[i]); continue; }
                var name = args[i]; var flag = name is "--yes" or "--available" or "--cold" or "--test"; if (!flag && ++i == args.Length) throw new Usage(name + " needs a value.");
                if (!options.TryGetValue(name, out var list)) options[name] = list = new(); if (!flag) list.Add(args[i]);
            }
            void Expect(int least, int most, params string[] known) { if (rest.Count < least) throw new Usage("A name is missing."); if (rest.Count > most) throw new Usage("Too many names: " + string.Join(" ", rest.Skip(most))); if (options.Keys.FirstOrDefault(k => k != "--sdk" && !known.Contains(k)) is { } wrong) throw new Usage("Unknown option: " + wrong); }
            string Need(string name) => Option(name) ?? throw new Usage(name + " is missing.");

            var settings = Settings.Load(); var sdk = Option("--sdk") ?? (settings.SdkPath.Length > 0 ? settings.SdkPath : Sdk.Detect(Flutter.Setting("android-sdk")).FirstOrDefault() ?? Sdk.DefaultPath);
            var versions = new VersionManager(); var adb = new Adb(sdk); var emulators = new Emulators(sdk);
            async Task<List<Device>> Devices() { try { return adb.Installed ? await adb.Devices(ct) : new(); } catch (UserException e) { Console.Error.WriteLine("! " + e.Message); return new(); } }
            switch (args[0])
            {
                case "versions":
                    Expect(0, 0, "--available");
                    if (options.ContainsKey("--available")) { var all = await Machine.LoadReleases(false, ct); if (all.Count == 0) throw new UserException(Lang.T("تعذّر جلب قائمة إصدارات Flutter.")); foreach (var r in all.Where(r => r.Channel == "stable").Take(25)) Console.WriteLine(r.Version.PadRight(14) + "Dart " + r.Dart); return 0; }
                    foreach (var v in versions.List()) Console.WriteLine((v.Default ? "* " : "  ") + v.Name.PadRight(14) + v.Source.PadRight(6) + v.Root + (v.Projects.Count > 0 ? "   <- " + string.Join(", ", v.Projects.Select(Path.GetFileName)) : "")); return 0;
                case "install": Expect(1, 1); { var v = await versions.Install(rest[0], Console.Error.WriteLine, ct); Console.WriteLine(v.Name + "   " + v.Root); return 0; }
                case "use":
                {
                    Expect(1, 1, "--project", "--yes"); var plan = versions.Pin(Need("--project"), rest[0]); if (plan.Files.Count == 0) { Console.WriteLine(Lang.T("المشروع يستخدم هذا الإصدار.")); return 0; }
                    foreach (var f in plan.Files) { Console.WriteLine(f.Name); foreach (var l in f.Diff()) Console.WriteLine("  " + l); } if (versions.List().All(v => v.Name != rest[0])) Console.WriteLine("! " + Lang.T("هذا الإصدار غير مثبت هنا: ") + rest[0]);
                    if (!Yes) { Console.WriteLine(Lang.T("لم يتغير شيء. أضف --yes للكتابة.")); return 0; }
                    new ProjectFixer().Apply(plan); Console.WriteLine(Lang.T("كُتب. للتراجع: ") + "projectdoctor undo"); return 0;
                }
                case "remove":
                {
                    Expect(1, 1, "--yes"); var v = versions.List().FirstOrDefault(x => x.Managed && x.Name == rest[0]) ?? throw new UserException(Lang.T("هذا الإصدار ليس في مجلد FVM، ولن أحذفه: ") + rest[0]);
                    Console.WriteLine(Format.Size(Disk.Size(v.Root, ct).Bytes) + "   " + v.Root); if (!Yes) { Console.WriteLine(Lang.T("لم يُحذف شيء. أضف --yes للحذف.")); return 0; } versions.Remove(rest[0]); Console.WriteLine(Lang.T("حُذف.")); return 0;
                }
                case "devices": { Expect(0, 0); var all = await adb.Devices(ct); foreach (var d in all) { Console.WriteLine(d); if (d.Hint.Length > 0) Console.WriteLine("  ! " + d.Hint); } if (all.Count == 0) Console.Error.WriteLine(Lang.T("لا يوجد جهاز متصل.")); return 0; }
                case "nearby": { Expect(0, 0); var all = await adb.Nearby(ct); foreach (var n in all) Console.WriteLine(n.Address.PadRight(24) + n.Name + (n.Pairing ? "   pair" : "")); if (all.Count == 0) Console.Error.WriteLine(Lang.T("لا يوجد هاتف ينتظر الاتصال في هذه الشبكة. افتح Wireless debugging على الهاتف.")); return 0; }
                case "pair": Expect(1, 1); Console.Error.Write(Lang.T("رمز الاقتران: ")); await adb.Pair(rest[0], Console.ReadLine() ?? "", ct); Console.WriteLine(Lang.T("تم الاقتران. استخدم الآن connect مع العنوان الذي يظهر في صفحة Wireless debugging.")); return 0;
                case "connect": Expect(1, 1); await adb.Connect(rest[0], ct); Console.WriteLine(Lang.T("متصل.")); return 0;
                case "disconnect": Expect(1, 1); await adb.Disconnect(rest[0], ct); return 0;
                case "unplug": Expect(1, 1); Console.WriteLine(await adb.Unplug(rest[0], ct)); return 0;
                case "logs":
                {
                    Expect(0, 0, "--device", "--app", "--level", "--find"); var level = (Option("--level") ?? "V").ToUpperInvariant(); if (level.Length != 1 || !LogFilter.Levels.Contains(level)) throw new Usage("--level must be one of V D I W E F.");
                    var serial = Option("--device") ?? (await adb.Devices(ct)).Where(d => d.Ready).ToList() switch { { Count: 1 } one => one[0].Serial, { Count: 0 } => throw new UserException(Lang.T("لا يوجد جهاز متصل.")), _ => throw new Usage("More than one device. Choose one with --device.") };
                    try { await adb.Logcat(serial, new LogFilter { Level = level, Text = Option("--find") ?? "", Package = Option("--app") ?? "" }, l => Console.WriteLine(l), ct); } catch (OperationCanceledException) { } return 0;
                }
                case "emulators": Expect(0, 0); foreach (var a in emulators.List(await Devices())) Console.WriteLine((a.Running ? "* " : "  ") + a.Name.PadRight(28) + a.Detail + (a.Broken ? "   ! " + Lang.T("صورة النظام غير مثبتة") : "")); return 0;
                case "start": Expect(1, 1, "--cold", "--test"); emulators.Start(rest[0], options.ContainsKey("--cold"), false, options.ContainsKey("--test")); Console.Error.WriteLine(Lang.T("بدأ المحاكي. قد يحتاج دقيقة.")); Console.WriteLine(await emulators.Wait(rest[0], adb, ct)); return 0;
                case "stop": { Expect(1, 1); var d = (await adb.Devices(ct)).FirstOrDefault(x => x.Avd == rest[0] || x.Serial == rest[0]) ?? throw new UserException(Lang.T("هذا المحاكي لا يعمل: ") + rest[0]); await emulators.Stop(d.Serial, ct); return 0; }
                case "create":
                {
                    Expect(1, 1, "--image", "--model"); var java = Machine.Detect(null).Jdks.Where(j => j.Major >= 17).OrderBy(j => j.Major).FirstOrDefault()?.Path;
                    if (Option("--image") == null) { foreach (var i in emulators.Images()) Console.Error.WriteLine("  " + i.Path); throw new Usage("--image is missing. The installed ones are above."); }
                    await emulators.Create(rest[0], Need("--image"), Option("--model") ?? "medium_phone", java, ct); Console.WriteLine(rest[0]); return 0;
                }
                case "delete": { Expect(1, 1, "--yes"); var w = emulators.Weigh(rest[0]); Console.WriteLine(Format.Size(w.Bytes) + "   " + w.Folder); if (!Yes) { Console.WriteLine(Lang.T("لم يُحذف شيء. أضف --yes للحذف.")); return 0; } emulators.Delete(rest[0], await Devices()); Console.WriteLine(Lang.T("حُذف.")); return 0; }
                case "check": { Expect(0, 0); var t = new Toolchains(); var list = await t.Run(ct); Console.WriteLine(t.Target); foreach (var c in list) { Console.WriteLine((c.Ok ? "  ✓ " : c.Optional ? "  ! " : "  ✗ ") + c.Name.PadRight(18) + c.Found); if (!c.Ok) Console.WriteLine("      " + c.Fix); } return list.All(c => c.Ok || c.Optional) ? 0 : 3; }
                case "space": case "clean":
                {
                    Expect(args[0] == "clean" ? 1 : 0, args[0] == "clean" ? int.MaxValue : 0, "--project", "--yes"); var projects = (options.GetValueOrDefault("--project") ?? new()).Concat(new Profiles().Load().Select(p => p.Project)).Where(Directory.Exists).ToList();
                    var storage = new Storage(sdk, emulators, versions, () => projects); var list = await storage.Scan(null, ct);
                    if (args[0] == "space") { foreach (var i in list) Console.WriteLine(Format.Size(i.Bytes).PadLeft(10) + "  " + i.Id + (i.CanDelete ? "" : "   (" + i.InUse + ")")); Console.WriteLine(Format.Size(list.Sum(i => i.Bytes)).PadLeft(10) + "  " + Lang.T("المجموع. للحذف: ") + "flutterenv clean <id>"); return 0; }
                    var chosen = rest.Distinct().Select(id => list.FirstOrDefault(i => i.Id == id) ?? throw new UserException(Lang.T("غير موجود في القائمة: ") + id)).ToList();
                    foreach (var i in chosen) { Console.WriteLine(Format.Size(i.Bytes) + "   " + i.Files + Lang.T(" ملف") + "   " + i.Folder + "\n    " + (i.CanDelete ? i.After : i.InUse)); foreach (var x in Storage.Inside(i, ct).Take(5)) Console.WriteLine("      " + Format.Size(x.Bytes).PadLeft(10) + "  " + x.Name); }
                    if (!Yes) { Console.WriteLine(Lang.T("لم يُحذف شيء. أضف --yes للحذف.")); return 0; }
                    var (freed, problems) = await storage.Clean(chosen, null, ct); Console.WriteLine(Lang.T("حُذف: ") + Format.Size(freed)); foreach (var p in problems) Console.Error.WriteLine("! " + p); return problems.Count == 0 ? 0 : 1;
                }
                case "export": Expect(1, 1); if (File.Exists(rest[0])) throw new UserException(Lang.T("الملف موجود، ولن أكتب فوقه: ") + rest[0]); EnvironmentFile.Read(sdk, versions, emulators, Machine.Detect(null).Jdks).Save(rest[0]); Console.WriteLine(Path.GetFullPath(rest[0])); return 0;
                case "import":
                {
                    Expect(1, 1); var file = EnvironmentFile.Load(rest[0]); var m = file.Missing(EnvironmentFile.Read(sdk, versions, emulators, Machine.Detect(null).Jdks)); if (m.Nothing) { Console.WriteLine(Lang.T("هذا الجهاز فيه كل ما في الملف.")); return 0; }
                    foreach (var v in m.FlutterVersions.Concat(m.Flutter.Length > 0 ? new[] { m.Flutter } : Array.Empty<string>()).Distinct()) Console.WriteLine("flutterenv install " + v); foreach (var j in m.Jdks) Console.WriteLine("androidsdk jdk " + j);
                    foreach (var p in m.Packages) Console.WriteLine("androidsdk install \"" + p + "\""); foreach (var p in m.Platforms) Console.WriteLine("flutter config --" + (p.Value ? "" : "no-") + Flutter.Platforms().First(x => x.Id == p.Key).Setting); foreach (var a in m.Emulators) Console.WriteLine("flutterenv create " + a.Name + " --image \"" + a.Image + "\" --model \"" + a.Device + "\""); return 3;
                }
                default: throw new Usage("Unknown command: " + args[0]);
            }
        }
        catch (Usage e) { Console.Error.WriteLine(e.Message + "\nRun \"flutterenv help\"."); return 2; }
        catch (OperationCanceledException) { Console.Error.WriteLine("Canceled."); return 1; }
        catch (Exception e) when (e is UserException or IOException or UnauthorizedAccessException or ArgumentException) { Console.Error.WriteLine(e.Message); return 1; }
    }
}
