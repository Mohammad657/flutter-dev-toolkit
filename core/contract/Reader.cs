using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FlutterAuthGen;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;
using Json = System.Collections.Generic.Dictionary<string, object>;

namespace ApiContract
{
    /// <summary>Reads OpenAPI 3.0 and 3.1, Swagger 2 and Postman 2.0 and 2.1, as JSON or YAML.</summary>
    public class Reader
    {
        static readonly string[] Methods = { "get", "post", "put", "patch", "delete" };
        readonly Json root; readonly Contract c; readonly Dictionary<string, Field> named = new();
        Reader(Json root, string source) { this.root = root; c = new Contract { Source = source }; }

        public static Contract Load(string file) { return Read(File.ReadAllText(file), Path.GetFileName(file)); }

        public static Contract Read(string text, string source)
        {
            if (Tree(text, source) is not Json root) throw new InputException(Lang.T("هذا الملف ليس عقد API: ") + source);
            var r = new Reader(root, source); var info = root.GetValueOrDefault("info") as Json;
            if (root.ContainsKey("openapi") || root.ContainsKey("swagger")) r.OpenApi(!root.ContainsKey("openapi"));
            else if (root.ContainsKey("item") && info != null) r.Postman();
            else throw new InputException(Lang.T("لم أتعرف على الصيغة. المدعوم: OpenAPI 3 وSwagger 2 وPostman 2: ") + source);
            if (r.c.Operations.Count == 0) throw new InputException(Lang.T("لا توجد طلبات في هذا العقد: ") + source);
            return r.c;
        }

        // ---- Text to a tree ----

        static object Tree(string text, string source)
        {
            text = text.TrimStart('\uFEFF');
            if (text.TrimStart().StartsWith('{')) return Analyzer.Parse(text, source);
            try
            {
                var y = new YamlStream(); y.Load(new StringReader(text));
                return y.Documents.Count == 0 ? null : Convert(y.Documents[0].RootNode, 0);
            }
            catch (YamlException e) { throw new InputException(source + ": YAML, line " + e.Start.Line + ": " + e.Message); }
        }

        static object Convert(YamlNode n, int depth)
        {
            if (depth > 100) throw new InputException(Lang.T("ملف YAML متداخل أكثر من اللازم."));
            switch (n)
            {
                case YamlMappingNode m: var d = new Json(); foreach (var p in m.Children) d[(p.Key as YamlScalarNode)?.Value ?? ""] = Convert(p.Value, depth + 1); return d;
                case YamlSequenceNode s: return s.Children.Select(x => Convert(x, depth + 1)).ToArray();
                case YamlScalarNode v:
                    if (v.Style != ScalarStyle.Plain) return v.Value;
                    var t = v.Value ?? "";
                    if (t is "" or "~" or "null" or "Null" or "NULL") return null;
                    if (t is "true" or "True" or "TRUE") return true; if (t is "false" or "False" or "FALSE") return false;
                    if (Regex.IsMatch(t, @"\A-?(0|[1-9]\d*)\z") && long.TryParse(t, out var l)) return l is >= int.MinValue and <= int.MaxValue ? (int)l : l;
                    if (Regex.IsMatch(t, @"\A-?\d+\.\d+\z") && decimal.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var x)) return x;
                    return t;
                default: return null;
            }
        }

        static string S(Json d, string key) { return d?.GetValueOrDefault(key) is { } v ? System.Convert.ToString(v, CultureInfo.InvariantCulture) : ""; }
        static Json D(Json d, string key) { return d?.GetValueOrDefault(key) as Json; }
        static IEnumerable<Json> L(Json d, string key) { return (d?.GetValueOrDefault(key) as object[] ?? Array.Empty<object>()).OfType<Json>(); }

        /// <summary>The part that $ref points to. Null when it is in another file or missing.</summary>
        Json Follow(Json d, string where)
        {
            for (var i = 0; d != null && d.GetValueOrDefault("$ref") is string r; i++)
            {
                if (i > 20) { c.Note(Lang.T("مرجع يدور حول نفسه: ") + r); return null; }
                object at = r.StartsWith("#/") ? root : null;
                foreach (var part in r.StartsWith("#/") ? r.Substring(2).Split('/') : Array.Empty<string>())
                    at = at is Json m ? m.GetValueOrDefault(Uri.UnescapeDataString(part).Replace("~1", "/").Replace("~0", "~")) : at is object[] a && int.TryParse(part, out var n) && n < a.Length ? a[n] : null;
                if (at is not Json next) { c.Note(Lang.T("مرجع خارج الملف أو غير موجود: ") + r + " (" + where + ")"); return null; }
                d = next;
            }
            return d;
        }

