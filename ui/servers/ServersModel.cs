using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using FlutterAuthGen;
using Toolkit;

namespace AuthServersApp
{
    /// <summary>A number with a unit: seconds, minutes or hours.</summary>
    public class Duration : Notify
    {
        static readonly int[] Sizes = { 1, 60, 3600 };
        string text = "1"; int unit;
        public string Text { get => text; set => Set(ref text, value ?? ""); }
        public int Unit { get => unit; set => Set(ref unit, value); }
        public string[] Units { get; } = { Lang.T("ثانية"), Lang.T("دقيقة"), Lang.T("ساعة") };

        public int Seconds
        {
            get
            {
                if (!long.TryParse(Text.Trim(), out var n) || n < 1 || n > int.MaxValue / 3600 || Unit < 0) throw new InputException(Lang.T("مدة التوكن غير صحيحة. اكتب رقمًا من 1 فأكثر."));
                return (int)n * Sizes[Unit];
            }
            set { Unit = value > 0 && value % 3600 == 0 ? 2 : value > 0 && value % 60 == 0 ? 1 : 0; Text = (value / Sizes[Unit]).ToString(); }
        }
    }

    /// <summary>One kind of authentication and its server.</summary>
    public class Card : Notify
    {
        public readonly AuthKind Kind; readonly ServersModel model;
        public Card(AuthKind kind, ServersModel model) { Kind = kind; this.model = model; Refresh(); }
        AuthServer Server => model.Running.GetValueOrDefault(Kind.Id);

        public string Id => Kind.Id; public string Title => Kind.Title; public string Description => Kind.Description;
        public string StartId => "start_" + Id; public string StatusId => "status_" + Id; public string LeftId => "left_" + Id; public string TimeId => "time_" + Id; public string UnitId => "unit_" + Id; public string ApplyId => "apply_" + Id;
        public string SwaggerId => "swagger_" + Id; public string ScalarId => "scalar_" + Id; public string CopyId => "copy_" + Id; public string EmulatorId => "emulator_" + Id; public string ExpireId => "expire_" + Id; public string RevokeId => "revoke_" + Id;
        public bool On => Server != null; public bool Off => !On;
        public string Status => On ? Lang.T("يعمل على المنفذ ") + Server.Config.Port : Lang.T("متوقف");
        public string StartText => On ? Lang.T("إيقاف") : Lang.T("تشغيل");
        public string StartName => (On ? Lang.T("إيقاف ") : Lang.T("تشغيل ")) + Title;
        public bool HasLife => On && Kind.Expires; public bool CanExpire => Kind.Expires; public bool CanRevoke => Kind.Id != "basic";
        public Duration Time { get; } = new();
        string left = ""; bool ended;
        public string Left { get => left; private set => Set(ref left, value); }
        public bool Ended { get => ended; private set => Set(ref ended, value); }

        public void Refresh()
        {
            if (HasLife) { Time.Seconds = Server.Config.TokenSeconds; Tick(); }
            Raise(nameof(On), nameof(Off), nameof(Status), nameof(StartText), nameof(StartName), nameof(HasLife));
        }

        /// <summary>The countdown of the newest token.</summary>
        public void Tick()
        {
            if (!HasLife) return;
            var end = Server.TokenExpiry; var rest = end == null ? TimeSpan.Zero : end.Value - DateTime.UtcNow;
            Left = end == null ? Lang.T("لا يوجد توكن بعد. سجّل الدخول من التطبيق.") : rest > TimeSpan.Zero ? Lang.T("ينتهي آخر توكن بعد ") + (rest.TotalHours >= 1 ? (int)rest.TotalHours + ":" : "") + rest.ToString(@"mm\:ss")
                : Kind.Refresh ? Lang.T("انتهى آخر توكن. الطلب التالي يرجع 401 ثم يبدأ التجديد.") : Lang.T("انتهى آخر توكن. الطلب التالي يرجع 401.");
            Ended = end != null && rest <= TimeSpan.Zero;
        }

        public Task StartOrStop() { return model.StartOrStop(this); }
        public Task Open(string page) { return model.Open(Server.Url(page == "swagger" ? AuthServer.SwaggerPath : AuthServer.ScalarPath)); }
        public Task Copy(bool emulator) { return model.CopyText("http://" + (emulator ? "10.0.2.2" : "localhost") + ":" + Server.Config.Port); }
        public void Expire() { Server.ExpireTokens(); Tick(); model.Write("[" + Title + Lang.T("] انتهت صلاحية التوكنات. الطلب التالي يرجع 401")); }
        public void Revoke() { Server.RevokeAll(); model.Write("[" + Title + Lang.T("] أُلغيت كل الجلسات")); }
        public Task Apply() { return model.Apply(this); }
    }

