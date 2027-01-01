using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Headless;
using Avalonia.Media;
using AuthServersApp;
using static Harness;

/// <summary>The same checks as in gui.ps1 -Part servers, and more, on every system.</summary>
static class ServersWindowTests
{
    class Setup { public static AppBuilder BuildAvaloniaApp() { return Without<App>(); } }
    static Task Main(string[] a) { return Run(a, typeof(Setup), Window); }

    static readonly HttpClient client = new() { Timeout = TimeSpan.FromSeconds(8) };
    static async Task<(int Code, string Text)> Ask(string url, string body = null, string token = null)
    {
        using var m = new HttpRequestMessage(body == null ? HttpMethod.Get : HttpMethod.Post, url);
        if (body != null) m.Content = new StringContent(body, Encoding.UTF8, "application/json");
        if (token != null) m.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try { using var r = await client.SendAsync(m); return ((int)r.StatusCode, await r.Content.ReadAsStringAsync()); }
        catch (HttpRequestException) { return (0, ""); }
    }
    static string Field(string json, string name) { return Regex.Match(json, "\"" + name + "\"\\s*:\\s*\"?([^\",}]+)").Groups[1].Value; }
    static string Error(string json) { try { FlutterAuthGen.Analyzer.Parse(json, "x"); return ""; } catch (FlutterAuthGen.InputException e) { return e.Message; } }
    static int FreePort() { var l = new TcpListener(System.Net.IPAddress.Loopback, 0); l.Start(); var p = ((System.Net.IPEndPoint)l.LocalEndpoint).Port; l.Stop(); return p; }

    static async Task Window(string language, bool dark)
    {
        var folder = Path.Combine(Work, language + (dark ? "-dark" : "-light")); Environment.SetEnvironmentVariable(Os.Windows ? "APPDATA" : "XDG_CONFIG_HOME", Path.Combine(folder, "account"));
        var model = new ServersModel(folder); var w = new MainWindow(model); w.Show(); await Settle(w);
        string copied = null, opened = null; model.Copy = s => { copied = s; return Task.CompletedTask; }; model.Browse = s => { opened = s; return Task.FromResult(true); };
        const string id = "jwt_refresh", sign = "{\"email\":\"user@example.com\",\"password\":\"secret123\"}";
        Check("eight kinds in the direction of the language", model.Cards.Count == 8 && w.FlowDirection == (language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight));
        Page(w, "1-servers", language, dark);

        await Click(w, "start_" + id); Check("settings open before the start", model.HasSetup && !Get<Button>(w, "AddApi").IsEffectivelyEnabled);
        Page(w, "2-setup", language, dark);
        await Type(w, "Request", "{ broken"); Check("broken JSON is noticed while typing", model.Setup.Request.Bad);
        await Click(w, "StartButton"); Check("bad JSON is explained and nothing starts", model.HasSetup && Get<TextBlock>(w, "Error").Text.Length > 5 && model.Running.Count == 0);
        Check("broken JSON names its line and has no English text", Regex.IsMatch(Error("{\n  \"a\": 1,\n  broken }"), ": 3$"), Error("{\n  \"a\": 1,\n  broken }"));
        await Click(w, "ResetButton"); Check("defaults come back", model.Setup.Request.Good && model.Setup.Error == "");
        await Click(w, "SectionSettings"); Page(w, "3-settings", language, dark);
        await Type(w, "Port", "abc"); await Click(w, "StartButton"); Check("a wrong port is explained", model.Setup?.Error.Length > 5);
        var port = FreePort(); await Type(w, "Port", port + ""); await Click(w, "StartButton");
        var u = "http://localhost:" + port; var r = await Ask(u + "/auth/login", sign); var token = Field(r.Text, "access_token");
        Check("the server starts and login works", !model.HasSetup && r.Code == 200, r + " " + model.Log);
        Check("the protected page works", (await Ask(u + "/me", null, token)).Code == 200 && (await Ask(u + "/me")).Code == 401);
        await Until(() => model.Log.Contains("GET /me -> 401"), "requests in the log");
        Check("links and requests are in the log", Regex.IsMatch(model.Log, port + "/swagger[\\s\\S]*" + port + "/scalar") && model.Log.Contains("POST /auth/login -> 200"));
        await Settle(w); Page(w, "4-running", language, dark);

        await Click(w, "swagger_" + id); Check("Swagger opens in the browser", opened == u + "/swagger", opened);
        await Click(w, "copy_" + id); var first = copied; await Click(w, "emulator_" + id); Check("both links are copied", first == u && copied == "http://10.0.2.2:" + port);
        await Click(w, "expire_" + id); Check("an ended token gives 401", (await Ask(u + "/me", null, token)).Code == 401);
        var card = model.Cards.First(c => c.Id == id); Check("the end of the token is shown", card.Ended && card.Left.Contains("401"), card.Left);
        await Type(w, "time_" + id, "0"); await Click(w, "apply_" + id); Check("a wrong time is explained", model.HasDialog); w.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null); await Settle(w); Check("Escape closes the message", !model.HasDialog);
        card.Time.Unit = 0; await Type(w, "time_" + id, "2"); await Click(w, "apply_" + id);
        r = await Ask(u + "/auth/login", sign); token = Field(r.Text, "access_token"); var refresh = Field(r.Text, "refresh_token"); var now = (await Ask(u + "/me", null, token)).Code;
        card.Tick(); Check("the countdown is shown", !card.Ended && card.Left.Contains("00:0"), card.Left); await Task.Delay(2300);
        Check("the new time works on the running server", now == 200 && (await Ask(u + "/me", null, token)).Code == 401);
        Check("refresh gives a new token", (await Ask(u + "/auth/refresh", "{\"refresh_token\":\"" + refresh + "\"}")).Code == 200);
        await Click(w, "revoke_" + id); Check("revoked sessions cannot refresh", (await Ask(u + "/auth/refresh", "{\"refresh_token\":\"" + refresh + "\"}")).Code == 401);

