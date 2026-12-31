using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SdkManager;

namespace FlutterEnvironment
{
    /// <summary>Starts a program and reads what it says. The tests put a pretend one in its place.</summary>
    public class Shell
    {
        public virtual Task<(int Code, string Text)> Run(string file, IEnumerable<string> args, CancellationToken ct, int seconds = 60, string input = null, Action<string> line = null, string folder = null)
        {
            var text = new StringBuilder(); var all = Quote(file, args);
            return Task.Run(() =>
            {
                using var time = CancellationTokenSource.CreateLinkedTokenSource(ct); if (seconds > 0) time.CancelAfter(TimeSpan.FromSeconds(seconds));
                try { var code = Proc.Run(file, all, folder, l => { if (line == null) text.Append(l).Append('\n'); else line(l); }, time.Token, input); return (code, text.ToString().Trim()); }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new UserException(Lang.T("لم يرد البرنامج في الوقت المحدد: ") + Path.GetFileName(file)); }
            }, ct);
        }

        /// <summary>A program that goes on after this one has ended, such as the emulator.</summary>
        public virtual void Detach(string file, IEnumerable<string> args)
        {
            var info = new System.Diagnostics.ProcessStartInfo(file, Quote(file, args)) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(file) };
            try { using var p = System.Diagnostics.Process.Start(info); } catch (System.ComponentModel.Win32Exception e) { throw new UserException(Lang.T("تعذّر تشغيل ") + Path.GetFileName(file) + ": " + e.Message, e); }
        }

        public virtual bool Exists(string file) { return File.Exists(file); }

        /// <summary>The program in the PATH, or null.</summary>
        public virtual string Find(string name)
        {
            foreach (var d in Os.PathFolders(EnvironmentVariableTarget.Process))
                foreach (var n in Os.Windows ? new[] { name + ".exe", name + ".cmd", name + ".bat" } : new[] { name })
                    try { var f = Path.Combine(d, n); if (File.Exists(f)) return f; } catch (ArgumentException) { }
            return null;
        }

        static string Quote(string file, IEnumerable<string> args)
        {
            var script = Os.Windows && !file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
            return string.Join(" ", args.Select(a =>
            {
                // cmd.exe reads some characters also inside quotes. None of our values needs them.
                if (a.IndexOfAny(new[] { '"', '\n', '\r', '\0' }) >= 0 || script && a.Contains('%')) throw new UserException(Lang.T("قيمة غير مسموحة: ") + a);
                return a.Length > 0 && a.All(c => char.IsLetterOrDigit(c) || "-_./:=@,+\\".Contains(c)) ? a : "\"" + (a.EndsWith('\\') ? a + "\\" : a) + "\"";
            }));
        }
    }

    public static class Disk
    {
        /// <summary>The size of everything in a folder. Links are not followed.</summary>
        public static (long Bytes, int Files) Size(string folder, CancellationToken ct = default)
        {
            long bytes = 0; var files = 0; var open = new Stack<string>(); if (Directory.Exists(folder)) open.Push(folder);
            while (open.Count > 0)
            {
                ct.ThrowIfCancellationRequested(); var d = new DirectoryInfo(open.Pop());
                try
                {
                    foreach (var f in d.EnumerateFileSystemInfos())
                    {
                        if (f.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                        if (f is DirectoryInfo) open.Push(f.FullName); else { bytes += ((FileInfo)f).Length; files++; }
                    }
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
            return (bytes, files);
        }

        /// <summary>Deletes a folder. A link in it is removed, but not what it points to.</summary>
        public static void Delete(string folder)
        {
            var d = new DirectoryInfo(folder); if (!d.Exists) return;
            if (d.Attributes.HasFlag(FileAttributes.ReparsePoint)) { d.Delete(); return; }
            foreach (var f in d.EnumerateFileSystemInfos().ToList())
            {
                if (f is DirectoryInfo) { Delete(f.FullName); continue; }
                // Git and Go write read-only files, which Windows does not delete.
                if (f.Attributes.HasFlag(FileAttributes.ReadOnly) && !f.Attributes.HasFlag(FileAttributes.ReparsePoint)) f.Attributes = FileAttributes.Normal;
                f.Delete();
            }
            d.Attributes = FileAttributes.Directory; d.Delete();
        }
    }
}
