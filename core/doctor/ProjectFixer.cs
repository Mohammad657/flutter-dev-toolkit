using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using SdkManager;

namespace ProjectDoctor
{
    /// <summary>One value that would change, for example the version of Gradle.</summary>
    public record Edit(string Item, string File, int Line, string From, string To);

    /// <summary>One file before and after. Bytes are kept, so that encoding and line ends stay the same.</summary>
    public class FileChange
    {
        /// <summary>Before is null for a new file.</summary>
        public string Name; public byte[] Before, After;

        /// <summary>Changed lines with "-" and "+", with the line numbers of the old file.</summary>
        public List<string> Diff()
        {
            if (Before == null) return Text(After).Where(l => l.Length > 0).Select((l, i) => "+ " + (i + 1) + ": " + l.TrimEnd('\r')).ToList();
            string[] a = Text(Before), b = Text(After); var result = new List<string>();
            if (a.Length != b.Length) throw new InvalidOperationException("Edits keep the number of lines.");
            for (var i = 0; i < a.Length; i++) if (a[i] != b[i]) { result.Add("- " + (i + 1) + ": " + a[i].TrimEnd('\r')); result.Add("+ " + (i + 1) + ": " + b[i].TrimEnd('\r')); }
            return result;
        }
        static string[] Text(byte[] b) { return Encoding.UTF8.GetString(b).TrimStart('\uFEFF').Split('\n'); }
    }

    /// <summary>What can be changed in the project files, and what a person has to do.</summary>
    public class FixPlan
    {
        public string Project = "";
        public readonly List<Edit> Edits = new(); public readonly List<FileChange> Files = new();
        public readonly List<string> Notes = new();
    }

    public class Backup
    {
        public string Id { get; set; } = ""; public string Project { get; set; } = ""; public DateTime Time { get; set; }
        public List<Entry> Files { get; set; } = new();
        public class Entry { public string Name { get; set; } = ""; public string Copy { get; set; } = ""; public string Hash { get; set; } = ""; }
    }

    /// <summary>
    /// Suggests new versions for the project files. Planning reads only. Apply saves a copy first, and Undo puts it back.
    /// Only a version that is written as plain text is changed. A computed value is left to the person.
    /// </summary>
    public class ProjectFixer
    {
        readonly string folder;
        public ProjectFixer(string folder = null) { this.folder = folder ?? Path.Combine(Profiles.DefaultFolder, "backups"); }

        // ---- Plan ----

        static Revision Max(params Revision[] v) { return v.Where(x => x != null).OrderByDescending(x => x).FirstOrDefault(); }
        /// <summary>Gradle before 9 is called 8.7 and not 8.7.0.</summary>
        static string GradleName(Revision v) { var s = v.ToString(); return v.Major < 9 && Regex.IsMatch(s, @"^\d+\.\d+\.0$") ? s.Substring(0, s.Length - 2) : s; }
        static bool Bad(Report r, string id) { var i = r.Items.FirstOrDefault(x => x.Id == id); return i?.Status is Status.Warning or Status.Incompatible; }