    /// <summary>Text that must be JSON, with a note next to it.</summary>
    public class JsonText : Notify
    {
        string text = ""; bool enabled = true;
        public string Text { get => text; set { if (Set(ref text, value ?? "")) Raise(nameof(Check), nameof(Bad), nameof(Good)); } }
        public bool Enabled { get => enabled; set => Set(ref enabled, value); }
        bool Valid { get { try { Analyzer.Parse(text, ""); return true; } catch (InputException) { return false; } } }
        public bool Bad => text.Trim().Length > 0 && !Valid; public bool Good => text.Trim().Length > 0 && Valid;
        public string Check => text.Trim().Length == 0 ? "" : Valid ? Lang.T("JSON صالح") : Lang.T("JSON غير مكتمل");
    }

    /// <summary>The settings page of one server before it starts.</summary>
    public class Setup : Notify
    {
        public readonly AuthKind Kind; string error = "", port = ""; int section; bool lan;
        public Setup(AuthKind kind, ServerConfig c) { Kind = kind; Fill(c); }

        public string Title => Lang.T("إعداد سيرفر ") + Kind.Title; public string Description => Kind.Description;
        public JsonText Request { get; } = new(); public JsonText Response { get; } = new(); public JsonText RegisterResponse { get; } = new(); public JsonText RefreshResponse { get; } = new();
        string login, register, refresh, logout, profile, sendCode, header;
        public string LoginPath { get => login; set => Set(ref login, value); } public string RegisterPath { get => register; set => Set(ref register, value); } public string RefreshPath { get => refresh; set => Set(ref refresh, value); }
        public string LogoutPath { get => logout; set => Set(ref logout, value); } public string ProfilePath { get => profile; set => Set(ref profile, value); } public string SendCodePath { get => sendCode; set => Set(ref sendCode, value); }
        public string ApiKeyHeader { get => header; set => Set(ref header, value); }
        public string Port { get => port; set => Set(ref port, value); }
        public bool Lan { get => lan; set => Set(ref lan, value); }
        public Duration Time { get; } = new();
        public string Error { get => error; set => Set(ref error, value); }
        public int Section { get => section; set { if (Set(ref section, value)) Raise(nameof(OnBody), nameof(OnSettings)); } }
        public bool OnBody => section == 0; public bool OnSettings => section == 1;
        public bool HasTime => Kind.Expires; public bool HasCode => Kind.SendCode; public bool HasRegister => Kind.Register; public bool HasRefresh => Kind.Refresh; public bool HasHeader => Kind.KeyHeader;
        public string TimeHint => Kind.Refresh ? Lang.T("بعدها يرجع السيرفر 401 ويبدأ التطبيق التجديد. التطبيق المُنشأ بالأداة يجدّد قبل الانتهاء بـ 10 ثوانٍ، فاختر 20 ثانية أو أكثر للتجربة.") : Lang.T("بعدها يرجع السيرفر 401 ويسجّل المستخدم الدخول من جديد.");

        public void Reset() { Fill(Kind.Defaults); Error = ""; }

        void Fill(ServerConfig c)
        {
            Request.Text = c.Request; Response.Text = c.Response; RegisterResponse.Text = c.RegisterResponse; RefreshResponse.Text = c.RefreshResponse;
            LoginPath = c.LoginPath; RegisterPath = c.RegisterPath; RefreshPath = c.RefreshPath; LogoutPath = c.LogoutPath; ProfilePath = c.ProfilePath; SendCodePath = c.SendCodePath; ApiKeyHeader = c.ApiKeyHeader;
            Port = c.Port.ToString(); Time.Seconds = c.TokenSeconds; Lan = c.Lan;
        }

        public ServerConfig Read()
        {
            static string T(string s) { return (s ?? "").Trim(); }
            var c = new ServerConfig
            {
                Kind = Kind.Id, Lan = Lan, Request = T(Request.Text), Response = T(Response.Text), RegisterResponse = T(RegisterResponse.Text), RefreshResponse = T(RefreshResponse.Text), LoginPath = T(LoginPath), RegisterPath = T(RegisterPath),
                RefreshPath = T(RefreshPath), LogoutPath = T(LogoutPath), ProfilePath = T(ProfilePath), SendCodePath = T(SendCodePath), ApiKeyHeader = T(ApiKeyHeader)
            };
            if (!int.TryParse(T(Port), out c.Port)) throw new InputException(Lang.T("رقم المنفذ غير صحيح."));
            if (Kind.Expires) c.TokenSeconds = Time.Seconds;
            return c;
        }
    }