        // ---- OpenAPI and Swagger ----

        void OpenApi(bool two)
        {
            var info = D(root, "info"); if (S(info, "title").Length > 0) c.Title = S(info, "title"); if (S(info, "version").Length > 0) c.Version = S(info, "version");
            if (two) { if (S(root, "host").Length > 0) c.BaseUrl = ((root.GetValueOrDefault("schemes") as object[])?.OfType<string>().OrderByDescending(x => x == "https").FirstOrDefault() ?? "https") + "://" + S(root, "host") + S(root, "basePath").TrimEnd('/'); }
            else if (L(root, "servers").FirstOrDefault() is { } server) c.BaseUrl = Regex.Replace(S(server, "url"), @"\{(\w+)\}", m => S(D(D(server, "variables"), m.Groups[1].Value), "default")).TrimEnd('/');
            foreach (var s in (two ? D(root, "securityDefinitions") : D(D(root, "components"), "securitySchemes")) ?? new Json()) Scheme(Follow(s.Value as Json, s.Key), s.Key);
            foreach (var key in new[] { "webhooks", "callbacks" }) if (root.ContainsKey(key)) c.Note(Lang.T("جزء غير مدعوم: ") + key);
            var safe = Secured(root, false);
            foreach (var p in D(root, "paths") ?? new Json())
            {
                var item = Follow(p.Value as Json, p.Key); if (item == null) continue;
                foreach (var method in item.Keys.Where(k => k is "head" or "options" or "trace")) c.Note(Lang.T("نوع طلب غير مدعوم: ") + method.ToUpperInvariant() + " " + p.Key);
                foreach (var method in Methods) if (item.GetValueOrDefault(method) is Json o) Operation(method, p.Key, item, o, two, safe);
            }
        }

        void Scheme(Json s, string name)
        {
            if (s == null) return;
            var type = S(s, "type"); var http = S(s, "scheme").ToLowerInvariant();
            if (type == "basic" || type == "http" && http == "basic") c.Security.Add(new Security { Kind = "basic", Name = name });
            else if (type == "http" && http == "bearer") c.Security.Add(new Security { Kind = "bearer", Name = name });
            else if (type == "apiKey") c.Security.Add(new Security { Kind = S(s, "in") == "cookie" ? "cookie" : S(s, "in") == "header" && S(s, "name").Equals("Authorization", StringComparison.OrdinalIgnoreCase) ? "bearer" : "apiKey", Name = S(s, "name") });
            else if (type is "oauth2" or "openIdConnect")
            {
                var flows = D(s, "flows"); var url = S(s, "tokenUrl");
                if (flows != null) url = flows.Values.OfType<Json>().Select(f => S(f, "tokenUrl")).FirstOrDefault(u => u.Length > 0) ?? "";
                c.Security.Add(new Security { Kind = "oauth2", Name = name, TokenUrl = url });
            }
            else c.Note(Lang.T("نوع مصادقة غير مدعوم: ") + type + " " + http);
        }

        /// <summary>An empty list, or an empty choice in it, means that nobody has to sign in.</summary>
        static bool Secured(Json d, bool normal) { return d.GetValueOrDefault("security") is object[] l ? l.Length > 0 && !l.OfType<Json>().Any(x => x.Count == 0) : normal; }

