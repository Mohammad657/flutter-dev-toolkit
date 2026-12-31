using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SdkManager;
using Toolkit;

namespace AndroidSdkApp
{
    public class Step
    {
        public string Title { get; init; } public string Detail { get; init; } public string Action { get; init; } public string Mark { get; init; }
        public bool Done { get; init; } public bool Next { get; set; } public int Page; public string Id { get; init; }
    }

    public class VersionOption
    {
        public RemotePackage Package; public LocalPackage Installed;
        public string Label { get; init; } public string Tag { get; init; } public string SizeText { get; init; }
        public bool HasTag => Tag.Length > 0; public bool Local => Installed != null;
        public PackageState State => Installed == null ? PackageState.Available : Package.Revision.CompareTo(Installed.Revision) > 0 ? PackageState.Update : PackageState.Installed;
        public string StateText => State == PackageState.Installed ? Lang.T("مثبت") : State == PackageState.Update ? Lang.T("يتوفر تحديث") : Lang.T("غير مثبت");
        public bool Ok => State == PackageState.Installed; public bool Warn => State == PackageState.Update;
    }

    /// <summary>One card of the ANDROID FLUTTER page.</summary>
    public class Essential : Notify
    {
        VersionOption chosen; bool isChecked, expanded; internal Action Changed = () => { };
        public string Key; public string Title { get; init; } public string Description { get; init; } public string Tag { get; init; }
        public List<VersionOption> Versions { get; set; } public VersionOption Recommended, Latest;
        public string PickId => "pick_" + Key.TrimEnd(';'); public string MoreId => "more_" + Key.TrimEnd(';');

        public VersionOption Chosen { get => chosen; set { if (value == null || value == chosen) return; chosen = value; if (!CanInstall) isChecked = false; else if (Tag == "") isChecked = true; Raise(""); Changed(); } }
        public bool CanInstall => chosen.State != PackageState.Installed;
        public bool Checked { get => isChecked && CanInstall; set { if (value == Checked) return; isChecked = value; Raise(nameof(Checked)); Changed(); } }
        public bool Expanded { get => expanded; set => Set(ref expanded, value); }
        public bool HasTag => Tag.Length > 0; public bool Ok => chosen.Ok; public bool Warn => chosen.Warn;
        public string StateText => chosen.StateText; public string VersionText => chosen.Label; public string VersionNote => chosen.Tag.Length > 0 ? chosen.Tag : chosen.SizeText;
    }

    /// <summary>One package of the long list.</summary>
    public class PackageRow : Notify
    {
        public readonly PackageItem Item; readonly Action changed;
        public PackageRow(PackageItem item, Action changed) { Item = item; this.changed = changed; }
        public bool Selected { get => Item.Selected; set { if (Item.Selected == value) return; Item.Selected = value; Raise(nameof(Selected)); changed(); } }
        public string Name => Item.Name; public string Path => Item.Path; public string VersionText => Item.VersionText; public string SizeText => Item.SizeText; public string StateText => Item.StateText;
        public string Tag => Item.Tag; public bool HasTag => Tag.Length > 0; public bool Ok => Item.State == PackageState.Installed; public bool Warn => Item.State == PackageState.Update;
    }

    public class JdkCard { public JdkRelease Release; public string Title => Release.Title; public string Detail => Release.Detail; public string Tag { get; init; } public bool HasTag => Tag.Length > 0; public string Note { get; init; } public string ButtonText { get; init; } public bool CanDownload { get; init; } }
    public class JdkRow
    {
        public JdkInfo Info; public string Title => Info.Title; public string Vendor => Info.Vendor; public string Path => Info.Path;
        public bool Home { get; init; } public bool Linked { get; init; } public bool CanSetHome { get; init; } public bool CanLink { get; init; }
    }
    public class LicenseRow { public string Id { get; init; } public string Text; public bool Accepted { get; init; } public string Mark => Accepted ? "✓" : "–"; }
    public class BrowserRow { public string Name { get; init; } public string Path { get; init; } public bool Active { get; init; } public bool Other => !Active; }

    public class DoctorRow
    {
        readonly DoctorSection s; public DoctorRow(DoctorSection s) { this.s = s; }
        public string Title => s.Title; public string Details => s.Details; public string Fix => s.Fix; public bool Ok => s.Status == "ok"; public bool Warn => s.Status == "partial"; public bool Bad => !Ok && !Warn;
        public bool HasDetails => !Ok && Details.Length > 0; public string Mark => Ok ? "✓" : Warn ? "!" : "✕";
        // The part of Windows can only be switched off with one click where it is not needed, and the browser is only saved on Windows.
        public bool HasFix => Fix == "android" || Os.Windows && (Fix == "browser" || Fix == "visualstudio");
        public string FixText => Fix == "browser" ? Lang.T("اختيار متصفح") : Fix == "visualstudio" ? Lang.T("إيقاف منصة Windows") : Lang.T("فتح خطوات Android");
    }

    /// <summary>A job of the queue with the work that it does. The job reports from another thread.</summary>
    public class JobRow : Notify
    {
        public readonly Job Job; internal readonly string Key; internal readonly Func<Job, CancellationToken, Task> Work; internal readonly CancellationTokenSource Cancel = new();
        public JobRow(string title, string key, Func<Job, CancellationToken, Task> work, Action<Action> onWindow)
        {
            Job = new Job(title) { FileName = key }; Key = key; Work = work;
            Job.PropertyChanged += (s, e) => onWindow(() => Raise(""));
        }
        public string Title => Job.Title; public string FileName => Job.FileName; public string RetryId => "retry_" + Key; public string StateText => Job.StateText; public string Detail => Job.Detail; public bool HasDetail => Detail.Length > 0;
        public double BarValue => Job.BarValue; public bool Indeterminate => Job.Indeterminate; public bool CanStop => !Job.Finished; public bool CanRetry => Job.CanRetry; public bool HasBar => !CanRetry;
        public bool Ok => Job.State == JobState.Done; public bool Bad => Job.State == JobState.Failed;
    }

    /// <summary>Everything the window does, without the window.</summary>
    public class SdkModel : Asking
    {
        readonly Settings settings; Sdk sdk; readonly Repository repository; readonly string jdkApi; Catalog catalog; JdkManager jdkManager; Flutter flutter; FlutterNeeds needs;
        List<LocalPackage> local = new(); List<PackageRow> all = new(); List<JdkInfo> found = new(); List<JdkRelease> releases;

        /// <summary>Opens the picker of the system. The text is its title.</summary>
        public Func<string, Task<string>> PickFolder = _ => Task.FromResult<string>(null), PickFile = _ => Task.FromResult<string>(null);
        public Func<string, Task> OpenFolder = _ => Task.CompletedTask;
        /// <summary>Runs on the thread of the window.</summary>
        public Action<Action> OnWindow = a => a();

