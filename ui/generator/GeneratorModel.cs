using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FlutterAuthGen;
using Toolkit;

namespace AuthGeneratorApp
{
    /// <summary>Lines of a running program, shown a few times a second.</summary>
    public class LogText : Notify
    {
        readonly StringBuilder all = new(); readonly GeneratorModel model; string text = "";
        public LogText(GeneratorModel model) { this.model = model; }
        public string Text { get => text; private set => Set(ref text, value); }
        bool waiting;
        public void Clear() { lock (all) all.Clear(); Text = ""; }
        public void Add(string line)
        {
            lock (all) { all.Append(line).Append('\n'); if (waiting) return; waiting = true; }
            Task.Delay(100).ContinueWith(_ => model.OnWindow(Show));
        }
        public void Show() { string s; lock (all) { waiting = false; s = all.ToString(); } Text = s; }
    }

    /// <summary>Everything the window of the generator does.</summary>
    public class GeneratorModel : Notify
    {
        public Action<Action> OnWindow = a => a();
        public Func<string, Task<string>> PickFolder = _ => Task.FromResult<string>(null); public Func<Task<string>> PickContract = () => Task.FromResult<string>(null); public Func<Task<string>> PickFlutter = () => Task.FromResult<string>(null);
        public Func<string, Task> OpenFolder = _ => Task.CompletedTask;
        public FeatureModel Feature { get; } public LogText Log { get; }
        Runner runner; string lastRoot = "";

        public GeneratorModel(string settings = null, string flutter = null)
        {
            Log = new LogText(this);
            outputDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments); flutterPath = flutter ?? Generator.FindFlutter(); found = flutterPath.Length > 0;
            language = Lang.Arabic ? 0 : 1;
            CodeRequest.Text = "{\n  \"phone\": \"+9647700000000\"\n}";
            SignInRequest.Text = "{\n  \"email\": \"user@example.com\",\n  \"password\": \"secret\"\n}";
            presets = Path.Combine(settings ?? Path.Combine(Os.Config, "FlutterAuthGen"), "presets"); ReadPresets();
            Feature = new FeatureModel(this, Path.Combine(settings ?? Path.Combine(Os.Config, "FlutterAuthGen"), "app.txt"));
        }

        // ---- Pages ----

        int page;
        public int Page
        {
            get => page;
            set
            {
                if (value < 0 || value > 5 || !Set(ref page, value)) return;
                ShowStatus("", true); ShowPage();
                if (OnCreate) Analyze();
                Feature.SetShown(OnFeature);
            }
        }
        void ShowPage() { Raise(nameof(PageTitle), nameof(PageHint), nameof(OnProject), nameof(OnSignIn), nameof(OnSignUp), nameof(OnToken), nameof(OnCreate), nameof(OnFeature), nameof(CanNext), nameof(CanBack)); }
        /// <summary>After a change of the language.</summary>
        public void Translate() { ShowStatus("", true); ShowPage(); Raise(nameof(TokenHint), nameof(FlutterHint), nameof(AuthHint)); if (OnCreate) Analyze(); Feature.Translate(); }
        public string PageTitle => page switch { 0 => Lang.T("المشروع"), 1 => Lang.T("تسجيل الدخول"), 2 => Lang.T("إنشاء حساب"), 3 => Lang.T("التوكن والجلسة"), 4 => Lang.T("المراجعة والإنشاء"), _ => Lang.T("إضافة ميزة أو API") };
        public string PageHint => page switch
        {
            0 => Lang.T("اسم المشروع ومكانه والمنصات التي تحتاجها."), 1 => Lang.T("الصق مثالًا من الطلب والرد، والأداة تبني الصفحة وطبقات الكود منهما."), 2 => Lang.T("صفحة اختيارية لتسجيل مستخدم جديد."),
            3 => Lang.T("كيف تبقى الجلسة، وماذا يحدث عند انتهاء التوكن."), 4 => Lang.T("راجع ما اكتشفته الأداة ثم أنشئ المشروع."), _ => Lang.T("أضف إلى مشروع أنشأته الأداة: الصق مثال الرد، وتُكتب كل طبقات الـ Clean Architecture.")
        };
        public bool OnProject => page == 0; public bool OnSignIn => page == 1; public bool OnSignUp => page == 2; public bool OnToken => page == 3; public bool OnCreate => page == 4; public bool OnFeature => page == 5;
        public bool CanNext => page < 4; public bool CanBack => page is > 0 and < 5;
        public void Next() { Page++; } public void Back() { Page--; }