        void Operation(string method, string path, Json item, Json o, bool two, bool safe)
        {
            var op = new Operation { Method = method.ToUpperInvariant(), Path = "/" + path.Trim('/'), Id = S(o, "operationId"), Summary = S(o, "summary"), Tag = (o.GetValueOrDefault("tags") as object[])?.OfType<string>().FirstOrDefault() ?? "", Secured = Secured(o, safe), Socket = o.GetValueOrDefault("x-websocket") is true };
            if (o.ContainsKey("callbacks")) c.Note(Lang.T("جزء غير مدعوم: ") + "callbacks, " + op);
            var form = new Field { Type = "object" }; var consumes = ((o.GetValueOrDefault("consumes") ?? root.GetValueOrDefault("consumes")) as object[])?.OfType<string>().ToList() ?? new List<string>();
            foreach (var raw in L(o, "parameters").Concat(L(item, "parameters")))
            {
                var p = Follow(raw, op.ToString()); if (p == null) continue; var place = S(p, "in"); var name = S(p, "name"); var needed = p.GetValueOrDefault("required") is true;
                if (place == "body") { op.Body = Type(D(p, "schema"), op.ToString()); op.BodyRequired = needed; continue; }
                var field = p.ContainsKey("schema") ? Type(D(p, "schema"), op.ToString()) : p.ContainsKey("content") ? Type(D(D(p, "content")?.Values.OfType<Json>().FirstOrDefault(), "schema"), op.ToString()) : Type(p, op.ToString());
                if (place == "formData") { if (S(p, "type") == "file") { field = new Field { Type = "string", Format = "binary" }; op.BodyType = "multipart"; } form.Properties.Add(new Property { Name = name, Field = field, Required = needed }); continue; }
                if (op.Parameters.Any(x => x.Name == name && x.In == place)) continue; // the operation wins over its path
                if (p.GetValueOrDefault("example") is { } example) field = new Field { Type = field.Type, Format = field.Format, Items = field.Items, Enum = field.Enum, Example = example };
                op.Parameters.Add(new Parameter { Name = name, In = place, Required = needed || place == "path", Description = S(p, "description"), Field = field });
            }
            if (form.Properties.Count > 0) { op.Body = form; op.BodyRequired = form.Properties.Any(p => p.Required); if (op.BodyType != "multipart") op.BodyType = consumes.Contains("multipart/form-data") ? "multipart" : "urlencoded"; }
            foreach (Match m in Regex.Matches(op.Path, @"\{([^}]+)\}")) if (!op.Parameters.Any(p => p.In == "path" && p.Name == m.Groups[1].Value)) op.Parameters.Add(new Parameter { Name = m.Groups[1].Value, In = "path", Required = true, Field = new Field { Type = "string" } });

            var body = Follow(D(o, "requestBody"), op.ToString());
            if (body != null)
            {
                var (type, media) = Media(D(body, "content"), op); op.BodyRequired = body.GetValueOrDefault("required") is true;
                if (media != null) { op.BodyType = type.Contains("multipart") ? "multipart" : type.Contains("urlencoded") ? "urlencoded" : "json"; op.Body = Type(D(media, "schema"), op.ToString()); op.BodyExample = Example(media); }
            }
            foreach (var a in D(o, "responses") ?? new Json())
            {
                var r = Follow(a.Value as Json, op.ToString()); if (r == null) continue;
                // "default" and "4XX" are for every status that has no answer of its own.
                var status = int.TryParse(a.Key, out var n) ? n : a.Key == "default" ? (D(o, "responses").Keys.Any(k => k.StartsWith('2')) ? 500 : 200) : Regex.IsMatch(a.Key, @"\A[2-5][xX]{2}\z") ? (a.Key[0] - '0') * 100 : 0;
                if (status < 200 || status > 599) { c.Note(Lang.T("حالة رد غير مدعومة: ") + a.Key + " " + op); continue; }
                if (op.Answers.ContainsKey(status)) continue;
                var answer = new Answer { Description = S(r, "description") };
                if (two && S(D(r, "schema"), "type") == "file") answer.File = true;
                else if (!two && D(r, "content") is { Count: > 0 } kinds && kinds.All(k => Regex.IsMatch(k.Key, @"\A(image|audio|video|font)/|\Aapplication/(pdf|zip|octet-stream|gzip|vnd\.|msword|x-)|\Atext/(csv|calendar)"))) answer.File = true;
                else if (!two && D(r, "content")?.FirstOrDefault(k => k.Key.Contains("event-stream")).Value is Json events) { answer.Stream = true; answer.Body = events.ContainsKey("schema") ? Type(D(events, "schema"), op.ToString()) : null; answer.Example = Example(events); }
                else if (two) { answer.Body = r.ContainsKey("schema") ? Type(D(r, "schema"), op.ToString()) : null; answer.Example = D(r, "examples")?.FirstOrDefault(e => e.Key.Contains("json")).Value; }
                else { var (_, media) = Media(D(r, "content"), op); if (media != null) { answer.Example = Example(media); answer.Body = answer.Example != null && D(media, "schema") is not { Count: > 0 } ? Examples.Type(answer.Example) : Type(D(media, "schema"), op.ToString()); } }
                op.Answers[status] = answer;
            }
            if (op.Answers.Count == 0) op.Answers[200] = new Answer();
            c.Operations.Add(op);
        }