        /// <summary>The addresses are replaced in tests.</summary>
        public SdkModel(string address = null, string jdkApi = null, FlutterEnvironment.Shell shell = null, string home = null, string flutters = null)
        {
            settings = Settings.Load(); this.jdkApi = jdkApi;
            var program = File.Exists(settings.FlutterPath) ? settings.FlutterPath : Flutter.Find(); if (program != null) flutter = new Flutter(program);
            sdk = new Sdk(settings.SdkPath.Length > 0 ? settings.SdkPath : Sdk.Detect(Flutter.Setting("android-sdk")).FirstOrDefault() ?? Sdk.DefaultPath);
            repository = new Repository(Path.Combine(Settings.Folder, "cache"), address ?? Repository.Official);
            Environment = new EnvironmentModel(this, shell, home, flutters);
            jdkManager = NewManager(settings.JdkRoot.Length > 0 ? settings.JdkRoot : Path.Combine(Settings.Folder, "jdk"));
        }
        JdkManager NewManager(string root) { return jdkApi == null ? new JdkManager(root) : new JdkManager(root, jdkApi); }

        static bool Expected(Exception e) { return e is UserException || e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException; }
        static bool Same(string a, string b) { return a != null && b != null && string.Equals(Os.Trim(a), Os.Trim(b), Os.PathCase); }
        /// <summary>The texts name the programs of Windows.</summary>
        static string Named(string text) { return Os.Windows ? text : text.Replace("flutter.bat", "flutter").Replace("bin\\javac.exe", "bin/javac"); }

        /// <summary>The pages for versions, devices, disk space and other computers.</summary>
        public EnvironmentModel Environment { get; }
        public Func<string, Task<string>> SaveFile = _ => Task.FromResult<string>(null);
        internal void Toasted(string text) { ShowToast(text); } internal Task Explain(string title, string text) { return Tell(title, text); } internal Task<bool> Confirm(string title, string text, string yes) { return Sure(title, text, yes); }
        internal async Task InstallPaths(List<string> paths)
        {
            if (catalog == null) { await Tell(Lang.T("لم تنجح العملية"), Lang.T("لم تُقرأ قائمة الحزم بعد. تحقق من الاتصال.")); return; }
            var found = catalog.Packages.Where(p => paths.Contains(p.Path)).GroupBy(p => p.Path).Select(g => g.OrderByDescending(p => p.Stable).ThenByDescending(p => p.Revision).First()).ToList(); var gone = paths.Except(found.Select(p => p.Path)).ToList();
            if (gone.Count > 0) await Tell(Lang.T("حزم لم تعد في المستودع"), string.Join("\n", gone)); await Install(found);
        }

        // ---- Window ----

        public string Theme => settings.Theme;
        public void SaveTheme(string name) { settings.Theme = name; Save(); }
        void Save() { try { settings.Save(); } catch (Exception e) when (Expected(e)) { ShowToast(e.Message); } }

        int page; public int Page { get => page; set { if (value < 0 || !Set(ref page, value)) return; ShowPage(); if (page == 3) LoadJdks(); if (page == 5) FlutterPage(); if (page >= 7) _ = Environment.Open(page); } }
        void ShowPage() { Raise(nameof(PageTitle), nameof(PageHint), nameof(OnHome), nameof(OnEssentials), nameof(OnPackages), nameof(OnJdk), nameof(OnLicenses), nameof(OnFlutter), nameof(OnDownloads), nameof(HasRefresh)); }
        public bool OnHome => page == 0; public bool OnEssentials => page == 1; public bool OnPackages => page == 2; public bool OnJdk => page == 3; public bool OnLicenses => page == 4; public bool OnFlutter => page == 5; public bool OnDownloads => page == 6;
        public string PageTitle => page switch { 0 => Lang.T("البداية"), 1 => "ANDROID FLUTTER", 2 => Lang.T("كل الحزم"), 3 => "JDK", 4 => Lang.T("التراخيص"), 5 => Lang.T("Flutter والمنصات"), 7 => Lang.T("إصدارات Flutter"), 8 => Lang.T("الأجهزة والمحاكيات"), 9 => Lang.T("مساحة القرص"), 10 => Lang.T("بيئة هذا الجهاز"), _ => Lang.T("التنزيلات") };
        public string PageHint => page switch
        {
            0 => Lang.T("كل ما يحتاجه Flutter لبناء تطبيقات Android، بالترتيب."), 1 => Lang.T("الحزم الأساسية. اضغط اسم أي حزمة لاختيار إصدار آخر."), 2 => Lang.T("كل حزم Android SDK من المستودع الرسمي."),
            3 => Lang.T("Eclipse Temurin من الموقع الرسمي. يحتاجه Gradle لبناء تطبيقات Android، وهو منفصل عن Flutter."), 4 => Lang.T("اقرأ نص الترخيص ثم قرر. لا تُقبل التراخيص تلقائيًا أبدًا."),
            5 => Lang.T("اربط الأدوات، وأوقف المنصات التي لا تحتاجها، واختر متصفح الويب."), 7 => Lang.T("عدة إصدارات بجانب بعضها، ولكل مشروع إصداره."), 8 => Lang.T("الهواتف والمحاكيات وسجل Logcat."), 9 => Lang.T("ما تحفظه أدوات البناء على القرص، وما يمكن حذفه."), 10 => Lang.T("ما يحتاجه البناء هنا، ونقل البيئة إلى جهاز آخر."), _ => Lang.T("حالة كل ملف وحزمة.")
        };
        /// <summary>After a change of the language.</summary>
        public void Translate()
        {
            Toast = ""; JdkMessage = ""; Raise(""); Show(); LoadJdkPage(); FlutterPage(); JobsChanged(); Environment.Translate();
            if (doctorDone) DoctorState = DoctorResult();
            if (page == 3) LoadJdks();
            if (HasBanner) _ = Reload();
        }

        string toast = ""; int toasts;
        public string Toast { get => toast; private set { if (Set(ref toast, value)) Raise(nameof(HasToast)); } } public bool HasToast => toast.Length > 0;
        async void ShowToast(string text) { Toast = text; var mine = ++toasts; await Task.Delay(5000); if (mine == toasts) Toast = ""; }

        string banner = ""; bool canRetry;
        public string Banner { get => banner; private set { if (Set(ref banner, value ?? "")) Raise(nameof(HasBanner)); } } public bool HasBanner => banner.Length > 0;
        public bool CanRetry { get => canRetry; private set => Set(ref canRetry, value); }

        Task Tell(string title, string text) { return Ask(new Dialog { Title = title, Text = text, Cancel = Lang.T("إغلاق") }); }
        Task<bool> Sure(string title, string text, string yes) { return Ask(new Dialog { Title = title, Text = text, Accept = yes, Cancel = Lang.T("إلغاء") }); }

        // ---- Data ----

        bool loading; public bool Loading { get => loading; private set { if (Set(ref loading, value)) Raise(nameof(CanRefresh)); } } public bool CanRefresh => !loading; public bool HasRefresh => page < 6;

