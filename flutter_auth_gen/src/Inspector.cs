using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FlutterAuthGen
{
    /// <summary>One request and its answer. Tokens, passwords, codes and cookies are hidden before it is made, so nothing that shows or saves it can leak them.</summary>
    public class Exchange
    {
        public int Number;
        public DateTime Time;
        public string Server = "", Method = "", Path = "", Query = "", RequestBody = "", ResponseBody = "";
        public List<KeyValuePair<string, string>> RequestHeaders = new List<KeyValuePair<string, string>>(), ResponseHeaders = new List<KeyValuePair<string, string>>();
        public int Status;
        public long Milliseconds;

        public string Target { get { return Path + (Query.Length > 0 ? "?" + Query : ""); } }

        /// <summary>One line of JSON.</summary>
        public string ToJson()
        {
            Func<List<KeyValuePair<string, string>>, object> headers = l => { var d = new Dictionary<string, object>(); foreach (var h in l) d[h.Key] = d.ContainsKey(h.Key) ? d[h.Key] + ", " + h.Value : h.Value; return d; };
            return AuthServer.Serialize(new Dictionary<string, object>
            {
                { "number", Number }, { "time", Time.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) }, { "server", Server }, { "method", Method }, { "path", Path }, { "query", Query },
                { "status", Status }, { "milliseconds", Milliseconds }, { "requestHeaders", headers(RequestHeaders) }, { "requestBody", RequestBody }, { "responseHeaders", headers(ResponseHeaders) }, { "responseBody", ResponseBody }
            });
        }
    }

    public partial class AuthServer
    {
        public const string Hidden = "••••••";
        const int Kept = 200, MaxShown = 20000;
        readonly List<Exchange> exchanges = new List<Exchange>();
        int number;

        /// <summary>Called for every request, on the thread of the request. The pages of the docs are left out.</summary>
        public Action<Exchange> Seen;

        /// <summary>The last requests, the oldest first.</summary>
        public List<Exchange> Exchanges() { lock (exchanges) return exchanges.ToList(); }

        void Record(HttpRequest r, HttpResponse response, DateTime time, long milliseconds)
        {
            var path = Route(r.Path);
            if (r.Method == "GET" && (path == SwaggerPath || path == ScalarPath || path == OpenApiPath)) return;
            var secrets = new HashSet<string>();
            var e = new Exchange { Time = time, Server = Kind.Id, Method = r.Method, Status = response.Status, Milliseconds = milliseconds };
            foreach (var h in r.Headers) e.RequestHeaders.Add(new KeyValuePair<string, string>(h.Key, SafeHeader(h.Key, h.Value, secrets)));
            foreach (var h in response.Headers) e.ResponseHeaders.Add(new KeyValuePair<string, string>(h.Key, SafeHeader(h.Key, h.Value, secrets)));
            e.RequestBody = SafeBody(r.Body, r.Header("Content-Type"), secrets);
            e.ResponseBody = SafeText(response.Json, secrets);
            e.Query = SafeForm(r.Query, secrets);
            // The same value can also be in another place, such as a path or a message.
            lock (gate)
            {
                foreach (var t in access.Keys.Concat(refresh.Keys).Concat(grants.Keys)) secrets.Add(t);
                foreach (var a in accounts) if (a.Pass.Length >= 6) secrets.Add(a.Pass);
            }
            var all = secrets.Where(s => s.Length >= 6).OrderByDescending(s => s.Length).ToList();
            Func<string, string> clean = s => { foreach (var x in all) s = s.Replace(x, Hidden); return s; };
            e.Path = clean(r.Path); e.Query = clean(e.Query); e.RequestBody = clean(e.RequestBody); e.ResponseBody = clean(e.ResponseBody);
            foreach (var list in new[] { e.RequestHeaders, e.ResponseHeaders }) for (var i = 0; i < list.Count; i++) list[i] = new KeyValuePair<string, string>(list[i].Key, clean(list[i].Value));
            lock (exchanges) { e.Number = ++number; exchanges.Add(e); if (exchanges.Count > Kept) exchanges.RemoveAt(0); }
            var seen = Seen;
            if (seen != null) seen(e);
        }

        // ---- Hiding ----

        bool Private(string key)
        {
            var n = Analyzer.Norm(key);
            if (n == "tokentype" || n.Contains("expires")) return false;
            return IsSecret(n) || Regex.IsMatch(n, "token|passw|verifier|secret|apikey|jwt|credential|authorization|otp|pincode|^(access|refresh|key|pwd|cvv)$");
        }

        string SafeHeader(string name, string value, HashSet<string> secrets)
        {
            if (Regex.IsMatch(name, @"\A(cookie|set-cookie)\z", RegexOptions.IgnoreCase))
                // Only the first part of Set-Cookie is a value. Path and Max-Age are not private.
                return Regex.Replace(value, name.Length > 6 ? @"\A([^=;]+)=([^;]*)" : @"([^=;\s]+)=([^;]*)", m => { secrets.Add(m.Groups[2].Value); return m.Groups[1].Value + "=" + Hidden; });
            if (!Regex.IsMatch(name, @"authorization|token|secret|password|api-?key", RegexOptions.IgnoreCase) && !(Kind.KeyHeader && name.Equals(Config.ApiKeyHeader, StringComparison.OrdinalIgnoreCase))) return value;
            var scheme = Regex.Match(value, @"\A(Bearer|Basic|Digest)\s+", RegexOptions.IgnoreCase).Value;
            secrets.Add(value.Substring(scheme.Length));
            return scheme + Hidden;
        }

        string SafeBody(byte[] body, string type, HashSet<string> secrets)
        {
            if (body.Length == 0) return "";
            if (type.IndexOf("multipart/", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                try { return Serialize(Safe(Multipart(body, type), secrets)); }
                catch (ApiError) { return NotShown(body.Length); }
            }
            var text = Encoding.UTF8.GetString(body);
            return type.IndexOf("form-urlencoded", StringComparison.OrdinalIgnoreCase) >= 0 ? SafeForm(text, secrets) : SafeText(text, secrets);
        }

        /// <summary>A text that is not JSON is not shown, because nobody knows where a password in it would be.</summary>
        string SafeText(string text, HashSet<string> secrets)
        {
            if (text.Trim().Length == 0) return "";
            object json;
            try { json = Analyzer.Parse(text, ""); }
            catch (InputException) { return NotShown(text.Length); }
            var safe = Serialize(Safe(json, secrets));
            return safe.Length > MaxShown ? NotShown(text.Length) : safe;
        }

        static string NotShown(int length) { return Lang.T("(غير معروض، الحجم: ") + length + ")"; }

        string SafeForm(string text, HashSet<string> secrets)
        {
            return string.Join("&", text.Split('&').Select(p =>
            {
                var at = p.IndexOf('=');
                if (at < 0) return p;
                string name = p, value = "";
                try { name = Decode(p.Substring(0, at)); value = Decode(p.Substring(at + 1)); }
                catch (UriFormatException) { }
                if (!Private(name)) return p;
                secrets.Add(value); secrets.Add(p.Substring(at + 1));
                return p.Substring(0, at + 1) + Hidden;
            }));
        }

        object Safe(object json, HashSet<string> secrets, bool hide = false)
        {
            var d = json as Dictionary<string, object>;
            if (d != null)
            {
                var result = new Dictionary<string, object>();
                foreach (var kv in d) result[kv.Key] = Safe(kv.Value, secrets, hide || Private(kv.Key) && !IsMessage(kv.Value));
                return result;
            }
            var list = json as object[];
            if (list != null) return list.Select(x => Safe(x, secrets, hide)).ToArray();
            if (json == null || json is bool) return json;
            var text = Convert.ToString(json, CultureInfo.InvariantCulture);
            // A JWT is a token under every name.
            if (!hide && !(json is string && Regex.IsMatch(text, @"\AeyJ[\w-]+\.[\w-]+\.[\w-]*\z"))) return json;
            if (text.Length == 0) return json;
            secrets.Add(text);
            return Hidden;
        }

        /// <summary>The error of a field, such as "password": ["This field is required"].</summary>
        static bool IsMessage(object value) { var l = value as object[]; return l != null && l.Length > 0 && l.All(x => x is string && ((string)x).Contains(" ")); }
    }
}
