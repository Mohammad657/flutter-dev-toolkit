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

        static string Text(object v) { return System.Text.Json.JsonSerializer.Serialize(v, new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }); }

        /// <summary>The kind of server that fits the way this API signs in.</summary>
        public static string KindFor(Contract c)
        {
            var refresh = c.Operations.Any(o => o.Path.Contains("refresh", StringComparison.OrdinalIgnoreCase)); var kinds = c.Security.Select(s => s.Kind).ToList();
            return kinds.Contains("oauth2") ? "oauth2" : kinds.Contains("bearer") || kinds.Count == 0 ? refresh || kinds.Count == 0 ? "jwt_refresh" : "jwt" : kinds.Contains("apiKey") ? "api_key" : kinds.Contains("cookie") ? "session" : "basic";
        }

        /// <summary>Adds a contract to a project file. Routes that are already there stay as they are, unless replace is set. Gives the numbers of new, changed and kept routes.</summary>
        public static (int New, int Replaced, int Kept) AddTo(ServersFile file, Contract c, bool replace, string kind = null)
        {
            if (file.Servers.Count == 0)
            {
                var k = AuthKind.Find(kind ?? KindFor(c)); var config = ServersFile.ReadConfig(k, new Dictionary<string, object>());
                var header = c.Security.FirstOrDefault(s => s.Kind == "apiKey")?.Name; if (k.KeyHeader && !string.IsNullOrEmpty(header)) config.ApiKeyHeader = header;
                file.Servers.Add(config);
            }
            var taken = file.Servers.SelectMany(s => new AuthServer(s, _ => { }).OwnRoutes()); int added = 0, changed = 0, kept = 0;
            foreach (var a in Routes(c, taken))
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
            var s = file.Servers[0]; s.Apis = file.Apis.Concat(s.Apis).ToList();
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
