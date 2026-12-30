using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

[assembly: AssemblyTitle("Android SDK Manager for Flutter")]
[assembly: AssemblyProduct("Android SDK Manager for Flutter")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace SdkManager
{
    public class Step { public string Title { get; set; } public string Detail { get; set; } public string Action { get; set; } public int Number { get; set; } public bool Done { get; set; } public bool Next { get; set; } public int Page; }

    public class VersionOption
    {
        public RemotePackage Package;
        public LocalPackage Installed;
        public string Label { get; set; }
        public string Tag { get; set; }
        public string SizeText { get; set; }
        public bool Local { get { return Installed != null; } }
        public PackageState State { get { return Installed == null ? PackageState.Available : Package.Revision.CompareTo(Installed.Revision) > 0 ? PackageState.Update : PackageState.Installed; } }
        public string StateText { get { return State == PackageState.Installed ? Lang.T("مثبت") : State == PackageState.Update ? Lang.T("يتوفر تحديث") : Lang.T("غير مثبت"); } }
    }

    /// <summary>One card of the ANDROID FLUTTER page.</summary>
    public class Essential : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        VersionOption chosen; bool isChecked, expanded;
        public string Key;
        public string Title { get; set; }
        public string Description { get; set; }
        public string Glyph { get; set; }
        public string Tag { get; set; }
        public List<VersionOption> Versions { get; set; }
        public VersionOption Recommended, Latest;

        public VersionOption Chosen
        {
            get { return chosen; }
            set { if (value == null || value == chosen) return; chosen = value; if (!CanInstall) isChecked = false; else if (Tag == "") isChecked = true; Raise(""); }
        }
        public bool CanInstall { get { return chosen.State != PackageState.Installed; } }
        public bool Checked { get { return isChecked && CanInstall; } set { isChecked = value; Raise("Checked"); } }
        public bool Expanded { get { return expanded; } set { expanded = value; Raise("Expanded"); } }
        public PackageState State { get { return chosen.State; } }
        public string StateText { get { return chosen.StateText; } }
        public string VersionText { get { return chosen.Label; } }
        public string VersionNote { get { return chosen.Tag.Length > 0 ? chosen.Tag : chosen.SizeText; } }
        void Raise(string name) { var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs(name)); }
    }

    public class JdkCard { public JdkRelease Release { get; set; } public string Tag { get; set; } public string Note { get; set; } public string ButtonText { get; set; } public bool CanDownload { get; set; } }
    public class JdkRow { public JdkInfo Info { get; set; } public string HomeTag { get; set; } public string FlutterTag { get; set; } public bool CanSetHome { get; set; } public bool CanLink { get; set; } }
    public class LicenseRow { public string Id { get; set; } public bool Accepted { get; set; } public string Text; }

    /// <summary>A job of the queue with the work that it does.</summary>
    class QueuedJob { public Job Job; public string Key; public Func<Job, CancellationToken, Task> Work; public CancellationTokenSource Cancel; public Action Done; }

    public class App
    {
        Window w;
        Settings settings;
        Sdk sdk;
        Repository repository;
        Catalog catalog;
        JdkManager jdkManager;
        Flutter flutter;
        List<LocalPackage> local = new List<LocalPackage>();
        List<PackageItem> items = new List<PackageItem>();
        List<Essential> essentials = new List<Essential>();
        List<JdkInfo> jdks = new List<JdkInfo>();
        List<JdkRelease> releases;
        FlutterNeeds needs;
        readonly ObservableCollection<Job> jobs = new ObservableCollection<Job>();
        readonly List<QueuedJob> queue = new List<QueuedJob>();
        readonly DispatcherTimer searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) }, toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        bool working, loading, filling;
        string flutterError;
        Action bannerAction;

        static readonly string[] Pages = { "PageHome", "PageEssentials", "PagePackages", "PageJdk", "PageLicenses", "PageFlutter", "PageDownloads" };
        static readonly string[] Titles = { Lang.T("البداية"), "ANDROID FLUTTER", Lang.T("كل الحزم"), "JDK", Lang.T("التراخيص"), Lang.T("Flutter والمنصات"), Lang.T("التنزيلات") };
        static readonly string[] Hints =
        {
            Lang.T("كل ما يحتاجه Flutter لبناء تطبيقات Android، بالترتيب."), Lang.T("الحزم الأساسية. اضغط اسم أي حزمة لاختيار إصدار آخر."), Lang.T("كل حزم Android SDK من المستودع الرسمي."),
            Lang.T("Eclipse Temurin من الموقع الرسمي. يحتاجه Gradle لبناء تطبيقات Android، وهو منفصل عن Flutter."), Lang.T("اقرأ نص الترخيص ثم قرر. لا تُقبل التراخيص تلقائيًا أبدًا."), Lang.T("اربط الأدوات، وأوقف المنصات التي لا تحتاجها، واختر متصفح الويب."), Lang.T("حالة كل ملف وحزمة.")
        };

        [STAThread]
        public static void Main()
        {
            var settings = Settings.Load();
            var app = Ui.Start("#0E7A55", "#4FD1A0", settings.Theme);
            app.Run(new App(settings).w);
        }

        T F<T>(string name) where T : class { return w.Find<T>(name); }
        Button B(string name) { return F<Button>(name); }
        void Label(string name, string text) { var t = F<TextBlock>(name); t.Text = text; t.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible; }
        void Show(string name, bool on) { F<UIElement>(name).Visibility = on ? Visibility.Visible : Visibility.Collapsed; }

        App(Settings s)
        {
            settings = s;
            w = Ui.Window("MainWindow.xaml");
            F<Image>("Logo").Source = Ui.Icon();
            var bat = File.Exists(settings.FlutterPath) ? settings.FlutterPath : Flutter.Find();
            if (bat != null) flutter = new Flutter(bat);
            sdk = new Sdk(settings.SdkPath.Length > 0 ? settings.SdkPath : Sdk.Detect(Flutter.Setting("android-sdk")).FirstOrDefault() ?? Sdk.DefaultPath);
            // The address can be replaced for tests with a local server.
            var address = Environment.GetEnvironmentVariable("FSM_TEST_REPOSITORY");
            repository = new Repository(Path.Combine(Settings.Folder, "cache"), string.IsNullOrEmpty(address) ? Repository.Official : address);
            jdkManager = new JdkManager(settings.JdkRoot.Length > 0 ? settings.JdkRoot : Path.Combine(Settings.Folder, "jdk"));
            Wire();
            w.Loaded += async (o, e) => await Reload();
        }

        void Wire()
        {
            var nav = F<ListBox>("Nav");
            nav.SelectionChanged += (s, e) => ShowPage(nav.SelectedIndex);
            ShowPage(0);
            ThemeText();
            LanguageChoice.Attach(B("LanguageButton"), w);
            B("ThemeButton").Click += (s, e) => { Ui.SetDark(!Ui.Dark); settings.Theme = Ui.Dark ? "dark" : "light"; settings.Save(); ThemeText(); };
            B("Refresh").Click += async (s, e) => { releases = null; await Reload(); };
            B("BannerButton").Click += (s, e) => { if (bannerAction != null) bannerAction(); };
            toastTimer.Tick += (s, e) => { toastTimer.Stop(); Show("Toast", false); };

            B("OpenSdk").Click += (s, e) => { if (Directory.Exists(sdk.Root)) Process.Start("explorer.exe", "\"" + sdk.Root + "\""); else Toast(Lang.T("المجلد لم يُنشأ بعد. يُنشأ مع أول تثبيت.")); };
            B("ChangeSdk").Click += async (s, e) => await ChangeSdk();
            F<ItemsControl>("Steps").OnAction((a, x) => nav.SelectedIndex = ((Step)x).Page);

            F<ItemsControl>("Essentials").OnAction((a, x) => { var i = (Essential)x; if (a == "expand") i.Expanded = !i.Expanded; });
            F<ListBox>("EssentialsMode").SelectionChanged += (s, e) => ChooseVersions();
            B("InstallEssentials").Click += (s, e) => Install(essentials.Where(i => i.Checked).Select(i => i.Chosen.Package).ToList());

            searchTimer.Tick += (s, e) => { searchTimer.Stop(); Filter(); };
            F<TextBox>("Search").TextChanged += (s, e) => { searchTimer.Stop(); searchTimer.Start(); };
            F<ComboBox>("StateFilter").SelectionChanged += (s, e) => Filter();
            F<ListBox>("CategoryFilter").SelectionChanged += (s, e) => Filter();
            OnToggle("ShowObsolete", on => Filter());
            F<CheckBox>("ShowPreviews").IsChecked = settings.Previews;
            OnToggle("ShowPreviews", async on => { settings.Previews = on; settings.Save(); await Refresh(); });
            F<ComboBox>("Engine").SelectedIndex = settings.UseGoogleTools ? 1 : 0;
            F<ComboBox>("Engine").SelectionChanged += async (s, e) => { settings.UseGoogleTools = F<ComboBox>("Engine").SelectedIndex == 1; settings.Save(); await Refresh(); };
            // Space toggles the row, because the check box is not in the tab order of a long list.
            F<ListBox>("Packages").PreviewKeyDown += (s, e) => { var i = F<ListBox>("Packages").SelectedItem as PackageItem; if (e.Key == System.Windows.Input.Key.Space && i != null && !(e.OriginalSource is CheckBox)) { i.Selected = !i.Selected; e.Handled = true; } };
            B("InstallPackages").Click += (s, e) => Install(items.Where(i => i.Selected && i.State != PackageState.Installed).Select(i => i.Remote).ToList());
            B("RemovePackages").Click += (s, e) => Remove(items.Where(i => i.Selected && i.Local != null).ToList());

            F<ItemsControl>("JdkReleases").OnAction((a, x) => DownloadJdk(((JdkCard)x).Release));
            F<ItemsControl>("Jdks").OnAction(async (a, x) => { var j = ((JdkRow)x).Info; if (a == "home") await SetJavaHome(j); else await LinkJdk(j); });
            B("AddJdk").Click += async (s, e) => await AddJdk();
            B("ChangeJdkRoot").Click += (s, e) =>
            {
                var p = Ui.PickFolder(w, Lang.T("المجلد الذي تُنزّل فيه إصدارات JDK"), Path.GetDirectoryName(jdkManager.FolderFor(21)));
                if (p == null) return;
                settings.JdkRoot = p; settings.Save(); releases = null; jdkManager = new JdkManager(p);
                LoadJdks();
            };

            F<ListBox>("Licenses").SelectionChanged += (s, e) => ShowLicense();
            B("AcceptLicense").Click += (s, e) => { var l = (LicenseRow)F<ListBox>("Licenses").SelectedItem; if (l == null) return; Guard(() => sdk.Accept(l.Id, l.Text)); Licenses(); Steps(); };
            B("RejectLicense").Click += (s, e) => { var l = (LicenseRow)F<ListBox>("Licenses").SelectedItem; if (l == null) return; Guard(() => sdk.Withdraw(l.Id)); Licenses(); Steps(); Toast(Lang.T("لم توافق على ") + l.Id + Lang.T(". لن تُثبّت حزمه حتى توافق.")); };

            B("ChangeFlutter").Click += async (s, e) =>
            {
                var d = new Microsoft.Win32.OpenFileDialog { Filter = "flutter.bat|flutter.bat", Title = Lang.T("اختر flutter.bat من مجلد bin") };
                if (d.ShowDialog(w) != true) return;
                settings.FlutterPath = d.FileName; settings.Save(); flutter = new Flutter(d.FileName);
                await Refresh();
            };
            B("LinkSdk").Click += async (s, e) => { if (await FlutterCall("LinkSdk", f => f.LinkSdk(sdk.Root, CancellationToken.None))) Toast(Lang.T("ارتبط Flutter بمجلد SDK.")); };
            B("OpenJdk").Click += (s, e) => nav.SelectedIndex = 3;
            RoutedEventHandler changed = async (s, e) =>
            {
                var box = (CheckBox)e.OriginalSource; var p = box.DataContext as FlutterPlatform;
                if (p != null && box.IsChecked != p.Enabled) await Toggle(p); // equal means that the list was only filled
            };
            F<ItemsControl>("Platforms").AddHandler(CheckBox.CheckedEvent, changed); F<ItemsControl>("Platforms").AddHandler(CheckBox.UncheckedEvent, changed);
            F<ItemsControl>("Browsers").OnAction(async (a, x) => await UseBrowser(((Browser)x).Path));
            B("ResetBrowser").Click += async (s, e) => await UseBrowser(null);
            B("PickBrowser").Click += async (s, e) => { var d = new Microsoft.Win32.OpenFileDialog { Filter = Lang.T("متصفح (*.exe)|*.exe"), Title = Lang.T("اختر متصفحًا مبنيًا على Chromium") }; if (d.ShowDialog(w) == true) await UseBrowser(d.FileName); };
            B("RunDoctor").Click += async (s, e) => await RunDoctor();
            OnToggle("ShowRaw", on => Show("DoctorLog", on));
            F<ItemsControl>("Doctor").OnAction(async (a, x) =>
            {
                var fix = ((DoctorSection)x).Fix;
                if (fix == "browser") F<FrameworkElement>("BrowserCard").BringIntoView();
                else if (fix == "android") nav.SelectedIndex = 0;
                else if (await Toggle(Flutter.Platforms().Single(p => p.Id == "windows"), false)) await RunDoctor();
            });

            F<ItemsControl>("Jobs").ItemsSource = jobs;
            F<ItemsControl>("Jobs").OnAction((a, x) =>
            {
                var q = queue.FirstOrDefault(i => i.Job == x);
                if (q == null) return;
                if (a == "cancel") Cancel(q);
                else { queue.Remove(q); jobs.Remove(q.Job); Enqueue(q.Job.Title, q.Key, q.Work, q.Done); }
            });
            B("CancelJobs").Click += (s, e) => { foreach (var q in queue.ToList()) Cancel(q); };
            B("ClearJobs").Click += (s, e) => { foreach (var q in queue.Where(i => i.Job.Finished).ToList()) { queue.Remove(q); jobs.Remove(q.Job); } JobsChanged(); };
            JobsChanged();
            w.Closing += (s, e) =>
            {
                if (!queue.Any(q => !q.Job.Finished)) return;
                if (!Ui.Confirm(w, Lang.T("توجد عمليات لم تنتهِ"), Lang.T("الإغلاق يلغيها. الملفات غير المكتملة تُكمل من حيث توقفت في المرة القادمة."), Lang.T("إغلاق وإلغاء العمليات"), true)) { e.Cancel = true; return; }
                foreach (var q in queue.ToList()) Cancel(q);
            };
        }

        /// <summary>Unlike Click, these events also come when a screen reader changes the box.</summary>
        void OnToggle(string name, Action<bool> action) { var c = F<CheckBox>(name); c.Checked += (s, e) => action(true); c.Unchecked += (s, e) => action(false); }

        void ThemeText() { B("ThemeButton").Content = Ui.Dark ? Lang.T("الوضع الفاتح") : Lang.T("الوضع الداكن"); }

        void ShowPage(int i)
        {
            if (i < 0) return;
            for (var n = 0; n < Pages.Length; n++) Show(Pages[n], n == i);
            F<TextBlock>("PageTitle").Text = Titles[i];
            F<TextBlock>("PageHint").Text = Hints[i];
            Show("Refresh", i < 6);
            if (i == 3) LoadJdks();
            if (i == 5) FlutterPage();
        }

        // ---- Messages ----

        void Toast(string text)
        {
            F<TextBlock>("ToastText").Text = text;
            Show("Toast", true);
            toastTimer.Stop(); toastTimer.Start();
        }

        void Banner(string text, Action action)
        {
            F<TextBlock>("BannerText").Text = text ?? "";
            bannerAction = action;
            Show("Banner", text != null);
            Show("BannerButton", action != null);
        }

        static bool Expected(Exception e) { return e is UserException || e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException; }

        void Guard(Action a) { try { a(); } catch (Exception e) { if (!Expected(e)) throw; Ui.Message(w, Lang.T("لم تكتمل العملية"), e.Message); } }

        // ---- Data ----

        /// <summary>Reads the official lists again, then everything on the disk.</summary>
        async Task Reload()
        {
            if (loading) return;
            loading = true;
            B("Refresh").IsEnabled = false;
            try
            {
                if (catalog == null) { Banner(Lang.T("جارٍ قراءة المستودع الرسمي..."), null); PackagesEmpty(Lang.T("جارٍ قراءة القائمة...")); }
                await Refresh(false); // what is installed shows at once
                string problem = null;
                try
                {
                    catalog = await repository.Load(CancellationToken.None, c => w.Dispatcher.BeginInvoke(new Action(async () => { if (catalog == null) { catalog = c; await Refresh(); } })));
                    if (catalog.FromCache != null) problem = Lang.T("لا يوجد اتصال. القائمة محفوظة من ") + catalog.FromCache.Value.ToString("yyyy-MM-dd HH:mm") + ".";
                    else if (catalog.Warnings.Count > 0) problem = string.Join(" ", catalog.Warnings);
                }
                catch (UserException e) { problem = e.Message; if (catalog == null) PackagesEmpty(e.Message); }
                Banner(problem, async () => await Reload());
                await Refresh();
            }
            finally { loading = false; B("Refresh").IsEnabled = true; }
        }

        /// <summary>Reads the disk again and shows the result everywhere.</summary>
        async Task Refresh(bool lists = true)
        {
            var useTools = settings.UseGoogleTools && lists && catalog != null;
            var c = catalog; var s = sdk; var f = flutter; var previews = settings.Previews;
            string toolError = null;
            List<PackageItem> fresh = null;
            await Task.Run(() =>
            {
                local = s.Scan();
                needs = f == null ? null : f.Needs();
                jdks = jdkManager.Detect(settings.ExtraJdks.Concat(new[] { Flutter.Setting("jdk-dir") }));
                if (c == null) return;
                if (useTools)
                    try { fresh = GoogleTools.Join(new GoogleTools(s.Root).List(previews, CancellationToken.None), c, local); }
                    catch (UserException e) { toolError = e.Message; }
                if (fresh == null) fresh = c.Join(local, previews);
            });
            if (s != sdk) return; // the user changed the folder meanwhile
            if (toolError != null) Banner(toolError + Lang.T(" المعروض الآن من المستودع الرسمي."), null);
            if (fresh != null)
            {
                var selected = new HashSet<string>(items.Where(i => i.Selected).Select(i => i.Path));
                foreach (var i in fresh) { i.Selected = selected.Contains(i.Path); i.PropertyChanged += (o, e) => PackagesSummary(); }
                items = fresh;
                Filter();
                Essentials();
                Licenses();
            }
            SdkCard();
            Steps();
            if (F<ListBox>("Nav").SelectedIndex == 3) JdkPage();
            if (F<ListBox>("Nav").SelectedIndex == 5) FlutterPage();
        }

        // ---- Home ----

        void SdkCard()
        {
            F<TextBlock>("SdkPath").Text = sdk.Root;
            var info = local.Count > 0 ? Lang.T("الحزم المثبتة: ") + local.Count : Lang.T("لا توجد حزم هنا بعد. يُنشأ المجلد مع أول تثبيت.");
            try { info += Lang.T("   •   المساحة المتاحة على القرص: ") + Format.Size(new DriveInfo(Path.GetPathRoot(sdk.Root)).AvailableFreeSpace); }
            catch (ArgumentException) { }
            catch (IOException) { }
            Label("SdkInfo", info);
            Label("SdkWarning", Sdk.PathProblem(sdk.Root));
        }

        bool Has(string path) { return local.Any(p => p.Path == path); }
        static bool Same(string a, string b) { return a != null && b != null && string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }

        void Steps()
        {
            var steps = new List<Step>();
            Action<string, bool, string, string, string, int> add = (title, done, yes, no, action, page) => steps.Add(new Step { Title = title, Done = done, Detail = done ? yes : no, Action = action, Page = page, Number = steps.Count + 1 });
            var linkedJdk = JdkManager.Read(Flutter.Setting("jdk-dir")) ?? JdkManager.Read(UserEnv.Get("JAVA_HOME"));
            var jdk = linkedJdk ?? jdks.FirstOrDefault(j => j.Major >= 17);
            add(Lang.T("تثبيت JDK"), jdk != null, jdk == null ? "" : "JDK " + jdk.Version + "  •  " + jdk.Vendor, Lang.T("يحتاجه Gradle. الموصى به Temurin 21."), Lang.T("تثبيت JDK"), 3);
            var tools = local.Where(p => p.Path.StartsWith("cmdline-tools;")).OrderByDescending(p => p.Revision).FirstOrDefault();
            add("Android Command-line Tools", tools != null, tools == null ? "" : Lang.T("الإصدار ") + tools.Revision, Lang.T("أدوات Google لإدارة SDK. يطلبها flutter doctor."), Lang.T("تنزيل"), 1);
            var ids = catalog == null ? new List<string>() : essentials.Where(e => e.Tag == "").Select(e => e.Chosen.Package.LicenseId).Where(i => i != null).Distinct().ToList();
            var accepted = ids.Count > 0 && ids.All(i => sdk.IsAccepted(i, catalog.Licenses[i]));
            add(Lang.T("تراخيص Android"), accepted, Lang.T("وافقت على تراخيص الحزم الأساسية."), Lang.T("اقرأ الترخيص ووافق عليه لتتمكن من تثبيت الحزم."), Lang.T("قراءة التراخيص"), 4);
            var api = needs != null ? needs.CompileSdk : null;
            var platform = api != null ? Has("platforms;android-" + api) : local.Any(p => p.Path.StartsWith("platforms;"));
            var missing = new List<string>();
            if (!Has("platform-tools")) missing.Add("Platform-Tools");
            if (!platform) missing.Add("SDK Platform " + api);
            if (!local.Any(p => p.Path.StartsWith("build-tools;"))) missing.Add("Build-Tools");
            add(Lang.T("الحزم الأساسية"), missing.Count == 0, Lang.T("Platform-Tools وSDK Platform") + (api != null ? " " + api : "") + Lang.T(" وBuild-Tools مثبتة."), Lang.T("ينقص: ") + string.Join(Lang.T("، "), missing), Lang.T("اختيار وتنزيل"), 1);
            var linked = flutter != null && (Same(Flutter.Setting("android-sdk"), sdk.Root) || Flutter.Setting("android-sdk") == null && Same(Sdk.DefaultPath, sdk.Root)) && linkedJdk != null;
            add(Lang.T("ربط Flutter"), linked, Lang.T("Flutter يستخدم هذا المجلد وJDK ") + (linkedJdk == null ? "" : linkedJdk.Major + "") + ".", flutter == null ? Lang.T("لم أجد Flutter على جهازك.") : Lang.T("اربط مجلد SDK وJDK بـ Flutter ثم شغّل الفحص."), Lang.T("ربط وفحص"), 5);
            var next = steps.FirstOrDefault(s => !s.Done);
            if (next != null) next.Next = true;
            F<ItemsControl>("Steps").ItemsSource = steps;
            var ready = steps.Count(s => s.Done);
            F<ProgressBar>("ReadyBar").Value = ready;
            F<TextBlock>("ReadyText").Text = ready == steps.Count ? Lang.T("كل شيء جاهز") : ready + Lang.T(" من ") + steps.Count;
        }

        async Task ChangeSdk()
        {
            var p = Ui.PickFolder(w, Lang.T("اختر مجلد Android SDK، أو مجلدًا لإنشائه فيه"), Directory.Exists(sdk.Root) ? sdk.Root : null);
            if (p == null) return;
            if (!Sdk.LooksLikeSdk(p))
            {
                if (Directory.EnumerateFileSystemEntries(p).Any()) p = Path.Combine(p, "Sdk");
                var problem = Sdk.PathProblem(p);
                if (!Ui.Confirm(w, Lang.T("إنشاء SDK جديد؟"), Lang.T("هذا المجلد لا يحتوي Android SDK. سيُنشأ SDK جديد هنا:\n") + p + (problem == null ? "" : "\n\n" + problem), Lang.T("إنشاء هنا"))) return;
                try { Directory.CreateDirectory(p); }
                catch (Exception e) { if (!Expected(e)) throw; Ui.Message(w, Lang.T("تعذّر إنشاء المجلد"), e.Message); return; }
            }
            if (queue.Any(q => !q.Job.Finished)) { Ui.Message(w, Lang.T("توجد عمليات جارية"), Lang.T("انتظر انتهاءها أو ألغِها قبل تغيير المجلد.")); return; }
            sdk = new Sdk(p);
            settings.SdkPath = sdk.Root; settings.Save();
            await Refresh();
            Toast(Lang.T("المجلد الحالي: ") + sdk.Root);
        }

        // ---- Essentials ----

        static string Short(string path) { return Regex.Replace(path.Substring(path.IndexOf(';') + 1), "^android-", ""); }

        void Essentials()
        {
            var old = essentials.ToDictionary(e => e.Key);
            essentials = new List<Essential>();
            var byPath = local.ToDictionary(p => p.Path);
            Action<string, string, string, string, string, string> add = (key, title, description, glyph, recommended, tag) =>
            {
                var group = key.EndsWith(";");
                var all = catalog.Packages.Where(p => p.Channel == 0 && !p.Obsolete && (group ? p.Path.StartsWith(key) : p.Path == key)).GroupBy(p => p.Path).Select(g => g.OrderByDescending(p => p.Revision).First())
                    .OrderByDescending(p => p.Path == "cmdline-tools;latest").ThenByDescending(p => p.Stable && Revision.Parse(Short(p.Path)) != null).ThenByDescending(p => group ? Revision.Parse(Short(p.Path)) : p.Revision).ToList();
                if (all.Count == 0) return;
                var stable = all.FirstOrDefault(p => p.Stable && !Regex.IsMatch(p.Path, "-ext")) ?? all[0];
                var wanted = recommended == null ? null : all.FirstOrDefault(p => p.Path == key + recommended);
                var e = new Essential { Key = key, Title = title, Description = description, Glyph = glyph, Tag = tag };
                e.Versions = all.Select(p =>
                {
                    LocalPackage l; byPath.TryGetValue(p.Path, out l);
                    var latest = p.Path.EndsWith(";latest");
                    var t = p == wanted ? Lang.T("الموصى به لـ Flutter") : p == stable ? Lang.T("أحدث إصدار مستقر") : p.Stable ? "" : Lang.T("تجريبي");
                    return new VersionOption { Package = p, Installed = l, Label = key == "platforms;" ? "Android " + Short(p.Path) : latest || !group ? p.Revision + "" : Short(p.Path), Tag = t, SizeText = Format.Size(p.Size) };
                }).ToList();
                e.Latest = e.Versions.First(v => v.Package == stable);
                e.Recommended = e.Versions.FirstOrDefault(v => v.Package == wanted) ?? e.Latest;
                Essential before;
                if (old.TryGetValue(key, out before))
                {
                    e.Chosen = e.Versions.FirstOrDefault(v => v.Package.Path == before.Chosen.Package.Path) ?? e.Recommended;
                    e.Expanded = before.Expanded;
                    if (e.CanInstall && before.CanInstall) e.Checked = before.Checked;
                }
                else e.Chosen = e.Recommended;
                e.PropertyChanged += (s, x) => EssentialsSummary();
                essentials.Add(e);
            };
            var api = needs == null ? null : "android-" + needs.CompileSdk;
            add("cmdline-tools;", "Command-line Tools", Lang.T("أدوات sdkmanager وAndroid CLI"), "\uE756", "latest", "");
            add("platform-tools", "Platform-Tools", Lang.T("adb للاتصال بالهاتف والمحاكي"), "\uE8EA", null, "");
            add("platforms;", "SDK Platform", Lang.T("مكتبات نظام Android للبناء"), "\uE7B8", api, "");
            add("build-tools;", "Build-Tools", Lang.T("أدوات تجميع وتوقيع التطبيق"), "\uE90F", null, "");
            add("ndk;", "NDK", Lang.T("للإضافات التي فيها كود C++"), "\uE943", needs == null ? null : needs.Ndk, needs != null && needs.Ndk != null ? "" : Lang.T("اختياري"));
            add("cmake;", "CMake", Lang.T("مع NDK لبناء كود C++ فقط"), "\uE9F5", null, Lang.T("اختياري"));
            F<ItemsControl>("Essentials").ItemsSource = essentials;
            Show("ModeRecommended", needs != null);
            if (needs == null) F<ListBox>("EssentialsMode").SelectedIndex = 1;
            F<TextBlock>("EssentialsNote").Text = flutter == null ? Lang.T("لم أجد Flutter، فالمحدد هو أحدث إصدار مستقر.") : needs == null ? Lang.T("لم أستطع قراءة الإصدارات المطلوبة من Flutter ") + flutter.Version + "." : "Flutter " + flutter.Version + Lang.T(" يبني على Android ") + needs.CompileSdk + (needs.Ndk == null ? "" : Lang.T(" وNDK ") + needs.Ndk) + ".";
            EssentialsSummary();
        }

        void ChooseVersions()
        {
            var latest = F<ListBox>("EssentialsMode").SelectedIndex == 1;
            foreach (var e in essentials) e.Chosen = latest ? e.Latest : e.Recommended;
        }

        void EssentialsSummary()
        {
            var picked = essentials.Where(e => e.Checked).ToList();
            var complete = essentials.Where(e => e.Tag == "").All(e => !e.CanInstall);
            F<TextBlock>("EssentialsSummary").Text = picked.Count > 0 ? Lang.T("المحدد: ") + picked.Count + Lang.T("   •   حجم التنزيل ") + Format.Size(picked.Sum(e => e.Chosen.Package.Size)) : complete ? Lang.T("كل الحزم الأساسية المختارة مثبتة بأحدث إصدار.") : Lang.T("حدد حزمة أو أكثر.");
            B("InstallEssentials").IsEnabled = picked.Count > 0;
        }

        // ---- All packages ----

        void PackagesEmpty(string text) { Show("PackagesEmpty", text != null); F<TextBlock>("PackagesEmptyText").Text = text ?? ""; }

        void Filter()
        {
            if (catalog == null) return;
            var words = F<TextBox>("Search").Text.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var category = F<ListBox>("CategoryFilter").SelectedIndex - 1;
            var state = F<ComboBox>("StateFilter").SelectedIndex;
            var obsolete = F<CheckBox>("ShowObsolete").IsChecked == true;
            var result = items.Where(i => (category < 0 || (int)i.Category == category) && (obsolete || !i.Obsolete || i.Local != null)
                && (state == 0 || state == 1 && i.Local != null || state == 2 && i.State == PackageState.Update || state == 3 && i.Local == null)
                && words.All(x => i.Path.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0 || i.Name.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            F<ListBox>("Packages").ItemsSource = result;
            PackagesEmpty(result.Count > 0 ? null : state == 2 && words.Length == 0 ? Lang.T("لا توجد تحديثات. كل ما ثبّته بأحدث إصدار.") : Lang.T("لا توجد حزمة تطابق البحث.\nجرّب كلمة أقصر أو غيّر الحالة."));
            PackagesSummary();
        }

        void PackagesSummary()
        {
            var selected = items.Where(i => i.Selected).ToList();
            var get = selected.Where(i => i.State != PackageState.Installed && i.Remote != null).ToList();
            var shown = F<ListBox>("Packages").Items.Count;
            F<TextBlock>("PackagesSummary").Text = selected.Count == 0 ? Lang.T("المعروض: ") + shown + Lang.T(" حزمة") : Lang.T("المحدد: ") + selected.Count + (get.Count > 0 ? Lang.T("   •   حجم التنزيل ") + Format.Size(get.Sum(i => i.Remote.Size)) : "");
            B("InstallPackages").IsEnabled = get.Count > 0;
            B("RemovePackages").IsEnabled = selected.Any(i => i.Local != null);
        }

        // ---- Install and remove ----

        void Install(List<RemotePackage> wanted)
        {
            if (catalog == null || wanted.Count == 0) return;
            var c = catalog; var target = sdk; var tools = settings.UseGoogleTools;
            var plan = target.Plan(wanted, c).Where(p => !queue.Any(q => q.Key == p.Path && !q.Job.Finished)).ToList();
            if (plan.Count == 0) { Toast(Lang.T("كل ما حددته مثبت بأحدث إصدار أو قيد التنزيل.")); return; }
            foreach (var id in target.MissingLicenses(plan, c))
            {
                var needed = plan.Where(p => p.LicenseId == id).ToList();
                if (c.Licenses.ContainsKey(id) && AskLicense(id, c.Licenses[id], needed)) { try { target.Accept(id, c.Licenses[id]); } catch (Exception e) { if (!Expected(e)) throw; Ui.Message(w, Lang.T("تعذّر حفظ الموافقة"), e.Message); return; } }
                else plan = plan.Except(needed).ToList();
            }
            Licenses(); Steps();
            if (plan.Count == 0) { Toast(Lang.T("لم توافق على الترخيص، فلم يُنزّل شيء.")); return; }
            Show("Toast", false);
            try { Files.CheckSpace(target.Root, plan.Max(p => p.Size) + plan.Sum(p => p.Size) * 2); }
            catch (UserException e) { Ui.Message(w, Lang.T("المساحة لا تكفي"), e.Message); return; }
            foreach (var package in plan)
            {
                var p = package;
                Enqueue(p.Name + "  " + p.Revision, p.Path, (j, ct) => tools ? Task.Run(() => new GoogleTools(target.Root).Install(p, c, j, l => { }, ct), ct) : target.Install(p, c, j, ct), null);
            }
            foreach (var i in items) i.Selected = false;
            F<ListBox>("Nav").SelectedIndex = 6;
        }

        bool AskLicense(string id, string text, List<RemotePackage> packages)
        {
            var d = Ui.Window("LicenseDialog.xaml");
            d.Find<TextBlock>("Heading").Text = Lang.T("ترخيص ") + id;
            d.Find<TextBlock>("Names").Text = Lang.T("مطلوب لتثبيت: ") + string.Join(Lang.T("، "), packages.Take(4).Select(p => p.Name)) + (packages.Count > 4 ? Lang.T(" و") + (packages.Count - 4) + Lang.T(" غيرها") : "");
            d.Find<TextBox>("Text").Text = text.Trim();
            var ok = false;
            d.Find<Button>("Accept").Click += (s, e) => { ok = true; d.Close(); };
            d.Find<Button>("Reject").Click += (s, e) => d.Close();
            Ui.Show(d, w);
            return ok;
        }

        void Remove(List<PackageItem> list)
        {
            list = list.Where(i => !queue.Any(q => q.Key == i.Path && !q.Job.Finished)).ToList();
            if (list.Count == 0) return;
            if (!Ui.Confirm(w, list.Count == 1 ? Lang.T("حذف الحزمة؟") : Lang.T("حذف ") + list.Count + Lang.T(" حزم؟"), Lang.T("تُحذف من مجلد SDK نهائيًا:\n") + string.Join("\n", list.Select(i => "•  " + i.Name + "  " + i.Local.Revision)) + Lang.T("\n\nيمكنك تنزيلها مجددًا لاحقًا."), Lang.T("حذف"), true)) return;
            var target = sdk; var tools = settings.UseGoogleTools;
            foreach (var item in list)
            {
                var i = item;
                Enqueue(Lang.T("حذف ") + i.Name, i.Path, (j, ct) => Task.Run(() => { if (tools) new GoogleTools(target.Root).Uninstall(i.Path, j, l => { }, ct); else { j.State = JobState.Installing; target.Uninstall(i.Local); } }, ct), null);
            }
            foreach (var i in items) i.Selected = false;
            F<ListBox>("Nav").SelectedIndex = 6;
        }

        // ---- Queue: one operation at a time ----

        void Enqueue(string title, string key, Func<Job, CancellationToken, Task> work, Action done)
        {
            if (!working) foreach (var old in queue.Where(i => i.Job.State == JobState.Done).ToList()) { queue.Remove(old); jobs.Remove(old.Job); }
            var q = new QueuedJob { Job = new Job(title) { FileName = key }, Key = key, Work = work, Done = done, Cancel = new CancellationTokenSource() };
            queue.Add(q);
            jobs.Add(q.Job);
            JobsChanged();
            if (!working) Work();
        }

        void Cancel(QueuedJob q)
        {
            if (q.Job.Finished) return;
            q.Cancel.Cancel();
            if (q.Job.State == JobState.Waiting) q.Job.State = JobState.Canceled;
            JobsChanged();
        }

        async void Work()
        {
            working = true;
            try
            {
                while (true)
                {
                    var q = queue.FirstOrDefault(i => i.Job.State == JobState.Waiting);
                    if (q == null) break;
                    Exception error = null;
                    q.Job.State = JobState.Downloading;
                    try { await q.Work(q.Job, q.Cancel.Token); }
                    catch (Exception e) { error = e; }
                    if (error == null) q.Job.State = JobState.Done;
                    else if (error is OperationCanceledException && q.Cancel.IsCancellationRequested) q.Job.State = JobState.Canceled;
                    else q.Job.Fail(error is AggregateException && error.InnerException != null ? error.InnerException : error);
                    JobsChanged();
                    if (error == null && q.Done != null) q.Done();
                    await Refresh();
                }
            }
            finally { working = false; }
            var last = jobs.LastOrDefault();
            if (last != null && last.State == JobState.Done && jobs.All(j => j.State == JobState.Done)) Toast(Lang.T("اكتملت كل العمليات."));
        }

        void JobsChanged()
        {
            var open = queue.Count(q => !q.Job.Finished);
            var failed = queue.Count(q => q.Job.State == JobState.Failed);
            Show("Badge", open > 0);
            F<TextBlock>("BadgeText").Text = open + "";
            Show("JobsEmpty", jobs.Count == 0);
            F<TextBlock>("JobsSummary").Text = jobs.Count == 0 ? "" : open > 0 ? Lang.T("المتبقي: ") + open + Lang.T(" من ") + jobs.Count : failed > 0 ? Lang.T("انتهت، وفشل منها ") + failed : Lang.T("انتهت كل العمليات.");
            B("CancelJobs").IsEnabled = open > 0;
            B("ClearJobs").IsEnabled = jobs.Any(j => j.Finished);
        }

        // ---- JDK ----

        async void LoadJdks()
        {
            JdkPage();
            if (releases != null) return;
            Label("JdkMessage", Lang.T("جارٍ قراءة الإصدارات من موقع Adoptium..."));
            try { releases = await jdkManager.Releases(CancellationToken.None); Label("JdkMessage", null); }
            catch (UserException e) { Label("JdkMessage", e.Message + Lang.T(" اضغط زر التحديث لإعادة المحاولة.")); }
            jdks = await Task.Run(() => jdkManager.Detect(settings.ExtraJdks.Concat(new[] { Flutter.Setting("jdk-dir") })));
            JdkPage();
            Steps();
        }

        void JdkPage()
        {
            var home = UserEnv.Get("JAVA_HOME"); var linked = Flutter.Setting("jdk-dir");
            if (releases != null)
                F<ItemsControl>("JdkReleases").ItemsSource = releases.Select(r =>
                {
                    var busy = queue.Any(q => q.Key == "jdk-" + r.Major && !q.Job.Finished);
                    var have = JdkManager.Read(jdkManager.FolderFor(r.Major));
                    var current = have != null && jdkManager.IsCurrent(r);
                    return new JdkCard
                    {
                        Release = r, Tag = r.Major == JdkManager.Recommended ? Lang.T("الموصى به") : "", CanDownload = !busy && !current, ButtonText = busy ? Lang.T("قيد التنزيل") : current ? Lang.T("مثبت بأحدث إصدار") : have != null ? Lang.T("تحديث") : Lang.T("تنزيل وتثبيت"),
                        Note = r.Major == 17 ? Lang.T("الحد الأدنى للمشاريع الحديثة. مناسب للمشاريع القديمة مع Gradle 7.3 فما فوق.") : r.Major == 21 ? Lang.T("الخيار الأنسب لمشاريع Flutter الحالية. يحتاج Gradle 8.5 أو أحدث في المشروع.") : Lang.T("الأحدث بدعم طويل. يحتاج Gradle 9.1 أو أحدث، فالمشاريع الأقدم لن تُبنى به.")
                    };
                }).ToList();
            F<ItemsControl>("Jdks").ItemsSource = jdks.Select(j => new JdkRow { Info = j, HomeTag = Same(j.Path, home) ? "JAVA_HOME" : "", FlutterTag = Same(j.Path, linked) ? Lang.T("مرتبط بـ Flutter") : "", CanSetHome = !Same(j.Path, home), CanLink = flutter != null && !Same(j.Path, linked) }).ToList();
            Show("JdksEmpty", jdks.Count == 0);
            F<TextBlock>("JdkRoot").Text = Lang.T("تُنزّل إصدارات JDK في: \u200E") + Path.GetDirectoryName(jdkManager.FolderFor(21));
        }

        void DownloadJdk(JdkRelease r)
        {
            var other = jdks.FirstOrDefault(j => j.Major == r.Major && !Same(j.Path, jdkManager.FolderFor(r.Major)));
            if (other != null && !Ui.Confirm(w, Lang.T("لديك JDK ") + r.Major + Lang.T(" بالفعل"), Lang.T("الإصدار ") + other.Version + Lang.T(" موجود في:\n") + other.Path + Lang.T("\n\nيمكنك استخدامه مباشرة دون تنزيل نسخة أخرى."), Lang.T("تنزيل نسخة أخرى"))) return;
            var manager = jdkManager;
            Enqueue("Eclipse Temurin " + r.Major + "  " + r.Version, "jdk-" + r.Major, (j, ct) => manager.Install(r, j, ct), null);
            JdkPage();
            F<ListBox>("Nav").SelectedIndex = 6;
        }

        async Task AddJdk()
        {
            var p = Ui.PickFolder(w, Lang.T("اختر مجلد JDK (الذي يحتوي مجلد bin)"), null);
            if (p == null) return;
            if (JdkManager.Read(p) == null) { Ui.Message(w, Lang.T("ليس مجلد JDK"), Lang.T("لم أجد bin\\javac.exe في هذا المجلد:\n") + p); return; }
            if (!settings.ExtraJdks.Contains(p)) { settings.ExtraJdks.Add(p); settings.Save(); }
            await Refresh();
        }

        async Task SetJavaHome(JdkInfo j)
        {
            var old = UserEnv.Get("JAVA_HOME");
            if (!Ui.Confirm(w, Lang.T("ضبط JAVA_HOME؟"), Lang.T("القيمة الجديدة لحسابك فقط:\n") + j.Path + (string.IsNullOrEmpty(old) ? "" : Lang.T("\n\nالقيمة الحالية:\n") + old), Lang.T("ضبط"))) return;
            await SetVariable("JAVA_HOME", j.Path);
            JdkPage(); Steps();
            Toast(Lang.T("ضُبط JAVA_HOME. أعد فتح المحرر والطرفيات لتقرأ القيمة الجديدة."));
        }

        /// <summary>Windows tells every open program about the change, and a frozen program can hold that up.</summary>
        static Task SetVariable(string name, string value) { return Task.Run(() => UserEnv.Set(name, value)); }

        async Task LinkJdk(JdkInfo j)
        {
            if (await FlutterCall(null, f => f.LinkJdk(j.Path, CancellationToken.None))) { JdkPage(); Toast(Lang.T("ارتبط Flutter بـ JDK ") + j.Major + Lang.T(". شغّل الفحص من صفحة Flutter للتأكد.")); }
        }

        // ---- Licenses ----

        void Licenses()
        {
            if (catalog == null) return;
            var list = F<ListBox>("Licenses");
            var selected = list.SelectedItem == null ? null : ((LicenseRow)list.SelectedItem).Id;
            var rows = catalog.Licenses.Select(l => new LicenseRow { Id = l.Key, Text = l.Value, Accepted = sdk.IsAccepted(l.Key, l.Value) }).OrderByDescending(l => l.Id == "android-sdk-license").ThenByDescending(l => l.Id == "android-sdk-preview-license").ThenBy(l => l.Id).ToList();
            list.ItemsSource = rows;
            list.SelectedItem = rows.FirstOrDefault(r => r.Id == selected) ?? rows.FirstOrDefault();
        }

        void ShowLicense()
        {
            var l = F<ListBox>("Licenses").SelectedItem as LicenseRow;
            if (l == null) return;
            F<TextBlock>("LicenseTitle").Text = l.Id;
            if (F<TextBox>("LicenseText").Text != l.Text.Trim()) { F<TextBox>("LicenseText").Text = l.Text.Trim(); F<TextBox>("LicenseText").ScrollToHome(); }
            F<TextBlock>("LicenseState").Text = l.Accepted ? Lang.T("وافقت عليه في هذا المجلد.") : Lang.T("لم توافق عليه. حزمه لن تُثبّت.");
            Show("AcceptLicense", !l.Accepted);
            B("RejectLicense").Content = l.Accepted ? Lang.T("سحب الموافقة") : Lang.T("أرفض");
        }

        // ---- Flutter ----

        async Task<bool> FlutterCall(string button, Func<Flutter, Task> call)
        {
            if (flutter == null) { Ui.Message(w, Lang.T("لم أجد Flutter"), Lang.T("ثبّت Flutter أو اختر flutter.bat من صفحة Flutter.")); return false; }
            if (button != null) B(button).IsEnabled = false;
            Toast(Lang.T("جارٍ ضبط Flutter..."));
            string error = null;
            try { await call(flutter); }
            catch (Exception e) { if (!Expected(e)) throw; error = e.Message; }
            if (button != null) B(button).IsEnabled = true;
            FlutterPage(); Steps();
            if (error != null) { Show("Toast", false); Ui.Message(w, Lang.T("لم يُضبط Flutter"), error); }
            return error == null;
        }

        void FlutterPage()
        {
            var on = flutter != null;
            F<TextBlock>("FlutterTitle").Text = on ? "Flutter " + flutter.Version : Lang.T("لم أجد Flutter");
            F<TextBlock>("FlutterPath").Text = on ? flutter.Bat : "";
            Label("FlutterMissing", on ? null : Lang.T("Flutter وJDK متطلبان منفصلان. ثبّت Flutter من docs.flutter.dev ثم اختر flutter.bat من مجلد bin."));
            foreach (var n in new[] { "Links", "PlatformsCard", "DoctorCard" }) Show(n, on);
            var linked = Flutter.Setting("android-sdk"); var jdk = Flutter.Setting("jdk-dir");
            var ok = Same(linked, sdk.Root);
            F<TextBlock>("LinkedSdk").Text = ok ? Lang.T("مرتبط بالمجلد الحالي") : linked != null ? Lang.T("مرتبط بمجلد آخر: \u200E") + linked : Same(Sdk.DefaultPath, sdk.Root) ? Lang.T("يجده تلقائيًا في المسار الافتراضي") : Lang.T("غير مرتبط");
            F<TextBlock>("LinkedSdk").ToolTip = linked;
            B("LinkSdk").Content = ok ? Lang.T("مرتبط") : Lang.T("ربط SDK");
            B("LinkSdk").IsEnabled = !ok;
            var info = JdkManager.Read(jdk);
            F<TextBlock>("LinkedJdk").Text = info != null ? "JDK " + info.Version : jdk != null ? Lang.T("المجلد المرتبط غير موجود") : Lang.T("غير محدد. يستخدم Android Studio أو JAVA_HOME");
            F<TextBlock>("LinkedJdk").ToolTip = jdk;
            F<ItemsControl>("Platforms").ItemsSource = Flutter.Platforms();
            var browsers = SdkManager.Browsers.Detect();
            F<ItemsControl>("Browsers").ItemsSource = browsers;
            Show("BrowsersEmpty", browsers.Count == 0);
            B("ResetBrowser").IsEnabled = !string.IsNullOrEmpty(SdkManager.Browsers.Active);
        }

        async Task<bool> Toggle(FlutterPlatform p, bool? to = null)
        {
            if (filling) { FlutterPage(); return false; }
            filling = true;
            F<ItemsControl>("Platforms").IsEnabled = false;
            var on = to ?? !p.Enabled;
            var ok = await FlutterCall(null, f => f.SetPlatform(p, on, CancellationToken.None));
            F<ItemsControl>("Platforms").IsEnabled = true;
            filling = false;
            if (ok) Toast((on ? Lang.T("شُغّلت") : Lang.T("أُوقفت")) + Lang.T(" منصة ") + p.Title + Lang.T(". أعد فتح المحرر ليقرأ التغيير."));
            return ok;
        }

        async Task UseBrowser(string exe)
        {
            string error = null;
            try { await Task.Run(() => SdkManager.Browsers.Use(exe)); }
            catch (Exception e) { if (!Expected(e)) throw; error = e.Message; }
            FlutterPage();
            if (error != null) Ui.Message(w, Lang.T("لم يتغير المتصفح"), error);
            else Toast(exe == null ? Lang.T("عاد Flutter للبحث عن Chrome. أعد فتح المحرر والطرفيات.") : Lang.T("سيستخدم Flutter هذا المتصفح للويب. أعد فتح المحرر والطرفيات."));
        }

        async Task RunDoctor()
        {
            if (flutter == null || !B("RunDoctor").IsEnabled) return;
            B("RunDoctor").IsEnabled = false;
            Show("DoctorBar", true); F<ProgressBar>("DoctorBar").IsIndeterminate = true;
            Label("DoctorState", Lang.T("جارٍ الفحص. قد يستغرق دقيقة في أول مرة."));
            var log = F<TextBox>("DoctorLog"); log.Clear();
            var lines = new List<string>();
            flutterError = null;
            try { await flutter.Run("doctor -v", l => { lines.Add(l); w.Dispatcher.BeginInvoke(new Action(() => { log.AppendText(l + "\n"); F<ItemsControl>("Doctor").ItemsSource = Flutter.ParseDoctor(lines.ToArray()); })); }, CancellationToken.None); }
            catch (UserException e) { flutterError = e.Message; }
            var result = Flutter.ParseDoctor(lines);
            F<ItemsControl>("Doctor").ItemsSource = result;
            var bad = result.Count(s => s.Status != "ok");
            Label("DoctorState", flutterError ?? (result.Count == 0 ? Lang.T("لم أتعرف على مخرجات Flutter. راجع المخرجات الكاملة.") : bad == 0 ? Lang.T("كل الفحوص ناجحة.") : Lang.T("توجد ملاحظات في ") + bad + Lang.T(" من ") + result.Count + Lang.T(" أقسام.")));
            Show("ShowRaw", true);
            Show("DoctorBar", false); F<ProgressBar>("DoctorBar").IsIndeterminate = false;
            B("RunDoctor").IsEnabled = true;
        }
    }
}