        // The requests of all servers
        await Click(w, "TabRequests"); var list = model.Requests; Check("requests are listed", list.Rows.Count > 6 && list.Rows[^1].Title == "POST /auth/login" && Shown(Get<ListBox>(w, "RequestList")));
        list.Selected = list.Rows.First(x => x.Title == "GET /me" && x.Ok); await Settle(w); Check("the details hide the token", Get<TextBox>(w, "RequestText").Text.Contains("Authorization: Bearer \u2022") && Get<TextBox>(w, "ResponseText").Text.Contains("user@example.com") && !Get<TextBox>(w, "RequestText").Text.Contains(token)); Page(w, "4b-requests", language, dark);
        await Click(w, "OnlyErrors"); Check("only errors", list.Rows.Count > 0 && list.Rows.All(x => !x.Ok)); await Click(w, "OnlyErrors"); await Type(w, "RequestSearch", "auth/refresh"); Check("search in requests", list.Rows.Count == 2, list.Rows.Count + "");
        var target = Path.Combine(folder, "requests.jsonl"); list.PickSave = _ => Task.FromResult(target); await Click(w, "SaveRequests"); var written = File.ReadAllLines(target); Check("the shown requests are saved without secrets", written.Length == 2 && written[0].Contains("/auth/refresh") && !written[0].Contains(refresh));
        await Type(w, "RequestSearch", ""); await Click(w, "ClearRequests"); Check("the list can be cleared", list.IsEmpty && Shown(Get<TextBlock>(w, "NoRequests")));

