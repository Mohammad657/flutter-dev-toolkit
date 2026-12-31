using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ProjectDoctor;
using SdkManager;

namespace FlutterEnvironment
{
    /// <summary>One folder that can be deleted, and what that costs.</summary>
    public class StorageItem
    {
        public string Id = "", Title = "", Folder = "", After = ""; public long Bytes; public int Files; public DateTime Used;
        /// <summary>Something uses it now, so it is only shown.</summary>
        public string InUse = "";
        public bool CanDelete => InUse.Length == 0;
    }

    /// <summary>Finds what Flutter, Gradle and Android keep on the disk. Reading changes nothing, and only folders that were shown can be deleted.</summary>
    public class Storage
    {
        readonly string sdk, home; readonly Emulators emulators; readonly VersionManager versions; readonly Func<IEnumerable<string>> projects;
        /// <summary>home: the folder of the user. The tests use a pretend one.</summary>
        public Storage(string sdk, Emulators emulators, VersionManager versions, Func<IEnumerable<string>> projects = null, string home = null) { this.sdk = sdk; this.emulators = emulators; this.versions = versions; this.projects = projects ?? (() => Array.Empty<string>()); this.home = home; }

        string Home => home ?? Os.Home;
        string Env(string name, string usual) { var v = home == null ? Environment.GetEnvironmentVariable(name) : null; return string.IsNullOrWhiteSpace(v) ? usual : v; }

        /// <summary>The biggest first.</summary>
        public async Task<List<StorageItem>> Scan(Action<string> now, CancellationToken ct)
        {
            var list = new List<StorageItem>(); var gradle = Env("GRADLE_USER_HOME", Path.Combine(Home, ".gradle"));
            void Add(string id, string title, string folder, string after, string use = "") { if (Directory.Exists(folder)) list.Add(new StorageItem { Id = id, Title = title, Folder = Path.GetFullPath(folder), After = after, InUse = use }); }
            var again = Lang.T("يُنزَّل من جديد عند الحاجة.");

            var used = UsedGradle();
            foreach (var d in Folders(Path.Combine(gradle, "wrapper", "dists")).Where(d => Path.GetFileName(d).StartsWith("gradle-"))) { var v = Path.GetFileName(d); Add("gradle-dist:" + v, "Gradle " + v.Substring(7), d, again, used.TryGetValue(v, out var p) ? Lang.T("يستخدمه المشروع ") + p : ""); }
            foreach (var d in Folders(Path.Combine(gradle, "caches")).Where(d => char.IsDigit(Path.GetFileName(d)[0]))) Add("gradle-cache:" + Path.GetFileName(d), Lang.T("ذاكرة Gradle للإصدار ") + Path.GetFileName(d), d, Lang.T("يكون البناء التالي أبطأ مرة واحدة."));
            Add("gradle-modules", Lang.T("مكتبات Gradle المنزّلة"), Path.Combine(gradle, "caches", "modules-2"), again); Add("gradle-build-cache", Lang.T("نتائج بناء Gradle"), Path.Combine(gradle, "caches", "build-cache-1"), Lang.T("يكون البناء التالي أبطأ مرة واحدة.")); Add("gradle-daemon", Lang.T("سجلات Gradle"), Path.Combine(gradle, "daemon"), "");
            var pub = Env("PUB_CACHE", Os.Windows ? Path.Combine(home == null ? Os.Local : Path.Combine(home, "local"), "Pub", "Cache") : Path.Combine(Home, ".pub-cache"));
            Add("pub", Lang.T("حزم Dart وFlutter المنزّلة"), Path.Combine(pub, "hosted"), Lang.T("يحتاج كل مشروع flutter pub get من جديد.")); Add("pub-git", Lang.T("حزم Dart من Git"), Path.Combine(pub, "git"), Lang.T("يحتاج كل مشروع flutter pub get من جديد."));
            Add("android-cache", Lang.T("ذاكرة Android"), Path.Combine(Home, ".android", "cache"), again);
            if (home != null || Os.Mac) { Add("xcode-derived", "Xcode DerivedData", Path.Combine(Home, "Library", "Developer", "Xcode", "DerivedData"), Lang.T("يكون البناء التالي أبطأ مرة واحدة.")); Add("cocoapods", "CocoaPods", Path.Combine(Home, "Library", "Caches", "CocoaPods"), again); }

            var avds = emulators.List();
            foreach (var i in emulators.Images()) { var user = avds.FirstOrDefault(a => a.Image == i.Path); Add("image:" + i.Path, i.Path, i.Directory, again, user == null ? "" : Lang.T("يستخدمها المحاكي ") + user.Title); }
            var ndks = new Sdk(sdk).Scan().Where(p => p.Path.StartsWith("ndk;")).ToList(); var needs = versions.List().Select(v => FlutterSdk.Read(v.Root, "")?.Needs?.Ndk).Where(x => !string.IsNullOrEmpty(x)).ToHashSet();
            foreach (var n in ndks) { var v = n.Path.Substring(4); Add("ndk:" + v, "NDK " + v, n.Directory, again, needs.Contains(v) ? Lang.T("يحتاجه Flutter المثبت") : ""); }
            foreach (var v in versions.List().Where(v => v.Managed)) Add("flutter:" + v.Name, "Flutter " + v.Name, v.Root, again, v.Projects.Count > 0 ? Lang.T("يستخدمه المشروع ") + v.Projects[0] : v.Default ? Lang.T("هو Flutter الأساسي") : "");
            foreach (var p in Projects()) foreach (var (name, id) in new[] { ("build", "build"), (".dart_tool", "dart-tool"), ("android/.gradle", "project-gradle"), ("ios/Pods", "pods") }) Add(id + ":" + p, Path.GetFileName(p) + "/" + name, Os.Join(p, name), Lang.T("يُنشأ من جديد عند البناء."));

            // Together, because most of the time is waiting for the disk.
            await Parallel.ForEachAsync(list, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct }, (i, c) => { now?.Invoke(i.Title); (i.Bytes, i.Files) = Disk.Size(i.Folder, c); try { i.Used = Directory.GetLastWriteTime(i.Folder); } catch (IOException) { } return ValueTask.CompletedTask; }).ConfigureAwait(false);
            return list.Where(i => i.Bytes > 0).OrderByDescending(i => i.Bytes).ToList();
        }