        /// <summary>JSON first, then forms.</summary>
        (string, Json) Media(Json content, Operation op)
        {
            if (content == null || content.Count == 0) return ("", null);
            foreach (var want in new[] { "json", "multipart/form-data", "urlencoded", "*/*" }) foreach (var m in content) if (m.Key.Contains(want)) return (m.Key, m.Value as Json ?? new Json());
            c.Note(Lang.T("نوع محتوى غير مدعوم: ") + string.Join(", ", content.Keys) + " (" + op + ")"); return ("", null);
        }

        object Example(Json media)
        {
            if (media.TryGetValue("example", out var e) && e != null) return e;
            return D(media, "examples")?.Values.OfType<Json>().Select(x => Follow(x, "example")).FirstOrDefault(x => x?.GetValueOrDefault("value") != null)?["value"];
        }

        Field Type(Json s, string where)
        {
            if (s == null) return new Field();
            if (s.GetValueOrDefault("$ref") is string r)
            {
                if (named.TryGetValue(r, out var known)) return known;
                var target = Follow(s, where); if (target == null) return new Field();
                // Known before its fields are read, because one of them can be the same type.
                var f = named[r] = new Field { Name = Regex.Replace(r.Substring(r.LastIndexOf('/') + 1), "[^A-Za-z0-9_]", "_") };
                Fill(f, target, where); return f;
            }
            var result = new Field(); Fill(result, s, where); return result;
        }

        void Fill(Field f, Json s, string where)
        {
            if (s.GetValueOrDefault("type") is object[] types)
            {
                f.Nullable = types.Contains("null"); var real = types.OfType<string>().Where(t => t != "null").ToList();
                if (real.Count == 1) f.Type = real[0]; else if (real.Count > 1) c.Note(Lang.T("أكثر من نوع لقيمة واحدة، فتُقرأ كأي قيمة: ") + string.Join(", ", real) + " (" + where + ")");
            }
            else if (S(s, "type").Length > 0) f.Type = S(s, "type");
            if (f.Type is not ("string" or "integer" or "number" or "boolean" or "object" or "array")) f.Type = "any";
            f.Format = S(s, "format"); f.Description = S(s, "description"); f.Nullable |= s.GetValueOrDefault("nullable") is true || s.GetValueOrDefault("x-nullable") is true;
            if (s.GetValueOrDefault("enum") is object[] values) { f.Enum = values.ToList(); if (f.Type == "any" && values.All(v => v is string)) f.Type = "string"; }
            if (s.TryGetValue("const", out var constant)) { f.Enum = new List<object> { constant }; if (f.Type == "any") f.Type = Examples.Type(constant).Type; }
            f.Example = s.GetValueOrDefault("example") ?? (s.GetValueOrDefault("examples") as object[])?.FirstOrDefault() ?? s.GetValueOrDefault("default");
            foreach (var part in L(s, "allOf"))
            {
                var p = Type(part, where); if (p.Type != "any") f.Type = p.Type;
                foreach (var x in p.Properties) { var i = f.Properties.FindIndex(y => y.Name == x.Name); if (i < 0) f.Properties.Add(new Property { Name = x.Name, Field = x.Field, Required = x.Required }); else f.Properties[i] = x; }
                f.Items ??= p.Items; f.Values ??= p.Values; if (f.Enum.Count == 0) f.Enum = p.Enum; f.Example ??= p.Example; if (f.Format.Length == 0) f.Format = p.Format;
            }
            foreach (var key in new[] { "oneOf", "anyOf" })
            {
                var choices = L(s, key).ToList(); if (choices.Count == 0) continue;
                var real = choices.Where(x => S(x, "type") != "null").ToList(); f.Nullable |= real.Count < choices.Count;
                if (real.Count > 1) c.Note(Lang.T("يُستخدم الخيار الأول فقط من ") + key + " (" + where + ")");
                if (real.Count == 0) continue;
                var p = Type(real[0], where); f.Type = p.Type; f.Items ??= p.Items; f.Values ??= p.Values; f.Example ??= p.Example; if (f.Enum.Count == 0) f.Enum = p.Enum; if (f.Format.Length == 0) f.Format = p.Format;
                foreach (var x in p.Properties) if (f.Find(x.Name) == null) f.Properties.Add(x);
            }
            var properties = D(s, "properties"); var needed = (s.GetValueOrDefault("required") as object[])?.OfType<string>().ToHashSet() ?? new HashSet<string>();
            if (properties != null)
            {
                f.Type = "object";
                foreach (var p in properties) { var x = new Property { Name = p.Key, Field = Type(p.Value as Json, where), Required = needed.Contains(p.Key) }; var i = f.Properties.FindIndex(y => y.Name == p.Key); if (i < 0) f.Properties.Add(x); else f.Properties[i] = x; }
            }
            foreach (var p in f.Properties) if (needed.Contains(p.Name)) p.Required = true;
            if (s.GetValueOrDefault("additionalProperties") is Json free) { f.Type = "object"; f.Values = Type(free, where); } else if (s.GetValueOrDefault("additionalProperties") is true) f.Values = new Field();
            if (s.ContainsKey("items")) { f.Type = "array"; f.Items = Type(D(s, "items"), where); }
            if (f.Type == "array") f.Items ??= new Field();
        }

