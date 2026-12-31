using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FlutterAuthGen
{
    /// <summary>A route that the user defines: what it takes and what it answers. All servers can share one list.</summary>
    public class CustomApi
    {
        public string Method = "GET";
        /// <summary>For example products/{id}. A query like ?page=1 is only documentation.</summary>
        public string Path = "";
        public bool Protected = true;
        /// <summary>What a role needs for this route, such as reports:read. Only with roles in the settings.</summary>
        public string Permission = "";
        /// <summary>A JSON object to check requests against. Empty: every request is accepted.</summary>
        public string Request = "";
        /// <summary>The status it answers now. Each status keeps its own body in Responses.</summary>
        public int Status = 200;
        public Dictionary<string, string> Responses = new Dictionary<string, string>();
        public double DelaySeconds;
        /// <summary>Other answers for requests that fit. The first one wins.</summary>
        public List<AnswerRule> Rules = new List<AnswerRule>();

        public static readonly string[] Methods = { "GET", "POST", "PUT", "PATCH", "DELETE" };
        public static readonly int[] Statuses = { 200, 201, 202, 204, 400, 401, 403, 404, 409, 422, 429, 500, 502, 503 };

        public string Route { get { return "/" + Regex.Replace((Path ?? "").Trim().Split('?')[0].Trim('/'), @"(?<=\A|/):([A-Za-z_]\w*)", "{$1}"); } }
        public string Query { get { var at = (Path ?? "").IndexOf('?'); return at < 0 ? "" : Path.Trim().Substring(at + 1); } }
        /// <summary>Equal for two routes that match the same requests.</summary>
        public string Shape { get { return Method + " " + Regex.Replace(Route, @"\{\w+\}", "{}"); } }
        public string Body { get { string b; return Status != 204 && Responses.TryGetValue(Status.ToString(), out b) ? b ?? "" : ""; } }

        public CustomApi Copy()
        {
            var c = (CustomApi)MemberwiseClone();
            c.Responses = new Dictionary<string, string>(Responses);
            c.Rules = (Rules ?? new List<AnswerRule>()).ToList();
            return c;
        }

        /// <summary>A usual body for a status, to start from.</summary>
        public static string Example(int status, string method)
        {
            switch (status)
            {
                case 200: return method == "GET" ? "{\n  \"data\": [\n    { \"id\": 1, \"title\": \"First\" },\n    { \"id\": 2, \"title\": \"Second\" }\n  ]\n}" : "{\n  \"message\": \"Saved\"\n}";
                case 201: return "{\n  \"message\": \"Created\",\n  \"data\": { \"id\": 1 }\n}";
                case 202: return "{\n  \"message\": \"Accepted\"\n}";
                case 204: return "";
                case 422: return "{\n  \"message\": \"The given data was invalid\",\n  \"errors\": {\n    \"title\": [\"This field is required\"]\n  }\n}";
                case 401: return "{\n  \"message\": \"Unauthenticated\"\n}";
                case 429: return "{\n  \"message\": \"Too many requests\"\n}";
                default: return "{\n  \"message\": \"" + HttpServer.Reason(status) + "\"\n}";
            }
        }

        public void Validate()
        {
            Method = (Method ?? "").Trim().ToUpperInvariant();
            if (Responses == null) Responses = new Dictionary<string, string>();
            if (Rules == null) Rules = new List<AnswerRule>();
            if (!Methods.Contains(Method)) throw new InputException(Lang.T("نوع الطلب يجب أن يكون GET أو POST أو PUT أو PATCH أو DELETE."));
            if (Route == "/") throw new InputException(Lang.T("اكتب مسار الـ API، مثل products أو \u200Eproducts/{id}\u200E."));
            var name = "\u200E" + Method + " " + Route + "\u200E";
            if (Regex.IsMatch(Path.Trim(), "^https?:")) throw new InputException(Lang.T("اكتب المسار فقط دون رابط السيرفر، مثل products."));
            if (Regex.IsMatch(Regex.Replace(Route, @"(?<=/)\{[A-Za-z_]\w*\}(?=/|\z)", ""), @"[\s{}#]")) throw new InputException(name + Lang.T(": المسار غير صحيح. المتغيّر يكون جزءًا كاملًا بين قوسين، مثل \u200Eproducts/{id}\u200E."));
            if (Status < 200 || Status > 599) throw new InputException(name + Lang.T(": حالة الرد يجب أن تكون بين 200 و599."));
            if (!(DelaySeconds >= 0 && DelaySeconds <= 60)) throw new InputException(name + Lang.T(": التأخير يجب أن يكون بين 0 و60 ثانية."));
            if (!string.IsNullOrWhiteSpace(Request) && !(Analyzer.Parse(Request, name + Lang.T("، الطلب")) is Dictionary<string, object>)) throw new InputException(name + Lang.T("، الطلب: يجب أن يكون JSON كائنًا يبدأ بـ { ."));
            foreach (var r in Responses) if (!string.IsNullOrWhiteSpace(r.Value)) Analyzer.Parse(r.Value, name + Lang.T("، رد الحالة ") + r.Key);
            foreach (var r in Rules) r.Validate(name);
        }

        /// <summary>The values of the variables in the path, or null when the path is another one.</summary>
        public Dictionary<string, object> Match(string path)
        {
            var names = new List<string>();
            var pattern = "\\A" + string.Join("/", Route.Split('/').Select(p =>
            {
                if (!p.StartsWith("{")) return Regex.Escape(p);
                names.Add(p.Trim('{', '}'));
                return "([^/]+)";
            })) + "\\z";
            var m = Regex.Match(path, pattern);
            if (!m.Success) return null;
            var values = new Dictionary<string, object>();
            for (var i = 0; i < names.Count; i++) values[names[i]] = m.Groups[i + 1].Value;
            return values;
        }
    }

    public partial class AuthServer
    {
        List<CustomApi> apis = new List<CustomApi>();

        /// <summary>Replaces the custom routes, also while the server runs.</summary>
        public void SetApis(IEnumerable<CustomApi> list)
        {
            var copy = list.Select(a => a.Copy()).ToList();
            CheckApis(copy);
            lock (gate) apis = copy;
        }

        public void CheckApis(List<CustomApi> list)
        {
            foreach (var a in list) a.Validate();
            var twice = list.GroupBy(a => a.Shape).FirstOrDefault(g => g.Count() > 1);
            if (twice != null) throw new InputException(Lang.T("الـ API مكرر: \u200E") + twice.Key + "\u200E.");
            foreach (var a in list)
                if (Routes().Contains(a.Route) && a.Method == (a.Route == Route(Config.ProfilePath) ? "GET" : "POST"))
                    throw new InputException(Lang.T("المسار \u200E") + a.Method + " " + a.Route + Lang.T("\u200E يستخدمه الـ Auth في سيرفر ") + Kind.Title + ".");
        }

        CustomApi FindApi(string method, string path, out Dictionary<string, object> values)
        {
            values = null;
            // products/new wins over products/{id}.
            foreach (var a in apis.Where(a => a.Method == method).OrderBy(a => a.Route.Count(c => c == '{')))
                if ((values = a.Match(path)) != null) return a;
            return null;
        }

        /// <summary>Gives the seconds to wait before the answer is sent.</summary>
        double Answer(CustomApi api, Dictionary<string, object> values, HttpRequest r, HttpResponse response)
        {
            string token; double wait;
            if (api.Protected) Need(Authenticate(r, out token), api.Permission);
            if (AnswerByRule(api, values, r, response, out wait)) return wait;
            var body = new Dictionary<string, object>();
            // An error that the user chose is sent for every request, so the request is not checked then.
            var check = api.Status < 400 && !string.IsNullOrWhiteSpace(api.Request);
            if (check || api.Body.Contains("{{"))
            {
                var form = Regex.IsMatch(r.Header("Content-Type"), "form-urlencoded|multipart/", RegexOptions.IgnoreCase);
                try { body = Body(r); }
                catch (ApiError) { if (check) throw; }
                if (check)
                {
                    var errors = new Dictionary<string, object>();
                    Check(ParseObject(api.Request, ""), body, "", form, errors);
                    if (errors.Count > 0) throw new ApiError(422, "The given data was invalid", errors);
                }
            }
            response.Status = api.Status;
            response.Json = api.Body;
            if (!api.Body.Contains("{{")) return api.DelaySeconds;
            foreach (var q in Form(r.Query)) if (!values.ContainsKey(q.Key)) values[q.Key] = q.Value;
            response.Json = Serialize(Insert(Parse(api.Body), values, body));
            return api.DelaySeconds;
        }

        /// <summary>Replaces {{name}} with a value of the path, the query or the request body.</summary>
        static object Insert(object v, Dictionary<string, object> values, Dictionary<string, object> body)
        {
            var d = v as Dictionary<string, object>;
            if (d != null) return d.ToDictionary(kv => kv.Key, kv => Insert(kv.Value, values, body));
            var l = v as object[];
            if (l != null) return l.Select(x => Insert(x, values, body)).ToArray();
            var s = v as string;
            if (s == null) return v;
            Func<string, object> find = name => { object x; return values.TryGetValue(name, out x) ? x : Analyzer.Get(body, name.Split('.')); };
            var whole = Regex.Match(s, @"\A\{\{\s*([\w.-]+)\s*\}\}\z");
            if (whole.Success)
            {
                // A number in the path or query stays a number.
                var x = find(whole.Groups[1].Value); var t = x as string; int n;
                return t != null && values.ContainsKey(whole.Groups[1].Value) && int.TryParse(t, out n) && n.ToString() == t ? n : x;
            }
            return Regex.Replace(s, @"\{\{\s*([\w.-]+)\s*\}\}", m => Convert.ToString(find(m.Groups[1].Value), System.Globalization.CultureInfo.InvariantCulture));
        }

        static Dictionary<string, object> Form(string text)
        {
            var form = new Dictionary<string, object>();
            foreach (var pair in (text ?? "").Split('&'))
            {
                var at = pair.IndexOf('=');
                if (at > 0) form[Decode(pair.Substring(0, at))] = Decode(pair.Substring(at + 1));
            }
            return form;
        }

        /// <summary>The fields of a multipart body. A file gives its name.</summary>
        static Dictionary<string, object> Multipart(byte[] body, string type)
        {
            var b = Regex.Match(type, "boundary=(?:\"([^\"]+)\"|([^;\\s]+))", RegexOptions.IgnoreCase);
            if (!b.Success) throw new ApiError(400, "No multipart boundary");
            var latin = Encoding.GetEncoding(28591); // one character per byte
            var form = new Dictionary<string, object>();
            foreach (var part in latin.GetString(body).Split(new[] { "--" + b.Groups[1].Value + b.Groups[2].Value }, StringSplitOptions.None))
            {
                var at = part.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                if (at < 0) continue;
                var head = Encoding.UTF8.GetString(latin.GetBytes(part.Substring(0, at)));
                var name = Regex.Match(head, "[;\\s]name=(?:\"([^\"]*)\"|([^;\\s]+))", RegexOptions.IgnoreCase);
                if (!name.Success) continue;
                var file = Regex.Match(head, "[;\\s]filename=(?:\"([^\"]*)\"|([^;\\s]+))", RegexOptions.IgnoreCase);
                var value = part.Substring(at + 4);
                if (value.EndsWith("\r\n", StringComparison.Ordinal)) value = value.Substring(0, value.Length - 2);
                form[name.Groups[1].Value + name.Groups[2].Value] = file.Success ? file.Groups[1].Value + file.Groups[2].Value : Encoding.UTF8.GetString(latin.GetBytes(value));
            }
            return form;
        }

        // ---- Life of the access token ----

        DateTime? lastExpiry;

        /// <summary>When the newest access token ends. Null when there is none.</summary>
        public DateTime? TokenExpiry { get { lock (gate) return lastExpiry; } }

        /// <summary>For the tokens from now on. A token that was already sent carries its own end time.</summary>
        public void SetTokenSeconds(int seconds)
        {
            if (seconds < 1) throw new InputException(Lang.T("مدة التوكن يجب أن تكون ثانية واحدة على الأقل."));
            lock (gate) Config.TokenSeconds = seconds;
        }

        // ---- Docs ----

        void AddApiDocs(Dictionary<string, object> paths, object[] secured)
        {
            foreach (var a in apis)
            {
                var answers = Map();
                foreach (var x in a.Responses.Where(x => x.Key != a.Status.ToString())) answers[x.Key] = Reply(x.Key, x.Value);
                answers[a.Status.ToString()] = Reply(a.Status.ToString(), a.Body);
                var parameters = Regex.Matches(a.Route, @"\{(\w+)\}").Cast<Match>().Select(m => (object)Map("name", m.Groups[1].Value, "in", "path", "required", true, "schema", Map("type", "string"), "example", "1"))
                    .Concat(Form(a.Query).Select(q => (object)Map("name", q.Key, "in", "query", "schema", Map("type", "string"), "example", q.Value))).ToArray();
                var o = Map("summary", Lang.T("API خاص بك") + (a.Protected ? Lang.T(" (محمي)") : ""), "tags", new object[] { "APIs" }, "operationId", a.Method.ToLowerInvariant() + "_api" + Regex.Replace(a.Route, @"\W+", "_"), "parameters", parameters, "responses", answers);
                if (!string.IsNullOrWhiteSpace(a.Request) && a.Method != "GET") o["requestBody"] = Json(Clean(Parse(a.Request)));
                if (a.Protected) o["security"] = secured;
                object at;
                if (!paths.TryGetValue(a.Route, out at)) paths[a.Route] = at = Map();
                ((Dictionary<string, object>)at)[a.Method.ToLowerInvariant()] = o;
            }
        }

        static object Reply(string status, string body)
        {
            var title = HttpServer.Reason(int.Parse(status));
            return string.IsNullOrWhiteSpace(body) || status == "204" ? Map("description", title) : Content(title, Parse(body));
        }
    }
}
