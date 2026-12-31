using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FlutterEnvironment;
using ProjectDoctor;
using SdkManager;
using Toolkit;

namespace AndroidSdkApp
{
    public class VersionRow { public FlutterVersion Item; public string Name => "Flutter " + Item.Name; public string Root => Item.Root; public bool Default => Item.Default; public bool CanDelete => Item.Managed && Item.Projects.Count == 0; public string Detail => string.Join("   •   ", new[] { Item.Dart.Length > 0 ? "Dart " + Item.Dart : "", Item.Projects.Count > 0 ? Lang.T("المشاريع: ") + string.Join(", ", Item.Projects.Select(Path.GetFileName)) : "" }.Where(x => x.Length > 0)); public string PinId => "pin_" + Item.Name; public string DeleteId => "delete_" + Item.Name; }
    public class DeviceRow { public Device Item; public string Name => Item.Avd.Length > 0 ? Item.Avd.Replace('_', ' ') : Item.Model.Length > 0 ? Item.Model : Item.Serial; public string Serial => Item.Serial; public bool Ready => Item.Ready; public string Hint => Item.Hint; public bool HasHint => Hint.Length > 0; public bool CanUnplug => Item.Ready && !Item.Emulator && !Item.Wireless; public bool CanDisconnect => Item.Wireless; public string State => Item.Ready ? Lang.T("جاهز") : Item.State; public string LogId => "log_" + Item.Serial; }
    public class AvdRow { public Avd Item; public string Title => Item.Title; public string Detail => Item.Broken ? Lang.T("صورة النظام غير مثبتة") : Item.Detail; public bool Running => Item.Running; public bool CanStart => !Item.Running && !Item.Broken; public bool Stopped => !Item.Running; public string StartId => "start_" + Item.Name; public string DeleteId => "delete_avd_" + Item.Name; }
    public class NearbyRow { public NearbyDevice Item; public string Text => Item.Address + "   " + Item.Name; public string Action => Item.Pairing ? Lang.T("اقتران") : Lang.T("اتصال"); }
    public class SpaceRow : Notify { public StorageItem Item; internal Action Changed = () => { }; bool chosen; public bool Chosen { get => chosen; set { if (Item.CanDelete && Set(ref chosen, value)) Changed(); } } public bool Can => Item.CanDelete; public string Title => Item.Title; public string Folder => Item.Folder; public string Size => Format.Size(Item.Bytes); public string Note => Can ? Item.After : Item.InUse; public string Id => "space_" + Item.Id; }
    public class CheckRow { public ToolCheck Item; public string Name => Item.Name; public string Found => Item.Found; public bool HasFound => Found.Length > 0; public string Fix => Item.Fix; public bool Ok => Item.Ok; public bool Warn => !Item.Ok && Item.Optional; public bool Bad => !Item.Ok && !Item.Optional; public string Mark => Ok ? "✓" : Warn ? "!" : "✕"; public bool HasFix => !Ok; }

    /// <summary>The pages for Flutter versions, devices, disk space and other computers.</summary>
    public class EnvironmentModel : Notify
    {
        readonly SdkModel owner; readonly Shell shell; readonly string avds, home; readonly VersionManager versions; readonly Profiles profiles; readonly ProjectFixer fixer; CancellationTokenSource stop, logging;
        public EnvironmentModel(SdkModel owner, Shell shell = null, string home = null, string cache = null) { this.owner = owner; this.shell = shell; this.home = home; avds = home == null ? null : Path.Combine(home, ".android", "avd"); profiles = new Profiles(); versions = new VersionManager(shell, cache, profiles); fixer = new ProjectFixer(); }
        Adb Adb => new(owner.SdkPath, shell); Emulators Emulators => new(owner.SdkPath, shell, avds);

        bool busy; string log = ""; public bool Busy { get => busy; private set { if (Set(ref busy, value)) Raise(nameof(Idle)); } } public bool Idle => !busy; public string Log { get => log; private set { if (Set(ref log, value)) Raise(nameof(HasLog)); } } public bool HasLog => log.Length > 0;