        /// <summary>Reads the official lists again, then everything on the disk.</summary>
        public async Task Reload(bool again = false)
        {
            if (loading) return;
            Loading = true; if (again) releases = null;
            try
            {
                if (catalog == null) { Banner = Lang.T("جارٍ قراءة المستودع الرسمي..."); CanRetry = false; PackagesEmpty = Lang.T("جارٍ قراءة القائمة..."); }
                await Refresh(false); // what is installed shows at once
                string problem = null;
                try
                {
                    catalog = await repository.Load(CancellationToken.None, c => OnWindow(async () => { if (catalog == null) { catalog = c; await Refresh(); } }));
                    if (catalog.FromCache != null) problem = Lang.T("لا يوجد اتصال. القائمة محفوظة من ") + catalog.FromCache.Value.ToString("yyyy-MM-dd HH:mm") + ".";
                    else if (catalog.Warnings.Count > 0) problem = string.Join(" ", catalog.Warnings);
                }
                catch (UserException e) { problem = e.Message; if (catalog == null) PackagesEmpty = e.Message; }
                Banner = problem; CanRetry = problem != null;
                await Refresh();
                if (page == 3) LoadJdks();
            }
            finally { Loading = false; }
        }

        /// <summary>Reads the disk again and shows the result everywhere.</summary>
        async Task Refresh(bool lists = true)
        {
            var useTools = settings.UseGoogleTools && lists && catalog != null; var c = catalog; var s = sdk; var f = flutter; var previews = settings.Previews; var manager = jdkManager;
            string toolError = null; List<PackageItem> fresh = null; List<LocalPackage> disk = null; List<JdkInfo> java = null; FlutterNeeds wanted = null;
            await Task.Run(() =>
            {
                disk = s.Scan(); wanted = f?.Needs(); java = manager.Detect(settings.ExtraJdks.Concat(new[] { Flutter.Setting("jdk-dir") }));
                if (c == null) return;
                if (useTools) try { fresh = GoogleTools.Join(new GoogleTools(s.Root).List(previews, CancellationToken.None), c, disk); } catch (UserException e) { toolError = e.Message; }
                fresh ??= c.Join(disk, previews);
            });
            if (s != sdk || c != catalog) return; // the user changed the folder, or a newer list came
            local = disk; needs = wanted; found = java;
            if (toolError != null) { Banner = toolError + Lang.T(" المعروض الآن من المستودع الرسمي."); CanRetry = false; }
            if (fresh != null)
            {
                var selected = all.Where(i => i.Selected).Select(i => i.Path).ToHashSet(); foreach (var i in fresh) i.Selected = selected.Contains(i.Path);
                all = fresh.Select(i => new PackageRow(i, PackagesChanged)).ToList();
            }
            Show();
            if (page == 3) LoadJdkPage();
            if (page == 5) FlutterPage();
        }

        void Show() { if (catalog != null) { Filter(); FillEssentials(); FillLicenses(); } SdkCard(); FillSteps(); }

        // ---- Home ----

        public string SdkPath => sdk.Root;
        string sdkInfo = "", sdkWarning = "", readyText = ""; int ready; List<Step> steps = new();
        public string SdkInfo { get => sdkInfo; private set => Set(ref sdkInfo, value); }
        public string SdkWarning { get => sdkWarning; private set { if (Set(ref sdkWarning, value)) Raise(nameof(HasSdkWarning)); } } public bool HasSdkWarning => sdkWarning.Length > 0;
        public string ReadyText { get => readyText; private set => Set(ref readyText, value); } public int Ready { get => ready; private set => Set(ref ready, value); }
        public List<Step> Steps { get => steps; private set => Set(ref steps, value); }

        void SdkCard()
        {
            Raise(nameof(SdkPath));
            var info = local.Count > 0 ? Lang.T("الحزم المثبتة: ") + local.Count : Lang.T("لا توجد حزم هنا بعد. يُنشأ المجلد مع أول تثبيت.");
            try { info += Lang.T("   •   المساحة المتاحة على القرص: ") + Format.Size(new DriveInfo(Path.GetPathRoot(sdk.Root)).AvailableFreeSpace); } catch (Exception e) when (e is ArgumentException || Expected(e)) { }
            SdkInfo = info; SdkWarning = Sdk.PathProblem(sdk.Root) ?? "";
        }

        bool Has(string path) { return local.Any(p => p.Path == path); }

        void FillSteps()
        {
            var list = new List<Step>();
            void Add(string title, bool done, string yes, string no, string action, int to) { list.Add(new Step { Title = title, Done = done, Detail = done ? yes : no, Action = done ? Lang.T("عرض") : action, Page = to, Mark = done ? "✓" : list.Count + 1 + "", Id = "step_" + (list.Count + 1) }); }
            var linkedJdk = JdkManager.Read(Flutter.Setting("jdk-dir")) ?? JdkManager.Read(UserEnv.Get("JAVA_HOME")); var jdk = linkedJdk ?? found.FirstOrDefault(j => j.Major >= 17);
            Add(Lang.T("تثبيت JDK"), jdk != null, jdk == null ? "" : "JDK " + jdk.Version + "  •  " + jdk.Vendor, Lang.T("يحتاجه Gradle. الموصى به Temurin 21."), Lang.T("تثبيت JDK"), 3);
            var tools = local.Where(p => p.Path.StartsWith("cmdline-tools;")).OrderByDescending(p => p.Revision).FirstOrDefault();
            Add("Android Command-line Tools", tools != null, tools == null ? "" : Lang.T("الإصدار ") + tools.Revision, Lang.T("أدوات Google لإدارة SDK. يطلبها flutter doctor."), Lang.T("تنزيل"), 1);
            var ids = catalog == null ? new List<string>() : Essentials.Where(e => e.Tag == "").Select(e => e.Chosen.Package.LicenseId).Where(i => i != null && catalog.Licenses.ContainsKey(i)).Distinct().ToList();
            Add(Lang.T("تراخيص Android"), ids.Count > 0 && ids.All(i => sdk.IsAccepted(i, catalog.Licenses[i])), Lang.T("وافقت على تراخيص الحزم الأساسية."), Lang.T("اقرأ الترخيص ووافق عليه لتتمكن من تثبيت الحزم."), Lang.T("قراءة التراخيص"), 4);
            var api = needs?.CompileSdk; var missing = new List<string>();
            if (!Has("platform-tools")) missing.Add("Platform-Tools");
            if (!(api != null ? Has("platforms;android-" + api) : local.Any(p => p.Path.StartsWith("platforms;")))) missing.Add("SDK Platform " + api);
            if (!local.Any(p => p.Path.StartsWith("build-tools;"))) missing.Add("Build-Tools");
            Add(Lang.T("الحزم الأساسية"), missing.Count == 0, Lang.T("Platform-Tools وSDK Platform") + (api != null ? " " + api : "") + Lang.T(" وBuild-Tools مثبتة."), Lang.T("ينقص: ") + string.Join(Lang.T("، "), missing), Lang.T("اختيار وتنزيل"), 1);
            var setting = Flutter.Setting("android-sdk"); var linked = flutter != null && (Same(setting, sdk.Root) || setting == null && Same(Sdk.DefaultPath, sdk.Root)) && linkedJdk != null;
            Add(Lang.T("ربط Flutter"), linked, Lang.T("Flutter يستخدم هذا المجلد وJDK ") + linkedJdk?.Major + ".", flutter == null ? Lang.T("لم أجد Flutter على جهازك.") : Lang.T("اربط مجلد SDK وJDK بـ Flutter ثم شغّل الفحص."), Lang.T("ربط وفحص"), 5);
            var next = list.FirstOrDefault(s => !s.Done); if (next != null) next.Next = true;
            Steps = list; Ready = list.Count(s => s.Done); ReadyText = Ready == list.Count ? Lang.T("كل شيء جاهز") : Ready + Lang.T(" من ") + list.Count;
        }

