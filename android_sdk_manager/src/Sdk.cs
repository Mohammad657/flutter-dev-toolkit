using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace SdkManager
{
    public class LicenseRequiredException : UserException
    {
        public readonly List<string> Ids;
        public LicenseRequiredException(IEnumerable<string> ids) : base(Lang.T("يجب قراءة الترخيص والموافقة عليه أولًا: ") + string.Join(Lang.T("، "), ids)) { Ids = ids.ToList(); }
    }

    /// <summary>One Android SDK folder.</summary>
    public class Sdk
    {
        public readonly string Root;
        string Temp { get { return Path.Combine(Root, ".temp"); } }

        public Sdk(string root) { Root = Os.Trim(Path.GetFullPath(root)); }

        /// <summary>The folder that Android Studio uses on this system.</summary>
        public static string DefaultPath { get { return Os.Windows ? Path.Combine(Folders.Local, "Android", "Sdk") : Os.Join(Os.Home, Os.Mac ? "Library/Android/sdk" : "Android/Sdk"); } }

        /// <summary>Folders on this computer that look like an SDK, the best guess first.</summary>
        public static List<string> Detect(string flutterSetting)
        {
            var c = new List<string> { flutterSetting };
            foreach (var n in new[] { "ANDROID_HOME", "ANDROID_SDK_ROOT" })
                foreach (var t in Os.Windows ? new[] { EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine } : new[] { EnvironmentVariableTarget.Process }) c.Add(Environment.GetEnvironmentVariable(n, t));
            c.Add(DefaultPath);
            if (Os.Windows)
            {
                c.Add(@"C:\Android\Sdk");
                c.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Android", "android-sdk"));
            }
            else c.AddRange(new[] { "/usr/local/lib/android/sdk", "/usr/lib/android-sdk", "/opt/android-sdk" });
            return c.Where(p => !string.IsNullOrWhiteSpace(p) && LooksLikeSdk(p)).Select(p => Os.Trim(Path.GetFullPath(p))).Distinct(Os.PathComparer).ToList();
        }

        public static bool LooksLikeSdk(string p)
        {
            try { return new[] { "platforms", "platform-tools", "cmdline-tools", "build-tools", "licenses" }.Any(d => Directory.Exists(Path.Combine(p, d))); }
            catch (ArgumentException) { return false; }
        }

        /// <summary>A warning for paths that break Android tools, or null.</summary>
        public static string PathProblem(string p)
        {
            if (p.Any(ch => ch > 127)) return Lang.T("المسار يحتوي حروفًا غير إنجليزية، وبعض أدوات Android وNDK تفشل معها. الأفضل مسار مثل C:\\Android\\Sdk").Replace(@"C:\Android\Sdk", Example);
            if (p.Contains(' ')) return Lang.T("المسار يحتوي مسافات، وNDK لا يدعمها. الأفضل مسار مثل C:\\Android\\Sdk").Replace(@"C:\Android\Sdk", Example);
            return null;
        }
        static string Example { get { return Os.Windows ? @"C:\Android\Sdk" : "/opt/android-sdk"; } }

        // ---- Installed packages ----

        public List<LocalPackage> Scan()
        {
            var result = new List<LocalPackage>();
            if (Directory.Exists(Root)) foreach (var d in SubFolders(Root)) Scan(d, 1, result);
            return result.GroupBy(p => p.Path).Select(g => g.First()).ToList();
        }

        static IEnumerable<string> SubFolders(string dir)
        {
            try { return Directory.GetDirectories(dir).Where(d => !Path.GetFileName(d).StartsWith(".")); }
            catch (IOException) { return new string[0]; }
            catch (UnauthorizedAccessException) { return new string[0]; }
        }

        void Scan(string dir, int depth, List<LocalPackage> result)
        {
            var p = Read(dir);
            if (p != null) { result.Add(p); return; }
            if (depth < 5) foreach (var d in SubFolders(dir)) Scan(d, depth + 1, result);
        }

        LocalPackage Read(string dir)
        {
            var path = dir.Substring(Root.Length + 1).Replace(Path.DirectorySeparatorChar, ';');
            var xml = Path.Combine(dir, "package.xml");
            if (File.Exists(xml))
            {
                try
                {
                    var p = XDocument.Load(xml).Root.Element("localPackage");
                    if (p != null) return new LocalPackage { Path = (string)p.Attribute("path") ?? path, Name = ((string)p.Element("display-name") ?? "").Trim(), Revision = Repository.ReadRevision(p.Element("revision")), Directory = dir };
                }
                catch (XmlException) { }
                catch (IOException) { }
            }
            var props = Path.Combine(dir, "source.properties");
            if (!File.Exists(props)) return null;
            try
            {
                var lines = File.ReadAllLines(props);
                Func<string, string> get = k => lines.Select(l => Regex.Match(l, "^\\s*" + Regex.Escape(k) + "\\s*=\\s*(.*?)\\s*$")).Where(m => m.Success).Select(m => m.Groups[1].Value).FirstOrDefault();
                var rev = Revision.Parse(get("Pkg.Revision"));
                return rev == null ? null : new LocalPackage { Path = path, Name = get("Pkg.Desc") ?? "", Revision = rev, Directory = dir };
            }
            catch (IOException) { return null; }
        }

        // ---- Licenses ----

        /// <summary>The value that Android tools store for an accepted license.</summary>
        public static string LicenseHash(string text)
        {
            text = text.Replace("\r\n", "\n");
            text = Regex.Replace(text, @"(?<=\s)[ \t]*", "");
            text = Regex.Replace(text, @"(?<!\n)\n(?!\n)", " ");
            text = Regex.Replace(text, " +", " ").Trim();
            using (var h = SHA1.Create()) return string.Concat(h.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
        }

        public bool IsAccepted(string id, string text)
        {
            var file = Path.Combine(Root, "licenses", id);
            return File.Exists(file) && File.ReadAllLines(file).Any(l => l.Trim().Equals(LicenseHash(text), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Call only after the user has read the license and pressed the accept button.</summary>
        public void Accept(string id, string text)
        {
            if (!Regex.IsMatch(id, @"\A[\w.-]+\z")) throw new UserException(Lang.T("اسم ترخيص غير صالح."));
            if (IsAccepted(id, text)) return;
            var file = Path.Combine(Root, "licenses", id);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.AppendAllText(file, "\n" + LicenseHash(text));
        }

        public void Withdraw(string id)
        {
            var file = Path.Combine(Root, "licenses", id);
            if (Regex.IsMatch(id, @"\A[\w.-]+\z") && File.Exists(file)) File.Delete(file);
        }

        public List<string> MissingLicenses(IEnumerable<RemotePackage> packages, Catalog catalog)
        {
            return packages.Where(p => p.LicenseId != null).Select(p => p.LicenseId).Distinct().Where(id => !catalog.Licenses.ContainsKey(id) || !IsAccepted(id, catalog.Licenses[id])).ToList();
        }

        // ---- Install and remove ----

        /// <summary>The packages that really need a download, with what they depend on.</summary>
        public List<RemotePackage> Plan(IEnumerable<RemotePackage> wanted, Catalog catalog)
        {
            var local = Scan().ToDictionary(p => p.Path);
            var plan = new List<RemotePackage>();
            Action<RemotePackage> add = null;
            add = p =>
            {
                LocalPackage l;
                if (plan.Any(x => x.Path == p.Path) || local.TryGetValue(p.Path, out l) && l.Revision.CompareTo(p.Revision) >= 0) return;
                foreach (var d in p.Dependencies)
                {
                    if (local.TryGetValue(d.Key, out l) && (d.Value == null || l.Revision.CompareTo(d.Value) >= 0)) continue;
                    var dep = catalog.Find(d.Key, false);
                    if (dep == null || d.Value != null && dep.Revision.CompareTo(d.Value) < 0) dep = catalog.Find(d.Key, true);
                    if (dep != null) add(dep);
                }
                plan.Add(p);
            };
            foreach (var p in wanted) add(p);
            return plan;
        }

        public async Task Install(RemotePackage p, Catalog catalog, Job job, CancellationToken ct)
        {
            var missing = MissingLicenses(new[] { p }, catalog);
            if (missing.Count > 0) throw new LicenseRequiredException(missing);
            job.FileName = p.FileName;
            job.Total = p.Size;
            Directory.CreateDirectory(Temp);
            // The archive and the unpacked files exist together for a while. Extract checks the exact size again.
            Files.CheckSpace(Root, p.Size * 3);
            var zip = Path.Combine(Temp, (p.Checksum ?? "") + "-" + p.FileName);
            job.State = JobState.Downloading;
            // A complete file of an earlier try is used again when its checksum is right.
            if (File.Exists(zip) && !await Task.Run(() => IsComplete(zip, p, job, ct), ct).ConfigureAwait(false)) File.Delete(zip);
            if (!File.Exists(zip)) await Http.Download(p.Url, zip, p.Checksum, p.ChecksumType, job, ct).ConfigureAwait(false);
            await Task.Run(() =>
            {
                job.State = JobState.Installing;
                var work = Path.Combine(Temp, "new-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                try
                {
                    Files.Extract(zip, work, job, ct);
                    // Archives hold one folder, and its content is the package.
                    var top = Directory.GetFileSystemEntries(work);
                    var content = top.Length == 1 && Directory.Exists(top[0]) ? top[0] : work;
                    WritePackageXml(p, catalog, content);
                    ct.ThrowIfCancellationRequested();
                    Files.Replace(content, FolderOf(p.Path), Temp);
                    File.Delete(zip);
                }
                finally { Files.TryDelete(work); CleanTemp(); }
            }, ct).ConfigureAwait(false);
        }

        static bool IsComplete(string zip, RemotePackage p, Job job, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(p.Checksum) || new FileInfo(zip).Length != p.Size) return false;
            job.Report(p.Size);
            job.State = JobState.Verifying;
            return Http.Hash(zip, p.ChecksumType, ct).Equals(p.Checksum, StringComparison.OrdinalIgnoreCase);
        }

        string FolderOf(string path)
        {
            if (path.Split(';').Any(s => s.Length == 0 || s == "." || s == ".." || s.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)) throw new UserException(Lang.T("مسار حزمة غير صالح: ") + path);
            return Path.Combine(Root, path.Replace(';', Path.DirectorySeparatorChar));
        }

        void WritePackageXml(RemotePackage p, Catalog catalog, string dir)
        {
            XNamespace ns = "http://schemas.android.com/repository/android/common/02";
            var root = new XElement(ns + "repository", new XAttribute(XNamespace.Xmlns + "ns2", ns.NamespaceName));
            // type-details refers to these prefixes in the value of xsi:type.
            foreach (var a in p.Xml.Document.Root.Attributes().Where(a => a.IsNamespaceDeclaration && a.Name.LocalName != "xmlns")) root.SetAttributeValue(a.Name, a.Value);
            if (p.LicenseId != null) root.Add(new XElement("license", new XAttribute("id", p.LicenseId), new XAttribute("type", "text"), catalog.Licenses[p.LicenseId]));
            var local = new XElement("localPackage", new XAttribute("path", p.Path), new XAttribute("obsolete", p.Obsolete ? "true" : "false"));
            foreach (var name in new[] { "type-details", "revision", "display-name", "uses-license", "dependencies" })
                foreach (var e in p.Xml.Elements(name)) local.Add(new XElement(e));
            root.Add(local);
            new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), root).Save(Path.Combine(dir, "package.xml"), SaveOptions.DisableFormatting);
        }

        public void Uninstall(LocalPackage p)
        {
            var dir = Path.GetFullPath(p.Directory);
            if (!dir.StartsWith(Root + Path.DirectorySeparatorChar, Os.PathCase)) throw new UserException(Lang.T("الحزمة خارج مجلد SDK."));
            var old = Path.Combine(Temp, "old-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Files.Move(dir, old);
            Files.TryDelete(old);
            // Remove parents that are now empty, such as platforms or system-images\android-36.
            for (var d = Path.GetDirectoryName(dir); d.Length > Root.Length && Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any(); d = Path.GetDirectoryName(d)) Directory.Delete(d);
            CleanTemp();
        }

        /// <summary>Deletes leftovers, but keeps partial downloads so that they can continue.</summary>
        void CleanTemp()
        {
            if (!Directory.Exists(Temp)) return;
            foreach (var d in Directory.GetDirectories(Temp, "old-*")) Files.TryDelete(d);
            try { if (!Directory.EnumerateFileSystemEntries(Temp).Any()) Directory.Delete(Temp); }
            catch (IOException) { }
        }
    }
}