        // Own routes while a server runs
        await Click(w, "TabApis"); Check("the empty list says so", Shown(Get<TextBlock>(w, "NoApis"))); await Click(w, "AddApi");
        Check("the example of a path is written as the user writes it", Get<TextBox>(w, "ApiPath").PlaceholderText == "products/{id}", Get<TextBox>(w, "ApiPath").PlaceholderText);
        await Click(w, "SaveApi"); Check("a missing path is explained", model.HasEditor && model.Editor.Error.Length > 5);
        model.Editor.Method = 1; await Settle(w); await Type(w, "ApiPath", "orders"); await Click(w, "ApiProtected"); await Type(w, "ApiRequest", "{\"title\": \"x\"}"); await Type(w, "ApiResponse", "{\"title\": \"{{title}}\"}");
        Page(w, "5-api", language, dark); await Click(w, "SaveApi");
        r = await Ask(u + "/orders", "{\"title\":\"Pen\"}"); Check("an own route answers at once", !model.HasEditor && r.Code == 200 && r.Text.Contains("Pen"), r + model.Editor?.Error);
        Check("a wrong request is refused", (await Ask(u + "/orders", "{}")).Code == 422);
        var box = Get<ComboBox>(w, "status_api_0"); box.SelectedItem = "500 Internal Server Error"; await Settle(w);
        Check("the status changes from the list", (await Ask(u + "/orders", "{\"title\":\"Pen\"}")).Code == 500); Page(w, "6-apis", language, dark);
        await Click(w, "edit_api_0"); var shown = model.Editor.Response.Text; model.Editor.Status = "200 OK"; await Settle(w); Check("every status keeps its own answer", shown != model.Editor.Response.Text && model.Editor.Response.Text.Contains("{{title}}")); await Click(w, "CancelApi");
        await Click(w, "AddApi"); model.Editor.Method = 1; await Type(w, "ApiPath", "/orders/"); await Click(w, "SaveApi"); Check("the same route twice is refused", model.HasEditor && model.Editor.Error.Contains("/orders")); await Click(w, "CancelApi");
        var saved = File.ReadAllText(Path.Combine(folder, "apis.json")); Check("routes are saved with both answers", saved.Contains("\"200\"") && saved.Contains("\"500\""));

        // Conditional answers
        await Click(w, "edit_api_0"); await Click(w, "SectionRules"); await Click(w, "AddRule"); var rule = model.Editor.Rules[0]; rule.When = "body.title is"; await Click(w, "SaveApi"); Check("a condition that is not understood is explained", model.HasEditor && model.Editor.Error.Contains("body.title is"));
        rule.When = "body.title = Pen\nquery.v > 1"; rule.Status = "409 Conflict"; rule.Response.Text = "{\"why\": \"{{title}} {{v}}\"}"; await Settle(w); Page(w, "6b-rules", language, dark); await Click(w, "SaveApi");
        r = await Ask(u + "/orders?v=2", "{\"title\":\"Pen\"}"); Check("the conditional answer", !model.HasEditor && r.Code == 409 && r.Text.Contains("Pen 2") && (await Ask(u + "/orders?v=1", "{\"title\":\"Pen\"}")).Code == 500, r + model.Editor?.Error);
        Check("rules are saved", File.ReadAllText(Path.Combine(folder, "apis.json")).Contains("body.title"));

        // A contract
        var yaml = Path.Combine(folder, "shop.yaml"); File.WriteAllText(yaml, "openapi: 3.0.0\npaths:\n  /shops/{id}:\n    get: { security: [], responses: { '200': { description: x, content: { application/json: { example: { id: 1, open: true } } } } } }\n    trace: { responses: {} }\n  /orders:\n    post: { responses: { '200': { description: x } } }\n");
        model.PickOpen = () => Task.FromResult(yaml); await Click(w, "ImportContract"); await Until(() => model.HasDialog, "notes"); await Settle(w); Check("what is not used is said", model.Dialog.Text.Contains("TRACE"), model.Dialog.Title + model.Dialog.Text); await Click(w, "DialogCancel");
        Check("routes of a contract answer at once, and own ones stay", model.Apis.Count == 2 && (await Ask(u + "/shops/5")).Text.Contains("\"open\"") && model.Apis[0].Api.Rules.Count == 1); var exported = Path.Combine(folder, "my.postman.json"); model.PickSave = _ => Task.FromResult(exported);
        await Click(w, "ExportContract"); await Until(() => File.Exists(exported), "export"); Check("the export has every route", ApiContract.Mock.Load(exported).Find("GET", "/shops/{x}") != null && ApiContract.Mock.Load(exported).Find("POST", "/auth/login") != null);
        File.WriteAllText(yaml, "nothing"); await Click(w, "ImportContract"); await Until(() => model.HasDialog, "error"); await Settle(w); Check("a file that is no contract is explained", model.Dialog.Text.Contains("shop.yaml")); await Click(w, "DialogCancel"); var removing = model.DeleteApi(1); await Until(() => model.HasDialog, "delete"); model.Answer(true); await removing;

