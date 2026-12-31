using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ApiContract;
using FlutterAuthGen;
using FlutterWorkspace;
using ProjectDoctor;
using SdkManager;
using Toolkit;

namespace WorkspaceApp
{
    public class StepRow
    {
        public WorkspaceStep Step; public bool Idle { get; init; } public string Id => Step.Id; public string Number => Step.State == StepState.Done ? "✓" : Step.State == StepState.Problem ? "!" : Step.Number + ""; public string Title => Step.Title; public string Detail => Step.Detail;
        public bool Done => Step.State == StepState.Done; public bool Bad => Step.State == StepState.Problem; public bool Next => Step.State == StepState.Next; public string Action { get; init; } = ""; public string Second { get; init; } = ""; public bool HasAction => Action.Length > 0; public bool HasSecond => Second.Length > 0; public string ActionId => "do_" + Step.Id; public string SecondId => "also_" + Step.Id;
    }
    public class ToolRow { public string Title { get; init; } public string Text { get; init; } public string Program; public string Id => "tool_" + Path.GetFileNameWithoutExtension(Program); }

    /// <summary>Everything the window of the workspace does.</summary>
    public class WorkspaceModel : Asking
    {
        readonly string settings, tools; Workspace workspace; Runner runner; CancellationTokenSource stop; List<AuthServer> servers = new();
        public Func<string, Task<string>> PickFolder = _ => Task.FromResult<string>(null), PickFile = _ => Task.FromResult<string>(null); public Func<string, Task> OpenFolder = _ => Task.CompletedTask; public Action<Action> OnWindow = a => a(); public Action<string> StartProgram = p => { using var x = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(p) { UseShellExecute = false }); };

        public WorkspaceModel(string settings = null, string flutter = null, string tools = null)
        {
            this.settings = settings ?? Path.Combine(Profiles.DefaultFolder, "workspace.txt"); this.tools = tools ?? AppContext.BaseDirectory; this.flutter = flutter ?? Generator.FindFlutter(); language = Lang.Arabic ? 0 : 1;
            try { if (File.Exists(this.settings)) workspace = Workspace.Load(File.ReadAllText(this.settings).Trim()); } catch (Exception e) when (Expected(e)) { } Show();
        }
        static bool Expected(Exception e) { return e is UserException or InputException or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or System.Net.Http.HttpRequestException; }

        // ---- What is shown ----

        List<StepRow> steps = new(); string log = "", status = "", newName = ""; bool busy, statusBad; readonly StringBuilder all = new(); bool waiting;
        public bool Has => workspace != null; public bool None => workspace == null; public string Name => workspace?.Name ?? ""; public string Folder => workspace?.Folder ?? ""; public List<StepRow> Steps { get => steps; private set => Set(ref steps, value); }
        public bool Busy { get => busy; private set { if (Set(ref busy, value)) { Raise(nameof(Idle)); Fill(); } } } public bool Idle => !busy; public string Log { get => log; private set => Set(ref log, value); } public string Status { get => status; private set => Set(ref status, value); } public bool StatusBad { get => statusBad; private set => Set(ref statusBad, value); } public string NewName { get => newName; set => Set(ref newName, value ?? ""); }
        public bool Serving => servers.Count > 0; public string ServingText => Serving ? Lang.T("السيرفر يعمل: ") + string.Join(", ", servers.Select(s => "\u200Ehttp://localhost:" + s.Config.Port + "\u200E")) : "";
        public List<ToolRow> Tools => new[] { ("AuthServersApp", "Auth Test Servers", Lang.T("سيرفرات تجريبية لكل أنواع الدخول")), ("AuthGeneratorApp", "Flutter Auth Generator", Lang.T("مشاريع Flutter وميزاتها")), ("AndroidSdkApp", "Flutter Environment Manager", Lang.T("Android SDK والأجهزة والمساحة")), ("ProjectDoctorApp", "Project Doctor", Lang.T("هل يناسب المشروع هذا الجهاز؟")) }.Select(t => new ToolRow { Program = Path.Combine(tools, Os.Program(t.Item1)), Title = t.Item2, Text = t.Item3 }).Where(t => File.Exists(t.Program)).ToList(); public bool HasTools => Tools.Count > 0;

