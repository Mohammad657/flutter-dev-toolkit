using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using FlutterAuthGen;

namespace ApiContract
{
    /// <summary>Breaking: an app that was made for the first side can fail with the second one.</summary>
    public record Difference(string Operation, string Where, string Text, bool Breaking);

    public static class Compare
    {
        /// <summary>Compares what the app was made for with what the real backend says.</summary>
        public static List<Difference> Contracts(Contract mock, Contract real)
        {
            var list = new List<Difference>();
            foreach (var a in mock.Operations)
            {
                var name = a.ToString(); var b = real.Find(a.Method, a.Path); void Add(string where, string text, bool breaking) => list.Add(new Difference(name, where, text, breaking));
                if (b == null) { Add("", Lang.T("غير موجود في العقد الحقيقي"), true); continue; }
                if (a.Secured != b.Secured) Add("", b.Secured ? Lang.T("يحتاج تسجيل الدخول في العقد الحقيقي فقط") : Lang.T("لا يحتاج تسجيل الدخول في العقد الحقيقي"), b.Secured);
                foreach (var p in b.Parameters.Where(p => p.In is "query" or "header"))
                {
                    var q = a.Parameters.FirstOrDefault(x => x.In == p.In && x.Name.Equals(p.Name, p.In == "header" ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));
                    if (q == null) Add(p.In + "." + p.Name, p.Required ? Lang.T("مطلوب في العقد الحقيقي فقط") : Lang.T("موجود في العقد الحقيقي فقط"), p.Required); else Types(q.Field, p.Field, p.In + "." + p.Name, Add, true);
                }
                foreach (var p in a.Parameters.Where(p => p.In is "query" or "header" && !b.Parameters.Any(x => x.In == p.In && x.Name.Equals(p.Name, StringComparison.OrdinalIgnoreCase)))) Add(p.In + "." + p.Name, Lang.T("غير موجود في العقد الحقيقي"), false);
                if (b.Body != null && a.Body == null) Add("body", Lang.T("مطلوب في العقد الحقيقي فقط"), b.BodyRequired); else if (a.Body != null && b.Body != null) { if (a.BodyType != b.BodyType) Add("body", a.BodyType + " / " + b.BodyType, true); Fields(a.Body, b.Body, "body", Add, true, new()); }
                foreach (var x in a.Answers.Where(x => x.Key < 300))
                {
                    if (!b.Answers.TryGetValue(x.Key, out var y)) { Add(x.Key + "", Lang.T("هذه الحالة غير موجودة في العقد الحقيقي: ") + string.Join(", ", b.Answers.Keys), true); continue; }
                    var mine = x.Value.Body ?? (x.Value.Example == null ? null : Examples.Type(x.Value.Example)); var theirs = y.Body ?? (y.Example == null ? null : Examples.Type(y.Example));
                    if (mine != null && theirs == null) Add(x.Key + "", Lang.T("لا يصف العقد الحقيقي هذا الرد"), false); else if (mine != null) Fields(mine, theirs, x.Key + "", Add, false, new());
                }
            }
            foreach (var o in real.Operations.Where(o => mock.Find(o.Method, o.Path) == null)) list.Add(new Difference(o.ToString(), "", Lang.T("موجود في العقد الحقيقي فقط"), false));
            return list;
        }

        static bool Fits(string expected, string actual) { return expected == "any" || actual == "any" || expected == actual || expected == "number" && actual == "integer"; }
        static bool Types(Field a, Field b, string where, Action<string, string, bool> add, bool request)
        {
            // The app sends requests and reads answers, so the direction is the other way round.
            if (!(request ? Fits(b.Type, a.Type) : Fits(a.Type, b.Type))) { add(where, a.Type + " / " + b.Type, true); return false; }
            return true;
        }

        static void Fields(Field a, Field b, string where, Action<string, string, bool> add, bool request, HashSet<(Field, Field)> seen)
        {
            if (a == null || b == null || !seen.Add((a, b)) || !Types(a, b, where, add, request)) return;
            if (!request && b.Nullable && !a.Nullable && a.Type != "any") add(where, Lang.T("قد يكون null في العقد الحقيقي"), true);
            if (a.Type == "array") { Fields(a.Items, b.Items, where + "[]", add, request, seen); return; }
            if (a.Properties.Count == 0 || b.Properties.Count == 0) return;
            foreach (var p in a.Properties)
            {
                var q = b.Find(p.Name);
                if (q == null) add(where + "." + p.Name, Lang.T("غير موجود في العقد الحقيقي"), !request && p.Required);
                else { if (!request && p.Required && !q.Required) add(where + "." + p.Name, Lang.T("قد يغيب في العقد الحقيقي"), false); Fields(p.Field, q.Field, where + "." + p.Name, add, request, seen); }
            }
            foreach (var q in b.Properties.Where(q => a.Find(q.Name) == null)) add(where + "." + q.Name, request && q.Required ? Lang.T("مطلوب في العقد الحقيقي فقط") : Lang.T("موجود في العقد الحقيقي فقط"), request && q.Required);
        }

