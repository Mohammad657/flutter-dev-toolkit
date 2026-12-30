using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

/// <summary>Everything that is different between Windows, Linux and macOS: names of programs, folders and processes.</summary>
public static class Os
{
    public static readonly bool Windows = Path.DirectorySeparatorChar == '\\';
    public static readonly bool Mac = !Windows && Directory.Exists("/System/Library/CoreServices");

    /// <summary>The name of the system in the lists of Android packages.</summary>
    public static string AndroidName { get { return Windows ? "windows" : Mac ? "macosx" : "linux"; } }
    /// <summary>The name of the system in the lists of Adoptium.</summary>
    public static string JdkName { get { return Windows ? "windows" : Mac ? "mac" : "linux"; } }

    public static bool Arm
    {
        get
        {
#if NET
            return System.Runtime.InteropServices.RuntimeInformation.OSArchitecture == System.Runtime.InteropServices.Architecture.Arm64;
#else
            return string.Equals(Environment.GetEnvironmentVariable("PROCESSOR_ARCHITEW6432") ?? Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE"), "ARM64", StringComparison.OrdinalIgnoreCase);
#endif
        }
    }

    // ---- Names and folders ----

    /// <summary>A script such as flutter or sdkmanager: a .bat file on Windows, without an ending elsewhere.</summary>
    public static string Script(string name) { return Windows ? name + ".bat" : name; }
    /// <summary>A program such as java.</summary>
    public static string Program(string name) { return Windows ? name + ".exe" : name; }
    /// <summary>Joins a folder and a path that is written with "/".</summary>
    public static string Join(string folder, string path) { return Path.Combine(folder, path.Replace('/', Path.DirectorySeparatorChar)); }
    /// <summary>A folder without the separator at the end. The root "/" stays.</summary>
    public static string Trim(string folder) { var t = Windows ? folder.TrimEnd('\\', '/') : folder.TrimEnd('/'); return t.Length == 0 ? folder : t; }

    /// <summary>Two paths of the same file are equal in this way.</summary>
    public static readonly StringComparison PathCase = Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    public static readonly StringComparer PathComparer = Path.DirectorySeparatorChar == '\\' ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    public static string Home { get { return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); } }
    /// <summary>Settings of programs. The variables are used first, because tests and portable setups change them.</summary>
    public static string Config { get { return Folder("APPDATA", Environment.SpecialFolder.ApplicationData); } }
    /// <summary>Data that belongs to this computer.</summary>
    public static string Local { get { return Folder("LOCALAPPDATA", Environment.SpecialFolder.LocalApplicationData); } }
    static string Folder(string variable, Environment.SpecialFolder folder) { return Environment.GetEnvironmentVariable(variable) ?? Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify); }

    /// <summary>The variables that are saved for the user. Only Windows has them, other systems use the profile of the shell.</summary>
    public static string SavedVariable(string name)
    {
        if (!Windows) return Environment.GetEnvironmentVariable(name);
        return Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User) ?? Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Machine);
    }

    // ---- Finding programs ----

    public static IEnumerable<string> PathFolders(EnvironmentVariableTarget target)
    {
        return (Environment.GetEnvironmentVariable("PATH", target) ?? "").Split(Path.PathSeparator).Select(d => d.Trim().Trim('"')).Where(d => d.Length > 0);
    }

    /// <summary>The file behind a link, such as the one that Homebrew puts in its bin folder.</summary>
    public static string Real(string file)
    {
#if NET
        if (Windows || string.IsNullOrWhiteSpace(file)) return file;
        try { var target = File.ResolveLinkTarget(file, true); if (target != null) return target.FullName; }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
#endif
        return file;
    }

    /// <summary>flutter.bat or flutter, or null. saved: also look in the PATH that is saved in Windows, which programs that are already open do not have yet.</summary>
    public static string FindFlutter(bool saved) { return AllFlutter(saved).FirstOrDefault(); }

    /// <summary>Every Flutter in the PATH and in the usual folders, the one that a terminal would start first.</summary>
    public static IEnumerable<string> AllFlutter(bool saved)
    {
        var dirs = new List<string>();
        if (saved && Windows) { dirs.AddRange(PathFolders(EnvironmentVariableTarget.User)); dirs.AddRange(PathFolders(EnvironmentVariableTarget.Machine)); }
        dirs.AddRange(PathFolders(EnvironmentVariableTarget.Process));
        if (Windows) dirs.AddRange(new[] { @"C:\src\flutter\bin", @"C:\flutter\bin", @"C:\dev\flutter\bin", @"C:\tools\flutter\bin", @"E:\flutter\bin", @"E:\dev\flutter\bin" });
        else dirs.AddRange(new[] { "/opt/flutter/bin", "/usr/local/flutter/bin", "/usr/lib/flutter/bin" });
        dirs.AddRange(new[] { "flutter/bin", "develop/flutter/bin", "development/flutter/bin", "snap/flutter/common/flutter/bin", "fvm/default/bin" }.Select(d => Join(Home, d)));
        return dirs.Select(FlutterIn).Where(p => p != null).Distinct(PathComparer);
    }

    static string FlutterIn(string bin)
    {
        try
        {
            var p = Path.Combine(bin, Script("flutter"));
            if (!File.Exists(p)) return null;
            if (Windows) return p;
            p = Real(p);
            // Some folders have only a small script with this name, which starts the real one.
            return File.Exists(Join(Path.GetDirectoryName(Path.GetDirectoryName(p)), "packages/flutter_tools/pubspec.yaml")) ? p : null;
        }
        catch (ArgumentException) { return null; } // a malformed PATH entry
    }

    /// <summary>Flutter needs Git. A new Git install is not in the PATH of programs that were already open.</summary>
    public static void AddGit(ProcessStartInfo info)
    {
        if (!Windows) return;
        var git = new[] { Environment.GetEnvironmentVariable("ProgramW6432") + @"\Git\cmd", Local + @"\Programs\Git\cmd" }.FirstOrDefault(d => File.Exists(Path.Combine(d, "git.exe")));
        if (git != null) info.EnvironmentVariables["PATH"] = git + ";" + info.EnvironmentVariables["PATH"];
    }

    // ---- Processes ----

    /// <summary>How to start a program or script without a window. The caller reads its output.</summary>
    public static ProcessStartInfo Command(string file, string args)
    {
        var script = Windows && (file.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase));
        var info = script ? new ProcessStartInfo("cmd.exe", "/d /s /c \"\"" + file + "\" " + args + "\"") : new ProcessStartInfo(file, args);
        info.UseShellExecute = false; info.CreateNoWindow = true;
        info.RedirectStandardInput = info.RedirectStandardOutput = info.RedirectStandardError = true;
        info.StandardOutputEncoding = info.StandardErrorEncoding = System.Text.Encoding.UTF8;
        return info;
    }

    /// <summary>Ends a program with everything that it started.</summary>
    public static void Kill(Process p, bool wait)
    {
        try
        {
            if (p.HasExited) return;
#if NET
            if (Windows || Environment.GetEnvironmentVariable("FDT_OLD_KILL") != null) p.Kill(true); else KillTree(p.Id);
            if (wait) p.WaitForExit(5000);
#else
            using (var k = Process.Start(new ProcessStartInfo("taskkill.exe", "/PID " + p.Id + " /T /F") { UseShellExecute = false, CreateNoWindow = true })) if (wait) k.WaitForExit(5000);
#endif
        }
        catch (InvalidOperationException) { } // it ended in the meantime
        catch (System.ComponentModel.Win32Exception) { }
#if NET
        catch (AggregateException) { }
#endif
    }

