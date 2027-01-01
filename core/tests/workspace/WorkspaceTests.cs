using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FlutterAuthGen;
using FlutterWorkspace;
using ProjectDoctor;
using SdkManager;

/// <summary>The way from a contract to the real backend, with a pretend Flutter and a second test server as the real backend. test-flutter.ps1 does the same with a real Flutter.</summary>
static class WorkspaceTests
{
    static int passed, failed; static void Check(string name, bool ok, object info = null) { if (ok) passed++; else failed++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (ok ? "" : "   " + info)); }
    static string Error(Action a) { try { a(); return ""; } catch (Exception e) when (e is UserException or InputException) { return e.Message; } }
    static int FreePort() { var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var p = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); return p; }

    /// <summary>Makes the folders of "create" and remembers its calls. fail.txt beside it makes the tests fail.</summary>
    public static string Flutter(string folder)
    {
        var bin = Path.Combine(folder, "flutter", "bin"); Directory.CreateDirectory(bin); var file = Path.Combine(bin, Os.Script("flutter")); const string spec = "  dio: ^5.0.0`  get_it: ^9.0.0`  go_router: ^18.0.0`  flutter_bloc: ^9.0.0`";
        File.WriteAllText(file, Os.Windows
            ? "@echo off\r\necho %*>>\"%~dp0calls.txt\"\r\nif \"%1\"==\"test\" if exist \"%~dp0fail.txt\" exit /b 1\r\nif not \"%1\"==\"create\" exit /b 0\r\n:next\r\nset last=%~1\r\nshift\r\nif not \"%~1\"==\"\" goto next\r\nmd \"%last%\\lib\" \"%last%\\test\" \"%last%\\android\\app\\src\\main\"\r\n(echo name: %last%& echo dependencies:& " + string.Join("& ", spec.TrimEnd('`').Split('`').Select(l => "echo " + l.Replace("^", "^^"))) + ")> \"%last%\\pubspec.yaml\"\r\necho void main() {}> \"%last%\\lib\\main.dart\"\r\n"
            : "#!/bin/sh\nhere=$(dirname \"$0\")\necho \"$*\" >> \"$here/calls.txt\"\n[ \"$1\" = test ] && [ -f \"$here/fail.txt\" ] && exit 1\n[ \"$1\" = create ] || exit 0\nfor last; do :; done\nmkdir -p \"$last/lib\" \"$last/test\" \"$last/android/app/src/main\"\nprintf 'name: %s\\ndependencies:\\n" + spec.Replace("`", "\\n") + "' \"$last\" > \"$last/pubspec.yaml\"\necho 'void main() {}' > \"$last/lib/main.dart\"\n");
        Os.SetMode(file, 0x1ED); return file;
    }

    static async Task<int> Main(string[] a)
    {
        Lang.Use("en"); var work = Path.GetFullPath(a[0]); Directory.CreateDirectory(work); foreach (var v in new[] { "LOCALAPPDATA", "APPDATA" }) Environment.SetEnvironmentVariable(v, Path.Combine(work, "account")); var none = CancellationToken.None; var flutter = Flutter(work); var calls = Path.Combine(Path.GetDirectoryName(flutter), "calls.txt");
        var root = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(root, "examples"))) root = Path.GetDirectoryName(root); var shop = Path.Combine(root, "examples", "shop-api.yaml"); StepState State(Workspace x, string id) => x.Steps().Single(s => s.Id == id).State; void Log(string _) { }

        var folder = Path.Combine(work, "my shop"); var w = Workspace.Create(folder, ""); Check("a new workspace", w.Name == "my shop" && State(w, "workspace") == StepState.Done && State(w, "contract") == StepState.Next && State(w, "server") == StepState.Waiting && w.Steps().Count == 7);
        Check("never over another one", Error(() => Workspace.Create(folder, "")).Length > 5 && Error(() => Workspace.Load(work)).Contains("workspace")); Check("each step names the one before", Error(() => w.MakeServer()).Length > 5 && Error(() => w.MakeApp(new AppOptions { Name = "x" }, Log, new Runner(Log))).Length > 5 && Error(() => w.PlanFeatures()).Length > 5 && Error(() => w.PlanSwitch()).Length > 5);
        w.UseContract(shop); w = Workspace.Load(folder); Check("the contract is copied into the workspace", w.Contract == "shop-api.yaml" && File.ReadAllText(w.ContractFile) == File.ReadAllText(shop) && State(w, "server") == StepState.Next); File.WriteAllText(Path.Combine(folder, "other.yaml"), "mine"); var strange = Path.Combine(work, "other.yaml"); File.Copy(shop, strange); Check("another file with the same name stays", Error(() => w.UseContract(strange)).Contains("other.yaml") && File.ReadAllText(Path.Combine(folder, "other.yaml")) == "mine");

        var port = FreePort(); var (added, _, _) = w.MakeServer(null, port); var server = ServersFile.Load(w.ServersPath); Check("the server has the data and connections of the contract", added > 4 && server.Servers.Single().Port == port && server.Collections.Any(c => c.Route == "/products") && server.Live.Count == 2); var before = File.ReadAllText(w.ServersPath); var (again, kept, _) = w.MakeServer(); Check("making it again keeps everything", again == 0 && kept == added && File.ReadAllText(w.ServersPath) == before);
        // A contract with its own way to sign in
        var own = Workspace.Create(Path.Combine(work, "own"), "Own"); var yaml = Path.Combine(work, "own.yaml"); File.WriteAllText(yaml, "openapi: 3.0.3\ninfo: { title: Own, version: '1' }\npaths:\n  /v2/session/login:\n    post:\n      requestBody: { content: { application/json: { example: { mobile: '0770', pin: 'secret123', password: 'secret123' } } } }\n      responses: { '200': { description: ok, content: { application/json: { example: { data: { jwt: 'x', refresh_token: 'y', profile: { id: 1, name: 'A' } } } } } } }\n  /v2/session/refresh: { post: { responses: { '200': { description: ok } } } }\n  /notes: { get: { responses: { '200': { description: ok, content: { application/json: { example: [{ id: 1, text: 'a' }] } } } } } }\n"); own.UseContract(yaml); own.MakeServer(null, FreePort());
        var mine = ServersFile.Load(own.ServersPath).Servers[0]; var made = own.AppFor(new AppOptions { Name = "own_app" }); Check("server and app sign in as the contract says", mine.LoginPath == "v2/session/login" && mine.RefreshPath == "v2/session/refresh" && mine.Response.Contains("jwt") && made.SignInPath == mine.LoginPath && made.SignInRequest.Contains("mobile") && Analyzer.Run(made).SignIn.Access.Last() == "jwt", mine.LoginPath + mine.Response);
        foreach (var kind in AuthKind.All.Select(k => k.Id)) { var x = Workspace.Create(Path.Combine(work, "kind_" + kind), kind); x.UseContract(shop); x.MakeServer(kind, FreePort()); var problem = Error(() => Analyzer.Run(x.AppFor(new AppOptions { Name = "app_x" }))); Check("an app for the server " + kind, problem.Length == 0, problem); }

        Check("the app is made", w.MakeApp(new AppOptions { Name = "my_shop", Flutter = flutter, Language = "en" }, Log, new Runner(Log)) && w.App == "my_shop" && File.ReadAllText(Path.Combine(w.AppFolder, "lib/core/config/environment.dart")).Contains("dev('http://10.0.2.2:" + port + "/')")); Check("requests of the contract are missing in it", w.Steps().Single(s => s.Id == "app").Detail.Contains("11"));
        var plan = w.PlanFeatures(); Check("the features are added", plan.Created.Count > 50 && w.AddFeatures(plan, flutter, Log, new Runner(Log)) && w.PlanFeatures() == null && State(w, "app") == StepState.Done && State(w, "doctor") == StepState.Next); File.WriteAllText(w.ContractFile, File.ReadAllText(w.ContractFile).Replace("  /chat:\n", "  /news: { get: { responses: { \"200\": { description: ok, content: { application/json: { example: [{ id: 1, title: A }] } } } } } }\n  /chat:\n").Replace("  /chat:\r\n", "  /news: { get: { responses: { \"200\": { description: ok, content: { application/json: { example: [{ id: 1, title: A }] } } } } } }\n  /chat:\n")); Check("a new request in the contract is noticed", State(w, "app") != StepState.Done && w.PlanFeatures().Created.Keys.Any(k => k.Contains("news")) && w.MakeServer().New == 1);
        var report = await w.Doctor(true, none); Check("the doctor looks at the app", report.Items.Count > 3 && w.Results.ContainsKey("doctor"));

        var code = w.BackendTestCode(); Check("the test signs in and reads the lists", code.Contains("SignInParams(email: 'user@example.com', password: 'secret123')") && code.Contains("getIt<GetProducts>()(const GetProductsParams())") && code.Contains("getIt<GetOrders>()()") && !code.Contains("GetProduct>()")); var ok = w.Test(flutter, Log, new Runner(Log)); Check("the tests run against the test server", ok && State(w, "test") == StepState.Done && File.ReadAllText(calls).Contains("--dart-define=API_BASE_URL=http://127.0.0.1:" + port + "/"));
        File.AppendAllText(Os.Join(w.AppFolder, Workspace.BackendTest), "// mine\n"); File.WriteAllText(Path.Combine(Path.GetDirectoryName(flutter), "fail.txt"), ""); Check("a failed test is a problem", !w.Test(flutter, Log, new Runner(Log)) && State(w, "test") == StepState.Problem && File.ReadAllText(Os.Join(w.AppFolder, Workspace.BackendTest)).EndsWith("// mine\n")); File.Delete(Path.Combine(Path.GetDirectoryName(flutter), "fail.txt")); using (var http = new HttpClient()) { var closed = false; try { await http.GetAsync("http://127.0.0.1:" + port + "/"); } catch (HttpRequestException) { closed = true; } Check("the test server is stopped", closed); }

        // The real backend
        var real = ServersFile.Load(w.ServersPath).Ready()[0]; real.Port = FreePort(); var asked = new List<string>(); var backend = new AuthServer(real, asked.Add); backend.Start(); var url = "http://127.0.0.1:" + real.Port; string token; using (var http = new HttpClient()) token = System.Text.RegularExpressions.Regex.Match(await (await http.PostAsync(url + "/auth/login", new StringContent("{\"email\":\"user@example.com\",\"password\":\"secret123\"}", Encoding.UTF8, "application/json"))).Content.ReadAsStringAsync(), "\"access_token\":\"([^\"]+)").Groups[1].Value;
        await w.CheckBackend(url, new(), null, null, none); Check("a missing sign-in is said, and not called a difference", w.Results["backend"].Obstacle && w.Results["backend"].Text.Contains("sign-in") && !w.Results["backend"].Text.Contains("break") && Error(() => w.PlanSwitch()).StartsWith("The address was not switched."), w.Results["backend"].Text); Check("a backend that refuses is a problem", State(w, "backend") == StepState.Problem && Error(() => w.PlanSwitch()).Length > 5 && w.PlanSwitch(true).Files.Count == 1); asked.Clear(); await w.CheckBackend(url, new() { ["Authorization"] = "Bearer " + token }, null, null, none); Check("a backend that fits", State(w, "backend") == StepState.Done, w.Results["backend"].Text); Check("only GET was sent", asked.Count > 2 && asked.All(l => !l.StartsWith("POST") && !l.StartsWith("PUT") && !l.StartsWith("DELETE")), string.Join(", ", asked));
        Check("no token is kept", !Directory.GetFiles(work, "*", SearchOption.AllDirectories).Where(f => new FileInfo(f).Length < 1000000).Any(f => File.ReadAllText(f).Contains(token))); var place = Path.Combine(w.AppFolder, "lib/core/config/environment.dart"); var old = File.ReadAllText(place); var change = w.PlanSwitch(); Check("the switch is shown first", File.ReadAllText(place) == old && change.Files.Single().Diff().Count == 2); var fixer = new ProjectFixer(); fixer.Apply(change); Check("the app has the address", File.ReadAllText(place).Contains("prod('" + url + "/')") && File.ReadAllText(place).Contains("dev('http://10.0.2.2:") && w.PlanSwitch().Files.Count == 0); fixer.Undo(w.AppFolder); Check("and can go back", File.ReadAllText(place) == old);
        var other = Path.Combine(work, "real.yaml"); File.WriteAllText(other, File.ReadAllText(shop).Replace("title: { type: string, example: Pen }, price", "title: { type: integer }, price")); await w.CheckBackend(url, new() { ["Authorization"] = "Bearer " + token }, await Workspace.LoadReal(other, none), null, none); Check("a different contract is a problem too", State(w, "backend") == StepState.Problem && !w.Results["backend"].Obstacle); backend.Stop();
        await w.CheckBackend(url, new(), null, null, none); Check("a backend that is off is said, and not called a difference", w.Results["backend"].Obstacle && w.Results["backend"].Text.Contains("did not answer"), w.Results["backend"].Text);

        Lang.Use("ar"); Check("results follow the language", System.Text.RegularExpressions.Regex.IsMatch(w.Results["backend"].Text, "[\u0600-\u06FF]")); Lang.Use("en"); Check("the file names no folder of this computer", !File.ReadAllText(Path.Combine(folder, Workspace.FileName)).Contains(Path.GetFileName(work)));
        File.WriteAllText(Path.Combine(folder, Workspace.FileName), "{oops"); Check("a broken file is explained", Error(() => Workspace.Load(folder)).Length > 5); Console.WriteLine("\n" + passed + " passed, " + failed + " failed"); return failed;
    }
}
