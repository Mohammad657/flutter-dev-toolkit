using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ApiContract;
using FlutterAuthGen;
using FlutterWorkspace;
using ProjectDoctor;
using SdkManager;

/// <summary>The whole way from a contract to an app that talks to the real backend, one step after the other.</summary>
static class Program
{
    const string Help = """
        workspace - from an API contract to a tested Flutter app

          workspace new <folder> [--name <name>]     1. makes workspace.json
          workspace contract <file>                  2. OpenAPI, Swagger or Postman
          workspace server [--kind <kind>] [--port <port>]
                                                     3. a test server with data from the contract
          workspace app <name> [--state <cubit|bloc|riverpod>] [--models <plain|json_serializable|freezed>]
                        [--offline] [--platforms <android,ios>] [--language <ar|en>]
                                                     4. a Flutter app with every feature of the contract
          workspace use-app <folder>                 4. or an app that you have, when its structure fits
          workspace features [--yes]                    adds what is new in the contract. Without --yes only shows it
          workspace doctor [--offline]               5. does the project fit this computer?
          workspace test                             6. analyze, tests, and the app against its test server
          workspace backend <address> [--token-env <name>] [--contract <file or address>]
                                                     7. compares the real backend with the contract. Sends only GET
          workspace switch [--yes] [--anyway]        7. puts its address into the app. Without --yes only shows the change

          workspace status                           where things stand
          workspace start                            runs the test server until you press Ctrl+C

        Options: --in <folder>   the workspace, when it is not this folder     --flutter <path>
        FDT_LANG=ar or en chooses the language of the messages. Exit codes: 0 done, 1 failed, 2 wrong usage, 3 there are problems to look at.
        """;

    class Usage : Exception { public Usage(string m) : base(m) { } }