        public async Task OpenSdk() { if (Directory.Exists(sdk.Root)) await OpenFolder(sdk.Root); else ShowToast(Lang.T("المجلد لم يُنشأ بعد. يُنشأ مع أول تثبيت.")); }

        public async Task ChangeSdk()
        {
            var p = await PickFolder(Lang.T("اختر مجلد Android SDK، أو مجلدًا لإنشائه فيه")); if (p == null) return;
            if (Unfinished > 0) { await Tell(Lang.T("توجد عمليات جارية"), Lang.T("انتظر انتهاءها أو ألغِها قبل تغيير المجلد.")); return; }
            if (!Sdk.LooksLikeSdk(p))
            {
                if (Directory.EnumerateFileSystemEntries(p).Any()) p = Path.Combine(p, "Sdk");
                var problem = Sdk.PathProblem(p);
                if (!await Sure(Lang.T("إنشاء SDK جديد؟"), Lang.T("هذا المجلد لا يحتوي Android SDK. سيُنشأ SDK جديد هنا:\n") + p + (problem == null ? "" : "\n\n" + problem), Lang.T("إنشاء هنا"))) return;
                try { Directory.CreateDirectory(p); } catch (Exception e) when (Expected(e)) { await Tell(Lang.T("تعذّر إنشاء المجلد"), e.Message); return; }
            }
            sdk = new Sdk(p); settings.SdkPath = sdk.Root; Save();
            await Refresh(); ShowToast(Lang.T("المجلد الحالي: ") + sdk.Root);
        }

        // ---- Essentials ----

        List<Essential> essentials = new(); int mode; string essentialsNote = "", essentialsSummary = ""; bool filling;
        public List<Essential> Essentials { get => essentials; private set => Set(ref essentials, value); }
        /// <summary>0: what Flutter recommends. 1: the latest stable version.</summary>
        public int Mode { get => mode; set { if (value < 0 || !Set(ref mode, value) || filling) return; foreach (var e in essentials) e.Chosen = mode == 1 ? e.Latest : e.Recommended; } }
        public bool HasRecommended => needs != null;
        public string EssentialsNote { get => essentialsNote; private set => Set(ref essentialsNote, value); }
        public string EssentialsSummary { get => essentialsSummary; private set => Set(ref essentialsSummary, value); }
        public bool CanInstallEssentials => essentials.Any(e => e.Checked);

        static string Short(string path) { return Regex.Replace(path.Substring(path.IndexOf(';') + 1), "^android-", ""); }

        void FillEssentials()
        {
            var old = essentials.ToDictionary(e => e.Key); var list = new List<Essential>(); var byPath = local.ToDictionary(p => p.Path);
            void Add(string key, string title, string description, string recommended, string tag)
            {
                var group = key.EndsWith(';');
                var packages = catalog.Packages.Where(p => p.Channel == 0 && !p.Obsolete && (group ? p.Path.StartsWith(key) : p.Path == key)).GroupBy(p => p.Path).Select(g => g.OrderByDescending(p => p.Revision).First())
                    .OrderByDescending(p => p.Path == "cmdline-tools;latest").ThenByDescending(p => p.Stable && Revision.Parse(Short(p.Path)) != null).ThenByDescending(p => group ? Revision.Parse(Short(p.Path)) : p.Revision).ToList();
                if (packages.Count == 0) return;
                var stable = packages.FirstOrDefault(p => p.Stable && !p.Path.Contains("-ext")) ?? packages[0]; var wanted = recommended == null ? null : packages.FirstOrDefault(p => p.Path == key + recommended);
                var e = new Essential { Key = key, Title = title, Description = description, Tag = tag };
                e.Versions = packages.Select(p => new VersionOption
                {
                    Package = p, Installed = byPath.GetValueOrDefault(p.Path), Label = key == "platforms;" ? "Android " + Short(p.Path) : p.Path.EndsWith(";latest") || !group ? p.Revision + "" : Short(p.Path), SizeText = Format.Size(p.Size),
                    Tag = p == wanted ? Lang.T("الموصى به لـ Flutter") : p == stable ? Lang.T("أحدث إصدار مستقر") : p.Stable ? "" : Lang.T("تجريبي")
                }).ToList();
                e.Latest = e.Versions.First(v => v.Package == stable); e.Recommended = e.Versions.FirstOrDefault(v => v.Package == wanted) ?? e.Latest;
                if (old.TryGetValue(key, out var before))
                {
                    e.Chosen = e.Versions.FirstOrDefault(v => v.Package.Path == before.Chosen.Package.Path) ?? e.Recommended; e.Expanded = before.Expanded;
                    if (e.CanInstall && before.CanInstall) e.Checked = before.Checked;
                }
                else e.Chosen = e.Recommended;
                e.Changed = EssentialsChanged; list.Add(e);
            }
            Add("cmdline-tools;", "Command-line Tools", Lang.T("أدوات sdkmanager وAndroid CLI"), "latest", "");
            Add("platform-tools", "Platform-Tools", Lang.T("adb للاتصال بالهاتف والمحاكي"), null, "");
            Add("platforms;", "SDK Platform", Lang.T("مكتبات نظام Android للبناء"), needs == null ? null : "android-" + needs.CompileSdk, "");
            Add("build-tools;", "Build-Tools", Lang.T("أدوات تجميع وتوقيع التطبيق"), null, "");
            Add("ndk;", "NDK", Lang.T("للإضافات التي فيها كود C++"), needs?.Ndk, needs?.Ndk != null ? "" : Lang.T("اختياري"));
            Add("cmake;", "CMake", Lang.T("مع NDK لبناء كود C++ فقط"), null, Lang.T("اختياري"));
            Essentials = list; Raise(nameof(HasRecommended));
            if (needs == null) { filling = true; Mode = 1; filling = false; }
            EssentialsNote = flutter == null ? Lang.T("لم أجد Flutter، فالمحدد هو أحدث إصدار مستقر.") : needs == null ? Lang.T("لم أستطع قراءة الإصدارات المطلوبة من Flutter ") + flutter.Version + "." : "Flutter " + flutter.Version + Lang.T(" يبني على Android ") + needs.CompileSdk + (needs.Ndk == null ? "" : Lang.T(" وNDK ") + needs.Ndk) + ".";
            EssentialsChanged();
        }

