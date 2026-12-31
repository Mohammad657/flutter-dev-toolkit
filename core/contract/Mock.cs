using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FlutterAuthGen;

namespace ApiContract
{
    /// <summary>Between a contract and the test servers.</summary>
    public static class Mock
    {
        /// <summary>The routes of a contract, with one answer for every status. Paths for signing in belong to the server itself and are left out.</summary>
        public static List<CustomApi> Routes(Contract c, IEnumerable<string> taken = null)
        {
            var skip = taken?.ToHashSet() ?? new HashSet<string>(); var result = new List<CustomApi>();
            foreach (var o in c.Operations)
            {
                var path = Regex.Replace(o.Path, @"\{([^}]+)\}", m => "{" + (Regex.Replace(m.Groups[1].Value, @"\W", "_") is var n && char.IsDigit(n[0]) ? "_" + n : n) + "}");
                if (o.Socket || o.Answers.Values.Any(a => a.Stream)) continue; // see Live
                if (skip.Contains(o.Method + " " + path) || path == "/") { if (path == "/") c.Note(Lang.T("مسار لا يمكن إنشاؤه: ") + o); continue; }
                var query = o.Parameters.Where(p => p.In == "query").Select(p => p.Name + "=" + Uri.EscapeDataString(System.Convert.ToString(Examples.Of(p.Field, p.Name), System.Globalization.CultureInfo.InvariantCulture) ?? ""));
                var a = new CustomApi { Method = o.Method, Path = path.Trim('/') + (query.Any() ? "?" + string.Join("&", query) : ""), Protected = o.Secured, Status = o.Answers.Keys.First() };
                foreach (var x in o.Answers) if (x.Key != 204 && (x.Value.Body != null || x.Value.Example != null)) a.Responses[x.Key + ""] = Text(x.Value.Example ?? Examples.Of(x.Value.Body));
                // The server refuses a request without these fields, so only the ones that are really needed.
                if (o.Method != "GET" && o.Body?.Type == "object")
                {
                    var needed = new Field { Type = "object" }; needed.Properties.AddRange(o.Body.Properties.Where(p => p.Required));
                    if (needed.Properties.Count > 0) { var given = o.BodyExample as Dictionary<string, object>; a.Request = Text(needed.Properties.ToDictionary(p => p.Name, p => given != null && given.TryGetValue(p.Name, out var v) ? v : Examples.Of(p.Field, p.Name))); }
                }
                try { a.Validate(); } catch (InputException e) { c.Note(e.Message.Split('\n')[0]); continue; }
                if (result.Any(x => x.Shape == a.Shape)) { c.Note(Lang.T("الطلب موجود أكثر من مرة، ويُستخدم الأول: ") + o); continue; }
                result.Add(a);
            }
            return result;
        }

        /// <summary>The connections that stay open. A new client gets the example after a second.</summary>
        static List<LiveRoute> Live(Contract c)
        {
            var result = new List<LiveRoute>();
            foreach (var o in c.Operations.Where(o => o.Method == "GET" && (o.Socket || o.Answers.Values.Any(a => a.Stream))))
            {
                var answer = o.Answers.FirstOrDefault(a => a.Key < 300).Value; var example = answer?.Example ?? (answer?.Body == null ? null : Examples.Of(answer.Body));
                var l = new LiveRoute { Path = o.Path.Trim('/'), Protected = o.Secured, Chat = o.Socket, Messages = example == null ? "" : Text(new[] { new Dictionary<string, object> { ["After"] = 1, ["Data"] = example } }) };
                try { l.Validate(); result.Add(l); } catch (InputException e) { c.Note(e.Message); }
            }
            return result;
        }