        string status = ""; bool statusOk = true, busy;
        public string Status { get => status; private set => Set(ref status, value); }
        public bool StatusOk { get => statusOk; private set { if (Set(ref statusOk, value)) Raise(nameof(StatusBad)); } } public bool StatusBad => !statusOk;
        internal void ShowStatus(string text, bool ok) { Status = text; StatusOk = ok; }
        /// <summary>One of the two pages works with files.</summary>
        public bool Busy { get => busy; internal set { if (Set(ref busy, value)) Raise(nameof(Idle), nameof(Creating), nameof(CanOpen)); } } public bool Idle => !busy;
        public bool Creating => busy && runner != null; public bool CanOpen => !busy && lastRoot.Length > 0 && Directory.Exists(lastRoot);

        // ---- Fields ----

        string projectName = "my_app", org = "com.example", baseUrl = "https://", outputDir, flutterPath, signInPath = "auth/login", signUpPath = "auth/register", refreshPath = "", logoutPath = "", accessPath = "", refreshTokenPath = "", userPath = "", summary = "";
        bool android = true, ios = true, web, windows, signInForm, signUp, signUpForm, fixPaths, found; int language, tokenMode;
        public string ProjectName { get => projectName; set => Set(ref projectName, value); } public string Org { get => org; set => Set(ref org, value); } public string BaseUrl { get => baseUrl; set => Set(ref baseUrl, value); }
        public string OutputDir { get => outputDir; set => Set(ref outputDir, value); } public string FlutterPath { get => flutterPath; set => Set(ref flutterPath, value); }
        public string FlutterHint => found ? Lang.T("عُثر على Flutter تلقائيًا.") : Lang.T("لم أجد Flutter على الجهاز. ثبّته مع Git ثم اختر flutter.bat من مجلد bin. المعاينة تعمل بدونه.").Replace("flutter.bat", Os.Script("flutter"));
        public string FlutterExample => Os.Windows ? @"...\flutter\bin\flutter.bat" : ".../flutter/bin/flutter";
        public bool Android { get => android; set => Set(ref android, value); } public bool Ios { get => ios; set => Set(ref ios, value); } public bool Web { get => web; set => Set(ref web, value); } public bool Windows { get => windows; set => Set(ref windows, value); }
        public int AppLanguage { get => language; set { if (value >= 0) Set(ref language, value); } }
        public string SignInPath { get => signInPath; set => Set(ref signInPath, value); } public JsonText SignInRequest { get; } = new(); public JsonText SignInResponse { get; } = new(); public bool SignInForm { get => signInForm; set => Set(ref signInForm, value); }
        public bool SignUpEnabled { get => signUp; set => Set(ref signUp, value); } public string SignUpPath { get => signUpPath; set => Set(ref signUpPath, value); } public JsonText SignUpRequest { get; } = new(); public JsonText SignUpResponse { get; } = new(); public bool SignUpForm { get => signUpForm; set => Set(ref signUpForm, value); }
        public int TokenMode { get => tokenMode; set { if (value >= 0 && Set(ref tokenMode, value)) Raise(nameof(TokenHint), nameof(HasRefresh)); } }
        static readonly string[] AuthTypes = { "bearer", "cookie", "api_key", "basic" };
        int authType; string keyHeader = "X-API-Key", codePath = "auth/send-code"; bool sendsCode, refreshForm;
        /// <summary>Bearer, cookie, API key or Basic.</summary>
        public int AuthType { get => authType; set { if (value >= 0 && Set(ref authType, value)) Raise(nameof(IsBearer), nameof(IsKey), nameof(HasRefresh), nameof(AuthHint)); } }
        public bool IsBearer => authType == 0; public bool IsKey => authType == 2; public string KeyHeader { get => keyHeader; set => Set(ref keyHeader, value); }
        public string AuthHint => authType switch { 0 => Lang.T("التوكن من رد تسجيل الدخول يُرسل في Authorization: Bearer. يناسب JWT وOAuth2."), 1 => Lang.T("السيرفر يرسل Cookie بعد الدخول، والتطبيق يحفظها ويرسلها. لا يعمل مع الويب."), 2 => Lang.T("المفتاح من رد تسجيل الدخول يُرسل في Header خاص."), _ => Lang.T("اسم المستخدم وكلمة المرور يُرسلان مع كل طلب، ويُحفظان مشفّرين على الجهاز.") };
        bool inBrowser; string authorizePath = "authorize", clientId = "", scope = new GenConfig().Scope, redirectUri = "";
        /// <summary>Authorization Code with PKCE: the server shows its own sign-in page.</summary>
        public bool InBrowser { get => inBrowser; set => Set(ref inBrowser, value); } public string AuthorizePath { get => authorizePath; set => Set(ref authorizePath, value); } public string ClientId { get => clientId; set => Set(ref clientId, value); } public string Scope { get => scope; set => Set(ref scope, value); } public string RedirectUri { get => redirectUri; set => Set(ref redirectUri, value); }
        public bool SendsCode { get => sendsCode; set => Set(ref sendsCode, value); } public string CodePath { get => codePath; set => Set(ref codePath, value); } public JsonText CodeRequest { get; } = new(); public bool RefreshForm { get => refreshForm; set => Set(ref refreshForm, value); }
        public bool HasRefresh => tokenMode != 2 && IsBearer;
        public string TokenHint => tokenMode switch { 0 => Lang.T("تتحدد من بياناتك: إذا كتبت مسار التحديث تُحدَّث الجلسة، وإلا فالتوكن ثابت."), 1 => Lang.T("عند انتهاء التوكن يطلب التطبيق توكنًا جديدًا ثم يعيد الطلب."), _ => Lang.T("لا يوجد تحديث. رد 401 يخرج المستخدم.") };
        public string RefreshPath { get => refreshPath; set => Set(ref refreshPath, value); } public JsonText RefreshRequest { get; } = new(); public JsonText RefreshResponse { get; } = new(); public string LogoutPath { get => logoutPath; set => Set(ref logoutPath, value); }
        public bool FixPaths { get => fixPaths; set => Set(ref fixPaths, value); } public string AccessTokenPath { get => accessPath; set => Set(ref accessPath, value); } public string RefreshTokenPath { get => refreshTokenPath; set => Set(ref refreshTokenPath, value); } public string UserPath { get => userPath; set => Set(ref userPath, value); }
        public string Summary { get => summary; private set => Set(ref summary, value); }