        void EssentialsChanged()
        {
            var picked = essentials.Where(e => e.Checked).ToList(); var complete = essentials.Where(e => e.Tag == "").All(e => !e.CanInstall);
            EssentialsSummary = picked.Count > 0 ? Lang.T("المحدد: ") + picked.Count + Lang.T("   •   حجم التنزيل ") + Format.Size(picked.Sum(e => e.Chosen.Package.Size)) : complete ? Lang.T("كل الحزم الأساسية المختارة مثبتة بأحدث إصدار.") : Lang.T("حدد حزمة أو أكثر.");
            Raise(nameof(CanInstallEssentials));
        }

        public Task InstallEssentials() { return Install(essentials.Where(i => i.Checked).Select(i => i.Chosen.Package).ToList()); }

        // ---- All packages ----

        List<PackageRow> packages = new(); string search = "", packagesEmpty = "", packagesSummary = ""; int category, state, searches; bool obsolete;
        public List<PackageRow> Packages { get => packages; private set => Set(ref packages, value); }
        public string Search { get => search; set { if (Set(ref search, value ?? "")) FilterLater(); } }
        public int CategoryFilter { get => category; set { if (value >= 0 && Set(ref category, value)) Filter(); } }
        public int StateFilter { get => state; set { if (value >= 0 && Set(ref state, value)) Filter(); } }
        public bool ShowObsolete { get => obsolete; set { if (Set(ref obsolete, value)) Filter(); } }
        public bool ShowPreviews { get => settings.Previews; set { if (settings.Previews == value) return; settings.Previews = value; Save(); Raise(nameof(ShowPreviews)); _ = Refresh(); } }
        public int Engine { get => settings.UseGoogleTools ? 1 : 0; set { if (value < 0 || value == Engine) return; settings.UseGoogleTools = value == 1; Save(); Raise(nameof(Engine)); _ = Refresh(); } }
        public string PackagesEmpty { get => packagesEmpty; private set { if (Set(ref packagesEmpty, value)) Raise(nameof(HasNoPackages)); } } public bool HasNoPackages => packagesEmpty.Length > 0;
        public string PackagesSummary { get => packagesSummary; private set => Set(ref packagesSummary, value); }
        public bool CanInstallPackages => all.Any(CanGet); public bool CanRemovePackages => all.Any(i => i.Selected && i.Item.Local != null);
        static bool CanGet(PackageRow i) { return i.Selected && i.Item.State != PackageState.Installed && i.Item.Remote != null; }

        async void FilterLater() { var mine = ++searches; await Task.Delay(160); if (mine == searches) Filter(); }

        void Filter()
        {
            if (catalog == null) return;
            var words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Packages = all.Where(r =>
            {
                var i = r.Item;
                return (category == 0 || (int)i.Category == category - 1) && (obsolete || !i.Obsolete || i.Local != null) && (state == 0 || state == 1 && i.Local != null || state == 2 && i.State == PackageState.Update || state == 3 && i.Local == null)
                    && words.All(x => i.Path.Contains(x, StringComparison.OrdinalIgnoreCase) || i.Name.Contains(x, StringComparison.OrdinalIgnoreCase));
            }).ToList();
            PackagesEmpty = packages.Count > 0 ? "" : state == 2 && words.Length == 0 ? Lang.T("لا توجد تحديثات. كل ما ثبّته بأحدث إصدار.") : Lang.T("لا توجد حزمة تطابق البحث.\nجرّب كلمة أقصر أو غيّر الحالة.");
            PackagesChanged();
        }

        void PackagesChanged()
        {
            var selected = all.Count(i => i.Selected); var get = all.Where(CanGet).ToList();
            PackagesSummary = selected == 0 ? Lang.T("المعروض: ") + packages.Count + Lang.T(" حزمة") : Lang.T("المحدد: ") + selected + (get.Count > 0 ? Lang.T("   •   حجم التنزيل ") + Format.Size(get.Sum(i => i.Item.Remote.Size)) : "");
            Raise(nameof(CanInstallPackages), nameof(CanRemovePackages));
        }

        public Task InstallPackages() { return Install(all.Where(CanGet).Select(i => i.Item.Remote).ToList()); }

        // ---- Install and remove ----

        bool InQueue(string key) { return Jobs.Any(q => q.Key == key && !q.Job.Finished); }

        async Task Install(List<RemotePackage> wanted)
        {
            if (catalog == null || wanted.Count == 0) return;
            var c = catalog; var target = sdk; var tools = settings.UseGoogleTools; var plan = target.Plan(wanted, c).Where(p => !InQueue(p.Path)).ToList();
            if (plan.Count == 0) { ShowToast(Lang.T("كل ما حددته مثبت بأحدث إصدار أو قيد التنزيل.")); return; }
            foreach (var id in target.MissingLicenses(plan, c))
            {
                var needed = plan.Where(p => p.LicenseId == id).ToList();
                if (c.Licenses.TryGetValue(id, out var text) && await AskLicense(id, text, needed)) { try { target.Accept(id, text); } catch (Exception e) when (Expected(e)) { await Tell(Lang.T("تعذّر حفظ الموافقة"), e.Message); return; } }
                else plan = plan.Except(needed).ToList();
            }
            FillLicenses(); FillSteps();
            if (plan.Count == 0) { ShowToast(Lang.T("لم توافق على الترخيص، فلم يُنزّل شيء.")); return; }
            Toast = "";
            try { Files.CheckSpace(target.Root, plan.Max(p => p.Size) + plan.Sum(p => p.Size) * 2); } catch (UserException e) { await Tell(Lang.T("المساحة لا تكفي"), e.Message); return; }
            foreach (var p in plan) Enqueue(p.Name + "  " + p.Revision, p.Path, (j, ct) => tools ? Task.Run(() => new GoogleTools(target.Root).Install(p, c, j, _ => { }, ct), ct) : target.Install(p, c, j, ct));
            foreach (var i in all) i.Selected = false;
            Page = 6;
        }

        Task<bool> AskLicense(string id, string text, List<RemotePackage> packages)
        {
            return Ask(new Dialog { Title = Lang.T("ترخيص ") + id, Long = text.Trim(), Accept = Lang.T("قرأته وأوافق"), Cancel = Lang.T("أرفض"),
                Text = Lang.T("مطلوب لتثبيت: ") + string.Join(Lang.T("، "), packages.Take(4).Select(p => p.Name)) + (packages.Count > 4 ? Lang.T(" و") + (packages.Count - 4) + Lang.T(" غيرها") : "") });
        }

