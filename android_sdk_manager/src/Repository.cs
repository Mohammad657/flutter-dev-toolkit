using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace SdkManager
{
    public class Catalog
    {
        public List<RemotePackage> Packages = new List<RemotePackage>();
        public Dictionary<string, string> Licenses = new Dictionary<string, string>();
        /// <summary>Lists that could not be read. The rest is still usable.</summary>
        public List<string> Warnings = new List<string>();
        /// <summary>Set when the network failed and an older saved copy is shown.</summary>
        public DateTime? FromCache;

        /// <summary>The newest version of a package that is allowed to show.</summary>
        public RemotePackage Find(string path, bool previews)
        {
            return Packages.Where(p => p.Path == path && (previews || p.Channel == 0)).OrderByDescending(p => p.Revision).FirstOrDefault();
        }

        public List<PackageItem> Join(IEnumerable<LocalPackage> installed, bool previews)
        {
            var local = installed.ToDictionary(p => p.Path);
            var items = new List<PackageItem>();
            foreach (var g in Packages.GroupBy(p => p.Path))
            {
                LocalPackage l;
                local.TryGetValue(g.Key, out l);
                var best = g.Where(p => previews || p.Channel == 0).OrderByDescending(p => p.Revision).FirstOrDefault();
                if (l != null) local.Remove(g.Key);
                if (l == null && (best == null || !previews && !best.Stable)) continue;
                items.Add(new PackageItem { Path = g.Key, Local = l, Remote = best });
            }
            items.AddRange(local.Values.Select(l => new PackageItem { Path = l.Path, Local = l }));
            return items.OrderBy(i => i.Category).ThenBy(i => Regex.Replace(i.Path, @"[\d.]+.*$", ""), StringComparer.Ordinal).ThenByDescending(i => VersionInPath(i.Path)).ThenBy(i => i.Path.Length).ThenByDescending(i => i.Path, StringComparer.Ordinal).ToList();
        }

        static Revision VersionInPath(string path) { return Revision.Parse(Regex.Match(path, @"\d+(\.\d+)*(-rc\d+)?").Value) ?? new Revision(new long[] { 0 }, 0); }
    }

    /// <summary>Reads the official Android repository, the same files that Android Studio and sdkmanager use.</summary>
    public class Repository
    {
        public const string Official = "https://dl.google.com/android/repository/";
        static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";
        readonly string baseUrl, cacheDir;

        public Repository(string cacheDir, string baseUrl = Official) { this.cacheDir = cacheDir; this.baseUrl = baseUrl; }

        /// <summary>The main list comes first, through the callback. System images follow and take longer.</summary>
        public async Task<Catalog> Load(CancellationToken ct, Action<Catalog> first = null)
        {
            var catalog = new Catalog();
            var main = Fetch("repository2-3.xml", catalog, ct);
            var mainXml = await main.ConfigureAwait(false);
            var mainUri = new Uri(new Uri(baseUrl), "repository2-3.xml");
            await Task.Run(() => Parse(mainXml, mainUri, catalog), ct).ConfigureAwait(false);
            if (first != null) first(new Catalog { Packages = catalog.Packages.ToList(), Licenses = new Dictionary<string, string>(catalog.Licenses) });
            string list = null;
            try { list = await Fetch("addons_list-6.xml", catalog, ct).ConfigureAwait(false); }
            catch (UserException) { catalog.Warnings.Add(Lang.T("لم تُقرأ قائمة System Images والإضافات.")); }
            var sites = list == null ? new List<string>() : XDocument.Parse(list).Descendants("site").Select(s => ((string)s.Element("url") ?? "").Trim()).Where(u => u.Length > 0).ToList();
            var tasks = sites.Select(async u =>
            {
                try { return new KeyValuePair<string, string>(u, await Fetch(u, catalog, ct).ConfigureAwait(false)); }
                catch (UserException) { lock (catalog) catalog.Warnings.Add(Lang.T("لم تُقرأ القائمة ") + u); return new KeyValuePair<string, string>(u, null); }
            }).ToList();
            await Task.WhenAll(tasks).ConfigureAwait(false);
            await Task.Run(() =>
            {
                foreach (var t in tasks) if (t.Result.Value != null) Parse(t.Result.Value, new Uri(new Uri(baseUrl), t.Result.Key), catalog);
            }, ct).ConfigureAwait(false);
            return catalog;
        }

        async Task<string> Fetch(string relative, Catalog catalog, CancellationToken ct)
        {
            var url = new Uri(new Uri(baseUrl), relative);
            var file = Path.Combine(cacheDir, Regex.Replace(relative, @"[^\w.-]", "_"));
            try
            {
                string text = null;
                for (var attempt = 1; text == null; attempt++)
                    using (var limit = CancellationTokenSource.CreateLinkedTokenSource(ct))
                    {
                        limit.CancelAfter(attempt * 12000);
                        try { using (var r = await Http.Client.GetAsync(url, limit.Token).ConfigureAwait(false)) { r.EnsureSuccessStatusCode(); text = await r.Content.ReadAsStringAsync().ConfigureAwait(false); } }
                        catch (Exception e) { if (ct.IsCancellationRequested || attempt == 2 || !(e is HttpRequestException || e is OperationCanceledException)) throw; }
                    }
                if (text.IndexOf("</", StringComparison.Ordinal) < 0) throw new HttpRequestException(Lang.T("ليس ملف XML")); // for example a login page of a public network
                Directory.CreateDirectory(cacheDir);
                File.WriteAllText(file, text, new UTF8Encoding(false));
                return text;
            }
            catch (Exception e)
            {
                if (ct.IsCancellationRequested) throw new OperationCanceledException(ct);
                if (!(e is HttpRequestException || e is OperationCanceledException || e is IOException)) throw;
                if (File.Exists(file))
                {
                    lock (catalog) catalog.FromCache = File.GetLastWriteTime(file);
                    return File.ReadAllText(file);
                }
                throw new UserException(Lang.T("تعذّر الاتصال بمستودع Android الرسمي. تحقق من الإنترنت ثم أعد المحاولة. (") + Http.Reason(e) + ")", e);
            }
        }

        /// <summary>Reads only the packages for one system: windows, linux or macosx. Without a name it is this one.</summary>
        public static void Parse(string xml, Uri source, Catalog catalog, string system = null)
        {
            system = system ?? Os.AndroidName;
            XElement root;
            try { root = XDocument.Parse(xml, LoadOptions.PreserveWhitespace).Root; }
            catch (System.Xml.XmlException e) { throw new UserException(Lang.T("ملف المستودع غير صالح: ") + source.Segments.Last(), e); }
            foreach (var l in root.Elements("license")) catalog.Licenses[(string)l.Attribute("id")] = l.Value;
            var arm = Os.Arm;
            var count = 0;
            foreach (var p in root.Elements("remotePackage"))
            {
                count++;
                var archive = p.Elements("archives").Elements("archive").Where(a => ((string)a.Element("host-os") ?? system) == system && ((string)a.Element("host-bits") ?? "64") == "64")
                    .Select(a => new { a, arch = (string)a.Element("host-arch") ?? "" })
                    .Where(x => x.arch != "aarch64" || arm).OrderByDescending(x => arm && x.arch == "aarch64").Select(x => x.a.Element("complete")).FirstOrDefault(c => c != null);
                if (archive == null) continue; // not for this system
                var details = p.Element("type-details");
                var sum = archive.Element("checksum");
                var channel = (string)p.Elements("channelRef").Attributes("ref").FirstOrDefault() ?? "channel-0";
                var pkg = new RemotePackage
                {
                    Path = (string)p.Attribute("path"), Name = ((string)p.Element("display-name") ?? "").Trim(), Revision = ReadRevision(p.Element("revision")), Xml = p,
                    LicenseId = (string)p.Elements("uses-license").Attributes("ref").FirstOrDefault(), Obsolete = (string)p.Attribute("obsolete") == "true",
                    Channel = int.Parse(channel.Substring(channel.LastIndexOf('-') + 1)), Url = new Uri(source, ((string)archive.Element("url")).Trim()).AbsoluteUri,
                    Size = (long?)archive.Element("size") ?? 0, Checksum = sum == null ? null : sum.Value.Trim(), ChecksumType = sum == null ? "sha1" : (string)sum.Attribute("type") ?? "sha1",
                    Codename = details == null ? "" : ((string)details.Element("codename") ?? "").Trim()
                };
                foreach (var d in p.Elements("dependencies").Elements("dependency")) pkg.Dependencies[(string)d.Attribute("path")] = d.Element("min-revision") == null ? null : ReadRevision(d.Element("min-revision"));
                catalog.Packages.Add(pkg);
            }
            if (count == 0) throw new UserException(Lang.T("قرأت الملف ") + source.Segments.Last() + Lang.T(" لكنه لا يحتوي أي حزمة. ربما تغيّر تنسيق المستودع."));
        }

        public static Revision ReadRevision(XElement e)
        {
            if (e == null) return new Revision(new long[] { 0 }, 0);
            var parts = new[] { "major", "minor", "micro" }.Select(n => (long?)e.Element(n)).TakeWhile(v => v != null).Select(v => v.Value).ToList();
            return new Revision(parts.Count == 0 ? new List<long> { 0 } : parts, (int?)e.Element("preview") ?? 0);
        }
    }

    public static class Http
    {
        public static readonly HttpClient Client = Create();

        static HttpClient Create()
        {
#if !NET
            ServicePointManager.DefaultConnectionLimit = 16; // modern .NET has no limit
#endif
            var c = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate });
            c.DefaultRequestHeaders.UserAgent.ParseAdd("AndroidSdkManagerForFlutter/1.0");
            c.Timeout = TimeSpan.FromSeconds(60); // until the headers arrive when streaming
            return c;
        }

        public static string Reason(Exception e)
        {
            if (e is OperationCanceledException) return Lang.T("انتهت المهلة");
            while (e.InnerException != null) e = e.InnerException;
            return e.Message;
        }

        /// <summary>Downloads to a file, continues a partial download and checks the official checksum.</summary>
        public static async Task Download(string url, string file, string checksum, string algorithm, Job job, CancellationToken ct)
        {
            var part = file + ".part";
            for (var attempt = 1; ; attempt++)
            {
                try { await Stream(url, part, job, ct).ConfigureAwait(false); break; }
                catch (Exception e)
                {
                    if (ct.IsCancellationRequested) throw new OperationCanceledException(ct);
                    if (IsDiskFull(e)) throw new UserException(Lang.T("امتلأ القرص أثناء التنزيل."), e);
                    if (!(e is HttpRequestException || e is IOException || e is OperationCanceledException || e is WebException)) throw;
                    if (attempt == 4) throw new UserException(Lang.T("انقطع التنزيل: ") + Reason(e) + Lang.T(". أعد المحاولة ليكمل من حيث توقف."), e);
                }
                await Task.Delay(attempt * 1000, ct).ConfigureAwait(false);
            }
            if (!string.IsNullOrEmpty(checksum))
            {
                job.State = JobState.Verifying;
                var actual = await Task.Run(() => Hash(part, algorithm, ct), ct).ConfigureAwait(false);
                if (!actual.Equals(checksum, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(part);
                    throw new UserException(Lang.T("بصمة الملف لا تطابق البصمة الرسمية، فحُذف الملف. أعد المحاولة، وإن تكرر فقد تكون الشبكة تغيّر الملفات."));
                }
            }
            if (File.Exists(file)) File.Delete(file);
            File.Move(part, file);
        }

        static bool IsDiskFull(Exception e) { return e is IOException && ((e.HResult & 0xFFFF) == 112 || (e.HResult & 0xFFFF) == 39); }

        static async Task Stream(string url, string part, Job job, CancellationToken ct)
        {
            var have = File.Exists(part) ? new FileInfo(part).Length : 0;
            if (job.Total > 0 && have == job.Total) { job.State = JobState.Downloading; job.Report(have); return; }
            if (job.Total > 0 && have > job.Total) { File.Delete(part); have = 0; }
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (have > 0) request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(have, null);
            using (var r = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
            {
                if (r.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable) { File.Delete(part); throw new HttpRequestException(Lang.T("ملف جزئي غير صالح")); }
                if (r.StatusCode == HttpStatusCode.NotFound || r.StatusCode == HttpStatusCode.Forbidden) throw new UserException(Lang.T("الملف غير متاح على السيرفر الرسمي (") + (int)r.StatusCode + "): " + url);
                r.EnsureSuccessStatusCode();
                if (r.StatusCode != HttpStatusCode.PartialContent) have = 0;
                if (r.Content.Headers.ContentLength != null) job.Total = have + r.Content.Headers.ContentLength.Value;
                job.State = JobState.Downloading;
                using (var input = await r.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var output = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 16, true))
                {
                    var buffer = new byte[1 << 16];
                    while (true)
                    {
                        // A stalled connection gives no error by itself.
                        var read = input.ReadAsync(buffer, 0, buffer.Length, ct);
                        if (await Task.WhenAny(read, Task.Delay(30000, ct)).ConfigureAwait(false) != read)
                        {
                            ct.ThrowIfCancellationRequested();
                            r.Dispose();
                            var ignore = read.ContinueWith(t => t.Exception);
                            throw new IOException(Lang.T("توقف السيرفر عن الإرسال"));
                        }
                        var n = await read.ConfigureAwait(false);
                        if (n == 0) break;
                        await output.WriteAsync(buffer, 0, n, ct).ConfigureAwait(false);
                        have += n;
                        job.Report(have);
                    }
                }
                if (job.Total > 0 && have < job.Total) throw new IOException(Lang.T("انقطع الاتصال"));
            }
        }

        public static string Hash(string file, string algorithm, CancellationToken ct)
        {
            using (var h = algorithm.Replace("-", "").ToLowerInvariant() == "sha256" ? (HashAlgorithm)SHA256.Create() : SHA1.Create())
            using (var s = File.OpenRead(file))
            {
                var buffer = new byte[1 << 20];
                for (int n; (n = s.Read(buffer, 0, buffer.Length)) > 0;) { ct.ThrowIfCancellationRequested(); h.TransformBlock(buffer, 0, n, null, 0); }
                h.TransformFinalBlock(buffer, 0, 0);
                return string.Concat(h.Hash.Select(b => b.ToString("x2")));
            }
        }
    }
}
