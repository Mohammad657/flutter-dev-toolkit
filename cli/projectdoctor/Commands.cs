using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FlutterEnvironment;
using ProjectDoctor;
using SdkManager;

/// <summary>The commands that can change something. Each one says what before it does it.</summary>
static class Commands
{
    class Usage : Exception { public Usage(string m) : base(m) { } }

    public static async Task<int> Run(string name, List<string> args)
    {
        try
        {
            switch (name)
            {
                case "fix": return await Fix(args);
                case "undo": return Undo(args);
                case "profile": return Choose(args);
                default: return Start(args);
            }
        }
        catch (Usage e) { Console.Error.WriteLine(e.Message + "\nRun \"projectdoctor --help\"."); return 2; }
    }

    static string Project(List<string> args)
    {
        if (args.Count == 0 || args[0].StartsWith('-')) throw new Usage("Give one project folder.");
        return ProjectInfo.Load(args[0]).Root;
    }

    static async Task<int> Fix(List<string> args)
    {
        var root = Project(args); var yes = args.Remove("--yes"); var offline = args.Remove("--offline"); var tools = args.Remove("--environment");
        if (args.Count > 1) throw new Usage("Unknown option: " + args[1]);
        if (tools) return await FixTools(root, yes, offline);
        var plan = ProjectFixer.Plan(await Check(root, offline));
        foreach (var f in plan.Files) { Console.WriteLine(f.Name); foreach (var l in f.Diff()) Console.WriteLine("  " + l); }
        if (plan.Notes.Count > 0) { Console.WriteLine((plan.Files.Count > 0 ? "\n" : "") + Lang.T("ما يبقى عليك:")); foreach (var n in plan.Notes.Distinct()) Console.WriteLine("  - " + n); }
        if (plan.Files.Count == 0) { Console.WriteLine(Lang.T("لا يوجد تغيير يمكن تطبيقه على الملفات.")); return 0; }
        if (!yes && !Agreed()) return 0;
        new ProjectFixer().Apply(plan);
        Console.WriteLine("\nDone. To go back: projectdoctor undo \"" + root + "\"\n");
        var after = await Check(root, offline);
        Program.Print(after, true);
        return after.Worst >= Status.Missing ? 3 : 0;
    }

    static bool Agreed()
    {
        if (Console.IsInputRedirected) { Console.WriteLine("\nNothing was changed. Add --yes to apply this."); return false; }
        Console.Write("\nApply these changes? Type \"yes\": ");
        if ((Console.ReadLine() ?? "").Trim().ToLowerInvariant() == "yes") return true;
        Console.WriteLine("Nothing was changed."); return false;
    }

    static async Task<int> FixTools(string root, bool yes, bool offline)
    {
        var fix = new EnvironmentFix(); var report = await Check(root, offline); var plan = await fix.Plan(report, CancellationToken.None);
        if (plan.Empty) { Console.WriteLine(Lang.T("لم أجد أدوات أخرى تحل هذا.")); return report.Worst >= Status.Missing ? 3 : 0; }
        Console.WriteLine(Lang.T("أدوات لهذا المشروع وحده:") + "\n" + string.Join("\n", plan.Steps().Select(s => "  - " + s)));
        if (plan.Rest().Length > 0) Console.WriteLine(plan.Rest());
        if (!yes && !Agreed()) return 0;
        await fix.Apply(root, plan, new VersionManager(), new Profiles(), async (major, ct) =>
        {
            var s = Settings.Load(); var m = new JdkManager(s.JdkRoot.Length > 0 ? s.JdkRoot : Path.Combine(Settings.Folder, "jdk"));
            return await m.Install((await m.Releases(ct)).FirstOrDefault(x => x.Major == major) ?? throw new UserException(Lang.T("لم يُرجع موقع Adoptium أي إصدار لهذا النظام.")), new Job("JDK " + major), ct);
        }, Console.Error.WriteLine, CancellationToken.None);
        Console.WriteLine("\nDone. The files of the project are unchanged. Start programs like this:\n  projectdoctor run \"" + root + "\" -- flutter run\nTo go back: projectdoctor profile \"" + root + "\" --clear\n");
        var after = await Check(root, offline); Program.Print(after, true); return after.Worst >= Status.Missing ? 3 : 0;
    }

    static int Undo(List<string> args)
    {
        var root = Project(args); var force = args.Remove("--force");
        if (args.Count > 1) throw new Usage("Unknown option: " + args[1]);
        var b = new ProjectFixer().Undo(root, force);
        Console.WriteLine("The files are as they were before " + b.Time.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + ":\n" + string.Join("\n", b.Files.Select(f => "  " + f.Name)));
        return 0;
    }

    static int Choose(List<string> args)
    {
        var root = Project(args); var store = new Profiles(); var p = store.Get(root); var change = false;
        for (var i = 1; i < args.Count; i++)
        {
            if (args[i] == "--clear") { p.Flutter = p.Jdk = p.AndroidSdk = ""; change = true; continue; }
            if (args[i] is not ("--flutter" or "--jdk" or "--sdk")) throw new Usage("Unknown option: " + args[i]);
            var name = args[i]; if (++i == args.Count) throw new Usage(name + " needs a folder.");
            if (name == "--flutter") p.Flutter = args[i]; else if (name == "--jdk") p.Jdk = args[i]; else p.AndroidSdk = args[i];
            change = true;
        }
        if (change) store.Save(p);
        string Show(string s) { return s.Length > 0 ? s : "(the normal one of this computer)"; }
        Console.WriteLine(root + "\n  Flutter      " + Show(p.Flutter) + "\n  JDK          " + Show(p.Jdk) + "\n  Android SDK  " + Show(p.AndroidSdk));
        if (!p.Empty) Console.WriteLine("\nOnly programs that you start like this use it: projectdoctor run \"" + root + "\" -- flutter run\nJAVA_HOME, the PATH and the settings of Flutter are not changed.");
        return 0;
    }

    static int Start(List<string> args)
    {
        var root = Project(args);
        if (args.Count < 3 || args[1] != "--") throw new Usage("Write the program after two dashes: projectdoctor run <project folder> -- flutter build apk");
        ConsoleCancelEventHandler wait = (s, e) => e.Cancel = true; // the program gets Ctrl+C itself
        Console.CancelKeyPress += wait;
        try { var store = new Profiles(); return store.Run(store.Get(root), args[2], args.Skip(3)); }
        finally { Console.CancelKeyPress -= wait; }
    }

    public static async Task<Report> Check(string root, bool offline)
    {
        var project = ProjectInfo.Load(root); var machine = Machine.Detect(project);
        Profiles.Apply(new Profiles().Get(root), machine);
        machine.Releases = await Machine.LoadReleases(offline, CancellationToken.None);
        return Doctor.Check(project, machine);
    }
}
