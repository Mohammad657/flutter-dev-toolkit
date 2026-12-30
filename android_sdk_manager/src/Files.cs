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
        static string Long(string p) { p = Path.GetFullPath(p); return p.StartsWith(@"\\") ? p : @"\\?\" + p; }

        public static void CheckSpace(string folder, long bytes)
        {
            var root = Path.GetPathRoot(Path.GetFullPath(folder));
            if (root.StartsWith(@"\\")) return; // a network share
            var free = new DriveInfo(root).AvailableFreeSpace;
            if (free < bytes) throw new UserException(Lang.T("المساحة لا تكفي على القرص ") + root + Lang.T(" المطلوب نحو ") + Format.Size(bytes) + Lang.T(" والمتاح ") + Format.Size(free) + ".");
        }

        public static void Extract(string zip, string target, Job job, CancellationToken ct)
        {
            try
            {
                using (var archive = new ZipReader(zip))
                {
                    var total = Math.Max(1, archive.Entries.Sum(e => e.Length));
                    CheckSpace(target, total + (50L << 20));
                    var root = Path.GetFullPath(target).TrimEnd('\\') + "\\";
                    long done = 0;
                    var buffer = new byte[1 << 17];
                    foreach (var e in archive.Entries)
                    {
                        ct.ThrowIfCancellationRequested();
                        var name = e.Name.Replace('/', '\\');
                        var path = Long(Path.Combine(root, name));
                        // Never write outside the target, whatever the archive says.
                        if (Path.IsPathRooted(name) || name.Split('\\').Contains("..") || name.Contains(":")) throw new UserException(Lang.T("الأرشيف يحتوي مسارًا غير آمن: ") + e.Name);
                        if (name.EndsWith("\\")) { Directory.CreateDirectory(path); continue; }
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        using (var to = new FileStream(path, FileMode.Create, FileAccess.Write))
                            archive.CopyTo(e, to, buffer, n =>
                            {
                                ct.ThrowIfCancellationRequested();
                                done += n;
                                job.ReportPercent(100.0 * done / total);
                            });
                    }
                }
            }
            catch (InvalidDataException e) { throw new UserException(Lang.T("تعذّر فك ضغط الملف ") + Path.GetFileName(zip) + Lang.T(".\nالسبب: ") + e.Message, e); }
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
                    foreach (var f in Directory.EnumerateFiles(Long(folder), "*", SearchOption.AllDirectories))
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
        public static string Local { get { return Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } }
        public static string Roaming { get { return Environment.GetEnvironmentVariable("APPDATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData); } }
    }

    /// <summary>The variables of the user. The scope is changed only by tests.</summary>
    public static class UserEnv
    {
        public static EnvironmentVariableTarget Scope = EnvironmentVariableTarget.User;
        public static string Get(string name) { return Environment.GetEnvironmentVariable(name, Scope); }
        public static void Set(string name, string value) { Environment.SetEnvironmentVariable(name, value, Scope); }
    }

    /// <summary>Runs a console program without a window.</summary>
    public static class Proc
    {
        /// <summary>Extra variables for every program, used by the tests to protect the real settings.</summary>
        public static readonly Dictionary<string, string> Environment = new Dictionary<string, string>();

        /// <summary>.NET Framework takes this encoding for the input of a program. On a computer that uses UTF-8 it would send a byte order mark first, and the program would not understand the answer.</summary>
        static void PlainInput()
        {
            var f = typeof(Console).GetField("_inputEncoding", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (f != null && f.FieldType == typeof(System.Text.Encoding)) f.SetValue(null, new System.Text.UTF8Encoding(false));
        }

        public static int Run(string file, string args, string workDir, Action<string> line, CancellationToken ct, string input = null, IDictionary<string, string> env = null)
        {
            var bat = file.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase);
            var info = bat ? new ProcessStartInfo("cmd.exe", "/d /s /c \"\"" + file + "\" " + args + "\"") : new ProcessStartInfo(file, args);
            info.UseShellExecute = false; info.CreateNoWindow = true;
            info.RedirectStandardInput = info.RedirectStandardOutput = info.RedirectStandardError = true;
            info.StandardOutputEncoding = info.StandardErrorEncoding = Encoding.UTF8;
            info.WorkingDirectory = workDir ?? Path.GetTempPath();
            // Changes that the user made in this app are not in the variables of this process yet.
            foreach (var name in new[] { "JAVA_HOME", "CHROME_EXECUTABLE", "ANDROID_HOME" })
            {
                var v = System.Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User) ?? System.Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Machine);
                if (string.IsNullOrEmpty(v)) info.EnvironmentVariables.Remove(name); else info.EnvironmentVariables[name] = v;
            }
            var git = new[] { System.Environment.GetEnvironmentVariable("ProgramW6432") + @"\Git\cmd", Folders.Local + @"\Programs\Git\cmd" }.FirstOrDefault(d => File.Exists(Path.Combine(d, "git.exe")));
            if (git != null) info.EnvironmentVariables["PATH"] = git + ";" + info.EnvironmentVariables["PATH"];
            foreach (var kv in Environment.Concat(env ?? new Dictionary<string, string>())) info.EnvironmentVariables[kv.Key] = kv.Value;
            ct.ThrowIfCancellationRequested();
            using (var p = new Process { StartInfo = info })
            {
                PlainInput();
                try { p.Start(); }
                catch (System.ComponentModel.Win32Exception e) { throw new UserException(Lang.T("تعذّر تشغيل ") + Path.GetFileName(file) + ": " + e.Message, e); }
                var gate = new object();
                var readers = new[] { p.StandardOutput, p.StandardError }.Select(r => { var t = new Thread(() => ReadLines(r, s => { lock (gate) line(s); })) { IsBackground = true }; t.Start(); return t; }).ToList();
                using (ct.Register(() => Kill(p)))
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

        static void Kill(Process p)
        {
            try
            {
                if (p.HasExited) return;
                using (var k = Process.Start(new ProcessStartInfo("taskkill.exe", "/PID " + p.Id + " /T /F") { UseShellExecute = false, CreateNoWindow = true })) k.WaitForExit(5000);
            }
            catch (InvalidOperationException) { }
        }
    }
}
