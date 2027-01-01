using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FlutterEnvironment;
using ProjectDoctor;
using SdkManager;
using Toolkit;

namespace ProjectDoctorApp
{
    /// <summary>One result as a card.</summary>
    public class ItemView
    {
        public Item Item; readonly MainModel model;
        public ItemView(Item item, MainModel model) { Item = item; this.model = model; }
        public string Title => Item.Title;
        public string Current => Item.Current;
        public string Required => Item.Required;
        public bool HasRequired => Item.Required.Length > 0;
        public string Reasons => Marked(string.Join("\n", Item.Reasons));
        public bool HasReasons => Item.Reasons.Count > 0;
        public bool Problem => Item.Status != Status.Compatible;
        public string Fixes => Marked(string.Join("\n", Item.Fixes));
        /// <summary>In Arabic, a full stop after a version or English word belongs to the sentence and not to the word.</summary>
        internal static string Marked(string s) { return Lang.Arabic ? System.Text.RegularExpressions.Regex.Replace(s, @"(?<=[A-Za-z0-9)])(?=[.:]?(\n|$)|[.:] )", "\u200F") : s; }
        public bool HasFixes => Problem && Item.Fixes.Count > 0;
        public string Commands => string.Join("\n", Item.Commands.Distinct());
        public bool HasCommands => Problem && Item.Commands.Count > 0;
        public string Alternatives => string.Join("\n", Item.Alternatives);
        public bool HasAlternatives => Problem && Item.Alternatives.Count > 0;
        public string Place => Item.Place;
        public bool HasPlace => Problem && Item.Place.Length > 0;
        public string Source => Item.Source;
        public bool HasSource => Problem && Item.Source.Length > 0;
        public string StatusText => MainModel.Name(Item.Status);
        public bool Ok => Item.Status == Status.Compatible;
        public bool Warn => Item.Status is Status.Warning or Status.Missing;
        public bool Bad => Item.Status == Status.Incompatible;

        /// <summary>The button that solves this item in the window, or null.</summary>
        public string Action => !Problem ? null : Item.Id switch
        {
            "jdk" or "toolchain" or "java-target" => Item.Alternatives.Count == 0 && model.JdkToInstall(Item) > 0 ? string.Format(Lang.T("تنزيل JDK {0}"), model.JdkToInstall(Item)) : Lang.T("تبديل JDK"),
            "flutter" or "profile" => Lang.T("تبديل Flutter"),
            "android-sdk" => Lang.T("اختيار Android SDK"),
            "licenses" => Lang.T("قراءة الترخيص"),
            "compile-sdk" or "ndk" or "build-tools" or "cmdline-tools" when model.PackageToInstall(Item) != null => Lang.T("تثبيت الحزمة"),
            _ => null
        };
        public bool HasAction => Action != null;
        public Task Act() { return model.Act(Item); }
        public Task CopyCommands() { return model.Copy(Commands); }
    }

    public class Choice { public string Text { get; set; } public string Path { get; set; } public override string ToString() { return Text; } }
    /// <summary>Everything the window does, without the window. The tests replace the parts that look at this computer.</summary>
    public class MainModel : Asking
    {
        class Saved { public List<string> Recent { get; set; } = new(); public string Theme { get; set; } = ""; }

        readonly string folder; readonly Profiles profiles; readonly ProjectFixer fixer;
        public Func<ProjectInfo, Machine> Detect = p => Machine.Detect(p);
        public Func<bool, CancellationToken, Task<List<FlutterRelease>>> Releases = Machine.LoadReleases;
        public Func<Repository> Repository = () => new Repository(System.IO.Path.Combine(Settings.Folder, "cache"));
        public Func<string, Task> Copy = _ => Task.CompletedTask;
        public Func<string, Task<string>> PickFolder = _ => Task.FromResult<string>(null);
        public EnvironmentFix Environments = new(); public VersionManager Versions; public Func<int, CancellationToken, Task<JdkInfo>> GetJdk;
        /// <summary>Opens a terminal in the project with these variables.</summary>
        public Action<string, Dictionary<string, string>> StartTerminal = Terminal;
        /// <summary>Runs on the thread of the window.</summary>
        public Action<Action> OnWindow = a => a();

