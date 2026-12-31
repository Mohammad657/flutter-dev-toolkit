using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Map = System.Collections.Generic.Dictionary<string, object>;

namespace ApiContract
{
    /// <summary>Writes a contract as OpenAPI 3.0.3, Swagger 2.0 or a Postman 2.1 collection.</summary>
    public class Writer
    {
        public static readonly string[] Formats = { "openapi", "swagger", "postman" };
        static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, MaxDepth = 200 };
        readonly Contract c; readonly bool two; readonly SortedDictionary<string, object> shared = new(StringComparer.Ordinal); readonly Dictionary<Field, string> names = new();
        Writer(Contract c, bool two) { this.c = c; this.two = two; }

        public static string Write(Contract c, string format) { return JsonSerializer.Serialize(format == "postman" ? Postman(c) : new Writer(c, format == "swagger").OpenApi(), Pretty) + "\n"; }

        static Map M(params object[] pairs) { var d = new Map(); for (var i = 0; i < pairs.Length; i += 2) if (pairs[i + 1] is not (null or "")) d[(string)pairs[i]] = pairs[i + 1]; return d; }

        object OpenApi()
        {
            var paths = new Map();
            foreach (var o in c.Operations)
            {
                if (!paths.TryGetValue(o.Path, out var item)) paths[o.Path] = item = new Map();
                ((Map)item)[o.Method.ToLowerInvariant()] = Operation(o);
            }
            var schemes = new Map(); foreach (var s in c.Security) schemes[Key(s)] = Scheme(s);
            var root = new Map { [two ? "swagger" : "openapi"] = two ? "2.0" : "3.0.3", ["info"] = new Map { ["title"] = c.Title, ["version"] = c.Version } };
            if (two && Uri.TryCreate(c.BaseUrl, UriKind.Absolute, out var u)) { root["host"] = u.Authority; root["basePath"] = u.AbsolutePath; root["schemes"] = new[] { u.Scheme }; }
            else if (!two && c.BaseUrl.Length > 0) root["servers"] = new[] { new Map { ["url"] = c.BaseUrl } };
            root["paths"] = paths;
            if (two) { if (shared.Count > 0) root["definitions"] = shared; if (schemes.Count > 0) root["securityDefinitions"] = schemes; }
            else { var parts = new Map(); if (shared.Count > 0) parts["schemas"] = shared; if (schemes.Count > 0) parts["securitySchemes"] = schemes; if (parts.Count > 0) root["components"] = parts; }
            return root;
        }

        static string Key(Security s) { return s.Kind == "cookie" ? "session" : s.Kind; }
        object Scheme(Security s) => s.Kind switch
        {
            "basic" => two ? M("type", "basic") : M("type", "http", "scheme", "basic"), "apiKey" => M("type", "apiKey", "in", "header", "name", s.Name.Length > 0 ? s.Name : "X-API-Key"),
            "cookie" => two ? M("type", "apiKey", "in", "header", "name", "Cookie") : M("type", "apiKey", "in", "cookie", "name", s.Name.Length > 0 ? s.Name : "session_id"),
            "oauth2" when s.TokenUrl.Length > 0 => two ? new Map { ["type"] = "oauth2", ["flow"] = "password", ["tokenUrl"] = s.TokenUrl, ["scopes"] = new Map() } : new Map { ["type"] = "oauth2", ["flows"] = new Map { ["password"] = new Map { ["tokenUrl"] = s.TokenUrl, ["scopes"] = new Map() } } },
            _ => two ? M("type", "apiKey", "in", "header", "name", "Authorization") : M("type", "http", "scheme", "bearer")
        };