        void Fill()
        {
            if (workspace == null) { Steps = new(); return; }
            Steps = workspace.Steps().Select(s =>
            {
                var (one, two) = s.Id switch
                {
                    "workspace" => (Lang.T("فتح المجلد"), ""), "contract" => (workspace.Contract.Length == 0 ? Lang.T("اختيار العقد") : Lang.T("تبديل العقد"), ""), "server" => (workspace.Contract.Length == 0 ? "" : File.Exists(workspace.ServersPath) ? Lang.T("تحديث من العقد") : Lang.T("إنشاء"), !File.Exists(workspace.ServersPath) ? "" : Serving ? Lang.T("إيقاف السيرفر") : Lang.T("تشغيل السيرفر")),
                    "app" => (!File.Exists(workspace.ServersPath) ? "" : workspace.App.Length == 0 ? Lang.T("إنشاء تطبيق") : Lang.T("إضافة الجديد من العقد"), workspace.App.Length == 0 && workspace.Contract.Length > 0 ? Lang.T("استخدام تطبيق موجود") : ""), "doctor" => (workspace.App.Length == 0 ? "" : Lang.T("فحص"), ""), "test" => (workspace.App.Length == 0 ? "" : Lang.T("تشغيل الاختبارات"), ""),
                    _ => (workspace.App.Length == 0 ? "" : Lang.T("مقارنة"), workspace.Results.GetValueOrDefault("backend")?.Ok == true ? Lang.T("التبديل إليه") : "")
                };
                return new StepRow { Step = s, Idle = !busy, Action = one, Second = two };
            }).ToList();
        }
        void Show() { Fill(); Raise(nameof(Has), nameof(None), nameof(Name), nameof(Folder), nameof(Serving), nameof(ServingText)); }
        public void Translate() { Raise(""); Show(); Say("", true); }
        void Say(string text, bool ok) { Status = text; StatusBad = !ok; }
        void Write(string line) { lock (all) { all.Append(line).Append('\n'); if (all.Length > 400000) all.Remove(0, 100000); if (waiting) return; waiting = true; } Task.Delay(120).ContinueWith(_ => OnWindow(ShowLog)); }
        void ShowLog() { string s; lock (all) { waiting = false; s = all.ToString(); } Log = s; }

        /// <summary>Work with files or programs, one after the other.</summary>
        async Task Run(string what, Func<CancellationToken, Task<string>> work)
        {
            if (busy) return; stop = new(); runner = new Runner(Write); lock (all) all.Clear(); Log = ""; Busy = true; Say(what, true);
            try { var text = await work(stop.Token); Say(text ?? "", true); }
            catch (OperationCanceledException) { Say(Lang.T("أُلغيت العملية."), false); }
            catch (Exception e) when (Expected(e)) { Say(e.Message, false); }
            finally { ShowLog(); Busy = false; Show(); }
        }
        public void Cancel() { stop?.Cancel(); runner?.Cancel(); }

        // ---- The workspace ----