        // ---- Postman ----

        readonly Dictionary<string, string> variables = new();
        string Fixed(string s) { for (var i = 0; i < 5 && s.Contains("{{"); i++) s = Regex.Replace(s, @"\{\{([^}]+)\}\}", m => variables.GetValueOrDefault(m.Groups[1].Value.Trim(), m.Value.Trim('{', '}'))); return s; }

        void Postman()
        {
            c.Title = S(D(root, "info"), "name"); foreach (var v in L(root, "variable")) variables[S(v, "key")] = S(v, "value");
            var auth = PostmanAuth(D(root, "auth"));
            Items(L(root, "item"), "", auth); if (root.ContainsKey("event")) c.Note(Lang.T("جزء غير مدعوم: ") + "scripts");
        }

        /// <summary>null: nothing is said here. "": no sign-in.</summary>
        string PostmanAuth(Json a)
        {
            if (a == null) return null; var type = S(a, "type"); if (type == "noauth") return "";
            var kind = type switch { "bearer" => "bearer", "basic" => "basic", "apikey" => "apiKey", "oauth2" => "oauth2", _ => "" };
            if (kind == "") { c.Note(Lang.T("نوع مصادقة غير مدعوم: ") + type); return "bearer"; }
            var name = L(a, "apikey").Where(x => S(x, "key") == "key").Select(x => S(x, "value")).FirstOrDefault() ?? "";
            if (!c.Security.Any(x => x.Kind == kind)) c.Security.Add(new Security { Kind = kind, Name = name });
            return kind;
        }