        // Scenarios
        r = await Ask(u + "/auth/login", sign); token = Field(r.Text, "access_token"); refresh = Field(r.Text, "refresh_token"); var play = model.Scenarios; card.Time.Unit = 1; await model.Apply(card);
        await Click(w, "TabScenarios"); Check("ready scenarios", play.Presets.Count == 7 && play.Target?.Id == id && !play.CanStart); await Click(w, "preset_refresh_fails"); Check("a ready scenario starts at once", play.Playing && play.Steps.Count == 2 && play.Steps[0].Now); Page(w, "6c-scenario", language, dark);
        r = await Ask(u + "/auth/login", sign); token = Field(r.Text, "access_token"); refresh = Field(r.Text, "refresh_token"); Check("the token ends, then the refresh fails", (await Ask(u + "/me", null, token)).Code == 401 && (await Ask(u + "/auth/refresh", "{\"refresh_token\":\"" + refresh + "\"}")).Code == 401);
        play.Tick(); await Settle(w); Check("the end is shown", play.State.Length > 20 && !play.Steps.Any(s => s.Now)); await Click(w, "StopScenario"); Check("a scenario can be stopped", !play.Playing);
        await Click(w, "AddStep"); play.Steps[2].On = "nothing"; await Click(w, "StartScenario"); Check("a wrong step is explained", play.HasError && !play.Playing); play.Steps[2].On = "GET /me"; play.Steps[2].Action = Array.IndexOf(FlutterAuthGen.ScenarioStep.Actions, "answer"); play.Steps[2].Status = "429 Too Many Requests";
        play.Up(play.Steps[2]); play.Up(play.Steps[1]); Check("steps can be moved", play.Steps[0].On == "GET /me" && play.Steps[0].Number == "1"); play.Remove(play.Steps[2]); play.Remove(play.Steps[1]); await Settle(w); await Click(w, "StartScenario"); r = await Ask(u + "/auth/login", sign); token = Field(r.Text, "access_token");
        Check("an own scenario", !play.HasError && (await Ask(u + "/me", null, token)).Code == 429 && (await Ask(u + "/me", null, token)).Code == 200, play.Error); Check("own steps are kept", new ServersModel(folder).Scenarios.Steps.Single().On == "GET /me"); await Click(w, "TabApis");

