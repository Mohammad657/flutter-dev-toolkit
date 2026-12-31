using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ProjectDoctor;
using SdkManager;

/// <summary>Project Doctor for the terminal.</summary>
static class Program
{
    const string Help = """
        Usage: projectdoctor <project folder> [options]

        Compares the versions that a Flutter project needs with this computer. It reads files only and changes nothing.
        A folder that is called like a command below needs "./" in front.

          --json       the result for scripts and AI tools
          --problems   shows only what needs attention
          --offline    does not load the list of Flutter releases
          --flutter    also runs "flutter doctor -v" and "flutter analyze --suggestions", the second one on a
                       temporary copy of the Gradle files. This takes some seconds

        Other commands:
          projectdoctor fix <project folder>       shows new versions for the project files, asks, and saves a copy
                                                   before it writes. --yes: no question.
                                                   --environment: other tools for this project, and its files stay
          projectdoctor undo <project folder>      puts the files back. --force: also over your later edits
          projectdoctor profile <project folder>   shows the tools of this project. --flutter, --jdk and --sdk <folder>
                                                   choose others for this project only, --clear removes the choice
          projectdoctor run <project folder> -- <program> [arguments]
                                                   starts a program with the tools of this project

        FDT_LANG=ar or en chooses the language of the messages.
        Exit codes: 0 nothing incompatible or missing, 1 the check failed, 2 wrong usage, 3 something is incompatible or missing.
        """;

    static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (args.Length > 0 && args[0] is "fix" or "undo" or "profile" or "run") return await Guard(() => Commands.Run(args[0], args.Skip(1).ToList()));
        var options = args.Where(a => a.StartsWith('-')).ToList(); var folders = args.Where(a => !a.StartsWith('-')).ToList();
        if (options.Any(o => o is "-h" or "--help") || folders.Count == 0 && options.Count == 0) { Console.WriteLine(Help); return options.Count > 0 ? 0 : 2; }
        var wrong = options.FirstOrDefault(o => o is not ("--json" or "--problems" or "--offline" or "--flutter"));
        if (wrong != null || folders.Count != 1) { Console.Error.WriteLine((wrong != null ? "Unknown option: " + wrong : "Give one project folder.") + "\nRun \"projectdoctor --help\"."); return 2; }
        return await Guard(async () =>
        {
            var report = await Commands.Check(folders[0], options.Contains("--offline"));
            if (options.Contains("--flutter")) FlutterChecks.Run(report, CancellationToken.None);
            if (options.Contains("--json")) Console.WriteLine(Json(report)); else Print(report, options.Contains("--problems"));
            return report.Worst >= Status.Missing ? 3 : 0;
        });
    }

    static async Task<int> Guard(Func<Task<int>> work)
    {
        try { return await work(); }
        catch (Exception e) when (e is UserException || e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { Console.Error.WriteLine(e.Message); return 1; }
    }

    static string Json(Report r)
    {
        return JsonSerializer.Serialize(new
        {
            project = r.Project.Root, name = r.Project.Name, result = r.Worst.ToString(), flutter = r.Flutter?.Root, jdk = r.Jdk?.Path, androidSdk = r.AndroidSdk, compatibleJdks = r.JavaRange,
            items = r.Items.Select(i => new { id = i.Id, title = i.Title, status = i.Status.ToString(), current = i.Current, required = i.Required, place = i.Place, reasons = i.Reasons, fixes = i.Fixes, commands = i.Commands, alternatives = i.Alternatives, source = i.Source })
        }, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    public static void Print(Report r, bool problems)
    {
        Console.WriteLine(r.Project.Name + "   " + r.Project.Root + "\n");
        foreach (var i in r.Items.Where(i => !problems || i.Status != Status.Compatible))
        {
            var (sign, name) = i.Status switch
            {
                Status.Compatible => ("✅", Lang.T("متوافق")), Status.Warning => ("⚠️", Lang.T("يحتاج انتباهًا")), Status.Incompatible => ("❌", Lang.T("غير متوافق")),
                Status.Missing => ("⬇️", Lang.T("غير مثبت")), _ => ("❔", Lang.T("تعذّر التحقق"))
            };
            Console.WriteLine(sign + " " + i.Title + (i.Current.Length > 0 ? "  " + i.Current : "") + "   [" + name + "]");
            if (i.Required.Length > 0) Console.WriteLine("     " + Lang.T("المطلوب: ") + i.Required);
            foreach (var x in i.Reasons) Console.WriteLine("     " + x);
            if (i.Status == Status.Compatible) continue;
            if (i.Place.Length > 0) Console.WriteLine("     " + Lang.T("المكان: ") + i.Place);
            foreach (var x in i.Fixes) Console.WriteLine("     " + Lang.T("الحل: ") + x);
            foreach (var x in i.Commands.Distinct()) Console.WriteLine("       > " + x);
            if (i.Alternatives.Count > 0) Console.WriteLine("     " + Lang.T("البدائل المثبتة:") + "\n" + string.Join("\n", i.Alternatives.Select(a => "       - " + a)));
            if (i.Source.Length > 0) Console.WriteLine("     " + Lang.T("المصدر: ") + i.Source);
        }
        Console.WriteLine();
        foreach (var g in r.Items.GroupBy(i => i.Status).OrderByDescending(g => g.Key)) Console.Write(g.Key + ": " + g.Count() + "   ");
        Console.WriteLine("\n" + Lang.T("هذا فحص نظري للإصدارات، ولا يضمن نجاح البناء."));
    }
}