        void Items(IEnumerable<Json> items, string folder, string auth)
        {
            foreach (var item in items)
            {
                var own = PostmanAuth(D(item, "auth")) ?? auth;
                if (item.GetValueOrDefault("item") is object[]) { Items(L(item, "item"), S(item, "name"), own); continue; }
                if (item.ContainsKey("event")) c.Note(Lang.T("جزء غير مدعوم: ") + "scripts");
                var r = D(item, "request"); if (r == null) { if (item.GetValueOrDefault("request") is string only) r = new Json { ["url"] = only, ["method"] = "GET" }; else continue; }
                var method = S(r, "method").ToUpperInvariant(); if (!Methods.Contains(method.ToLowerInvariant())) { c.Note(Lang.T("نوع طلب غير مدعوم: ") + method + " " + S(item, "name")); continue; }
                var u = D(r, "url"); var raw = u == null ? S(r, "url") : S(u, "raw"); var clean = Fixed(raw).Split('?')[0];
                var path = u?.GetValueOrDefault("path") is object[] parts ? string.Join("/", parts.Select(x => x as string ?? S(x as Json, "value"))) : Regex.Replace(clean, @"\A(https?://)?[^/]*", "");
                var op = new Operation { Method = method, Tag = folder, Summary = S(item, "name"), Path = "/" + Regex.Replace(Regex.Replace(path.Trim('/'), @"\{\{([^}]+)\}\}", "{$1}"), @"(?<=\A|/):([\w-]+)", "{$1}") };
                op.Secured = (PostmanAuth(D(r, "auth")) ?? own ?? "") != "" || L(r, "header").Any(h => S(h, "key").Equals("Authorization", StringComparison.OrdinalIgnoreCase));
                // A variable at the start is the whole address, also when it has a path.
                if (c.BaseUrl.Length == 0 && Regex.Match(raw, @"\A\{\{([^}]+)\}\}") is { Success: true } start && Fixed(start.Value) is var address && address.StartsWith("http")) c.BaseUrl = address.TrimEnd('/');
                if (c.BaseUrl.Length == 0 && Regex.Match(clean, @"\A(https?://[^/]+)") is { Success: true } b) c.BaseUrl = b.Value;
                foreach (Match m in Regex.Matches(op.Path, @"\{([^}]+)\}")) op.Parameters.Add(new Parameter { Name = m.Groups[1].Value, In = "path", Required = true, Field = Guess(L(u, "variable").Where(v => S(v, "key") == m.Groups[1].Value).Select(v => Fixed(S(v, "value"))).FirstOrDefault() ?? "") });
                foreach (var q in L(u, "query").Where(q => q.GetValueOrDefault("disabled") is not true)) op.Parameters.Add(new Parameter { Name = S(q, "key"), Description = S(q, "description"), Field = Guess(Fixed(S(q, "value"))) });
                foreach (var h in L(r, "header").Where(h => !Regex.IsMatch(S(h, "key"), @"\A(Authorization|Content-Type|Accept|Cookie|User-Agent|Host|Content-Length|X-API-Key)\z", RegexOptions.IgnoreCase))) op.Parameters.Add(new Parameter { Name = S(h, "key"), In = "header", Field = Guess(Fixed(S(h, "value"))) });
                PostmanBody(op, D(r, "body"));
                foreach (var a in L(item, "response"))
                {
                    var status = a.GetValueOrDefault("code") is int code && code is >= 200 and <= 599 ? code : 200; if (op.Answers.ContainsKey(status)) continue;
                    var value = Value(S(a, "body"), op, out var ok); op.Answers[status] = new Answer { Description = S(a, "name"), Example = value, Body = ok ? Examples.Type(value) : null };
                }
                if (op.Answers.Count == 0) { op.Answers[200] = new Answer(); c.Note(Lang.T("لا يوجد رد محفوظ في Postman لهذا الطلب: ") + op); }
                if (c.Find(op.Method, op.Path) != null) c.Note(Lang.T("الطلب موجود أكثر من مرة، ويُستخدم الأول: ") + op); else c.Operations.Add(op);
            }
        }

        static Field Guess(string s) { return long.TryParse(s, out var n) && n + "" == s ? new Field { Type = "integer", Example = n is >= int.MinValue and <= int.MaxValue ? (int)n : n } : s is "true" or "false" ? new Field { Type = "boolean", Example = s == "true" } : new Field { Type = "string", Example = s.Length > 0 ? s : null }; }

        object Value(string text, Operation op, out bool ok)
        {
            ok = false; if (string.IsNullOrWhiteSpace(text)) return null;
            // A variable without quotes, such as {"id": {{id}}}, is no JSON.
            text = Fixed(Regex.Replace(text, @"(?<=[:\[,]\s*)\{\{([^}]+)\}\}", m => variables.TryGetValue(m.Groups[1].Value.Trim(), out var known) && known.Length > 0 ? known : "null"));
            try { var v = Analyzer.Parse(text, ""); ok = true; return v; } catch (InputException) { c.Note(Lang.T("محتوى ليس JSON، فلم يُقرأ: ") + op); return null; }
        }

        void PostmanBody(Operation op, Json body)
        {
            var mode = S(body, "mode"); if (body == null || mode.Length == 0) return;
            if (mode == "raw") { op.BodyExample = Value(S(body, "raw"), op, out var ok); if (ok) { op.Body = Examples.Type(op.BodyExample); op.BodyRequired = true; } return; }
            if (mode is not ("urlencoded" or "formdata")) { c.Note(Lang.T("نوع محتوى غير مدعوم: ") + mode + " (" + op + ")"); return; }
            op.BodyType = mode == "formdata" ? "multipart" : "urlencoded"; op.Body = new Field { Type = "object" }; op.BodyRequired = true;
            foreach (var f in L(body, mode).Where(f => f.GetValueOrDefault("disabled") is not true)) op.Body.Properties.Add(new Property { Name = S(f, "key"), Required = true, Field = S(f, "type") == "file" ? new Field { Type = "string", Format = "binary" } : new Field { Type = "string", Example = Fixed(S(f, "value")) is { Length: > 0 } v ? v : null } });
        }
    }
}