    static class Statuses
    {
        public static List<string> With(int selected) { return CustomApi.Statuses.Append(selected).Distinct().OrderBy(x => x).Select(Name).ToList(); }
        public static string Name(int s) { return s + " " + HttpServer.Reason(s); }
        public static int Of(string name) { return int.Parse(name.Substring(0, 3)); }
    }

    /// <summary>One of the user's own routes in the list.</summary>
    public class ApiRow : Notify
    {
        public readonly CustomApi Api; public readonly int Index; readonly ServersModel model; string status;
        public ApiRow(CustomApi api, int index, ServersModel model) { Api = api; Index = index; this.model = model; List = Statuses.With(api.Status); status = Statuses.Name(api.Status); }
        public string Method => Api.Method; public string Route => Api.Route; public List<string> List { get; }
        public string RouteId => "api_" + Index; public string StatusId => "status_api_" + Index; public string EditId => "edit_api_" + Index; public string DeleteId => "delete_api_" + Index;
        public string StatusName => Lang.T("حالة رد ") + Route;
        public string Status { get => status; set { if (value != null && Set(ref status, value)) model.ChangeStatus(this, Statuses.Of(value)); } }
        public string Info => (Api.Protected ? Lang.T("محمي") : Lang.T("عام")) + (Api.DelaySeconds > 0 ? Lang.T("، تأخير ") + Api.DelaySeconds.ToString(CultureInfo.InvariantCulture) + Lang.T(" ث") : "") + (string.IsNullOrWhiteSpace(Api.Request) ? "" : Lang.T("، يتحقق من الطلب"));
        public void Edit() { model.EditApi(Index); }
        public Task Delete() { return model.DeleteApi(Index); }
    }

    /// <summary>The page for a new or changed route. Every status keeps its own answer.</summary>
    public class ApiEditor : Notify
    {
        readonly CustomApi api; public readonly int? Index;
        int method, shown; string example, path, delay, error = "", status; bool locked;

        public ApiEditor(CustomApi api, int? index)
        {
            this.api = api; Index = index;
            method = Math.Max(0, Array.IndexOf(CustomApi.Methods, api.Method)); path = api.Path; Request.Text = api.Request; locked = api.Protected; delay = api.DelaySeconds.ToString(CultureInfo.InvariantCulture);
            List = Statuses.With(api.Status); shown = api.Status; status = Statuses.Name(shown); Load();
        }

        public string Title => Index == null ? Lang.T("API جديد") : Lang.T("تعديل الـ API");
        public string[] Methods => CustomApi.Methods;
        public List<string> List { get; }
        public JsonText Request { get; } = new(); public JsonText Response { get; } = new();
        public string Path { get => path; set => Set(ref path, value); }
        public string Delay { get => delay; set => Set(ref delay, value); }
        public bool Protected { get => locked; set => Set(ref locked, value); }
        public string Error { get => error; set => Set(ref error, value); }
        public bool HasBody => CustomApi.Methods[method] != "GET";
        public int Columns => HasBody ? 2 : 1;
        public int Method { get => method; set { if (value < 0 || !Set(ref method, value)) return; Raise(nameof(HasBody), nameof(Columns)); if (Response.Text == example) Load(); } }
        public string Status { get => status; set { if (value == null || !Set(ref status, value)) return; if (Response.Text != example) api.Responses[shown.ToString()] = Response.Text; shown = Statuses.Of(value); Load(); } }

        void Load()
        {
            example = null; // set only for a text that nobody typed
            if (!api.Responses.TryGetValue(shown.ToString(), out var text)) text = example = CustomApi.Example(shown, CustomApi.Methods[method]);
            Response.Text = text; Response.Enabled = shown != 204;
        }

        public CustomApi Read()
        {
            var now = api.Copy();
            now.Method = CustomApi.Methods[method]; now.Path = (path ?? "").Trim(); now.Protected = locked; now.Request = HasBody ? Request.Text.Trim() : "";
            now.Status = shown; now.Responses[shown.ToString()] = Response.Text;
            var d = (delay ?? "").Trim();
            if (!double.TryParse(d.Length == 0 ? "0" : d, NumberStyles.Float, CultureInfo.InvariantCulture, out now.DelaySeconds)) throw new InputException(Lang.T("التأخير يجب أن يكون رقمًا، مثل 2 أو 0.5."));
            return now;
        }
    }

