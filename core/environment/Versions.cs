using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ProjectDoctor;
using SdkManager;

namespace FlutterEnvironment
{
    public class FlutterVersion
    {
        public string Name = "", Root = "", Dart = "", Source = ""; /// <summary>In the folder of FVM, so this tool may delete it.</summary>
        public bool Managed; /// <summary>The one that a new terminal starts.</summary>
        public bool Default; /// <summary>Projects whose profile chose it.</summary>
        public List<string> Projects = new();
    }

    /// <summary>Several Flutter versions beside each other, in the folders of FVM (https://fvm.app). FVM itself is not needed, and both can be used together.</summary>
    public class VersionManager
    {
        public const string Source = "https://github.com/flutter/flutter.git";
        readonly Shell shell; readonly string cache, source; readonly Profiles profiles;
        public VersionManager(Shell shell = null, string cache = null, Profiles profiles = null, string source = Source) { this.shell = shell ?? new Shell(); this.cache = cache ?? new[] { Environment.GetEnvironmentVariable("FVM_CACHE_PATH"), Environment.GetEnvironmentVariable("FVM_HOME") }.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? Path.Combine(Os.Home, "fvm"); this.profiles = profiles ?? new Profiles(); this.source = source; }
        public string Folder => Path.Combine(cache, "versions");

        public List<FlutterVersion> List(IEnumerable<string> others = null)
        {
            var result = new List<FlutterVersion>(); var first = true;
            void Add(string root, bool usual) { var f = FlutterSdk.Read(root, ""); if (f == null || result.Any(x => string.Equals(x.Root, f.Root, Os.PathCase))) return; var managed = string.Equals(Path.GetDirectoryName(f.Root), Os.Real(Folder), Os.PathCase); result.Add(new FlutterVersion { Name = managed ? Path.GetFileName(f.Root) : f.Version.Length > 0 ? f.Version : "?", Root = f.Root, Dart = f.Dart, Managed = managed, Source = managed ? "FVM" : "PATH", Default = usual && first }); if (usual) first = false; }
            foreach (var f in others ?? Os.AllFlutter(true)) Add(Path.GetDirectoryName(Path.GetDirectoryName(f)), true);
            try { if (Directory.Exists(Folder)) foreach (var d in Directory.GetDirectories(Folder).Where(d => !Path.GetFileName(d).StartsWith('.')).OrderByDescending(d => Revision.Parse(Path.GetFileName(d)) ?? new Revision(new long[] { 0 }, 0))) Add(d, false); } catch (UnauthorizedAccessException) { }
            foreach (var p in profiles.Load().Where(p => p.Flutter.Length > 0)) { var v = result.FirstOrDefault(x => string.Equals(x.Root, Os.Trim(p.Flutter), Os.PathCase)); v?.Projects.Add(p.Project); }
            return result;
        }

        static string Name(string v) { v = (v ?? "").Trim(); if (!Regex.IsMatch(v, @"\A(\d+\.\d+\.\d+([+.-][\w.]+)*|stable|beta)\z")) throw new UserException(Lang.T("اكتب رقم إصدار مثل 3.35.0، أو stable أو beta.")); return v; }

        /// <summary>Downloads one version with Git, then the Dart SDK of it. A canceled download leaves nothing behind.</summary>
        public async Task<FlutterVersion> Install(string version, Action<string> line, CancellationToken ct)
        {
            version = Name(version); var to = Path.Combine(Folder, version); if (Directory.Exists(to)) throw new UserException(Lang.T("هذا الإصدار مثبت: ") + to);
            var git = Git() ?? throw new UserException(Lang.T("لم أجد Git، ويحتاجه Flutter. ثبّته من git-scm.com."));
            Directory.CreateDirectory(Folder); var part = Path.Combine(Folder, ".partial-" + version); Disk.Delete(part);
            try
            {
                var (code, _) = await shell.Run(git, new[] { "-c", "advice.detachedHead=false", "-c", "core.longpaths=true", "clone", "--progress", "--depth", "1", "--branch", version, source, part }, ct, 0, null, line).ConfigureAwait(false);
                if (code != 0) throw new UserException(Lang.T("لم يُنزَّل الإصدار. هل هو موجود؟ ") + version);
                Directory.Move(part, to);
            }
            catch { try { Disk.Delete(part); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } throw; }
            var program = Path.Combine(to, "bin", Os.Script("flutter"));
            var (first, _) = await shell.Run(program, new[] { "--version" }, ct, 0, null, line).ConfigureAwait(false);
            if (first != 0) throw new UserException(Lang.T("نُزّل Flutter لكنه لم يعمل. جرّب تشغيله من الطرفية: ") + program);
            return List(Array.Empty<string>()).First(v => v.Name == version);
        }

        string Git()
        {
            var found = shell.Find("git"); if (found != null || !Os.Windows) return found;
            return new[] { Environment.GetEnvironmentVariable("ProgramW6432") + @"\Git\cmd\git.exe", Os.Local + @"\Programs\Git\cmd\git.exe" }.FirstOrDefault(shell.Exists);
        }

        /// <summary>Only versions in the folder of FVM, and none that a project uses.</summary>
        public void Remove(string version)
        {
            var v = List(Array.Empty<string>()).FirstOrDefault(x => x.Managed && x.Name == version) ?? throw new UserException(Lang.T("هذا الإصدار ليس في مجلد FVM، ولن أحذفه: ") + version);
            if (v.Projects.Count > 0) throw new UserException(Lang.T("يستخدم هذا الإصدار مشروع: ") + string.Join(", ", v.Projects));
            Disk.Delete(v.Root);
        }

        /// <summary>The change in .fvmrc, which FVM and this tool read. Apply it with ProjectFixer, which keeps a copy for undo.</summary>
        public FixPlan Pin(string project, string version)
        {
            project = Os.Trim(Path.GetFullPath(project)); if (!File.Exists(Path.Combine(project, "pubspec.yaml"))) throw new UserException(Lang.T("هذا ليس مجلد مشروع Flutter: لا يوجد pubspec.yaml."));
            version = Name(version); var file = Path.Combine(project, ".fvmrc"); var before = File.Exists(file) ? File.ReadAllBytes(file) : null; var plan = new FixPlan { Project = project }; string text;
            if (before == null) text = "{\n  \"flutter\": \"" + version + "\"\n}\n";
            else
            {
                var old = File.ReadAllText(file); JsonNode json; try { json = JsonNode.Parse(old); } catch (JsonException) { throw new UserException(Lang.T("الملف ‎.fvmrc ليس JSON صحيحًا.")); }
                var now = json?["flutter"]?.GetValue<string>(); if (now == version) return plan; if (now == null) throw new UserException(Lang.T("لا يذكر الملف ‎.fvmrc إصدار flutter."));
                text = Regex.Replace(old, "(\"flutter\"\\s*:\\s*\")" + Regex.Escape(now) + "\"", m => m.Groups[1].Value + version + "\"");
            }
            plan.Files.Add(new FileChange { Name = ".fvmrc", Before = before, After = new UTF8Encoding(false).GetBytes(text) }); return plan;
        }
    }
}
