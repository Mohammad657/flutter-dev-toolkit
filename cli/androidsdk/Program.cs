using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SdkManager;

/// <summary>Android SDK Manager for the terminal. It uses the same engine as the window.</summary>
static class Program
{
    const string Help = """
        Usage: androidsdk <command> [options]

          status                    the SDK, the installed packages, Flutter and its needs, and the JDKs
          list [text]               packages in the official repository. --installed or --updates shows fewer
          install <package>...      for example: androidsdk install "platforms;android-36" platform-tools
          update                    installs every available update
          uninstall <package>...
          licenses                  the licenses and whether you accepted them
          accept <license>          shows the text, asks, and saves your answer. --yes: no question
          jdk <17|21|25>            downloads Temurin into the folder of this tool

        Options: --sdk <folder>   --previews
        FDT_LANG=ar or en chooses the language of the messages. Exit codes: 0 done, 1 failed, 2 wrong usage, 3 a license is needed.
        """;

    class UsageException : Exception { public UsageException(string message) : base(message) { } }

    static bool previews, installed, updates, yes;
    static string folder;
    static Settings settings;
    static Sdk sdk;
    static CancellationToken ct;

    static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        var stop = new CancellationTokenSource();
        ct = stop.Token;
        Console.CancelKeyPress += (s, e) => { if (stop.IsCancellationRequested) return; e.Cancel = true; stop.Cancel(); };
        try
        {
            var rest = Options(args);
            if (rest.Count == 0 || rest[0] == "help") { Console.WriteLine(Help); return rest.Count == 0 ? 2 : 0; }
            settings = Settings.Load();
            var linked = Flutter.Setting("android-sdk");
            sdk = new Sdk(folder ?? (settings.SdkPath.Length > 0 ? settings.SdkPath : Sdk.Detect(linked).FirstOrDefault() ?? Sdk.DefaultPath));
            var names = rest.Skip(1).ToList();
            switch (rest[0])
            {
                case "status": Expect(names, 0, 0); Status(linked); return 0;
                case "list": Expect(names, 0, 1); return await List(names.FirstOrDefault() ?? "");
                case "install": Expect(names, 1, int.MaxValue); return await Install(names);
                case "update": Expect(names, 0, 0); return await Install(null);
                case "uninstall": Expect(names, 1, int.MaxValue); Uninstall(names); return 0;
                case "licenses": Expect(names, 0, 0); return await Licenses();
                case "accept": Expect(names, 1, 1); return await Accept(names[0]);
                case "jdk": Expect(names, 1, 1); return await Jdk(names[0]);
                default: throw new UsageException("Unknown command: " + rest[0]);
            }
        }
        catch (UsageException e) { Console.Error.WriteLine(e.Message + "\nRun \"androidsdk help\"."); return 2; }
        catch (OperationCanceledException) { Console.Error.WriteLine("Canceled."); return 1; }
        catch (LicenseRequiredException e) { Console.Error.WriteLine(e.Message); return 3; }
        catch (Exception e) when (e is UserException || e is IOException || e is UnauthorizedAccessException || e is HttpRequestException || e is ArgumentException) { Console.Error.WriteLine(e.Message); return 1; }
    }

    static List<string> Options(string[] args)
    {
        var rest = new List<string>();
        for (var i = 0; i < args.Length; i++)
            switch (args[i])
            {
                case "--sdk": if (++i == args.Length || args[i].Trim().Length == 0) throw new UsageException("--sdk needs a folder."); folder = args[i]; break;
                case "--previews": previews = true; break;
                case "--installed": installed = true; break;
                case "--updates": updates = true; break;
                case "--yes": yes = true; break;
                case "-h": case "--help": rest.Insert(0, "help"); break;
                default: if (args[i].StartsWith('-')) throw new UsageException("Unknown option: " + args[i]); rest.Add(args[i]); break;
            }
        return rest;
    }

    static void Expect(List<string> names, int least, int most)
    {
        if (names.Count < least) throw new UsageException("A name is missing.");
        if (names.Count > most) throw new UsageException("Too many names: " + string.Join(" ", names.Skip(most)));
    }

    static async Task<Catalog> Load()
    {
        var c = await new Repository(Path.Combine(Settings.Folder, "cache")).Load(ct);
        foreach (var w in c.Warnings) Console.Error.WriteLine("! " + w);
        if (c.FromCache != null) Console.Error.WriteLine("! No connection. This is the copy of " + c.FromCache.Value.ToString("yyyy-MM-dd HH:mm") + ".");
        return c;
    }

    static void Status(string linked)
    {
        var exists = Directory.Exists(sdk.Root);
        Console.WriteLine("Android SDK   " + sdk.Root + (exists ? "" : "   (not there yet)"));
        var problem = Sdk.PathProblem(sdk.Root);
        if (problem != null) Console.WriteLine("  ! " + problem);
        var local = sdk.Scan();
        foreach (var p in local.OrderBy(p => p.Path, StringComparer.Ordinal)) Console.WriteLine("  " + p.Path.PadRight(44) + " " + p.Revision);

        var bat = settings.FlutterPath.Length > 0 && File.Exists(settings.FlutterPath) ? settings.FlutterPath : Flutter.Find();
        if (bat == null) Console.WriteLine("Flutter       not found");
        else
        {
            var f = new Flutter(bat); var needs = f.Needs();
            Console.WriteLine("Flutter       " + f.Version + "   " + f.Root);
            if (linked != null) Console.WriteLine("  uses the SDK  " + linked);
            if (needs != null)
            {
                Need(local, "platforms;android-" + needs.CompileSdk);
                if (needs.Ndk != null) Need(local, "ndk;" + needs.Ndk);
            }
        }
        var jdks = Jdks().Detect(settings.ExtraJdks.Append(Flutter.Setting("jdk-dir")));
        if (jdks.Count == 0) Console.WriteLine("JDK           not found");
        foreach (var j in jdks) Console.WriteLine("JDK " + (j.Major + "").PadRight(10) + j.Version + "   " + j.Path);
    }

    static void Need(List<LocalPackage> local, string path) { Console.WriteLine("  needs         " + path.PadRight(28) + (local.Any(p => p.Path == path) ? " installed" : " missing")); }

    static JdkManager Jdks() { return new JdkManager(settings.JdkRoot.Length > 0 ? settings.JdkRoot : Path.Combine(Settings.Folder, "jdk")); }

    static async Task<int> List(string text)
    {
        var items = (await Load()).Join(sdk.Scan(), previews).Where(i => (i.Path + " " + i.Name).Contains(text, StringComparison.OrdinalIgnoreCase));
        if (installed) items = items.Where(i => i.Local != null);
        if (updates) items = items.Where(i => i.State == PackageState.Update);
        var count = 0;
        foreach (var i in items)
        {
            count++;
            var version = i.State == PackageState.Update ? i.Local.Revision + " -> " + i.Remote.Revision : i.VersionText;
            Console.WriteLine((i.State == PackageState.Installed ? "* " : i.State == PackageState.Update ? "^ " : "  ") + i.Path.PadRight(52) + " " + version.PadRight(18) + " " + i.SizeText.PadLeft(9) + "  " + i.Name);
        }
        Console.WriteLine(count + " packages   * installed   ^ update available");
        return 0;
    }

    static async Task<int> Install(List<string> names)
    {
        var catalog = await Load();
        var local = sdk.Scan();
        var wanted = names == null
            ? catalog.Join(local, previews).Where(i => i.State == PackageState.Update).Select(i => i.Remote).ToList()
            : names.Select(n => catalog.Find(n, previews) ?? throw new UserException("There is no package with this name: " + n + (catalog.Find(n, true) != null ? "   (it is a preview, add --previews)" : ""))).ToList();
        var plan = sdk.Plan(wanted, catalog);
        if (plan.Count == 0) { Console.WriteLine("Everything is up to date."); return 0; }
        Console.WriteLine("Folder: " + sdk.Root);
        foreach (var p in plan) Console.WriteLine("  " + p.Path.PadRight(52) + " " + (p.Revision + "").PadRight(12) + " " + Format.Size(p.Size).PadLeft(9));
        foreach (var id in sdk.MissingLicenses(plan, catalog)) if (!Ask(catalog, id)) return 3;
        foreach (var p in plan) await Run(p.Path, job => sdk.Install(p, catalog, job, ct));
        return 0;
    }

    static void Uninstall(List<string> names)
    {
        var local = sdk.Scan();
        // Check every name first, so that a typing error removes nothing.
        var found = names.Select(n => local.FirstOrDefault(p => p.Path == n) ?? throw new UserException("Not installed: " + n)).ToList();
        foreach (var p in found) { ct.ThrowIfCancellationRequested(); sdk.Uninstall(p); Console.WriteLine("Removed " + p.Path); }
    }

    // ---- Licenses ----

    static async Task<int> Licenses()
    {
        foreach (var l in (await Load()).Licenses) Console.WriteLine((sdk.IsAccepted(l.Key, l.Value) ? "accepted      " : "not accepted  ") + l.Key);
        return 0;
    }

    static async Task<int> Accept(string id)
    {
        var catalog = await Load();
        if (!catalog.Licenses.ContainsKey(id)) throw new UserException("There is no license with this name: " + id);
        if (sdk.IsAccepted(id, catalog.Licenses[id])) { Console.WriteLine("Already accepted: " + id); return 0; }
        if (!yes) return Ask(catalog, id) ? 0 : 3;
        Console.WriteLine(catalog.Licenses[id]);
        sdk.Accept(id, catalog.Licenses[id]);
        Console.WriteLine("\nAccepted: " + id);
        return 0;
    }

    /// <summary>Only a person in front of a terminal can answer. A script has to name each license with "accept --yes".</summary>
    static bool Ask(Catalog catalog, string id)
    {
        string text;
        if (!catalog.Licenses.TryGetValue(id, out text)) throw new UserException("The repository has no text for the license " + id + ".");
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            Console.Error.WriteLine("The license " + id + " is not accepted yet. Read and accept it with: androidsdk accept " + id);
            return false;
        }
        Console.WriteLine("\n---- " + id + " ----\n" + text + "\n----");
        Console.Write("Do you accept this license? Type \"yes\" to accept: ");
        if ((Console.ReadLine() ?? "").Trim().ToLowerInvariant() != "yes") { Console.WriteLine("Not accepted. Nothing was installed."); return false; }
        sdk.Accept(id, text);
        return true;
    }

    // ---- JDK and progress ----

    static async Task<int> Jdk(string version)
    {
        int major;
        if (!int.TryParse(version, out major) || !JdkManager.Wanted.Contains(major)) throw new UsageException("Choose one of these versions: " + string.Join(", ", JdkManager.Wanted));
        var m = Jdks();
        var release = (await m.Releases(ct)).FirstOrDefault(r => r.Major == major) ?? throw new UserException("Adoptium has no JDK " + major + " for this system.");
        if (m.IsCurrent(release)) { Console.WriteLine("Already there: " + m.FolderFor(major)); return 0; }
        JdkInfo info = null;
        await Run("JDK " + release.Version, async job => info = await m.Install(release, job, ct));
        Console.WriteLine("JDK " + info.Version + "   " + info.Path + "\nFlutter does not use it yet. To choose it: flutter config --jdk-dir \"" + info.Path + "\"");
        return 0;
    }

    static async Task Run(string title, Func<Job, Task> work)
    {
        var job = new Job(title);
        var live = !Console.IsOutputRedirected;
        var gate = new object(); var state = JobState.Waiting; var length = 0;
        job.PropertyChanged += (s, e) =>
        {
            lock (gate)
            {
                if (!live) { if (job.State != state) { state = job.State; Console.WriteLine(title + ": " + state.ToString().ToLowerInvariant()); } return; }
                var line = title + "   " + job.StateText + "   " + job.Detail;
                Console.Write("\r" + line.PadRight(length));
                length = line.Length;
            }
        };
        try { await work(job); job.State = JobState.Done; }
        finally { if (live) Console.WriteLine(); }
    }
}
