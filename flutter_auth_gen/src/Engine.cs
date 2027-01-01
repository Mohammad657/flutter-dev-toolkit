using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace FlutterAuthGen
{
    /// <summary>An error caused by the input. Its text is shown to the user.</summary>
    public class InputException : Exception
    {
        public InputException(string message) : base(message) { }
    }

    /// <summary>Everything the user enters. Also the format of the CLI config file.</summary>
    public class GenConfig
    {
        public string ProjectName = "";
        public string Org = "com.example";
        public string OutputDir = "";
        public string FlutterPath = "";
        public string Platforms = "android,ios";
        public string Language = "ar";
        public string BaseUrl = "";
        /// <summary>Other backends for the flavors dev and staging. BaseUrl is then the one of prod.</summary>
        public string DevUrl = "";
        public string StagingUrl = "";
        public string SignInPath = "";
        public string SignInRequest = "";
        public string SignInResponse = "";
        public bool SignInForm = false;
        /// <summary>The sign-in page of the server, for Authorization Code with PKCE. SignInPath is then the address of the tokens, and SignInRequest is not needed.</summary>
        public string AuthorizePath = "";
        public string ClientId = "";
        public string Scope = "openid profile email offline_access";
        /// <summary>Empty: made from the name of the app.</summary>
        public string RedirectUri = "";
        public bool SignUpEnabled = false;
        public string SignUpPath = "";
        public string SignUpRequest = "";
        public string SignUpResponse = "";
        public bool SignUpForm = false;
        /// <summary>auto, refresh or permanent.</summary>
        public string TokenMode = "auto";
        public string RefreshPath = "";
        public string RefreshRequest = "";
        public string RefreshResponse = "";
        public string LogoutPath = "";
        /// <summary>How requests show who sends them: bearer, api_key, cookie or basic.</summary>
        public string AuthType = "bearer";
        public string ApiKeyHeader = "X-API-Key";
        /// <summary>For codes by SMS or email: the request that sends the code. Its fields are some of the fields of sign-in.</summary>
        public string SendCodePath = "";
        public string SendCodeRequest = "";
        public bool RefreshForm = false;
        /// <summary>cubit, bloc or riverpod.</summary>
        public string State = "cubit";
        /// <summary>The models of features: plain, json_serializable or freezed.</summary>
        public string Models = "plain";
        /// <summary>Without a connection the app shows the last answers, and changes wait until they can be sent.</summary>
        public bool Offline = false;
        /// <summary>Optional dotted paths that replace the detected ones.</summary>
        public string AccessTokenPath = "";
        public string RefreshTokenPath = "";
        public string UserPath = "";
    }

    public class Field
    {
        public string Name;      // Dart name
        public string Kind;      // string, int, double, bool, or list with its ListType
        public string ListType;
        public bool Nullable;
        /// <summary>Not sent when it is null.</summary>
        public bool Omit;
        public bool Password, Confirm, Email, Phone, UserName;
        public string Label;
        public object Sample;
        public string DartType { get { return (Kind == "string" ? "String" : Kind == "list" ? ListType : Kind == "file" ? "AppFile" : Kind) + (Nullable ? "?" : ""); } }
        public string LabelConst { get { return "field" + char.ToUpperInvariant(Name[0]) + Name.Substring(1); } }
    }

    public class ResponseInfo
    {
        public List<string> Access, Refresh, User;
        public Dictionary<string, object> UserObject;
    }

    public class Analysis
    {
        public ResponseInfo SignIn, SignUp, Refresh;
        public bool UseRefresh;
        public bool SignInIsJwt;
        /// <summary>The settings, with what follows from them.</summary>
        public GenConfig Used;
        public List<Field> SignInFields, SignUpFields;
        public object SignInBody, SignUpBody, RefreshBody, CodeBody;
        /// <summary>The fields of sign-in that ask for a code.</summary>
        public List<Field> CodeFields;
        public bool Browser; public string RedirectUri;
        public string AuthType, Header; public bool Given { get { return AuthType == "cookie" || AuthType == "basic"; } }

        public string Summary()
        {
            var s = new StringBuilder();
            if (AuthType != "bearer") s.AppendLine(Lang.T("طريقة الدخول: ") + (AuthType == "cookie" ? "Session Cookie" : AuthType == "basic" ? "Basic Auth" : "API Key") + "  \u200E" + Header + "\u200E");
            if (Browser) s.AppendLine(Lang.T("الدخول في المتصفح مع PKCE، والعودة إلى: ") + "\u200E" + RedirectUri + "\u200E");
            if (CodeFields != null) s.AppendLine(Lang.T("يُرسل رمز أولًا إلى: ") + string.Join(Lang.T("، "), CodeFields.Select(f => f.Name)));
            if (!Given) s.AppendLine(Lang.T("التوكن: ") + string.Join(".", SignIn.Access) + (SignInIsJwt ? Lang.T("، بصيغة JWT") : Lang.T("، ليس JWT في المثال")));
            if (AuthType == "bearer") s.AppendLine(Lang.T("توكن التحديث: ") + (SignIn.Refresh == null ? Lang.T("غير موجود") : string.Join(".", SignIn.Refresh)));
            s.AppendLine(Lang.T("بيانات المستخدم: ") + (SignIn.User == null ? Lang.T("غير موجودة") : SignIn.User.Count == 0 ? Lang.T("في جذر الرد") : string.Join(".", SignIn.User)));
            if (!Browser) s.AppendLine(Lang.T("حقول تسجيل الدخول: ") + string.Join(Lang.T("، "), SignInFields.Select(f => f.Name)));
            if (SignUpFields != null)
            {
                s.AppendLine(Lang.T("حقول إنشاء الحساب: ") + string.Join(Lang.T("، "), SignUpFields.Select(f => f.Name)));
                s.AppendLine(Lang.T("بعد إنشاء الحساب: ") + (SignUp.Access != null ? Lang.T("يدخل المستخدم مباشرة") : Lang.T("ينتقل إلى صفحة تسجيل الدخول (لا توكن في الرد)")));
            }
            s.Append(Lang.T("إدارة الجلسة: ") + (UseRefresh
                ? Lang.T("تحديث التوكن تلقائيًا")
                : Lang.T("توكن بلا تحديث، والرد 401 ينهي الجلسة")));
            return s.ToString();
        }
    }

    public static class Analyzer
    {
        static readonly string[] AccessKeys = { "accesstoken", "token", "jwt", "jwttoken", "authtoken", "bearertoken", "apitoken", "apikey", "access", "idtoken" };
        static readonly string[] RefreshKeys = { "refreshtoken", "refresh" };
        static readonly string[] UserKeys = { "user", "userdata", "userinfo", "profile", "account", "customer", "member" };
        static readonly string[] IdentityKeys = { "id", "userid", "email", "name", "username", "fullname", "firstname", "phone", "mobile" };
        static readonly string[] TokenMeta = { "tokentype", "expiresin", "expiresat", "expires", "expiry", "success", "status", "message", "code" };

        public static string Norm(string key) { return Regex.Replace(key, "[^A-Za-z0-9]", "").ToLowerInvariant(); }

        public static object Parse(string json, string what)
        {
            try
            {
                var s = new JavaScriptSerializer();
                s.MaxJsonLength = 20000000;
                return s.DeserializeObject(json);
            }
            catch (Exception e)
            {
                throw new InputException(what + Lang.T(": صيغة JSON غير صحيحة. راجع الأقواس والفواصل وعلامات التنصيص.\n") + Place(e, json));
            }
        }

        /// <summary>The line of the mistake. The message of .NET is in English and names a position that nobody can count.</summary>
        static string Place(Exception e, string json)
        {
            var line = 0;
#if NET
            var inner = e.InnerException as System.Text.Json.JsonException; if (inner != null && inner.LineNumber != null) line = (int)inner.LineNumber.Value + 1;
#else
            var m = Regex.Match(e.Message, @"\((\d+)\)"); if (m.Success) line = json.Take(Math.Min(int.Parse(m.Groups[1].Value), json.Length)).Count(c => c == '\n') + 1;
#endif
            return line == 0 ? e.Message : Lang.T("السطر: ") + line;
        }

        static Dictionary<string, object> ParseObject(string json, string what)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InputException(what + Lang.T(": الحقل فارغ."));
            var d = Parse(json, what) as Dictionary<string, object>;
            if (d == null) throw new InputException(what + Lang.T(": يجب أن يكون JSON كائنًا يبدأ بـ { ."));
            return d;
        }

        public static object Get(object json, IEnumerable<string> path)
        {
            foreach (var key in path)
            {
                var d = json as Dictionary<string, object>;
                if (d == null || !d.TryGetValue(key, out json)) return null;
            }
            return json;
        }

        static IEnumerable<List<string>> Leaves(object json, List<string> prefix)
        {
            var d = json as Dictionary<string, object>;
            if (d == null) { yield return prefix; yield break; }
            foreach (var kv in d)
                foreach (var leaf in Leaves(kv.Value, new List<string>(prefix) { kv.Key }))
                    yield return leaf;
        }

        static bool InRefresh(List<string> path) { return path.Any(k => Norm(k).Contains("refresh")); }

        static List<string> FindRefresh(object json)
        {
            return Leaves(json, new List<string>())
                .Where(p => p.Count > 0 && Get(json, p) is string && InRefresh(p))
                .FirstOrDefault(p => RefreshKeys.Contains(Norm(p.Last())) || Norm(p.Last()) == "token");
        }

        static List<string> FindAccess(object json)
        {
            return Leaves(json, new List<string>())
                .Where(p => p.Count > 0 && Get(json, p) is string && !InRefresh(p) && AccessKeys.Contains(Norm(p.Last())))
                .OrderBy(p => Array.IndexOf(AccessKeys, Norm(p.Last())))
                .ThenBy(p => p.Count)
                .FirstOrDefault();
        }

        static List<string> FindUser(object json)
        {
            var queue = new Queue<List<string>>();
            queue.Enqueue(new List<string>());
            List<string> identity = null;
            while (queue.Count > 0)
            {
                var path = queue.Dequeue();
                var d = Get(json, path) as Dictionary<string, object>;
                if (d == null) continue;
                if (path.Count > 0 && UserKeys.Contains(Norm(path.Last()))) return path;
                if (identity == null && d.Any(kv => !(kv.Value is IDictionary) && IdentityKeys.Contains(Norm(kv.Key)))) identity = path;
                foreach (var kv in d) queue.Enqueue(new List<string>(path) { kv.Key });
            }
            return identity;
        }

        static List<string> Override(string dotted, object json, string what, bool wantObject)
        {
            var path = dotted.Trim().Split('.').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
            var value = Get(json, path);
            if (wantObject ? !(value is Dictionary<string, object>) : value == null || value is IDictionary || value is object[])
                throw new InputException(what + Lang.T(": المسار \"") + dotted + Lang.T("\" غير موجود في رد تسجيل الدخول."));
            return path;
        }

        public static ResponseInfo ReadResponse(object json)
        {
            var info = new ResponseInfo { Access = FindAccess(json), Refresh = FindRefresh(json), User = FindUser(json) };
            if (info.User != null) info.UserObject = Get(json, info.User) as Dictionary<string, object>;
            return info;
        }

        /// <summary>User fields without tokens and response metadata.</summary>
        public static bool IsUserField(string key, List<string> userPath)
        {
            var n = Norm(key);
            if (AccessKeys.Contains(n) || n.Contains("refresh") || n.Contains("password")) return false;
            var named = userPath.Count > 0 && UserKeys.Contains(Norm(userPath.Last()));
            return named || !TokenMeta.Contains(n) && n != "tokens";
        }

        static GenConfig Copy(GenConfig c) { var r = new GenConfig(); foreach (var f in typeof(GenConfig).GetFields()) if (!f.IsStatic) f.SetValue(r, f.GetValue(c)); return r; }

        static bool IsJwt(object value)
        {
            var s = value as string;
            return s != null && Regex.IsMatch(s, @"^eyJ[\w-]*\.[\w-]+\.[\w-]*$");
        }

        public static Analysis Run(GenConfig c)
        {
            if (string.IsNullOrWhiteSpace(c.SignInPath)) throw new InputException(Lang.T("تسجيل الدخول: أدخل مسار الـ API."));
            if (!StateStyle.All.Contains(c.State)) throw new InputException(Lang.T("إدارة الحالة يجب أن تكون cubit أو bloc أو riverpod."));
            if (!Generator.ModelKinds.Contains(c.Models)) throw new InputException(Lang.T("المودلز يجب أن تكون plain أو json_serializable أو freezed."));
            var a = new Analysis { AuthType = string.IsNullOrWhiteSpace(c.AuthType) ? "bearer" : c.AuthType.Trim() };
            if (!new[] { "bearer", "api_key", "cookie", "basic" }.Contains(a.AuthType)) throw new InputException(Lang.T("طريقة الدخول يجب أن تكون bearer أو api_key أو cookie أو basic."));
            a.Header = a.AuthType == "cookie" ? "Cookie" : a.AuthType == "api_key" ? (c.ApiKeyHeader ?? "").Trim() : "Authorization";
            if (!Regex.IsMatch(a.Header, @"\A[A-Za-z][\w-]*\z")) throw new InputException(Lang.T("اسم الـ Header غير صحيح. مثال: X-API-Key"));
            if (a.AuthType != "bearer" && (c.TokenMode == "refresh" || !string.IsNullOrWhiteSpace(c.RefreshPath))) throw new InputException(Lang.T("تحديث التوكن يعمل مع Bearer فقط."));
            if (a.AuthType == "cookie" && (c.Platforms ?? "").Split(',').Contains("web")) throw new InputException(Lang.T("المتصفح يحفظ الـ Cookie بنفسه ولا يعطيها للتطبيق، فلا يعمل هذا النوع مع الويب. أزل منصة web."));
            var response = ParseObject(c.SignInResponse, Lang.T("رد تسجيل الدخول"));
            a.SignIn = ReadResponse(response);
            if (!string.IsNullOrWhiteSpace(c.AccessTokenPath)) a.SignIn.Access = Override(c.AccessTokenPath, response, Lang.T("مسار التوكن"), false);
            if (!string.IsNullOrWhiteSpace(c.RefreshTokenPath)) a.SignIn.Refresh = Override(c.RefreshTokenPath, response, Lang.T("مسار توكن التحديث"), false);
            if (!string.IsNullOrWhiteSpace(c.UserPath))
            {
                a.SignIn.User = Override(c.UserPath, response, Lang.T("مسار المستخدم"), true);
                a.SignIn.UserObject = (Dictionary<string, object>)Get(response, a.SignIn.User);
            }
            if (a.Given) a.SignIn.Access = a.SignIn.Refresh = null;
            else if (a.SignIn.Access == null)
                throw new InputException(Lang.T("لم أجد التوكن في رد تسجيل الدخول. اكتب مساره في صفحة التوكن، مثل data.my_token."));
            a.SignInIsJwt = !a.Given && IsJwt(Get(response, a.SignIn.Access));

            a.SignInFields = new List<Field>(); a.Browser = !string.IsNullOrWhiteSpace(c.AuthorizePath);
            if (a.Browser)
            {
                if (a.AuthType != "bearer") throw new InputException(Lang.T("الدخول في المتصفح يعمل مع Bearer فقط."));
                if (string.IsNullOrWhiteSpace(c.ClientId)) throw new InputException(Lang.T("الدخول في المتصفح يحتاج Client ID."));
                if ((c.Platforms ?? "").Split(',').Any(p => p == "web" || p == "windows")) throw new InputException(Lang.T("الدخول في المتصفح يعمل مع Android وiOS فقط. أزل المنصات الأخرى."));
                if (c.SignUpEnabled || !string.IsNullOrWhiteSpace(c.SendCodePath)) throw new InputException(Lang.T("مع الدخول في المتصفح، إنشاء الحساب والرموز في صفحة السيرفر. أوقفهما هنا."));
                a.RedirectUri = string.IsNullOrWhiteSpace(c.RedirectUri) ? Regex.Replace((c.Org ?? "") + "." + (c.ProjectName ?? ""), "_", "-").ToLowerInvariant() + "://signin" : c.RedirectUri.Trim();
                // Https addresses need files on the website of the app.
                if (!Regex.IsMatch(a.RedirectUri, @"\A[a-z][a-z0-9+.-]*:/\S*\z") || Regex.IsMatch(a.RedirectUri, @"\A(https?|file|content|data|javascript):|[?#$\x27""<>&\\]")) throw new InputException(Lang.T("عنوان العودة يجب أن يكون خاصًا بالتطبيق، مثل com.example.my-app://signin"));
                a.SignInBody = new Dictionary<string, object> { { "grant_type", "authorization_code" }, { "code", new Code("code") }, { "redirect_uri", new Code("ApiEndpoints.signInBack") }, { "client_id", new Code("ApiEndpoints.clientId") }, { "code_verifier", new Code("verifier") } };
                c = Copy(c); c.SignInForm = true;
            }
            else a.SignInBody = Fields.Read(ParseObject(c.SignInRequest, Lang.T("طلب تسجيل الدخول")), a.SignInFields, c.Language);

            if (a.AuthType == "basic" && (a.SignInFields.All(f => !f.Password) || a.SignInFields.All(f => f.Password || f.Kind != "string"))) throw new InputException(Lang.T("Basic Auth يحتاج في طلب الدخول حقلًا للمستخدم وحقلًا لكلمة المرور."));
            if (!string.IsNullOrWhiteSpace(c.SendCodePath))
            {
                var fields = new List<Field>(); a.CodeBody = Fields.Read(ParseObject(c.SendCodeRequest, Lang.T("طلب إرسال الرمز")), fields, c.Language);
                a.CodeFields = fields.Select(f => a.SignInFields.FirstOrDefault(x => x.Name == f.Name)).ToList();
                if (fields.Count == 0 || a.CodeFields.Contains(null)) throw new InputException(Lang.T("حقول طلب إرسال الرمز يجب أن تكون من حقول تسجيل الدخول، مثل phone."));
                if (a.CodeFields.Count == a.SignInFields.Count) throw new InputException(Lang.T("طلب تسجيل الدخول يحتاج حقلًا للرمز، مثل code."));
            }

            if (c.SignUpEnabled)
            {
                if (string.IsNullOrWhiteSpace(c.SignUpPath)) throw new InputException(Lang.T("إنشاء الحساب: أدخل مسار الـ API."));
                var up = ParseObject(c.SignUpResponse, Lang.T("رد إنشاء الحساب"));
                a.SignUp = ReadResponse(up);
                // The same paths as in sign-in win when they exist here too.
                if (a.Given) a.SignUp.Access = a.SignUp.Refresh = null;
                else if (Get(up, a.SignIn.Access) is string) a.SignUp.Access = a.SignIn.Access;
                if (a.SignIn.Refresh != null && Get(up, a.SignIn.Refresh) is string) a.SignUp.Refresh = a.SignIn.Refresh;
                a.SignUpFields = new List<Field>();
                a.SignUpBody = Fields.Read(ParseObject(c.SignUpRequest, Lang.T("طلب إنشاء الحساب")), a.SignUpFields, c.Language);
            }

            // The same address gives new tokens, as the standard says.
            if (a.Browser && a.SignIn.Refresh != null && c.TokenMode != "permanent" && string.IsNullOrWhiteSpace(c.RefreshPath)) { c.RefreshPath = c.SignInPath; c.RefreshForm = true; }
            if (a.Browser && c.RefreshPath.Trim() == c.SignInPath.Trim()) { c.RefreshForm = true; if (string.IsNullOrWhiteSpace(c.RefreshRequest)) c.RefreshRequest = "{\"grant_type\":\"=refresh_token\",\"refresh_token\":\"\",\"client_id\":" + new JavaScriptSerializer().Serialize("=" + c.ClientId.Trim()) + "}"; }
            a.Used = c;
            var hasPath = !string.IsNullOrWhiteSpace(c.RefreshPath);
            if (c.TokenMode == "refresh" && !hasPath) throw new InputException(Lang.T("تحديث التوكن: أدخل مسار الـ API الخاص بالتحديث."));
            a.UseRefresh = c.TokenMode == "refresh" || c.TokenMode == "auto" && hasPath;
            if (a.AuthType == "api_key") a.SignIn.Refresh = null;
            if (c.TokenMode == "auto" && !hasPath && a.SignIn.Refresh != null)
                throw new InputException(Lang.T("رد تسجيل الدخول فيه توكن تحديث. أدخل مسار API التحديث في صفحة التوكن، أو اختر \"توكن لا ينتهي\"."));
            if (a.UseRefresh)
            {
                // Sign-up must give a refresh token too, else its session would end at the first refresh.
                if (a.SignIn.Refresh != null && a.SignUp != null && a.SignUp.Refresh == null) a.SignUp.Access = null;
                a.RefreshBody = string.IsNullOrWhiteSpace(c.RefreshRequest) ? null : ParseObject(c.RefreshRequest, Lang.T("طلب التحديث"));
                if (string.IsNullOrWhiteSpace(c.RefreshResponse))
                    a.Refresh = new ResponseInfo { Access = a.SignIn.Access, Refresh = a.SignIn.Refresh };
                else
                {
                    a.Refresh = ReadResponse(ParseObject(c.RefreshResponse, Lang.T("رد التحديث")));
                    if (a.Refresh.Access == null) throw new InputException(Lang.T("لم أجد التوكن الجديد في رد التحديث."));
                }
                if (a.SignIn.Refresh == null) a.Refresh.Refresh = null;
            }
            return a;
        }
    }

    /// <summary>A form value inside a request body.</summary>
    public class FieldRef { public Field Field; }

    /// <summary>A piece of Dart inside a request body.</summary>
    public class Code { public readonly string Text; public Code(string text) { Text = text; } }

    public static class Fields
    {
        static readonly string[] Reserved = ("abstract as assert async await base break case catch class const continue covariant default deferred do dynamic else enum export extends extension external factory false final finally for function get hide if implements import in interface is late library mixin new null on operator part required rethrow return sealed set show static super switch sync this throw true try type typedef var void when while with yield " +
            "hashCode runtimeType toString noSuchMethod toJson fromJson context widget mounted build dispose initState setState submit formKey state loading params key int double bool num String List Map Object").Split(' ');

        public static string DartName(string key, IEnumerable<string> used)
        {
            var parts = Regex.Split(Regex.Replace(key, "([a-z0-9])([A-Z])", "$1_$2"), "[^A-Za-z0-9]+").Where(p => p.Length > 0).ToList();
            var name = parts.Count == 0 ? "field" : parts[0].ToLowerInvariant() +
                string.Concat(parts.Skip(1).Select(p => char.ToUpperInvariant(p[0]) + p.Substring(1).ToLowerInvariant()));
            if (char.IsDigit(name[0])) name = "field" + name;
            if (Reserved.Contains(name)) name += "Value";
            var result = name;
            for (var i = 2; used.Contains(result); i++) result = name + i;
            return result;
        }

        public static string KindOf(object value)
        {
            if (value is bool) return "bool";
            if (value is int || value is long) return "int";
            if (value is decimal || value is double) return "double";
            if (value is IDictionary) return "map";
            if (value is object[]) return "list";
            return "string";
        }

        /// <summary>Replaces the values the user types with FieldRef and collects them.</summary>
        public static object Read(object json, List<Field> fields, string language)
        {
            var body = Walk(json, fields, language);
            var password = fields.FirstOrDefault(f => f.Password && !f.Confirm);
            foreach (var f in fields) if (f.Confirm && password == null) f.Confirm = false;
            return body;
        }

        static object Walk(object json, List<Field> fields, string language)
        {
            var d = json as Dictionary<string, object>;
            if (d == null) return json;
            var result = new Dictionary<string, object>();
            foreach (var kv in d)
            {
                var text = kv.Value as string;
                if (kv.Value is IDictionary) result[kv.Key] = Walk(kv.Value, fields, language);
                else if (kv.Value is object[]) result[kv.Key] = kv.Value;
                else if (text != null && text.StartsWith("=")) result[kv.Key] = text.Substring(1);
                else
                {
                    var n = Analyzer.Norm(kv.Key);
                    var f = new Field { Name = DartName(kv.Key, fields.Select(x => x.Name)), Kind = KindOf(kv.Value), Nullable = kv.Value == null, Sample = kv.Value };
                    var isText = f.Kind == "string";
                    f.Password = isText && (n.Contains("password") || n == "pass" || n == "passwd" || n == "pwd");
                    f.Confirm = f.Password && Regex.IsMatch(n, "confirm|repeat|retype|again|password2");
                    f.Email = isText && n.EndsWith("email");
                    f.Phone = isText && Regex.IsMatch(n, "phone|mobile");
                    f.UserName = isText && Regex.IsMatch(n, "^(user|username|login|identifier)$");
                    f.Label = Labels.For(kv.Key, f, language);
                    fields.Add(f);
                    result[kv.Key] = new FieldRef { Field = f };
                }
            }
            return result;
        }
    }

    public static class Labels
    {
        static readonly Dictionary<string, string> Arabic = new Dictionary<string, string> {
            { "email", "البريد الإلكتروني" }, { "password", "كلمة المرور" }, { "username", "اسم المستخدم" }, { "name", "الاسم" },
            { "fullname", "الاسم الكامل" }, { "firstname", "الاسم الأول" }, { "lastname", "اسم العائلة" }, { "phone", "رقم الهاتف" },
            { "phonenumber", "رقم الهاتف" }, { "mobile", "رقم الجوال" }, { "age", "العمر" }, { "address", "العنوان" }, { "city", "المدينة" },
            { "country", "الدولة" }, { "gender", "الجنس" }, { "birthdate", "تاريخ الميلاد" }, { "dateofbirth", "تاريخ الميلاد" },
            { "rememberme", "تذكرني" }, { "remember", "تذكرني" }, { "company", "الشركة" }, { "code", "الرمز" }, { "terms", "أوافق على الشروط" },
            { "acceptterms", "أوافق على الشروط" }, { "login", "اسم الدخول" }, { "identifier", "البريد أو اسم المستخدم" }
        };

        public static string For(string key, Field f, string language)
        {
            var n = Analyzer.Norm(key);
            if (language == "ar")
            {
                if (f.Confirm) return "تأكيد كلمة المرور";
                string label;
                if (Arabic.TryGetValue(n, out label)) return label;
            }
            else if (f.Confirm) return "Confirm password";
            var words = Regex.Replace(Regex.Replace(key, "([a-z0-9])([A-Z])", "$1 $2"), "[^A-Za-z0-9\u0600-\u06FF]+", " ").Trim().ToLowerInvariant();
            return words.Length == 0 ? key : char.ToUpperInvariant(words[0]) + words.Substring(1);
        }
    }

    public static class Dart
    {
        public static string Str(string s)
        {
            return "'" + s.Replace("\\", "\\\\").Replace("'", "\\'").Replace("$", "\\$").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t") + "'";
        }

        /// <summary>A Dart literal. <paramref name="custom"/> may replace a value by returning code.</summary>
        public static string Literal(object v, Func<object, string> custom)
        {
            var code = custom == null ? null : custom(v);
            if (code != null) return code;
            if (v is Code) return ((Code)v).Text;
            if (v == null) return "null";
            if (v is bool) return (bool)v ? "true" : "false";
            var s = v as string;
            if (s != null) return Str(s);
            var d = v as Dictionary<string, object>;
            if (d != null) return d.Count == 0 ? "<String, dynamic>{}" : "{" + string.Join(", ", d.Select(kv => Str(kv.Key) + ": " + Literal(kv.Value, custom))) + "}";
            var l = v as object[];
            if (l != null) return "[" + string.Join(", ", l.Select(x => Literal(x, custom))) + "]";
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static string Path(List<string> p) { return "<String>[" + string.Join(", ", p.Select(Str)) + "]"; }

        /// <summary>Nested JSON with the given values at the given paths.</summary>
        public static string Nested(params KeyValuePair<List<string>, string>[] values)
        {
            var root = new Dictionary<string, object>();
            foreach (var v in values)
            {
                if (v.Key == null) continue;
                var at = root;
                foreach (var key in v.Key.Take(v.Key.Count - 1))
                {
                    if (!at.ContainsKey(key)) at[key] = new Dictionary<string, object>();
                    at = (Dictionary<string, object>)at[key];
                }
                at[v.Key.Last()] = v.Value;
            }
            return Literal(root, null);
        }
    }

    public static class Generator
    {
        /// <summary>The name and address of each flavor, or nothing.</summary>
        static List<KeyValuePair<string, string>> Flavors(GenConfig c)
        {
            var all = new[] { new KeyValuePair<string, string>("dev", c.DevUrl), new KeyValuePair<string, string>("staging", c.StagingUrl) }.Where(f => !string.IsNullOrWhiteSpace(f.Value)).ToList();
            if (all.Count > 0) all.Add(new KeyValuePair<string, string>("prod", c.BaseUrl));
            return all.Select(f => new KeyValuePair<string, string>(f.Key, f.Value.Trim().TrimEnd('/') + "/")).ToList();
        }

        internal static readonly string[] ModelKinds = { "plain", "json_serializable", "freezed" };
        static readonly string[] BadNames = "flutter dart dio flutter_bloc bloc get_it go_router flutter_secure_storage flutter_test test abstract as assert async await break case catch class const continue default do dynamic else enum export extends extension external factory false final finally for get if implements import in interface is late library mixin new null operator part required return set static super switch sync this throw true try typedef var void while with yield".Split(' ');

        public static void Validate(GenConfig c)
        {
            if (!Regex.IsMatch(c.ProjectName ?? "", @"\A[a-z][a-z0-9_]*\z") || BadNames.Contains(c.ProjectName))
                throw new InputException(Lang.T("اسم المشروع: أحرف إنجليزية صغيرة وأرقام و _ فقط، ويبدأ بحرف، وليس اسم مكتبة أو كلمة محجوزة. مثال: my_app"));
            if (!Regex.IsMatch(c.Org ?? "", @"\A[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+\z"))
                throw new InputException(Lang.T("معرّف الشركة غير صحيح. مثال: com.example"));
            Uri uri;
            if (!Uri.TryCreate((c.BaseUrl ?? "").Trim(), UriKind.Absolute, out uri) || uri.Scheme != "http" && uri.Scheme != "https")
                throw new InputException(Lang.T("رابط الـ API الأساسي يجب أن يبدأ بـ https:// أو http://"));
            var flavors = Flavors(c);
            foreach (var f in flavors) if (!Uri.TryCreate(f.Value, UriKind.Absolute, out uri) || uri.Scheme != "http" && uri.Scheme != "https") throw new InputException(Lang.T("رابط هذه البيئة يجب أن يبدأ بـ https:// أو http://: ") + f.Key);
            if (flavors.Select(f => f.Value).Distinct().Count() < flavors.Count) throw new InputException(Lang.T("لكل بيئة رابط مختلف."));
            if (string.IsNullOrWhiteSpace(c.OutputDir) || !Directory.Exists(c.OutputDir))
                throw new InputException(Lang.T("اختر مجلد حفظ موجودًا."));
            if (!Regex.IsMatch(c.Platforms ?? "", @"\A(android|ios|web|windows)(,(android|ios|web|windows))*\z"))
                throw new InputException(Lang.T("اختر منصة واحدة على الأقل."));
            var target = Path.Combine(c.OutputDir, c.ProjectName);
            // Windows limits paths to 260 characters, and build folders are deep.
            if (Os.Windows && target.Length > 120) throw new InputException(Lang.T("مسار مجلد الحفظ طويل. اختر مجلدًا أقصر، مثل C:\\projects"));
            if (File.Exists(target) || Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any())
                throw new InputException(Lang.T("المجلد موجود وليس فارغًا، ولن أكتب فوقه: ") + target);
        }

        internal static string Lines(int indent, IEnumerable<string> lines) { return string.Join("\n", lines.Select(l => new string(' ', indent) + l)); }

        static string Endpoint(string path)
        {
            path = path.Trim();
            // Relative to the base URL, which ends with a slash.
            return Dart.Str(Regex.IsMatch(path, "^https?://") ? path : path.TrimStart('/'));
        }

        static string ParamsClass(string name, List<Field> fields)
        {
            if (fields.Count == 0) return "class " + name + " {\n  const " + name + "();\n}";
            return "class " + name + " {\n  const " + name + "({\n" + Lines(4, fields.Select(f => (f.Nullable ? "" : "required ") + "this." + f.Name + ",")) +
                "\n  });\n\n" + Lines(2, fields.Select(f => "final " + f.DartType + " " + f.Name + ";")) + "\n}";
        }

        internal static string Body(object body)
        {
            return Dart.Literal(body, v => v is FieldRef ? (((FieldRef)v).Field.Omit ? "?" : "") + "params." + ((FieldRef)v).Field.Name : null);
        }

        static void Page(string prefix, List<Field> fields, Dictionary<string, string> vars, HashSet<string> flags, List<Field> first = null)
        {
            var text = fields.Where(f => f.Kind != "bool").ToList();
            if (text.Count > 0) flags.Add(prefix + "Text");
            if (text.Any(f => !f.Nullable)) flags.Add(prefix + "Validators");
            vars[prefix + "State"] = Lines(2, fields.Select(f => f.Kind == "bool"
                ? "bool _" + f.Name + " = " + ((bool)f.Sample ? "true" : "false") + ";"
                : "final _" + f.Name + " = TextEditingController();"));
            vars[prefix + "Dispose"] = Lines(4, text.Select(f => "_" + f.Name + ".dispose();"));
            vars[prefix + "Args"] = fields.Count == 0
                ? "      const " + char.ToUpperInvariant(prefix[0]) + prefix.Substring(1) + "Params(),"
                : "      " + char.ToUpperInvariant(prefix[0]) + prefix.Substring(1) + "Params(\n" + Lines(8, fields.Select(f => f.Name + ": " + Read(f) + ",")) + "\n      ),";
            vars[prefix + "Fields"] = FieldCode(prefix, fields.Where(f => first == null || first.Contains(f)), text, vars);
            if (first != null) vars[prefix + "CodeFields"] = FieldCode(prefix, fields.Except(first), text, vars);
        }

        static string FieldCode(string prefix, IEnumerable<Field> fields, List<Field> text, Dictionary<string, string> vars)
        {
            var password = text.FirstOrDefault(f => f.Password && !f.Confirm); var w = new List<string>();
            foreach (var f in fields)
            {
                if (f.Kind == "bool")
                {
                    w.Add("SwitchListTile(");
                    w.Add("  title: const Text(AppStrings." + f.LabelConst + "),");
                    w.Add("  contentPadding: EdgeInsets.zero,");
                    w.Add("  value: _" + f.Name + ",");
                    w.Add("  onChanged: (value) => setState(() => _" + f.Name + " = value),");
                    w.Add("),");
                }
                else
                {
                    w.Add("AppTextField(");
                    w.Add("  label: AppStrings." + f.LabelConst + ",");
                    w.Add("  controller: _" + f.Name + ",");
                    if (f.Password) w.Add("  obscure: true,");
                    var keyboard = f.Email ? "emailAddress" : f.Phone ? "phone" : f.Kind == "int" ? "number" : null;
                    if (keyboard != null) w.Add("  keyboardType: TextInputType." + keyboard + ",");
                    if (f.Kind == "double") w.Add("  keyboardType: const TextInputType.numberWithOptions(decimal: true),");
                    var hint = f.Password ? (prefix == "signIn" ? "password" : "newPassword") : f.Email ? "email" : f.Phone ? "telephoneNumber" : f.UserName ? "username" : null;
                    if (hint != null) w.Add("  autofillHints: const [AutofillHints." + hint + "],");
                    if (f.Confirm) w.Add("  validator: (value) => Validators.match(value, _" + password.Name + ".text),");
                    else if (!f.Nullable) w.Add("  validator: Validators." + (f.Email ? "email" : f.Kind == "int" ? "integer" : f.Kind == "double" ? "decimal" : "required") + ",");
                    if (f == text.Last()) w.Add("  onSubmitted: loading ? null : _submit,");
                    w.Add("),");
                }
                w.Add("const SizedBox(height: 16),");
            }
            return Lines(14, w);
        }

        internal static string Read(Field f)
        {
            if (f.Kind == "bool") return "_" + f.Name;
            var text = "_" + f.Name + ".text" + (f.Password ? "" : ".trim()");
            if (f.Kind == "int") return "int." + (f.Nullable ? "tryParse(" : "parse(") + text + ")";
            if (f.Kind == "double") return "double." + (f.Nullable ? "tryParse(" : "parse(") + text + ")";
            return f.Nullable ? text + ".isEmpty ? null : " + text : text;
        }

        static void User(Analysis a, Dictionary<string, string> vars, HashSet<string> flags)
        {
            var sources = new List<ResponseInfo> { a.SignIn };
            if (a.SignUp != null && a.SignUp.Access != null) sources.Add(a.SignUp);
            var fields = new List<Tuple<string, string, string>>(); // key, name, kind
            foreach (var r in sources)
            {
                if (r.UserObject == null) continue;
                foreach (var kv in r.UserObject)
                    if (Analyzer.IsUserField(kv.Key, r.User) && fields.All(f => f.Item1 != kv.Key))
                        fields.Add(Tuple.Create(kv.Key, Fields.DartName(kv.Key, fields.Select(f => f.Item2)), Fields.KindOf(kv.Value)));
            }
            if (fields.Count == 0) return;
            flags.Add("user");
            if (a.SignIn.UserObject != null) { flags.Add("signInUser"); vars["signInUserPath"] = Dart.Path(a.SignIn.User); }
            if (sources.Count > 1 && a.SignUp.UserObject != null) { flags.Add("signUpUser"); vars["signUpUserPath"] = Dart.Path(a.SignUp.User); }
            var types = new Dictionary<string, string> { { "string", "String" }, { "int", "int" }, { "double", "double" }, { "bool", "bool" }, { "map", "Map<String, dynamic>" }, { "list", "List<dynamic>" } };
            vars["userCtor"] = Lines(4, fields.Select(f => "this." + f.Item2 + ","));
            vars["userFields"] = Lines(2, fields.Select(f => "final " + types[f.Item3] + "? " + f.Item2 + ";"));
            vars["userSuper"] = Lines(4, fields.Select(f => "super." + f.Item2 + ","));
            vars["userFromJson"] = Lines(4, fields.Select(f => f.Item2 + ": read" + char.ToUpperInvariant(f.Item3[0]) + f.Item3.Substring(1) + "(json[" + Dart.Str(f.Item1) + "]),"));
            vars["userToJson"] = Lines(4, fields.Select(f => Dart.Str(f.Item1) + ": " + f.Item2 + ","));
        }

        static void Refresh(Analysis a, Dictionary<string, string> vars, HashSet<string> flags)
        {
            var hasToken = a.SignIn.Refresh != null;
            if (hasToken) flags.Add("usesRefreshToken");
            if (a.Refresh.Refresh != null) { flags.Add("refreshRotates"); vars["refreshRefreshPath"] = Dart.Path(a.Refresh.Refresh); }
            vars["refreshAccessPath"] = Dart.Path(a.Refresh.Access);
            vars["testRefreshJson"] = Dart.Nested(new KeyValuePair<List<string>, string>(a.Refresh.Access, "new"));

            var body = a.RefreshBody as Dictionary<string, object>;
            if (body == null && hasToken)
            {
                var key = Analyzer.Norm(a.SignIn.Refresh.Last()) == "token" ? "refresh_token" : a.SignIn.Refresh.Last();
                body = new Dictionary<string, object> { { key, "" } };
            }
            if (body == null || body.Count == 0)
            {
                vars["refreshArgs"] = "        options: Options(\n          headers: {'Authorization': 'Bearer $" + (hasToken ? "refreshToken" : "accessToken") + "'},\n        ),";
                return;
            }
            var usedRefresh = false; var usedAccess = false;
            var hasRefreshKey = HasRefreshKey(body);
            var code = RefreshLiteral(body, key =>
            {
                var n = Analyzer.Norm(key);
                if (n.Contains("refresh")) { usedRefresh = true; return hasToken ? "refreshToken" : "accessToken"; }
                if (n == "token" || n == "accesstoken" || n == "access" || n == "jwt")
                {
                    if (hasToken && !hasRefreshKey) { usedRefresh = true; return "refreshToken"; }
                    usedAccess = true; return "accessToken";
                }
                return null;
            });
            if (hasToken ? !usedRefresh : !usedRefresh && !usedAccess)
                throw new InputException(Lang.T("طلب التحديث لا يحتوي حقلًا للتوكن، مثل refresh_token. اكتب {} إذا كان التوكن يُرسل في Authorization."));
            vars["refreshArgs"] = "        data: " + code + ",";
        }

        static bool HasRefreshKey(Dictionary<string, object> body)
        {
            return body.Any(kv => Analyzer.Norm(kv.Key).Contains("refresh") || kv.Value is Dictionary<string, object> && HasRefreshKey((Dictionary<string, object>)kv.Value));
        }

        static string RefreshLiteral(Dictionary<string, object> body, Func<string, string> token)
        {
            return "{" + string.Join(", ", body.Select(kv =>
            {
                var d = kv.Value as Dictionary<string, object>;
                var s = kv.Value as string;
                string value;
                if (d != null && d.Count > 0) value = RefreshLiteral(d, token);
                else if (s != null && s.StartsWith("=")) value = Dart.Str(s.Substring(1));
                else value = (s != null || kv.Value == null ? token(kv.Key) : null) ?? Dart.Literal(kv.Value, null);
                return Dart.Str(kv.Key) + ": " + value;
            })) + "}";
        }

        static string Strings(GenConfig c, Analysis a)
        {
            var ar = c.Language == "ar";
            var s = new List<Tuple<string, string>> {
                Tuple.Create("signIn", ar ? "تسجيل الدخول" : "Sign in"),
                Tuple.Create("signOut", ar ? "تسجيل الخروج" : "Sign out"),
                Tuple.Create("requiredField", ar ? "هذا الحقل مطلوب" : "This field is required"),
                Tuple.Create("invalidEmail", ar ? "البريد الإلكتروني غير صحيح" : "Enter a valid email"),
                Tuple.Create("invalidNumber", ar ? "أدخل رقمًا صحيحًا" : "Enter a valid number"),
                Tuple.Create("passwordsDoNotMatch", ar ? "كلمتا المرور غير متطابقتين" : "Passwords do not match"),
                Tuple.Create("networkError", ar ? "تعذّر الاتصال. تحقق من الإنترنت وحاول مجددًا" : "Could not connect. Check your internet and try again"),
                Tuple.Create("wrongCredentials", ar ? "بيانات الدخول غير صحيحة" : "Wrong sign-in details"),
                Tuple.Create("unknownError", ar ? "حدث خطأ. حاول مجددًا" : "Something went wrong. Try again")
            };
            if (c.Offline)
            {
                s.Add(Tuple.Create("keptOffline", ar ? "حُفظ على الجهاز، وسيُرسل عند عودة الاتصال" : "Saved on the device. It is sent when you are online again"));
                s.Add(Tuple.Create("offlineNow", ar ? "لا يوجد اتصال. قد تكون البيانات قديمة" : "No connection. The data can be old"));
                s.Add(Tuple.Create("changesWaiting", ar ? "تغييرات تنتظر الإرسال:" : "Changes that wait:"));
                s.Add(Tuple.Create("changeRefused", ar ? "رفض السيرفر تغييرًا:" : "The server refused a change:"));
                s.Add(Tuple.Create("discard", ar ? "حذف التغيير" : "Discard"));
                s.Add(Tuple.Create("sendNow", ar ? "إرسال الآن" : "Send now"));
            }
            if (a.Browser) s.Add(Tuple.Create("signInClosed", ar ? "لم يكتمل تسجيل الدخول" : "The sign-in was not finished"));
            if (a.CodeFields != null) { s.Add(Tuple.Create("sendCode", ar ? "إرسال الرمز" : "Send code")); s.Add(Tuple.Create("sendCodeAgain", ar ? "إرسال الرمز مجددًا" : "Send the code again")); s.Add(Tuple.Create("codeSent", ar ? "أُرسل الرمز" : "The code was sent")); }
            if (a.SignUp != null)
            {
                s.Add(Tuple.Create("signUp", ar ? "إنشاء حساب" : "Create account"));
                s.Add(Tuple.Create("goToSignUp", ar ? "ليس لديك حساب؟ أنشئ حسابًا" : "No account? Create one"));
                s.Add(Tuple.Create("goToSignIn", ar ? "لديك حساب؟ سجّل الدخول" : "Have an account? Sign in"));
                if (a.SignUp.Access == null) s.Add(Tuple.Create("accountCreated", ar ? "تم إنشاء الحساب. سجّل الدخول الآن" : "Account created. Sign in now"));
            }
            foreach (var f in a.SignInFields.Concat(a.SignUpFields ?? new List<Field>()))
                if (s.All(x => x.Item1 != f.LabelConst)) s.Add(Tuple.Create(f.LabelConst, f.Label));
            return Lines(2, s.Select(x => "static const " + x.Item1 + " = " + Dart.Str(x.Item2) + ";"));
        }

        /// <summary>Returns relative path -> content.</summary>
        public static SortedDictionary<string, string> Render(GenConfig c, Analysis a, string materialImport)
        {
            c = a.Used;
            var flags = new HashSet<string>();
            var vars = new Dictionary<string, string>();
            vars["pkg"] = c.ProjectName;
            vars["material"] = materialImport;
            vars["appName"] = Dart.Str(string.Join(" ", c.ProjectName.Split('_').Where(p => p.Length > 0).Select(p => char.ToUpperInvariant(p[0]) + p.Substring(1))));
            vars["baseUrl"] = Dart.Str(c.BaseUrl.Trim().TrimEnd('/') + "/");
            vars["signInPath"] = Endpoint(c.SignInPath);
            vars["strings"] = Strings(c, a);
            if (c.Language == "ar") flags.Add("arabic");
            if (c.SignInForm) flags.Add("signInForm");
            vars["signInParams"] = ParamsClass("SignInParams", a.SignInFields);
            vars["signInBody"] = Body(a.SignInBody);
            if (a.Browser)
            {
                flags.Add("browser"); flags.Add("ensures"); vars["authorizePath"] = Endpoint(c.AuthorizePath); vars["clientId"] = Dart.Str(c.ClientId.Trim()); vars["signInBack"] = Dart.Str(a.RedirectUri);
                if (!string.IsNullOrWhiteSpace(c.Scope)) { flags.Add("scope"); vars["scope"] = Dart.Str(c.Scope.Trim()); }
            }
            vars["authHeader"] = Dart.Str(a.Header); vars["authPrefix"] = Dart.Str(a.AuthType == "bearer" ? "Bearer " : a.AuthType == "basic" ? "Basic " : "");
            if (a.Given) flags.Add("given"); else { flags.Add("reads"); vars["signInAccessPath"] = Dart.Path(a.SignIn.Access); }
            if (a.AuthType == "cookie") flags.Add("cookie");
            if (a.AuthType == "basic")
            {
                var password = a.SignInFields.First(f => f.Password); var user = a.SignInFields.FirstOrDefault(f => f.Email || f.Phone || f.UserName) ?? a.SignInFields.First(f => !f.Password && f.Kind == "string");
                flags.Add("basic"); vars["basicUser"] = "params." + user.Name; vars["basicPassword"] = "params." + password.Name;
            }
            if (a.CodeFields != null)
            {
                flags.Add("sendCode"); flags.Add("ensures"); vars["sendCodePath"] = Endpoint(c.SendCodePath); vars["sendCodeBody"] = Dart.Literal(a.CodeBody, v => v is FieldRef ? ((FieldRef)v).Field.Name : null);
                vars["sendCodeParams"] = string.Join(", ", a.CodeFields.Select(f => "required " + f.DartType + " " + f.Name)); vars["sendCodePass"] = string.Join(", ", a.CodeFields.Select(f => f.Name + ": " + f.Name)); vars["sendCodeArgs"] = string.Join(", ", a.CodeFields.Select(f => f.Name + ": " + Read(f)));
            }
            if (a.CodeFields != null) { vars["sendCodeCtor"] = string.Join(", ", a.CodeFields.Select(f => "required this." + f.Name)); vars["sendCodeFields"] = Lines(2, a.CodeFields.Select(f => "final " + f.DartType + " " + f.Name + ";")); vars["sendCodeEvent"] = string.Join(", ", a.CodeFields.Select(f => f.Name + ": event." + f.Name)); }
            var flavors = Flavors(c);
            if (flavors.Count > 0) { flags.Add("flavors"); vars["environments"] = Lines(2, flavors.Select((f, i) => f.Key + "(" + Dart.Str(f.Value) + ")" + (i < flavors.Count - 1 ? "," : ";"))); vars["debugEnvironment"] = flavors[0].Key; }
            flags.Add(c.State); vars["style"] = c.State; vars["models"] = c.Models; vars["offline"] = c.Offline ? "true" : "false"; if (c.Offline) flags.Add("offlineApp"); if (c.State != "riverpod") flags.Add("holders");
            if (c.RefreshForm) flags.Add("refreshForm");
            Page("signIn", a.SignInFields, vars, flags, a.CodeFields);
            if (a.SignIn.Refresh != null) { flags.Add("signInRefresh"); flags.Add("anyRefresh"); vars["signInRefreshPath"] = Dart.Path(a.SignIn.Refresh); }
            if (!a.Given) vars["testSignInJson"] = Dart.Nested(new KeyValuePair<List<string>, string>(a.SignIn.Access, "access-1"), new KeyValuePair<List<string>, string>(a.SignIn.Refresh, "refresh-1"));
            if (a.SignUp != null)
            {
                flags.Add("signup");
                if (c.SignUpForm) flags.Add("signUpForm");
                vars["signUpPath"] = Endpoint(c.SignUpPath);
                vars["signUpParams"] = ParamsClass("SignUpParams", a.SignUpFields);
                vars["signUpBody"] = Body(a.SignUpBody);
                Page("signUp", a.SignUpFields, vars, flags);
                if (a.SignUp.Access == null) { flags.Add("signupNoToken"); flags.Add("ensures"); }
                else
                {
                    flags.Add("signupToken");
                    vars["signUpAccessPath"] = Dart.Path(a.SignUp.Access);
                    if (a.SignUp.Refresh != null) { flags.Add("signUpRefresh"); flags.Add("anyRefresh"); vars["signUpRefreshPath"] = Dart.Path(a.SignUp.Refresh); }
                }
            }
            if (!string.IsNullOrWhiteSpace(c.LogoutPath)) { flags.Add("logout"); vars["logoutPath"] = Endpoint(c.LogoutPath); }
            if (a.UseRefresh) { flags.Add("refresh"); vars["refreshPath"] = Endpoint(c.RefreshPath); Refresh(a, vars, flags); }
            User(a, vars, flags); if (flags.Contains("user")) flags.Add("reads");

            var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var asm = Assembly.GetExecutingAssembly();
            foreach (var res in asm.GetManifestResourceNames().Where(n => n.EndsWith(".tmpl")))
            {
                var path = res.Substring(0, res.Length - 5);
                if (path.Contains("sign_up") && !flags.Contains("signup")) continue;
                var holder = Regex.Match(path, @"/presentation/(cubit|bloc|providers)/sign_"); if (holder.Success && holder.Groups[1].Value != StateStyle.Folder(c.State)) continue;
                if (path.Contains("/core/offline/") && !c.Offline) continue;
                if (path.Contains("/core/config/") && !flags.Contains("flavors")) continue;
                if ((path.EndsWith("/sign_in_browser.dart") || path.EndsWith("/browser_sign_in_test.dart")) && !a.Browser) continue;
                if (path.EndsWith("/send_code.dart") && !flags.Contains("sendCode")) continue;
                if (path.EndsWith("token_refresher.dart") && !flags.Contains("refresh")) continue;
                if ((path.EndsWith("/user.dart") || path.EndsWith("/user_model.dart")) && !flags.Contains("user")) continue;
                {
                    var text = Template(TemplateText(res), path, vars, flags);
                    if (path.StartsWith("lib/") && !path.Contains("/presentation/bloc/") && !path.Contains("/presentation/providers/")) { text = StateStyle.Convert(text, c.State); path = StateStyle.Path(path, c.State); }
                    files[path] = text;
                }
            }
            return files;
        }

        /// <summary>A folder with own templates. A file there is used in place of the one of this program with the same name.</summary>
        public static string TemplatesFolder = "";

        internal static string TemplateText(string name)
        {
            var own = string.IsNullOrWhiteSpace(TemplatesFolder) ? null : Path.Combine(TemplatesFolder, name.Replace('/', Path.DirectorySeparatorChar));
            if (own != null && !Directory.Exists(TemplatesFolder)) throw new InputException(Lang.T("مجلد القوالب غير موجود: ") + TemplatesFolder);
            if (own != null && File.Exists(own)) return File.ReadAllText(own).Replace("\r", "");
            using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name), Encoding.UTF8)) return r.ReadToEnd().Replace("\r", "");
        }

        /// <summary>Writes the templates of this program to a folder, to change some of them.</summary>
        public static int SaveTemplates(string folder)
        {
            if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any()) throw new InputException(Lang.T("المجلد موجود وليس فارغًا، ولن أكتب فوقه: ") + folder);
            var names = Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(n => n.EndsWith(".tmpl") || n.EndsWith(".ftmpl")).ToList(); var before = TemplatesFolder; TemplatesFolder = "";
            try { foreach (var n in names) { var p = Path.Combine(folder, n.Replace('/', Path.DirectorySeparatorChar)); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, TemplateText(n), new UTF8Encoding(false)); } }
            finally { TemplatesFolder = before; }
            return names.Count;
        }

        internal static string Template(string text, string path, Dictionary<string, string> vars, HashSet<string> flags)
        {
            var output = new List<string>();
            var stack = new Stack<bool>();
            foreach (var line in text.Split('\n'))
            {
                if (line.StartsWith("//#if ")) stack.Push(flags.Contains(line.Substring(6).Trim()));
                else if (stack.Count == 0 && (line.StartsWith("//#else") || line.StartsWith("//#endif"))) throw Broken(line, path);
                else if (line.StartsWith("//#else")) stack.Push(!stack.Pop());
                else if (line.StartsWith("//#endif")) stack.Pop();
                else if (stack.All(x => x)) output.Add(line);
            }
            if (stack.Count != 0) throw Broken("//#if", path);
            var result = Regex.Replace(string.Join("\n", output), @"\{\{(\w+)\}\}", m =>
            {
                string v;
                if (!vars.TryGetValue(m.Groups[1].Value, out v)) throw Broken("{{" + m.Groups[1].Value + "}}", path);
                return v;
            });
            return Regex.Replace(result, "\n{3,}", "\n\n");
        }

        static Exception Broken(string what, string path) { return string.IsNullOrWhiteSpace(TemplatesFolder) ? (Exception)new InvalidOperationException(what + " in " + path) : new InputException(Lang.T("خطأ في القالب ") + path + ": " + what); }

        public static void Write(string root, SortedDictionary<string, string> files)
        {
            foreach (var f in files)
            {
                var p = Path.Combine(root, f.Key.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(p));
                File.WriteAllText(p, f.Value, new UTF8Encoding(false));
            }
        }

        static void PatchPlatforms(string root, GenConfig c, Analysis a, Action<string> log)
        {
            var flavors = Flavors(c); var http = new[] { c.BaseUrl }.Concat(flavors.Select(f => f.Value)).Any(u => u.Trim().StartsWith("http://", StringComparison.OrdinalIgnoreCase));
            var utf8 = new UTF8Encoding(false);
            var manifest = Path.Combine(root, "android", "app", "src", "main", "AndroidManifest.xml");
            if (File.Exists(manifest))
            {
                var x = File.ReadAllText(manifest);
                // flutter create adds INTERNET only to the debug and profile manifests.
                if (!x.Contains("android.permission.INTERNET"))
                    x = new Regex("(<manifest[^>]*>)").Replace(x, "$1\n    <uses-permission android:name=\"android.permission.INTERNET\"/>", 1);
                if (http && !x.Contains("usesCleartextTraffic"))
                    x = new Regex("<application").Replace(x, "<application\n        android:usesCleartextTraffic=\"true\"", 1);
                if (a.Browser && !x.Contains("flutter_web_auth_2.CallbackActivity"))
                    x = new Regex("(\n *)</application>").Replace(x, m => "\n" + string.Join("\n", new[] { "<!-- The browser comes back here after signing in. -->", "<activity", "    android:name=\"com.linusu.flutter_web_auth_2.CallbackActivity\"", "    android:exported=\"true\"", "    android:taskAffinity=\"\">", "    <intent-filter android:label=\"flutter_web_auth_2\">", "        <action android:name=\"android.intent.action.VIEW\"/>", "        <category android:name=\"android.intent.category.DEFAULT\"/>", "        <category android:name=\"android.intent.category.BROWSABLE\"/>", "        <data android:scheme=\"" + a.RedirectUri.Split(':')[0] + "\"/>", "    </intent-filter>", "</activity>" }.Select(l => "        " + l)) + m.Value, 1);
                File.WriteAllText(manifest, x, utf8);
            }
            if (a.Browser) log(Lang.T("سجّل عنوان العودة هذا في السيرفر: ") + a.RedirectUri);
            var gradle = Path.Combine(root, "android", "app", "build.gradle.kts");
            if (flavors.Count > 0 && File.Exists(gradle) && File.Exists(manifest))
            {
                var x = File.ReadAllText(gradle); var m = Regex.Match(x, @"\n( *)defaultConfig\s*\{"); var label = new Regex("android:label=\"[^\"]*\"");
                if (m.Success && label.IsMatch(File.ReadAllText(manifest)))
                {
                    var at = DartCode.Close(x, m.Index + m.Length - 1) + 1; var title = string.Join(" ", c.ProjectName.Split('_').Where(p => p.Length > 0).Select(p => char.ToUpperInvariant(p[0]) + p.Substring(1)));
                    var lines = new List<string> { "", "", "// flutter run --flavor " + flavors[0].Key, "flavorDimensions += \"environment\"", "productFlavors {" };
                    foreach (var f in flavors) lines.AddRange(new[] { "    create(\"" + f.Key + "\") {", "        dimension = \"environment\"" }.Concat(f.Key == "prod" ? new string[0] : new[] { "        // Can be on the phone beside the real app.", "        applicationIdSuffix = \"." + f.Key + "\"" }).Concat(new[] { "        manifestPlaceholders[\"appName\"] = \"" + title + (f.Key == "prod" ? "" : " " + f.Key) + "\"", "    }" }));
                    lines.Add("}");
                    File.WriteAllText(gradle, x.Insert(at, string.Join("\n", lines.Select(l => l.Length == 0 ? l : m.Groups[1].Value + l))), utf8);
                    File.WriteAllText(manifest, label.Replace(File.ReadAllText(manifest), "android:label=\"${appName}\"", 1), utf8);
                }
                else log(Lang.T("تنبيه: لم أضف الـ Flavors إلى Android لأن ملفاته مختلفة. استخدم --dart-define=FLAVOR=dev."));
            }
            if (flavors.Count > 0) log(Lang.T("الـ Flavors: على Android استخدم flutter run --flavor ") + flavors[0].Key + Lang.T("، وعلى الأنظمة الأخرى flutter run --dart-define=FLAVOR=") + flavors[0].Key);
            var plist = Path.Combine(root, "ios", "Runner", "Info.plist");
            if (http && File.Exists(plist))
            {
                var x = File.ReadAllText(plist);
                var at = x.LastIndexOf("</dict>", StringComparison.Ordinal);
                if (at >= 0 && !x.Contains("NSAppTransportSecurity"))
                    File.WriteAllText(plist, x.Insert(at, "\t<key>NSAppTransportSecurity</key>\n\t<dict>\n\t\t<key>NSAllowsArbitraryLoads</key>\n\t\t<true/>\n\t</dict>\n"), utf8);
            }
            if (http) log(Lang.T("تنبيه: رابط الـ API يستخدم http غير المشفّر، فسمحت به في إعدادات Android وiOS. استخدم https قبل النشر."));
        }

        public static string FindFlutter() { return Os.FindFlutter(false) ?? ""; }

        /// <summary>Creates the project. Returns true when every check of the new project passed.</summary>
        public static bool Create(GenConfig c, Action<string> log, Runner runner)
        {
            Validate(c);
            var a = Analyzer.Run(c);
            Render(c, a, "package:flutter/material.dart"); // report input errors before touching the disk
            if (string.IsNullOrWhiteSpace(c.FlutterPath) || !File.Exists(c.FlutterPath))
                throw new InputException(Lang.T("لم أجد Flutter. ثبّته أولًا ثم اختر الملف flutter.bat من مجلد bin.").Replace("flutter.bat", Os.Script("flutter")));
            var root = Path.Combine(c.OutputDir, c.ProjectName);

            Must(runner, c, c.OutputDir, "create --empty --org " + c.Org + " --platforms " + c.Platforms + " " + c.ProjectName);
            Must(runner, c, root, "pub add dio flutter_secure_storage " + (c.State == "riverpod" ? "flutter_riverpod" : "flutter_bloc") + " get_it go_router" + (a.Browser ? " crypto flutter_web_auth_2" : "") + (c.Offline ? " hive_ce hive_ce_flutter" : "") + (c.Models == "plain" ? "" : " json_annotation dev:build_runner dev:json_serializable" + (c.Models == "freezed" ? " freezed_annotation dev:freezed" : "")));

            // New Flutter versions may create apps on the separate material_ui package.
            var main = Path.Combine(root, "lib", "main.dart");
            var separate = File.Exists(main) && File.ReadAllText(main).Contains("package:material_ui/material_ui.dart");
            var files = Render(c, a, separate ? "package:material_ui/material_ui.dart" : "package:flutter/material.dart");
            Write(root, files);
            var counterTest = Path.Combine(root, "test", "widget_test.dart");
            if (File.Exists(counterTest)) File.Delete(counterTest); // tests the template app that was just replaced
            PatchPlatforms(root, c, a, log);
            log(Lang.T("كُتب ") + files.Count + Lang.T(" ملفًا في ") + root);

            var dart = Path.Combine(Path.GetDirectoryName(c.FlutterPath), Os.Script("dart"));
            if (File.Exists(dart)) runner.Run(dart, "format lib test", root);
            var analyzed = runner.Run(c.FlutterPath, "analyze", root) == 0;
            var tested = runner.Run(c.FlutterPath, "test", root) == 0;
            log(analyzed ? Lang.T("✓ flutter analyze بلا مشاكل") : Lang.T("✗ flutter analyze أظهر ملاحظات، راجعها أعلاه"));
            log(tested ? Lang.T("✓ نجحت الاختبارات") : Lang.T("✗ فشلت بعض الاختبارات، راجعها أعلاه"));
            return analyzed && tested;
        }

        static void Must(Runner runner, GenConfig c, string dir, string args)
        {
            var code = runner.Run(c.FlutterPath, args, dir);
            if (code != 0) throw new InputException(Lang.T("فشل الأمر: flutter ") + args + Lang.T(" (الرمز ") + code + Lang.T("). التفاصيل في السجل."));
        }

        /// <summary>Writes only lib and test, for reading the code without Flutter.</summary>
        public static int Preview(GenConfig c, Action<string> log)
        {
            Validate(c);
            var files = Render(c, Analyzer.Run(c), "package:flutter/material.dart");
            var root = Path.Combine(c.OutputDir, c.ProjectName);
            Write(root, files);
            log(Lang.T("كُتب ") + files.Count + Lang.T(" ملفًا للمعاينة في ") + root);
            return files.Count;
        }
    }

    /// <summary>Runs a program of Flutter and sends its output to the log.</summary>
    public class Runner
    {
        readonly Action<string> log;
        readonly object gate = new object();
        Process current;
        bool cancelled;

        public Runner(Action<string> log) { this.log = log; }

        public int Run(string script, string args, string dir)
        {
            log("> " + Path.GetFileNameWithoutExtension(script) + " " + args);
            var info = Os.Command(script, args);
            info.WorkingDirectory = dir;
            Os.AddGit(info);
            using (var p = new Process { StartInfo = info })
            {
                p.OutputDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) log(e.Data); };
                p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) log(e.Data); };
                lock (gate)
                {
                    if (cancelled) throw new InputException(Lang.T("أُلغيت العملية."));
                    try { p.Start(); }
                    catch (System.ComponentModel.Win32Exception e) { throw new InputException(Lang.T("تعذّر تشغيل ") + Path.GetFileName(script) + ": " + e.Message); }
                    current = p;
                }
                p.StandardInput.Close();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                p.WaitForExit();
                lock (gate)
                {
                    current = null;
                    if (cancelled) throw new InputException(Lang.T("أُلغيت العملية."));
                }
                return p.ExitCode;
            }
        }


        public void Cancel()
        {
            lock (gate)
            {
                cancelled = true;
                // Flutter starts child processes, so end the whole tree.
                if (current != null) Os.Kill(current, false);
            }
        }
    }
}
