using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace FlutterAuthGen
{
    /// <summary>The Swagger and Scalar pages of a running server, and the OpenAPI file that both read.</summary>
    public partial class AuthServer
    {
        public const string SwaggerPath = "/swagger", ScalarPath = "/scalar", OpenApiPath = "/openapi.json";

        // The pages load their scripts from the internet. The version and the hash are fixed, so a changed file does not run.
        const string Cdn = "https://cdn.jsdelivr.net/npm/";
        const string PageStart = "<!doctype html>\n<html><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><link rel=\"icon\" href=\"data:,\"><title>";
        static string Offline { get { return Lang.T("onerror=\"document.body.innerHTML='<p dir=rtl style=&quot;font:16px sans-serif;padding:40px&quot;>تعذّر تحميل الصفحة. تحتاج اتصالًا بالإنترنت. ملف الوصف متاح دونه: <a href=/openapi.json>openapi.json</a></p>'\""); } }
        static string SwaggerPage { get { return PageStart + "Swagger</title>\n"
            + "<link rel=\"stylesheet\" crossorigin=\"anonymous\" href=\"" + Cdn + "swagger-ui-dist@5.36.0/swagger-ui.css\" integrity=\"sha384-z/AtSaOHGn5MJ5auAHXUypohywlIWLBZo1jeGmhdpVIbCnFhxAH92cwdV41oyINc\"></head>\n"
            + "<body><div id=\"docs\"></div>\n"
            + "<script crossorigin=\"anonymous\" src=\"" + Cdn + "swagger-ui-dist@5.36.0/swagger-ui-bundle.js\" integrity=\"sha384-fUpRgC19yPykTqzdrUbdAg8NTiu16NEKf9U12J+IJWCg8/1mEI8f2+PEIz60Wyd+\" " + Offline + "></script>\n"
            + "<script>if (window.SwaggerUIBundle) SwaggerUIBundle({ url: '/openapi.json', dom_id: '#docs', validatorUrl: null, tryItOutEnabled: true, persistAuthorization: false });</script></body></html>"; } }
        static string ScalarPage { get { return PageStart + "Scalar</title></head>\n"
            + "<body><div id=\"docs\"></div>\n"
            + "<script crossorigin=\"anonymous\" src=\"" + Cdn + "@scalar/api-reference@1.89.0/dist/browser/standalone.js\" integrity=\"sha384-xe2T/vWpnA8/GyHv6E94/qAF/Ajwj9UzVI2Q5fRon0voFzu5RRIIc+3+XDsFp5zB\" " + Offline + "></script>\n"
            + "<script>if (window.Scalar) Scalar.createApiReference('#docs', { url: '/openapi.json', telemetry: false, hideClientButton: true, withDefaultFonts: false, agent: { disabled: true }, mcp: { disabled: true }, showDeveloperTools: 'never' });</script></body></html>"; } }

        /// <summary>Answers the pages, which need no sign-in. A route that the user chose with the same name wins.</summary>
        bool Docs(HttpRequest r, HttpResponse response)
        {
            var path = Route(r.Path);
            if (r.Method != "GET" && r.Method != "HEAD" || Routes().Contains(path)) return false;
            if (path == OpenApiPath) response.Json = Serialize(OpenApi(r.Header("Host")));
            else if (path == SwaggerPath || path == ScalarPath)
            {
                response.ContentType = "text/html; charset=utf-8";
                response.Json = path == SwaggerPath ? SwaggerPage : ScalarPage;
            }
            else return false;
            return true;
        }

        static Dictionary<string, object> Map(params object[] pairs)
        {
            var d = new Dictionary<string, object>();
            for (var i = 0; i < pairs.Length; i += 2) d[(string)pairs[i]] = pairs[i + 1];
            return d;
        }

        object OpenApi(string host)
        {
            // The address the page was opened with, so that "Try it" also works from a phone.
            var root = "http://" + (Regex.IsMatch(host, @"\A[A-Za-z0-9.\-:\[\]]+\z") ? host : "localhost:" + Config.Port);
            var schemes = new Dictionary<string, object>();
            if (Kind.Id == "basic") schemes["basic"] = Map("type", "http", "scheme", "basic");
            else if (Kind.KeyHeader) schemes["apiKey"] = Map("type", "apiKey", "in", "header", "name", Config.ApiKeyHeader);
            else if (Kind.Id == "session") schemes["session"] = Map("type", "apiKey", "in", "cookie", "name", "session_id", "description", Lang.T("نفّذ تسجيل الدخول أولًا، والمتصفح يحفظ الـ Cookie ويرسله وحده."));
            else
            {
                // The Authorize window can sign in by itself only with the standard OAuth2 names.
                if (Kind.Id == "oauth2" && sample.ContainsKey("username") && sample.ContainsKey("password") && tokenPath.Count == 1 && tokenPath[0] == "access_token")
                    schemes["oauth2"] = Map("type", "oauth2", "flows", Map("password", Map("tokenUrl", root + Route(Config.LoginPath), "scopes", Map())));
                schemes["bearer"] = Map("type", "http", "scheme", "bearer");
            }
            var secured = schemes.Keys.Select(k => (object)Map(k, new object[0])).ToArray();

            var paths = new Dictionary<string, object>();
            Action<string, string, string, object, string, object, bool> add = (method, path, title, body, status, answer, locked) =>
            {
                var responses = Map(status, Content(Lang.T("نجاح"), answer));
                if (body != null) responses["422"] = Content(Lang.T("حقول ناقصة أو خاطئة"), Map("message", "The given data was invalid", "errors", Map("field", new object[] { "This field is required" })));
                if (locked || path == Route(Config.LoginPath) || path == Route(Config.RefreshPath)) responses["401"] = Content(Lang.T("غير مصرّح"), Map("message", "Unauthenticated"));
                var o = Map("summary", title, "operationId", method + path.Replace('/', '_'), "responses", responses);
                if (body != null) o["requestBody"] = body;
                if (locked) o["security"] = secured;
                paths[path] = Map(method, o);
            };

            var idLeaf = Leaves(sample).First(l => l.Key == identifier);
            if (Kind.SendCode) add("post", Route(Config.SendCodePath), Lang.T("طلب الرمز"), Json(Map(idLeaf.Path.Last(), idLeaf.Value)), "200", Message("Code sent"), false);

            var login = (Dictionary<string, object>)Clean(sample);
            var form = Kind.Id == "oauth2" && !login.Values.Any(v => v is Dictionary<string, object>);
            var refreshName = refreshPath == null ? null : refreshPath.Last();
            var shared = HasRefresh && Route(Config.RefreshPath) == Route(Config.LoginPath);
            var loginSchema = Schema(login);
            if (shared)
            {
                // One route for sign-in and refresh: grant_type decides, so only that field is always needed.
                var fields = (Dictionary<string, object>)loginSchema["properties"];
                var grant = login.Keys.FirstOrDefault(k => Analyzer.Norm(k) == "granttype") ?? "grant_type";
                fields[grant] = Map("type", "string", "enum", new object[] { "password", "refresh_token" }, "example", "password");
                fields[refreshName ?? "refresh_token"] = Map("type", "string", "description", Lang.T("فقط مع grant_type=refresh_token"));
                loginSchema["required"] = new object[] { grant };
            }
            var loginBody = Map("required", true, "content", Map(form ? "application/x-www-form-urlencoded" : "application/json", shared ? Map("schema", loginSchema) : Map("schema", loginSchema, "example", login)));
            add("post", Route(Config.LoginPath), shared ? Lang.T("تسجيل الدخول وتحديث التوكن") : Lang.T("تسجيل الدخول"), loginBody, "200", Parse(Config.Response), false);

            if (HasRegister) add("post", Route(Config.RegisterPath), Lang.T("إنشاء حساب"), Json(NewUser()), "201", Parse(Config.RegisterResponse.Trim().Length > 0 ? Config.RegisterResponse : Config.Response), false);
            if (HasRefresh && !shared)
                add("post", Route(Config.RefreshPath), Lang.T("تحديث التوكن"), refreshName == null ? null : Json(Map(refreshName, "")), "200",
                    Parse(Config.RefreshResponse.Trim().Length > 0 ? Config.RefreshResponse : Config.Response), refreshName == null);
            add("get", Route(Config.ProfilePath), Lang.T("بيانات المستخدم (محمي)"), null, "200", Profile(accounts[0]), true);
            if (HasLogout) add("post", Route(Config.LogoutPath), Lang.T("تسجيل الخروج"), null, "200", Message("Signed out"), true);

            AddApiDocs(paths, secured);
            AddRecordDocs(paths, secured);
            return Map("openapi", "3.0.3",
                "info", Map("title", Kind.Title, "version", "1.0.0", "description", Kind.Description + Lang.T(".\n\nطريقة الإرسال: `") + HowSent + Lang.T("`\n\nأي مسار آخر محمي، ويرد بـ 200 إذا كان الدخول صحيحًا.")),
                "servers", new object[] { Map("url", root) },
                "paths", paths,
                "components", Map("securitySchemes", schemes));
        }

        static Dictionary<string, object> Json(object example)
        {
            return Map("required", true, "content", Map("application/json", Map("schema", Schema(example), "example", example)));
        }

        static Dictionary<string, object> Content(string title, object example)
        {
            return Map("description", title, "content", Map("application/json", Map("schema", Schema(example), "example", example)));
        }

        /// <summary>The sample as it is really sent: "=mobile" means the fixed value mobile.</summary>
        static object Clean(object v)
        {
            var d = v as Dictionary<string, object>;
            if (d != null) return d.ToDictionary(kv => kv.Key, kv => Clean(kv.Value));
            return IsConstant(v) ? ((string)v).Substring(1) : v;
        }

        /// <summary>A register example that is not the test account, so that it works at the first try.</summary>
        object NewUser()
        {
            var body = (Dictionary<string, object>)Clean(sample);
            foreach (var k in body.Keys.Where(k => Analyzer.Norm(k) == "granttype").ToList()) body.Remove(k);
            var id = Leaves(body).First(l => l.Key == identifier);
            var text = id.Value as string;
            object other;
            if (text == null) other = Convert.ToInt64(id.Value) + 1;
            else if (text.Contains("@")) other = "new." + text;
            else if (char.IsDigit(text[text.Length - 1])) other = text.Substring(0, text.Length - 1) + (text.EndsWith("9") ? "0" : ((char)(text[text.Length - 1] + 1)).ToString());
            else other = text + "2";
            Set(body, id.Path, other);
            var user = Analyzer.ReadResponse(Parse(Config.Response)).UserObject;
            if (user != null && user.ContainsKey("name") && !body.ContainsKey("name")) body["name"] = "New User";
            return body;
        }

        static Dictionary<string, object> Schema(object v)
        {
            var d = v as Dictionary<string, object>;
            if (d != null)
            {
                var s = Map("type", "object", "properties", d.ToDictionary(kv => kv.Key, kv => (object)Schema(kv.Value)));
                var needed = d.Where(kv => kv.Value != null).Select(kv => (object)kv.Key).ToArray();
                if (needed.Length > 0) s["required"] = needed;
                return s;
            }
            var list = v as System.Collections.IList;
            if (list != null) return Map("type", "array", "items", list.Count > 0 ? Schema(list[0]) : Map());
            if (v == null) return Map("nullable", true);
            var type = v is string ? "string" : v is bool ? "boolean" : v is int || v is long ? "integer" : "number";
            var result = Map("type", type, "example", v);
            if (type == "integer") result["format"] = "int64";
            return result;
        }
    }
}