        /// <summary>Compares one real answer with its type.</summary>
        public static void Value(Field f, object v, string where, Action<string, string, bool> add, int depth = 0)
        {
            if (f == null || f.Type == "any" || depth > 40) return;
            if (v == null) { if (!f.Nullable) add(where, Lang.T("القيمة null، والعقد لا يسمح بها"), true); return; }
            var type = v switch { string => "string", bool => "boolean", int or long => "integer", IDictionary<string, object> => "object", IList => "array", _ => "number" };
            if (!Fits(f.Type, type)) { add(where, Lang.T("النوع في العقد ") + f.Type + Lang.T("، وفي الرد ") + type, true); return; }
            if (f.Enum.Count > 0 && !f.Enum.Any(e => Convert.ToString(e, CultureInfo.InvariantCulture) == Convert.ToString(v, CultureInfo.InvariantCulture))) add(where, Lang.T("قيمة ليست في قائمة العقد"), true);
            if (v is IDictionary<string, object> d)
            {
                foreach (var p in f.Properties) { if (d.TryGetValue(p.Name, out var x)) { if (x != null || p.Required) Value(p.Field, x, where + "." + p.Name, add, depth + 1); } else if (p.Required) add(where + "." + p.Name, Lang.T("مطلوب في العقد وغير موجود في الرد"), true); }
                if (f.Properties.Count > 0 && f.Values == null) foreach (var k in d.Keys.Where(k => f.Find(k) == null)) add(where + "." + k, Lang.T("موجود في الرد وغير موجود في العقد"), false);
            }
            else if (v is IList l && f.Items != null) { var seen = new HashSet<string>(); foreach (var x in l.Cast<object>().Take(50)) Value(f.Items, x, where + "[]", (w, t, b) => { if (seen.Add(w + t)) add(w, t, b); }, depth + 1); }
        }
    }

    public class Checked { public Operation Operation; public string Url = "", Skipped = ""; /// <summary>No answer at all, or an answer that asks for a sign-in. Neither says anything about the contract.</summary>
        public bool Unreachable, NeedsSignIn; public int Status; public long Milliseconds; public readonly List<Difference> Differences = new(); public bool Ok => Skipped.Length == 0 && !Differences.Any(d => d.Breaking); }

    /// <summary>Why a comparison says nothing about the contract.</summary>
    public static class Obstacle
    {
        public const string Offline = "offline", SignIn = "sign-in";
        /// <summary>Empty when the answers are different for another reason, or not at all.</summary>
        public static string Of(IEnumerable<Checked> answers)
        {
            var tried = answers.Where(a => a.Skipped.Length == 0).ToList(); var bad = tried.Where(a => !a.Ok).ToList(); if (bad.Count == 0) return "";
            return tried.All(a => a.Unreachable) ? Offline : bad.All(a => a.NeedsSignIn) ? SignIn : "";
        }
        public static string Text(string obstacle) { return obstacle == Offline ? Lang.T("لم يصل رد من السيرفر. تأكد من العنوان ومن أنه يعمل.") : Lang.T("يطلب السيرفر تسجيل الدخول. أضف توكنًا صالحًا ثم قارن من جديد."); }
    }

    /// <summary>Sends requests to a backend and compares the answers with the contract. Only GET, unless the user allows the others.</summary>
    public class Probe
    {
        readonly Contract c; readonly Uri root; readonly HttpClient http; readonly Dictionary<string, string> headers;
        readonly Dictionary<string, object> found = new(); // the first item of each list, to open its page
        public Probe(Contract c, string url, Dictionary<string, string> headers = null)
        {
            this.c = c; this.headers = headers ?? new();
            if (!Uri.TryCreate(url.TrimEnd('/') + "/", UriKind.Absolute, out root) || root.Scheme is not ("http" or "https")) throw new InputException(Lang.T("رابط السيرفر غير صحيح: ") + url);
            // A redirect could take the token to another server.
            http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(20) };
        }

        public async Task<List<Checked>> Run(bool changes, Action<Checked> done, CancellationToken ct)
        {
            var list = new List<Checked>();
            // Lists before the pages of their items.
            foreach (var o in c.Operations.OrderBy(o => o.Method == "GET" ? 0 : o.Method == "DELETE" ? 2 : 1).ThenBy(o => o.Path.Count(x => x == '{')).ThenBy(o => o.Path.Length)) { var r = await One(o, changes, ct); list.Add(r); done?.Invoke(r); }
            return list;
        }

