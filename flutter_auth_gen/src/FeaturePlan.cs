using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace FlutterAuthGen
{
    /// <summary>The files that one or more requests create and change. Nothing is on the disk before <see cref="Apply"/>.</summary>
    public class FeaturePlan
    {
        public string Root, Summary;
        /// <summary>The code that opens each new page.</summary>
        public readonly List<string> Routes = new List<string>();
        public string Route { get { return Routes.Count == 0 ? null : string.Join("\n", Routes); } }
        public readonly SortedDictionary<string, string> Created = new SortedDictionary<string, string>(StringComparer.Ordinal);
        public readonly SortedDictionary<string, string> Changed = new SortedDictionary<string, string>(StringComparer.Ordinal);
        public readonly List<string> Notes = new List<string>();
        readonly Dictionary<string, string> texts = new Dictionary<string, string>();
        readonly Dictionary<string, byte[]> seen = new Dictionary<string, byte[]>();
        FeatureChange change;
        internal readonly Dictionary<string, Link> Links = new Dictionary<string, Link>();
        /// <summary>Work that needs to know every request.</summary>
        internal readonly List<Action> Later = new List<Action>();

        /// <summary>True after the files were written, also when a check failed or was cancelled.</summary>
        public bool Written { get; private set; }

        string style, models; bool offline;
        /// <summary>Changes may wait on the device until there is a connection.</summary>
        internal bool Offline { get { return Style.Length > 0 && offline; } }
        /// <summary>plain, json_serializable or freezed.</summary>
        internal string Models { get { if (Style.Length > 0) return models; return "plain"; } }
        /// <summary>How this app keeps its state: cubit, bloc or riverpod. Older apps of the generator say nothing and use Cubit.</summary>
        internal string Style
        {
            get
            {
                if (style != null) return style;
                object v; var file = Full("flutter_dev_toolkit.json"); var d = File.Exists(file) ? Analyzer.Parse(File.ReadAllText(file), "flutter_dev_toolkit.json") as Dictionary<string, object> : null;
                style = d != null && d.TryGetValue("State", out v) ? v as string ?? "" : UsesOnlyRiverpod() ? "riverpod" : "cubit";
                offline = d != null && d.TryGetValue("Offline", out v) && true.Equals(v);
                models = d != null && d.TryGetValue("Models", out v) ? v as string ?? "" : "plain"; if (!Generator.ModelKinds.Contains(models)) throw new InputException("flutter_dev_toolkit.json: Models: " + models);
                if (!StateStyle.All.Contains(style)) throw new InputException("flutter_dev_toolkit.json: State: " + style);
                return style;
            }
        }

        /// <summary>For a project that was not made here.</summary>
        bool UsesOnlyRiverpod() { var t = Read("pubspec.yaml"); return Regex.IsMatch(t, "^  flutter_riverpod:", RegexOptions.Multiline) && !Regex.IsMatch(t, "^  flutter_bloc:", RegexOptions.Multiline); }

        // ---- The project as it will be. Each request sees what the ones before it add. ----

        internal string Full(string path) { return Path.Combine(Root, path.Replace('/', Path.DirectorySeparatorChar)); }
        internal bool Exists(string path) { return Created.ContainsKey(path) || File.Exists(Full(path)); }

        /// <summary>With "\n" at the end of the lines, whatever the file has.</summary>
        internal string Read(string path)
        {
            string t; if (texts.TryGetValue(path, out t)) return t;
            seen[path] = File.ReadAllBytes(Full(path));
            return texts[path] = File.ReadAllText(Full(path)).Replace("\r\n", "\n");
        }

        internal void Edit(string path, Func<string, string> edit)
        {
            var old = Read(path); var now = edit(old);
            if (now == old) return;
            texts[path] = now;
            if (Created.ContainsKey(path)) Created[path] = now; else Changed[path] = Windows(path) ? now.Replace("\n", "\r\n") : now;
        }

        /// <summary>Adds a package that the new code needs. "pub get" runs after writing.</summary>
        internal void Package(string name, string version)
        {
            Edit("pubspec.yaml", t =>
            {
                var m = Regex.Match(t, @"^dependencies:[ \t]*\n", RegexOptions.Multiline); if (!m.Success) throw new InputException(Lang.T("لم أجد dependencies في pubspec.yaml."));
                if (Regex.IsMatch(t, "^  " + name + ":", RegexOptions.Multiline)) return t;
                Notes.Add(Lang.T("حزمة جديدة من pub.dev: ") + name + " " + version); return t.Insert(m.Index + m.Length, "  " + name + ": " + version + "\n");
            });
        }

        bool Windows(string path) { return File.ReadAllText(Full(path)).Contains("\r\n"); }

        internal void Create(string path, string text)
        {
            if (Exists(path)) throw new InputException(Lang.T("الملف موجود، ولن أكتب فوقه: ") + path);
            Created[path] = texts[path] = text.TrimEnd() + "\n";
        }

        /// <summary>The Dart files under a folder, with the new ones.</summary>
        internal List<string> Dart(string folder)
        {
            var disk = Directory.Exists(Full(folder)) ? Directory.GetFiles(Full(folder), "*.dart", SearchOption.AllDirectories).Select(f => f.Substring(Full("").TrimEnd(Path.DirectorySeparatorChar).Length + 1).Replace('\\', '/')) : new string[0];
            return disk.Concat(Created.Keys.Where(f => f.StartsWith(folder + "/") && f.EndsWith(".dart"))).Distinct().OrderBy(f => f, StringComparer.Ordinal).ToList();
        }

        internal List<string> Features()
        {
            var dir = Full("lib/features");
            return (Directory.Exists(dir) ? Directory.GetDirectories(dir).Select(Path.GetFileName) : new string[0]).Concat(Created.Keys.Where(f => f.StartsWith("lib/features/")).Select(f => f.Split('/')[2])).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
        }

        // ---- What will change ----

        /// <summary>Every file in the form of "git diff". Formatting after writing can still move lines.</summary>
        public string Diff() { return string.Concat(Created.Keys.Concat(Changed.Keys).OrderBy(x => x, StringComparer.Ordinal).Select(Diff)); }

        public string Diff(string path)
        {
            string text; if (Created.TryGetValue(path, out text)) return "--- /dev/null\n+++ b/" + path + "\n" + LineDiff.Text("", text);
            return "--- a/" + path + "\n+++ b/" + path + "\n" + LineDiff.Text(new UTF8Encoding(false).GetString(seen[path]).TrimStart('\uFEFF').Replace("\r\n", "\n"), Changed[path].Replace("\r\n", "\n"));
        }

        // ---- Writing ----

        /// <summary>Writes the files, then formats and checks. Returns true when every check passed.</summary>
        public bool Apply(string flutter, Action<string> log, Runner runner)
        {
            foreach (var f in Changed.Keys) if (!File.Exists(Full(f)) || !File.ReadAllBytes(Full(f)).SequenceEqual(seen[f])) throw new InputException(Lang.T("تغيّر هذا الملف بعد المعاينة، فلم أكتب شيئًا. أعد المحاولة: ") + f);
            foreach (var f in Created.Keys) if (File.Exists(Full(f))) throw new InputException(Lang.T("الملف موجود، ولن أكتب فوقه: ") + f);
            try { change = FeatureChange.Save(this); }
            catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; throw new InputException(Lang.T("تعذّر حفظ نسخة للتراجع، فلم يتغير المشروع: ") + e.Message); }
            var done = new List<string>();
            try
            {
                foreach (var f in Created)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Full(f.Key)));
                    using (var s = new FileStream(Full(f.Key), FileMode.CreateNew)) { done.Add(f.Key); var b = new UTF8Encoding(false).GetBytes(f.Value); s.Write(b, 0, b.Length); }
                    log("+ " + f.Key);
                }
                foreach (var f in Changed) { done.Add(f.Key); File.WriteAllText(Full(f.Key), f.Value, new UTF8Encoding(false)); log("~ " + f.Key); }
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                change.Restore(done);
                throw new InputException(Lang.T("تعذّرت الكتابة، وأعدت كل شيء كما كان: ") + e.Message);
            }
            Written = true;
            try
            {
                if (string.IsNullOrWhiteSpace(flutter) || !File.Exists(flutter)) { log(Lang.T("لم أجد Flutter، فلم يُفحص الكود. حدّد مساره في صفحة المشروع.")); return false; }
                if (Changed.ContainsKey("pubspec.yaml") && runner.Run(flutter, "pub get", Root) != 0) { log(Lang.T("✗ لم تُنزَّل الحزم الجديدة. تحقق من الاتصال ثم شغّل flutter pub get.")); return false; }
                var made = Made().Count > 0;
                var dart = Path.Combine(Path.GetDirectoryName(flutter), Os.Script("dart"));
                if (made && runner.Run(dart, "run build_runner build", Root) != 0) { log(Lang.T("✗ لم يكتب build_runner الملفات المولّدة، راجع السجل أعلاه.")); return false; }
                if (File.Exists(dart)) foreach (var part in Parts(Created.Keys.Concat(Changed.Keys).Where(p => p.EndsWith(".dart")))) runner.Run(dart, "format " + part, Root);
                change.Remember();
                var analyzed = runner.Run(flutter, "analyze", Root) == 0;
                log(analyzed ? Lang.T("✓ flutter analyze بلا مشاكل") : Lang.T("✗ flutter analyze أظهر ملاحظات، راجعها أعلاه"));
                var tests = Created.Keys.Where(p => p.EndsWith("_test.dart")).ToList();
                var tested = true; foreach (var part in Parts(tests)) if (runner.Run(flutter, "test " + part, Root) != 0) tested = false;
                if (tests.Count > 0) log(tested ? Lang.T("✓ نجح اختبار الطلب") : Lang.T("✗ فشل اختبار الطلب، راجعه أعلاه"));
                return analyzed && tested;
            }
            finally { change.Remember(); }
        }

        /// <summary>The files that build_runner makes from the new ones.</summary>
        internal List<string> Made() { return Created.SelectMany(f => Regex.Matches(f.Value, @"^part '([\w.]+)';", RegexOptions.Multiline).Cast<Match>().Select(m => f.Key.Substring(0, f.Key.LastIndexOf('/') + 1) + m.Groups[1].Value)).ToList(); }

        /// <summary>A command on Windows can only have about 8000 characters.</summary>
        static IEnumerable<string> Parts(IEnumerable<string> files)
        {
            var b = new StringBuilder();
            foreach (var f in files) { if (b.Length + f.Length > 6000) { yield return b.ToString(); b.Clear(); } b.Append(b.Length > 0 ? " " : "").Append('"' + f + '"'); }
            if (b.Length > 0) yield return b.ToString();
        }

        /// <summary>Puts everything back, unless a file was edited in the meantime.</summary>
        public void Undo() { change.Undo(false); Written = false; }
    }

    /// <summary>One addition to a project with a copy of what was there, so that it can be undone after the tool was closed.</summary>
    public class FeatureChange
    {
        public class Item { public string Path = "", Copy = "", Hash = ""; /// <summary>Written by build_runner, so there is nothing of the user in it.</summary>
            public bool Made; }
        public string Project = "", Time = "", Title = "";
        public List<Item> Files = new List<Item>();
        string home;
        const int Keep = 30;

        public static string Folder { get { return Path.Combine(Os.Local, "FlutterDevToolkit", "features"); } }
        static string Of(string root)
        {
            var full = Os.Trim(Path.GetFullPath(root)); var key = Os.Windows ? full.ToUpperInvariant() : full;
            using (var h = SHA256.Create()) return Path.Combine(Folder, Regex.Replace(Path.GetFileName(full), @"[^\w.-]", "_") + "-" + Hex(h.ComputeHash(Encoding.UTF8.GetBytes(key))).Substring(0, 10));
        }
        static string Hex(byte[] b) { return string.Concat(b.Select(x => x.ToString("x2"))); }
        static string HashOf(byte[] b) { using (var h = SHA256.Create()) return Hex(h.ComputeHash(b)); }
        string Full(string path) { return Path.Combine(Project, path.Replace('/', Path.DirectorySeparatorChar)); }

        /// <summary>Before the project changes, so that an interrupted addition can be undone too.</summary>
        internal static FeatureChange Save(FeaturePlan plan)
        {
            var now = DateTime.Now; var c = new FeatureChange { Project = Path.GetFullPath(plan.Root), Time = now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), Title = plan.Summary.Split('\n')[0].Trim() };
            var parent = Of(plan.Root); var name = now.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture);
            c.home = Path.Combine(parent, name); for (var i = 2; Directory.Exists(c.home); i++) c.home = Path.Combine(parent, name + "-" + i);
            Directory.CreateDirectory(c.home); var utf = new UTF8Encoding(false);
            foreach (var f in plan.Created) c.Files.Add(new Item { Path = f.Key, Hash = HashOf(utf.GetBytes(f.Value)) });
            foreach (var f in plan.Changed) { var copy = c.Files.Count + ".bak"; File.Copy(plan.Full(f.Key), Path.Combine(c.home, copy)); c.Files.Add(new Item { Path = f.Key, Copy = copy, Hash = HashOf(utf.GetBytes(f.Value)) }); }
            foreach (var f in plan.Made()) c.Files.Add(new Item { Path = f, Made = true });
            // "pub get" changes these too.
            if (plan.Changed.ContainsKey("pubspec.yaml")) foreach (var f in new[] { "pubspec.lock", "macos/Flutter/GeneratedPluginRegistrant.swift", "windows/flutter/generated_plugin_registrant.cc", "windows/flutter/generated_plugins.cmake", "linux/flutter/generated_plugin_registrant.cc", "linux/flutter/generated_plugins.cmake" })
                if (File.Exists(plan.Full(f))) { var copy = c.Files.Count + ".bak"; File.Copy(plan.Full(f), Path.Combine(c.home, copy)); c.Files.Add(new Item { Path = f, Copy = copy, Hash = HashOf(File.ReadAllBytes(plan.Full(f))) }); }
            c.Store();
            foreach (var old in Directory.GetDirectories(parent).OrderByDescending(x => x, StringComparer.Ordinal).Skip(Keep)) try { Directory.Delete(old, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return c;
        }

        void Store()
        {
            var file = Path.Combine(home, "change.json"); File.WriteAllText(file + ".new", new JavaScriptSerializer().Serialize(this), new UTF8Encoding(false));
            if (File.Exists(file)) File.Replace(file + ".new", file, null); else File.Move(file + ".new", file);
        }

        /// <summary>After formatting the files are different from the plan.</summary>
        internal void Remember() { foreach (var f in Files) if (File.Exists(Full(f.Path))) f.Hash = HashOf(File.ReadAllBytes(Full(f.Path))); Store(); }

        /// <summary>The additions to a project that can be undone, the newest first.</summary>
        public static List<FeatureChange> For(string root)
        {
            var result = new List<FeatureChange>(); if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root) || !Directory.Exists(Of(root))) return result;
            foreach (var d in Directory.GetDirectories(Of(root)).OrderByDescending(x => x, StringComparer.Ordinal))
            {
                var file = Path.Combine(d, "change.json"); if (!File.Exists(file)) continue;
                try { var c = new JavaScriptSerializer().Deserialize<FeatureChange>(File.ReadAllText(file)); if (c == null || c.Files.Any(f => !Safe(f.Path) || f.Copy.Length > 0 && !Regex.IsMatch(f.Copy, @"\A\d+\.bak\z"))) continue; c.Project = Path.GetFullPath(root); c.home = d; result.Add(c); }
                catch (ArgumentException) { } catch (InvalidOperationException) { }
            }
            return result;
        }

        static bool Safe(string path) { return path.Length > 0 && !Path.IsPathRooted(path) && !path.Contains(":") && !path.Split('/', '\\').Contains(".."); }

        /// <summary>Puts everything back. A file that was edited since then stops it, unless force is set.</summary>
        public void Undo(bool force)
        {
            var edited = Files.Where(f => !f.Made).Where(f => !File.Exists(Full(f.Path)) || HashOf(File.ReadAllBytes(Full(f.Path))) != f.Hash).Select(f => f.Path).ToList();
            if (edited.Count > 0 && !force) throw new InputException(Lang.T("لم أتراجع، لأن هذه الملفات تغيّرت بعد الإضافة:\n") + string.Join("\n", edited));
            Restore(Files.Select(f => f.Path).ToList());
        }

        internal void Restore(List<string> paths)
        {
            foreach (var f in Files.Where(f => paths.Contains(f.Path)))
            {
                if (f.Copy.Length > 0) { Directory.CreateDirectory(Path.GetDirectoryName(Full(f.Path))); File.WriteAllBytes(Full(f.Path), File.ReadAllBytes(Path.Combine(home, f.Copy))); continue; }
                if (File.Exists(Full(f.Path))) File.Delete(Full(f.Path));
                for (var d = Path.GetDirectoryName(Full(f.Path)); d.Length > Project.Length; d = Path.GetDirectoryName(d)) { if (!Directory.Exists(d)) continue; if (Directory.EnumerateFileSystemEntries(d).Any()) break; Directory.Delete(d); }
            }
            Directory.Delete(home, true);
            var parent = Path.GetDirectoryName(home); if (!Directory.EnumerateFileSystemEntries(parent).Any()) Directory.Delete(parent);
        }
    }

    /// <summary>The lines that differ between two texts, with three lines around them.</summary>
    public static class LineDiff
    {
        public static string Text(string before, string after)
        {
            var a = Lines(before); var b = Lines(after); int start = 0, end = 0;
            while (start < a.Length && start < b.Length && a[start] == b[start]) start++;
            while (end < a.Length - start && end < b.Length - start && a[a.Length - 1 - end] == b[b.Length - 1 - end]) end++;
            int n = a.Length - start - end, m = b.Length - start - end;
            // The longest common part of what is left. Code files are small enough for the simple way.
            var ops = new List<string>(); ops.AddRange(a.Take(start).Select(x => " " + x));
            if ((long)n * m > 25000000) { ops.AddRange(a.Skip(start).Take(n).Select(x => "-" + x)); ops.AddRange(b.Skip(start).Take(m).Select(x => "+" + x)); }
            else
            {
                var same = new int[n + 1, m + 1];
                for (var i = n - 1; i >= 0; i--) for (var j = m - 1; j >= 0; j--) same[i, j] = a[start + i] == b[start + j] ? same[i + 1, j + 1] + 1 : Math.Max(same[i + 1, j], same[i, j + 1]);
                for (int i = 0, j = 0; i < n || j < m;)
                {
                    if (i < n && j < m && a[start + i] == b[start + j]) { ops.Add(" " + a[start + i]); i++; j++; }
                    else if (i < n && (j == m || same[i + 1, j] >= same[i, j + 1])) ops.Add("-" + a[start + i++]);
                    else ops.Add("+" + b[start + j++]);
                }
            }
            ops.AddRange(a.Skip(a.Length - end).Select(x => " " + x));
            return Hunks(ops);
        }

        static string[] Lines(string s) { if (s.Length == 0) return new string[0]; return (s.EndsWith("\n") ? s.Substring(0, s.Length - 1) : s).Split('\n'); }

        static string Hunks(List<string> ops)
        {
            var result = new StringBuilder(); int old = 1, now = 1;
            for (var i = 0; i < ops.Count;)
            {
                var next = i; while (next < ops.Count && ops[next][0] == ' ') next++;
                if (next == ops.Count) break;
                var from = Math.Max(i, next - 3); old += from - i; now += from - i;
                var to = next; for (var quiet = 0; to < ops.Count && quiet <= 6; to++) quiet = ops[to][0] == ' ' ? quiet + 1 : 0;
                var last = to; while (ops[last - 1][0] == ' ') last--; to = Math.Min(ops.Count, last + 3);
                var part = ops.GetRange(from, to - from); int left = part.Count(x => x[0] != '+'), right = part.Count(x => x[0] != '-');
                result.Append("@@ -" + (left == 0 ? old - 1 : old) + "," + left + " +" + (right == 0 ? now - 1 : now) + "," + right + " @@\n");
                foreach (var x in part) result.Append(x + "\n");
                old += left; now += right; i = to;
            }
            return result.ToString();
        }
    }
}
