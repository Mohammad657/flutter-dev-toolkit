using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace FlutterAuthGen
{
    /// <summary>
    /// Another answer of a route when the request fits. When has one condition in each line, and all of them must be true:
    /// query.page = 2, header.X-Role != admin, body.user.age > 17, body.title contains pen, path.id exists, query.q missing.
    /// </summary>
    public class AnswerRule
    {
        public string When = "";
        public int Status = 400;
        /// <summary>Empty: the saved answer of the route for this status.</summary>
        public string Response = "";
        public double DelaySeconds;

        class Condition { public string From, Name, Is, Value; }

        static readonly Regex Line = new Regex(@"\A(query|header|body|path)\.([^\s=!<>]+)\s*(?:(=|!=|>|<)\s*(.*)|\s(contains)\s+(.+)|\s(exists|missing))\z", RegexOptions.IgnoreCase);

        List<Condition> Read()
        {
            var list = new List<Condition>();
            foreach (var line in (When ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                var m = Line.Match(line);
                if (!m.Success) throw new InputException(Lang.T("شرط غير مفهوم: ") + "\u200E" + line + "\u200E" + Lang.T("\nأمثلة: \u200Equery.page = 2\u200E أو \u200Eheader.X-Role = admin\u200E أو \u200Ebody.title contains pen\u200E أو \u200Ebody.price missing\u200E"));
                var value = m.Groups[4].Value + m.Groups[6].Value;
                if (value.Length > 1 && value[0] == '"' && value[value.Length - 1] == '"') value = value.Substring(1, value.Length - 2);
                list.Add(new Condition { From = m.Groups[1].Value.ToLowerInvariant(), Name = m.Groups[2].Value, Is = (m.Groups[3].Value + m.Groups[5].Value + m.Groups[7].Value).ToLowerInvariant(), Value = value });
            }
            return list;
        }

        public void Validate(string name)
        {
            if (Read().Count == 0) throw new InputException(name + Lang.T(": اكتب شرطًا واحدًا على الأقل لكل رد شرطي."));
            if (Status < 200 || Status > 599) throw new InputException(name + Lang.T(": حالة الرد يجب أن تكون بين 200 و599."));
            if (!(DelaySeconds >= 0 && DelaySeconds <= 60)) throw new InputException(name + Lang.T(": التأخير يجب أن يكون بين 0 و60 ثانية."));
            if (!string.IsNullOrWhiteSpace(Response)) Analyzer.Parse(Response, name + Lang.T("، رد الحالة ") + Status);
        }

        public bool Fits(HttpRequest r, Dictionary<string, object> path, Dictionary<string, object> query, Dictionary<string, object> body)
        {
            foreach (var c in Read())
            {
                object v = null; var there = false;
                if (c.From == "header") { there = r.Headers.ContainsKey(c.Name); v = r.Header(c.Name); }
                else if (c.From == "path") there = path.TryGetValue(c.Name, out v);
                else if (c.From == "query") there = query.TryGetValue(c.Name, out v);
                else there = Find(body, c.Name, out v);
                if (!True(c, there, v)) return false;
            }
            return true;
        }

        static bool Find(object json, string name, out object value)
        {
            value = json;
            foreach (var part in name.Split('.'))
            {
                var d = value as Dictionary<string, object>; var l = value as object[]; int n;
                if (d != null) { if (!d.TryGetValue(part, out value)) return false; }
                else if (l != null && int.TryParse(part, out n) && n >= 0 && n < l.Length) value = l[n];
                else return false;
            }
            return true;
        }

        static bool True(Condition c, bool there, object v)
        {
            if (c.Is == "exists") return there;
            if (c.Is == "missing") return !there;
            var text = v == null ? "null" : v is bool ? ((bool)v ? "true" : "false") : v is string || v is IFormattable ? Convert.ToString(v, CultureInfo.InvariantCulture) : AuthServer.Serialize(v);
            decimal a, b;
            var numbers = decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out a) & decimal.TryParse(c.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out b);
            if (c.Is == "!=") return !there || !(numbers ? a == b : text == c.Value);
            if (!there) return false;
            if (c.Is == "=") return numbers ? a == b : text == c.Value;
            if (c.Is == "contains") return text.IndexOf(c.Value, StringComparison.OrdinalIgnoreCase) >= 0;
            return numbers && (c.Is == ">" ? a > b : a < b);
        }
    }

    public partial class AuthServer
    {
        /// <summary>Answers with the first rule that fits. The user chose this answer, so the request is not checked against the example.</summary>
        bool AnswerByRule(CustomApi api, Dictionary<string, object> values, HttpRequest r, HttpResponse response, out double delay)
        {
            delay = 0;
            if (api.Rules == null || api.Rules.Count == 0) return false;
            var query = Form(r.Query); Dictionary<string, object> body;
            try { body = Body(r); }
            catch (ApiError) { body = new Dictionary<string, object>(); }
            var rule = api.Rules.FirstOrDefault(x => x.Fits(r, values, query, body));
            if (rule == null) return false;
            string text = rule.Response;
            if (rule.Status == 204) text = "";
            else if (string.IsNullOrWhiteSpace(text) && (!api.Responses.TryGetValue(rule.Status.ToString(), out text) || string.IsNullOrWhiteSpace(text))) text = CustomApi.Example(rule.Status, api.Method);
            response.Status = rule.Status; delay = rule.DelaySeconds;
            foreach (var q in query) if (!values.ContainsKey(q.Key)) values[q.Key] = q.Value;
            response.Json = text.Contains("{{") ? Serialize(Insert(Parse(text), values, body)) : text;
            return true;
        }
    }
}