        Saved saved = new(); Report report; Machine machine; Profile profile = new();
        string project = "", busyText = "", message = ""; bool busy, onlyProblems, askedFlutter; int page; CancellationTokenSource stop;

        public MainModel(string folder = null)
        {
            this.folder = folder ?? Profiles.DefaultFolder; profiles = new Profiles(this.folder); fixer = new ProjectFixer(System.IO.Path.Combine(this.folder, "backups")); Versions = new VersionManager(profiles: profiles); GetJdk = DownloadJdk;
            try { if (File.Exists(FilePath)) saved = JsonSerializer.Deserialize<Saved>(File.ReadAllText(FilePath)) ?? new(); }
            catch (Exception e) when (e is IOException || e is JsonException || e is UnauthorizedAccessException) { }
            Recent = new(saved.Recent.Where(Directory.Exists));
        }

        string FilePath => System.IO.Path.Combine(folder, "doctor.json");
        void Save()
        {
            saved.Recent = Recent.ToList();
            try { Directory.CreateDirectory(folder); File.WriteAllText(FilePath, JsonSerializer.Serialize(saved), new UTF8Encoding(false)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Message = e.Message; }
        }

        // ---- State ----

        public ObservableCollection<string> Recent { get; }
        public ObservableCollection<ItemView> Items { get; } = new();
        public string Project { get => project; private set { if (Set(ref project, value)) Raise(nameof(HasProject), nameof(NoProject), nameof(ProjectName)); } }
        public string ProjectName => report?.Project.Name is { Length: > 0 } n ? n : System.IO.Path.GetFileName(project);
        public bool HasProject => project.Length > 0;
        public bool NoProject => !HasProject;
        public bool HasRecent => Recent.Count > 0;
        public bool Busy { get => busy; private set { if (Set(ref busy, value)) Raise(nameof(Idle), nameof(CanFix), nameof(CanUndo)); } }
        public bool Idle => !busy;
        public string BusyText { get => busyText; private set => Set(ref busyText, value); }
        public string Message { get => message; private set { if (Set(ref message, value)) Raise(nameof(HasMessage)); } }
        public bool HasMessage => message.Length > 0;
        public bool OnlyProblems { get => onlyProblems; set { if (Set(ref onlyProblems, value)) Fill(); } }
        public int Page { get => page; set { if (Set(ref page, value)) Raise(nameof(OnCheck), nameof(OnTools), nameof(OnBuild)); } }
        public bool OnCheck => page == 0; public bool OnTools => page == 1; public bool OnBuild => page == 2;
        public string Theme { get => saved.Theme; set { saved.Theme = value; Raise(); Save(); } }

        public static string Name(Status s) { return s switch { Status.Compatible => Lang.T("متوافق"), Status.Warning => Lang.T("يحتاج انتباهًا"), Status.Incompatible => Lang.T("غير متوافق"), Status.Missing => Lang.T("غير مثبت"), _ => Lang.T("تعذّر التحقق") }; }
        public bool HasReport => report != null;
        public string Summary => report == null ? "" : report.Worst switch
        {
            Status.Compatible => Lang.T("الإصدارات تناسب هذا الجهاز"), Status.Warning => Lang.T("يمكن البناء على الأغلب، مع نقاط تحتاج انتباهًا"), Status.Unknown => Lang.T("بعض القيم تعذّر التحقق منها"),
            Status.Missing => Lang.T("ينقص هذا الجهاز شيء يحتاجه المشروع"), _ => Lang.T("توجد إصدارات لا تعمل معًا")
        };
        public string Counts => report == null ? "" : string.Join("   •   ", report.Items.GroupBy(i => i.Status).OrderByDescending(g => g.Key).Select(g => Name(g.Key) + ": " + g.Count()));
        public bool SummaryOk => report?.Worst == Status.Compatible; public bool SummaryWarn => report?.Worst is Status.Warning or Status.Missing; public bool SummaryBad => report?.Worst == Status.Incompatible;
        public bool CanFix => Idle && report != null && report.Items.Any(i => i.Status is Status.Warning or Status.Incompatible || i.Status == Status.Missing && i.Id is "flutter" or "jdk");
        public bool CanUndo => Idle && HasProject && fixer.Backups(project).Count > 0;

        // ---- One operation at a time ----

        async Task Work(string text, Func<CancellationToken, Task> run)
        {
            if (busy) return;
            stop = new CancellationTokenSource(); BusyText = text; Message = ""; Busy = true;
            try { await run(stop.Token); }
            catch (OperationCanceledException) { Message = Lang.T("أُلغيت العملية."); }
            catch (Exception e) when (e is UserException || e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is System.Net.Http.HttpRequestException) { Message = e.Message; }
            finally { Busy = false; }
        }
        public void Stop() { stop?.Cancel(); }

        // ---- Check ----

        public async Task Choose() { var f = await PickFolder(project); if (f != null) await Open(f); }

        public Task Open(string path)
        {
            return Work(Lang.T("يُفحص المشروع…"), async ct =>
            {
                var info = await Task.Run(() => ProjectInfo.Load(path), ct);
                if (!string.Equals(info.Root, project, Os.PathCase)) { report = null; askedFlutter = false; Items.Clear(); ClearBuild(); Page = 0; }
                Project = info.Root;
                var old = Recent.FirstOrDefault(r => string.Equals(r, info.Root, Os.PathCase)); if (old != null) Recent.Remove(old);
                Recent.Insert(0, info.Root); while (Recent.Count > 8) Recent.RemoveAt(8);
                Raise(nameof(HasRecent)); Save();
                await Check(info, ct);
            });
        }
        public Task Recheck() { return HasProject ? Open(project) : Task.CompletedTask; }

        async Task Check(ProjectInfo info, CancellationToken ct)
        {
            profile = profiles.Get(info.Root);
            var releases = Releases(false, ct);
            var m = await Task.Run(() => { var x = Detect(info); Profiles.Apply(profile, x); return x; }, ct);
            m.Releases = await releases;
            Show(await Task.Run(() => Doctor.Check(info, m), ct));
        }

        void Show(Report r)
        {
            report = r; machine = r.Machine; Fill(); FillTools();
            Raise(nameof(HasReport), nameof(ProjectName), nameof(Summary), nameof(Counts), nameof(SummaryOk), nameof(SummaryWarn), nameof(SummaryBad), nameof(CanFix), nameof(CanUndo), nameof(AskedFlutter));
        }

        void Fill()
        {
            Items.Clear();
            if (report == null) return;
            // Problems first, otherwise in the order of the check.
            foreach (var i in report.Items.Where(i => !onlyProblems || i.Status != Status.Compatible).OrderByDescending(i => i.Status)) Items.Add(new ItemView(i, this));
        }

        public bool AskedFlutter => askedFlutter;
        /// <summary>flutter doctor -v and flutter analyze --suggestions.</summary>
        public Task AskFlutter()
        {
            return Work(Lang.T("يعمل flutter doctor…"), async ct =>
            {
                var r = report; if (r == null) return;
                r.Items.RemoveAll(i => i.Id.StartsWith("flutter-doctor") || i.Id == "flutter-suggestions");
                await Task.Run(() => FlutterChecks.Run(r, ct), ct); askedFlutter = true; Show(r);
            });
        }

        // ---- Fix and undo ----

        /// <summary>The person chooses whether the tools or the files of the project change.</summary>
        public async Task Fix()
        {
            if (report == null || busy) return;
            EnvironmentPlan tools = null; FixPlan files = null; var r = report;
            await Work(Lang.T("أبحث عن أدوات تناسب المشروع…"), async ct => { files = await Task.Run(() => ProjectFixer.Plan(r), ct); tools = new EnvironmentPlan(); tools = await Task.Run(() => Environments.Plan(r, ct), ct); });
            if (files == null || stop.IsCancellationRequested) return;
            if (tools.Empty) { await FixFiles(files); return; }
            var names = r.Items.GroupBy(i => i.Id).ToDictionary(g => g.Key, g => g.First().Title);
            var text = Lang.T("في البيئة: أدوات أخرى لهذا المشروع وحده. لا تتغير ملفاته ولا المشاريع الأخرى.") + "\n" + List(tools.Steps()) + (tools.Rest().Length > 0 ? "\n" + tools.Rest() : "");
            if (files.Files.Count > 0) text += "\n\n" + Lang.T("في المشروع: إصدارات جديدة في ملفاته، مع نسخة احتياطية.") + "\n" + List(files.Edits.Select(e => names.GetValueOrDefault(e.Item, e.Item) + "  \u200E" + e.From + " → " + e.To + "\u200E"));
            var choice = files.Files.Count > 0; var inFiles = choice && tools.Left.Count > 0; // the way that solves more is the main button
            var d = new Dialog { Title = files.Files.Count > 0 ? Lang.T("أين تريد الإصلاح؟") : Lang.T("استخدام أدوات أخرى لهذا المشروع؟"), Text = text, Accept = inFiles ? Lang.T("في المشروع") : Lang.T("في البيئة"), Other = !choice ? null : inFiles ? Lang.T("في البيئة") : Lang.T("في المشروع"), Cancel = Lang.T("إلغاء") };
            if (!await Ask(d)) return;
            if (d.TookOther != inFiles) { await FixFiles(files); return; }
            var done = false;
            await Work(Lang.T("تُجهَّز أدوات المشروع…"), async ct =>
            {
                await Task.Run(() => Environments.Apply(project, tools, Versions, profiles, GetJdk, l => { if (l.Trim().Length > 0) OnWindow(() => BusyText = l.Trim()); }, ct), ct);
                await Check(await Task.Run(() => ProjectInfo.Load(project)), ct); done = true;
            });
            if (done && await Ask(new Dialog { Title = Lang.T("أدوات هذا المشروع جاهزة"), Text = List(tools.Steps()) + "\n\n" + Lang.T("تعمل بها تجربة البناء هنا، والطرفية التي تفتحها من صفحة أدوات المشروع. لا يعرف Android Studio والمحررات الأخرى هذا الاختيار عندما تبدأ البناء من داخلها."), Accept = HasTerminal ? Lang.T("فتح طرفية المشروع") : null, Cancel = Lang.T("إغلاق") })) OpenTerminal();
        }

        static string List(IEnumerable<string> lines) { return string.Join("\n", lines.Select(l => "• " + l)); }

        async Task<JdkInfo> DownloadJdk(int major, CancellationToken ct)
        {
            var s = Settings.Load(); var m = new JdkManager(s.JdkRoot.Length > 0 ? s.JdkRoot : System.IO.Path.Combine(Settings.Folder, "jdk"));
            var x = (await m.Releases(ct)).FirstOrDefault(x => x.Major == major) ?? throw new UserException(Lang.T("لم يُرجع موقع Adoptium أي إصدار لهذا النظام."));
            return await m.Install(x, Progress(x.Title), ct);
        }

        public bool HasTerminal => Os.Windows;
        public void OpenTerminal() { try { StartTerminal(project, profiles.Variables(profile)); } catch (Exception e) when (e is UserException || e is IOException || e is Win32Exception || e is UnauthorizedAccessException) { Message = e.Message; } }
        static void Terminal(string folder, Dictionary<string, string> variables)
        {
            var info = new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoLogo -NoExit") { WorkingDirectory = folder, UseShellExecute = false };
            foreach (var v in variables) info.Environment[v.Key] = v.Value; System.Diagnostics.Process.Start(info)?.Dispose();
        }

        async Task FixFiles(FixPlan plan)
        {
            var lines = plan.Files.SelectMany(f => f.Diff().Select(l => new DiffLine { Text = l }).Prepend(new DiffLine { Text = f.Name })).ToList();
            var notes = string.Join("\n", plan.Notes.Distinct().Select(n => "• " + n));
            var yes = await Ask(new Dialog
            {
                Title = lines.Count > 0 ? Lang.T("تطبيق هذه التغييرات؟") : Lang.T("لا يوجد تغيير يمكن تطبيقه على الملفات."), Lines = lines,
                Text = (lines.Count > 0 ? Lang.T("تُحفظ نسخة من الملفات قبل الكتابة، ويمكنك التراجع.") : "") + (notes.Length > 0 ? (lines.Count > 0 ? "\n\n" : "") + Lang.T("ما يبقى عليك:") + "\n" + notes : ""),
                Accept = lines.Count > 0 ? Lang.T("تطبيق") : null, Cancel = lines.Count > 0 ? Lang.T("إلغاء") : Lang.T("إغلاق")
            });
            if (!yes) return;
            await Work(Lang.T("تُكتب الملفات…"), async ct => { await Task.Run(() => fixer.Apply(plan)); await Check(await Task.Run(() => ProjectInfo.Load(project)), ct); });
        }

        public async Task Undo()
        {
            var last = fixer.Backups(project).FirstOrDefault(); if (last == null || busy) return;
            if (!await Ask(new Dialog { Title = Lang.T("التراجع عن آخر إصلاح؟"), Text = last.Time.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + "\n" + string.Join("\n", last.Files.Select(f => f.Name)), Accept = Lang.T("تراجع"), Cancel = Lang.T("إلغاء") })) return;
            await Work(Lang.T("تُكتب الملفات…"), async ct => { await Task.Run(() => fixer.Undo(project)); await Check(await Task.Run(() => ProjectInfo.Load(project)), ct); });
        }

        // ---- Buttons of the cards ----

        internal int JdkToInstall(Item i) { foreach (var c in i.Commands) if (c.StartsWith("androidsdk jdk ") && int.TryParse(c.Substring(15), out var v)) return v; return 0; }
        internal string PackageToInstall(Item i) { var c = i.Commands.FirstOrDefault(x => x.StartsWith("androidsdk install \"")); return c == null || report?.AndroidSdk == null ? null : c.Substring(20).TrimEnd('"'); }

        internal async Task Act(Item i)
        {
            if (i.Id == "licenses") await License("android-sdk-license");
            else if (PackageToInstall(i) is { } package) await Install(package);
            else if (i.Alternatives.Count == 0 && JdkToInstall(i) is > 0 and var major) await InstallJdk(major);
            else Page = 1;
        }

        async Task<bool> Accept(Sdk sdk, SdkManager.Catalog catalog, string id)
        {
            if (!catalog.Licenses.TryGetValue(id, out var text)) throw new UserException(Lang.T("اسم ترخيص غير صالح."));
            if (sdk.IsAccepted(id, text)) return true;
            if (!await Ask(new Dialog { Title = id, Text = Lang.T("اقرأ الترخيص. لن تُثبّت الحزمة إلا إذا قبلته."), Long = text, Accept = Lang.T("أقبل الترخيص"), Cancel = Lang.T("لا أقبل") })) return false;
            sdk.Accept(id, text);
            return true;
        }

        Task License(string id) { return Work(Lang.T("يُقرأ المستودع الرسمي…"), async ct => { var sdk = new Sdk(report.AndroidSdk); if (await Accept(sdk, await Repository().Load(ct), id)) await Check(report.Project, ct); }); }

        Task Install(string package)
        {
            return Work(Lang.T("يُقرأ المستودع الرسمي…"), async ct =>
            {
                var sdk = new Sdk(report.AndroidSdk); var catalog = await Repository().Load(ct);
                var plan = await Task.Run(() => sdk.Plan(new[] { catalog.Find(package, false) ?? catalog.Find(package, true) ?? throw new UserException(Lang.T("هذه الحزمة غير موجودة في المستودع الرسمي: ") + package) }, catalog), ct);
                if (plan.Count > 0 && !await Ask(new Dialog { Title = Lang.T("تنزيل هذه الحزم؟"), Text = string.Join("\n", plan.Select(p => p.Path + "   " + Format.Size(p.Size))) + "\n\n" + sdk.Root, Accept = Lang.T("تنزيل"), Cancel = Lang.T("إلغاء") })) return;
                foreach (var id in sdk.MissingLicenses(plan, catalog)) if (!await Accept(sdk, catalog, id)) return;
                foreach (var p in plan) await sdk.Install(p, catalog, Progress(p.Path), ct);
                await Check(report.Project, ct);
            });
        }

        Task InstallJdk(int major)
        {
            return Work(Lang.T("يُقرأ موقع Adoptium…"), async ct =>
            {
                var s = Settings.Load(); var m = new JdkManager(s.JdkRoot.Length > 0 ? s.JdkRoot : System.IO.Path.Combine(Settings.Folder, "jdk"));
                var r = (await m.Releases(ct)).FirstOrDefault(x => x.Major == major) ?? throw new UserException(Lang.T("لم يُرجع موقع Adoptium أي إصدار لهذا النظام."));
                if (!await Ask(new Dialog { Title = Lang.T("تنزيل هذه الحزم؟"), Text = r.Title + "   " + r.Detail + "\n" + r.Url, Accept = Lang.T("تنزيل"), Cancel = Lang.T("إلغاء") })) return;
                await m.Install(r, Progress(r.Title), ct);
                await Check(report.Project, ct);
            });
        }

        Job Progress(string title) { var job = new Job(title); job.PropertyChanged += (s, e) => OnWindow(() => BusyText = title + "   " + job.StateText + "   " + job.Detail); return job; }

        // ---- Tools of this project ----

        public ObservableCollection<Choice> Flutters { get; } = new(); public ObservableCollection<Choice> Jdks { get; } = new(); public ObservableCollection<Choice> Sdks { get; } = new();
        Choice flutter, jdk, sdk;
        public Choice SelectedFlutter { get => flutter; set => Set(ref flutter, value); }
        public Choice SelectedJdk { get => jdk; set => Set(ref jdk, value); }
        public Choice SelectedSdk { get => sdk; set => Set(ref sdk, value); }
        public bool HasProfile => !profile.Empty;

        void FillTools()
        {
            static Choice Fill(ObservableCollection<Choice> list, IEnumerable<Choice> values, string chosen)
            {
                list.Clear(); list.Add(new Choice { Path = "", Text = Lang.T("المعتاد على هذا الجهاز") });
                foreach (var v in values) list.Add(v);
                if (chosen.Length > 0 && !list.Any(c => string.Equals(c.Path, chosen, Os.PathCase))) list.Add(new Choice { Path = chosen, Text = chosen });
                return list.First(c => string.Equals(c.Path, chosen, Os.PathCase));
            }
            SelectedFlutter = Fill(Flutters, machine.Flutters.Select(f => new Choice { Path = f.Root, Text = "\u200EFlutter " + f.Version + "   " + f.Root }), profile.Flutter);
            // The good ones are marked, but every one can be chosen.
            SelectedJdk = Fill(Jdks, machine.Jdks.Select(j => new Choice { Path = j.Path, Text = (report.JavaRange?.Contains(j.Major) == true ? "\u200E✓ " : "\u200E") + "JDK " + j.Version + "   " + j.Path }), profile.Jdk);
            SelectedSdk = Fill(Sdks, Sdk.Detect(machine.AndroidSdk).Select(p => new Choice { Path = p, Text = p }), profile.AndroidSdk);
            Raise(nameof(HasProfile));
        }

        public async Task Browse(string what)
        {
            var f = await PickFolder(""); if (f == null) return;
            var c = new Choice { Path = f, Text = f };
            if (what == "flutter") { Flutters.Add(c); SelectedFlutter = c; } else if (what == "jdk") { Jdks.Add(c); SelectedJdk = c; } else { Sdks.Add(c); SelectedSdk = c; }
        }

        public Task SaveTools()
        {
            return Work(Lang.T("يُفحص المشروع…"), async ct =>
            {
                var p = new Profile { Project = project, Flutter = flutter?.Path ?? "", Jdk = jdk?.Path ?? "", AndroidSdk = sdk?.Path ?? "" };
                await Task.Run(() => profiles.Save(p)); await Check(report.Project, ct); Page = 0;
            });
        }
        public Task ClearTools() { SelectedFlutter = Flutters.FirstOrDefault(); SelectedJdk = Jdks.FirstOrDefault(); SelectedSdk = Sdks.FirstOrDefault(); return SaveTools(); }

        // ---- Real build ----

        string log = "", result = ""; bool built, building;
        public string Log { get => log; private set => Set(ref log, value); }
        public string BuildResult { get => result; private set { if (Set(ref result, value)) Raise(nameof(HasBuildResult)); } }
        public bool HasBuildResult => result.Length > 0;
        public bool BuildOk { get => built; private set { if (Set(ref built, value)) Raise(nameof(BuildBad)); } }
        public bool BuildBad => !built;
        public bool Building { get => building; private set => Set(ref building, value); }
        void ClearBuild() { Log = ""; BuildResult = ""; BuildOk = false; }

        public async Task Build()
        {
            if (busy || report == null) return;
            if (report.Flutter == null) { Message = Lang.T("لم أجد Flutter على هذا الجهاز."); return; }
            var command = "build apk --debug" + (report.Project.Flavor.Length > 0 ? " --flavor " + report.Project.Flavor : "");
            if (!await Ask(new Dialog { Title = Lang.T("بدء بناء حقيقي؟"), Text = "flutter " + command + "\n\n" + Lang.T("قد يستغرق عدة دقائق، وقد ينزّل Gradle مكتبات وحزمًا ناقصة. يكتب في مجلد build وملفات Flutter المؤقتة داخل المشروع."), Accept = Lang.T("ابدأ البناء"), Cancel = Lang.T("إلغاء") })) return;
            ClearBuild(); Building = true;
            var text = new StringBuilder("> flutter " + command + "\n"); var gate = new object();
            void Show() { string s; lock (gate) { if (text.Length > 400000) text.Remove(0, text.Length - 300000); s = text.ToString(); } Log = s; }
            using var timer = new Timer(_ => OnWindow(Show), null, 200, 200);
            await Work(Lang.T("يعمل البناء…"), async ct =>
            {
                var code = await Task.Run(() => Proc.Run(report.Flutter.Program, "--no-version-check " + command, project, l => { lock (gate) text.Append(l).Append('\n'); }, ct, null, profiles.Variables(profile)), ct);
                BuildOk = code == 0;
                BuildResult = code == 0 ? Lang.T("نجح البناء الحقيقي") : string.Format(Lang.T("فشل البناء الحقيقي (الرمز {0}). السبب في السجل."), code);
            });
            await timer.DisposeAsync(); Show(); Building = false;
        }

        public Task CopyLog() { return Copy(Log); }
    }
}