        public async Task RemovePackages()
        {
            var list = all.Where(i => i.Selected && i.Item.Local != null && !InQueue(i.Path)).Select(i => i.Item).ToList(); if (list.Count == 0) return;
            if (!await Sure(list.Count == 1 ? Lang.T("حذف الحزمة؟") : Lang.T("حذف ") + list.Count + Lang.T(" حزم؟"), Lang.T("تُحذف من مجلد SDK نهائيًا:\n") + string.Join("\n", list.Select(i => "•  " + i.Name + "  " + i.Local.Revision)) + Lang.T("\n\nيمكنك تنزيلها مجددًا لاحقًا."), Lang.T("حذف"))) return;
            var target = sdk; var tools = settings.UseGoogleTools;
            foreach (var i in list) Enqueue(Lang.T("حذف ") + i.Name, i.Path, (j, ct) => Task.Run(() => { if (tools) new GoogleTools(target.Root).Uninstall(i.Path, j, _ => { }, ct); else { j.State = JobState.Installing; target.Uninstall(i.Local); } }, ct));
            foreach (var i in all) i.Selected = false;
            Page = 6;
        }

        // ---- Queue: one operation at a time ----

        bool working; string jobsSummary = "";
        public ObservableCollection<JobRow> Jobs { get; } = new();
        public int Unfinished => Jobs.Count(q => !q.Job.Finished); public bool HasUnfinished => Unfinished > 0; public bool HasFinished => Jobs.Any(q => q.Job.Finished); public bool HasNoJobs => Jobs.Count == 0;
        public string JobsSummary { get => jobsSummary; private set => Set(ref jobsSummary, value); }

        void Enqueue(string title, string key, Func<Job, CancellationToken, Task> work)
        {
            if (!working) foreach (var old in Jobs.Where(i => i.Job.State == JobState.Done).ToList()) Jobs.Remove(old);
            Jobs.Add(new JobRow(title, key, work, a => OnWindow(a))); JobsChanged();
            if (!working) Work();
        }

        public void Cancel(JobRow q)
        {
            if (q.Job.Finished) return;
            q.Cancel.Cancel(); if (q.Job.State == JobState.Waiting) q.Job.State = JobState.Canceled;
            JobsChanged();
        }
        public void CancelAll() { foreach (var q in Jobs.ToList()) Cancel(q); }
        public void Retry(JobRow q) { if (!q.CanRetry) return; Jobs.Remove(q); Enqueue(q.Title, q.Key, q.Work); }
        public void ClearJobs() { foreach (var q in Jobs.Where(i => i.Job.Finished).ToList()) Jobs.Remove(q); JobsChanged(); }
        /// <summary>True when the window may close.</summary>
        public Task<bool> MayClose() { return !HasUnfinished ? Task.FromResult(true) : Sure(Lang.T("توجد عمليات لم تنتهِ"), Lang.T("الإغلاق يلغيها. الملفات غير المكتملة تُكمل من حيث توقفت في المرة القادمة."), Lang.T("إغلاق وإلغاء العمليات")); }

        async void Work()
        {
            working = true;
            try
            {
                while (Jobs.FirstOrDefault(i => i.Job.State == JobState.Waiting) is { } q)
                {
                    q.Job.State = JobState.Downloading; JobsChanged();
                    try { await q.Work(q.Job, q.Cancel.Token); q.Job.State = JobState.Done; }
                    catch (OperationCanceledException) when (q.Cancel.IsCancellationRequested) { q.Job.State = JobState.Canceled; }
                    catch (Exception e) { q.Job.Fail(e is AggregateException && e.InnerException != null ? e.InnerException : e); }
                    JobsChanged(); await Refresh();
                }
            }
            finally { working = false; }
            if (Jobs.Count > 0 && Jobs.All(j => j.Job.State == JobState.Done)) ShowToast(Lang.T("اكتملت كل العمليات."));
        }

        void JobsChanged()
        {
            var open = Unfinished; var failed = Jobs.Count(q => q.Bad);
            JobsSummary = Jobs.Count == 0 ? "" : open > 0 ? Lang.T("المتبقي: ") + open + Lang.T(" من ") + Jobs.Count : failed > 0 ? Lang.T("انتهت، وفشل منها ") + failed : Lang.T("انتهت كل العمليات.");
            Raise(nameof(Unfinished), nameof(HasUnfinished), nameof(HasFinished), nameof(HasNoJobs));
        }

        // ---- JDK ----

        List<JdkCard> cards = new(); List<JdkRow> rows = new(); string jdkMessage = "", jdkRoot = "";
        public List<JdkCard> JdkReleases { get => cards; private set => Set(ref cards, value); }
        public List<JdkRow> Jdks { get => rows; private set { if (Set(ref rows, value)) Raise(nameof(HasNoJdks)); } } public bool HasNoJdks => rows.Count == 0;
        public string JdkMessage { get => jdkMessage; private set { if (Set(ref jdkMessage, value)) Raise(nameof(HasJdkMessage)); } } public bool HasJdkMessage => jdkMessage.Length > 0;
        public string JdkRoot { get => jdkRoot; private set => Set(ref jdkRoot, value); }

        async void LoadJdks()
        {
            LoadJdkPage(); if (releases != null) return;
            JdkMessage = Lang.T("جارٍ قراءة الإصدارات من موقع Adoptium..."); var manager = jdkManager;
            try { var list = await manager.Releases(CancellationToken.None); if (manager != jdkManager) return; releases = list; JdkMessage = ""; }
            catch (UserException e) { JdkMessage = e.Message + Lang.T(" اضغط زر التحديث لإعادة المحاولة."); }
            found = await Task.Run(() => manager.Detect(settings.ExtraJdks.Concat(new[] { Flutter.Setting("jdk-dir") })));
            LoadJdkPage(); FillSteps();
        }

        void LoadJdkPage()
        {
            var home = UserEnv.Get("JAVA_HOME"); var linked = Flutter.Setting("jdk-dir");
            JdkReleases = (releases ?? new()).Select(r =>
            {
                var busy = InQueue("jdk-" + r.Major); var have = JdkManager.Read(jdkManager.FolderFor(r.Major)); var current = have != null && jdkManager.IsCurrent(r);
                return new JdkCard
                {
                    Release = r, Tag = r.Major == JdkManager.Recommended ? Lang.T("الموصى به") : "", CanDownload = !busy && !current,
                    ButtonText = busy ? Lang.T("قيد التنزيل") : current ? Lang.T("مثبت بأحدث إصدار") : have != null ? Lang.T("تحديث") : Lang.T("تنزيل وتثبيت"),
                    Note = r.Major == 17 ? Lang.T("الحد الأدنى للمشاريع الحديثة. مناسب للمشاريع القديمة مع Gradle 7.3 فما فوق.") : r.Major == 21 ? Lang.T("الخيار الأنسب لمشاريع Flutter الحالية. يحتاج Gradle 8.5 أو أحدث في المشروع.") : Lang.T("الأحدث بدعم طويل. يحتاج Gradle 9.1 أو أحدث، فالمشاريع الأقدم لن تُبنى به.")
                };
            }).ToList();
            // Only Windows saves variables for the user. Elsewhere the profile of the shell has them.
            Jdks = found.Select(j => new JdkRow { Info = j, Home = Same(j.Path, home), Linked = Same(j.Path, linked), CanSetHome = Os.Windows && !Same(j.Path, home), CanLink = flutter != null && !Same(j.Path, linked) }).ToList();
            JdkRoot = Lang.T("تُنزّل إصدارات JDK في: \u200E") + Path.GetDirectoryName(jdkManager.FolderFor(JdkManager.Recommended));
        }

