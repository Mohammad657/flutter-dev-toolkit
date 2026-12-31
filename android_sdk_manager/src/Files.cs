using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace SdkManager
{
    /// <summary>File work that is safe with long paths, locked files and broken archives.</summary>
    public static class Files
    {
        static string Long(string p) { p = Path.GetFullPath(p); return !Os.Windows || p.StartsWith(@"\\") ? p : @"\\?\" + p; }

        public static void CheckSpace(string folder, long bytes)
        {
            var root = Path.GetPathRoot(Path.GetFullPath(folder));
            if (root.StartsWith(@"\\")) return; // a network share
            // Other systems have disks inside folders, and the folder may not exist yet.
            if (!Os.Windows) for (root = Path.GetFullPath(folder); !Directory.Exists(root);) root = Path.GetDirectoryName(root);
            var free = new DriveInfo(root).AvailableFreeSpace;
            if (free < bytes) throw new UserException(Lang.T("المساحة لا تكفي على القرص ") + root + Lang.T(" المطلوب نحو ") + Format.Size(bytes) + Lang.T(" والمتاح ") + Format.Size(free) + ".");
        }

        public static void Extract(string zip, string target, Job job, CancellationToken ct)
        {
            if (zip.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)) { ExtractTar(zip, target, ct); return; }
            try
            {
                using (var archive = new ZipReader(zip))
                {
                    var total = Math.Max(1, archive.Entries.Sum(e => e.Length));
                    CheckSpace(target, total + (50L << 20));
                    var root = Os.Trim(Path.GetFullPath(target)) + Path.DirectorySeparatorChar;
                    long done = 0;
                    var links = new Dictionary<string, string>();
                    var buffer = new byte[1 << 17];
                    foreach (var e in archive.Entries)
                    {
                        ct.ThrowIfCancellationRequested();
                        var name = e.Name.Replace('/', Path.DirectorySeparatorChar);
                        var path = Long(Path.Combine(root, name));
                        // Never write outside the target, whatever the archive says.
                        if (Path.IsPathRooted(name) || name.Split('/', '\\').Contains("..") || Os.Windows && name.Contains(":")) throw Unsafe(e.Name);
                        if (name.EndsWith(Path.DirectorySeparatorChar + "")) { Directory.CreateDirectory(path); continue; }
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        if (e.IsLink && !Os.Windows)
                        {
                            if (e.Length > 4096) throw Unsafe(e.Name);
                            using (var text = new MemoryStream()) { archive.CopyTo(e, text, buffer, n => done += n); links[path] = Encoding.UTF8.GetString(text.ToArray()); }
                            continue;
                        }
                        using (var to = new FileStream(path, FileMode.Create, FileAccess.Write))
                            archive.CopyTo(e, to, buffer, n =>
                            {
                                ct.ThrowIfCancellationRequested();
                                done += n;
                                job.ReportPercent(100.0 * done / total);
                            });
                        Os.SetMode(path, e.Mode);
                    }
                    // Links come last and never inside each other, so no file is written through one of them. All are checked before the first one is made.
                    foreach (var l in links)
                    {
                        var full = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(l.Key), l.Value));
                        if (Path.IsPathRooted(l.Value) || !(full + "/").StartsWith(root, StringComparison.Ordinal) || Directory.Exists(l.Key)) throw Unsafe(l.Key.Substring(root.Length));
                    }
                    foreach (var l in links) Os.Link(l.Key, l.Value);
                }
            }
            catch (InvalidDataException e) { throw new UserException(Lang.T("تعذّر فك ضغط الملف ") + Path.GetFileName(zip) + Lang.T(".\nالسبب: ") + e.Message, e); }
        }

        static UserException Unsafe(string name) { return new UserException(Lang.T("الأرشيف يحتوي مسارًا غير آمن: ") + name); }

        /// <summary>JDK archives for Linux and macOS. The class of .NET refuses paths and links that leave the folder.</summary>
        static void ExtractTar(string file, string target, CancellationToken ct)
        {
#if NET
            Directory.CreateDirectory(target);
            using (var from = File.OpenRead(file))
            using (var unpacked = new System.IO.Compression.GZipStream(from, System.IO.Compression.CompressionMode.Decompress))
                try { System.Formats.Tar.TarFile.ExtractToDirectoryAsync(unpacked, target, false, ct).GetAwaiter().GetResult(); }
                catch (Exception e) when (e is InvalidDataException || e is EndOfStreamException || e is IOException) { throw new UserException(Lang.T("تعذّر فك ضغط الملف ") + Path.GetFileName(file) + Lang.T(".\nالسبب: ") + e.Message, e); }
#else
            throw new NotSupportedException();
#endif
        }

        /// <summary>Puts a new folder in place of the old one. The old one comes back if anything fails.</summary>
        public static void Replace(string source, string target, string trash)
        {
            string old = null;
            if (Directory.Exists(target))
            {
                old = Path.Combine(trash, "old-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                Move(target, old);
            }
            else Directory.CreateDirectory(Path.GetDirectoryName(target));
            try { Move(source, target); }
            catch { if (old != null) Directory.Move(Long(old), Long(target)); throw; }
            if (old != null) TryDelete(old);
        }

        /// <summary>Renaming fails as a whole when a file is in use, so nothing is left half moved.</summary>
        public static void Move(string source, string target)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            for (var attempt = 1; ; attempt++)
            {
                try { Directory.Move(Long(source), Long(target)); return; }
                catch (Exception e)
                {
                    if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                    // Antivirus programs hold new files for a moment.
                    if (attempt < 6) { Thread.Sleep(attempt * 150); continue; }
                    var users = LockedBy(source);
                    throw new UserException(Lang.T("المجلد مستخدم الآن ولا يمكن تغييره: ") + source + "\n" + (users.Count > 0
                        ? Lang.T("البرامج التي تستخدمه: ") + string.Join(Lang.T("، "), users) + Lang.T(". أغلقها ثم أعد المحاولة.")
                        : Lang.T("أغلق المحاكي وAndroid Studio والمحررات والطرفيات المفتوحة في هذا المجلد، ثم أعد المحاولة.")), e);
                }
            }
        }

        public static bool TryDelete(string folder)
        {
            for (var attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    if (!Directory.Exists(Long(folder))) return true;
                    // Only Windows refuses to delete read-only files. Elsewhere this would follow links out of the folder.
                    if (Os.Windows) foreach (var f in Directory.EnumerateFiles(Long(folder), "*", SearchOption.AllDirectories))
                        if ((File.GetAttributes(f) & FileAttributes.ReadOnly) != 0) File.SetAttributes(f, FileAttributes.Normal);
                    Directory.Delete(Long(folder), true);
                    return true;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                Thread.Sleep(200);
            }
            return false; // left in .temp and removed on the next operation
        }

        // Restart Manager tells which programs use a file.
        [StructLayout(LayoutKind.Sequential)] struct UniqueProcess { public int Id; public System.Runtime.InteropServices.ComTypes.FILETIME Start; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct ProcessInfo
        {
            public UniqueProcess Process;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string AppName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string ServiceName;
            public int Type; public uint Status, Session; [MarshalAs(UnmanagedType.Bool)] public bool Restartable;
        }
        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmStartSession(out uint session, int flags, StringBuilder key);
        [DllImport("rstrtmgr.dll")] static extern int RmEndSession(uint session);
        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(uint session, uint files, string[] names, uint apps, UniqueProcess[] a, uint services, string[] s);
        [DllImport("rstrtmgr.dll")] static extern int RmGetList(uint session, out uint needed, ref uint count, [In, Out] ProcessInfo[] info, ref uint reasons);

        public static List<string> LockedBy(string folder)
        {
            var result = new List<string>();
            if (!Os.Windows) return result; // files in use can be moved there
            uint session;
            if (RmStartSession(out session, 0, new StringBuilder(64)) != 0) return result;
            try
            {
                var files = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Where(f => f.Length < 250)
                    .OrderByDescending(f => f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).Take(2000).ToArray();
                if (files.Length == 0 || RmRegisterResources(session, (uint)files.Length, files, 0, null, 0, null) != 0) return result;
                uint needed, count = 32, reasons = 0;
                var info = new ProcessInfo[count];
                if (RmGetList(session, out needed, ref count, info, ref reasons) != 0) return result;
                for (var i = 0; i < count; i++) result.Add(info[i].AppName + " (" + info[i].Process.Id + ")");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            finally { RmEndSession(session); }
            return result.Distinct().ToList();
        }
    }

    public static class Folders
    {
        public static string Local { get { return Os.Local; } }
        public static string Roaming { get { return Os.Config; } }
    }

    /// <summary>The variables of the user. The scope is changed only by tests.</summary>
    public static class UserEnv
    {
        public static EnvironmentVariableTarget Scope = Os.Windows ? EnvironmentVariableTarget.User : EnvironmentVariableTarget.Process;
        public static string Get(string name) { return Environment.GetEnvironmentVariable(name, Scope); }
        public static void Set(string name, string value)
        {
            if (!Os.Windows) throw new UserException(Lang.T("هذا النظام لا يحفظ المتغيرات للمستخدم. أضف المتغير إلى ملف إعدادات الطرفية: ") + name);
            Environment.SetEnvironmentVariable(name, value, Scope);
        }
    }

    /// <summary>Runs a console program without a window.</summary>
    public static class Proc
    {
        /// <summary>Extra variables for every program, used by the tests to protect the real settings.</summary>
        public static readonly Dictionary<string, string> Environment = new Dictionary<string, string>();

        /// <summary>.NET Framework takes this encoding for the input of a program. On a computer that uses UTF-8 it would send a byte order mark first, and the program would not understand the answer.</summary>
        static void PlainInput()
        {
#if !NET
            var f = typeof(Console).GetField("_inputEncoding", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (f != null && f.FieldType == typeof(System.Text.Encoding)) f.SetValue(null, new System.Text.UTF8Encoding(false));
#endif
        }

        public static int Run(string file, string args, string workDir, Action<string> line, CancellationToken ct, string input = null, IDictionary<string, string> env = null)
        {
            var info = Os.Command(file, args);
            info.WorkingDirectory = workDir ?? Path.GetTempPath();
            // Changes that the user made in this app are not in the variables of this process yet.
            if (Os.Windows) foreach (var name in new[] { "JAVA_HOME", "CHROME_EXECUTABLE", "ANDROID_HOME" })
            {
                var v = Os.SavedVariable(name);
                if (string.IsNullOrEmpty(v)) info.EnvironmentVariables.Remove(name); else info.EnvironmentVariables[name] = v;
            }
            Os.AddGit(info);
            foreach (var kv in Environment.Concat(env ?? new Dictionary<string, string>())) info.EnvironmentVariables[kv.Key] = kv.Value;
            ct.ThrowIfCancellationRequested();
            using (var p = new Process { StartInfo = info })
            {
                PlainInput();
                try { p.Start(); }
                catch (System.ComponentModel.Win32Exception e) { throw new UserException(Lang.T("تعذّر تشغيل ") + Path.GetFileName(file) + ": " + e.Message, e); }
                var gate = new object();
                var readers = new[] { p.StandardOutput, p.StandardError }.Select(r => { var t = new Thread(() => ReadLines(r, s => { lock (gate) line(s); })) { IsBackground = true }; t.Start(); return t; }).ToList();
                using (ct.Register(() => Os.Kill(p, true)))
                {
                    try { if (input != null) p.StandardInput.Write(input); p.StandardInput.Close(); }
                    catch (IOException) { } // the program did not want input
                    p.WaitForExit();
                }
                // Programs left behind, such as the adb server, may keep the pipe open.
                foreach (var t in readers) t.Join(3000);
                ct.ThrowIfCancellationRequested();
                return p.ExitCode;
            }
        }

        /// <summary>Progress bars rewrite a line with \r, so \r ends a line too.</summary>
        static void ReadLines(StreamReader r, Action<string> line)
        {
            var b = new StringBuilder();
            try
            {
                for (int c; (c = r.Read()) >= 0;)
                {
                    if (c != '\r' && c != '\n') { b.Append((char)c); continue; }
                    if (b.Length > 0) line(b.ToString());
                    b.Clear();
                }
                if (b.Length > 0) line(b.ToString());
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
        }

    }
}
