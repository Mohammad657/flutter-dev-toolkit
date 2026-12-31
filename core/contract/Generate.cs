using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FlutterAuthGen;

namespace ApiContract
{
    /// <summary>One request of a contract, ready for the generator.</summary>
    public class AppRequest
    {
        public Operation Operation; public FeatureConfig Config;
        /// <summary>Why it cannot be added, or empty.</summary>
        public string Problem = "";
        /// <summary>The app has it already, or it belongs to signing in.</summary>
        public bool Known;
        public bool Ready => Problem.Length == 0 && !Known;
    }

    /// <summary>From a contract to the features of an app.</summary>
    public static class Generate
    {
        /// <summary>Every request of the contract, in features that are named after the tags or the first word of the path.
        /// A contract that marks no field as required says nothing about it, so then all fields are required.</summary>
        public static List<AppRequest> Requests(Contract c, string app)
        {
            var root = Os.Trim((app ?? "").Trim()); var existing = Features.List(root); var known = Endpoints(root); var result = new List<AppRequest>();
            foreach (var o in c.Operations)
            {
                var name = Feature(o); var r = new AppRequest { Operation = o, Config = new FeatureConfig { ProjectDir = root, Feature = name, NewFeature = !existing.Contains(name), Method = o.Method, BodyType = o.BodyType } };
                result.Add(r); r.Known = known.Contains(o.Method + " " + Shape(o.Path)) || IsAuth(o);
                if (!new[] { "GET", "POST", "PUT", "PATCH", "DELETE" }.Contains(o.Method)) { r.Problem = Lang.T("نوع الطلب غير مدعوم."); continue; }
                if (o.Path.Trim('/').Length == 0) { r.Problem = Lang.T("مسار بلا اسم."); continue; }
                var query = o.Parameters.Where(p => p.In == "query").ToList();
                r.Config.Path = o.Path.TrimStart('/') + (query.Count == 0 ? "" : "?" + string.Join("&", query.Select(p => Uri.EscapeDataString(p.Name) + "=" + Uri.EscapeDataString(Default(p)))));
                foreach (var p in query) if (p.Field?.Enum.Count > 0) r.Config.Choices[p.Name] = p.Field.Enum.Where(x => x != null).Select(x => Convert.ToString(x, CultureInfo.InvariantCulture)).ToList();
                var answer = o.Answers.FirstOrDefault(a => a.Key is >= 200 and < 300).Value; var reply = answer?.Example ?? (answer?.Body == null ? null : Examples.Of(answer.Body));
                if (o.Method == "GET" && (o.Socket || answer?.Stream == true)) { r.Config.Live = o.Socket ? "websocket" : "sse"; if (reply is Dictionary<string, object>) r.Config.Response = Text(reply); if (r.Config.PageTitle.Length == 0 && o.Summary.Length is > 0 and < 40) r.Config.PageTitle = o.Summary; continue; }
                if (answer?.File == true && o.Method == "GET") r.Config.Download = true;
                else if (reply is Dictionary<string, object> or object[]) r.Config.Response = Text(reply);
                else if (o.Method == "GET") { r.Problem = Lang.T("العقد لا يصف رد هذا الطلب كـ JSON، فلا يُعرف المودل."); continue; }
                if (o.Method is "POST" or "PUT" or "PATCH")
                {
                    var body = o.BodyExample as Dictionary<string, object> ?? (o.Body?.Type == "object" ? Examples.Of(o.Body) as Dictionary<string, object> : null);
                    if (body != null && o.BodyType == "multipart") foreach (var p in o.Body?.Properties ?? new()) if (p.Field.Type == "string" && p.Field.Format is "binary" or "byte") body[p.Name] = "@file";
                    if (body != null) { r.Config.Request = Text(body); if (o.Body?.Type == "object") r.Config.Optional = o.Body.Properties.Where(p => !p.Required && o.Body.Properties.Any(q => q.Required)).Select(p => p.Name).ToList(); }
                    else if (o.Body != null || o.BodyExample != null) { r.Problem = Lang.T("محتوى الطلب ليس كائن JSON."); continue; }
                }
                if (o.Summary.Length is > 0 and < 40) r.Config.PageTitle = o.Summary.TrimEnd('.');
            }
            return result;
        }

        static string Default(Parameter p)
        {
            // Only a value that the server has too. An example would become a filter that the user did not choose.
            var n = Analyzer.Norm(p.Name); var number = p.Field?.Type == "integer";
            if (p.Field?.Example != null && (number || p.Field.Type == "boolean") && p.Required) return Convert.ToString(p.Field.Example, CultureInfo.InvariantCulture);
            return number && Features.IsPageKey(n) ? "1" : number && Features.IsLimitKey(n) ? "20" : p.Required ? Convert.ToString(Examples.Of(p.Field, p.Name), CultureInfo.InvariantCulture) : "";
        }

        static bool IsAuth(Operation o) { return Regex.IsMatch(o.Path, @"(^|/)(login|signin|sign-in|log-in|register|signup|sign-up|logout|signout|sign-out|refresh|refresh[-_]token|token|authorize|(verify|send|request)[-_]?otp|otp(/\w+)?)/?\z", RegexOptions.IgnoreCase) && !o.Path.Contains('{'); }

        public static string Feature(Operation o)
        {
            var words = o.Path.Split('/').Where(s => s.Length > 0 && !s.Contains('{') && !Regex.IsMatch(s, @"\A(v?\d+|api|rest)\z", RegexOptions.IgnoreCase));
            foreach (var x in new[] { o.Tag }.Concat(words)) { var name = Regex.Replace(Regex.Replace(x ?? "", "([a-z0-9])([A-Z])", "$1_$2"), "[^A-Za-z0-9]+", "_").Trim('_').ToLowerInvariant(); if (Regex.IsMatch(name, @"\A[a-z][a-z0-9_]*\z")) return name; }
            return "api";
        }

        static string Shape(string path) { return Regex.Replace(Regex.Replace(path.Split('?')[0], @"^https?://[^/]+", "").Trim('/'), @"\{[^}]*\}", "{}"); }

        /// <summary>The requests that the app sends already, found in its code.</summary>
        static HashSet<string> Endpoints(string root)
        {
            var paths = new Dictionary<string, string>(); var result = new HashSet<string>();
            foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(root, "lib", "core", "network", "api_endpoints.dart")), @"\b(\w+)(?:\([^)]*\))?\s*=>?\s*'([^']*)'")) paths[m.Groups[1].Value] = Shape(Regex.Replace(m.Groups[2].Value, @"\$\{[^}]*\}+", "{}"));
            foreach (var f in Directory.GetFiles(Path.Combine(root, "lib"), "*.dart", SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(File.ReadAllText(f), @"\.(get|post|put|patch|delete|download|open)(?:<[^(]*>)?\(\s*ApiEndpoints\.(\w+)")) if (paths.TryGetValue(m.Groups[2].Value, out var path)) result.Add((m.Groups[1].Value is "download" or "open" ? "GET" : m.Groups[1].Value.ToUpperInvariant()) + " " + path);
            return result;
        }

        static string Text(object v) { return System.Text.Json.JsonSerializer.Serialize(v, new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }); }
    }
}