        public async Task DownloadJdk(JdkRelease r)
        {
            var other = found.FirstOrDefault(j => j.Major == r.Major && !Same(j.Path, jdkManager.FolderFor(r.Major)));
            if (other != null && !await Sure(Lang.T("لديك JDK ") + r.Major + Lang.T(" بالفعل"), Lang.T("الإصدار ") + other.Version + Lang.T(" موجود في:\n") + other.Path + Lang.T("\n\nيمكنك استخدامه مباشرة دون تنزيل نسخة أخرى."), Lang.T("تنزيل نسخة أخرى"))) return;
            var manager = jdkManager; Enqueue("Eclipse Temurin " + r.Major + "  " + r.Version, "jdk-" + r.Major, (j, ct) => manager.Install(r, j, ct));
            LoadJdkPage(); Page = 6;
        }

        public async Task AddJdk()
        {
            var p = await PickFolder(Lang.T("اختر مجلد JDK (الذي يحتوي مجلد bin)")); if (p == null) return;
            if (JdkManager.Read(p) == null) { await Tell(Lang.T("ليس مجلد JDK"), Named(Lang.T("لم أجد bin\\javac.exe في هذا المجلد:\n")) + p); return; }
            if (!settings.ExtraJdks.Contains(p)) { settings.ExtraJdks.Add(p); Save(); }
            await Refresh();
        }

        public async Task ChangeJdkRoot() { var p = await PickFolder(Lang.T("المجلد الذي تُنزّل فيه إصدارات JDK")); if (p == null) return; settings.JdkRoot = p; Save(); releases = null; jdkManager = NewManager(p); LoadJdks(); }

        public async Task SetJavaHome(JdkInfo j)
        {
            var old = UserEnv.Get("JAVA_HOME");
            if (!await Sure(Lang.T("ضبط JAVA_HOME؟"), Lang.T("القيمة الجديدة لحسابك فقط:\n") + j.Path + (string.IsNullOrEmpty(old) ? "" : Lang.T("\n\nالقيمة الحالية:\n") + old), Lang.T("ضبط"))) return;
            // Windows tells every open program about the change, and a frozen program can hold that up.
            try { await Task.Run(() => UserEnv.Set("JAVA_HOME", j.Path)); } catch (Exception e) when (Expected(e)) { await Tell(Lang.T("لم تكتمل العملية"), e.Message); return; }
            LoadJdkPage(); FillSteps(); ShowToast(Lang.T("ضُبط JAVA_HOME. أعد فتح المحرر والطرفيات لتقرأ القيمة الجديدة."));
        }

        public async Task LinkJdk(JdkInfo j) { if (await FlutterCall(f => f.LinkJdk(j.Path, CancellationToken.None))) { LoadJdkPage(); ShowToast(Lang.T("ارتبط Flutter بـ JDK ") + j.Major + Lang.T(". شغّل الفحص من صفحة Flutter للتأكد.")); } }

        // ---- Licenses ----

        List<LicenseRow> licenses = new(); LicenseRow license;
        public List<LicenseRow> Licenses { get => licenses; private set => Set(ref licenses, value); }
        public LicenseRow License { get => license; set { if (value == null && licenses.Count > 0) return; if (Set(ref license, value)) Raise(nameof(HasLicense), nameof(LicenseTitle), nameof(LicenseText), nameof(LicenseState), nameof(CanAccept), nameof(RejectText)); } }
        public bool HasLicense => license != null; public string LicenseTitle => license?.Id ?? ""; public string LicenseText => license?.Text.Trim() ?? "";
        public string LicenseState => license == null ? "" : license.Accepted ? Lang.T("وافقت عليه في هذا المجلد.") : Lang.T("لم توافق عليه. حزمه لن تُثبّت.");
        public bool CanAccept => license != null && !license.Accepted; public string RejectText => license?.Accepted == true ? Lang.T("سحب الموافقة") : Lang.T("أرفض");

        void FillLicenses()
        {
            if (catalog == null) return;
            var selected = license?.Id;
            Licenses = catalog.Licenses.Select(l => new LicenseRow { Id = l.Key, Text = l.Value, Accepted = sdk.IsAccepted(l.Key, l.Value) }).OrderByDescending(l => l.Id == "android-sdk-license").ThenByDescending(l => l.Id == "android-sdk-preview-license").ThenBy(l => l.Id, StringComparer.Ordinal).ToList();
            License = licenses.FirstOrDefault(r => r.Id == selected) ?? licenses.FirstOrDefault();
        }

        public async Task AcceptLicense() { if (license == null) return; try { sdk.Accept(license.Id, license.Text); } catch (Exception e) when (Expected(e)) { await Tell(Lang.T("لم تكتمل العملية"), e.Message); } FillLicenses(); FillSteps(); }
        public async Task RejectLicense()
        {
            if (license == null) return;
            var id = license.Id; try { sdk.Withdraw(id); } catch (Exception e) when (Expected(e)) { await Tell(Lang.T("لم تكتمل العملية"), e.Message); }
            FillLicenses(); FillSteps(); ShowToast(Lang.T("لم توافق على ") + id + Lang.T(". لن تُثبّت حزمه حتى توافق."));
        }

        // ---- Flutter ----

