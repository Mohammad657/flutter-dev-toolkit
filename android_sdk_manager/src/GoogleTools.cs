using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace SdkManager
{
    public class ToolPackage { public string Path, Version, Name; }

    public class ToolListing
    {
        public List<ToolPackage> Installed = new List<ToolPackage>(), Available = new List<ToolPackage>(), Updates = new List<ToolPackage>();
    }

    /// <summary>
    /// The alternative engine: Google's own programs. Old sdkmanager versions print tables with "|",
    /// while Android CLI, also behind the sdkmanager name since version 24, prints aligned columns and "/" in paths.
    /// </summary>
    public class GoogleTools
    {
        readonly string sdkRoot;
        public GoogleTools(string sdkRoot) { this.sdkRoot = sdkRoot; }

        /// <summary>The program to use, or null when Command-line Tools are missing.</summary>
        public string Find()
        {
            var dir = Path.Combine(sdkRoot, "cmdline-tools");
            var bins = new List<string> { Path.Combine(dir, "latest", "bin") };
            if (Directory.Exists(dir)) bins.AddRange(Directory.GetDirectories(dir).OrderByDescending(d => Revision.Parse(Path.GetFileName(d))).Select(d => Path.Combine(d, "bin")));
            foreach (var b in bins)
                foreach (var n in new[] { Os.Program("android"), Os.Script("sdkmanager") })
                    if (File.Exists(Path.Combine(b, n))) return Path.Combine(b, n);
            return null;
        }

        string Require()
        {
            var t = Find();
            if (t == null) throw new UserException(Lang.T("Android Command-line Tools غير مثبتة في هذا المسار. ثبّتها أولًا من صفحة ANDROID FLUTTER."));
            return t;
        }

        static bool IsCli(string tool) { return Path.GetFileNameWithoutExtension(tool).Equals("android", StringComparison.OrdinalIgnoreCase); }
        string SdkArg(string tool) { return (IsCli(tool) ? "--sdk" : "--sdk_root") + "=\"" + sdkRoot + "\""; }

        public ToolListing List(bool previews, CancellationToken ct)
        {
            var tool = Require();
            var output = new List<string>();
            var args = IsCli(tool) ? SdkArg(tool) + " sdk list --all" + (previews ? " --beta --canary" : "") : SdkArg(tool) + " --list" + (previews ? " --channel=3" : "");
            var code = Proc.Run(tool, args, null, output.Add, ct);
            if (code != 0) throw new UserException(Lang.T("فشلت قراءة القائمة من أداة Google (الرمز ") + code + "). " + LastError(output));
            return Parse(string.Join("\n", output));
        }

        static string LastError(List<string> output) { return output.LastOrDefault(l => Regex.IsMatch(l, "error|exception|failed|unsupported", RegexOptions.IgnoreCase)) ?? output.LastOrDefault() ?? ""; }

        public static ToolListing Parse(string text)
        {
            var result = new ToolListing();
            List<ToolPackage> into = null;
            var sections = 0;
            foreach (var raw in text.Replace("\r", "\n").Split('\n'))
            {
                var line = raw.TrimEnd();
                var head = Regex.Match(line, @"^\s*(Installed packages|Available packages|Available updates)\s*:", RegexOptions.IgnoreCase);
                if (head.Success)
                {
                    sections++;
                    var h = head.Groups[1].Value.ToLowerInvariant();
                    into = h[0] == 'i' ? result.Installed : h.EndsWith("updates") ? result.Updates : result.Available;
                    continue;
                }
                if (into == null || line.Trim().Length == 0) continue;
                string[] c;
                if (line.Contains("|")) c = line.Split('|').Select(x => x.Trim()).ToArray();
                else
                {
                    var m = Regex.Match(line, @"^\s+(\S+)\s{2,}(\S+)(?:\s{2,}(.*))?$");
                    if (!m.Success) continue;
                    c = new[] { m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value };
                }
                if (c.Length < 2 || c[0] == "Path" || c[0] == "ID" || c[0].StartsWith("---") || !Regex.IsMatch(c[0], @"^[a-z][\w.-]*([;/][\w.-]+)*$")) continue;
                // In the updates table the third column is the new version.
                into.Add(new ToolPackage { Path = c[0].Replace('/', ';'), Version = into == result.Updates && c.Length > 2 ? c[2] : c[1], Name = into == result.Updates || c.Length < 3 ? "" : c[2] });
            }
            if (sections == 0) throw new UserException(Lang.T("لم أتعرف على تنسيق مخرجات أداة Google. القائمة لم تُقرأ. استخدم محرك المستودع الرسمي."));
            if (result.Available.Count == 0 && result.Installed.Count == 0 && !Regex.IsMatch(text, "no installed packages", RegexOptions.IgnoreCase)) throw new UserException(Lang.T("أعادت أداة Google قائمة فارغة. القائمة لم تُقرأ بنجاح."));
            return result;
        }

        /// <summary>Joins the list of the tool with the repository, which knows sizes and licenses.</summary>
        public static List<PackageItem> Join(ToolListing list, Catalog catalog, List<LocalPackage> disk)
        {
            var local = disk.ToDictionary(p => p.Path);
            return list.Available.Concat(list.Installed).Select(p => p.Path).Distinct().Select(path =>
            {
                var a = list.Available.FirstOrDefault(p => p.Path == path);
                LocalPackage l;
                local.TryGetValue(path, out l);
                RemotePackage r = null;
                if (a != null)
                {
                    var rev = Revision.Parse(a.Version);
                    r = catalog.Packages.FirstOrDefault(x => x.Path == path && x.Revision.CompareTo(rev) == 0) ?? new RemotePackage { Path = path, Name = a.Name, Revision = rev ?? new Revision(new long[] { 0 }, 0) };
                }
                return new PackageItem { Path = path, Local = l, Remote = r };
            }).Where(i => i.Local != null || i.Remote != null).OrderBy(i => i.Category).ThenByDescending(i => i.Path, StringComparer.Ordinal).ToList();
        }

        /// <summary>Android CLI never asks about licenses, so this checks that the user accepted them in the app.</summary>
        public void Install(RemotePackage p, Catalog catalog, Job job, Action<string> log, CancellationToken ct)
        {
            if (p.LicenseId == null && p.Url == null) throw new UserException(Lang.T("ترخيص هذه الحزمة غير معروف في المستودع الرسمي، فلن تُثبّت: ") + p.Path);
            var missing = new Sdk(sdkRoot).MissingLicenses(new[] { p }, catalog);
            if (missing.Count > 0) throw new LicenseRequiredException(missing);
            Change(p.Path, false, job, log, ct);
        }
        public void Uninstall(string path, Job job, Action<string> log, CancellationToken ct) { Change(path, true, job, log, ct); }

        void Change(string path, bool remove, Job job, Action<string> log, CancellationToken ct)
        {
            if (!Regex.IsMatch(path, @"\A[\w.;-]+\z")) throw new UserException(Lang.T("مسار حزمة غير صالح: ") + path);
            var tool = Require();
            string copy = null;
            try
            {
                var home = Path.GetDirectoryName(Path.GetDirectoryName(tool));
                if (path.StartsWith("cmdline-tools"))
                {
                    // Windows does not let a running program replace its own files, so a copy does the work.
                    copy = Path.Combine(Path.GetTempPath(), "sdkm-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                    CopyFolder(home, copy, ct);
                    tool = Path.Combine(copy, "bin", Path.GetFileName(tool));
                }
                job.Overall = true;
                job.State = remove ? JobState.Installing : JobState.Downloading;
                var id = IsCli(tool) ? path.Replace(';', '/') : path;
                var args = IsCli(tool) ? SdkArg(tool) + " sdk " + (remove ? "remove " : "install ") + "\"" + id + "\"" : SdkArg(tool) + (remove ? " --uninstall" : "") + " \"" + id + "\"";
                var output = new List<string>();
                // "n": a license question of an old sdkmanager is never answered with yes from here.
                var code = Proc.Run(tool, args, null, l => { output.Add(l); var p = Percent(l); if (p >= 0) job.ReportPercent(p); else log(l); }, ct, "n\n");
                if (code != 0) throw new UserException(Lang.T("فشلت أداة Google (الرمز ") + code + "). " + LastError(output));
                var exists = new Sdk(sdkRoot).Scan().Any(p => p.Path == path);
                if (exists == remove) throw new UserException(Lang.T("انتهت أداة Google دون تنفيذ العملية. ") + LastError(output));
            }
            finally { if (copy != null) Files.TryDelete(copy); }
        }

        /// <summary>Reads "[====   ] 45% Unzipping...", or -1.</summary>
        public static double Percent(string line)
        {
            var m = Regex.Match(line, @"(?<![\d.])(\d{1,3})(?:\.\d+)?\s?%");
            return m.Success ? Math.Min(100, int.Parse(m.Groups[1].Value)) : -1;
        }

        static void CopyFolder(string from, string to, CancellationToken ct)
        {
            Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(from)) { ct.ThrowIfCancellationRequested(); File.Copy(f, Path.Combine(to, Path.GetFileName(f))); }
            foreach (var d in Directory.GetDirectories(from)) CopyFolder(d, Path.Combine(to, Path.GetFileName(d)), ct);
        }
    }
}
