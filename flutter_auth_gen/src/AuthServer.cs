using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace FlutterAuthGen
{
    /// <summary>What the user enters before a server starts. Also the CLI config file.</summary>
    public class ServerConfig
    {
        public string Kind = "";
        public int Port;
        public bool Lan = false;
        public string Request = "";
        public string Response = "";
        public string LoginPath = "auth/login";
        public string RegisterPath = "auth/register";
        /// <summary>Empty: the same shape as Response.</summary>
        public string RegisterResponse = "";
        public string RefreshPath = "auth/refresh";
        /// <summary>Empty: the same shape as Response.</summary>
        public string RefreshResponse = "";
        public string LogoutPath = "auth/logout";
        public string ProfilePath = "me";
        public string SendCodePath = "auth/send-code";
        public string ApiKeyHeader = "X-API-Key";
        public int TokenSeconds = 300;
        /// <summary>Routes of the user. The window keeps one list for all servers, so there it is empty.</summary>
        public List<CustomApi> Apis = new List<CustomApi>();
        /// <summary>Events that happen one after the other. In a file it can also be the name of a ready scenario.</summary>
        public List<ScenarioStep> Scenario = new List<ScenarioStep>();
        /// <summary>Lists that requests really change.</summary>
        public List<Collection> Collections = new List<Collection>();
        /// <summary>The file for their items. Empty: they are gone when the server stops.</summary>
        public string DataFile = "";
        /// <summary>Paths that stay open: WebSocket and Server-Sent Events.</summary>
        public List<LiveRoute> Live = new List<LiveRoute>();
        public List<TestUser> Users = new List<TestUser>();
        /// <summary>What each role may do, such as products:read, products:* or *.</summary>
        public Dictionary<string, List<string>> Roles = new Dictionary<string, List<string>>();
        /// <summary>For the account of the example and for new accounts.</summary>
        public List<string> DefaultRoles = new List<string>();
        /// <summary>The OAuth2 server also signs in with a browser: Authorization Code, PKCE and OpenID Connect.</summary>
        public bool OpenId = true;
        /// <summary>Empty: every client is accepted.</summary>
        public string ClientId = "";
        /// <summary>Empty: this computer, the emulator, and addresses of apps such as com.example.app:/callback.</summary>
        public List<string> RedirectUris = new List<string>();
    }

    public class AuthKind
    {
        public string Id, Title, Description, HowSent;
        public bool Refresh, Expires, Register = true, Login = true, SendCode, KeyHeader;
        public ServerConfig Defaults;

        const string User = "\"user\": {\n    \"id\": 1,\n    \"name\": \"Test User\",\n    \"email\": \"user@example.com\"\n  }";
        const string EmailLogin = "{\n  \"email\": \"user@example.com\",\n  \"password\": \"secret123\"\n}";

        static AuthKind[] all; static string language;
        /// <summary>The texts are in the language of now, because a window can change it.</summary>
        public static AuthKind[] All { get { if (language != Lang.Code) { all = Make(); language = Lang.Code; } return all; } }

        static AuthKind[] Make()
        {
            return new[]
            {
            new AuthKind { Id = "jwt_refresh", Title = "JWT + Refresh Token", Refresh = true, Expires = true, HowSent = "Authorization: Bearer <access_token>",
                Description = Lang.T("توكن قصير العمر مع توكن تحديث يتغيّر كل مرة"),
                Defaults = new ServerConfig { Port = 8001, Request = EmailLogin, Response = "{\n  \"access_token\": \"\",\n  \"refresh_token\": \"\",\n  \"expires_in\": 300,\n  " + User + "\n}" } },
            new AuthKind { Id = "jwt", Title = Lang.T("JWT بدون تحديث"), Expires = true, HowSent = "Authorization: Bearer <token>",
                Description = Lang.T("عند انتهاء التوكن يسجّل المستخدم الدخول من جديد"),
                Defaults = new ServerConfig { Port = 8002, Request = EmailLogin, TokenSeconds = 3600, Response = "{\n  \"token\": \"\",\n  " + User + "\n}" } },
            new AuthKind { Id = "permanent", Title = Lang.T("توكن لا ينتهي"), HowSent = "Authorization: Bearer <token>",
                Description = Lang.T("مثل Laravel Sanctum، يبقى حتى تسجيل الخروج"),
                Defaults = new ServerConfig { Port = 8003, Request = EmailLogin, Response = "{\n  \"token\": \"\",\n  " + User + "\n}" } },
            new AuthKind { Id = "oauth2", Title = "OAuth2 Password", Refresh = true, Expires = true, HowSent = "Authorization: Bearer <access_token>",
                Description = Lang.T("طلب form-urlencoded مع grant_type، مثل FastAPI وPassport"),
                Defaults = new ServerConfig { Port = 8004, LoginPath = "oauth/token", RefreshPath = "oauth/token", RegisterPath = "register", LogoutPath = "logout",
                    Request = "{\n  \"grant_type\": \"=password\",\n  \"username\": \"user@example.com\",\n  \"password\": \"secret123\"\n}",
                    Response = "{\n  \"access_token\": \"\",\n  \"token_type\": \"bearer\",\n  \"expires_in\": 300,\n  \"refresh_token\": \"\"\n}" } },
            new AuthKind { Id = "otp", Title = Lang.T("OTP برقم الهاتف"), Refresh = true, Expires = true, Register = false, SendCode = true, HowSent = "Authorization: Bearer <access_token>",
                Description = Lang.T("يطلب رمزًا للهاتف ثم يؤكده ويستلم JWT"),
                Defaults = new ServerConfig { Port = 8005, LoginPath = "auth/verify-code", Request = "{\n  \"phone\": \"+9647700000000\",\n  \"code\": \"123456\"\n}",
                    Response = "{\n  \"access_token\": \"\",\n  \"refresh_token\": \"\",\n  \"user\": {\n    \"id\": 1,\n    \"phone\": \"+9647700000000\"\n  }\n}" } },
            new AuthKind { Id = "session", Title = "Session Cookie", HowSent = "Cookie: session_id=...",
                Description = Lang.T("السيرفر يحفظ الجلسة ويرسل Cookie"),
                Defaults = new ServerConfig { Port = 8006, Request = EmailLogin, Response = "{\n  \"message\": \"Signed in\",\n  " + User + "\n}" } },
            new AuthKind { Id = "api_key", Title = "API Key", KeyHeader = true, HowSent = "X-API-Key: <api_key>",
                Description = Lang.T("تسجيل الدخول يعطي مفتاحًا يُرسل في Header خاص"),
                Defaults = new ServerConfig { Port = 8007, Request = EmailLogin, Response = "{\n  \"api_key\": \"\",\n  " + User + "\n}" } },
            new AuthKind { Id = "basic", Title = "Basic Auth", HowSent = "Authorization: Basic base64(user:password)",
                Description = Lang.T("اسم المستخدم وكلمة المرور مع كل طلب، دون توكن"),
                Defaults = new ServerConfig { Port = 8008, Request = EmailLogin, Response = "{\n  " + User + "\n}" } }
            };
        }

        public static AuthKind Find(string id)
        {
            var k = All.FirstOrDefault(x => x.Id == id);
            if (k == null) throw new InputException(Lang.T("نوع غير معروف: ") + id + Lang.T(". الأنواع: ") + string.Join(", ", All.Select(x => x.Id)));
            return k;
        }
    }

    /// <summary>
    /// A local backend for testing an app. Accounts and sessions live in memory and disappear on stop.
    /// The first account is the one in the sample request.
    /// </summary>
    public partial class AuthServer
    {
        class Account { public List<string> Roles = new List<string>(); public object Id; public string Name, Pass; public Dictionary<string, object> Values = new Dictionary<string, object>(); }
        class Session { public Account Account; public DateTime Expires = DateTime.MaxValue; public string Family; public bool Used; }
        class Leaf { public List<string> Path; public object Value; public string Key { get { return Analyzer.Norm(Path.Last()); } } }

        class ApiError : Exception
        {
            public readonly int Status; public readonly Dictionary<string, object> Body;
            public ApiError(int status, string message, Dictionary<string, object> errors = null) : base(message)
            {
                Status = status;
                Body = new Dictionary<string, object> { { "message", message } };
                if (errors != null) Body["errors"] = errors;
            }
        }

        public readonly AuthKind Kind;
        public readonly ServerConfig Config;
        readonly Action<string> log;
        readonly HttpServer http;
        readonly object gate = new object();
        readonly Dictionary<string, object> sample;
        readonly string identifier, secret; // normalized names of the login fields
        readonly List<string> tokenPath, refreshPath;
        readonly byte[] key = Random(32);
        readonly List<Account> accounts = new List<Account>();
        readonly Dictionary<string, Session> access = new Dictionary<string, Session>();
        readonly Dictionary<string, Session> refresh = new Dictionary<string, Session>();
        readonly Dictionary<string, DateTime> codes = new Dictionary<string, DateTime>();
        int nextId = 1001;

        public AuthServer(ServerConfig config, Action<string> log)
        {
            Kind = AuthKind.Find(config.Kind);
            Config = config;
            this.log = log;
            if (config.Port < 1 || config.Port > 65535) throw new InputException(Lang.T("رقم المنفذ يجب أن يكون بين 1 و65535."));
            if (Kind.Expires && config.TokenSeconds < 1) throw new InputException(Lang.T("مدة التوكن يجب أن تكون ثانية واحدة على الأقل."));
            if (Route(config.LoginPath) == "/") throw new InputException(Lang.T("أدخل مسار تسجيل الدخول."));
            CheckPaths();

            sample = ParseObject(config.Request, Lang.T("معلومات تسجيل الدخول"));
            var leaves = Leaves(sample).Where(l => !IsConstant(l.Value) && (l.Value is string || Fields.KindOf(l.Value) == "int")).ToList();
            var secretLeaf = leaves.FirstOrDefault(l => IsSecret(l.Key));
            if (secretLeaf == null) throw new InputException(Kind.SendCode
                ? Lang.T("معلومات تسجيل الدخول تحتاج حقلًا للرمز، مثل code أو otp.")
                : Lang.T("معلومات تسجيل الدخول تحتاج حقلًا لكلمة المرور، مثل password."));
            var others = leaves.Where(l => !IsSecret(l.Key)).ToList();
            var id = others.FirstOrDefault(l => Regex.IsMatch(l.Key, "email|phone|mobile|^(user|username|login|identifier|account)$")) ?? others.FirstOrDefault();
            if (id == null) throw new InputException(Lang.T("معلومات تسجيل الدخول تحتاج حقلًا يعرّف المستخدم، مثل email أو phone."));
            if (id.Value.ToString().Trim().Length == 0 || secretLeaf.Value.ToString().Length == 0)
                throw new InputException(Lang.T("اكتب قيمة لكل من ") + id.Path.Last() + Lang.T(" و") + secretLeaf.Path.Last() + Lang.T("، فهي حساب التجربة الذي ستدخل به."));
            identifier = id.Key;
            secret = secretLeaf.Key;

            var response = ParseObject(config.Response, Lang.T("شكل الرد"));
            tokenPath = FindToken(response);
            refreshPath = Analyzer.ReadResponse(response).Refresh;
            if (tokenPath == null && Kind.Id != "session" && Kind.Id != "basic")
                throw new InputException(Lang.T("لم أجد مكان التوكن في شكل الرد. أضف حقلًا مثل ") + (Kind.KeyHeader ? "api_key" : "access_token") + ".");
            if (config.RegisterResponse.Trim().Length > 0) ParseObject(config.RegisterResponse, Lang.T("رد إنشاء الحساب"));
            if (config.RefreshResponse.Trim().Length > 0 && FindToken(ParseObject(config.RefreshResponse, Lang.T("رد التحديث"))) == null)
                throw new InputException(Lang.T("لم أجد مكان التوكن الجديد في رد التحديث."));
            if (Kind.KeyHeader && !Regex.IsMatch(config.ApiKeyHeader ?? "", @"\A[A-Za-z0-9-]+\z")) throw new InputException(Lang.T("اسم الـ Header غير صحيح. مثال: X-API-Key"));

            var test = new Account { Name = Value(sample, identifier), Pass = Value(sample, secret) };
            foreach (var l in Leaves(sample)) test.Values[l.Key] = l.Value;
            accounts.Add(test);
            AddUsers();
            http = new HttpServer(Handle, log);
            SetApis(config.Apis ?? new List<CustomApi>());
            SetScenario(config.Scenario);
            OpenRecords();
            SetLive(config.Live ?? new List<LiveRoute>());
        }

        public void Start() { http.Start(Config.Port, Config.Lan); }
        public void Stop() { http.Stop(); StopLive(); lock (gate) records.Dispose(); }

        /// <summary>Makes every access token expire now, to test the refresh.</summary>
        public void ExpireTokens() { lock (gate) { foreach (var s in access.Values) s.Expires = DateTime.MinValue; if (lastExpiry != null) lastExpiry = DateTime.MinValue; } }

        /// <summary>Rejects all tokens, also the refresh tokens, to test the forced sign-out.</summary>
        public void RevokeAll() { lock (gate) { access.Clear(); refresh.Clear(); lastExpiry = null; } }

        /// <summary>The routes, for the log.</summary>
        public IEnumerable<string> Describe()
        {
            yield return Url(SwaggerPath) + "  Swagger";
            yield return Url(ScalarPath) + "  Scalar";
            if (Kind.SendCode) yield return "POST " + Route(Config.SendCodePath) + Lang.T("  طلب الرمز");
            yield return "POST " + Route(Config.LoginPath) + Lang.T("  تسجيل الدخول");
            if (HasRegister) yield return "POST " + Route(Config.RegisterPath) + Lang.T("  إنشاء حساب");
            if (HasRefresh) yield return "POST " + Route(Config.RefreshPath) + Lang.T("  تحديث التوكن");
            if (HasLogout) yield return "POST " + Route(Config.LogoutPath) + Lang.T("  تسجيل الخروج");
            yield return "GET " + Route(Config.ProfilePath) + Lang.T("  بيانات المستخدم (محمي)");
            foreach (var a in apis) yield return a.Method + " " + a.Route + Lang.T("  API خاص بك، يرد بـ ") + a.Status + (a.Protected ? Lang.T(" (محمي)") : "");
            if (HasOpenId) yield return Url(DiscoveryPath) + "  OpenID Connect, PKCE";
            foreach (var c in collections) yield return c.Route + Lang.T("  بيانات تتغير فعلًا: ") + "GET, POST, PUT, PATCH, DELETE" + (c.Protected ? Lang.T(" (محمي)") : "");
            foreach (var l in live) yield return l.Route + "  WebSocket, SSE" + (l.Protected ? Lang.T(" (محمي)") : "");
            if (live.Count > 0) yield return "POST " + PushPath + Lang.T("  يرسل رسالة إلى المتصلين: ") + "{ path, event, data }";
            if (collections.Count > 0) yield return "POST " + ResetPath + Lang.T("  يعيد البيانات إلى بدايتها");
            yield return Lang.T("أي مسار آخر محمي ويرد بـ 200 إذا كان الدخول صحيحًا. طريقة الإرسال: ") + HowSent;
        }

        public string Url(string path) { return "http://localhost:" + Config.Port + path; }
        public string HowSent { get { return Kind.KeyHeader ? Config.ApiKeyHeader + ": <key>" : Kind.HowSent; } }
        bool HasRegister { get { return Kind.Register && Route(Config.RegisterPath) != "/"; } }
        bool HasRefresh { get { return Kind.Refresh && Route(Config.RefreshPath) != "/"; } }
        bool HasLogout { get { return Route(Config.LogoutPath) != "/"; } }

        void CheckPaths()
        {
            if (Kind.SendCode && Route(Config.SendCodePath) == "/") throw new InputException(Lang.T("أدخل مسار طلب الرمز."));
            var paths = Routes();
            var twice = paths.GroupBy(p => p).FirstOrDefault(g => g.Count() > 1);
            if (twice != null) throw new InputException(Lang.T("المسار ") + twice.Key + Lang.T(" مستخدم لأكثر من عملية."));
        }

        /// <summary>The routes of the settings, with a route twice when two operations use it by mistake.</summary>
        List<string> Routes()
        {
            var paths = new List<string> { Route(Config.LoginPath), Route(Config.ProfilePath) };
            if (Kind.SendCode)
            {
                paths.Add(Route(Config.SendCodePath));
            }
            if (HasRegister) paths.Add(Route(Config.RegisterPath));
            if (HasLogout) paths.Add(Route(Config.LogoutPath));
            // OAuth2 uses one path for both, and grant_type tells them apart.
            if (HasRefresh && !(Kind.Id == "oauth2" && Route(Config.RefreshPath) == Route(Config.LoginPath))) paths.Add(Route(Config.RefreshPath));
            return paths;
        }

        /// <summary>The routes that belong to signing in, such as POST /auth/login.</summary>
        public IEnumerable<string> OwnRoutes() { foreach (var p in Routes()) yield return (p == Route(Config.ProfilePath) ? "GET " : "POST ") + p; }
        /// <summary>The description of all routes, without starting the server.</summary>
        public string OpenApiText() { return Serialize(OpenApi("")); }

        static string Route(string path) { return "/" + (path ?? "").Trim().Trim('/'); }

        // ---- Requests ----

        HttpResponse Handle(HttpRequest r)
        {
            var response = new HttpResponse();
            var delay = 0.0; var time = DateTime.UtcNow; var clock = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                if (r.Method == "OPTIONS") response.Status = 204;
                else if (PlayScenario(r, response, ref delay)) { }
                else lock (gate)
                {
                    Dictionary<string, object> values;
                    var api = FindApi(r.Method, Route(r.Path), out values);
                    if (api != null) { delay += Answer(api, values, r, response); }
                    else if (!AnswerOpenId(r, response) && !AnswerLive(r, response) && !Docs(r, response) && !AnswerRecords(r, response)) response.Json = Serialize(Dispatch(r, response));
                }
            }
            catch (ApiError e)
            {
                response.Status = e.Status;
                response.Json = Serialize(e.Body);
                if (e.Status == 401 && Kind.Id == "basic") Add(response, "WWW-Authenticate", "Basic realm=\"test\"");
            }
            // Outside the lock, so that other requests go on.
            if (delay > 0) System.Threading.Thread.Sleep(TimeSpan.FromSeconds(delay));
            // Lets Flutter web call the server from another port.
            var origin = r.Header("Origin");
            if (origin.Length > 0)
            {
                Add(response, "Access-Control-Allow-Origin", origin);
                Add(response, "Access-Control-Allow-Credentials", "true");
                Add(response, "Vary", "Origin");
                var asked = r.Header("Access-Control-Request-Headers");
                if (r.Method == "OPTIONS")
                {
                    Add(response, "Access-Control-Allow-Methods", "GET, POST, PUT, PATCH, DELETE, OPTIONS");
                    if (asked.Length > 0) Add(response, "Access-Control-Allow-Headers", asked);
                }
            }
            if (response.Drop)
            {
                log(r.Method + " " + r.Path + Lang.T(" -> أُغلق الاتصال دون رد"));
                Record(r, response, time, clock.ElapsedMilliseconds);
                return response;
            }
            var note = response.Status >= 400 ? "  " + Regex.Match(response.Json, "\"message\":\"([^\"]*)\"").Groups[1].Value : "";
            log(r.Method + " " + r.Path + " -> " + response.Status + note);
            Record(r, response, time, clock.ElapsedMilliseconds);
            return response;
        }

        object Dispatch(HttpRequest r, HttpResponse response)
        {
            var path = Route(r.Path);
            var login = path == Route(Config.LoginPath);
            var refreshing = HasRefresh && path == Route(Config.RefreshPath);
            var register = HasRegister && path == Route(Config.RegisterPath);
            var sendCode = Kind.SendCode && path == Route(Config.SendCodePath);
            var logout = HasLogout && path == Route(Config.LogoutPath);
            if ((login || refreshing || register || sendCode || logout) && r.Method != "POST") throw new ApiError(405, "Use POST");
            var other = apis.FirstOrDefault(a => a.Match(path) != null);
            if (other != null && path != Route(Config.ProfilePath) && !(login || refreshing || register || sendCode || logout)) throw new ApiError(405, "Use " + other.Method);

            if (login || refreshing)
            {
                var body = Body(r);
                if (refreshing && (!login || Leaves(body).Any(l => l.Key == "granttype" && "refresh_token".Equals(l.Value)))) return Refresh(r, body);
                return Login(r, body, response);
            }
            if (register) return Register(Body(r), response);
            if (sendCode) return SendCode(Body(r));

            string token;
            var account = Authenticate(r, out token);
            if (logout)
            {
                EndSession(token);
                if (Kind.Id == "session") Add(response, "Set-Cookie", "session_id=; Path=/; Max-Age=0; HttpOnly; SameSite=Lax");
                return Message("Signed out");
            }
            if (path == Route(Config.ProfilePath))
            {
                var profile = Profile(account);
                if (HasRoles) { ((Dictionary<string, object>)profile)["roles"] = account.Roles; ((Dictionary<string, object>)profile)["permissions"] = Permissions(account); }
                return profile;
            }
            return new Dictionary<string, object> { { "message", "OK" }, { "method", r.Method }, { "path", path } };
        }

        object Login(HttpRequest r, Dictionary<string, object> body, HttpResponse response)
        {
            var errors = new Dictionary<string, object>();
            Check(sample, body, "", r.Header("Content-Type").IndexOf("form-urlencoded", StringComparison.OrdinalIgnoreCase) >= 0, errors);
            if (errors.Count > 0) throw new ApiError(422, "The given data was invalid", errors);
            var name = Value(body, identifier);
            var pass = Value(body, secret);
            var account = FindAccount(name);
            if (Kind.SendCode)
            {
                DateTime until;
                if (!codes.TryGetValue(name.ToLowerInvariant(), out until) || until < DateTime.UtcNow) throw new ApiError(401, "Request a code first");
                if (pass != accounts[0].Pass) throw new ApiError(401, "Wrong code");
                codes.Remove(name.ToLowerInvariant());
                if (account == null) account = AddAccount(body);
            }
            else if (account == null || pass != account.Pass) throw new ApiError(401, "Wrong credentials");
            return SignedIn(account, Config.Response, response);
        }

        object Register(Dictionary<string, object> body, HttpResponse response)
        {
            var errors = new Dictionary<string, object>();
            foreach (var needed in new[] { identifier, secret })
                if (Value(body, needed).Trim().Length == 0)
                    errors[Leaves(sample).First(l => l.Key == needed).Path.Last()] = new object[] { "This field is required" };
            foreach (var l in Leaves(body))
                if (IsSecret(l.Key) && Regex.IsMatch(l.Key, "confirm|repeat") && !Value(body, secret).Equals(l.Value))
                    errors[l.Path.Last()] = new object[] { "Passwords do not match" };
            if (errors.Count == 0 && FindAccount(Value(body, identifier)) != null)
                errors[Leaves(sample).First(l => l.Key == identifier).Path.Last()] = new object[] { "Already registered" };
            if (errors.Count > 0) throw new ApiError(422, "The given data was invalid", errors);
            var account = AddAccount(body);
            response.Status = 201;
            var shape = Config.RegisterResponse.Trim().Length > 0 ? Config.RegisterResponse : Config.Response;
            // A register response without a token means that the user signs in afterwards.
            if (FindToken(Parse(shape)) == null && Kind.Id != "session") return Fill(shape, account, null, null);
            return SignedIn(account, shape, response);
        }

        object SendCode(Dictionary<string, object> body)
        {
            var name = Value(body, identifier);
            if (name.Trim().Length == 0)
            {
                var field = Leaves(sample).First(l => l.Key == identifier).Path.Last();
                throw new ApiError(422, "The given data was invalid", new Dictionary<string, object> { { field, new object[] { "This field is required" } } });
            }
            codes[name.ToLowerInvariant()] = DateTime.UtcNow.AddMinutes(5);
            log(Lang.T("الرمز المرسل إلى ") + name + Lang.T(" هو: ") + accounts[0].Pass);
            return Message("Code sent");
        }

        object SignedIn(Account account, string shape, HttpResponse response)
        {
            if (Kind.Id == "basic") return Fill(shape, account, null, null);
            var family = Guid.NewGuid().ToString("N");
            var token = NewToken(account, family);
            if (Kind.Id == "session")
            {
                Add(response, "Set-Cookie", "session_id=" + token + "; Path=/; HttpOnly; SameSite=Lax");
                return Fill(shape, account, null, null);
            }
            return Fill(shape, account, token, Kind.Refresh ? NewRefresh(account, family) : null);
        }

        object Refresh(HttpRequest r, Dictionary<string, object> body)
        {
            var bearer = Bearer(r);
            var shape = Config.RefreshResponse.Trim().Length > 0 ? Config.RefreshResponse : Config.Response;
            if (refreshPath == null)
            {
                // No refresh token in this API: the old access token, also an expired one, gets a new one.
                var old = Leaves(body).Select(l => l.Value as string).Concat(new[] { bearer }).FirstOrDefault(v => v != null && access.ContainsKey(v));
                if (old == null) throw new ApiError(401, "Invalid token");
                var s = access[old];
                access.Remove(old);
                return Fill(shape, s.Account, NewToken(s.Account, s.Family), null);
            }
            var given = Leaves(body).Select(l => l.Value as string).Concat(new[] { bearer }).FirstOrDefault(v => v != null && refresh.ContainsKey(v));
            if (given == null) throw new ApiError(401, "Invalid refresh token");
            var session = refresh[given];
            if (session.Used)
            {
                // A used refresh token came back: treat it as stolen, as real servers do.
                EndFamily(session.Family);
                throw new ApiError(401, "Refresh token was already used");
            }
            // Without a refresh token in the response the client keeps the old one, so it must stay valid.
            var rotates = Analyzer.ReadResponse(Parse(shape)).Refresh != null;
            session.Used = rotates;
            return Fill(shape, session.Account, NewToken(session.Account, session.Family), rotates ? NewRefresh(session.Account, session.Family) : null);
        }

        Account Authenticate(HttpRequest r, out string token)
        {
            token = null;
            if (Kind.Id == "basic")
            {
                var m = Regex.Match(r.Header("Authorization"), @"\ABasic\s+(\S+)\z", RegexOptions.IgnoreCase);
                if (!m.Success) throw new ApiError(401, "Unauthenticated");
                string pair;
                try { pair = Encoding.UTF8.GetString(Convert.FromBase64String(m.Groups[1].Value)); }
                catch (FormatException) { throw new ApiError(401, "Bad Basic header"); }
                var at = pair.IndexOf(':');
                var account = at < 0 ? null : FindAccount(pair.Substring(0, at));
                if (account == null || pair.Substring(at + 1) != account.Pass) throw new ApiError(401, "Wrong credentials");
                return account;
            }
            if (Kind.KeyHeader) token = r.Header(Config.ApiKeyHeader);
            else if (Kind.Id == "session") token = Regex.Match(r.Header("Cookie"), @"(?:\A|;)\s*session_id=([^;]*)").Groups[1].Value.Trim();
            else token = Bearer(r);
            if (string.IsNullOrEmpty(token)) throw new ApiError(401, "Unauthenticated");
            Session s;
            if (!access.TryGetValue(token, out s)) throw new ApiError(401, "Invalid token");
            if (s.Expires <= DateTime.UtcNow) throw new ApiError(401, "Token expired");
            return s.Account;
        }

        static string Bearer(HttpRequest r)
        {
            var m = Regex.Match(r.Header("Authorization"), @"\ABearer\s+(\S+)\z", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : null;
        }

        void EndSession(string token) { if (token != null && access.ContainsKey(token)) EndFamily(access[token].Family); }

        void EndFamily(string family)
        {
            foreach (var store in new[] { access, refresh })
                foreach (var t in store.Where(x => x.Value.Family == family).Select(x => x.Key).ToList()) store.Remove(t);
        }

        // ---- Accounts and tokens ----

        Account FindAccount(string name)
        {
            return accounts.FirstOrDefault(a => string.Equals(a.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        Account AddAccount(Dictionary<string, object> body)
        {
            var a = new Account { Id = nextId++ };
            foreach (var l in Leaves(body)) a.Values[l.Key] = l.Value;
            a.Name = Value(body, identifier);
            a.Pass = Value(body, secret);
            a.Roles = Config.DefaultRoles ?? new List<string>();
            accounts.Add(a);
            return a;
        }

        string NewToken(Account a, string family)
        {
            var now = DateTime.UtcNow;
            var s = new Session { Account = a, Family = family };
            string token;
            if (Kind.Expires)
            {
                s.Expires = now.AddSeconds(Config.TokenSeconds);
                lastExpiry = s.Expires;
                log(Lang.T("توكن جديد، ينتهي عند ") + s.Expires.ToLocalTime().ToString("HH:mm:ss"));
                var claims = new Dictionary<string, object> { { "sub", (a.Id ?? 1).ToString() }, { "iat", Unix(now) }, { "exp", Unix(s.Expires) }, { "jti", Guid.NewGuid().ToString("N") } };
                if (HasRoles) claims["roles"] = a.Roles;
                var data = Base64Url(Encoding.UTF8.GetBytes("{\"alg\":\"HS256\",\"typ\":\"JWT\"}")) + "." + Base64Url(Encoding.UTF8.GetBytes(Serialize(claims)));
                using (var h = new HMACSHA256(key)) token = data + "." + Base64Url(h.ComputeHash(Encoding.ASCII.GetBytes(data)));
            }
            else token = (Kind.KeyHeader ? "key_" : "") + Base64Url(Random(32));
            access[token] = s;
            return token;
        }

        string NewRefresh(Account a, string family)
        {
            if (refreshPath == null) return null;
            var token = Base64Url(Random(32));
            refresh[token] = new Session { Account = a, Family = family };
            return token;
        }

        static byte[] Random(int n) { var b = new byte[n]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return b; }
        static string Base64Url(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
        static long Unix(DateTime t) { return (long)(t - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds; }

        // ---- Shapes ----

        /// <summary>The sample response with the real tokens and the data of this account in their places.</summary>
        object Fill(string shape, Account account, string token, string refreshToken)
        {
            var json = Parse(shape);
            var info = Analyzer.ReadResponse(json);
            if (info.UserObject != null) FillUser(info.UserObject, account);
            var at = FindToken(json);
            if (token != null && at != null) Set(json, at, token);
            if (refreshToken != null && info.Refresh != null) Set(json, info.Refresh, refreshToken);
            if (Kind.Expires) FillExpiry(json);
            return json;
        }

        void FillUser(Dictionary<string, object> user, Account account)
        {
            foreach (var k in user.Keys.ToList())
            {
                var n = Analyzer.Norm(k);
                object v;
                if ((n == "id" || n == "userid" || n == "uid") && account.Id != null) user[k] = user[k] is string ? account.Id.ToString() : account.Id;
                else if (!IsSecret(n) && account.Values.TryGetValue(n, out v) && !(user[k] is IDictionary)) user[k] = v;
            }
        }

        void FillExpiry(object json)
        {
            foreach (var l in Leaves(json).ToList())
            {
                var until = DateTime.UtcNow.AddSeconds(Config.TokenSeconds);
                if (l.Path.Any(p => Analyzer.Norm(p).Contains("refresh"))) continue;
                if (l.Key == "expiresin") Set(json, l.Path, l.Value is string ? (object)Config.TokenSeconds.ToString() : Config.TokenSeconds);
                else if (l.Key == "expiresat") Set(json, l.Path, l.Value is string ? (object)until.ToString("yyyy-MM-ddTHH:mm:ssZ") : Unix(until));
            }
        }

        object Profile(Account account)
        {
            var user = Analyzer.ReadResponse(Parse(Config.Response)).UserObject;
            if (user != null)
            {
                FillUser(user, account);
                // When the user data sits next to the token, leave the token out.
                foreach (var k in user.Keys.Where(k => !Analyzer.IsUserField(k, new List<string>())).ToList()) user.Remove(k);
                return user;
            }
            var result = new Dictionary<string, object> { { "id", account.Id ?? 1 } };
            foreach (var l in Leaves(sample)) if (!IsSecret(l.Key) && !IsConstant(l.Value)) result[l.Path.Last()] = account.Values.ContainsKey(l.Key) ? account.Values[l.Key] : null;
            return result;
        }

        List<string> FindToken(object json)
        {
            if (Kind.KeyHeader)
            {
                var k = Leaves(json).FirstOrDefault(l => l.Value is string && (l.Key == "apikey" || l.Key == "key"));
                if (k != null) return k.Path;
            }
            return Analyzer.ReadResponse(json).Access;
        }

        /// <summary>Compares a request with the sample: same fields, same types, same constants.</summary>
        static void Check(Dictionary<string, object> want, Dictionary<string, object> got, string prefix, bool form, Dictionary<string, object> errors)
        {
            foreach (var kv in want)
            {
                object v;
                var name = prefix + kv.Key;
                got.TryGetValue(kv.Key, out v);
                if (kv.Value is Dictionary<string, object>)
                {
                    var inner = v as Dictionary<string, object>;
                    if (inner == null) errors[name] = new object[] { "Must be an object" };
                    else Check((Dictionary<string, object>)kv.Value, inner, name + ".", form, errors);
                }
                else if (IsConstant(kv.Value)) { if (!((string)kv.Value).Substring(1).Equals(v)) errors[name] = new object[] { "Must be " + ((string)kv.Value).Substring(1) }; }
                else if (kv.Value == null) { }
                else if (v == null || v is string && ((string)v).Trim().Length == 0) errors[name] = new object[] { "This field is required" };
                else if (!form)
                {
                    var a = Fields.KindOf(kv.Value); var b = Fields.KindOf(v);
                    if (a != b && !(a == "double" && b == "int") && !(a == "int" && b == "double")) errors[name] = new object[] { "Must be " + (a == "int" || a == "double" ? "a number" : a == "bool" ? "true or false" : "a " + a) };
                }
            }
        }

        static Dictionary<string, object> Body(HttpRequest r)
        {
            var text = Encoding.UTF8.GetString(r.Body);
            var type = r.Header("Content-Type");
            if (text.Trim().Length == 0) return new Dictionary<string, object>();
            if (type.IndexOf("form-urlencoded", StringComparison.OrdinalIgnoreCase) >= 0)
                return Form(text);
            if (type.IndexOf("multipart/", StringComparison.OrdinalIgnoreCase) >= 0) return Multipart(r.Body, type);
            Dictionary<string, object> d;
            try { d = Analyzer.Parse(text, "") as Dictionary<string, object>; }
            catch (InputException) { d = null; }
            if (d == null) throw new ApiError(400, "The body must be a JSON object");
            return d;
        }

        static string Decode(string s) { return Uri.UnescapeDataString(s.Replace('+', ' ')); }

        static Dictionary<string, object> ParseObject(string json, string what)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InputException(what + Lang.T(": الحقل فارغ."));
            var d = Analyzer.Parse(json, what) as Dictionary<string, object>;
            if (d == null) throw new InputException(what + Lang.T(": يجب أن يكون JSON كائنًا يبدأ بـ { ."));
            return d;
        }

        static object Parse(string json) { return Analyzer.Parse(json, "JSON"); }

        static IEnumerable<Leaf> Leaves(object json, List<string> prefix = null)
        {
            var d = json as Dictionary<string, object>;
            if (d == null) { if (prefix != null) yield return new Leaf { Path = prefix, Value = json }; yield break; }
            foreach (var kv in d)
                foreach (var l in Leaves(kv.Value, new List<string>(prefix ?? new List<string>()) { kv.Key }))
                    yield return l;
        }

        static void Set(object json, List<string> path, object value)
        {
            var d = (Dictionary<string, object>)Analyzer.Get(json, path.Take(path.Count - 1));
            d[path.Last()] = value;
        }

        static string Value(Dictionary<string, object> body, string key)
        {
            var l = Leaves(body).FirstOrDefault(x => x.Key == key);
            return l == null || l.Value == null ? "" : Convert.ToString(l.Value, System.Globalization.CultureInfo.InvariantCulture);
        }

        bool IsSecret(string n)
        {
            return n.Contains("password") || Regex.IsMatch(n, "^(pass|passwd|pwd|pin|secret)$") || Kind.SendCode && Regex.IsMatch(n, "^(code|otp|otpcode|verificationcode|smscode)$");
        }

        static bool IsConstant(object v) { var s = v as string; return s != null && s.StartsWith("="); }
        static object Message(string text) { return new Dictionary<string, object> { { "message", text } }; }
        static void Add(HttpResponse r, string name, string value) { r.Headers.Add(new KeyValuePair<string, string>(name, value)); }
        internal static string Serialize(object o) { return new JavaScriptSerializer { MaxJsonLength = 20000000 }.Serialize(o); }
    }
}