        // ---- Structure of the app ----

        static readonly string[] States = { "cubit", "bloc", "riverpod" }, ModelKinds = { "plain", "json_serializable", "freezed" };
        int state, models; bool offlineApp, flavors; string devUrl = "http://10.0.2.2:8001/", stagingUrl = "", templates = "";
        public int State { get => state; set { if (value >= 0) Set(ref state, value); } } public int Models { get => models; set { if (value >= 0) Set(ref models, value); } }
        public bool OfflineApp { get => offlineApp; set => Set(ref offlineApp, value); } public bool Flavors { get => flavors; set => Set(ref flavors, value); } public string DevUrl { get => devUrl; set => Set(ref devUrl, value); } public string StagingUrl { get => stagingUrl; set => Set(ref stagingUrl, value); }
        /// <summary>Own templates, for new projects and for features.</summary>
        public string Templates { get => templates; set => Set(ref templates, value); }
        internal void UseTemplates() { Generator.TemplatesFolder = Trim(Templates); }
        public async Task BrowseTemplates() { var p = await PickFolder(Trim(Templates)); if (p != null) Templates = p; }
        /// <summary>Copies of the templates of this program, to begin with.</summary>
        public async Task SaveTemplates()
        {
            var p = await PickFolder(Trim(Templates)); if (p == null) return;
            try { var n = Generator.SaveTemplates(p); Templates = p; ShowStatus(Lang.T("كُتبت القوالب: ") + n, true); }
            catch (Exception e) when (e is InputException or IOException or UnauthorizedAccessException) { ShowStatus(e.Message, false); }
        }

        // ---- Saved settings ----

