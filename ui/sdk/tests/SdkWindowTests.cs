using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using AndroidSdkApp;
using SdkManager;
using static Harness;

/// <summary>The same checks as in gui.ps1, and more, on every system. The repository, Flutter and the JDK are pretend ones, and settings and variables are separate copies.</summary>
static class SdkWindowTests
{
    class Setup { public static AppBuilder BuildAvaloniaApp() { return Without<App>(); } }
    static string address;

    static Task Main(string[] a)
    {
        Directory.CreateDirectory(a[0]); var file = Path.Combine(Path.GetTempPath(), "sdk-window-" + Guid.NewGuid().ToString("N"));
        new Thread(() => CoreTests.ServeForever(file)) { IsBackground = true }.Start();
        while (address == null) { Thread.Sleep(50); try { if (File.Exists(file) && File.ReadAllText(file) is { Length: > 0 } s) address = s; } catch (IOException) { } }
        File.Delete(file);
        UserEnv.Scope = EnvironmentVariableTarget.Process; Environment.SetEnvironmentVariable("CHROME_EXECUTABLE", null);
        return Run(a, typeof(Setup), Window);
    }

    /// <summary>Remembers what it is asked in calls.txt, and has one problem in its doctor.</summary>
    static string FlutterProgram(string folder)
    {
        var root = Path.Combine(folder, "flutter"); var gradle = Os.Join(root, "packages/flutter_tools/gradle/src/main/kotlin"); Directory.CreateDirectory(gradle); Directory.CreateDirectory(Os.Join(root, "bin/cache"));
        File.WriteAllText(Path.Combine(gradle, "FlutterExtension.kt"), "val compileSdkVersion: Int = 36\nval minSdkVersion: Int = 24\nval targetSdkVersion: Int = 36\nval ndkVersion: String = \"28.2.13676358\"\n");
        File.WriteAllText(Os.Join(root, "packages/flutter_tools/pubspec.yaml"), "name: flutter_tools\n"); File.WriteAllText(Os.Join(root, "bin/cache/flutter.version.json"), "{\"flutterVersion\": \"3.50.4\"}");
        var program = Os.Join(root, "bin/" + Os.Script("flutter"));
        File.WriteAllText(program, Os.Windows ? "@echo off\r\necho %*>>\"%~dp0calls.txt\"\r\nif \"%2\"==\"config\" exit /b 0\r\necho [+] Flutter ^(Channel stable, 3.50.4^)\r\necho [!] Android toolchain - develop for Android devices\r\necho     X Pretend problem\r\n"
            : "#!/bin/sh\necho \"$*\" >> \"$(dirname \"$0\")/calls.txt\"\n[ \"$2\" = config ] && exit 0\necho '[+] Flutter (Channel stable, 3.50.4)'\necho '[!] Android toolchain - develop for Android devices'\necho '    X Pretend problem'\n");
        Os.SetMode(program, 0x1ED); return program;
    }

    static string Jdk(string folder)
    {
        var root = Path.Combine(folder, "jdk-21"); Directory.CreateDirectory(Path.Combine(root, "bin"));
        File.WriteAllText(Path.Combine(root, "release"), "JAVA_VERSION=\"21.0.5\"\nIMPLEMENTOR=\"Pretend\"\n"); File.WriteAllText(Os.Join(root, "bin/" + Os.Program("javac")), "");
        return root;
    }

