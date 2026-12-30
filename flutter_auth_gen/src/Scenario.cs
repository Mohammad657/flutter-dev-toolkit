using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace FlutterAuthGen
{
    /// <summary>One event of a scenario. Steps come one after the other: a step waits for a request that fits, and other requests are answered as always.</summary>
    public class ScenarioStep
    {
        /// <summary>api (every path that is not for signing in), login, refresh, any, or a route such as GET /products/{id}.</summary>
        public string On = "api";
        /// <summary>expire, revoke, together, answer, delay, timeout or disconnect.</summary>
        public string Do = "answer";
        /// <summary>For how many requests. For together: how many requests wait for each other.</summary>
        public int Times = 1;
        /// <summary>For answer.</summary>
        public int Status = 503;
        public string Response = "";
        /// <summary>For delay and timeout.</summary>
        public double Seconds = 2;

        public static readonly string[] Actions = { "expire", "revoke", "together", "answer", "delay", "timeout", "disconnect" };
        public static readonly string[] Targets = { "api", "login", "refresh", "any" };

        public ScenarioStep Copy() { return (ScenarioStep)MemberwiseClone(); }

        public void Validate()
        {
            On = (On ?? "").Trim(); Do = (Do ?? "").Trim().ToLowerInvariant();
            if (!Actions.Contains(Do)) throw new InputException(Lang.T("خطوة غير معروفة في السيناريو: ") + Do + ". " + string.Join(", ", Actions));
            if (!Targets.Contains(On) && !Regex.IsMatch(On, @"\A(GET|POST|PUT|PATCH|DELETE) /\S+\z")) throw new InputException(Lang.T("طلب غير معروف في السيناريو: ") + On + Lang.T(". اكتب api أو login أو refresh أو any أو مسارًا مثل \u200EGET /products\u200E."));
            if (Times < 1 || Times > 1000) throw new InputException(Lang.T("عدد الطلبات في خطوة السيناريو يجب أن يكون بين 1 و1000."));
            if (Do == "together" && (Times < 2 || Times > 20)) throw new InputException(Lang.T("الطلبات المتزامنة يجب أن تكون بين 2 و20."));
            if (Do == "answer" && (Status < 200 || Status > 599)) throw new InputException(Lang.T("حالة الرد في السيناريو يجب أن تكون بين 200 و599."));
            if (!(Seconds >= 0 && Seconds <= 300)) throw new InputException(Lang.T("مدة خطوة السيناريو يجب أن تكون بين 0 و300 ثانية."));
            if (Do == "answer" && !string.IsNullOrWhiteSpace(Response)) Analyzer.Parse(Response, Lang.T("رد السيناريو"));
        }
    }

    /// <summary>Ready scenarios for the cases that apps get wrong most often.</summary>
    public class ScenarioPreset
    {
        public string Id, Title, Description;
        public List<ScenarioStep> Steps;

        static ScenarioStep Step(string on, string what, int times = 1, int status = 503, double seconds = 2) { return new ScenarioStep { On = on, Do = what, Times = times, Status = status, Seconds = seconds }; }

        public static List<ScenarioPreset> All
        {
            get
            {
                return new List<ScenarioPreset>
                {
                    new ScenarioPreset { Id = "token_expires", Title = Lang.T("ينتهي التوكن"), Description = Lang.T("الطلب التالي يرجع 401، والتجديد ينجح. يجب أن يعيد التطبيق الطلب دون أن يشعر المستخدم."), Steps = new List<ScenarioStep> { Step("api", "expire") } },
                    new ScenarioPreset { Id = "refresh_fails", Title = Lang.T("يفشل التجديد"), Description = Lang.T("ينتهي التوكن، ثم يرفض السيرفر التجديد. يجب أن يعود التطبيق إلى تسجيل الدخول."), Steps = new List<ScenarioStep> { Step("api", "expire"), Step("refresh", "revoke") } },
                    new ScenarioPreset { Id = "parallel", Title = Lang.T("طلبات متزامنة بتوكن منتهٍ"), Description = Lang.T("تنتظر ثلاثة طلبات بعضها، ثم ترجع كلها 401 معًا. يجب أن يرسل التطبيق طلب تجديد واحدًا فقط."), Steps = new List<ScenarioStep> { Step("api", "together", 3) } },
                    new ScenarioPreset { Id = "timeout", Title = "Timeout", Description = Lang.T("ينتظر الطلب التالي دقيقة ثم يُغلق دون رد."), Steps = new List<ScenarioStep> { Step("api", "timeout", 1, 503, 60) } },
                    new ScenarioPreset { Id = "disconnect", Title = Lang.T("انقطاع الاتصال"), Description = Lang.T("يُغلق السيرفر الاتصال في الطلبين التاليين دون رد."), Steps = new List<ScenarioStep> { Step("api", "disconnect", 2) } },
                    new ScenarioPreset { Id = "flaky", Title = Lang.T("سيرفر غير مستقر"), Description = Lang.T("خطأ 503 مرتين، ثم رد بطيء، ثم يعود كل شيء كما كان."), Steps = new List<ScenarioStep> { Step("api", "answer", 2), Step("api", "delay", 1, 503, 3) } },
                    new ScenarioPreset { Id = "refresh_offline", Title = Lang.T("ينقطع الاتصال أثناء التجديد"), Description = Lang.T("ينتهي التوكن وينقطع الاتصال عند التجديد. يجب ألا يخرج المستخدم من حسابه."), Steps = new List<ScenarioStep> { Step("api", "expire"), Step("refresh", "disconnect") } }
                };
            }
        }

        public static List<ScenarioStep> Find(string id)
        {
            var p = All.FirstOrDefault(x => x.Id == id);
            if (p == null) throw new InputException(Lang.T("سيناريو غير معروف: ") + id + ". " + string.Join(", ", All.Select(x => x.Id)));
            return p.Steps;
        }
    }

    public partial class AuthServer
    {
        List<ScenarioStep> steps = new List<ScenarioStep>();
        int stepIndex, stepUsed, refreshes; bool gathered; ManualResetEvent together;

        /// <summary>Starts a scenario from its first step, also while the server runs. An empty list ends it.</summary>
        public void SetScenario(IEnumerable<ScenarioStep> list)
        {
            var copy = (list ?? new List<ScenarioStep>()).Select(s => s.Copy()).ToList();
            foreach (var s in copy) s.Validate();
            foreach (var s in copy) if ((s.On == "refresh" && !HasRefresh) || ((s.Do == "expire" || s.Do == "together") && !Kind.Expires)) throw new InputException(Lang.T("هذا السيناريو يحتاج توكنًا ينتهي ويتجدد، وهذا غير موجود في سيرفر ") + Kind.Title + ".");
            lock (gate) { steps = copy; stepIndex = stepUsed = refreshes = 0; gathered = false; if (together != null) together.Set(); together = null; }
        }

        /// <summary>The step that waits now, from 0. The number of steps when the scenario has ended.</summary>
        public int ScenarioStepNow { get { lock (gate) return stepIndex; } }
        public int ScenarioLength { get { lock (gate) return steps.Count; } }
        /// <summary>Refresh requests since requests were held together. More than one means that the app does not share its refresh.</summary>
        public int RefreshesAfterTogether { get { lock (gate) return gathered ? refreshes : -1; } }

        bool IsRefresh(HttpRequest r, string path)
        {
            if (!HasRefresh || path != Route(Config.RefreshPath) || r.Method != "POST") return false;
            if (path != Route(Config.LoginPath)) return true;
            try { return Leaves(Body(r)).Any(l => l.Key == "granttype" && "refresh_token".Equals(l.Value)); }
            catch (ApiError) { return false; }
        }

        bool Fits(ScenarioStep s, HttpRequest r, string path, bool refreshing)
        {
            if (s.On == "any") return true;
            if (s.On == "refresh") return refreshing;
            if (s.On == "login") return !refreshing && r.Method == "POST" && path == Route(Config.LoginPath);
            if (s.On == "api") return path == Route(Config.ProfilePath) || !Routes().Contains(path);
            var at = s.On.IndexOf(' ');
            return r.Method == s.On.Substring(0, at) && new CustomApi { Path = s.On.Substring(at + 1) }.Match(path) != null;
        }

        /// <summary>Does the step that waits, when the request fits. True when the answer is ready, or when there will be none.</summary>
        bool PlayScenario(HttpRequest r, HttpResponse response, ref double delay)
        {
            var path = Route(r.Path); ScenarioStep s; ManualResetEvent wait = null; var last = false;
            if (r.Method == "OPTIONS" || r.Method == "GET" && (path == SwaggerPath || path == ScalarPath || path == OpenApiPath)) return false;
            lock (gate)
            {
                var refreshing = IsRefresh(r, path);
                if (gathered && refreshing)
                {
                    refreshes++;
                    log(refreshes == 1 ? Lang.T("سيناريو: وصل طلب تجديد واحد.") : Lang.T("سيناريو: وصل أكثر من طلب تجديد، وعددها ") + refreshes + Lang.T(". يجب أن يشترك التطبيق في تجديد واحد."));
                }
                if (stepIndex >= steps.Count || !Fits(steps[stepIndex], r, path, refreshing)) return false;
                s = steps[stepIndex];
                if (s.Do == "together") wait = together = together ?? new ManualResetEvent(false);
                if (++stepUsed >= s.Times) { stepIndex++; stepUsed = 0; last = true; }
                log(Lang.T("سيناريو: ") + s.Do + "  " + r.Method + " " + r.Path + (last && stepIndex == steps.Count ? Lang.T("  (انتهى السيناريو)") : ""));
                if (s.Do == "expire" || s.Do == "together" && last) ExpireTokens();
                if (s.Do == "together" && last) { gathered = true; refreshes = 0; wait.Set(); together = null; }
                if (s.Do == "revoke") RevokeAll();
            }
            // Outside the lock, so that other requests go on.
            if (wait != null && !wait.WaitOne(10000)) log(Lang.T("سيناريو: لم يصل العدد المطلوب من الطلبات المتزامنة خلال 10 ثوانٍ."));
            if (s.Do == "delay") delay = s.Seconds;
            if (s.Do == "timeout") Thread.Sleep(TimeSpan.FromSeconds(s.Seconds));
            if (s.Do == "timeout" || s.Do == "disconnect") { response.Drop = true; response.Status = 0; return true; }
            if (s.Do != "answer") return false;
            response.Status = s.Status;
            response.Json = s.Status == 204 ? "" : string.IsNullOrWhiteSpace(s.Response) ? CustomApi.Example(s.Status, r.Method) : s.Response;
            return true;
        }
    }
}
