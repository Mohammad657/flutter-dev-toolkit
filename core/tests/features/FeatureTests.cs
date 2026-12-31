using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ApiContract;
using FlutterAuthGen;

/// <summary>Several requests from a contract in one addition: the diff, the links between pages, writing and undo. Whether the Dart code works is tried with a real Flutter, see test-flutter.ps1.</summary>
static class FeatureTests
{
    static int passed, failed; static string work;
    static void Check(string name, bool ok, object info = null) { if (ok) passed++; else failed++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (ok ? "" : "   " + info)); }
    static string Error(Action a) { try { a(); return ""; } catch (InputException e) { return e.Message; } }
    static Dictionary<string, string> Sums(string root) => Directory.GetFiles(root, "*", SearchOption.AllDirectories).ToDictionary(f => Path.GetRelativePath(root, f).Replace('\\', '/'), f => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f))));
    static bool Same(Dictionary<string, string> a, Dictionary<string, string> b) => a.Count == b.Count && a.All(x => b.GetValueOrDefault(x.Key) == x.Value);
    static string At(string root, string path) => File.ReadAllText(Os.Join(root, path));

    static string Project(string name)
    {
        var c = new GenConfig { ProjectName = name, OutputDir = work, Language = "en", BaseUrl = "http://10.0.2.2:8001/", SignInPath = "auth/login", SignInRequest = "{\"email\":\"a@b.c\",\"password\":\"x\"}", SignInResponse = "{\"access_token\":\"a\",\"user\":{\"id\":1}}" };
        Generator.Preview(c, _ => { }); var root = Path.Combine(work, name); File.WriteAllText(Path.Combine(root, "pubspec.yaml"), "name: " + name + "\nenvironment:\n  sdk: ^3.14.0\n\ndependencies:\n  dio: ^5.0.0\n  flutter:\n    sdk: flutter\n"); File.WriteAllText(Path.Combine(root, "pubspec.lock"), "old"); return root;
    }

    /// <summary>Applies a unified diff in the simplest way, to see that it says the truth.</summary>
    static string Patch(string before, string diff)
    {
        var a = before.Length == 0 ? new List<string>() : before.TrimEnd('\n').Split('\n').ToList(); var result = new List<string>(); var at = 0;
        foreach (var line in diff.TrimEnd('\n').Split('\n').Skip(2))
        {
            var m = Regex.Match(line, @"^@@ -(\d+),(\d+) \+(\d+),(\d+) @@$");
            if (m.Success) { var from = int.Parse(m.Groups[1].Value) - (m.Groups[2].Value == "0" ? 0 : 1); while (at < from) result.Add(a[at++]); if (result.Count != int.Parse(m.Groups[3].Value) - (m.Groups[4].Value == "0" ? 0 : 1)) return "wrong numbers: " + line; }
            else if (line[0] == '+') result.Add(line[1..]);
            else { if (a[at] != line[1..]) return "wrong line: " + line; if (line[0] == ' ') result.Add(a[at]); at++; }
        }
        while (at < a.Count) result.Add(a[at++]); return string.Join("\n", result) + "\n";
    }

    static int Main(string[] args)
    {
        Lang.Use("en"); work = Path.GetFullPath(args[0]); Directory.CreateDirectory(work); Environment.SetEnvironmentVariable("LOCALAPPDATA", Path.Combine(work, "account")); var examples = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(examples, "examples"))) examples = Path.GetDirectoryName(examples);
        var random = new Random(7); var bad = 0;
        for (var i = 0; i < 400; i++) { string T() => string.Concat(Enumerable.Range(0, random.Next(0, 40)).Select(_ => "abcde"[random.Next(5)] + "\n")); var a = T(); var b = T(); if (a == b) continue; if ((Patch(a, "x\nx\n" + LineDiff.Text(a, b)) is var p ? p : "") != (b.Length == 0 ? "\n" : b)) bad++; }
        Check("400 diffs of random texts give the new text", bad == 0, bad); Check("no diff of equal texts", LineDiff.Text("a\nb\n", "a\nb\n") == "");

        var root = Project("shop"); var contract = Mock.Load(Path.Combine(examples, "examples", "shop-api.yaml")); var requests = Generate.Requests(contract, root);
        Check("every request is there, without the one for signing in", requests.Count == 10 && requests.Count(r => r.Ready) == 9 && requests.Single(r => r.Known).Operation.Path == "/auth/login" && requests.Where(r => r.Ready).Select(r => r.Config.Feature).Distinct().SequenceEqual(new[] { "products", "orders" }));
        var list = requests.First(r => r.Operation.ToString() == "GET /products").Config; Check("parameters", list.Path == "products?page=1&limit=20&q=&sort=&price_gte=" && list.Choices["sort"].SequenceEqual(new[] { "title", "price", "-price" }), list.Path);
        Check("files and optional fields", requests.Single(r => r.Config.Download).Operation.Path == "/orders/{id}/invoice" && requests.Any(r => r.Config.Request.Contains("@file")) && requests.First(r => r.Operation.ToString() == "POST /orders").Config.Optional.Single() == "note");

        // One file with the line ends of Windows
        var router = Os.Join(root, "lib/app/router.dart"); File.WriteAllText(router, File.ReadAllText(router).Replace("\n", "\r\n")); var before = Sums(root);
        var plan = Features.Plan(requests.Where(r => r.Ready).Select(r => r.Config)); Check("planning writes nothing", Same(before, Sums(root)));
        Check("the diff has every file", Regex.Matches(plan.Diff(), @"^\+\+\+ b/", RegexOptions.Multiline).Count == plan.Created.Count + plan.Changed.Count && plan.Changed.All(f => Patch(At(root, f.Key).Replace("\r\n", "\n"), plan.Diff(f.Key)) == f.Value.Replace("\r\n", "\n")) && plan.Created.All(f => Patch("", plan.Diff(f.Key)) == f.Value));
        Check("line ends stay", plan.Changed["lib/app/router.dart"].Replace("\r\n", "").IndexOf('\n') < 0 && !plan.Changed["lib/app/injection.dart"].Contains('\r'));
        var page = plan.Created["lib/features/products/presentation/pages/get_products_page.dart"]; Check("the list searches, filters, opens and adds", new[] { "_search", "DropdownButtonFormField", "widget.onOpen(item)", "widget.onCreate()", "PagedTail" }.All(page.Contains));
        Check("the item edits and deletes", new[] { "widget.onEdit(data)", "DeleteProductCubit", "PopScope" }.All(plan.Created["lib/features/products/presentation/pages/get_product_page.dart"].Contains) && plan.Created["lib/features/products/presentation/pages/update_product_page.dart"].Contains("widget.initial?.title"));
        Check("a list without parameters stays simple", plan.Created["lib/features/orders/presentation/pages/get_orders_page.dart"].Contains("RequestState<List<Order>>"));
        Check("packages", plan.Changed["pubspec.yaml"].Contains("  file_selector: ^1.") && plan.Changed["pubspec.yaml"].Contains("  path_provider: ^2.") && Regex.Matches(plan.Changed["pubspec.yaml"], "^dependencies:", RegexOptions.Multiline).Count == 1);

        // A file that changes between the preview and writing
        File.AppendAllText(router, "// mine\r\n"); var touched = Sums(root); Check("a file that changed after the preview stops it", Error(() => plan.Apply("", _ => { }, new Runner(_ => { }))).Contains("router.dart") && Same(touched, Sums(root)) && FeatureChange.For(root).Count == 0);
        plan = Features.Plan(requests.Where(r => r.Ready).Select(r => r.Config)); plan.Apply("", _ => { }, new Runner(_ => { })); Check("the files are written", plan.Created.All(f => At(root, f.Key) == f.Value) && At(root, "lib/app/router.dart").Contains("// mine"));
        requests = Generate.Requests(contract, root); Check("the same contract again has nothing new", !requests.Any(r => r.Ready), string.Join(", ", requests.Where(r => r.Ready).Select(r => r.Operation)));

        // More in the same project, then back step by step
        var one = Sums(root); File.WriteAllText(Path.Combine(root, "pubspec.lock"), "new"); var second = Features.Plan(new FeatureConfig { ProjectDir = root, Feature = "products", NewFeature = false, Path = "products/{id}/reviews", Response = "[{\"id\":1,\"text\":\"Good\"}]" });
        Check("a request for an old feature", second.Created.Keys.Any(f => f.EndsWith("get_reviews_page.dart")) && second.Changed.ContainsKey("lib/features/products/domain/repositories/products_repository.dart")); second.Apply("", _ => { }, new Runner(_ => { })); File.WriteAllText(Path.Combine(root, "pubspec.lock"), "old");
        var changes = FeatureChange.For(root); Check("both additions are remembered, the newest first", changes.Count == 2 && changes[0].Title.Contains("reviews"), string.Join(" | ", changes.Select(c => c.Title)));
        changes[0].Undo(false); Check("undo of the second", Same(one, Sums(root)));
        var cubit = Os.Join(root, "lib/features/orders/presentation/cubit/get_orders_cubit.dart"); File.AppendAllText(cubit, "// my work\n"); Check("undo keeps work of the user", Error(() => FeatureChange.For(root)[0].Undo(false)).Contains("get_orders_cubit") && File.ReadAllText(cubit).EndsWith("// my work\n"));
        var home = Directory.GetDirectories(FeatureChange.Folder).Single();
        FeatureChange.For(root)[0].Undo(true); Check("undo of everything, also the packages", Same(touched, Sums(root)) && FeatureChange.For(root).Count == 0 && !Directory.Exists(Os.Join(root, "lib/features/products")));

        // Names and wrong input
        FeatureConfig C(string method, string path, string request = "", string response = "{\"id\":1,\"name\":\"x\"}") => new() { ProjectDir = root, Feature = "things", Method = method, Path = path, Request = request, Response = response };
        plan = Features.Plan(new[] { C("PUT", "things/{id}", "{\"name\":\"x\"}"), C("PATCH", "things/{id}", "{\"name\":\"x\"}"), C("GET", "shops/{shop}/items", "", "[{\"id\":1}]"), C("GET", "users/{user}/items", "", "[{\"id\":1}]") }); Check("four requests with the same words get four names", plan.Created.Keys.Count(f => f.Contains("/usecases/")) == 4, string.Join(", ", plan.Created.Keys.Where(f => f.Contains("/usecases/"))));
        Check("a problem names its request", Error(() => Features.Plan(new[] { C("PUT", "things/{id}"), C("GET", "bad", "", "") })).Contains("GET bad"));
        Check("a file needs multipart", Error(() => Features.Plan(C("POST", "files", "{\"file\":\"@file\"}"))).Contains("multipart")); Check("nothing chosen", Error(() => Features.Plan(new FeatureConfig[0])).Length > 5);
        Check("no empty folder is left", !Directory.Exists(home)); var fake = Path.Combine(home, "99990101-000000000"); Directory.CreateDirectory(fake); File.WriteAllText(Path.Combine(fake, "change.json"), "{\"Files\":[{\"Path\":\"../../outside.txt\",\"Copy\":\"\",\"Hash\":\"\"}]}"); Check("a changed list of files cannot leave the project", FeatureChange.For(root).Count == 0);
        Console.WriteLine("\n" + passed + " passed, " + failed + " failed"); return failed;
    }
}
