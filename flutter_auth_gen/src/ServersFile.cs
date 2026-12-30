using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

namespace FlutterAuthGen
{
    /// <summary>The servers and routes of one project in one file, for the window, the terminal and Git. Only what differs from the defaults is written.</summary>
    public class ServersFile
    {
        public List<ServerConfig> Servers = new List<ServerConfig>();
        /// <summary>Routes that every server of the file has.</summary>
        public List<CustomApi> Apis = new List<CustomApi>();

        public static ServersFile Load(string file)
        {
            var d = Analyzer.Parse(File.ReadAllText(file), file) as Dictionary<string, object>;
            if (d == null) throw new InputException("The project file must be a JSON object.");
            var result = new ServersFile(); object v;
            foreach (var k in d.Keys) if (k != "Version" && k != "Servers" && k != "Apis") throw new InputException("Unknown key in the project file: " + k);
            if (d.TryGetValue("Version", out v) && !1.Equals(v)) throw new InputException(Lang.T("هذا الملف من إصدار أحدث من الأداة: ") + file);
            if (d.TryGetValue("Apis", out v)) result.Apis = Apis_(v);
            foreach (var s in List(d.TryGetValue("Servers", out v) ? v : null, "Servers"))
            {
                object kind; s.TryGetValue("Kind", out kind);
                result.Servers.Add(ReadConfig(AuthKind.Find(kind as string ?? ""), s));
            }
            var twice = result.Servers.GroupBy(s => s.Kind).FirstOrDefault(g => g.Count() > 1);
            if (twice != null) throw new InputException(Lang.T("النوع مكرر في ملف المشروع: ") + twice.Key);
            return result;
        }

        static IEnumerable<Dictionary<string, object>> List(object value, string name)
        {
            var list = value as object[];
            if (value != null && (list == null || list.Any(x => !(x is Dictionary<string, object>)))) throw new InputException(name + " must be a list of JSON objects.");
            return (list ?? new object[0]).Cast<Dictionary<string, object>>();
        }

        /// <summary>Request and response samples may be written as JSON, not only as text.</summary>
        static object Text(object v) { return v == null || v is string ? v : AuthServer.Serialize(v); }

        static List<CustomApi> Apis_(object value)
        {
            var json = new JavaScriptSerializer(); var result = new List<CustomApi>();
            foreach (var api in List(value, "Apis"))
            {
                object x;
                if (api.TryGetValue("Request", out x)) api["Request"] = Text(x) ?? "";
                var replies = api.TryGetValue("Responses", out x) ? x as Dictionary<string, object> : null;
                if (replies != null) foreach (var k in replies.Keys.ToList()) replies[k] = Text(replies[k]);
                if (api.TryGetValue("Rules", out x)) foreach (var rule in List(x, "Rules"))
                {
                    if (rule.TryGetValue("Response", out x)) rule["Response"] = Text(x) ?? "";
                    var lines = rule.TryGetValue("When", out x) ? x as object[] : null;
                    if (lines != null) rule["When"] = string.Join("\n", lines);
                    Known(rule, typeof(AnswerRule));
                }
                Known(api, typeof(CustomApi));
                result.Add(json.ConvertToType<CustomApi>(api));
            }
            return result;
        }

        static void Known(Dictionary<string, object> d, Type type)
        {
            // Files of the window also have the values that are only calculated.
            foreach (var k in d.Keys) if (type.GetField(k) == null && type.GetProperty(k) == null) throw new InputException("Unknown key in " + type.Name + ": " + k);
        }