    static async Task Window(string language, bool dark)
    {
        var folder = Path.Combine(Work, language + (dark ? "-dark" : "-light")); var sdk = Path.Combine(folder, "sdk"); var account = Path.Combine(folder, "account"); Directory.CreateDirectory(Path.Combine(account, "FlutterSdkManager"));
        foreach (var v in new[] { "LOCALAPPDATA", "APPDATA", "XDG_CONFIG_HOME" }) Environment.SetEnvironmentVariable(v, account);
        Environment.SetEnvironmentVariable("JAVA_HOME", null);
        // Outside Windows, an old settings file of Flutter in the home folder would win.
        Proc.Environment["XDG_CONFIG_HOME"] = account;
        string flutter = FlutterProgram(folder), jdk = Jdk(folder), calls = Path.Combine(Path.GetDirectoryName(flutter), "calls.txt");
        File.WriteAllText(Path.Combine(account, "FlutterSdkManager", "settings.json"), JsonSerializer.Serialize(new { SdkPath = sdk, FlutterPath = flutter, Theme = "", JdkRoot = "", Previews = false, UseGoogleTools = false, ExtraJdks = new[] { jdk } }));
        // An older version, to see the update.
        Directory.CreateDirectory(Path.Combine(sdk, "platform-tools")); File.WriteAllText(Os.Join(sdk, "platform-tools/source.properties"), "Pkg.Desc=Old tools\nPkg.Revision=30.0.1\n");
        var model = new SdkModel(address, "http://127.0.0.1:9/"); var w = new MainWindow(model); w.Show(); string opened = null; model.OpenFolder = p => { opened = p; return Task.CompletedTask; };
        await Until(() => !model.Loading && model.Packages.Count > 3000, "the list"); await Settle(w);
        Check("the direction follows the language", w.FlowDirection == (language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight));
        Check("the home page shows what is missing", model.Steps.Count == 5 && model.Steps[0].Done && model.Steps.Count(s => s.Next) == 1 && model.Steps[1].Next && model.SdkPath == sdk && !model.HasBanner, model.Banner);
        Page(w, "1-home", language, dark);
        await Click(w, "OpenSdk"); Check("the folder opens", opened == sdk);

        // All packages
        await Click(w, "NavPackages"); var list = Get<ListBox>(w, "Packages"); Check("only visible rows exist in memory", list.GetVisualDescendants().OfType<ListBoxItem>().Count() is > 3 and < 60);
        await Type(w, "Search", "tag2999 x86"); await Until(() => model.Packages.Count == 1, "search"); Check("search by several words", model.PackagesSummary.Contains("1"));
        await Type(w, "Search", "zzzz"); await Until(() => model.HasNoPackages, "no result"); await Settle(w); Check("empty result is explained", Shown(Get<TextBlock>(w, "PackagesEmptyText")));
        await Type(w, "Search", "platform-tools"); await Until(() => model.Packages.Count == 1, "search"); Check("update is shown", model.Packages[0].Warn); await Settle(w);
        list.SelectedIndex = 0; list.ContainerFromIndex(0).Focus(); await Settle(w); w.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, null); await Settle(w); Check("the space key chooses a package", model.Packages[0].Selected && Get<Button>(w, "InstallPackages").IsEffectivelyEnabled);
        Page(w, "2-packages", language, dark); model.Packages[0].Selected = false;
        await Type(w, "Search", ""); await Until(() => model.Packages.Count > 3000, "search"); model.StateFilter = 2; await Settle(w); Check("only updates", model.Packages.Count == 1); model.StateFilter = 0; model.CategoryFilter = 1; await Settle(w); Check("only platforms", model.Packages.Count == 2); model.CategoryFilter = 0;