        Map Operation(Operation o)
        {
            var d = M("operationId", o.Id, "summary", o.Summary, "tags", o.Tag.Length > 0 ? new[] { o.Tag } : null); var parameters = new List<object>();
            foreach (var p in o.Parameters)
            {
                var x = M("name", p.Name, "in", p.In, "description", p.Description); if (p.Required) x["required"] = true;
                if (two) { if (p.In == "cookie") continue; foreach (var kv in Schema(p.Field)) if (kv.Key is not ("nullable" or "example")) x[kv.Key] = kv.Value; if (!x.ContainsKey("type")) x["type"] = "string"; if (p.Field.Example != null) x["x-example"] = p.Field.Example; }
                else x["schema"] = Schema(p.Field);
                parameters.Add(x);
            }
            var form = o.BodyType == "multipart" ? "multipart/form-data" : o.BodyType == "urlencoded" ? "application/x-www-form-urlencoded" : "application/json";
            if (o.Body != null && two && o.BodyType != "json")
            {
                d["consumes"] = new[] { form };
                foreach (var p in o.Body.Properties) { var x = new Map { ["name"] = p.Name, ["in"] = "formData", ["required"] = p.Required, ["type"] = p.Field.Format == "binary" ? "file" : p.Field.Type is "any" or "object" ? "string" : p.Field.Type }; if (p.Field.Type == "array") x["items"] = Schema(p.Field.Items); parameters.Add(x); }
            }
            else if (o.Body != null && two) parameters.Add(new Map { ["name"] = "body", ["in"] = "body", ["required"] = o.BodyRequired, ["schema"] = Schema(o.Body) });
            else if (o.Body != null) { var media = new Map { ["schema"] = Schema(o.Body) }; if (o.BodyExample != null) media["example"] = o.BodyExample; d["requestBody"] = new Map { ["required"] = o.BodyRequired, ["content"] = new Map { [form] = media } }; }
            if (parameters.Count > 0) d["parameters"] = parameters;
            var answers = new Map();
            foreach (var a in o.Answers)
            {
                var x = new Map { ["description"] = a.Value.Description.Length > 0 ? a.Value.Description : FlutterAuthGen.HttpServer.Reason(a.Key) };
                if (a.Value.File) { var file = new Map { ["type"] = two ? "file" : "string" }; if (two) x["schema"] = file; else { file["format"] = "binary"; x["content"] = new Map { ["application/octet-stream"] = new Map { ["schema"] = file } }; } }
                else if (a.Value.Body != null || a.Value.Example != null)
                {
                    var schema = Schema(a.Value.Body ?? Examples.Type(a.Value.Example));
                    if (two) { x["schema"] = schema; if (a.Value.Example != null) x["examples"] = new Map { ["application/json"] = a.Value.Example }; }
                    else { var media = new Map { ["schema"] = schema }; if (a.Value.Example != null) media["example"] = a.Value.Example; x["content"] = new Map { [a.Value.Stream ? "text/event-stream" : "application/json"] = media }; }
                }
                answers[a.Key + ""] = x;
            }
            if (o.Socket) d["x-websocket"] = true;
            d["responses"] = answers;
            if (o.Secured && c.Security.Count > 0) d["security"] = c.Security.Select(s => new Map { [Key(s)] = Array.Empty<object>() }).ToArray();
            return d;
        }

        /// <summary>A named type is written once, and every use points to it. That also ends types that contain themselves.</summary>
        Map Schema(Field f)
        {
            if (f == null) return new Map();
            if (f.Name.Length == 0) return Body(f);
            if (!names.TryGetValue(f, out var name))
            {
                name = f.Name; for (var i = 2; shared.ContainsKey(name); i++) name = f.Name + i;
                names[f] = name; shared[name] = null; shared[name] = Body(f);
            }
            return new Map { ["$ref"] = (two ? "#/definitions/" : "#/components/schemas/") + name };
        }

        Map Body(Field f)
        {
            var d = M("type", f.Type == "any" ? null : f.Type, "format", f.Format, "description", f.Description);
            if (f.Nullable) d[two ? "x-nullable" : "nullable"] = true;
            if (f.Enum.Count > 0) d["enum"] = f.Enum;
            if (f.Example != null) d["example"] = f.Example;
            if (f.Type == "array") d["items"] = Schema(f.Items);
            if (f.Properties.Count > 0) d["properties"] = f.Properties.ToDictionary(p => p.Name, p => (object)Schema(p.Field));
            var needed = f.Properties.Where(p => p.Required).Select(p => p.Name).ToArray(); if (needed.Length > 0) d["required"] = needed;
            if (f.Values != null) d["additionalProperties"] = Schema(f.Values);
            return d;
        }

        // ---- Postman ----