        /// <summary>Every action runs alone, and says why it did not work.</summary>
        async Task Run(Func<CancellationToken, Task> work)
        {
            if (busy) return; Busy = true; stop = new();
            try { await work(stop.Token); }
            catch (OperationCanceledException) { owner.Toasted(Lang.T("أُلغيت العملية.")); }
            catch (Exception e) when (e is UserException or IOException or UnauthorizedAccessException or ArgumentException) { await owner.Explain(Lang.T("لم تنجح العملية"), e.Message); }
            finally { Busy = false; }
        }
        public void Cancel() { stop?.Cancel(); StopLog(); }
        public Task Open(int page) { return page switch { 7 => LoadVersions(), 8 => LoadDevices(), 10 => LoadChecks(), _ => Task.CompletedTask }; }
        public void Translate() { Raise(""); Fill(shown); SpaceChanged(); if (missing != null) ShowMissing(); Again(); }
        /// <summary>Some texts were made with the data, so it is read again.</summary>
        async void Again() { if (HasSpace) await Measure(); if (checks.Count > 0) await LoadChecks(); if (devices.Count + emulators.Count > 0 || HasDevicesNote) await LoadDevices(); }

        // ---- Flutter versions ----

        List<VersionRow> rows = new(); List<FlutterVersion> shown = new(); List<string> releases = new(); string wanted = "";
        public List<VersionRow> VersionRows { get => rows; private set => Set(ref rows, value); } public List<string> Releases { get => releases; private set => Set(ref releases, value); } public string Wanted { get => wanted; set => Set(ref wanted, value ?? ""); }
        void Fill(List<FlutterVersion> list) { shown = list; VersionRows = list.Select(v => new VersionRow { Item = v }).ToList(); }
        async Task LoadVersions() { Fill(await Task.Run(() => versions.List())); if (releases.Count == 0 && shell == null) Releases = (await Machine.LoadReleases(false, CancellationToken.None)).Where(r => r.Channel == "stable").Select(r => r.Version).Distinct().Take(30).ToList(); }
        public Task InstallVersion() { return Run(async ct => { Log = ""; var lines = new List<string>(); var v = await versions.Install(Wanted, l => owner.OnWindow(() => { lines.Add(l); Log = string.Join("\n", lines.TakeLast(200)); }), ct); Fill(await Task.Run(() => versions.List())); Wanted = ""; owner.Toasted(Lang.T("ثُبّت ") + "Flutter " + v.Name); }); }
        public Task DeleteVersion(VersionRow r) { return Run(async ct => { var size = await Task.Run(() => Disk.Size(r.Root, ct).Bytes, ct); if (!await owner.Confirm(Lang.T("حذف هذا الإصدار؟"), r.Name + "\n" + r.Root + "\n" + Format.Size(size), Lang.T("حذف"))) return; await Task.Run(() => versions.Remove(r.Item.Name)); Fill(await Task.Run(() => versions.List())); }); }

        public Task Pin(VersionRow r)
        {
            return Run(async ct =>
            {
                var project = await owner.PickFolder(Lang.T("اختر مجلد المشروع")); if (project == null) return; var plan = versions.Pin(project, r.Item.Name); if (plan.Files.Count == 0) { owner.Toasted(Lang.T("المشروع يستخدم هذا الإصدار.")); return; }
                if (!await owner.Confirm(Lang.T("كتابة ‎.fvmrc في المشروع؟"), project + "\n\n" + string.Join("\n", plan.Files[0].Diff().Select(l => "\u200E" + l)) + "\n\n" + Lang.T("تُحفظ نسخة، ويمكن التراجع من Project Doctor."), Lang.T("كتابة"))) return;
                fixer.Apply(plan); owner.Toasted(Lang.T("يستخدم المشروع الآن ") + r.Name);
            });
        }

        // ---- Devices and emulators ----

        List<DeviceRow> devices = new(); List<AvdRow> emulators = new(); List<NearbyRow> nearby = new(); List<string> images = new(); string address = "", code = "", avdName = "", image; string model = "medium_phone", devicesNote = "";
        public List<DeviceRow> Devices { get => devices; private set => Set(ref devices, value); } public List<AvdRow> Avds { get => emulators; private set => Set(ref emulators, value); } public List<NearbyRow> Nearby { get => nearby; private set => Set(ref nearby, value); } public string DevicesNote { get => devicesNote; private set { if (Set(ref devicesNote, value)) Raise(nameof(HasDevicesNote)); } } public bool HasDevicesNote => devicesNote.Length > 0;
        public string Address { get => address; set => Set(ref address, value ?? ""); } public string Code { get => code; set => Set(ref code, value ?? ""); } public string AvdName { get => avdName; set => Set(ref avdName, value ?? ""); } public List<string> Images { get => images; private set => Set(ref images, value); } public string Image { get => image; set => Set(ref image, value); } public string[] Models => FlutterEnvironment.Emulators.Models; public string Model { get => model; set => Set(ref model, value); }