        // Essentials with a license
        await Click(w, "NavEssentials"); Check("needed packages are selected", model.CanInstallEssentials && model.Essentials.Where(e => e.Checked).Select(e => e.Chosen.Package.Path).SequenceEqual(new[] { "cmdline-tools;latest", "platform-tools", "platforms;android-36", "build-tools;37.0.0", "ndk;28.2.13676358" }), string.Join(" ", model.Essentials.Where(e => e.Checked).Select(e => e.Chosen.Package.Path)));
        await Click(w, "more_platforms"); Check("all versions of a package", model.Essentials[2].Expanded); Page(w, "3-essentials", language, dark);
        await Click(w, "ModeLatest"); Check("the latest version", model.Essentials[2].Chosen.Package.Path == "platforms;android-37.0"); await Click(w, "ModeRecommended"); Check("what Flutter recommends", model.Essentials[2].Chosen.Package.Path == "platforms;android-36"); await Click(w, "more_platforms");
        await Click(w, "InstallEssentials"); await Until(() => model.HasDialog, "license"); await Settle(w); Check("the license is shown first", model.Dialog.Long.Contains("pretend terms") && model.Jobs.Count == 0); Page(w, "4-license", language, dark);
        await Click(w, "DialogCancel"); await Until(() => model.HasToast, "refused"); Check("reject installs nothing", !Directory.Exists(Path.Combine(sdk, "licenses")) && !Directory.Exists(Path.Combine(sdk, "platforms")) && model.Jobs.Count == 0);
        await Click(w, "InstallEssentials"); await Until(() => model.HasDialog, "license"); await Settle(w); await Click(w, "DialogAccept"); await Until(() => model.OnDownloads && model.HasUnfinished, "downloads"); await Settle(w); Page(w, "5-progress", language, dark);
        if (!dark)
        {
            w.Close(); await Until(() => model.HasDialog, "close question"); await Settle(w); Check("closing asks while packages are installed", w.IsVisible); await Click(w, "DialogCancel"); Check("the window stays", w.IsVisible && model.HasUnfinished);
        }
        for (var i = 0; i < 1600 && model.HasUnfinished; i++) await Task.Delay(25);
        await Settle(w); string Text(string f) { f = Os.Join(sdk, f); return File.Exists(f) ? File.ReadAllText(f) : ""; }
        Check("everything is installed", new[] { "ndk/28.2.13676358", "build-tools/37.0.0", "cmdline-tools/latest", "platforms/android-36" }.All(f => Text(f + "/package.xml").Length > 0) && model.Jobs.All(j => j.Ok), string.Join("; ", model.Jobs.Select(j => j.Title + " " + j.StateText + " " + j.Detail)));
        Check("update replaced the old version", Text("platform-tools/package.xml").Contains("<major>37")); await Until(() => model.Steps[3].Done, "steps");
        await Click(w, "NavEssentials"); Check("nothing is offered twice", !Get<Button>(w, "InstallEssentials").IsEffectivelyEnabled, model.EssentialsSummary);

        // An error, and removing
        await Click(w, "NavPackages"); await Type(w, "Search", "cmake"); await Until(() => model.Packages.Count == 1, "search"); await Settle(w); await Click(w, "cmake;4.1.2"); await Click(w, "InstallPackages"); await Until(() => model.Jobs.Any(j => j.Bad), "failure"); await Settle(w);
        Check("wrong checksum shows an error and a retry", Shown(Get<Button>(w, "retry_cmake;4.1.2")) && model.Jobs[^1].Detail.Length > 5); Check("nothing broken was installed", !Directory.Exists(Path.Combine(sdk, "cmake"))); Page(w, "6-error", language, dark);
        await Click(w, "retry_cmake;4.1.2"); await Until(() => model.Jobs.Count(j => j.Bad) == 1 && !model.HasUnfinished, "second failure"); await Settle(w); await Click(w, "ClearJobs"); Check("finished jobs can be cleared", model.HasNoJobs);
        await Click(w, "NavPackages"); await Type(w, "Search", "build-tools"); await Until(() => model.Packages.Count == 2, "search"); await Settle(w); await Click(w, "build-tools;37.0.0"); await Click(w, "RemovePackages"); await Until(() => model.HasDialog, "remove question"); await Settle(w);
        Check("removal asks first", Directory.Exists(Path.Combine(sdk, "build-tools"))); await Click(w, "DialogCancel"); Check("cancel keeps the package", Directory.Exists(Path.Combine(sdk, "build-tools")) && model.HasNoJobs);
        await Click(w, "RemovePackages"); await Until(() => model.HasDialog, "remove question"); await Settle(w); await Click(w, "DialogAccept"); await Until(() => !model.HasUnfinished && model.Jobs.Count == 1, "remove"); Check("package is removed", !Directory.Exists(Path.Combine(sdk, "build-tools", "37.0.0")), model.Jobs[0].Detail);

        // Licenses
        await Click(w, "NavLicenses"); Check("the accepted license is marked", model.License.Accepted && model.Licenses.Count == 1); Page(w, "7-licenses", language, dark);
        await Click(w, "RejectLicense"); Check("a license can be withdrawn", !model.License.Accepted && Directory.GetFiles(Path.Combine(sdk, "licenses")).All(f => File.ReadAllText(f).Trim().Length == 0)); await Click(w, "AcceptLicense"); Check("and accepted again", model.License.Accepted);

