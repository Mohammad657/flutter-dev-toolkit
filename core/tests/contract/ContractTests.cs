using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using ApiContract;
using FlutterAuthGen;
using Field = ApiContract.Field;

/// <summary>Arguments: work-folder. Reading, writing, mock routes and comparing, with real requests to a local server.</summary>
static class ContractTests
{
    static int passed, failed;
    static void Check(string name, bool ok, object info = null) { if (ok) passed++; else failed++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (ok ? "" : "   " + info)); }
    static string Error(Action a) { try { a(); return ""; } catch (InputException e) { return e.Message; } }
    static int FreePort() { var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var p = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); return p; }
    /// <summary>Everything that must survive writing and reading.</summary>
    static string Picture(Contract c) { return string.Join("\n", c.Operations.OrderBy(o => o.Shape).Select(o => o.Shape + " " + o.Secured + " " + string.Join(",", o.Parameters.Select(p => p.In + "." + p.Name + ":" + p.Field.Type + p.Required).OrderBy(x => x)) + " " + o.BodyType + Draw(o.Body, 0) + " " + string.Join(" ", o.Answers.Select(a => a.Key + Draw(a.Value.Body, 0))))); }
    static string Draw(Field f, int depth) { return f == null ? "-" : depth > 5 ? "…" : f.Type + (f.Nullable ? "?" : "") + (f.Format.Length > 0 ? "/" + f.Format : "") + (f.Items != null ? "[" + Draw(f.Items, depth + 1) + "]" : "") + (f.Properties.Count > 0 ? "{" + string.Join(",", f.Properties.Select(p => p.Name + (p.Required ? "!" : "") + Draw(p.Field, depth + 1))) + "}" : ""); }

    static async Task<int> Main(string[] a)
    {
        var work = Path.GetFullPath(a[0]); if (Directory.Exists(work)) Directory.Delete(work, true); Directory.CreateDirectory(work); Lang.Use("en");
        var file = Path.Combine(AppContext.BaseDirectory, "shop.yaml"); var shop = Reader.Load(file);

        Check("title, version and address", shop.Title == "Shop" && shop.Version == "2.0" && shop.BaseUrl == "https://api.shop.test/v1", shop.BaseUrl);
        Check("all requests", shop.Operations.Count == 7, string.Join("; ", shop.Operations));
        var get = shop.Find("GET", "/products"); var product = get.Answers[200].Body.Find("data").Field.Items;
        Check("a parameter of the path that is a reference", get.Parameters.Single().Name == "page" && get.Parameters[0].Field.Type == "integer"); Check("security for all, and none for one", !get.Secured && shop.Find("POST", "/products").Secured);
        Check("allOf is joined", string.Join(",", product.Properties.Select(p => p.Name)) == "title,price,note,id,category,state,made" && product.Find("id").Required && product.Find("title").Required && !product.Find("note").Required);
        Check("a type inside itself", product.Find("category").Field.Find("parent").Field == product.Find("category").Field); Check("a type list with null", get.Answers[200].Body.Find("next").Field is { Nullable: true, Type: "string" });
        Check("default and 4XX", get.Answers.ContainsKey(500) && shop.Find("POST", "/products").Answers.ContainsKey(400));
        Check("what is not supported is said", new[] { "TRACE", "other.yaml", "application/xml" }.All(x => shop.Notes.Any(n => n.Contains(x))) && shop.Notes.Count == 3, string.Join("; ", shop.Notes));
        var example = System.Text.Json.JsonSerializer.Serialize(Examples.Of(get.Answers[200].Body)); Check("an example ends although a type contains itself", example.Contains("\"title\":\"Pen\"") && example.Length < 600, example);

        foreach (var format in Writer.Formats)
        {
            var text = Writer.Write(shop, format); var again = Reader.Read(text, format);
            if (format == "postman") Check("postman: requests, fields and statuses stay", again.Operations.Count == 7 && again.Operations.All(o => shop.Find(o.Method, o.Path) is { } x && x.Secured == o.Secured && x.Answers.Keys.SequenceEqual(o.Answers.Keys) && x.BodyType == o.BodyType) && again.Find("POST", "/products").Body.Properties.Count == 3 && again.BaseUrl == shop.BaseUrl, string.Join("; ", again.Notes) + again.BaseUrl);
            else Check(format + ": paths, fields and types stay", Picture(again) == Picture(shop), "\n" + Picture(shop) + "\n\n" + Picture(again));
            Check(format + ": writing twice gives the same", Writer.Write(Reader.Read(Writer.Write(again, format), format), format) == Writer.Write(again, format));
        }
        Check("the text is really Swagger 2", Writer.Write(shop, "swagger").Contains("\"swagger\": \"2.0\"") && Writer.Write(shop, "swagger").Contains("\"host\": \"api.shop.test\"") && !Writer.Write(shop, "swagger").Contains("requestBody"));

        var postman = Reader.Read("""{"info":{"name":"P","schema":"v2.1.0"},"variable":[{"key":"host","value":"http://x.test"}],"auth":{"type":"bearer"},"item":[{"name":"F","item":[{"name":"One","request":{"method":"PUT","header":[{"key":"X-Lang","value":"ar"}],"url":{"raw":"{{host}}/a/:id?q=2","path":["a",":id"],"query":[{"key":"q","value":"2"},{"key":"off","value":"1","disabled":true}],"variable":[{"key":"id","value":"5"}]},"body":{"mode":"raw","raw":"{\"n\": {{num}}, \"list\":[{\"a\":1},{\"a\":2,\"b\":\"x\"}]}"}},"response":[{"name":"ok","code":201,"body":"{\"id\":1}"}]}]},{"name":"S","request":"http://x.test/plain"},{"name":"X","event":[],"request":{"method":"PATCH","url":"{{host}}/x","auth":{"type":"noauth"},"body":{"mode":"graphql"}}}]}""", "p");
        var one = postman.Find("PUT", "/a/{id}"); Check("postman details", one is { Secured: true, Tag: "F" } && one.Parameters.Count == 3 && one.Parameters.All(p => p.Name != "off") && one.Answers.ContainsKey(201) && postman.BaseUrl == "http://x.test", string.Join(",", postman.Operations));
        var items = one.Body.Find("list").Field.Items; Check("all items of an example count", items.Find("a").Required && !items.Find("b").Required && one.Body.Find("n").Field.Nullable); Check("postman: a short request and what is missing", postman.Find("GET", "/plain") != null && !postman.Find("PATCH", "/x").Secured && postman.Notes.Any(n => n.Contains("graphql")));
        Check("clear errors", Error(() => Reader.Read("{}", "x")).Length > 5 && Error(() => Reader.Read("a: [1", "x.yaml")).Contains("line") && Error(() => Reader.Read("hello", "x")).Length > 5 && Error(() => Reader.Read("{\"openapi\":\"3.0.0\",\"paths\":{}}", "x")).Length > 5);
        Check("a reference that only points to itself", Reader.Read("""{"openapi":"3.0.0","paths":{"/a":{"get":{"responses":{"200":{"content":{"application/json":{"schema":{"$ref":"#/components/schemas/A"}}}}}}}},"components":{"schemas":{"A":{"$ref":"#/components/schemas/A"}}}}""", "x").Notes.Count > 0);

        // Mock routes in a project file
        var place = Path.Combine(work, "servers.json"); var project = new ServersFile(); var numbers = Mock.AddTo(project, shop, false); project.Servers[0].Port = FreePort(); project.Save(place); project = ServersFile.Load(place);
        Check("routes without the one for signing in", numbers == (6, 0, 0) && project.Servers.Single().Kind == "jwt" && !project.Apis.Any(x => x.Route.Contains("login")), numbers + project.Servers[0].Kind);
        project.Apis[0].Status = 500; Check("a second import keeps changes", Mock.AddTo(project, shop, false) == (0, 0, 6) && project.Apis[0].Status == 500 && Mock.AddTo(project, shop, true) == (0, 6, 0) && project.Apis[0].Status == 200);
        var config = project.Servers[0]; config.Apis = project.Apis; var server = new AuthServer(config, _ => { }); server.Start(); var url = "http://localhost:" + config.Port;
        using var http = new System.Net.Http.HttpClient(); async Task<string> Post(string path, string body, string token = null) { using var m = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, url + path) { Content = new System.Net.Http.StringContent(body, null, "application/json") }; if (token != null) m.Headers.Add("Authorization", "Bearer " + token); using var r = await http.SendAsync(m); return (int)r.StatusCode + " " + await r.Content.ReadAsStringAsync(); }
        var login = await Post("/auth/login", "{\"email\":\"user@example.com\",\"password\":\"secret123\"}"); var key = System.Text.RegularExpressions.Regex.Match(login, "\"token\":\"([^\"]+)").Groups[1].Value;
        Check("the mock checks what is needed only", (await Post("/products", "{\"title\":\"A\",\"price\":3}", key)).StartsWith("201") && (await Post("/products", "{\"title\":\"A\"}", key)).StartsWith("422"));

        // The mock is the backend here
        var auth = new Dictionary<string, string> { ["Authorization"] = "Bearer " + key }; var result = await new Probe(shop, url, auth).Run(false, null, default);
        Check("the mock fits its contract", result.Where(r => r.Skipped.Length == 0).All(r => r.Ok) && result.Count(r => r.Skipped.Length > 0) == 4, string.Join("; ", result.SelectMany(r => r.Differences)));
        Check("the id comes from the list", result.Single(r => r.Operation.Path.Contains("product-id") && r.Operation.Method == "GET").Url.EndsWith("/products/1"), result.Last(r => r.Url.Length > 0).Url);
        Check("without a token", (await new Probe(shop, url).Run(false, null, default)).Any(r => r.Status == 401 && !r.Ok));
        Check("a missing sign-in is not a difference", Obstacle.Of(await new Probe(shop, url).Run(false, null, default)) == Obstacle.SignIn && Obstacle.Of(result) == "");
        var seen = 0; server.Seen = e => { if (e.Method != "GET") Interlocked.Increment(ref seen); }; await new Probe(shop, url, auth).Run(false, null, default); var before = seen; await new Probe(shop, url, auth).Run(true, null, default); Check("nothing is changed without permission", before == 0 && seen > 1, before + " " + seen);
        project.Apis.First(x => x.Shape == "GET /products").Responses["200"] = "{\"data\":[{\"id\":\"7\",\"title\":null,\"price\":1,\"state\":\"broken\",\"extra\":1}]}"; server.SetApis(project.Apis);
        var bad = (await new Probe(shop, url, auth).Run(false, null, default)).First(r => r.Operation.Shape == "GET /products").Differences; Check("wrong answers are found", new[] { "data[].id", "data[].title", "data[].state" }.All(x => bad.Any(d => d.Breaking && d.Where == "200." + x)) && bad.Any(d => !d.Breaking && d.Where.EndsWith("extra")), string.Join("; ", bad));
        server.Stop(); Check("a backend that is off", (await new Probe(shop, url).Run(false, null, default)).Where(r => r.Skipped.Length == 0).All(r => !r.Ok && r.Status == 0));
        Check("a backend that is off is not a difference", Obstacle.Of(await new Probe(shop, url).Run(false, null, default)) == Obstacle.Offline);

        // Data from a contract
        var live = new ServersFile { DataFile = "data.db" }; Mock.AddTo(live, shop, false, "jwt", true); live.Servers[0].Port = FreePort(); var livePlace = Path.Combine(work, "live.json"); live.Save(livePlace); live = ServersFile.Load(livePlace); var goods = live.Collections.Single();
        var examples = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(examples, "examples"))) examples = Path.GetDirectoryName(examples); examples = Path.Combine(examples, "examples"); var feed = new ServersFile(); Mock.AddTo(feed, Mock.Load(Path.Combine(examples, "feed-api.yaml")), false, "jwt", true); Check("a cursor stays a cursor", feed.Collections.Single(x => x.Path == "posts") is { Cursor: "cursor", Next: "meta.next_cursor" } && feed.Collections.Single(x => x.Path == "events") is { Cursor: "starting_after", Next: "" });
        Check("a list with items becomes data", goods is { Path: "products", Wrap: "data", WrapItem: "", IdField: "id" } && goods.Items().Count == 3 && !live.Apis.Any(x => x.Route.StartsWith("/products")) && live.Apis.Any(x => x.Route == "/photos"), string.Join(",", live.Apis.Select(x => x.Shape)));
        var ready = live.Ready()[0]; Check("the file of the data is next to the project", ready.DataFile == Path.Combine(work, "data.db")); var real = new AuthServer(ready, _ => { }); real.Start(); url = "http://localhost:" + ready.Port;
        key = System.Text.RegularExpressions.Regex.Match(await Post("/auth/login", "{\"email\":\"user@example.com\",\"password\":\"secret123\"}"), "\"token\":\"([^\"]+)").Groups[1].Value;
        var made = await Post("/products", "{\"title\":\"A\",\"price\":3}", key); Check("a new item is kept", made.StartsWith("201") && (await http.GetStringAsync(url + "/products")).Contains("\"title\":\"A\""), made);
        var fits = await new Probe(shop, url, new Dictionary<string, string> { ["Authorization"] = "Bearer " + key }).Run(false, null, default); Check("the data fits the contract", fits.Where(r => r.Skipped.Length == 0 && !r.Operation.Path.Contains("outside")).All(r => r.Ok), string.Join("; ", fits.SelectMany(r => r.Differences)));
        real.Stop(); var second = new AuthServer(ready, _ => { }); Check("the file has it after a restart", second.Count("products") == 4); second.ResetData(); Check("and three after a reset", second.Count("products") == 3); second.Stop();
        File.WriteAllText(Path.Combine(work, "no.db"), "this is not a database, and it is long enough to be read as one ................................................................................................"); ready.DataFile = Path.Combine(work, "no.db"); Check("a file that is no database is explained", Error(() => new AuthServer(ready, _ => { })).Contains("no.db"));

        Check("equal contracts", Compare.Contracts(shop, Reader.Load(file)).Count == 0);
        var changed = File.ReadAllText(file).Replace("required: [title, price]", "required: [title, price, note]").Replace("id: { type: integer }", "id: { type: string }").Replace("delete: { responses", "patch: { responses").Replace("name: page, in: query", "name: page, required: true, in: query"); var differences = Compare.Contracts(shop, Reader.Read(changed, "x.yaml"));
        Check("changes that break an app", differences.Any(d => d.Breaking && d.Operation.StartsWith("DELETE")) && differences.Any(d => d.Breaking && d.Where == "200.data[].id") && !differences.Any(d => d.Breaking && d.Operation.StartsWith("PATCH")), string.Join("; ", differences));
        Check("a field that the backend now needs", Compare.Contracts(Reader.Read(changed.Replace("note: { type: string }", "x: { type: string }").Replace(", note]", "]"), "a.yaml"), Reader.Read(changed, "b.yaml")).Any(d => d.Breaking && d.Where == "body.note"));
        foreach (var k in AuthKind.All) { var c = Reader.Read(new AuthServer(ServersFile.ReadConfig(k, new()), _ => { }).OpenApiText(), k.Id); Check("the contract of the server " + k.Id, c.Notes.Count == 0 && c.Operations.Count >= 3, string.Join("; ", c.Notes)); }
        Console.WriteLine("\n" + passed + " passed, " + failed + " failed"); return failed;
    }
}
