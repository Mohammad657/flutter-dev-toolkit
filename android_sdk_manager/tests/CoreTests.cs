using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SdkManager;

/// <summary>Usage: CoreTests.exe work-folder [data-folder] [online]. Changes nothing outside the work folder.</summary>
static class CoreTests
{
    static int passed, failed;
    static void Check(string name, bool ok, string info = "") { if (ok) passed++; else failed++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (ok ? "" : "   " + info)); }
    static Exception Error(Action a) { try { a(); return null; } catch (AggregateException e) { return e.InnerException; } catch (Exception e) { return e; } }
    static void Wait(Task t) { t.GetAwaiter().GetResult(); }

    // A small file server that can cut connections.
    static readonly Dictionary<string, byte[]> Site = new Dictionary<string, byte[]>();
    static int cuts, slow, requests, ranges;
    static string Start()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        new Thread(() => { while (true) { var c = l.AcceptTcpClient(); ThreadPool.QueueUserWorkItem(_ => { try { Serve(c); } catch (IOException) { } finally { c.Close(); } }); } }) { IsBackground = true }.Start();
        return "http://127.0.0.1:" + ((IPEndPoint)l.LocalEndpoint).Port + "/";
    }
    static void Serve(TcpClient c)
    {
        var s = c.GetStream();
        var r = new StreamReader(s);
        var path = r.ReadLine().Split(' ')[1].Substring(1);
        long from = 0;
        for (string h; (h = r.ReadLine()) != "";) { var m = Regex.Match(h, @"^Range: bytes=(\d+)-", RegexOptions.IgnoreCase); if (m.Success) { from = long.Parse(m.Groups[1].Value); ranges++; } }
        requests++;
        byte[] body;
        var found = Site.TryGetValue(path, out body);
        if (!found) body = new byte[0];
        var head = Encoding.ASCII.GetBytes("HTTP/1.1 " + (!found ? "404 Not Found" : from > 0 ? "206 Partial Content" : "200 OK") + "\r\nContent-Length: " + (body.Length - from) + "\r\nConnection: close\r\n\r\n");
        s.Write(head, 0, head.Length);
        var end = body.Length;
        if (path.EndsWith(".zip") && cuts > 0) { cuts--; end = (int)from + (body.Length - (int)from) / 2; }
        for (var i = (int)from; i < end; i += 20000) { s.Write(body, i, Math.Min(20000, end - i)); if (slow > 0 && path.EndsWith(".zip")) Thread.Sleep(slow); }
    }

    static byte[] Zip(string top, int kb, string content, string evil = null)
    {
        using (var m = new MemoryStream())
        {
            using (var z = new ZipArchive(m, ZipArchiveMode.Create, true))
            {
                var data = new byte[kb * 1024]; new Random(1).NextBytes(data);
                using (var w = z.CreateEntry(top + "/bin/data.bin").Open()) w.Write(data, 0, data.Length);
                using (var w = new StreamWriter(z.CreateEntry(top + "/version.txt").Open())) w.Write(content);
                if (evil != null) using (var w = new StreamWriter(z.CreateEntry(evil).Open())) w.Write("x");
            }
            return m.ToArray();
        }
    }
    /// <summary>A small archive written the way large ones are: sizes, positions and the directory only in 64-bit fields.</summary>
    static byte[] Zip64(string name, byte[] data, bool deflate, bool offsetToo, long? claimed = null)
    {
        var packed = data;
        if (deflate) using (var m = new MemoryStream()) { using (var z = new DeflateStream(m, CompressionMode.Compress, true)) z.Write(data, 0, data.Length); packed = m.ToArray(); }
        var n = Encoding.UTF8.GetBytes(name);
        using (var m = new MemoryStream())
        using (var w = new BinaryWriter(m))
        {
            var method = (ushort)(deflate ? 8 : 0);
            w.Write(new byte[100]); // so that the position is not zero
            w.Write(0x04034b50); w.Write((ushort)45); w.Write((ushort)8); w.Write(method); w.Write(0); w.Write(0); w.Write(0xFFFFFFFF); w.Write(0xFFFFFFFF); w.Write((ushort)n.Length); w.Write((ushort)0); w.Write(n); w.Write(packed);
            var start = m.Position;
            // An unrelated field comes first.
            w.Write(0x02014b50); w.Write((ushort)45); w.Write((ushort)45); w.Write((ushort)8); w.Write(method); w.Write(0); w.Write(0); w.Write(0xFFFFFFFF); w.Write(0xFFFFFFFF); w.Write((ushort)n.Length); w.Write((ushort)(9 + 4 + (offsetToo ? 24 : 16))); w.Write((ushort)0); w.Write(0); w.Write(0); w.Write(offsetToo ? 0xFFFFFFFF : 100u); w.Write(n);
            w.Write((ushort)0x5455); w.Write((ushort)5); w.Write(new byte[5]);
            w.Write((ushort)1); w.Write((ushort)(offsetToo ? 24 : 16)); w.Write(claimed ?? data.Length); w.Write((long)packed.Length); if (offsetToo) w.Write(100L);
            var end = m.Position;
            w.Write(0x06064b50); w.Write(44L); w.Write((ushort)45); w.Write((ushort)45); w.Write(0); w.Write(0); w.Write(1L); w.Write(1L); w.Write(end - start); w.Write(start);
            w.Write(0x07064b50); w.Write(0); w.Write(end); w.Write(1);
            w.Write(0x06054b50); w.Write(0); w.Write((ushort)0xFFFF); w.Write((ushort)0xFFFF); w.Write(0xFFFFFFFF); w.Write(0xFFFFFFFF); w.Write((ushort)0);
            w.Flush();
            return m.ToArray();
        }
    }

    static void Zip64Tests(string work)
    {
        var data = new byte[300000]; new Random(2).NextBytes(data);
        var file = Path.Combine(work, "z64.zip"); var to = Path.Combine(work, "z64");
        Func<byte[], Exception> unpack = b => { File.WriteAllBytes(file, b); Files.TryDelete(to); return Error(() => Files.Extract(file, to, new Job("x"), CancellationToken.None)); };
        foreach (var deflate in new[] { true, false })
            foreach (var offset in new[] { true, false })
            {
                var x = unpack(Zip64("x86_64/system.img", data, deflate, offset));
                Check("Zip64 " + (deflate ? "deflated" : "stored") + (offset ? ", 64-bit position" : ""), x == null && File.ReadAllBytes(Path.Combine(to, "x86_64", "system.img")).SequenceEqual(data), x + "");
            }
        Check("wrong size inside an archive is an error", unpack(Zip64("a", data, true, true, 299999)) is UserException && unpack(Zip64("a", data, true, true, 300001)) is UserException);
        var whole = Zip64("a", data, true, true);
        Check("a cut archive is an error", unpack(whole.Take(whole.Length - 30).ToArray()) is UserException && unpack(new byte[0]) is UserException);
    }

    /// <summary>Unpacks a real archive and compares every file with the checksum in the archive.</summary>
    static void RealZip(string zip, string to)
    {
        var watch = Stopwatch.StartNew();
        Files.Extract(zip, to, new Job("x"), CancellationToken.None);
        Console.WriteLine("      unpacked in " + watch.Elapsed.TotalSeconds.ToString("0") + " s");
        var table = new uint[256];
        for (uint i = 0; i < 256; i++) { var c = i; for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; table[i] = c; }
        using (var z = new ZipReader(zip))
            foreach (var e in z.Entries.Where(x => !x.Name.EndsWith("/")))
            {
                var crc = 0xFFFFFFFF; var buffer = new byte[1 << 20];
                using (var s = File.OpenRead(Path.Combine(to, e.Name)))
                    for (int n; (n = s.Read(buffer, 0, buffer.Length)) > 0;) for (var i = 0; i < n; i++) crc = table[(crc ^ buffer[i]) & 0xFF] ^ (crc >> 8);
                if (~crc != e.Crc || e.Length > 1L << 30) Check(e.Name + " " + e.Length + " bytes", ~crc == e.Crc);
                else passed++;
            }
        Console.WriteLine("      files compared: " + passed + " ok, " + failed + " wrong");
    }
    static string Sha1(byte[] b) { using (var h = SHA1.Create()) return string.Concat(h.ComputeHash(b).Select(x => x.ToString("x2"))); }
    static string Pkg(string path, string rev, string file, string sum = null, string extra = "", string license = "test-license", int channel = 0)
    {
        var r = rev.Split('.');
        return "<remotePackage path=\"" + path + "\"><type-details xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:type=\"generic:genericDetailsType\"/><revision><major>" + r[0] + "</major><minor>" + (r.Length > 1 ? r[1] : "0") + "</minor></revision><display-name>Test " + path + "</display-name><uses-license ref=\"" + license + "\"/>" + extra +
            "<channelRef ref=\"channel-" + channel + "\"/><archives><archive><complete><size>" + Site[file].Length + "</size><checksum type=\"sha1\">" + (sum ?? Sha1(Site[file])) + "</checksum><url>" + file + "</url></complete></archive></archives></remotePackage>";
    }

    static int Main(string[] a)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (a[0] == "zip") { RealZip(a[1], a[2]); return failed; }
        if (a[0] == "kill") { KillStress(a[1]); return failed; }
        if (a[0] == "ping")
        {
            for (var i = 0; i < 60; i++) { Console.WriteLine("ping " + i); Error(() => Proc.Run(Os.Windows ? "ping.exe" : "ping", (Os.Windows ? "-n" : "-c") + " 30 127.0.0.1", null, l => { }, new CancellationTokenSource(100 + i * 5).Token)); }
            return 0;
        }
        if (a[0] == "serve") { ServeForever(a[1]); return 0; }
        if (a[0] == "tools" || a[0] == "flutter") { if (a[0] == "tools") Tools(a[1], a[2]); else FlutterReal(a[1], a[2]); Console.WriteLine("\n" + passed + " passed, " + failed + " failed"); return failed; }
        var work = Path.GetFullPath(a[0]);
        Files.TryDelete(work);
        Directory.CreateDirectory(work);

        Console.WriteLine("-- versions");
        var order = new[] { "9", "35.0.0-rc4", "35.0.0", "36.0.0-rc1", "36.0.0-rc5", "36.0.0", "36.1.0" };
        Check("revision order", order.Select(Revision.Parse).OrderByDescending(x => x).Reverse().Select(x => x.ToString()).SequenceEqual(order));
        Check("38.0.0-rc.2 equals rc2", Revision.Parse("38.0.0-rc.2").CompareTo(Revision.Parse("38.0.0 rc2")) == 0);
        Check("37.0 equals 37.0.0", Revision.Parse("37.0").CompareTo(Revision.Parse("37.0.0")) == 0);

        Console.WriteLine("-- output of Google tools");
        var old = GoogleTools.Parse("Loading package information...\r[=======   ] 25% Loading\nInstalled packages:\n  Path                 | Version | Description                    | Location\n  -------              | ------- | -------                        | -------\n  build-tools;34.0.0   | 34.0.0  | Android SDK Build-Tools 34     | build-tools\\34.0.0\n  platform-tools       | 35.0.1  | Android SDK Platform-Tools     | platform-tools\n\nAvailable Packages:\n  Path | Version | Description\n  ------- | ------- | -------\n  platforms;android-36 | 2 | Android SDK Platform 36\n  system-images;android-36;google_apis;x86_64 | 7 | Google APIs Image\n\nAvailable Updates:\n  ID | Installed | Available\n  ------- | ------- | -------\n  platform-tools | 35.0.1 | 37.0.3\ndone\n");
        Check("old table", old.Installed.Count == 2 && old.Available.Count == 2 && old.Updates.Count == 1 && old.Updates[0].Version == "37.0.3" && old.Installed[0].Path == "build-tools;34.0.0", old.Installed.Count + "/" + old.Available.Count + "/" + old.Updates.Count);
        Check("unknown format is an error, not an empty list", Error(() => GoogleTools.Parse("Something new {json}")) is UserException);
        Check("empty sections are an error", Error(() => GoogleTools.Parse("Installed packages:\nAvailable packages:\n")) is UserException);
        Check("percent", GoogleTools.Percent("[====    ] 45% Unzipping... a.jar") == 45 && GoogleTools.Percent("no number") == -1);

        Console.WriteLine("-- Flutter");
        var doc = Flutter.ParseDoctor("[✓] Flutter (Channel stable, 3.50.4)\n    • Flutter version 3.50.4\n[!] Android toolchain - develop for Android devices\n    ! Some Android licenses not accepted\n[X] Chrome - develop for the web (Cannot find Chrome executable at .\\Google\\Chrome\\Application\\chrome.exe)\n    ! Cannot find Chrome. Try setting CHROME_EXECUTABLE to a Chrome executable.\n[X] Visual Studio - develop Windows apps\n    X Visual Studio not installed\n\n! Doctor found issues in 3 categories.".Split('\n'));
        Check("doctor sections", doc.Count == 4 && doc[0].Status == "ok" && doc[1].Status == "partial" && doc[1].Fix == "android" && doc[2].Fix == "browser" && doc[3].Fix == "visualstudio" && doc[3].Details.Contains("not installed"));
        var n1 = Flutter.ParseNeeds("    val compileSdkVersion: Int = 36\n    val ndkVersion: String = \"28.2.13676358\"");
        var n2 = Flutter.ParseNeeds("    public final int compileSdkVersion = 35\n  public final String ndkVersion = \"26.3.11579264\"");
        Check("needs from Kotlin and Groovy", n1.CompileSdk == "36" && n1.Ndk == "28.2.13676358" && n2.CompileSdk == "35" && n2.Ndk == "26.3.11579264");

        Console.WriteLine("-- install against a local server");
        var url = Start();
        Site["a1.zip"] = Zip("tool", 900, "one"); Site["a2.zip"] = Zip("tool", 900, "two"); Site["evil.zip"] = Zip("tool", 1, "x", "../../evil.txt"); Site["broken.zip"] = Encoding.ASCII.GetBytes("this is not a zip archive");
        Func<string, string> repo = packages => "<sdk:sdk-repository xmlns:sdk=\"http://schemas.android.com/sdk/android/repo/repository2/03\" xmlns:generic=\"http://schemas.android.com/repository/android/generic/02\"><license id=\"test-license\" type=\"text\">Terms\n of the   test.\n\nSecond part.</license><license id=\"other-license\" type=\"text\">Other terms</license><channel id=\"channel-0\">stable</channel>" + packages + "</sdk:sdk-repository>";
        var emulatorNeeded = "<dependencies><dependency path=\"base-tool\"><min-revision><major>1</major></min-revision></dependency></dependencies>";
        var v1 = Pkg("base-tool", "1.0", "a1.zip") + Pkg("needs-base;1", "1.0", "a1.zip", null, emulatorNeeded) + Pkg("bad-sum", "1.0", "a1.zip", new string('0', 40)) + Pkg("evil", "1.0", "evil.zip") + Pkg("broken", "1.0", "broken.zip") + Pkg("other", "1.0", "a1.zip", null, "", "other-license") + Pkg("base-tool", "9.0", "a2.zip", null, "", "test-license", 2);
        Site["repository2-3.xml"] = Encoding.UTF8.GetBytes(repo(v1));
        Site["addons_list-6.xml"] = Encoding.UTF8.GetBytes("<common:site-list xmlns:common=\"x\"><site><url>sys/img.xml</url></site><site><url>missing.xml</url></site></common:site-list>");
        Site["img.zip"] = Zip("x86_64", 5, "img"); Site["sys/img.zip"] = Site["img.zip"];
        Site["sys/img.xml"] = Encoding.UTF8.GetBytes(repo(Pkg("system-images;android-36;google_apis;x86_64", "7.0", "img.zip")));
        var cache = Path.Combine(work, "cache");
        var cat = new Repository(cache, url).Load(CancellationToken.None).Result;
        Check("catalog from several files, one missing list is a warning", cat.Packages.Count == 8 && cat.Warnings.Count == 1 && cat.Packages.Last().Url == url + "sys/img.zip", cat.Packages.Count + " " + string.Join("|", cat.Warnings));
        var off = new Repository(cache, "http://127.0.0.1:1/").Load(CancellationToken.None).Result;
        Check("offline uses the saved copy and says so", off.Packages.Count == 8 && off.FromCache != null);
        var e = Error(() => { var x = new Repository(Path.Combine(work, "empty"), "http://127.0.0.1:1/").Load(CancellationToken.None).Result; });
        Check("offline without a copy is a clear error", e is UserException, e + "");

        var sdk = new Sdk(Path.Combine(work, "sdk"));
        var one = cat.Find("base-tool", false);
        Check("preview channel is hidden", one.Revision.ToString() == "1.0" && cat.Find("base-tool", true).Revision.ToString() == "9.0");
        Action<RemotePackage, Job, CancellationToken> install = (p, j, ct) => Wait(sdk.Install(p, cat, j, ct));
        requests = 0;
        e = Error(() => install(one, new Job("x"), CancellationToken.None));
        Check("no install and no download before the license is accepted", e is LicenseRequiredException && requests == 0 && !Directory.Exists(sdk.Root));
        sdk.Accept("test-license", cat.Licenses["test-license"]);
        Check("accept only the given license", sdk.IsAccepted("test-license", cat.Licenses["test-license"]) && !sdk.IsAccepted("other-license", cat.Licenses["other-license"]));
        Check("changed license text needs a new decision", !sdk.IsAccepted("test-license", "New terms"));
        Check("other license still blocks only its package", Error(() => install(cat.Find("other", false), new Job("x"), CancellationToken.None)) is LicenseRequiredException);
        var plan = sdk.Plan(new[] { cat.Find("needs-base;1", false) }, cat);
        Check("dependency comes first", plan.Count == 2 && plan[0].Path == "base-tool");

        cuts = 2; ranges = 0;
        var job = new Job("x"); var seen = new List<double>(); job.PropertyChanged += (s, x) => seen.Add(job.Percent);
        install(one, job, CancellationToken.None);
        var dir = Path.Combine(sdk.Root, "base-tool");
        Check("two cut connections, download continued", ranges == 2 && File.ReadAllText(Path.Combine(dir, "version.txt")) == "one", "ranges " + ranges);
        Check("progress was reported", seen.Any(p => p > 10 && p < 100));
        var local = sdk.Scan();
        Check("package.xml is read back", local.Count == 1 && local[0].Path == "base-tool" && local[0].Revision.ToString() == "1.0" && local[0].Name == "Test base-tool");
        Check("no temporary files left", !Directory.Exists(Path.Combine(sdk.Root, ".temp")));
        Check("installed package is skipped", sdk.Plan(new[] { one }, cat).Count == 0);

        Site["repository2-3.xml"] = Encoding.UTF8.GetBytes(repo(v1.Replace("path=\"base-tool\"><type", "path=\"gone\"><type") + Pkg("base-tool", "2.0", "a2.zip")));
        var cat2 = new Repository(cache, url).Load(CancellationToken.None).Result;
        var item = cat2.Join(sdk.Scan(), false).Single(i => i.Path == "base-tool");
        Check("update is detected", item.State == PackageState.Update && item.VersionText.Contains("2.0"));
        var data = Path.Combine(dir, "bin", "data.bin");
        // Only Windows keeps a file in use from being moved.
        if (Os.Windows) using (var run = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"$f=[IO.File]::Open('" + data + "','Open','Read','None'); [Console]::Out.WriteLine('x'); Start-Sleep 60\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }))
        {
            run.StandardOutput.ReadLine();
            e = Error(() => Wait(sdk.Install(item.Remote, cat2, new Job("x"), CancellationToken.None)));
            Check("locked file: clear message with the program", e is UserException && e.Message.Contains(run.Id + ""), e + "");
            Check("locked file: old version is intact", File.ReadAllText(Path.Combine(dir, "version.txt")) == "one" && sdk.Scan().Count == 1);
            e = Error(() => sdk.Uninstall(sdk.Scan()[0]));
            Check("locked file: uninstall changes nothing", e is UserException && File.Exists(data));
            run.Kill(); run.WaitForExit();
        }
        Wait(sdk.Install(item.Remote, cat2, new Job("x"), CancellationToken.None));
        Check("update after the program closed", File.ReadAllText(Path.Combine(dir, "version.txt")) == "two" && sdk.Scan()[0].Revision.ToString() == "2.0");

        e = Error(() => install(cat.Find("bad-sum", false), new Job("x"), CancellationToken.None));
        Check("wrong checksum: error, nothing installed, file deleted", e is UserException && !Directory.Exists(Path.Combine(sdk.Root, "bad-sum")) && !Directory.GetFiles(sdk.Root, "*.part", SearchOption.AllDirectories).Any(), e + "");
        e = Error(() => install(cat.Find("evil", false), new Job("x"), CancellationToken.None));
        Check("archive cannot write outside its folder", e is UserException && Directory.GetFiles(work, "evil.txt", SearchOption.AllDirectories).Length == 0, e + "");
        Check("broken archive: clear error", Error(() => install(cat.Find("broken", false), new Job("x"), CancellationToken.None)) is UserException);
        var before = requests;
        e = Error(() => install(cat.Find("broken", false), new Job("x"), CancellationToken.None));
        Check("retry uses the verified file, no second download", e is UserException && requests == before, (requests - before) + " requests");
        Zip64Tests(work);
        slow = 100;
        var cts = new CancellationTokenSource(700);
        var watch = Stopwatch.StartNew();
        e = Error(() => install(cat.Find("needs-base;1", false), new Job("x"), cts.Token));
        Check("cancel is quick", e is OperationCanceledException && watch.ElapsedMilliseconds < 2500 && !Directory.Exists(Path.Combine(sdk.Root, "needs-base")), e + "");
        slow = 0; ranges = 0;
        install(cat.Find("needs-base;1", false), new Job("x"), CancellationToken.None);
        Check("the next try continues the canceled download", ranges == 1);
        Check("no space: checked before the download", Error(() => Files.CheckSpace(work, 1L << 60)) is UserException);
        sdk.Uninstall(sdk.Scan().Single(p => p.Path == "needs-base;1"));
        Check("uninstall removes the empty parent", !Directory.Exists(Path.Combine(sdk.Root, "needs-base")) && sdk.Scan().Count == 1);
        Check("uninstall outside the SDK is refused", Error(() => sdk.Uninstall(new LocalPackage { Directory = work })) is UserException);
        Check("unsafe package path is refused", Error(() => install(new RemotePackage { Path = "..;x", Url = url + "a1.zip", Size = 1, Xml = one.Xml, Revision = one.Revision }, new Job("x"), CancellationToken.None)) is UserException);
        Check("Google tool also needs the license", Error(() => new GoogleTools(sdk.Root).Install(cat.Find("other", false), cat, new Job("x"), l => { }, CancellationToken.None)) is LicenseRequiredException);
        Check("path warnings", Sdk.PathProblem("C:\\Users\\محمد\\Sdk") != null && Sdk.PathProblem(@"C:\My Sdk") != null && Sdk.PathProblem(@"C:\Android\Sdk") == null);

        Console.WriteLine("-- programs");
        var bat = Path.Combine(work, "a b.bat");
        File.WriteAllText(bat, Os.Windows ? "@echo off\r\necho [%~1]\r\nset /p x=\r\necho got %x%\r\nexit /b 3\r\n" : "#!/bin/sh\necho \"[$1]\"\nread x\necho \"got $(echo $x | tr -d '\\r')\"\nexit 3\n");
        Os.SetMode(bat, 0x1ED);
        var lines = new List<string>();
        Check("script with a space, input and exit code", Proc.Run(bat, "\"c d\"", null, lines.Add, CancellationToken.None, "n\r\n") == 3 && lines[0] == "[c d]" && lines.Last() == "got n", string.Join("|", lines));
        watch.Restart();
        Check("a running program can be canceled", Error(() => Proc.Run(Os.Windows ? "ping.exe" : "ping", (Os.Windows ? "-n" : "-c") + " 30 127.0.0.1", null, l => { }, new CancellationTokenSource(500).Token)) is OperationCanceledException && watch.ElapsedMilliseconds < 4000);

        TreeTest(work);
        SystemTests(work);

        if (a.Length > 1) Data(a[1]);
        if (a.Length > 2) Online(work);
        Console.WriteLine("\n" + passed + " passed, " + failed + " failed");
        return failed;
    }

    /// <summary>Cancels many small trees of programs. Nothing else on the computer may be touched.</summary>
    static void KillStress(string work)
    {
        Directory.CreateDirectory(work);
        var script = Path.Combine(work, Os.Script("kill"));
        File.WriteAllText(script, Os.Windows ? "@echo off\r\nping -n 30 127.0.0.1 >nul\r\n" : "#!/bin/sh\nfor i in 1 2 3 4 5 6 7 8 9; do sh -c 'sleep 0.02'; done\nsh -c 'sleep 30' &\nsleep 30\n");
        Os.SetMode(script, 0x1ED);
        for (var i = 0; i < 60; i++)
        {
            var clock = Stopwatch.StartNew();
            var e = Error(() => Proc.Run(script, "", null, l => { }, new CancellationTokenSource(40 + i * 5).Token));
            if (!(e is OperationCanceledException) || clock.ElapsedMilliseconds > 6000) Check("cancel " + i, false, clock.ElapsedMilliseconds + " ms " + e); else passed++;
        }
        Console.WriteLine(passed + " trees ended, " + failed + " failed");
    }

    /// <summary>Cancel ends the programs that a script started too.</summary>
    static void TreeTest(string work)
    {
        var script = Path.Combine(work, Os.Script("tree")); var file = Path.Combine(work, "tree.txt");
        // The inner program writes once a second, so a file that stays the same means that it ended.
        File.WriteAllText(script, Os.Windows ? "@echo off\r\ncmd /c \"for /l %%i in (1,1,30) do (echo x>>\"%~1\" & ping -n 2 127.0.0.1 >nul)\"\r\necho end\r\n" : "#!/bin/sh\nsh -c 'for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15; do echo x >> \"$0\"; sleep 1; done' \"$1\"\necho end\n");
        Os.SetMode(script, 0x1ED);
        var cancel = new CancellationTokenSource(2500);
        var e = Error(() => Proc.Run(script, "\"" + file + "\"", null, l => { }, cancel.Token));
        var size = new FileInfo(file).Length;
        Thread.Sleep(2500);
        Check("cancel ends the whole tree of programs", e is OperationCanceledException && size > 0 && new FileInfo(file).Length == size, size + " then " + new FileInfo(file).Length + " " + e);
    }

    /// <summary>One entry with the rights and kind that Linux and macOS store.</summary>
    static byte[] UnixZip(params object[] entries)
    {
        using (var m = new MemoryStream())
        using (var w = new BinaryWriter(m))
        {
            var directory = new MemoryStream(); var d = new BinaryWriter(directory);
            for (var i = 0; i < entries.Length; i += 3)
            {
                var name = Encoding.UTF8.GetBytes((string)entries[i]); var data = Encoding.UTF8.GetBytes((string)entries[i + 1]); var at = (int)m.Position;
                w.Write(0x04034b50); w.Write(new byte[14]); w.Write(data.Length); w.Write(data.Length); w.Write((ushort)name.Length); w.Write((ushort)0); w.Write(name); w.Write(data);
                d.Write(0x02014b50); d.Write((byte)20); d.Write((byte)3); d.Write(new byte[14]); d.Write(data.Length); d.Write(data.Length); d.Write((ushort)name.Length); d.Write(new byte[8]); d.Write((int)entries[i + 2] << 16); d.Write(at); d.Write(name);
            }
            d.Flush();
            var start = (int)m.Position; var n = (ushort)(entries.Length / 3);
            w.Write(directory.ToArray()); w.Write(0x06054b50); w.Write(0); w.Write(n); w.Write(n); w.Write((int)directory.Length); w.Write(start); w.Write((ushort)0); w.Flush();
            return m.ToArray();
        }
    }

    static void SystemTests(string work)
    {
        Console.WriteLine("-- other systems");
        const int File755 = 0x81ED, File644 = 0x81A4, LinkMode = 0xA1FF;
        var zip = Path.Combine(work, "unix.zip"); var to = Path.Combine(work, "unix");
        File.WriteAllBytes(zip, UnixZip("p/bin/tool", "run", File755, "p/readme", "text", File644, "p/lib/link", "../bin/tool", LinkMode));
        using (var z = new ZipReader(zip)) Check("rights and links are read from the archive", z.Entries.Count == 3 && z.Entries[0].Mode == File755 && !z.Entries[1].IsLink && z.Entries[2].IsLink);
        Files.Extract(zip, to, new Job("x"), CancellationToken.None);
        Check("the archive is unpacked", File.ReadAllText(Path.Combine(to, "p", "bin", "tool")) == "run" && File.ReadAllText(Path.Combine(to, "p", "lib", "link")) == (Os.Windows ? "../bin/tool" : "run"));
#if NET
        if (!OperatingSystem.IsWindows())
        {
            Check("programs can be started, texts cannot", (File.GetUnixFileMode(Path.Combine(to, "p", "bin", "tool")) & UnixFileMode.UserExecute) != 0 && (File.GetUnixFileMode(Path.Combine(to, "p", "readme")) & UnixFileMode.UserExecute) == 0);
            var bad = new[] { new object[] { "p/a", "../../out", LinkMode }, new object[] { "p/a", "/etc", LinkMode }, new object[] { "p/a", "b", LinkMode, "p/a/c", "x", LinkMode } };
            foreach (var entries in bad) { Files.TryDelete(to); File.WriteAllBytes(zip, UnixZip(entries)); Check("unsafe link is refused: " + entries[1], Error(() => Files.Extract(zip, to, new Job("x"), CancellationToken.None)) is UserException); }
            var outside = Path.Combine(work, "outside"); Directory.CreateDirectory(outside); File.WriteAllText(Path.Combine(outside, "keep"), "x");
            var folder = Path.Combine(work, "links"); Directory.CreateDirectory(folder); Directory.CreateSymbolicLink(Path.Combine(folder, "l"), outside);
            Check("deleting a folder does not follow links", Files.TryDelete(folder) && File.Exists(Path.Combine(outside, "keep")));
        }
        // A JDK for Linux and macOS is a .tar.gz file.
        var jdk = Path.Combine(work, "tar", "jdk-21", "bin"); Directory.CreateDirectory(jdk); File.WriteAllText(Path.Combine(jdk, "javac"), "x");
        var tar = Path.Combine(work, "jdk.tar.gz");
        using (var s = File.Create(tar)) using (var g = new GZipStream(s, CompressionMode.Compress)) System.Formats.Tar.TarFile.CreateFromDirectory(Path.Combine(work, "tar"), g, false);
        var untar = Path.Combine(work, "untar");
        Files.Extract(tar, untar, new Job("x"), CancellationToken.None);
        Check(".tar.gz is unpacked", File.ReadAllText(Path.Combine(untar, "jdk-21", "bin", "javac")) == "x");
        File.WriteAllText(tar, "not an archive"); Files.TryDelete(untar);
        Check("broken .tar.gz: clear error", Error(() => Files.Extract(tar, untar, new Job("x"), CancellationToken.None)) is UserException);
#endif
        Func<string, string> archive = os => "<archive><complete><size>1</size><checksum>0</checksum><url>" + (os ?? "any") + ".zip</url></complete>" + (os == null ? "" : "<host-os>" + os + "</host-os>") + "</archive>";
        Func<string, string> package = archives => "<r><remotePackage path=\"p\"><revision><major>1</major></revision><archives>" + archives + "</archives></remotePackage></r>";
        Func<string, string, string> pick = (xml, os) => { var c = new Catalog(); Repository.Parse(xml, new Uri("http://x/"), c, os); return c.Packages.Count == 0 ? "" : c.Packages[0].FileName; };
        var all = package(archive("linux") + archive("macosx") + archive("windows"));
        Check("each system gets its own archive", new[] { "windows", "linux", "macosx" }.All(os => pick(all, os) == os + ".zip"));
        Check("an archive for every system, and a package for another system", pick(package(archive(null)), "linux") == "any.zip" && pick(package(archive("windows")), "linux") == "");
        Check("the default folder is outside this test", Path.IsPathRooted(Sdk.DefaultPath) && !Sdk.DefaultPath.StartsWith(work));
    }

    /// <summary>A pretend repository with a long list, for testing the window.</summary>
    static void ServeForever(string portFile)
    {
        Site["small.zip"] = Zip("p", 300, "small"); Site["big.zip"] = Zip("p", 2500, "big"); Site["img.zip"] = Zip("p", 20, "img");
        slow = 25;
        var b = new StringBuilder();
        b.Append(Pkg("cmdline-tools;latest", "24.0", "small.zip")).Append(Pkg("platform-tools", "37.0", "small.zip")).Append(Pkg("platforms;android-36", "2.0", "small.zip")).Append(Pkg("platforms;android-37.0", "1.0", "small.zip"));
        b.Append(Pkg("build-tools;36.1.0", "36.1", "small.zip")).Append(Pkg("build-tools;37.0.0", "37.0", "small.zip")).Append(Pkg("ndk;28.2.13676358", "28.2", "big.zip")).Append(Pkg("cmake;4.1.2", "4.1", "small.zip", new string('0', 40)));
        for (var i = 1; i <= 3000; i++) b.Append(Pkg("system-images;android-" + (20 + i % 17) + ";tag" + i + ";x86_64", "1.0", "img.zip"));
        Site["repository2-3.xml"] = Encoding.UTF8.GetBytes("<sdk:sdk-repository xmlns:sdk=\"http://schemas.android.com/sdk/android/repo/repository2/03\" xmlns:generic=\"http://schemas.android.com/repository/android/generic/02\"><license id=\"test-license\" type=\"text\">These are pretend terms for a test.</license>" + b + "</sdk:sdk-repository>");
        Site["addons_list-6.xml"] = Encoding.UTF8.GetBytes("<l><site><url>none.xml</url></site></l>"); Site["none.xml"] = Encoding.UTF8.GetBytes("<r>" + Pkg("extras;test", "1.0", "img.zip") + "</r>");
        File.WriteAllText(portFile, Start());
        Thread.Sleep(150000);
    }

    /// <summary>Google's real program on a throwaway SDK. Nothing that needs a license is installed.</summary>
    static void Tools(string work, string clt)
    {
        Files.TryDelete(work);
        var root = Path.Combine(work, "sdk");
        Directory.CreateDirectory(Path.Combine(root, "cmdline-tools"));
        Proc.Run("robocopy.exe", "\"" + clt + "\" \"" + Path.Combine(root, "cmdline-tools", "latest") + "\" /E /NFL /NDL", null, l => { }, CancellationToken.None);
        var cat = new Repository(Path.Combine(work, "cache")).Load(CancellationToken.None).Result;
        var p = cat.Find("platforms;android-36", false);
        // A stand-in folder with the package.xml that this app writes. Reading it is what matters here.
        var dir = Path.Combine(root, "platforms", "android-36");
        Directory.CreateDirectory(dir);
        typeof(Sdk).GetMethod("WritePackageXml", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(new Sdk(root), new object[] { p, cat, dir });
        var tools = new GoogleTools(root);
        Check("finds Android CLI", tools.Find().EndsWith("android.exe"));
        var list = tools.List(false, CancellationToken.None);
        Check("the real tool reads our package.xml", list.Installed.Any(x => x.Path == p.Path && Revision.Parse(x.Version).CompareTo(p.Revision) == 0), string.Join(",", list.Installed.Select(x => x.Path + " " + x.Version)));
        var items = GoogleTools.Join(list, cat, new Sdk(root).Scan());
        Check("joined with sizes", items.Count > 200 && items.Count(i => i.SizeText != "") > items.Count * 9 / 10, items.Count(i => i.SizeText != "") + "/" + items.Count);
        Check("install without license is refused", Error(() => tools.Install(p, cat, new Job("x"), l => { }, CancellationToken.None)) is LicenseRequiredException);
        var job = new Job("x");
        tools.Uninstall(p.Path, job, l => { }, CancellationToken.None);
        Check("real uninstall", !Directory.Exists(dir));
        tools.Uninstall("cmdline-tools;latest", job, l => Console.WriteLine("      " + l), CancellationToken.None);
        Check("the tool changed its own folder by running from a copy", tools.Find() == null);
        Check("the copy was deleted", Directory.GetDirectories(Path.GetTempPath(), "sdkm-*").Length == 0);
    }

    /// <summary>The real Flutter with separate settings.</summary>
    static void FlutterReal(string work, string jdk)
    {
        Files.TryDelete(work);
        Directory.CreateDirectory(work);
        Proc.Environment["APPDATA"] = work;
        var f = new Flutter(Flutter.Find());
        var none = CancellationToken.None;
        Check("all platforms are on by default", Flutter.Platforms().All(p => p.Enabled));
        var windows = Flutter.Platforms().Single(p => p.Id == "windows");
        Wait(f.SetPlatform(windows, false, none));
        Check("Windows switched off", !Flutter.Platforms().Single(p => p.Id == "windows").Enabled && Flutter.Platforms().Count(p => p.Enabled) == 5);
        Wait(f.LinkSdk(Sdk.DefaultPath, none));
        Wait(f.LinkJdk(jdk, none));
        Check("SDK and JDK linked", Flutter.Setting("android-sdk") == Sdk.DefaultPath && Flutter.Setting("jdk-dir") == jdk);
        var brave = Browsers.Detect().First();
        Proc.Environment["CHROME_EXECUTABLE"] = brave.Path;
        var lines = new List<string>();
        f.Run("doctor -v", lines.Add, none).Wait();
        var doc = Flutter.ParseDoctor(lines);
        foreach (var s in doc) Console.WriteLine("      " + s.Status + "  " + s.Title);
        Check("doctor: no Visual Studio section after switching Windows off", doc.Count > 3 && !doc.Any(s => s.Title.StartsWith("Visual Studio")));
        Check("doctor: web works with " + brave.Name, doc.Single(s => s.Title.StartsWith("Chrome")).Status == "ok");
        Check("doctor: uses the linked JDK", doc.Any(s => s.Title.StartsWith("Android") && Regex.IsMatch(s.Details, @"Java version .*21\.")), doc.First(s => s.Title.StartsWith("Android")).Details);
        Wait(f.SetPlatform(windows, true, none));
        Check("Windows switched on again", Flutter.Platforms().All(p => p.Enabled));
        Check("a bad SDK path does not crash", Error(() => Browsers.Use(@"C:\Windows\notepad.exe")) is UserException);
    }

    static void Data(string d)
    {
        Console.WriteLine("-- real files saved from Google");
        var c = new Catalog();
        Repository.Parse(File.ReadAllText(Path.Combine(d, "repo.xml")), new Uri(Repository.Official + "repository2-3.xml"), c);
        Check("license value equals the one Android tools write", Sdk.LicenseHash(c.Licenses["android-sdk-license"]) == "24333f8a63b6825ea9c5514f83c2829b004d1fee" && Sdk.LicenseHash(c.Licenses["android-sdk-preview-license"]) == "84831b9409646a918e30573bab4c9c91346d8abd");
        var clt = c.Find("cmdline-tools;latest", false);
        Check("command-line tools file and checksum", clt.FileName.Contains("win") && Http.Hash(Path.Combine(d, "clt.zip"), "sha1", CancellationToken.None) == clt.Checksum, clt.FileName);
        var cli = GoogleTools.Parse(File.ReadAllText(Path.Combine(d, "list.txt")));
        Check("Android CLI list", cli.Installed.Count == 0 && cli.Available.Count > 600 && cli.Available.Any(p => p.Path == "platforms;android-36" && p.Name == "Android SDK Platform 36"), cli.Available.Count + "");
        var mine = c.Packages.Where(p => p.Channel == 0 && !p.Obsolete).Select(p => p.Path).Distinct().ToList();
        var theirs = new HashSet<string>(cli.Available.Select(p => p.Path));
        var lost = mine.Where(p => !theirs.Contains(p)).ToList();
        Check("our reading agrees with Android CLI", lost.Count < 5, lost.Count + ": " + string.Join(", ", lost.Take(8)));
        Console.WriteLine("      packages here " + mine.Count + ", not listed by the CLI: " + string.Join(", ", lost));
        var tools = new GoogleTools(Path.Combine(d, "toolsdk"));
        Directory.CreateDirectory(Path.Combine(d, "toolsdk", "cmdline-tools"));
        var jdk = JdkManager.ParseRelease(File.ReadAllText(Path.Combine(d, "jdk.json")), 21);
        Check("JDK release", jdk.Url.StartsWith("https://github.com/adoptium/") && jdk.Sha256.Length == 64 && jdk.FileName.EndsWith(".zip"), jdk.Url);
    }

    static void Online(string work)
    {
        Console.WriteLine("-- this computer (read only) and the official servers");
        var real = Sdk.Detect(Flutter.Setting("android-sdk"));
        Console.WriteLine("      SDK: " + string.Join(", ", real));
        var watch = Stopwatch.StartNew();
        var cat = new Repository(Path.Combine(work, "official"), Repository.Official).Load(CancellationToken.None).Result;
        Check("official lists", cat.Packages.Count > 500 && cat.Warnings.Count == 0 && cat.FromCache == null, cat.Packages.Count + " " + string.Join("|", cat.Warnings));
        Console.WriteLine("      " + cat.Packages.Count + " packages in " + watch.ElapsedMilliseconds + " ms, " + cat.Licenses.Count + " licenses");
        if (real.Count > 0)
        {
            var local = new Sdk(real[0]).Scan();
            var items = cat.Join(local, false);
            foreach (var i in items.Where(i => i.Local != null)) Console.WriteLine("      " + i.Path + "  " + i.VersionText + "  " + i.State);
            Check("installed packages found", local.Count > 5);
            foreach (var l in cat.Licenses) Console.WriteLine("      license " + l.Key + " accepted: " + new Sdk(real[0]).IsAccepted(l.Key, l.Value));
        }
        var bat = Flutter.Find();
        Check("Flutter found", bat != null);
        if (bat != null) { var f = new Flutter(bat); var n = f.Needs(); Console.WriteLine("      " + bat + " " + f.Version + " needs " + n.CompileSdk + " / " + n.Ndk); }
        foreach (var b in Browsers.Detect()) Console.WriteLine("      browser " + b.Name + "  " + b.Path);
        var root = Path.Combine(work, "jdk");
        var m = new JdkManager(root);
        foreach (var j in m.Detect(new string[0])) Console.WriteLine("      " + j.Title + "  " + j.Vendor + "  " + j.Path);
        var rel = m.Releases(CancellationToken.None).Result;
        Check("JDK 17, 21 and 25 offered", rel.Select(r => r.Major).SequenceEqual(new[] { 17, 21, 25 }));
        var job = new Job("jdk"); var last = "";
        job.PropertyChanged += (s, e) => { if (job.State == JobState.Downloading && job.Speed > 0) last = job.Detail; };
        watch.Restart();
        var r21 = rel.Single(r => r.Major == 21);
        Check("no JDK here yet", !m.IsCurrent(r21));
        var info = m.Install(r21, job, CancellationToken.None).Result;
        Console.WriteLine("      last progress: " + last + "   total " + watch.ElapsedMilliseconds + " ms");
        Check("JDK 21 downloaded, checked and unpacked", info != null && info.Major == 21 && info.Vendor.Contains("Adoptium"), info == null ? "null" : info.Version);
        Check("the same JDK is not downloaded again", m.IsCurrent(r21));
        var v = "";
        Proc.Run(Path.Combine(info.Path, @"bin\java.exe"), "-version", null, l => v += l + "\n", CancellationToken.None);
        Check("the JDK runs", v.Contains("Temurin"), v);
    }
}