    static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false); using var stop = new CancellationTokenSource(); Console.CancelKeyPress += (s, e) => { if (!stop.IsCancellationRequested) { e.Cancel = true; stop.Cancel(); } }; var ct = stop.Token;
        if (args.Length == 0 || args[0] is "help" or "--help" or "-h") { Console.WriteLine(Help); return args.Length == 0 ? 2 : 0; }
        try
        {
            var rest = new List<string>(); var options = new Dictionary<string, string>();
            for (var i = 1; i < args.Length; i++) if (args[i] is "--yes" or "--offline" or "--anyway") options[args[i]] = ""; else if (args[i].StartsWith("--")) { var name = args[i]; if (++i == args.Length) throw new Usage(name + " needs a value."); options[name] = args[i]; } else rest.Add(args[i]);
            void Expect(int count, params string[] known) { if (rest.Count != count) throw new Usage(args[0] + " needs " + count + (count == 1 ? " value." : " values.")); if (options.Keys.FirstOrDefault(k => k is not ("--in" or "--flutter") && !known.Contains(k)) is { } wrong) throw new Usage("Unknown option: " + wrong); }
            string Get(string name, string usual = "") => options.GetValueOrDefault(name, usual); Workspace Here() => Workspace.Load(Get("--in", Directory.GetCurrentDirectory())); string Flutter() => Get("--flutter").Length > 0 ? Path.GetFullPath(Get("--flutter")) : Generator.FindFlutter(); var runner = new Runner(Console.WriteLine); ct.Register(runner.Cancel);
            switch (args[0])
            {
                case "new": Expect(1, "--name"); Status(Workspace.Create(rest[0], Get("--name"))); return 0;
                case "status": Expect(0); return Status(Here());
                case "contract": { Expect(1); var w = Here(); var c = w.UseContract(rest[0]); Notes(c.Notes); return Status(w); }
                case "server": { Expect(0, "--kind", "--port"); var w = Here(); var port = 0; if (Get("--port").Length > 0 && (!int.TryParse(Get("--port"), out port) || port is < 1 or > 65535)) throw new Usage("--port must be between 1 and 65535."); var (added, kept, notes) = w.MakeServer(Get("--kind", null), port); Console.WriteLine(Lang.T("جديد: ") + added + Lang.T("، باقٍ كما كان: ") + kept); Notes(notes); return Status(w); }
                case "start": { Expect(0); var servers = Here().StartServers(Console.WriteLine); try { await Task.Delay(Timeout.Infinite, ct); } catch (OperationCanceledException) { } finally { foreach (var s in servers) s.Stop(); } return 0; }
                case "app":
                {
                    Expect(1, "--state", "--models", "--offline", "--platforms", "--language"); var w = Here(); var o = new AppOptions { Name = rest[0], State = Get("--state", "cubit"), Models = Get("--models", "plain"), Offline = options.ContainsKey("--offline"), Platforms = Get("--platforms", "android"), Language = Get("--language"), Flutter = Flutter() };
                    if (!w.MakeApp(o, Console.WriteLine, runner)) { Status(w); return 3; } var plan = w.PlanFeatures(); if (plan != null) { Console.WriteLine(plan.Summary); if (!w.AddFeatures(plan, o.Flutter, Console.WriteLine, runner)) { Status(w); return 3; } } return Status(w);
                }
                case "use-app": { Expect(1); var w = Here(); w.UseApp(Path.GetFullPath(rest[0])); return Status(w); }
                case "features":
                {
                    Expect(0, "--yes"); var w = Here(); var plan = w.PlanFeatures(); if (plan == null) { Console.WriteLine(Lang.T("لا يوجد طلب جديد لإضافته.")); return 0; } if (!options.ContainsKey("--yes")) { Console.Write(plan.Diff()); Console.WriteLine("\n" + plan.Summary + "\n\n" + Lang.T("لم يتغير شيء. أضف --yes للكتابة.")); return 0; }
                    var ok = w.AddFeatures(plan, Flutter(), Console.WriteLine, runner); Status(w); return ok ? 0 : 3;
                }
                case "doctor": { Expect(0, "--offline"); var w = Here(); var r = await w.Doctor(options.ContainsKey("--offline"), ct); foreach (var i in r.Items.Where(i => i.Status != ProjectDoctor.Status.Compatible)) { Console.WriteLine(i.Status + "   " + i.Title + "   " + i.Current); foreach (var x in i.Reasons.Concat(i.Fixes)) Console.WriteLine("    " + x); } Status(w); return r.Worst >= ProjectDoctor.Status.Missing ? 3 : 0; }
                case "test": { Expect(0); var w = Here(); var ok = w.Test(Flutter(), Console.WriteLine, runner); Status(w); return ok ? 0 : 3; }
                case "backend":
                {
                    Expect(1, "--token-env", "--contract"); var w = Here(); var headers = new Dictionary<string, string>(); if (Get("--token-env").Length > 0) headers["Authorization"] = "Bearer " + (Environment.GetEnvironmentVariable(Get("--token-env")) is { Length: > 0 } t ? t : throw new UserException(Lang.T("المتغير فارغ أو غير موجود: ") + Get("--token-env")));
                    var real = Get("--contract").Length == 0 ? null : await Workspace.LoadReal(Get("--contract"), ct);
                    var (_, differences) = await w.CheckBackend(rest[0], headers, real, r => { if (r.Skipped.Length > 0) { Console.WriteLine("-   " + r.Operation + "   " + r.Skipped); return; } Console.WriteLine((r.Ok ? "ok  " : "✕   ") + r.Operation + "   " + r.Status); Show(r.Differences); }, ct); Show(differences); Status(w); return w.Results["backend"].Ok ? 0 : w.Results["backend"].Values.Contains(Obstacle.Offline) ? 1 : 3;
                }
                case "switch":
                {
                    Expect(0, "--yes", "--anyway"); var w = Here(); var plan = w.PlanSwitch(options.ContainsKey("--anyway")); if (plan.Files.Count == 0) { Console.WriteLine(Lang.T("التطبيق يستخدم هذا العنوان.")); return 0; } foreach (var f in plan.Files) { Console.WriteLine(f.Name); foreach (var l in f.Diff()) Console.WriteLine("  " + l); }
                    if (!options.ContainsKey("--yes")) { Console.WriteLine(Lang.T("لم يتغير شيء. أضف --yes للكتابة.")); return 0; } new ProjectFixer().Apply(plan); Console.WriteLine(Lang.T("كُتب. للتراجع: ") + "projectdoctor undo \"" + w.AppFolder + "\""); return 0;
                }
                default: throw new Usage("Unknown command: " + args[0]);
            }
        }
        catch (Usage e) { Console.Error.WriteLine(e.Message + "\nRun \"workspace help\"."); return 2; }
        catch (OperationCanceledException) { Console.Error.WriteLine("Canceled."); return 1; }
        catch (Exception e) when (e is UserException or InputException or IOException or UnauthorizedAccessException or ArgumentException or System.Net.Http.HttpRequestException or InvalidOperationException) { Console.Error.WriteLine(e.Message); return 1; }
    }

    static void Notes(IEnumerable<string> notes) { foreach (var n in notes.Distinct()) Console.WriteLine("! " + n); }
    static void Show(IEnumerable<Difference> list) { foreach (var d in list) Console.WriteLine((d.Breaking ? "      ✕ " : "      · ") + (d.Where.Length > 0 ? d.Where + ": " : "") + d.Text); }
    static int Status(Workspace w)
    {
        Console.WriteLine("\n" + w.Name); foreach (var s in w.Steps()) Console.WriteLine("  " + (s.State switch { StepState.Done => "✓", StepState.Problem => "✕", StepState.Next => ">", _ => " " }) + " " + s.Number + ". " + s.Title + "   " + s.Detail); return 0;
    }
}
