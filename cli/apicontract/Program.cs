using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ApiContract;
using FlutterAuthGen;

static class Program
{
    const string Help = """
        apicontract - reads the description of an API and compares it with the real one

          apicontract show <contract>                              the requests in it, and what was not understood
          apicontract convert <contract> --to <format> --out <file>
                                                                   format: openapi, swagger or postman
          apicontract mock <contract> --project <servers.json> [--kind <kind>] [--data] [--replace]
                                                                   makes the routes for "authserver --project". Routes that exist stay, unless --replace is given.
                                                                   --data: lists that POST, PUT, PATCH and DELETE really change
          apicontract features <contract> --app <flutter project> --out <file> [--only <feature,...>]
                                                                   makes the list for "authgen feature": models, requests and pages for an app of the generator
          apicontract compare <contract> <real contract>           what an app made for the first one would miss in the second one
          apicontract check <contract> --url <address> [--token-env <name>] [--api-key-env <header>=<name>] [--changes]
                                                                   sends requests to a backend and compares the answers. Only GET, unless --changes is given

        A contract is OpenAPI 3, Swagger 2 (JSON or YAML), a Postman 2 collection, or a project file of authserver. compare also takes an https address.
        Tokens are read from variables, so that they are not in the history of the terminal. They are never shown.
        Exit codes: 0 done and equal, 1 failed, 2 wrong usage, 3 differences that can break an app.
        """;

    class Usage : Exception { public Usage(string m) : base(m) { } }