        static object Postman(Contract c)
        {
            static string V(object v) { return v switch { null => "", string s => s, bool b => b ? "true" : "false", _ => Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) }; }
            object Item(Operation o)
            {
                var path = Regex.Replace(o.Path.Trim('/'), @"\{([^}]+)\}", ":$1"); var query = o.Parameters.Where(p => p.In == "query").Select(p => new Map { ["key"] = p.Name, ["value"] = V(Examples.Of(p.Field, p.Name)), ["description"] = p.Description }).ToArray();
                var url = new Map { ["raw"] = "{{baseUrl}}/" + path + (query.Length > 0 ? "?" + string.Join("&", query.Select(q => q["key"] + "=" + q["value"])) : ""), ["host"] = new[] { "{{baseUrl}}" }, ["path"] = path.Split('/'), ["query"] = query,
                    ["variable"] = o.Parameters.Where(p => p.In == "path").Select(p => new Map { ["key"] = p.Name, ["value"] = V(Examples.Of(p.Field, p.Name)) }).ToArray() };
                var headers = o.Parameters.Where(p => p.In == "header").Select(p => new Map { ["key"] = p.Name, ["value"] = V(Examples.Of(p.Field, p.Name)) }).ToList(); if (o.Body != null && o.BodyType == "json") headers.Insert(0, new Map { ["key"] = "Content-Type", ["value"] = "application/json" });
                var r = new Map { ["method"] = o.Method, ["header"] = headers, ["url"] = url }; if (!o.Secured) r["auth"] = new Map { ["type"] = "noauth" };
                if (o.Body != null) r["body"] = o.BodyType == "json" ? new Map { ["mode"] = "raw", ["raw"] = JsonSerializer.Serialize(o.BodyExample ?? Examples.Of(o.Body), Pretty), ["options"] = new Map { ["raw"] = new Map { ["language"] = "json" } } }
                    : new Map { ["mode"] = o.BodyType == "multipart" ? "formdata" : "urlencoded", [o.BodyType == "multipart" ? "formdata" : "urlencoded"] = o.Body.Properties.Select(p => p.Field.Format == "binary" ? new Map { ["key"] = p.Name, ["type"] = "file", ["src"] = "" } : new Map { ["key"] = p.Name, ["type"] = "text", ["value"] = V(Examples.Of(p.Field, p.Name)) }).ToArray() };
                return new Map { ["name"] = o.Summary.Length > 0 ? o.Summary : o.ToString(), ["request"] = r, ["response"] = o.Answers.Select(a => new Map { ["name"] = a.Value.Description.Length > 0 ? a.Value.Description : a.Key + "", ["code"] = a.Key, ["status"] = FlutterAuthGen.HttpServer.Reason(a.Key), ["originalRequest"] = r,
                    ["_postman_previewlanguage"] = "json", ["header"] = new[] { new Map { ["key"] = "Content-Type", ["value"] = "application/json" } }, ["body"] = a.Value.Body == null && a.Value.Example == null ? "" : JsonSerializer.Serialize(a.Value.Example ?? Examples.Of(a.Value.Body), Pretty) }).ToArray() };
            }
            var root = new Map { ["info"] = new Map { ["name"] = c.Title, ["schema"] = "https://schema.getpostman.com/json/collection/v2.1.0/collection.json" },
                ["item"] = c.Operations.GroupBy(o => o.Tag).SelectMany(g => g.Key.Length == 0 ? g.Select(Item) : new object[] { new Map { ["name"] = g.Key, ["item"] = g.Select(Item).ToArray() } }).ToArray(),
                ["variable"] = new[] { new Map { ["key"] = "baseUrl", ["value"] = c.BaseUrl.Length > 0 ? c.BaseUrl : "http://localhost:8001" } } };
            // Only the name of a variable, never a token.
            var s = c.Security.FirstOrDefault();
            if (s != null) root["auth"] = s.Kind switch
            {
                "basic" => new Map { ["type"] = "basic", ["basic"] = new[] { new Map { ["key"] = "username", ["value"] = "{{username}}" }, new Map { ["key"] = "password", ["value"] = "{{password}}" } } },
                "apiKey" => new Map { ["type"] = "apikey", ["apikey"] = new[] { new Map { ["key"] = "key", ["value"] = s.Name }, new Map { ["key"] = "value", ["value"] = "{{apiKey}}" }, new Map { ["key"] = "in", ["value"] = "header" } } },
                _ => new Map { ["type"] = "bearer", ["bearer"] = new[] { new Map { ["key"] = "token", ["value"] = "{{token}}" } } }
            };
            return root;
        }
    }
}
