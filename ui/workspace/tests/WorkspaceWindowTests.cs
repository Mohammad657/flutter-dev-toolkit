using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using FlutterAuthGen;
using WorkspaceApp;
using static Harness;

/// <summary>The seven steps with the mouse, on every system. A pretend Flutter stands in for the real one, and a second test server for the real backend.</summary>
static class WorkspaceWindowTests
{
    class Setup { public static AppBuilder BuildAvaloniaApp() { return Without<App>(); } }
    static Task Main(string[] a) { return Run(a, typeof(Setup), Window); }

    static async Task Window(string language, bool dark)
    {
        var folder = Path.Combine(Work, language + (dark ? "-dark" : "-light")); Directory.CreateDirectory(folder); foreach (var v in new[] { "LOCALAPPDATA", "APPDATA", "XDG_CONFIG_HOME" }) Environment.SetEnvironmentVariable(v, Path.Combine(folder, "account"));
        var root = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(root, "examples"))) root = Path.GetDirectoryName(root); var flutter = WorkspaceTests.Flutter(folder); var tools = Path.Combine(folder, "tools"); Directory.CreateDirectory(tools); File.WriteAllText(Path.Combine(tools, Os.Program("AuthServersApp")), "");
        var settings = Path.Combine(folder, "settings", "workspace.txt"); var model = new WorkspaceModel(settings, flutter, tools); var w = new MainWindow(model); w.Show(); await Settle(w); string started = null; model.StartProgram = p => started = p;
        Check("the direction follows the language", w.FlowDirection == (language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight)); Check("it starts without a workspace", model.None && model.Tools.Count == 1); Page(w, "1-start", language, dark); await Click(w, "tool_AuthServersApp"); Check("a tool can be used alone", started != null && started.Contains("AuthServersApp"));
        const string L = "\u200E", R = "\u200F";
        foreach (var (given, shown) in new[] {
            ("منفصل عن Flutter.", "منفصل عن " + L + "Flutter" + L + R + "." + R + R), ("و?sort=-price", "و" + L + "?sort=-price" + L + R), ("56.0 MB", L + "56.0 MB" + L), ("Shop   •   12 طلب", L + "Shop" + L + "   " + R + "•" + R + "   12 طلب" + R),
            ("المجموع: 2.08 GB", "المجموع: " + L + "2.08" + L + " " + L + "GB" + L + R), ("كل شيء جاهز.", "كل شيء جاهز."), ("• Gradle 9.4.0 → 9.5.0", "•" + R + " " + L + "Gradle 9.4.0 → 9.5.0" + L), ("JWT\r\nA", L + "JWT" + L + "\r\n" + L + "A" + L) })
            Check("order of: " + given, Toolkit.Bidi.Show(given) == shown && Toolkit.Bidi.Plain(shown) == given, string.Join(" ", Toolkit.Bidi.Show(given).Select(c => ((int)c).ToString("X"))));
        Check("a line of a log without Arabic stays", Toolkit.Bidi.InLeftToRight("GET /me -> 200") == "GET /me -> 200" && Toolkit.Bidi.Plain(Toolkit.Bidi.InLeftToRight("10:00 [JWT] متصل الآن.\nGET /me")) == "10:00 [JWT] متصل الآن.\nGET /me");
        if (language == "ar")
        {
            // A sentence in a real window: in order, not cut, and plain again in a copy. A field from left to right has its hint in order too.
            var text = Get<TextBlock>(w, "PageHint"); Check("texts of the window have their marks and nothing is cut", text.Text.Contains(L + "Backend" + L) && !text.ClipToBounds && Toolkit.Bidi.Plain(text.Text) == Lang.T("مساحة العمل ملف واحد يربط العقد، وسيرفرًا تجريبيًا، وتطبيق Flutter، والـ Backend الحقيقي. كل خطوة ترى نتيجتها قبل التالية."), text.Text);
            var hint = Get<TextBox>(w, "Log").GetVisualDescendants().OfType<TextBlock>().First(t => Toolkit.Bidi.Plain(t.Text) == Get<TextBox>(w, "Log").PlaceholderText); Check("the hint of the log reads from right to left", hint.Text.StartsWith("\u202B") && hint.Text.EndsWith("\u202C"));
            var changing = new TextBlock(); ((Panel)text.Parent).Children.Add(changing); changing.Text = "مع Flutter."; await Settle(w); var one = changing.Text; changing.Text = "مع JDK."; await Settle(w); Check("a text that changes is put in order again", one.Contains(L + "Flutter" + L) && changing.Text.Contains(L + "JDK" + L) && !changing.Text.Contains("Flutter")); ((Panel)text.Parent).Children.Remove(changing);
        }

        var place = Path.Combine(folder, "places"); Directory.CreateDirectory(place); model.PickFolder = _ => Task.FromResult(place); await Click(w, "Open"); await Settle(w); Check("a folder without a workspace is explained", model.StatusBad && model.None); await Type(w, "NewName", "Shop"); await Click(w, "Create"); await Settle(w); Check("a workspace is made", model.Has && model.Name == "Shop" && model.Steps.Count == 7 && model.Steps[1].Next && !model.Steps[3].HasAction);
        model.PickFile = _ => Task.FromResult(Path.Combine(root, "examples", "project.json")); await Click(w, "do_contract"); await Until(() => model.Idle, "no contract"); Check("a file that is no contract is explained", model.StatusBad && !model.Steps[1].Done, model.Status); model.PickFile = _ => Task.FromResult(Path.Combine(root, "examples", "shop-api.yaml")); await Click(w, "do_contract"); await Until(() => model.Idle && model.Steps[1].Done, "contract"); await Settle(w);
        await Click(w, "do_server"); await Until(() => model.Idle && model.Steps[2].Done, "server"); await Settle(w); var servers = Path.Combine(model.Folder, "servers.json"); var port = 21000 + (language == "ar" ? 0 : 2) + (dark ? 1 : 0); File.WriteAllText(servers, Regex.Replace(File.ReadAllText(servers), "(\"Kind\": \"jwt\")(,\\s*\"Port\": \\d+)?", "$1, \"Port\": " + port)); await Click(w, "also_server"); await Until(() => model.Idle && model.Serving, "serve"); await Settle(w); using var http = new HttpClient(); Check("the server answers", (int)(await http.GetAsync("http://127.0.0.1:" + port + "/products")).StatusCode == 401); Page(w, "2-server", language, dark); await Click(w, "also_server"); Check("and stops", !model.Serving);

        await Click(w, "do_app"); Check("the choices for an app", model.HasForm); await Type(w, "AppName", "Bad Name"); Page(w, "3-app", language, dark); await Click(w, "MakeApp"); await Until(() => model.Idle, "bad name"); Check("a wrong name is explained", model.StatusBad && !model.Steps[3].Done, model.Status); await Settle(w); await Click(w, "do_app"); await Type(w, "AppName", "my_shop"); await Click(w, "MakeApp"); await Until(() => model.Idle, "app"); await Settle(w); Check("the app with every feature", !model.StatusBad && model.Steps[3].Done && Directory.Exists(Path.Combine(model.Folder, "my_shop", "lib", "features", "orders")), model.Status + model.Log);
        var contract = Path.Combine(model.Folder, "shop-api.yaml"); File.WriteAllText(contract, File.ReadAllText(contract).Replace("\r\n", "\n").Replace("  /chat:\n", "  /news: { get: { responses: { \"200\": { description: ok, content: { application/json: { example: [{ id: 1, title: A }] } } } } } }\n  /chat:\n")); await Click(w, "do_app"); await Until(() => model.HasDialog, "features"); await Settle(w); Check("what is new is shown first", model.Dialog.Long.Contains("news") && !Directory.Exists(Path.Combine(model.Folder, "my_shop", "lib", "features", "news"))); Page(w, "4-features", language, dark); await Click(w, "DialogAccept"); await Until(() => model.Idle && Directory.Exists(Path.Combine(model.Folder, "my_shop", "lib", "features", "news")), "added"); await Settle(w); await Click(w, "do_server"); await Until(() => model.Idle, "updated"); await Settle(w); Check("the server learns the new request", File.ReadAllText(servers).Contains("news"));

        await Click(w, "do_doctor"); await Until(() => model.Idle, "doctor"); await Settle(w); Check("the doctor says what it found", model.Log.Contains("Flutter")); await Click(w, "do_test"); await Until(() => model.Idle, "test"); await Settle(w); Check("the tests", !model.StatusBad && model.Steps[5].Done, model.Status + model.Log); Page(w, "5-tested", language, dark);
        var config = ServersFile.Load(servers).Ready()[0]; config.Port = port + 100; var real = new AuthServer(config, _ => { }); real.Start(); var url = "http://127.0.0.1:" + config.Port; var token = Regex.Match(await (await http.PostAsync(url + "/auth/login", new StringContent("{\"email\":\"user@example.com\",\"password\":\"secret123\"}", Encoding.UTF8, "application/json"))).Content.ReadAsStringAsync(), "\"access_token\":\"([^\"]+)").Groups[1].Value;
        await Click(w, "do_backend"); Check("the form of the backend", model.HasBackendForm); await Type(w, "BackendUrl", url); Page(w, "6-backend", language, dark); await Click(w, "CheckBackend"); await Until(() => model.Idle, "refused"); await Settle(w); Check("a backend that does not fit cannot be used", model.StatusBad && model.Steps[6].Bad && !model.Steps[6].HasSecond); Page(w, "7-problem", language, dark);
        await Click(w, "do_backend"); await Type(w, "Token", token); await Click(w, "CheckBackend"); await Until(() => model.Idle, "fits"); await Settle(w); Check("a backend that fits", !model.StatusBad && model.Steps[6].Done && model.Token == "" && !model.Log.Contains(token), model.Status + model.Log); await Click(w, "also_backend"); await Until(() => model.HasDialog, "switch"); await Settle(w); var file = Path.Combine(model.Folder, "my_shop", "lib", "core", "config", "environment.dart"); Check("the change is shown first", model.Dialog.Text.Contains(url) && !File.ReadAllText(file).Contains(url)); Page(w, "8-switch", language, dark); await Click(w, "DialogAccept"); await Settle(w); Check("the app uses the real backend", File.ReadAllText(file).Contains("prod('" + url)); real.Stop(); Page(w, "9-done", language, dark);

        var next = (MainWindow)await OtherLanguage<MainWindow>(w); Check("the language changes and the workspace stays", next.FlowDirection != w.FlowDirection && model.Has && model.Steps.All(s => s.Done || s.Id == "doctor")); next.Width = 980; next.Height = 620; await Settle(next); Page(next, "10-small", language == "ar" ? "en" : "ar", dark); Check("the workspace is remembered", new WorkspaceModel(settings, flutter, tools).Name == "Shop"); await Click(next, "Leave"); Check("another workspace", model.None); next.Close(); await Settle(next);
    }
}