        async Task Show(CancellationToken ct)
        {
            var adb = Adb; var found = new List<Device>(); var note = "";
            if (!adb.Installed) note = Lang.T("platform-tools غير مثبتة. ثبّتها من صفحة ANDROID FLUTTER."); else try { found = await adb.Devices(ct); if (found.Count == 0) note = Lang.T("لا يوجد جهاز متصل. صِل هاتفًا وفعّل USB debugging، أو شغّل محاكيًا."); } catch (UserException e) { note = e.Message; }
            var list = await Task.Run(() => Emulators.List(found), ct); Devices = found.Select(d => new DeviceRow { Item = d }).ToList(); Avds = list.Select(a => new AvdRow { Item = a }).ToList(); DevicesNote = note;
            Images = await Task.Run(() => Emulators.Images().Select(p => p.Path).ToList(), ct); if (image == null || !images.Contains(image)) Image = images.FirstOrDefault(); if (logDevice == null || devices.All(d => d.Serial != logDevice.Serial)) LogDevice = devices.FirstOrDefault(d => d.Ready); else LogDevice = devices.First(d => d.Serial == logDevice.Serial);
        }
        public Task LoadDevices() { return Run(Show); }
        public Task Search() { return Run(async ct => { Nearby = (await Adb.Nearby(ct)).Select(n => new NearbyRow { Item = n }).ToList(); if (nearby.Count == 0) owner.Toasted(Lang.T("لم يظهر هاتف. افتح Wireless debugging على الهاتف، ويجب أن يكون على الشبكة نفسها.")); }); }
        public Task UseNearby(NearbyRow r) { Address = r.Item.Address; return r.Item.Pairing ? Task.CompletedTask : Connect(); }
        public Task Pair() { return Run(async ct => { await Adb.Pair(Address, Code, ct); Code = ""; owner.Toasted(Lang.T("تم الاقتران. اكتب الآن العنوان الذي يظهر في صفحة Wireless debugging واضغط اتصال.")); await Show(ct); }); }
        public Task Connect() { return Run(async ct => { await Adb.Connect(Address, ct); owner.Toasted(Lang.T("متصل.")); await Show(ct); }); }
        public Task Disconnect(DeviceRow r) { return Run(async ct => { await Adb.Disconnect(r.Serial, ct); await Show(ct); }); }
        public Task Unplug(DeviceRow r) { return Run(async ct => { var a = await Adb.Unplug(r.Serial, ct); owner.Toasted(Lang.T("متصل بلا سلك: ") + a + Lang.T(". يمكنك فصل السلك.")); await Show(ct); }); }
        public Task RestartAdb() { return Run(async ct => { await Adb.Restart(ct); await Show(ct); }); }

        public Task Start(AvdRow r, bool cold) { return Run(async ct => { Emulators.Start(r.Item.Name, cold); owner.Toasted(Lang.T("بدأ المحاكي. قد يحتاج دقيقة.")); await Emulators.Wait(r.Item.Name, Adb, ct); await Show(ct); }); }
        public Task Stop(AvdRow r) { return Run(async ct => { await Emulators.Stop(r.Item.Serial, ct); for (var i = 0; i < 20 && (await Adb.Devices(ct)).Any(d => d.Avd == r.Item.Name); i++) await Task.Delay(500, ct); await Show(ct); }); }
        public Task CreateAvd() { return Run(async ct => { var java = await Task.Run(() => Machine.Detect(null).Jdks.Where(j => j.Major >= 17).OrderBy(j => j.Major).FirstOrDefault()?.Path); await Emulators.Create((AvdName ?? "").Trim(), Image, Model, java, ct); AvdName = ""; await Show(ct); }); }
        public Task DeleteAvd(AvdRow r) { return Run(async ct => { var w = await Task.Run(() => Emulators.Weigh(r.Item.Name)); if (!await owner.Confirm(Lang.T("حذف المحاكي؟"), r.Title + "\n" + w.Folder + "\n" + Format.Size(w.Bytes) + "\n\n" + Lang.T("تُحذف تطبيقاته وبياناته نهائيًا."), Lang.T("حذف"))) return; var on = Adb.Installed ? await Adb.Devices(ct) : new(); await Task.Run(() => Emulators.Delete(r.Item.Name, on)); await Show(ct); }); }