        public static FixPlan Plan(Report r)
        {
            var p = r.Project; var plan = new FixPlan { Project = p.Root };
            Revision agp = Revision.Parse(p.Agp?.Value), gradle = Revision.Parse(p.Gradle?.Value), kotlin = Revision.Parse(p.Kotlin?.Value);
            Revision Limit(string name) { return r.Flutter?.Warn.GetValueOrDefault(name) ?? r.Flutter?.Error.GetValueOrDefault(name); }
            var compile = p.CompileSdk?.Value ?? (p.CompileSdk?.FromFlutter != null ? r.Flutter?.Needs?.CompileSdk : null);

            if (kotlin != null && Bad(r, "kotlin"))
            {
                var to = Max(kotlin, Limit("KGP"));
                if (to.CompareTo(kotlin) > 0 && Suggest(plan, "kotlin", p.Kotlin, to.ToString())) kotlin = to;
            }
            if (agp != null && (Bad(r, "agp") || !Versions.AtLeast(agp, Versions.FindKotlin(kotlin)?.MinAgp)))
            {
                var to = Max(agp, Limit("AGP"), compile == null ? null : Versions.AgpForApi(compile), Versions.FindKotlin(kotlin)?.MinAgp);
                if (Suggest(plan, "agp", p.Agp, to.ToString()))
                {
                    if (to.Major > agp.Major) plan.Notes.Add(string.Format(Lang.T("الانتقال من Android Gradle Plugin {0} إلى {1} تغيير كبير، وقد يحتاج تعديلات أخرى في ملفات البناء والإضافات."), agp, to));
                    agp = to;
                }
            }
            if (gradle != null)
            {
                var least = Versions.FindAgp(agp)?.Gradle; var forKotlin = Versions.FindKotlin(kotlin)?.MinGradle;
                var needed = Max(least, forKotlin); var to = Max(gradle, needed, Bad(r, "gradle") ? Limit("Gradle") : null);
                if (to.CompareTo(gradle) > 0)
                {
                    // The checksum belongs to the old file, and Gradle would refuse the new one.
                    var sum = ReadLines(p.Root, "android/gradle/wrapper/gradle-wrapper.properties").Any(l => l.TrimStart().StartsWith("distributionSha256Sum"));
                    if (sum) plan.Notes.Add(string.Format(Lang.T("يحفظ المشروع بصمة ملف Gradle، فيجب تغيير الإصدار إلى {0} مع بصمته معًا: {1}"), GradleName(to), "gradlew wrapper --gradle-version " + GradleName(to) + " --gradle-distribution-sha256-sum <sha256>"));
                    else Suggest(plan, "gradle", p.Gradle, GradleName(to));
                }
            }
            if (Bad(r, "target-sdk") && p.CompileSdk?.Value != null && p.TargetSdk?.Value != null) Suggest(plan, "compile-sdk", p.CompileSdk, p.TargetSdk.Value);
            if (Bad(r, "min-sdk") && p.MinSdk?.Value != null && Limit("MinSdk") is { } min && Revision.Parse(p.MinSdk.Value).CompareTo(min) < 0) Suggest(plan, "min-sdk", p.MinSdk, min.ToString());
            // What is left is what the new versions need. The old ones may ask for a JDK or a package that nobody needs afterwards.
            if (plan.Edits.Count > 0) r = Doctor.After(r, plan.Edits);
            foreach (var id in new[] { "flutter", "jdk", "toolchain", "java-target", "profile", "project-path" })
                foreach (var i in r.Items.Where(x => x.Id == id && x.Status >= Status.Warning)) plan.Notes.AddRange(i.Fixes.Select(f => i.Title + ": " + f));
            foreach (var i in r.Items.Where(x => x.Status == Status.Missing)) plan.Notes.AddRange(i.Commands.Select(c => i.Title + ": " + c));
            Build(plan);
            return plan;
        }

        static string[] ReadLines(string root, string name) { var f = Os.Join(root, name); return File.Exists(f) ? File.ReadAllLines(f) : Array.Empty<string>(); }

        /// <summary>False when the value is not written exactly once on its line.</summary>
        static bool Suggest(FixPlan plan, string item, Setting s, string to)
        {
            if (s?.Value == null || s.Line < 1 || to == s.Value) return false;
            var lines = ReadLines(plan.Project, s.File);
            if (s.Line > lines.Length || Token(s.Value).Matches(lines[s.Line - 1]).Count != 1)
            {
                plan.Notes.Add(string.Format(Lang.T("غيّر الإصدار بنفسك إلى {0} في {1}، لأنه غير مكتوب كنص بسيط."), to, s.Place));
                return false;
            }
            plan.Edits.Add(new Edit(item, s.File, s.Line, s.Value, to));
            return true;
        }

        static Regex Token(string value) { return new Regex(@"(?<![\d.])" + Regex.Escape(value) + @"(?!\.?\d)"); }

        static void Build(FixPlan plan)
        {
            foreach (var group in plan.Edits.GroupBy(e => e.File))
            {
                var before = File.ReadAllBytes(Os.Join(plan.Project, group.Key));
                // Latin-1 keeps every byte, and versions are plain ASCII in every encoding that Gradle reads here.
                var lines = Encoding.Latin1.GetString(before).Split('\n');
                foreach (var e in group) lines[e.Line - 1] = Token(e.From).Replace(lines[e.Line - 1], e.To, 1);
                plan.Files.Add(new FileChange { Name = group.Key, Before = before, After = Encoding.Latin1.GetBytes(string.Join("\n", lines)) });
            }
        }