        void Use(Workspace w) { StopServers(); workspace = w; try { Directory.CreateDirectory(Path.GetDirectoryName(settings)); File.WriteAllText(settings, w.Folder); } catch (Exception e) when (Expected(e)) { } Say("", true); Show(); }
        public async Task Create() { var p = await PickFolder(Lang.T("اختر مجلدًا لمساحة العمل")); if (p == null) return; try { var w = NewName.Trim().Length > 0 && Directory.EnumerateFileSystemEntries(p).Any() ? Path.Combine(p, string.Concat(NewName.Trim().Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'))) : p; Use(Workspace.Create(w, NewName)); NewName = ""; } catch (Exception e) when (Expected(e)) { Say(e.Message, false); } }
        public async Task Open() { var p = await PickFolder(Lang.T("اختر مجلد مساحة العمل")); if (p == null) return; try { Use(Workspace.Load(p)); } catch (Exception e) when (Expected(e)) { Say(e.Message, false); } }
        public void Leave() { StopServers(); workspace = null; try { File.Delete(settings); } catch (Exception e) when (Expected(e)) { } Say("", true); Show(); }
        public void StartTool(ToolRow t) { try { StartProgram(t.Program); } catch (Exception e) when (Expected(e) || e is System.ComponentModel.Win32Exception) { Say(e.Message, false); } }

        // ---- Steps ----

        public Task Do(StepRow r)
        {
            switch (r.Id)
            {
                case "workspace": return OpenFolder(Folder);
                case "contract": return Contract();
                case "server": return Run(Lang.T("جارٍ إنشاء السيرفر..."), ct => Task.Run(() => { var (added, kept, notes) = workspace.MakeServer(); foreach (var n in notes.Distinct()) Write("! " + n); return Lang.T("جديد: ") + added + Lang.T("، باقٍ كما كان: ") + kept; }));
                case "app": if (workspace.App.Length == 0) { HasForm = true; return Task.CompletedTask; } return Features();
                case "doctor": return Run(Lang.T("جارٍ الفحص..."), async ct => { var report = await Task.Run(() => workspace.Doctor(false, ct)); foreach (var i in report.Items) { Write((i.Status == ProjectDoctor.Status.Compatible ? "✓ " : i.Status >= ProjectDoctor.Status.Missing ? "✕ " : "! ") + i.Title + "   " + i.Current); if (i.Status != ProjectDoctor.Status.Compatible) foreach (var x in i.Reasons.Concat(i.Fixes)) Write("    " + x); } return workspace.Results["doctor"].Text; });
                case "test": StopServers(); return Run(Lang.T("جارٍ الاختبار..."), ct => Task.Run(() => { if (!workspace.Test(flutter, Write, runner)) throw new UserException(workspace.Results["test"].Text); return workspace.Results["test"].Text; }));
                default: HasBackendForm = true; if (BackendUrl.Length == 0) BackendUrl = workspace.Backend; return Task.CompletedTask;
            }
        }
        public Task Also(StepRow r) { return r.Id switch { "server" => Serve(), "app" => UseApp(), "backend" => Switch(), _ => Task.CompletedTask }; }

        async Task Contract() { var f = await PickFile(Lang.T("اختر ملف العقد")); if (f == null) return; await Run(Lang.T("جارٍ قراءة العقد..."), ct => Task.Run(() => { var c = workspace.UseContract(f); foreach (var n in c.Notes) Write("! " + n); return c.Title + ": " + c.Operations.Count + Lang.T(" طلب"); })); }
        async Task Serve() { if (Serving) { StopServers(); Show(); return; } await Run("", ct => Task.Run(() => { servers = workspace.StartServers(Write); return Lang.T("السيرفر يعمل على هذا الجهاز فقط."); })); }
        public void StopServers() { foreach (var s in servers) s.Stop(); servers = new(); Raise(nameof(Serving), nameof(ServingText)); }
        async Task UseApp() { var p = await PickFolder(Lang.T("اختر مجلد المشروع")); if (p == null) return; await Run("", ct => Task.Run(() => { workspace.UseApp(p); return p; })); }

        async Task Features()
        {
            FeaturePlan plan = null; await Run(Lang.T("جارٍ المقارنة مع العقد..."), ct => Task.Run(() => { plan = workspace.PlanFeatures(); if (plan == null) return Lang.T("لا يوجد طلب جديد لإضافته."); Write(plan.Diff()); return ""; })); if (plan == null) return;
            if (!await Ask(new Dialog { Title = Lang.T("إضافة إلى التطبيق؟"), Text = plan.Summary.Split("\n\n")[0], Long = plan.Diff(), Accept = Lang.T("إضافة"), Cancel = Lang.T("إلغاء") })) return;
            await Run(Lang.T("جارٍ الإضافة والفحص..."), ct => Task.Run(() => workspace.AddFeatures(plan, flutter, Write, runner) ? Lang.T("أُضيفت الميزات، والفحص ناجح.") : throw new UserException(Lang.T("أُضيفت الميزات، لكن الفحص لم ينجح كله. راجع السجل."))));
        }

        // ---- A new app ----

        bool form; string appName = "my_app"; readonly string flutter; int state, models, language; bool offline, ios; static readonly string[] States = { "cubit", "bloc", "riverpod" }, ModelKinds = { "plain", "json_serializable", "freezed" };
        public bool HasForm { get => form; set { if (Set(ref form, value)) Raise(nameof(HasPage)); } } public string AppName { get => appName; set => Set(ref appName, value ?? ""); } public int State { get => state; set { if (value >= 0) Set(ref state, value); } } public int Models { get => models; set { if (value >= 0) Set(ref models, value); } } public int AppLanguage { get => language; set { if (value >= 0) Set(ref language, value); } } public bool Offline { get => offline; set => Set(ref offline, value); } public bool Ios { get => ios; set => Set(ref ios, value); }
        public Task MakeApp()
        {
            HasForm = false; var o = new AppOptions { Name = AppName, State = States[State], Models = ModelKinds[Models], Offline = Offline, Platforms = Ios ? "android,ios" : "android", Language = AppLanguage == 0 ? "ar" : "en", Flutter = flutter };
            return Run(Lang.T("جارٍ إنشاء التطبيق. قد يحتاج دقيقتين..."), ct => Task.Run(() => { if (!workspace.MakeApp(o, Write, runner)) throw new UserException(Lang.T("أُنشئ المشروع، لكن الفحص أظهر مشاكل. راجع السجل.")); var plan = workspace.PlanFeatures(); if (plan != null && !workspace.AddFeatures(plan, flutter, Write, runner)) throw new UserException(Lang.T("أُضيفت الميزات، لكن الفحص لم ينجح كله. راجع السجل.")); return Lang.T("التطبيق جاهز، والفحص والاختبارات ناجحة."); }));
        }

        // ---- The real backend ----

        bool backendForm; string url = "", token = "", realContract = ""; public bool HasBackendForm { get => backendForm; set { if (Set(ref backendForm, value)) Raise(nameof(HasPage)); } } public bool HasPage => form || backendForm;
        public string BackendUrl { get => url; set => Set(ref url, value ?? ""); } /// <summary>Kept only until the check has ended.</summary>
        public string Token { get => token; set => Set(ref token, value ?? ""); } public string RealContract { get => realContract; set => Set(ref realContract, value ?? ""); }
        public void ClosePages() { HasForm = HasBackendForm = false; Token = ""; }
        public Task CheckBackend()
        {
            HasBackendForm = false; var headers = new Dictionary<string, string>(); if (Token.Trim().Length > 0) headers["Authorization"] = "Bearer " + Token.Trim(); Token = "";
            return Run(Lang.T("جارٍ المقارنة. تُرسل طلبات GET فقط..."), async ct =>
            {
                void Differences(IEnumerable<Difference> l) { foreach (var d in l) Write((d.Breaking ? "    ✕ " : "    · ") + (d.Where.Length > 0 ? d.Where + ": " : "") + d.Text); }
                var real = RealContract.Trim().Length == 0 ? null : await Workspace.LoadReal(RealContract.Trim(), ct); var (_, more) = await workspace.CheckBackend(BackendUrl.Trim(), headers, real, r => { Write((r.Skipped.Length > 0 ? "-  " : r.Ok ? "✓  " : "✕  ") + r.Operation + "   " + (r.Skipped.Length > 0 ? r.Skipped : r.Status + "")); Differences(r.Differences); }, ct);
                foreach (var g in more.GroupBy(d => d.Operation)) { Write(g.Key); Differences(g); } var result = workspace.Results["backend"]; if (!result.Ok) throw new UserException(result.Text); return result.Text;
            });
        }

        async Task Switch()
        {
            try
            {
                var plan = workspace.PlanSwitch(); if (plan.Files.Count == 0) { Say(Lang.T("التطبيق يستخدم هذا العنوان."), true); return; }
                if (!await Ask(new Dialog { Title = Lang.T("كتابة عنوان الـ Backend الحقيقي في التطبيق؟"), Text = string.Join("\n", plan.Files.SelectMany(f => new[] { f.Name }.Concat(f.Diff())).Select(l => "\u200E" + l)) + "\n\n" + Lang.T("تُحفظ نسخة، ويمكن التراجع من Project Doctor."), Accept = Lang.T("كتابة"), Cancel = Lang.T("إلغاء") })) return;
                new ProjectFixer().Apply(plan); Say(Lang.T("يستخدم التطبيق الآن ") + workspace.Backend, true);
            }
            catch (Exception e) when (Expected(e)) { Say(e.Message, false); }
        }
    }
}