        async Task<Checked> One(Operation o, bool changes, CancellationToken ct)
        {
            var r = new Checked { Operation = o }; void Add(string where, string text, bool breaking) => r.Differences.Add(new Difference(o.ToString(), where, text, breaking));
            if (o.Method != "GET" && !changes) { r.Skipped = Lang.T("لم يُرسل، لأنه قد يغيّر بيانات"); return r; }
            if (o.Socket || o.Answers.Values.Any(a => a.Stream)) { r.Skipped = Lang.T("اتصال مفتوح، ولا يُجرَّب تلقائيًا"); return r; }
            var missing = false;
            var path = Regex.Replace(o.Path.Trim('/'), @"\{([^}]+)\}", m =>
            {
                var before = o.Path.Substring(0, o.Path.IndexOf(m.Value, StringComparison.Ordinal)).Trim('/'); var p = o.Parameters.FirstOrDefault(x => x.In == "path" && x.Name == m.Groups[1].Value);
                var v = found.GetValueOrDefault(Regex.Replace(before, @"\{[^}]+\}", "{}")) ?? p?.Field.Example; if (v == null) { missing = true; return ""; }
                return Uri.EscapeDataString(Convert.ToString(v, CultureInfo.InvariantCulture));
            });
            if (missing) { r.Skipped = Lang.T("لا توجد قيمة لمتغيّر المسار"); return r; }
            var query = string.Join("&", o.Parameters.Where(p => p.In == "query" && (p.Required || p.Field.Example != null)).Select(p => Uri.EscapeDataString(p.Name) + "=" + Uri.EscapeDataString(Convert.ToString(Examples.Of(p.Field, p.Name), CultureInfo.InvariantCulture) ?? "")));
            var url = new Uri(root, path + (query.Length > 0 ? "?" + query : "")); r.Url = url.ToString();
            using var m = new HttpRequestMessage(new HttpMethod(o.Method), url); m.Headers.TryAddWithoutValidation("Accept", "application/json");
            if (o.Secured) foreach (var h in headers) m.Headers.TryAddWithoutValidation(h.Key, h.Value);
            foreach (var p in o.Parameters.Where(p => p.In == "header" && p.Required)) m.Headers.TryAddWithoutValidation(p.Name, Convert.ToString(Examples.Of(p.Field, p.Name), CultureInfo.InvariantCulture));
            if (o.Body != null && o.Method != "GET")
            {
                if (o.BodyType == "multipart") { r.Skipped = Lang.T("رفع الملفات لا يُجرَّب تلقائيًا"); return r; }
                var body = o.BodyExample ?? Examples.Of(o.Body); m.Content = o.BodyType == "json" ? new StringContent(AuthServer.Serialize(body), Encoding.UTF8, "application/json") : new FormUrlEncodedContent(((Dictionary<string, object>)body).ToDictionary(x => x.Key, x => Convert.ToString(x.Value, CultureInfo.InvariantCulture)));
            }
            var clock = Stopwatch.StartNew(); string text;
            try { using var a = await http.SendAsync(m, ct); text = await a.Content.ReadAsStringAsync(ct); r.Status = (int)a.StatusCode; }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException && !ct.IsCancellationRequested) { r.Unreachable = true; Add("", Lang.T("لم يصل رد: ") + (e is TaskCanceledException ? "Timeout" : e.Message), true); return r; }
            r.Milliseconds = clock.ElapsedMilliseconds; r.NeedsSignIn = o.Secured && r.Status is (401 or 403);
            if (!o.Answers.TryGetValue(r.Status, out var answer)) { Add(r.Status + "", Lang.T("هذه الحالة غير موجودة في العقد: ") + string.Join(", ", o.Answers.Keys), true); return r; }
            if (r.Status >= 300) Add(r.Status + "", Lang.T("وصل رد خطأ، فلم يُفحص الرد الناجح"), true);
            if (r.Status == 204 || answer.Body == null && answer.Example == null) return r;
            object json; try { json = Analyzer.Parse(text, ""); } catch (InputException) { Add(r.Status + "", Lang.T("الرد ليس JSON"), true); return r; }
            Compare.Value(answer.Body ?? Examples.Type(answer.Example), json, r.Status + "", Add);
            if (o.Method == "GET") Remember(o, json);
            return r;
        }

        /// <summary>The id of the first item, also when the list is inside "data" or a similar field.</summary>
        void Remember(Operation o, object json)
        {
            var list = json as object[] ?? (json as Dictionary<string, object>)?.Values.OfType<object[]>().FirstOrDefault() ?? (json as Dictionary<string, object>)?.Values.OfType<Dictionary<string, object>>().SelectMany(d => d.Values.OfType<object[]>()).FirstOrDefault();
            if (list?.FirstOrDefault() is Dictionary<string, object> first && first.FirstOrDefault(x => Analyzer.Norm(x.Key) is "id" or "uuid") is { Value: string or int or long } id) found[Regex.Replace(o.Path.Trim('/'), @"\{[^}]+\}", "{}")] = id.Value;
        }
    }
}