        // ---- Logcat ----

        DeviceRow logDevice; int level = 1; string logApp = "", logFind = ""; public ObservableCollection<LogLine> Lines { get; } = new();
        public DeviceRow LogDevice { get => logDevice; set => Set(ref logDevice, value); } public string[] LevelNames => new[] { "Verbose", "Debug", "Info", "Warning", "Error" }; public int Level { get => level; set { if (value >= 0) Set(ref level, value); } } public string LogApp { get => logApp; set => Set(ref logApp, value ?? ""); } public string LogFind { get => logFind; set => Set(ref logFind, value ?? ""); }
        public bool Logging => logging != null; public bool NotLogging => logging == null;
        public async Task StartLog()
        {
            if (logging != null) return; if (logDevice == null) { owner.Toasted(Lang.T("لا يوجد جهاز متصل.")); return; }
            var mine = logging = new(); Raise(nameof(Logging), nameof(NotLogging)); Lines.Clear(); var waiting = new List<LogLine>(); var planned = false;
            // A phone writes hundreds of lines in a second, so the window gets them in groups.
            void Show() { List<LogLine> now; lock (waiting) { now = waiting.TakeLast(1000).ToList(); waiting.Clear(); planned = false; } if (logging != mine) return; foreach (var x in now) Lines.Add(x); while (Lines.Count > 3000) Lines.RemoveAt(0); }
            void Add(LogLine l) { lock (waiting) { waiting.Add(l); if (planned) return; planned = true; } Task.Delay(150).ContinueWith(_ => owner.OnWindow(Show)); }
            try { await Adb.Logcat(logDevice.Serial, new LogFilter { Level = LogFilter.Levels.Substring(level, 1), Package = LogApp.Trim(), Text = LogFind.Trim() }, Add, mine.Token); }
            catch (OperationCanceledException) { } catch (UserException e) { await owner.Explain(Lang.T("توقف السجل"), e.Message); }
            Show(); if (logging == mine) { logging = null; Raise(nameof(Logging), nameof(NotLogging)); }
        }
        public void StopLog() { var l = logging; logging = null; l?.Cancel(); Raise(nameof(Logging), nameof(NotLogging)); }
        public void ClearLog() { Lines.Clear(); }

        // ---- Disk space ----

        List<SpaceRow> space = new(); string spaceText = "", projects = ""; public List<SpaceRow> Space { get => space; private set { if (Set(ref space, value)) Raise(nameof(HasSpace)); } } public bool HasSpace => space.Count > 0; public string SpaceText { get => spaceText; private set => Set(ref spaceText, value); } public bool CanClean => space.Any(s => s.Chosen);
        readonly List<string> added = new(); public string SpaceProjects { get => projects; private set => Set(ref projects, value); }
        IEnumerable<string> Projects() { return added.Concat(profiles.Load().Select(p => p.Project)).Where(Directory.Exists).Distinct(Os.PathComparer); }
        Storage Storage() { return new(owner.SdkPath, Emulators, versions, Projects, home); }
        void SpaceChanged() { var chosen = space.Where(s => s.Chosen).ToList(); SpaceText = space.Count == 0 ? "" : Lang.T("المجموع: ") + Format.Size(space.Sum(s => s.Item.Bytes)) + (chosen.Count > 0 ? "   •   " + Lang.T("المحدد: ") + Format.Size(chosen.Sum(s => s.Item.Bytes)) : ""); Raise(nameof(CanClean)); }
        void Fill(List<StorageItem> list) { Space = list.Select(i => new SpaceRow { Item = i, Changed = SpaceChanged }).ToList(); SpaceChanged(); }
        public Task Measure() { return Run(async ct => { SpaceText = Lang.T("جارٍ الحساب..."); Fill(await Task.Run(() => Storage().Scan(null, ct), ct)); }); }
        public async Task AddProject() { var p = await owner.PickFolder(Lang.T("اختر مجلد المشروع")); if (p == null) return; if (!File.Exists(Path.Combine(p, "pubspec.yaml"))) { await owner.Explain(Lang.T("لم تنجح العملية"), Lang.T("هذا ليس مجلد مشروع Flutter: لا يوجد pubspec.yaml.")); return; } if (!added.Contains(p, Os.PathComparer)) added.Add(p); SpaceProjects = string.Join(", ", added.Select(Path.GetFileName)); await Measure(); }
        public Task Clean()
        {
            return Run(async ct =>
            {
                var chosen = space.Where(s => s.Chosen).Select(s => s.Item).ToList(); if (chosen.Count == 0) return;
                var text = string.Join("\n\n", chosen.Take(12).Select(i => i.Title + "   " + Format.Size(i.Bytes) + "   " + i.Files + Lang.T(" ملف") + "\n\u200E" + i.Folder + (i.After.Length > 0 ? "\n" + i.After : ""))) + (chosen.Count > 12 ? "\n\n+ " + (chosen.Count - 12) : "");
                if (!await owner.Confirm(Lang.T("حذف ") + Format.Size(chosen.Sum(i => i.Bytes)) + Lang.T("؟"), text + "\n\n" + Lang.T("لا يمكن التراجع."), Lang.T("حذف"))) return;
                var (freed, problems) = await Task.Run(() => Storage().Clean(chosen, null, ct), ct); Fill(await Task.Run(() => Storage().Scan(null, ct), ct));
                if (problems.Count > 0) await owner.Explain(Lang.T("حُذف: ") + Format.Size(freed), string.Join("\n", problems)); else owner.Toasted(Lang.T("حُذف: ") + Format.Size(freed));
            });
        }