    /// <summary>Everything the window of the servers does. It uses the same files as the window for Windows.</summary>
    public class ServersModel : Asking
    {
        readonly string settingsFile, apisFile;
        public readonly Dictionary<string, AuthServer> Running = new();
        Dictionary<string, ServerConfig> saved = new(); List<CustomApi> apis = new();
        public Func<string, Task> Copy = _ => Task.CompletedTask; public Func<string, Task<bool>> Browse = _ => Task.FromResult(false);
        /// <summary>Runs on the thread of the window. Requests come on other threads.</summary>
        public Action<Action> OnWindow = a => a();
        readonly StringBuilder log = new(); string logText = ""; int tab; Setup setup; ApiEditor editor;

        public ServersModel(string folder = null)
        {
            folder ??= System.IO.Path.Combine(Os.Config, "FlutterAuthGen"); settingsFile = System.IO.Path.Combine(folder, "servers.json"); apisFile = System.IO.Path.Combine(folder, "apis.json");
            try { if (File.Exists(settingsFile)) saved = new JavaScriptSerializer().Deserialize<Dictionary<string, ServerConfig>>(File.ReadAllText(settingsFile)) ?? saved; }
            catch (Exception e) { Write(Lang.T("لم تُقرأ الإعدادات المحفوظة: ") + e.Message); }
            try { if (File.Exists(apisFile)) apis = new JavaScriptSerializer().Deserialize<List<CustomApi>>(File.ReadAllText(apisFile)) ?? apis; }
            catch (Exception e) { Write(Lang.T("لم تُقرأ الـ APIs المحفوظة: ") + e.Message); }
            Translate();
        }

        /// <summary>Makes the cards and rows in the language of now. Running servers go on.</summary>
        public void Translate()
        {
            Cards.Clear(); foreach (var k in AuthKind.All) Cards.Add(new Card(k, this));
            ShowApis(); Raise(nameof(RunningText));
        }

        public ObservableCollection<Card> Cards { get; } = new(); public ObservableCollection<ApiRow> Apis { get; } = new();
        public string Log { get => logText; private set => Set(ref logText, value); }
        public int Tab { get => tab; set { if (value >= 0 && Set(ref tab, value)) Raise(nameof(OnServers), nameof(OnApis)); } }
        public bool OnServers => tab == 0; public bool OnApis => tab == 1; public bool NoApis => Apis.Count == 0;
        public string RunningText => Running.Count == 0 ? Lang.T("اختر نوع الـ Auth لتشغيل سيرفره. يمكن تشغيل أكثر من سيرفر معًا.") : Lang.T("السيرفرات العاملة: ") + Running.Count;
        public Setup Setup { get => setup; private set { if (Set(ref setup, value)) Raise(nameof(HasSetup), nameof(HasPage)); } } public bool HasSetup => setup != null;
        public ApiEditor Editor { get => editor; private set { if (Set(ref editor, value)) Raise(nameof(HasEditor), nameof(HasPage)); } } public bool HasEditor => editor != null;
        public bool HasPage => HasSetup || HasEditor;
        public void Tick() { foreach (var c in Cards) c.Tick(); }

        public void Write(string line)
        {
            line = DateTime.Now.ToString("HH:mm:ss") + "  " + line + "\n";
            OnWindow(() => { if (log.Length > 300000) log.Remove(0, 150000); log.Append(line); Log = log.ToString(); });
        }
        public void ClearLog() { log.Clear(); Log = ""; }

        // ---- Servers ----

        public Task StartOrStop(Card card)
        {
            if (Running.Remove(card.Id, out var s)) { s.Stop(); Write("[" + card.Title + Lang.T("] توقف")); card.Refresh(); Raise(nameof(RunningText)); }
            else Setup = new Setup(card.Kind, saved.GetValueOrDefault(card.Id) ?? card.Kind.Defaults);
            return Task.CompletedTask;
        }
        public void CloseSetup() { Setup = null; }

        public void Start()
        {
            var page = Setup; if (page == null) return;
            try
            {
                var c = page.Read(); var title = page.Kind.Title;
                var server = new AuthServer(c, line => Write("[" + title + "] " + line));
                server.SetApis(apis);
                server.Start();
                Running[c.Kind] = server; Save(c); Announce(title, server);
                Setup = null; Cards.First(x => x.Id == c.Kind).Refresh(); Raise(nameof(RunningText));
            }
            catch (InputException e) { page.Error = e.Message; }
        }