        // JDK and Flutter
        await Click(w, "NavJdk"); await Until(() => model.HasJdkMessage && model.JdkMessage.Contains("Adoptium"), "message"); var mine = model.Jdks.First(j => j.Path == jdk); Check("the JDK is found, and no connection is explained", mine.CanLink && !mine.Linked && mine.Vendor == "Pretend");
        for (var i = 0; i < 400 && !Regex(model.JdkMessage); i++) await Task.Delay(25); await Settle(w); Page(w, "8-jdk", language, dark);
        await Click(w, w.GetVisualDescendants().OfType<Button>().First(b => b.DataContext == model.Jdks.First(j => j.Path == jdk) && (string)b.Tag == "link")); await Until(() => Calls(calls).Contains("jdk-21") && model.CanToggle, "link"); Check("the JDK is linked through Flutter", Calls(calls).Contains("config --jdk-dir") && Calls(calls).Contains("jdk-21"));
        if (Os.Windows)
        {
            var set = model.SetJavaHome(mine.Info); await Until(() => model.HasDialog, "JAVA_HOME"); Check("JAVA_HOME asks first", Environment.GetEnvironmentVariable("JAVA_HOME") == null); model.Answer(true); await set; Check("JAVA_HOME is set", Environment.GetEnvironmentVariable("JAVA_HOME") == jdk && model.Jdks.First(j => j.Path == jdk).Home);
        }
        await Click(w, "NavFlutter"); Check("Flutter is found", model.FlutterTitle == "Flutter 3.50.4" && model.CanLinkSdk && model.Platforms.Count == 6);
        await Click(w, "LinkSdk"); await Until(() => model.CanToggle && Calls(calls).Contains("--android-sdk"), "link the SDK"); await Settle(w);
        await Click(w, "platform_Windows"); await Until(() => Calls(calls).Contains("--no-enable-windows-desktop") && model.CanToggle, "platform"); Check("a platform is switched off through Flutter", true); await Settle(w);
        await Click(w, "RunDoctor"); await Until(() => !model.Checking, "doctor"); await Settle(w); Check("the doctor is shown", model.Doctor.Count == 2 && model.Doctor[0].Ok && model.Doctor[1].Warn && model.Doctor[1].Details.Contains("Pretend"), model.DoctorLog);
        Get<Control>(w, "ShowRaw").BringIntoView(); await Settle(w); Page(w, "9-flutter", language, dark); await Click(w, "ShowRaw"); Check("the whole output", Shown(Get<TextBox>(w, "DoctorLog")));
        await Click(w, "fix_android"); Check("a problem of Android leads to the steps", model.OnHome);

        // Another folder, and the other language
        var other = Path.Combine(folder, "other"); Directory.CreateDirectory(other); model.PickFolder = _ => Task.FromResult(other); await Click(w, "ChangeSdk"); await Until(() => model.HasDialog, "new SDK"); await Settle(w); Check("a new SDK asks first", model.SdkPath == sdk && model.Dialog.Text.Contains(other)); await Click(w, "DialogAccept"); await Until(() => model.SdkPath == other, "new SDK"); Check("the folder is remembered", Settings.Load().SdkPath == other);
        var next = (MainWindow)await OtherLanguage<MainWindow>(w); Check("the language changes and the state stays", !w.IsVisible && next.FlowDirection != w.FlowDirection && model.SdkPath == other && Get<TextBlock>(next, "PageTitle").Text == Lang.T("البداية"));
        next.Width = 980; next.Height = 620; foreach (var p in new[] { 0, 1, 2, 3, 5 }) { model.Page = p; await Settle(next); Page(next, "10-small-" + p, language == "ar" ? "en" : "ar", dark); }
        next.Close(); await Settle(next); Check("the window closes", !next.IsVisible);
    }
    /// <summary>The pretend Flutter can be writing at the same moment. Then the next look finds it.</summary>
    static string Calls(string file) { try { return File.ReadAllText(file); } catch (IOException) { return ""; } }
    static bool Regex(string message) { return System.Text.RegularExpressions.Regex.IsMatch(message, @"\("); }
}