#if NET
    static void KillTree(int id)
    {
        if (id <= 1) return; // 0 and below would mean a whole group of programs
        var parents = Parents(); var tree = new List<int> { id };
        for (var i = 0; i < tree.Count; i++) tree.AddRange(parents.Where(x => x.Value == tree[i] && x.Key > 1 && !tree.Contains(x.Key)).Select(x => x.Key).ToList());
        // From the top, so that a script cannot start its next program.
        foreach (var x in tree)
            try { using (var p = Process.GetProcessById(x)) p.Kill(); }
            catch (ArgumentException) { } // it ended in the meantime
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
    }

    /// <summary>The parent of every program on Linux and macOS.</summary>
    static Dictionary<int, int> Parents()
    {
        var result = new Dictionary<int, int>(); int id, parent;
        if (Directory.Exists("/proc/self"))
        {
            foreach (var d in Directory.GetDirectories("/proc"))
                try
                {
                    if (!int.TryParse(Path.GetFileName(d), out id)) continue;
                    // 12 (name of the program) S 1 ... The name can have spaces and brackets.
                    var s = File.ReadAllText(d + "/stat"); var f = s.Substring(s.LastIndexOf(')') + 2).Split(' ');
                    if (int.TryParse(f[1], out parent)) result[id] = parent;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            return result;
        }
        using (var p = Process.Start(new ProcessStartInfo("/bin/ps", "-axo pid=,ppid=") { UseShellExecute = false, RedirectStandardOutput = true }))
            for (string line; (line = p.StandardOutput.ReadLine()) != null;)
            {
                var f = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (f.Length == 2 && int.TryParse(f[0], out id) && int.TryParse(f[1], out parent)) result[id] = parent;
            }
        return result;
    }
#endif

    // ---- Files ----

    /// <summary>Gives an unpacked file the rights that the archive has for it. 0 means that the archive has none.</summary>
    public static void SetMode(string file, int mode)
    {
#if NET
        if (!OperatingSystem.IsWindows() && (mode & 0x1FF) != 0) File.SetUnixFileMode(file, (UnixFileMode)(mode & 0x1FF) | UnixFileMode.UserRead | UnixFileMode.UserWrite);
#endif
    }

    /// <summary>Only for a link that stays inside its archive.</summary>
    public static void Link(string file, string target)
    {
#if NET
        if (File.Exists(file)) File.Delete(file);
        File.CreateSymbolicLink(file, target);
#else
        throw new NotSupportedException();
#endif
    }
}