        // ---- This system, and other computers ----

        List<CheckRow> checks = new(); string checkTitle = "", missingText = ""; EnvironmentFile missing; public List<CheckRow> Checks { get => checks; private set => Set(ref checks, value); } public string CheckTitle { get => checkTitle; private set => Set(ref checkTitle, value); }
        public string MissingText { get => missingText; private set { if (Set(ref missingText, value)) Raise(nameof(HasMissing), nameof(CanInstallMissing)); } } public bool HasMissing => missingText.Length > 0; public bool CanInstallMissing => missing != null && missing.Packages.Count > 0;
        public Task LoadChecks() { return Run(async ct => { var t = new Toolchains(shell); CheckTitle = Lang.T("ما يحتاجه البناء على هذا النظام: ") + t.Target; Checks = (await t.Run(ct)).Select(c => new CheckRow { Item = c }).ToList(); }); }
        EnvironmentFile Here() { return EnvironmentFile.Read(owner.SdkPath, versions, Emulators, Machine.Detect(null).Jdks); }
        public Task Export() { return Run(async ct => { var f = await owner.SaveFile("flutter-environment.json"); if (f == null) return; await Task.Run(() => Here().Save(f), ct); owner.Toasted(Lang.T("حُفظت البيئة في ") + f); }); }
        public Task Import() { return Run(async ct => { var f = await owner.PickFile(Lang.T("اختر ملف البيئة")); if (f == null) return; missing = await Task.Run(() => EnvironmentFile.Load(f).Missing(Here()), ct); ShowMissing(); }); }
        void ShowMissing()
        {
            var lines = new List<string>(); void Add(string title, IEnumerable<string> list) { var l = list.ToList(); if (l.Count > 0) lines.Add(title + "\n" + string.Join("\n", l.Select(x => "  \u200E" + x))); }
            Add("Flutter", missing.FlutterVersions.Concat(missing.Flutter.Length > 0 ? new[] { missing.Flutter } : Array.Empty<string>()).Distinct()); Add("JDK", missing.Jdks.Select(j => "JDK " + j)); Add(Lang.T("حزم Android"), missing.Packages); Add(Lang.T("المنصات"), missing.Platforms.Select(p => p.Key + ": " + (p.Value ? "on" : "off"))); Add(Lang.T("المحاكيات"), missing.Emulators.Select(a => a.Name + "   " + a.Image));
            MissingText = missing.Nothing ? Lang.T("هذا الجهاز فيه كل ما في الملف.") : Lang.T("ينقص هذا الجهاز:") + "\n\n" + string.Join("\n\n", lines); Raise(nameof(CanInstallMissing));
        }
        public Task InstallMissing() { return missing == null ? Task.CompletedTask : owner.InstallPaths(missing.Packages); }
    }
}