        /// <summary>Every path that has a list and a way to add or open an item becomes data that requests really change. Gives the routes that are then not needed.</summary>
        public static List<Collection> Collections(Contract c, List<CustomApi> routes)
        {
            var result = new List<Collection>();
            foreach (var list in c.Operations.Where(o => o.Method == "GET" && !o.Path.Contains('{')))
            {
                var answer = list.Answers.FirstOrDefault(a => a.Key < 300).Value; var body = answer?.Body ?? (answer?.Example == null ? null : Examples.Type(answer.Example)); if (body == null) continue;
                var wrap = body.Type == "array" ? "" : body.Properties.FirstOrDefault(p => p.Field.Type == "array" && p.Field.Items?.Type == "object")?.Name; if (wrap == null) continue;
                var item = (wrap == "" ? body : body.Find(wrap).Field).Items; if (item?.Type != "object") continue;
                var one = c.Operations.Where(o => Regex.IsMatch(o.Path, "\\A" + Regex.Escape(list.Path) + @"/\{[^}/]+\}\z")).ToList(); var create = c.Find("POST", list.Path); if (one.Count == 0 && create == null) continue;
                var id = item.Properties.FirstOrDefault(p => Analyzer.Norm(p.Name) is "id" or "uuid")?.Name ?? one.SelectMany(o => Regex.Matches(o.Path, @"\{([^}]+)\}\z").Select(m => m.Groups[1].Value)).FirstOrDefault(n => item.Find(n) != null) ?? "id";
                var single = one.FirstOrDefault(o => o.Method == "GET")?.Answers.FirstOrDefault(a => a.Key < 300).Value?.Body;
                var data = new Collection { Path = list.Path.Trim('/'), IdField = id, Protected = list.Secured, Wrap = wrap, WrapItem = single == null || single.Find(id) != null ? "" : single.Properties.FirstOrDefault(p => p.Field.Type == "object")?.Name ?? "" };
                var seed = new List<object>(); var text = item.Find(id)?.Field.Type == "string";
                for (var i = 1; i <= 3; i++)
                {
                    var x = (Dictionary<string, object>)Examples.Of(item); x[id] = text ? "00000000-0000-4000-8000-00000000000" + i : i;
                    // Only texts without a meaning of their own get a number, so that the items can be told apart.
                    foreach (var p in item.Properties.Where(p => p.Name != id && p.Field is { Type: "string", Format: "", Enum.Count: 0 } && Analyzer.Norm(p.Name) is "title" or "name" or "label" or "description" or "text")) x[p.Name] = x[p.Name] + " " + i;
                    seed.Add(x);
                }
                var cursor = list.Parameters.FirstOrDefault(p => p.In == "query" && Features.IsCursorKey(Analyzer.Norm(p.Name)));
                if (cursor != null) { var next = Features.NextCursor(answer.Example ?? Examples.Of(answer.Body)); if (next != null || Features.AfterItem(Analyzer.Norm(cursor.Name))) { data.Cursor = cursor.Name; data.Next = next == null ? "" : string.Join(".", next); } }
                data.Seed = Text(seed);
                var route = routes.FirstOrDefault(a => a.Method == "POST" && a.Route == list.Path); if (route != null) data.Request = route.Request;
                try { data.Validate(); } catch (InputException) { continue; }
                result.Add(data); var pattern = "\\A" + Regex.Escape(data.Route) + @"(/\{\w+\})?\z"; routes.RemoveAll(a => Regex.IsMatch(a.Route, pattern) && a.Rules.Count == 0);
            }
            return result;
        }

        static string Text(object v) { return System.Text.Json.JsonSerializer.Serialize(v, new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }); }

        /// <summary>The kind of server that fits the way this API signs in.</summary>
        public static string KindFor(Contract c)
        {
            var refresh = c.Operations.Any(o => o.Path.Contains("refresh", StringComparison.OrdinalIgnoreCase)); var kinds = c.Security.Select(s => s.Kind).ToList();
            return kinds.Contains("oauth2") ? "oauth2" : kinds.Contains("bearer") || kinds.Count == 0 ? refresh || kinds.Count == 0 ? "jwt_refresh" : "jwt" : kinds.Contains("apiKey") ? "api_key" : kinds.Contains("cookie") ? "session" : "basic";
        }

        /// <summary>Adds a contract to a project file. Routes that are already there stay as they are, unless replace is set. Gives the numbers of new, changed and kept routes.</summary>
        public static (int New, int Replaced, int Kept) AddTo(ServersFile file, Contract c, bool replace, string kind = null, bool data = false)
        {
            if (file.Servers.Count == 0)
            {
                var k = AuthKind.Find(kind ?? KindFor(c)); var config = ServersFile.ReadConfig(k, new Dictionary<string, object>());
                var header = c.Security.FirstOrDefault(s => s.Kind == "apiKey")?.Name; if (k.KeyHeader && !string.IsNullOrEmpty(header)) config.ApiKeyHeader = header;
                file.Servers.Add(config);
            }
            var taken = file.Servers.SelectMany(s => { var copy = ServersFile.Copy(s); copy.DataFile = ""; return new AuthServer(copy, _ => { }).OwnRoutes(); }); int added = 0, changed = 0, kept = 0;
            var routes = Routes(c, taken);
            if (data) foreach (var x in Collections(c, routes)) if (!file.Collections.Any(y => y.Route == x.Route)) { file.Collections.Add(x); added++; } else kept++;
            foreach (var l in Live(c)) if (!file.Live.Any(x => x.Route == l.Route)) { file.Live.Add(l); added++; } else kept++;
            foreach (var a in routes)
            {
                var at = file.Apis.FindIndex(x => x.Shape == a.Shape);
                if (at < 0) { file.Apis.Add(a); added++; } else if (replace) { a.Rules = file.Apis[at].Rules; file.Apis[at] = a; changed++; } else kept++;
            }
            return (added, changed, kept);
        }

        /// <summary>The contract of the first server of a project file.</summary>
        public static Contract FromProject(ServersFile file, string name)
        {
            if (file.Servers.Count == 0) throw new InputException("The project file has no servers.");
            var s = file.Ready()[0]; s.DataFile = "";
            var c = Reader.Read(new AuthServer(s, _ => { }).OpenApiText(), name); c.Title = Path.GetFileNameWithoutExtension(name); return c;
        }

        /// <summary>A contract, or a project file of the servers.</summary>
        public static Contract Load(string file)
        {
            var text = File.ReadAllText(file);
            return Regex.IsMatch(text, "\\A\\s*\\{") && Analyzer.Parse(text, file) is Dictionary<string, object> d && d.ContainsKey("Servers") ? FromProject(ServersFile.Load(file), Path.GetFileName(file)) : Reader.Read(text, Path.GetFileName(file));
        }
    }
}