        /// <summary>Keys that are not in the file keep the defaults of this kind.</summary>
        public static ServerConfig ReadConfig(AuthKind kind, Dictionary<string, object> values)
        {
            var json = new JavaScriptSerializer(); var config = Clone(kind.Defaults);
            foreach (var kv in values)
            {
                var field = typeof(ServerConfig).GetField(kv.Key);
                if (field == null) throw new InputException("Unknown key in the config file: " + kv.Key);
                if (kv.Key == "Apis") config.Apis = Apis_(kv.Value);
                else if (kv.Key == "Scenario")
                {
                    var name = kv.Value as string;
                    if (name != null) { config.Scenario = ScenarioPreset.Find(name); continue; }
                    var steps = List(kv.Value, "Scenario").ToList(); object x;
                    foreach (var s in steps) { Known(s, typeof(ScenarioStep)); if (s.TryGetValue("Response", out x)) s["Response"] = Text(x) ?? ""; }
                    config.Scenario = steps.Select(s => json.ConvertToType<ScenarioStep>(s)).ToList();
                }
                else field.SetValue(config, json.ConvertToType(kv.Value is IDictionary ? AuthServer.Serialize(kv.Value) : kv.Value, field.FieldType));
            }
            config.Kind = kind.Id;
            return config;
        }

        /// <summary>The same settings, with its own lists.</summary>
        public static ServerConfig Copy(ServerConfig c) { var r = Clone(c); r.Apis = c.Apis.ToList(); r.Scenario = c.Scenario.ToList(); return r; }

        static ServerConfig Clone(ServerConfig c)
        {
            var result = new ServerConfig();
            foreach (var f in typeof(ServerConfig).GetFields(BindingFlags.Public | BindingFlags.Instance)) if (f.Name != "Apis" && f.Name != "Scenario") f.SetValue(result, f.GetValue(c));
            return result;
        }

        // ---- Writing ----

        public void Save(string file)
        {
            var d = new Dictionary<string, object> { { "Version", 1 }, { "Servers", Servers.Select(s => (object)Different(s, AuthKind.Find(s.Kind).Defaults, "Kind", "Port")).ToArray() }, { "Apis", Apis.Select(Api).ToArray() } };
            var temp = file + ".tmp";
            File.WriteAllText(temp, Indent(AuthServer.Serialize(d)) + "\n", new UTF8Encoding(false));
            // The old file stays until the new one is complete.
            if (File.Exists(file)) File.Replace(temp, file, null); else File.Move(temp, file);
        }

        static object Api(CustomApi a)
        {
            var d = Different(a, new CustomApi(), "Method", "Path");
            if (a.Rules.Count > 0) d["Rules"] = a.Rules.Select(r => (object)Different(r, new AnswerRule(), "When", "Status")).ToArray(); else d.Remove("Rules");
            return d;
        }

        static Dictionary<string, object> Different(object value, object normal, params string[] always)
        {
            var d = new Dictionary<string, object>();
            foreach (var f in value.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var v = f.GetValue(value); var steps = v as List<ScenarioStep>;
                if (steps != null) { if (steps.Count > 0) d[f.Name] = steps.Select(s => (object)Different(s, new ScenarioStep(), "On", "Do")).ToArray(); continue; }
                if (v is List<CustomApi>) { if (((List<CustomApi>)v).Count > 0) d[f.Name] = ((List<CustomApi>)v).Select(Api).ToArray(); continue; }
                if (v is IDictionary && ((IDictionary)v).Count == 0) continue;
                if (always.Contains(f.Name) || !Equals(v, f.GetValue(normal))) d[f.Name] = v;
            }
            return d;
        }

        /// <summary>JSON over several lines, so that a change is easy to see in Git.</summary>
        static string Indent(string json)
        {
            var b = new StringBuilder(); var depth = 0; var text = false;
            for (var i = 0; i < json.Length; i++)
            {
                var c = json[i];
                if (text) { b.Append(c); if (c == '\\') b.Append(json[++i]); else if (c == '"') text = false; continue; }
                if (c == '"') { text = true; b.Append(c); }
                else if (c == '{' || c == '[')
                {
                    b.Append(c);
                    if (json[i + 1] == '}' || json[i + 1] == ']') { b.Append(json[++i]); continue; }
                    b.Append('\n').Append(' ', ++depth * 2);
                }
                else if (c == '}' || c == ']') b.Append('\n').Append(' ', --depth * 2).Append(c);
                else if (c == ',') b.Append(",\n").Append(' ', depth * 2);
                else if (c == ':') b.Append(": ");
                else b.Append(c);
            }
            return b.ToString();
        }
    }
}