    static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (args.Length == 0 || args[0] is "help" or "--help" or "-h") { Console.WriteLine(Help); return args.Length == 0 ? 2 : 0; }
        using var stop = new CancellationTokenSource(); Console.CancelKeyPress += (s, e) => { if (!stop.IsCancellationRequested) { e.Cancel = true; stop.Cancel(); } };
        try
        {
            var rest = new List<string>(); var options = new Dictionary<string, string>();
            for (var i = 1; i < args.Length; i++)
                if (args[i] is "--replace" or "--changes" or "--data") options[args[i]] = "";
                else if (args[i].StartsWith("--")) { var name = args[i]; if (++i == args.Length) throw new Usage(name + " needs a value."); options[name] = args[i]; }
                else rest.Add(args[i]);
            string Need(string name) => options.GetValueOrDefault(name) ?? throw new Usage(name + " is missing.");
            void Expect(int count, params string[] known) { if (rest.Count != count) throw new Usage(args[0] + " needs " + count + (count == 1 ? " contract." : " contracts.")); if (options.Keys.FirstOrDefault(k => !known.Contains(k)) is { } wrong) throw new Usage("Unknown option: " + wrong); }
            switch (args[0])
            {
                case "show": Expect(1); Show(Mock.Load(rest[0])); return 0;
                case "convert": Expect(1, "--to", "--out"); return Convert(Mock.Load(rest[0]), Need("--to"), Need("--out"));
                case "mock": Expect(1, "--project", "--kind", "--replace", "--data"); return Make(Mock.Load(rest[0]), Need("--project"), options);
                case "features": Expect(1, "--app", "--out", "--only"); return MakeFeatures(Mock.Load(rest[0]), Need("--app"), Need("--out"), options.GetValueOrDefault("--only"));
                case "compare": Expect(2); return Differences(Compare.Contracts(Mock.Load(rest[0]), await Real(rest[1], stop.Token)));
                case "check": Expect(1, "--url", "--token-env", "--api-key-env", "--changes"); return await Check(Mock.Load(rest[0]), Need("--url"), options, stop.Token);
                default: throw new Usage("Unknown command: " + args[0]);
            }
        }
        catch (Usage e) { Console.Error.WriteLine(e.Message + "\nRun \"apicontract help\"."); return 2; }
        catch (OperationCanceledException) { Console.Error.WriteLine("Canceled."); return 1; }
        catch (Exception e) when (e is InputException or IOException or UnauthorizedAccessException or HttpRequestException or ArgumentException or InvalidOperationException) { Console.Error.WriteLine(e.Message); return 1; }
    }

    static async Task<Contract> Real(string place, CancellationToken ct)
    {
        if (!place.StartsWith("http://") && !place.StartsWith("https://")) return Mock.Load(place);
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) }; return Reader.Read(await http.GetStringAsync(place, ct), new Uri(place).Host);
    }

    static void Notes(Contract c) { foreach (var n in c.Notes) Console.WriteLine("! " + n); }

    static void Show(Contract c)
    {
        Console.WriteLine(c.Title + " " + c.Version + "   " + c.BaseUrl + "\n" + Lang.T("المصادقة: ") + (c.Security.Count == 0 ? "-" : string.Join(", ", c.Security.Select(s => s.Kind).Distinct())) + "\n");
        foreach (var o in c.Operations) Console.WriteLine((o.Secured ? "* " : "  ") + o.Method.PadRight(7) + o.Path.PadRight(40) + " " + string.Join(", ", o.Answers.Keys) + (o.Answers.Values.First().Body is { } b ? "   " + b : ""));
        Console.WriteLine("\n" + c.Operations.Count + Lang.T(" طلب. العلامة * تعني أنه محمي.")); Notes(c);
    }

    static int Convert(Contract c, string format, string file)
    {
        if (!Writer.Formats.Contains(format)) throw new Usage("Unknown format: " + format);
        if (File.Exists(file)) throw new InputException(Lang.T("الملف موجود، ولن أكتب فوقه: ") + file);
        File.WriteAllText(file, Writer.Write(c, format), new UTF8Encoding(false)); Console.WriteLine(file + "   " + c.Operations.Count); Notes(c); return 0;
    }

    static int MakeFeatures(Contract c, string app, string file, string only)
    {
        if (File.Exists(file)) throw new InputException("The file exists: " + file);
        var wanted = only?.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList(); var all = Generate.Requests(c, Path.GetFullPath(app)); if (wanted != null) all = all.Where(r => wanted.Contains(r.Config.Feature)).ToList();
        foreach (var f in all.GroupBy(r => r.Config.Feature)) { Console.WriteLine(f.Key); foreach (var r in f) Console.WriteLine((r.Ready ? "  + " : "  - ") + r.Operation + (r.Known ? "  " + Lang.T("موجود في التطبيق، أو من طلبات الدخول.") : r.Problem.Length > 0 ? "  " + r.Problem : "")); }
        var ready = all.Where(r => r.Ready).Select(r => r.Config).ToList(); if (ready.Count == 0) throw new InputException(Lang.T("لا يوجد طلب جديد لإضافته."));
        File.WriteAllText(file, new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(ready)); Console.WriteLine("\n" + ready.Count + " -> " + file); return 0;
    }

    static int Make(Contract c, string file, Dictionary<string, string> options)
    {
        var project = File.Exists(file) ? ServersFile.Load(file) : new ServersFile();
        var (added, changed, kept) = Mock.AddTo(project, c, options.ContainsKey("--replace"), options.GetValueOrDefault("--kind"), options.ContainsKey("--data")); project.Save(file);
        Console.WriteLine(file + "\n  " + Lang.T("جديد: ") + added + Lang.T("، مستبدل: ") + changed + Lang.T("، باقٍ كما كان: ") + kept + "\n\nauthserver --project \"" + file + "\""); Notes(c); return 0;
    }

    static int Differences(List<Difference> list)
    {
        foreach (var g in list.GroupBy(d => d.Operation)) { Console.WriteLine(g.Key); foreach (var d in g) Console.WriteLine((d.Breaking ? "  ✕ " : "  · ") + (d.Where.Length > 0 ? d.Where + ": " : "") + d.Text); }
        var bad = list.Count(d => d.Breaking); Console.WriteLine((list.Count > 0 ? "\n" : "") + (bad == 0 ? Lang.T("لا يوجد فرق يكسر التطبيق.") : Lang.T("فروق قد تكسر التطبيق: ") + bad) + (list.Count > bad ? "  " + Lang.T("ملاحظات: ") + (list.Count - bad) : ""));
        return bad > 0 ? 3 : 0;
    }

    static async Task<int> Check(Contract c, string url, Dictionary<string, string> options, CancellationToken ct)
    {
        static string Secret(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : throw new InputException(Lang.T("المتغير فارغ أو غير موجود: ") + name);
        var headers = new Dictionary<string, string>(); if (options.TryGetValue("--token-env", out var t)) headers["Authorization"] = "Bearer " + Secret(t);
        if (options.TryGetValue("--api-key-env", out var k)) { var at = k.IndexOf('='); if (at < 1) throw new Usage("Write --api-key-env X-API-Key=NAME."); headers[k.Substring(0, at)] = Secret(k.Substring(at + 1)); }
        var all = new List<Difference>(); var skipped = 0;
        var answers = await new Probe(c, url, headers).Run(options.ContainsKey("--changes"), r =>
        {
            if (r.Skipped.Length > 0) { skipped++; Console.WriteLine("-   " + r.Operation + "   " + r.Skipped); return; }
            Console.WriteLine((r.Ok ? "ok  " : "✕   ") + r.Operation + "   " + (r.Status == 0 ? "" : r.Status + "   ") + r.Milliseconds + " ms"); all.AddRange(r.Differences);
            foreach (var d in r.Differences) Console.WriteLine((d.Breaking ? "      ✕ " : "      · ") + (d.Where.Length > 0 ? d.Where + ": " : "") + d.Text);
        }, ct);
        var obstacle = Obstacle.Of(answers); if (obstacle.Length > 0) { Console.WriteLine("\n" + Obstacle.Text(obstacle)); return obstacle == Obstacle.Offline ? 1 : 3; }
        var bad = all.Count(d => d.Breaking); Console.WriteLine("\n" + (bad == 0 ? Lang.T("الردود التي وصلت تطابق العقد.") : Lang.T("فروق قد تكسر التطبيق: ") + bad) + (skipped > 0 ? "  " + Lang.T("لم تُفحص: ") + skipped : "")); return bad > 0 ? 3 : 0;
    }
}