        // Data that changes
        await Click(w, "TabData"); Check("no data at first", model.Data.IsEmpty); await Click(w, "AddData"); await Click(w, "SaveData"); Check("a missing path of the data is explained", model.Data.HasEditor && model.Data.Editor.Error.Length > 5);
        await Type(w, "DataPath", "books"); await Click(w, "DataProtected"); await Type(w, "DataRequest", "{\"title\": \"x\"}"); Page(w, "6e-data-edit", language, dark); await Click(w, "SaveData");
        Check("data works on the running server at once", !model.Data.HasEditor && (await Ask(u + "/books")).Text.Contains("\"total\":2") && (await Ask(u + "/books", "{\"title\":\"Third\"}")).Code == 201 && (await Ask(u + "/books", "{}")).Code == 422);
        model.Data.Tick(); Check("the number of items is shown", model.Data.Rows.Single().Count.Contains("3"), model.Data.Rows[0].Count); Page(w, "6f-data", language, dark);
        await Click(w, "ResetData"); await Until(() => model.HasDialog, "reset"); await Settle(w); await Click(w, "DialogAccept"); await Settle(w); Check("reset", (await Ask(u + "/books")).Text.Contains("\"total\":2"));
        await Click(w, "AddLive"); await Click(w, "SaveLive"); Check("a missing path of the live connection is explained", model.Data.HasLive && model.Data.LiveEditor.Error.Length > 5); await Type(w, "LivePath", "events"); await Type(w, "LiveChanges", "books"); await Click(w, "LiveProtected"); await Click(w, "LiveChat"); Page(w, "6g-live-edit", language, dark); await Click(w, "SaveLive");
        using (var ws = new System.Net.WebSockets.ClientWebSocket())
        {
            async Task<string> Hear() { var b = new byte[4000]; var got = await ws.ReceiveAsync(b, new System.Threading.CancellationTokenSource(10000).Token); return System.Text.Encoding.UTF8.GetString(b, 0, got.Count); }
            await ws.ConnectAsync(new Uri(u.Replace("http://", "ws://") + "/events"), new System.Threading.CancellationTokenSource(10000).Token); Check("the first message arrives", (await Hear()).Contains("\"hello\"")); await Ask(u + "/books", "{\"title\":\"Fourth\"}"); Check("a change arrives", (await Hear()).Contains("books.created"));
            model.Data.Tick(); Check("the open connections are counted", model.Data.Live.Single().Count.Contains("1"), model.Data.Live[0].Count); Page(w, "6h-live", language, dark); await Click(w, "send_live_events"); await Type(w, "LiveText", "{\"id\":"); await Click(w, "SaveLive"); Check("wrong JSON is not sent", model.Data.HasLive && model.Data.LiveEditor.Error.Length > 5);
            await Type(w, "LiveName", "order"); await Type(w, "LiveText", "{\"id\":9}"); Page(w, "6i-live-send", language, dark); await Click(w, "SaveLive"); Check("a message from the window", !model.Data.HasLive && await Hear() == "{\"event\":\"order\",\"data\":{\"id\":9}}");
        }
        await Click(w, "delete_live_events"); await Until(() => model.HasDialog, "delete live"); await Settle(w); await Click(w, "DialogAccept"); await Until(() => model.Data.Live.Count == 0, "live gone"); Check("a deleted live path is gone", (r = await Ask(u + "/events")).Code is 401 or 404, r.Code + r.Text);
        await Click(w, "AddLive"); await Type(w, "LivePath", "events"); await Click(w, "SaveLive"); Check("live connections are saved", new ServersModel(folder).Data.Live.Single().Route == "/events");
        await Click(w, "EditRoles"); Check("an example of roles", model.Data.Editor.Seed.Good); var given = model.Data.Editor.Seed.Text; await Type(w, "DataSeed", "{\"Roles\": {\"a\": [\"*\"]}, \"DefaultRoles\": [\"b\"]}"); await Click(w, "SaveData"); Check("an unknown role is explained", model.Data.HasEditor && model.Data.Editor.Error.Contains("b")); await Type(w, "DataSeed", given); await Click(w, "SaveData"); await Click(w, "KeepData");
        Check("data and roles are saved", new ServersModel(folder).Data is { Keep: true } again && again.Rows.Count == 1 && !again.RolesText.Equals(new ServersModel(Path.Combine(folder, "empty")).Data.RolesText)); model.Data.Keep = false; await Click(w, "TabApis");