        readonly string presets; List<string> presetNames = new(); string presetName = "", preset;
        public List<string> PresetNames { get => presetNames; private set { if (Set(ref presetNames, value)) Raise(nameof(HasPresets)); } } public bool HasPresets => presetNames.Count > 0; public string PresetName { get => presetName; set => Set(ref presetName, value); }
        public string Preset { get => preset; set { if (Set(ref preset, value) && value != null) UsePreset(value); } }
        void ReadPresets() { try { PresetNames = Directory.Exists(presets) ? Directory.GetFiles(presets, "*.json").Select(Path.GetFileNameWithoutExtension).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList() : new(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { PresetNames = new(); } }

        /// <summary>Everything but the name and the folders of one project.</summary>
        public void SavePreset()
        {
            var name = Trim(PresetName);
            if (name.Length is 0 or > 60 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.IndexOfAny(new[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' }) >= 0 || name.StartsWith('.')) { ShowStatus(Lang.T("اكتب اسمًا قصيرًا للإعدادات، بلا رموز."), false); return; }
            var c = Read(); c.ProjectName = c.OutputDir = c.FlutterPath = "";
            try { Directory.CreateDirectory(presets); File.WriteAllText(Path.Combine(presets, name + ".json"), new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(c)); ReadPresets(); preset = name; Raise(nameof(Preset)); ShowStatus(Lang.T("حُفظت الإعدادات باسم ") + name, true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { ShowStatus(e.Message, false); }
        }

        void UsePreset(string name)
        {
            try { Fill(new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<GenConfig>(File.ReadAllText(Path.Combine(presets, name + ".json")))); PresetName = name; ShowStatus(Lang.T("استُخدمت الإعدادات ") + name + Lang.T(". اسم المشروع ومجلده بقيا كما هما."), true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException) { ShowStatus(e.Message, false); }
        }
        public Task OpenPresets() { Directory.CreateDirectory(presets); return OpenFolder(presets); }

        void Fill(GenConfig c)
        {
            static int At(string[] all, string x) { return Math.Max(0, Array.IndexOf(all, x)); }
            Org = c.Org; BaseUrl = c.BaseUrl; var p = c.Platforms.Split(','); Android = p.Contains("android"); Ios = p.Contains("ios"); Web = p.Contains("web"); Windows = p.Contains("windows"); AppLanguage = c.Language == "ar" ? 0 : 1;
            SignInPath = c.SignInPath; SignInRequest.Text = c.SignInRequest; SignInResponse.Text = c.SignInResponse; SignInForm = c.SignInForm; SignUpEnabled = c.SignUpEnabled; SignUpPath = c.SignUpPath; SignUpRequest.Text = c.SignUpRequest; SignUpResponse.Text = c.SignUpResponse; SignUpForm = c.SignUpForm;
            AuthType = At(AuthTypes, c.AuthType); KeyHeader = c.ApiKeyHeader; InBrowser = c.AuthorizePath.Length > 0; if (InBrowser) AuthorizePath = c.AuthorizePath; ClientId = c.ClientId; Scope = c.Scope; RedirectUri = c.RedirectUri; SendsCode = c.SendCodePath.Length > 0; if (SendsCode) CodePath = c.SendCodePath; if (c.SendCodeRequest.Length > 0) CodeRequest.Text = c.SendCodeRequest;
            TokenMode = At(new[] { "auto", "refresh", "permanent" }, c.TokenMode); RefreshPath = c.RefreshPath; RefreshRequest.Text = c.RefreshRequest; RefreshResponse.Text = c.RefreshResponse; RefreshForm = c.RefreshForm; LogoutPath = c.LogoutPath;
            AccessTokenPath = c.AccessTokenPath; RefreshTokenPath = c.RefreshTokenPath; UserPath = c.UserPath; FixPaths = (c.AccessTokenPath + c.RefreshTokenPath + c.UserPath).Length > 0;
            State = At(States, c.State); Models = At(ModelKinds, c.Models); OfflineApp = c.Offline; Flavors = (c.DevUrl + c.StagingUrl).Length > 0; if (Flavors) { DevUrl = c.DevUrl; StagingUrl = c.StagingUrl; }
        }

        internal static string Trim(string s) { return (s ?? "").Trim(); }

        GenConfig Read()
        {
            var platforms = new[] { (Android, "android"), (Ios, "ios"), (Web, "web"), (Windows, "windows") }.Where(p => p.Item1).Select(p => p.Item2);
            return new GenConfig
            {
                ProjectName = Trim(ProjectName), Org = Trim(Org), OutputDir = Trim(OutputDir), FlutterPath = Trim(FlutterPath), BaseUrl = Trim(BaseUrl), Platforms = string.Join(",", platforms), Language = AppLanguage == 0 ? "ar" : "en",
                SignInPath = Trim(SignInPath), SignInRequest = SignInRequest.Text.Trim(), SignInResponse = SignInResponse.Text.Trim(), SignInForm = SignInForm,
                SignUpEnabled = SignUpEnabled, SignUpPath = Trim(SignUpPath), SignUpRequest = SignUpRequest.Text.Trim(), SignUpResponse = SignUpResponse.Text.Trim(), SignUpForm = SignUpForm,
                State = States[State], Models = ModelKinds[Models], Offline = OfflineApp, DevUrl = Flavors ? Trim(DevUrl) : "", StagingUrl = Flavors ? Trim(StagingUrl) : "",
                AuthType = AuthTypes[AuthType], ApiKeyHeader = Trim(KeyHeader), AuthorizePath = InBrowser && IsBearer ? Trim(AuthorizePath) : "", ClientId = Trim(ClientId), Scope = Trim(Scope), RedirectUri = Trim(RedirectUri), SendCodePath = SendsCode ? Trim(CodePath) : "", SendCodeRequest = CodeRequest.Text.Trim(), RefreshForm = RefreshForm,
                TokenMode = IsBearer ? new[] { "auto", "refresh", "permanent" }[TokenMode] : "permanent", RefreshPath = IsBearer ? Trim(RefreshPath) : "", RefreshRequest = RefreshRequest.Text.Trim(), RefreshResponse = RefreshResponse.Text.Trim(), LogoutPath = Trim(LogoutPath),
                AccessTokenPath = FixPaths ? Trim(AccessTokenPath) : "", RefreshTokenPath = FixPaths ? Trim(RefreshTokenPath) : "", UserPath = FixPaths ? Trim(UserPath) : ""
            };
        }

        // ---- Review and create ----

        public void Analyze()
        {
            try { Summary = Analyzer.Run(Read()).Summary().Trim(); ShowStatus("", true); }
            catch (InputException e) { Summary = Lang.T("أكمل البيانات أولًا."); ShowStatus(e.Message, false); }
        }

        public async Task Start(bool preview)
        {
            if (busy) return;
            UseTemplates(); var config = Read(); var r = runner = new Runner(Log.Add); Log.Clear(); Busy = true; ShowStatus(Lang.T("جارٍ العمل..."), true);
            var (message, ok) = await Task.Run(() =>
            {
                try
                {
                    if (preview) { Generator.Preview(config, Log.Add); return (Lang.T("كُتب كود المعاينة (lib وtest فقط)."), true); }
                    return Generator.Create(config, Log.Add, r) ? (Lang.T("المشروع جاهز، والفحص والاختبارات ناجحة."), true) : (Lang.T("أُنشئ المشروع، لكن الفحص أظهر مشاكل. راجع السجل."), false);
                }
                catch (InputException e) { return (e.Message, false); }
                catch (Exception e) { Log.Add(e.ToString()); return (Lang.T("خطأ غير متوقع: ") + e.Message, false); }
            });
            runner = null; Log.Show();
            lastRoot = config.OutputDir.Length > 0 && config.ProjectName.Length > 0 ? Path.Combine(config.OutputDir, config.ProjectName) : "";
            Busy = false; ShowStatus(message, ok);
            if (!preview && CanOpen) Feature.Project = lastRoot;
        }

        public void Cancel() { runner?.Cancel(); Feature.Cancel(); }
        public Task Open() { return CanOpen ? OpenFolder(lastRoot) : Task.CompletedTask; }
        public async Task BrowseOutput() { var p = await PickFolder(Trim(OutputDir)); if (p != null) OutputDir = p; }
        public async Task BrowseFlutter() { var p = await PickFlutter(); if (p != null) FlutterPath = p; }
    }

    /// <summary>One request of a contract, with its own choice.</summary>
    public class RequestRow : Notify
    {
        public readonly ApiContract.AppRequest Item; readonly Action changed; bool chosen; public RequestRow(ApiContract.AppRequest r, Action changed) { Item = r; this.changed = changed; chosen = r.Ready; }
        public bool Can => Item.Ready; public bool Chosen { get => chosen; set { if (Can && Set(ref chosen, value)) changed(); } }
        public string Text => Item.Operation.Method + " " + Item.Operation.Path; public string Id => "request_" + System.Text.RegularExpressions.Regex.Replace(Text.ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
        public string Note => Item.Known ? Lang.T("موجود في التطبيق، أو من طلبات الدخول.") : Item.Problem.Length > 0 ? Item.Problem : Item.Config.Feature + (Item.Operation.Summary.Length > 0 ? "  •  " + Item.Operation.Summary : "");
    }

    public class DiffLine { public string Text { get; init; } public bool Added => Text.StartsWith('+'); public bool Removed => Text.StartsWith('-'); public bool Head => Text.StartsWith('@'); }

    public class DiffFile
    {
        public string Path { get; init; } public bool IsNew { get; init; } public List<DiffLine> Lines { get; init; }
        public string Count => (IsNew ? Lang.T("جديد") + "  " : "") + "\u200E+" + Lines.Count(l => l.Added) + (IsNew ? "" : " -" + Lines.Count(l => l.Removed)) + "\u200E";
    }

    /// <summary>What an addition would write, file by file.</summary>
    public class DiffPage : Notify
    {
        DiffFile file; public List<DiffFile> Files { get; } public DiffFile File { get => file; set { if (value != null) Set(ref file, value); } } public string Total { get; }
        public DiffPage(FeaturePlan plan)
        {
            Files = plan.Changed.Keys.Concat(plan.Created.Keys).Select(p => new DiffFile { Path = p, IsNew = plan.Created.ContainsKey(p), Lines = plan.Diff(p).TrimEnd('\n').Split('\n').Skip(2).Select(x => new DiffLine { Text = x }).ToList() }).ToList(); file = Files.FirstOrDefault();
            Total = Lang.T("الملفات: ") + plan.Created.Count + Lang.T(" جديدة، و") + plan.Changed.Count + Lang.T(" تُعدَّل") + ". " + Lang.T("لم يُكتب شيء بعد. ينسّق dart format الأسطر بعد الكتابة.");
        }
    }

    /// <summary>The page that adds a feature or a request to an existing project.</summary>
    public class FeatureModel : Notify
    {
        static readonly string[] Methods = { "GET", "POST", "PUT", "PATCH", "DELETE" }, BodyTypes = { "json", "multipart", "urlencoded" };
        readonly GeneratorModel model; readonly string savedPath; public LogText Log { get; }
        Runner runner; ApiContract.Contract contract; string contractFile = ""; bool shown, failed; int waits;

        public FeatureModel(GeneratorModel model, string savedPath)
        {
            this.model = model; this.savedPath = savedPath; Log = new LogText(model);
            Request.PropertyChanged += (s, e) => Later(); Response.PropertyChanged += (s, e) => Later();
            try
            {
                // Until 1.2.0 the note was project.txt, which the test servers use for their own file.
                var old = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(savedPath), "project.txt"); var note = File.Exists(savedPath) ? savedPath : old;
                if (File.Exists(note) && File.ReadAllText(note).Trim() is { Length: > 0 } last && (note == savedPath || Directory.Exists(last))) project = last;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            Load();
        }

        string project = "", hint = "", name = "", path = "", title = "", action = "", modelName = "", data = "", summary = "", chosen; bool hintBad, page = true, names; int target, method, body; List<string> list = new();
        public string Project { get => project; set { if (Set(ref project, value)) Load(); } }
        public string Hint { get => hint; private set => Set(ref hint, value); } public bool HintBad { get => hintBad; private set => Set(ref hintBad, value); }
        public string ProjectExample => Os.Windows ? @"C:\projects\my_app" : "/home/me/projects/my_app";
        /// <summary>0: a new feature. 1: one that exists.</summary>
        public int Target { get => target; set { if (value >= 0 && Set(ref target, value)) { Raise(nameof(IsNew), nameof(IsOld), nameof(NameLabel)); Later(); } } }
        public bool IsNew => target == 0; public bool IsOld => target == 1; public string NameLabel => IsOld ? Lang.T("الميزة") : Lang.T("اسم الميزة بالإنجليزية");
        public string Name { get => name; set => Change(ref name, value); }
        public List<string> List { get => list; private set => Set(ref list, value); } public string Chosen { get => chosen; set { if (Set(ref chosen, value)) Later(); } }
        public int Method { get => method; set { if (value >= 0 && Set(ref method, value)) { Raise(nameof(IsGet), nameof(HasBody), nameof(Columns), nameof(ResponseLabel), nameof(CanPage)); Later(); } } }
        public bool HasBody => method is > 0 and < 4; public int Columns => HasBody ? 2 : 1; public bool CanPage => method != 4 && ByHand; public string ResponseLabel => method == 0 && live > 0 ? Lang.T("مثال رسالة واحدة (اختياري)") : method == 0 ? Lang.T("مثال الرد") : Lang.T("مثال الرد (اختياري)");
        public string Path { get => path; set => Change(ref path, value); } public JsonText Request { get; } = new(); public JsonText Response { get; } = new();
        public int Body { get => body; set { if (value >= 0 && Set(ref body, value)) Later(); } }
        int live; static readonly string[] Lives = { "", "sse", "websocket" };
        /// <summary>A normal request, Server-Sent Events or a WebSocket.</summary>
        public int Live { get => live; set { if (value >= 0 && Set(ref live, value)) { Raise(nameof(ResponseLabel)); Later(); } } } public bool IsGet => method == 0;
        public bool Page { get => page; set { if (Set(ref page, value)) Later(); } } public string Title { get => title; set => Change(ref title, value); }
        public bool Names { get => names; set { if (Set(ref names, value)) Later(); } } public string Action { get => action; set => Change(ref action, value); } public string ModelName { get => modelName; set => Change(ref modelName, value); } public string Data { get => data; set => Change(ref data, value); }
        public string Summary { get => summary; private set => Set(ref summary, value); }
        public bool Working => runner != null; bool saved; public bool CanUndo => runner == null && saved;

        // ---- From a contract ----

        int source; List<RequestRow> rows = new(); DiffPage diff; string contractNote = "";
        /// <summary>0: one request that is written here. 1: the requests of a contract.</summary>
        public int Source { get => source; set { if (value >= 0 && Set(ref source, value)) { Raise(nameof(FromContract), nameof(ByHand), nameof(CanPage)); Later(); } } }
        public bool FromContract => source == 1; public bool ByHand => source == 0; public List<RequestRow> Rows { get => rows; private set => Set(ref rows, value); } public string ContractFile => contractFile; public bool HasContract => contract != null;
        public string ContractNote { get => contractNote; private set => Set(ref contractNote, value); }
        public DiffPage Diff { get => diff; private set { if (Set(ref diff, value)) Raise(nameof(HasDiff)); } } public bool HasDiff => diff != null;

        public async Task OpenContract()
        {
            var file = await model.PickContract(); if (file == null) return;
            try { contract = await Task.Run(() => ApiContract.Mock.Load(file)); contractFile = file; Raise(nameof(ContractFile), nameof(HasContract)); model.ShowStatus("", true); ReadContract(); }
            catch (Exception e) when (e is InputException or IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException) { model.ShowStatus(e.Message, false); failed = true; }
        }

        /// <summary>The project decides what is new, so this runs again when it changes.</summary>
        void ReadContract()
        {
            if (contract == null) return; var off = Rows.Where(r => r.Can && !r.Chosen).Select(r => r.Text).ToHashSet();
            try { Rows = ApiContract.Generate.Requests(contract, GeneratorModel.Trim(project)).Select(r => new RequestRow(r, Later)).ToList(); foreach (var r in Rows.Where(r => off.Contains(r.Text))) r.Chosen = false; ContractNote = contract.Notes.Count == 0 ? "" : Lang.T("أجزاء من العقد لم تُفهم: ") + string.Join(Lang.T("، "), contract.Notes.Take(4)); }
            catch (Exception e) when (e is InputException or IOException or UnauthorizedAccessException) { Rows = new(); ContractNote = e.Message; }
            Later();
        }

        public void ChooseAll(bool on) { foreach (var r in Rows) r.Chosen = on; }
        public void ShowDiff() { var p = Plan(true); if (p != null) Diff = new DiffPage(p); }
        public void CloseDiff() { Diff = null; }
        void Remembered() { try { saved = FeatureChange.For(GeneratorModel.Trim(project)).Count > 0; } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { saved = false; } Raise(nameof(CanUndo)); }
        void Change(ref string field, string value, [System.Runtime.CompilerServices.CallerMemberName] string property = null) { if (Set(ref field, value, property)) Later(); }

        public void SetShown(bool on) { shown = on; if (on) { Load(); Update(); } }
        public void Translate() { Raise(nameof(NameLabel), nameof(ResponseLabel)); Load(); if (Diff != null) CloseDiff(); if (shown) Update(); }

        /// <summary>The summary follows the fields, but not after every single key.</summary>
        async void Later() { var mine = ++waits; await Task.Delay(350); if (mine == waits && shown) Update(); }
        void Update() { if (runner == null) Plan(false); }

        void Load()
        {
            var before = chosen;
            try
            {
                var features = Features.List(GeneratorModel.Trim(project));
                Hint = Lang.T("الميزات الموجودة: ") + (features.Count == 0 ? Lang.T("لا شيء") : "\u200E" + string.Join(", ", features) + "\u200E"); HintBad = false;
                List = features; Chosen = features.Contains(before) ? before : null; ReadContract();
            }
            catch (Exception e) when (e is InputException || e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                var empty = GeneratorModel.Trim(project).Length == 0;
                Hint = empty ? Lang.T("اختر مشروعًا أنشأته بهذه الأداة.") : e.Message; HintBad = !empty; List = new(); Chosen = null; Rows = new();
            }
            Remembered();
            Later();
        }

        FeatureConfig Read()
        {
            static string T(string s) { return GeneratorModel.Trim(s); }
            return new FeatureConfig
            {
                ProjectDir = T(Project), FlutterPath = T(model.FlutterPath), NewFeature = IsNew, Feature = IsOld ? Chosen ?? "" : T(Name), Method = Methods[Method], Path = T(Path), Request = Request.Text.Trim(), Response = Response.Text.Trim(),
                BodyType = BodyTypes[Body], Live = IsGet ? Lives[Live] : "", Page = Page, PageTitle = T(Title), ActionName = Names ? T(Action) : "", ModelName = Names ? T(ModelName) : "", DataPath = Names ? T(Data) : ""
            };
        }

        FeaturePlan Plan(bool report)
        {
            model.UseTemplates();
            try { if (FromContract && contract == null) throw new InputException(Lang.T("اختر ملف العقد أولًا.")); var p = FromContract ? Features.Plan(Rows.Where(r => r.Chosen).Select(r => { r.Item.Config.FlutterPath = GeneratorModel.Trim(model.FlutterPath); return r.Item.Config; })) : Features.Plan(Read()); Summary = p.Summary; if (failed) { failed = false; model.ShowStatus("", true); } return p; }
            catch (Exception e) when (e is InputException || e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { Summary = e.Message; if (report) { model.ShowStatus(e.Message, false); failed = true; } return null; }
        }

        public async Task Add()
        {
            if (model.Busy) return;
            var plan = Plan(true); if (plan == null) return;
            try { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(savedPath)); File.WriteAllText(savedPath, plan.Root); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            var flutter = GeneratorModel.Trim(model.FlutterPath); var r = runner = new Runner(Log.Add); Log.Clear(); model.Busy = true; Raise(nameof(Working), nameof(CanUndo)); model.ShowStatus(Lang.T("جارٍ الإضافة والفحص..."), true);
            var (message, ok, written) = await Task.Run(() =>
            {
                try { return plan.Apply(flutter, Log.Add, r) ? (Lang.T("أُضيف الطلب، والفحص ناجح."), true, true) : (Lang.T("أُضيف الطلب، لكن الفحص لم ينجح كله. راجع السجل."), false, true); }
                catch (InputException e) { return (plan.Written ? e.Message + Lang.T(" الملفات أُضيفت، ويمكنك التراجع.") : e.Message, false, plan.Written); }
                catch (Exception e) { Log.Add(e.ToString()); return (Lang.T("خطأ غير متوقع: ") + e.Message, false, plan.Written); }
            });
            runner = null;
            if (written)
            {
                if (plan.Route != null) Log.Add(Lang.T("لفتح الصفحة: ") + plan.Route);
                // The next request usually goes into the same feature.
                Load(); if (ByHand) { Target = 1; Chosen = List.FirstOrDefault(f => plan.Created.Keys.Any(k => k.StartsWith("lib/features/" + f + "/")));
                Path = Title = Action = ModelName = Data = ""; Request.Text = Response.Text = ""; }
            }
            Log.Show(); model.Busy = false; Raise(nameof(Working), nameof(CanUndo));
            model.ShowStatus(message + (written && plan.Routes.Count == 1 ? Lang.T("\nلفتح الصفحة: \u200E") + plan.Route + "\u200E" : ""), ok);
        }

        public void Undo()
        {
            if (model.Busy) return;
            try { var last = FeatureChange.For(GeneratorModel.Trim(project)).FirstOrDefault(); if (last == null) { Remembered(); return; } last.Undo(false); }
            catch (InputException e) { model.ShowStatus(Lang.T("لم أتراجع. راجع السجل."), false); Log.Add(e.Message); return; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { model.ShowStatus(e.Message, false); return; }
            Load(); model.ShowStatus(Lang.T("أُزيلت الإضافة، وعاد المشروع كما كان."), true);
        }

        public void Cancel() { runner?.Cancel(); }
        public async Task Browse() { var p = await model.PickFolder(GeneratorModel.Trim(project)); if (p != null) Project = p; }
    }
}