        IEnumerable<string> Projects() { return projects().Select(p => Os.Trim(Path.GetFullPath(p))).Where(p => File.Exists(Path.Combine(p, "pubspec.yaml"))).Distinct(Os.PathComparer); }

        /// <summary>The Gradle folders that the known projects need, with the name of a project.</summary>
        Dictionary<string, string> UsedGradle()
        {
            var result = new Dictionary<string, string>();
            foreach (var p in Projects())
                try { var f = Os.Join(p, "android/gradle/wrapper/gradle-wrapper.properties"); if (File.Exists(f)) { var m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(f), @"distributionUrl=.*/(gradle-[^/]+)\.zip"); if (m.Success) result[m.Groups[1].Value] = Path.GetFileName(p); } } catch (IOException) { }
            return result;
        }

        static IEnumerable<string> Folders(string d) { return Directory.Exists(d) ? Directory.GetDirectories(d) : Array.Empty<string>(); }

        /// <summary>The biggest things in it, so that the user sees what goes.</summary>
        public static List<(string Name, long Bytes)> Inside(StorageItem i, CancellationToken ct = default)
        {
            try { return new DirectoryInfo(i.Folder).EnumerateFileSystemInfos().Select(f => (f.Name, f.Attributes.HasFlag(FileAttributes.ReparsePoint) ? 0 : f is DirectoryInfo ? Disk.Size(f.FullName, ct).Bytes : ((FileInfo)f).Length)).OrderByDescending(x => x.Item2).Take(12).ToList(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return new(); }
        }

        /// <summary>Deletes folders that the user has seen and chosen. Looks again before that, because a project or an emulator can use one of them by now.</summary>
        public async Task<(long Freed, List<string> Problems)> Clean(IEnumerable<StorageItem> chosen, Action<string> now, CancellationToken ct)
        {
            long freed = 0; var problems = new List<string>(); var current = (await Scan(null, ct).ConfigureAwait(false)).ToDictionary(i => i.Id);
            foreach (var i in chosen)
            {
                ct.ThrowIfCancellationRequested();
                if (!current.TryGetValue(i.Id, out var is_) || !string.Equals(is_.Folder, i.Folder, Os.PathCase)) { problems.Add(i.Title + ": " + Lang.T("لم يعد موجودًا")); continue; }
                if (!is_.CanDelete) { problems.Add(i.Title + ": " + is_.InUse); continue; }
                now?.Invoke(i.Title);
                try { await Task.Run(() => Disk.Delete(i.Folder), ct).ConfigureAwait(false); freed += is_.Bytes; }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { freed += is_.Bytes - Disk.Size(i.Folder).Bytes; problems.Add(i.Title + ": " + Lang.T("حُذف جزء منه فقط. أغلق البرامج التي تستخدمه. ") + e.Message); }
            }
            return (freed, problems);
        }
    }
}