        // The language changes while the server goes on
        var next = await OtherLanguage<MainWindow>(w);
        Check("the language changes and the server goes on", next.FlowDirection != w.FlowDirection && (await Ask(u + "/auth/login", sign)).Code == 200 && model.Cards.First(c => c.Id == "jwt").Title != (language == "ar" ? "JWT \u0628\u062F\u0648\u0646 \u062A\u062D\u062F\u064A\u062B" : "") && Regex.IsMatch(model.Cards.First(c => c.Id == "otp").Description, "[\u0600-\u06FF]") == (language == "en"));
        w = (MainWindow)next; model.Copy = s => { copied = s; return Task.CompletedTask; };
        await Click(w, "delete_api_0"); Check("deleting asks first", model.HasDialog && model.Apis.Count == 1); await Click(w, "DialogAccept"); await Until(() => model.Apis.Count == 0, "delete"); Check("a deleted route is gone", (await Ask(u + "/orders", "{}")).Code != 500);
        model.Tab = 0; await Settle(w); await Click(w, "start_" + id); Check("stop closes the port", (await Ask(u + "/me")).Code == 0 && model.Running.Count == 0);
        // One file for each project
        model.Tab = 0; await Settle(w); var shop = Path.Combine(folder, "shop.json"); var blog = Path.Combine(folder, "blog.json"); model.PickSave = _ => Task.FromResult(shop); await Click(w, "SaveProject");
        Check("a project file is written and named", model.HasProject && model.ProjectText.Contains("shop.json") && File.ReadAllText(shop).Contains("\"Kind\": \"jwt_refresh\"") && !File.ReadAllText(shop).Contains("access_token"), File.ReadAllText(shop));
        File.WriteAllText(blog, "{\"Servers\": [{\"Kind\": \"jwt\", \"Port\": " + port + "}], \"Apis\": [{\"Method\": \"GET\", \"Path\": \"posts\", \"Protected\": false, \"Responses\": {\"200\": [{\"id\": 1}]}}]}"); model.PickOpen = () => Task.FromResult(blog);
        await Click(w, "OpenProject"); await Until(() => model.Apis.Count == 1, "project"); Check("another project has its own routes", model.Apis[0].Route == "/posts"); Page(w, "6d-project", Lang.Code, dark);
        await Click(w, "start_jwt"); await Click(w, "StartButton"); Check("and its own server settings", (await Ask(u + "/posts")).Text == "[{\"id\":1}]"); model.PickOpen = () => Task.FromResult(shop);
        await Click(w, "OpenProject"); await Until(() => model.HasDialog, "question"); await Settle(w); Check("running servers stop only after a question", model.Running.Count == 1); await Click(w, "DialogAccept"); await Until(() => model.ProjectText.Contains("shop"), "first project"); Check("the first project is unchanged", model.Running.Count == 0 && model.Apis.Count == 0);
        Check("the project is opened again next time", new ServersModel(folder).ProjectPath == shop); File.WriteAllText(blog, "{\"Servers\": 5}"); model.PickOpen = () => Task.FromResult(blog); await Click(w, "OpenProject"); await Until(() => model.HasDialog, "damaged"); await Settle(w); await Click(w, "DialogCancel"); Check("a damaged project is explained and nothing changes", model.ProjectPath == shop);
        File.WriteAllText(Path.Combine(folder, "app.txt"), folder); Check("the app of the generator is not taken for a project file", new ServersModel(folder).ProjectPath == shop && !File.ReadAllText(Path.Combine(folder, "project.txt")).Contains("app.txt"));
        await Click(w, "CloseProject"); await Until(() => !model.HasProject, "close"); await Settle(w);

        await Click(w, "start_" + id); await Click(w, "SectionSettings"); Check("the last settings are remembered", Get<TextBox>(w, "Port").Text == port + "" && model.Setup.Time.Text == "2");
        w.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null); await Settle(w); Check("Escape closes the settings", !model.HasSetup);
        await Click(w, "start_" + id); w.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null); await Settle(w); Check("Enter starts the server", model.Running.Count == 1);
        await Click(w, "start_otp"); Check("only the fields of this kind are shown", model.Setup.HasCode && !model.Setup.HasRegister); await Click(w, "SectionSettings"); await Type(w, "Port", port + ""); await Click(w, "StartButton"); Check("a busy port is explained", model.Setup?.Error.Contains(port + "") == true); await Click(w, "CancelButton");
        w.Width = 980; w.Height = 600; await Settle(w); Lang.Use(language); Page(w, "7-small", language == "ar" ? "en" : "ar", dark);
        w.Close(); await Settle(w); Check("closing the window stops the servers", (await Ask(u + "/me")).Code == 0);
        File.WriteAllText(Path.Combine(folder, "servers.json"), "{broken"); Check("damaged settings give a message and no crash", new ServersModel(folder).Cards.Count == 8);
    }
}