        // ---- Apply and undo ----

        static string Hash(byte[] b) { return Convert.ToHexString(SHA256.HashData(b)); }
        string Folder(string project) { return Path.Combine(folder, Profiles.Id(project)); }

        public Backup Apply(FixPlan plan)
        {
            if (plan.Files.Count == 0) throw new UserException(Lang.T("لا يوجد تغيير يمكن تطبيقه على الملفات."));
            foreach (var f in plan.Files) if (f.Before == null ? File.Exists(Os.Join(plan.Project, f.Name)) : !File.ReadAllBytes(Os.Join(plan.Project, f.Name)).SequenceEqual(f.Before)) throw new UserException(Lang.T("تغيّر الملف بعد عرض الفرق. أعد الفحص أولًا: ") + f.Name);
            var time = DateTime.UtcNow;
            var b = new Backup { Id = time.ToString("yyyyMMdd-HHmmssfff"), Project = plan.Project, Time = time };
            var home = Path.Combine(Folder(plan.Project), b.Id);
            for (var i = 0; i < plan.Files.Count; i++)
            {
                var entry = new Backup.Entry { Name = plan.Files[i].Name, Copy = plan.Files[i].Before == null ? "" : i + ".bak", Hash = Hash(plan.Files[i].After) };
                if (entry.Copy.Length > 0) Profiles.Atomic(Path.Combine(home, entry.Copy), plan.Files[i].Before); b.Files.Add(entry);
            }
            // The list is written before the project changes, so an interrupted run can be undone too.
            Profiles.Atomic(Path.Combine(home, "backup.json"), new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(b, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping })));
            var done = new List<FileChange>();
            try { foreach (var f in plan.Files) { File.WriteAllBytes(Os.Join(plan.Project, f.Name), f.After); done.Add(f); } }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                foreach (var f in done) if (f.Before == null) File.Delete(Os.Join(plan.Project, f.Name)); else File.WriteAllBytes(Os.Join(plan.Project, f.Name), f.Before);
                Files.TryDelete(home);
                throw new UserException(Lang.T("تعذّرت الكتابة، وأُعيدت الملفات كما كانت: ") + e.Message, e);
            }
            return b;
        }

        /// <summary>The changes that can be undone, the newest first.</summary>
        public List<Backup> Backups(string project)
        {
            if (!Directory.Exists(Folder(project))) return new();
            return Directory.GetDirectories(Folder(project)).Select(d => Path.Combine(d, "backup.json")).Where(File.Exists).Select(f => JsonSerializer.Deserialize<Backup>(File.ReadAllText(f))).OrderByDescending(b => b.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>Puts the files of the newest change back. A file that was edited since then stops the undo, unless force is set.</summary>
        public Backup Undo(string project, bool force = false)
        {
            var b = Backups(project).FirstOrDefault() ?? throw new UserException(Lang.T("لا يوجد تغيير محفوظ لهذا المشروع."));
            var home = Path.Combine(Folder(project), b.Id);
            var files = b.Files.Select(e => (Path: Os.Join(Os.Trim(Path.GetFullPath(project)), e.Name), e.Hash, Old: e.Copy.Length == 0 ? null : File.ReadAllBytes(Path.Combine(home, e.Copy)))).ToList();
            foreach (var f in files)
            {
                var now = File.Exists(f.Path) ? File.ReadAllBytes(f.Path) : null;
                if (!force && (now == null ? f.Old != null : Hash(now) != f.Hash && (f.Old == null || !now.SequenceEqual(f.Old)))) throw new UserException(Lang.T("عُدّل الملف بعد الإصلاح، ولن أكتب فوق تعديلك: ") + f.Path);
            }
            foreach (var f in files) { if (f.Old == null) { File.Delete(f.Path); continue; } Directory.CreateDirectory(Path.GetDirectoryName(f.Path)); File.WriteAllBytes(f.Path, f.Old); }
            Files.TryDelete(home);
            return b;
        }
    }
}