        bool calling, checking, showRaw, doctorDone; string doctorError, doctorState = "", doctorLog = ""; List<DoctorRow> doctor = new(); List<FlutterPlatform> platforms = new(); List<BrowserRow> browsers = new();
        public bool HasFlutter => flutter != null; public bool NoFlutter => flutter == null; public string FlutterTitle => flutter != null ? "Flutter " + flutter.Version : Lang.T("لم أجد Flutter"); public string FlutterPath => flutter?.Bat ?? "";
        public string FlutterMissing => Named(Lang.T("Flutter وJDK متطلبان منفصلان. ثبّت Flutter من docs.flutter.dev ثم اختر flutter.bat من مجلد bin."));
        public string ChangeFlutterText => Named(Lang.T("اختيار flutter.bat"));
        public bool SdkLinked => Same(Flutter.Setting("android-sdk"), sdk.Root); public bool CanLinkSdk => !SdkLinked && !calling; public string LinkSdkText => SdkLinked ? Lang.T("مرتبط") : Lang.T("ربط SDK");
        public string LinkedSdk { get { var linked = Flutter.Setting("android-sdk"); return SdkLinked ? Lang.T("مرتبط بالمجلد الحالي") : linked != null ? Lang.T("مرتبط بمجلد آخر: \u200E") + linked : Same(Sdk.DefaultPath, sdk.Root) ? Lang.T("يجده تلقائيًا في المسار الافتراضي") : Lang.T("غير مرتبط"); } }
        public string LinkedJdk { get { var path = Flutter.Setting("jdk-dir"); var info = JdkManager.Read(path); return info != null ? "JDK " + info.Version : path != null ? Lang.T("المجلد المرتبط غير موجود") : Lang.T("غير محدد. يستخدم Android Studio أو JAVA_HOME"); } }
        public List<FlutterPlatform> Platforms { get => platforms; private set => Set(ref platforms, value); } public bool CanToggle => !calling;
        public bool SavesVariables => Os.Windows; public bool OtherSystem => !Os.Windows;
        public List<BrowserRow> Browsers { get => browsers; private set { if (Set(ref browsers, value)) Raise(nameof(HasNoBrowsers), nameof(CanResetBrowser)); } } public bool HasNoBrowsers => browsers.Count == 0; public bool CanResetBrowser => !string.IsNullOrEmpty(SdkManager.Browsers.Active);
        public List<DoctorRow> Doctor { get => doctor; private set => Set(ref doctor, value); }
        public string DoctorState { get => doctorState.Length > 0 ? doctorState : Lang.T("يعرض ما ينقص كل منصة، والـ JDK الذي يستخدمه Flutter فعلًا."); private set => Set(ref doctorState, value); }
        public string DoctorLog { get => doctorLog; private set { if (Set(ref doctorLog, value)) Raise(nameof(HasDoctorLog)); } } public bool HasDoctorLog => doctorLog.Length > 0;
        public bool ShowRaw { get => showRaw; set => Set(ref showRaw, value); } public bool Checking { get => checking; private set { if (Set(ref checking, value)) Raise(nameof(CanRunDoctor)); } } public bool CanRunDoctor => !checking;

        async Task<bool> FlutterCall(Func<Flutter, Task> call)
        {
            if (calling) return false;
            if (flutter == null) { await Tell(Lang.T("لم أجد Flutter"), Named(Lang.T("ثبّت Flutter أو اختر flutter.bat من صفحة Flutter."))); return false; }
            calling = true; Raise(nameof(CanLinkSdk), nameof(CanToggle)); ShowToast(Lang.T("جارٍ ضبط Flutter...")); string error = null;
            try { await call(flutter); } catch (Exception e) when (Expected(e)) { error = e.Message; }
            calling = false; FlutterPage(); FillSteps();
            if (error != null) { Toast = ""; await Tell(Lang.T("لم يُضبط Flutter"), error); }
            return error == null;
        }

        void FlutterPage()
        {
            Raise(nameof(HasFlutter), nameof(NoFlutter), nameof(FlutterTitle), nameof(FlutterPath), nameof(SdkLinked), nameof(CanLinkSdk), nameof(LinkSdkText), nameof(LinkedSdk), nameof(LinkedJdk), nameof(CanToggle));
            Platforms = Flutter.Platforms();
            if (SavesVariables) Browsers = SdkManager.Browsers.Detect().Select(b => new BrowserRow { Name = b.Name, Path = b.Path, Active = b.Active }).ToList();
        }

        public async Task ChangeFlutter()
        {
            var p = await PickFile(Named(Lang.T("اختر flutter.bat من مجلد bin"))); if (p == null) return;
            if (Path.GetFileName(p) != Os.Script("flutter")) { await Tell(Lang.T("لم أجد Flutter"), p); return; }
            settings.FlutterPath = p; Save(); flutter = new Flutter(p); await Refresh(); FlutterPage();
        }

        public async Task LinkSdk() { if (await FlutterCall(f => f.LinkSdk(sdk.Root, CancellationToken.None))) ShowToast(Lang.T("ارتبط Flutter بمجلد SDK.")); }

        public async Task<bool> Toggle(FlutterPlatform p, bool on)
        {
            var ok = await FlutterCall(f => f.SetPlatform(p, on, CancellationToken.None));
            if (ok) ShowToast((on ? Lang.T("شُغّلت") : Lang.T("أُوقفت")) + Lang.T(" منصة ") + p.Title + Lang.T(". أعد فتح المحرر ليقرأ التغيير."));
            return ok;
        }

        public async Task PickBrowser() { var p = await PickFile(Lang.T("اختر متصفحًا مبنيًا على Chromium")); if (p != null) await UseBrowser(p); }
        public async Task UseBrowser(string program)
        {
            string error = null; try { await Task.Run(() => SdkManager.Browsers.Use(program)); } catch (Exception e) when (Expected(e)) { error = e.Message; }
            FlutterPage();
            if (error != null) await Tell(Lang.T("لم يتغير المتصفح"), error);
            else ShowToast(program == null ? Lang.T("عاد Flutter للبحث عن Chrome. أعد فتح المحرر والطرفيات.") : Lang.T("سيستخدم Flutter هذا المتصفح للويب. أعد فتح المحرر والطرفيات."));
        }

        public async Task RunDoctor()
        {
            if (flutter == null || checking) return;
            Checking = true; doctorDone = false; DoctorState = Lang.T("جارٍ الفحص. قد يستغرق دقيقة في أول مرة."); DoctorLog = ""; Doctor = new(); doctorError = null; var lines = new List<string>();
            void Lines() { string[] now; lock (lines) now = lines.ToArray(); DoctorLog = string.Join("\n", now); Doctor = Flutter.ParseDoctor(now).Select(s => new DoctorRow(s)).ToList(); }
            try { await flutter.Run("doctor -v", l => { lock (lines) lines.Add(l); OnWindow(Lines); }, CancellationToken.None); } catch (Exception e) when (Expected(e)) { doctorError = e.Message; }
            Lines(); DoctorState = DoctorResult(); doctorDone = true; Checking = false;
        }

        string DoctorResult()
        {
            var bad = doctor.Count(s => !s.Ok);
            return doctorError ?? (doctor.Count == 0 ? Lang.T("لم أتعرف على مخرجات Flutter. راجع المخرجات الكاملة.") : bad == 0 ? Lang.T("كل الفحوص ناجحة.") : Lang.T("توجد ملاحظات في ") + bad + Lang.T(" من ") + doctor.Count + Lang.T(" أقسام."));
        }

        /// <summary>The button of a result. The page of the browser is shown by the window.</summary>
        public async Task FixDoctor(DoctorRow row)
        {
            if (row.Fix == "android") Page = 0;
            else if (row.Fix == "visualstudio" && await Toggle(Flutter.Platforms().Single(p => p.Id == "windows"), false)) await RunDoctor();
        }
    }
}