        void Announce(string title, AuthServer s)
        {
            var port = s.Config.Port;
            Write("[" + title + Lang.T("] يعمل"));
            Write("    http://localhost:" + port + Lang.T("        (تطبيق ويندوز أو الويب)")); Write("    http://10.0.2.2:" + port + Lang.T("        (محاكي Android)"));
            if (s.Config.Lan)
                try { foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName()).Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))) Write("    http://" + ip + ":" + port + Lang.T("        (هاتف على نفس الشبكة)")); }
                catch (SocketException) { }
            foreach (var line in s.Describe()) Write("    " + line);
        }

        public async Task Apply(Card card)
        {
            var s = Running[card.Id];
            try { s.SetTokenSeconds(card.Time.Seconds); }
            catch (InputException e) { await Ask(new Dialog { Title = Lang.T("مدة التوكن"), Text = e.Message, Cancel = Lang.T("إغلاق") }); return; }
            Save(s.Config);
            Write("[" + card.Title + Lang.T("] مدة التوكنات القادمة ") + card.Time.Seconds + Lang.T(" ثانية. الحالي يبقى على وقته، واضغط \"إنهاء صلاحية التوكنات\" لتجديده الآن."));
        }

        public async Task Open(string url) { Write(await Browse(url) ? Lang.T("فُتح ") + url : Lang.T("لم يُفتح المتصفح. افتح الرابط بنفسك: ") + url); }
        public async Task CopyText(string text) { await Copy(text); Write(Lang.T("نُسخ ") + text); }
        public void StopAll() { foreach (var s in Running.Values) s.Stop(); Running.Clear(); }

        void Save(ServerConfig c) { saved[c.Kind] = c; Store(settingsFile, saved, Lang.T("لم تُحفظ الإعدادات: ")); }
        void Store(string file, object value, string problem)
        {
            try { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)); File.WriteAllText(file, new JavaScriptSerializer().Serialize(value), new UTF8Encoding(false)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Write(problem + e.Message); }
        }

        // ---- Own routes ----

        void ShowApis() { Apis.Clear(); for (var i = 0; i < apis.Count; i++) Apis.Add(new ApiRow(apis[i], i, this)); Raise(nameof(NoApis)); }

        /// <summary>Checks the new list, gives it to every running server and saves it.</summary>
        void Change(List<CustomApi> list)
        {
            foreach (var a in list) a.Validate();
            var twice = list.GroupBy(a => a.Shape).FirstOrDefault(g => g.Count() > 1);
            if (twice != null) throw new InputException(Lang.T("الـ API موجود من قبل: \u200E") + twice.Key + "\u200E.");
            foreach (var s in Running.Values) s.CheckApis(list);
            foreach (var s in Running.Values) s.SetApis(list);
            apis = list; Store(apisFile, apis, Lang.T("لم تُحفظ الـ APIs: "));
        }

        public void ChangeStatus(ApiRow row, int status)
        {
            var now = apis[row.Index].Copy(); if (now.Status == status) return;
            now.Status = status;
            if (!now.Responses.ContainsKey(status.ToString())) now.Responses[status.ToString()] = CustomApi.Example(status, now.Method);
            Change(apis.Select((a, i) => i == row.Index ? now : a).ToList());
            Write(now.Method + " " + now.Route + Lang.T(" يرد الآن بـ ") + status);
        }

        public void EditApi(int? index) { Editor = new ApiEditor(index == null ? new CustomApi() : apis[index.Value].Copy(), index); }
        public void CloseEditor() { Editor = null; }
        public void SaveApi()
        {
            var page = Editor; if (page == null) return;
            try
            {
                var now = page.Read(); var list = apis.Select((a, i) => i == page.Index ? now : a).ToList(); if (page.Index == null) list.Add(now);
                Change(list);
                Write((page.Index == null ? Lang.T("أُضيف ") : Lang.T("عُدّل ")) + now.Method + " " + now.Route + Lang.T("، يرد بـ ") + now.Status);
                Editor = null; ShowApis();
            }
            catch (InputException e) { page.Error = e.Message; }
        }

        public async Task DeleteApi(int index)
        {
            var api = apis[index];
            if (!await Ask(new Dialog { Title = Lang.T("حذف الـ API"), Text = Lang.T("سيُحذف \u200E") + api.Method + " " + api.Route + Lang.T("\u200E مع ردوده المحفوظة."), Accept = Lang.T("حذف"), Cancel = Lang.T("إلغاء") })) return;
            Change(apis.Where(a => a != api).ToList()); ShowApis();
        }
    }
}
