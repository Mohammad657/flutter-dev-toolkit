using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace SdkManager
{
    public class JdkInfo
    {
        public string Path { get; set; }
        public string Version { get; set; }
        public string Vendor { get; set; }
        public int Major { get { var m = Regex.Match(Version ?? "", @"^(?:1\.)?(\d+)"); return m.Success ? int.Parse(m.Groups[1].Value) : 0; } }
        public string Title { get { return "JDK " + Major + "  •  " + Version; } }
    }

    public class JdkRelease
    {
        public int Major { get; set; }
        public string Version { get; set; }
        public string Url, Sha256, FileName;
        public long Size { get; set; }
        public JdkInfo Installed { get; set; }
        public string Title { get { return "Temurin " + Major; } }
        public string Detail { get { return Version + "  •  " + Format.Size(Size); } }
    }

    public class JdkManager
    {
        const string Api = "https://api.adoptium.net/v3/";
        public static readonly int[] Wanted = { 17, 21, 25 };
        public const int Recommended = 21;
        readonly string root, api;

        public JdkManager(string root, string api = Api) { this.root = root; this.api = api; }

        public string FolderFor(int major) { return Path.Combine(root, "temurin-" + major); }

        /// <summary>Reads a JDK folder. Null when it is not a complete JDK (a JRE has no javac).</summary>
        public static JdkInfo Read(string dir)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dir)) return null;
                dir = Os.Trim(Path.GetFullPath(dir.Trim().Trim('"')));
                // On macOS the JDK is inside a bundle.
                var inside = Path.Combine(dir, "Contents", "Home");
                if (Os.Mac && Directory.Exists(inside)) dir = inside;
                if (!File.Exists(Path.Combine(dir, "bin", Os.Program("javac")))) return null;
                var info = new JdkInfo { Path = dir, Version = "", Vendor = "" };
                var release = Path.Combine(dir, "release");
                if (File.Exists(release))
                {
                    var text = File.ReadAllText(release);
                    info.Version = Regex.Match(text, "(?m)^JAVA_VERSION=\"?([^\"\r\n]+)").Groups[1].Value;
                    info.Vendor = Regex.Match(text, "(?m)^IMPLEMENTOR=\"?([^\"\r\n]+)").Groups[1].Value;
                }
                if (info.Version.Length == 0)
                {
                    var output = "";
                    Proc.Run(Path.Combine(dir, "bin", Os.Program("java")), "-version", null, l => output += l + "\n", CancellationToken.None);
                    info.Version = Regex.Match(output, "version \"([^\"]+)").Groups[1].Value;
                }
                return info.Version.Length == 0 ? null : info;
            }
            catch (ArgumentException) { return null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (NotSupportedException) { return null; }
        }

        public List<JdkInfo> Detect(IEnumerable<string> extra)
        {
            var c = new List<string>(extra);
            var parents = new List<string> { root, Path.Combine(Os.Home, ".jdks") };
            if (Os.Windows) FindOnWindows(c, parents);
            else
            {
                c.Add(Environment.GetEnvironmentVariable("JAVA_HOME"));
                parents.AddRange(new[] { "/usr/lib/jvm", "/Library/Java/JavaVirtualMachines", Os.Home + "/Library/Java/JavaVirtualMachines", Os.Home + "/.sdkman/candidates/java" });
                c.AddRange(new[] { "/opt/android-studio/jbr", Os.Home + "/android-studio/jbr", "/Applications/Android Studio.app/Contents/jbr" });
            }
            foreach (var parent in parents) if (Directory.Exists(parent)) try { c.AddRange(Directory.GetDirectories(parent)); } catch (UnauthorizedAccessException) { }
            // Linux has several names for the same folder.
            return c.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => Read(Os.Real(p))).Where(j => j != null && Path.GetFileName(j.Path) != "latest").GroupBy(j => j.Path, Os.PathComparer).Select(g => g.First()).OrderByDescending(j => j.Major).ToList();
        }

        static void FindOnWindows(List<string> c, List<string> parents)
        {
            foreach (var t in new[] { EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine }) c.Add(Environment.GetEnvironmentVariable("JAVA_HOME", t));
            var programs = Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var local = Folders.Local;
            parents.AddRange(new[] { programs + @"\Java", programs + @"\Eclipse Adoptium", programs + @"\Microsoft", programs + @"\Zulu", programs + @"\Amazon Corretto", programs + @"\BellSoft", local + @"\Programs\Eclipse Adoptium" });
            c.Add(programs + @"\Android\Android Studio\jbr");
            foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
                using (var h = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
                using (var k = h.OpenSubKey(@"SOFTWARE\JavaSoft\JDK"))
                    if (k != null) foreach (var n in k.GetSubKeyNames()) using (var v = k.OpenSubKey(n)) c.Add(v.GetValue("JavaHome") as string);
        }

        public async Task<List<JdkRelease>> Releases(CancellationToken ct)
        {
            var arm = Os.Arm;
            var all = await Task.WhenAll(Wanted.Select(async v =>
            {
                var r = await Query(v, arm ? "aarch64" : "x64", ct).ConfigureAwait(false);
                return r == null && arm ? await Query(v, "x64", ct).ConfigureAwait(false) : r;
            })).ConfigureAwait(false);
            var found = all.Where(r => r != null).ToList();
            if (found.Count == 0) throw new UserException(Lang.T("لم يُرجع موقع Adoptium أي إصدار لهذا النظام."));
            foreach (var r in found) r.Installed = Read(FolderFor(r.Major));
            return found;
        }

        async Task<JdkRelease> Query(int major, string arch, CancellationToken ct)
        {
            try
            {
                using (var r = await Http.Client.GetAsync(api + "assets/latest/" + major + "/hotspot?os=" + Os.JdkName + "&image_type=jdk&vendor=eclipse&architecture=" + arch, ct).ConfigureAwait(false))
                {
                    if (r.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
                    r.EnsureSuccessStatusCode();
                    return ParseRelease(await r.Content.ReadAsStringAsync().ConfigureAwait(false), major);
                }
            }
            catch (Exception e)
            {
                ct.ThrowIfCancellationRequested();
                if (!(e is System.Net.Http.HttpRequestException || e is OperationCanceledException || e is IOException)) throw;
                throw new UserException(Lang.T("تعذّر الاتصال بموقع Adoptium الرسمي. (") + Http.Reason(e) + ")", e);
            }
        }

        public static JdkRelease ParseRelease(string json, int major)
        {
            var list = new JavaScriptSerializer { MaxJsonLength = 10000000 }.DeserializeObject(json) as object[];
            if (list == null || list.Length == 0) return null;
            var a = (IDictionary<string, object>)list[0];
            var p = (IDictionary<string, object>)((IDictionary<string, object>)a["binary"])["package"];
            var name = ((string)a["release_name"]).Replace("jdk-", "");
            return new JdkRelease { Major = major, Version = name, Url = (string)p["link"], Sha256 = (string)p["checksum"], FileName = (string)p["name"], Size = Convert.ToInt64(p["size"]) };
        }

        /// <summary>True when this exact release is already in its folder.</summary>
        public bool IsCurrent(JdkRelease r)
        {
            var have = Read(FolderFor(r.Major));
            if (have == null) return false;
            var text = File.ReadAllText(Path.Combine(have.Path, "release"));
            var full = Regex.Match(text, "(?m)^(?:SEMANTIC_VERSION|IMPLEMENTOR_VERSION)=\"?([^\"\r\n]+)").Groups[1].Value;
            return full.Contains(r.Version) || r.Version.Split('+')[0] == have.Version;
        }

        public async Task<JdkInfo> Install(JdkRelease r, Job job, CancellationToken ct)
        {
            var temp = Path.Combine(root, ".temp");
            Directory.CreateDirectory(temp);
            Files.CheckSpace(root, r.Size * 3);
            job.FileName = r.FileName;
            job.Total = r.Size;
            var zip = Path.Combine(temp, r.FileName);
            await Http.Download(r.Url, zip, r.Sha256, "sha256", job, ct).ConfigureAwait(false);
            return await Task.Run(() =>
            {
                job.State = JobState.Installing;
                var work = Path.Combine(temp, "new-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                try
                {
                    Files.Extract(zip, work, job, ct);
                    var home = Directory.GetDirectories(work).FirstOrDefault(d => Read(d) != null);
                    if (home == null) throw new UserException(Lang.T("الأرشيف لا يحتوي JDK كاملًا."));
                    ct.ThrowIfCancellationRequested();
                    Files.Replace(home, FolderFor(r.Major), temp);
                }
                finally { File.Delete(zip); Files.TryDelete(work); }
                try { if (!Directory.EnumerateFileSystemEntries(temp).Any()) Directory.Delete(temp); } catch (IOException) { }
                return Read(FolderFor(r.Major));
            }, ct).ConfigureAwait(false);
        }
    }
}
