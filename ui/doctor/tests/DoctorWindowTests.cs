using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ProjectDoctor;
using ProjectDoctorApp;
using SdkManager;
using Toolkit;
using static Harness;

/// <summary>
/// Usage: DoctorWindowTests work-folder [picture-folder [ar|en [light|dark]]]. Uses the real window without a screen, with a pretend computer and project.
/// DoctorWindowTests work-folder --real project-folder jdk-folder [project-folder jdk-folder ...] builds real projects at the same time, each with its own JDK.
/// </summary>
static class DoctorWindowTests
{
    static string work => Work;
    class Setup { public static AppBuilder BuildAvaloniaApp() { return Without<App>(); } }
    static Task Main(string[] a)
    {
        if (a.Length > 3 && a[1] == "--real") return Run(new[] { a[0], Path.Combine(a[0], "shots"), "en", "light" }, typeof(Setup), (_, _) => Task.WhenAll(a.Skip(2).Chunk(2).Select(p => Real(p[0], p[1]))));
        return Run(a, typeof(Setup), Window, () => WriteIcon(Shots));
    }

    /// <summary>Not one of the normal tests: it needs Flutter and the Android SDK, and Gradle may download files.</summary>
    static async Task Real(string project, string jdk)
    {
        var name = Path.GetFileName(Os.Trim(project)); var model = new MainModel(Path.Combine(work, name + "-data")); var w = new MainWindow(model); w.Show();
        await model.Open(project); await Settle(w); Check(name + ": opened", model.HasReport, model.Message);
        model.PickFolder = _ => Task.FromResult(jdk); model.Page = 1; await model.Browse("jdk"); await Settle(w);
        await Click(w, "SaveTools"); await Until(() => model.Idle, "save"); await Settle(w);
        var item = model.Items.First(i => i.Item.Id == "jdk"); Check(name + ": the check uses the chosen JDK", item.Current.Contains("Environment Profile"), item.Current); Console.WriteLine("      " + item.Current + "   " + item.StatusText);
        model.Page = 2; await Settle(w); await Click(w, "BuildButton"); await Until(() => model.HasDialog, "question"); await Settle(w); await Click(w, "DialogAccept"); await Until(() => model.Building, "start");
        while (model.Building) await Task.Delay(250);
        await Settle(w); File.WriteAllText(Path.Combine(work, name + ".log"), model.Log);
        Check(name + ": the real build", model.BuildOk && model.Log.Contains("app-debug.apk"), model.BuildResult + model.Message);
        Page(w, name, "en", false); w.Close(); await Settle(w);
    }

    /// <summary>doctor.png and doctor.ico for shared/assets, from the picture that the window draws.</summary>
    static void WriteIcon(string folder)
    {
        var sizes = new[] { 16, 24, 32, 48, 64, 128, 256 };
        var pictures = sizes.Select(s => { using var b = Logo.Picture(s); using var m = new MemoryStream(); b.Save(m, new Avalonia.Media.Imaging.PngBitmapEncoderOptions()); return m.ToArray(); }).ToList();
        File.WriteAllBytes(Path.Combine(folder, "doctor.png"), pictures[^1]);
        using var w = new BinaryWriter(File.Create(Path.Combine(folder, "doctor.ico")));
        w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)sizes.Length); var at = 6 + 16 * sizes.Length;
        for (var i = 0; i < sizes.Length; i++) { w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)32); w.Write(pictures[i].Length); w.Write(at); at += pictures[i].Length; }
        foreach (var p in pictures) w.Write(p);
    }

    // ---- A pretend project and computer ----

    static string Project(string name)
    {
        var root = Path.Combine(work, name);
        var files = new Dictionary<string, string>
        {
            ["pubspec.yaml"] = "name: my_shop\nenvironment:\n  sdk: ^3.10.0\ndependencies:\n  flutter:\n    sdk: flutter\n",
            ["android/settings.gradle.kts"] = "plugins {\n    id(\"com.android.application\") version \"9.3.1\" apply false\n    id(\"org.jetbrains.kotlin.android\") version \"2.4.20\" apply false\n}\n",
            ["android/app/build.gradle.kts"] = "android {\n    compileSdk = 36\n    defaultConfig {\n        minSdk = 24\n        targetSdk = 36\n    }\n}\n",
            ["android/gradle/wrapper/gradle-wrapper.properties"] = "distributionUrl=https\\://services.gradle.org/distributions/gradle-9.4.0-all.zip\n"
        };
        foreach (var f in files) { var path = Os.Join(root, f.Key); Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, f.Value); }
        return root;
    }

    static string Jdk(string version)
    {
        var root = Path.Combine(work, "tools", "jdk-" + version); Directory.CreateDirectory(Path.Combine(root, "bin"));
        File.WriteAllText(Path.Combine(root, "release"), "JAVA_VERSION=\"" + version + "\"\nIMPLEMENTOR=\"Test\"\n"); File.WriteAllText(Path.Combine(root, "bin", Os.Program("javac")), "");
        return root;
    }

    static string Flutter()
    {
        var root = Path.Combine(work, "tools", "flutter"); var program = Path.Combine(root, "bin", Os.Script("flutter")); Directory.CreateDirectory(Path.GetDirectoryName(program));
        File.WriteAllText(Path.Combine(root, "version"), "3.50.4"); Directory.CreateDirectory(Path.Combine(root, "bin", "cache", "dart-sdk")); File.WriteAllText(Path.Combine(root, "bin", "cache", "dart-sdk", "version"), "3.14.4");
        File.WriteAllText(program, Os.Windows ? "@echo off\r\necho args %*\r\necho java %JAVA_HOME%\r\nping -n 2 127.0.0.1 >nul\r\nif exist \"fail.txt\" exit /b 4\r\nif exist \"slow.txt\" ping -n 30 127.0.0.1 >nul\r\necho Built app-debug.apk\r\n"
            : "#!/bin/sh\necho \"args $*\"\necho \"java $JAVA_HOME\"\nsleep 1\n[ -f fail.txt ] && exit 4\n[ -f slow.txt ] && sleep 30\necho 'Built app-debug.apk'\n");
        Os.SetMode(program, 0x1ED);
        return root;
    }

    static MainModel Model(string name)
    {
        var sdk = Path.Combine(work, "sdk"); Directory.CreateDirectory(Path.Combine(sdk, "licenses")); Directory.CreateDirectory(Path.Combine(sdk, "platforms"));
        File.WriteAllText(Path.Combine(sdk, "licenses", "android-sdk-license"), "\n24333f8a63b6825ea9c5514f83c2829b004d1fee");
        string good = Jdk("21.0.5"), bad = Jdk("27.0.1"), flutter = Flutter();
        return new MainModel(Path.Combine(work, name))
        {
            Releases = (_, _) => Task.FromResult(new List<FlutterRelease>()),
            Repository = () => new Repository(Path.Combine(work, "cache"), "http://127.0.0.1:9/"),
            Detect = p =>
            {
                var m = new Machine { AndroidSdk = sdk, Jdks = { JdkManager.Read(bad), JdkManager.Read(good) }, FlutterJdk = JdkManager.Read(bad), FlutterJdkSource = "JAVA_HOME", Flutters = { FlutterSdk.Read(flutter, "PATH") } };
                m.Packages = _ => new[] { "platforms;android-35", "build-tools;36.0.0", "cmdline-tools;latest" }.Select(x => new LocalPackage { Path = x, Revision = Revision.Parse("1") }).ToList();
                return m;
            }
        };
    }

    // ---- Using the window ----

    static async Task Window(string language, bool dark)
    {
        var name = language + (dark ? "-dark" : "-light");
        var project = Path.GetFullPath(Project(name + "/my_shop")); var model = Model(name + "-data"); string copied = null;
        var w = new MainWindow(model); w.Show(); await Settle(w);
        model.Copy = s => { copied = s; return Task.CompletedTask; }; model.PickFolder = _ => Task.FromResult(project);
        Check("the direction follows the language", w.FlowDirection == (language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight));
        Page(w, "1-start", language, dark);

        await Click(w, "ChooseFirst"); await Until(() => model.Idle && model.HasReport, "check"); await Settle(w);
        var jdk = model.Items.First(i => i.Item.Id == "jdk"); var gradle = model.Items.First(i => i.Item.Id == "gradle");
        Check("the project is checked", model.ProjectName == "my_shop" && jdk.Bad && gradle.Bad && model.SummaryBad && model.Items[0].Bad);
        Check("problems have a button, good items do not", jdk.HasAction && model.Items.First(i => i.Item.Id == "compile-sdk").HasAction && model.Items.Where(i => i.Ok).All(i => !i.HasAction));
        Page(w, "2-check", language, dark);
        var scroll = Get<ScrollViewer>(w, "CheckScroll"); scroll.Offset = new Vector(0, 400); await Settle(w); var moved = scroll.Offset.Y; await model.Recheck(); await Settle(w);
        Check("a new result starts at the top", moved > 100 && scroll.Offset.Y == 0, moved + " " + scroll.Offset.Y);
        var total = model.Items.Count; await Click(w, "OnlyProblems"); Check("only problems", model.Items.Count < total && model.Items.All(i => i.Problem)); await Click(w, "OnlyProblems");

        var before = File.ReadAllText(Os.Join(project, "android/gradle/wrapper/gradle-wrapper.properties"));
        Get<ScrollViewer>(w, "CheckScroll").Offset = default; await Settle(w);
        await Click(w, "FixButton"); await Until(() => model.HasDialog, "where to fix"); await Settle(w); Check("the environment or the project, and the one that solves it is the main button", model.Dialog.HasOther && model.Dialog.Accept == Lang.T("في المشروع") && model.Dialog.Text.Contains("JDK 21.0.5") && model.Dialog.Text.Contains("9.4.0 → 9.5.0") && File.ReadAllText(Os.Join(project, "android/gradle/wrapper/gradle-wrapper.properties")) == before, model.Dialog.Text); Page(w, "3a-where", language, dark);
        await Click(w, "DialogAccept"); await Until(() => model.HasDialog, "fix question"); await Settle(w);
        Check("the difference is shown first", model.Dialog.Lines.Any(l => l.Added && l.Text.Contains("9.5.0")) && model.Dialog.Lines.Any(l => l.Removed && l.Text.Contains("9.4.0")) && File.ReadAllText(Os.Join(project, "android/gradle/wrapper/gradle-wrapper.properties")) == before);
        Check("the window behind a question cannot be used", !Get<Button>(w, "RecheckButton").IsEffectivelyEnabled);
        Page(w, "3-fix", language, dark);
        w.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null); await Settle(w);
        Check("Escape says no and nothing changes", !model.HasDialog && File.ReadAllText(Os.Join(project, "android/gradle/wrapper/gradle-wrapper.properties")) == before);
        await Click(w, "FixButton"); await Until(() => model.HasDialog, "where to fix"); await Settle(w); await Click(w, "DialogAccept"); await Until(() => model.HasDialog, "fix question"); await Settle(w); await Click(w, "DialogAccept"); await Until(() => model.Idle && !model.HasDialog, "fix"); await Settle(w);
        Check("after yes the file is changed and checked again", File.ReadAllText(Os.Join(project, "android/gradle/wrapper/gradle-wrapper.properties")).Contains("9.5.0") && model.Items.First(i => i.Item.Id == "gradle").Ok && model.CanUndo);

        // Another JDK for this project only
        var java = Environment.GetEnvironmentVariable("JAVA_HOME");
        await Click(w, w.GetVisualDescendants().OfType<Button>().First(b => b.DataContext is ItemView v && v.Item.Id == "jdk" && (string)b.Content == v.Action));
        Check("the button of the JDK opens the tools", model.OnTools && model.Jdks.Count == 3);
        model.SelectedJdk = model.Jdks.First(j => j.Text.Contains("21.0.5")); await Settle(w);
        Check("a JDK that fits is marked", model.SelectedJdk.Text.Contains('✓') && !model.Jdks.First(j => j.Text.Contains("27.0.1")).Text.Contains('✓'));
        Page(w, "4-tools", language, dark);
        await Click(w, "SaveTools"); await Until(() => model.Idle, "save"); await Settle(w);
        Check("the check uses the chosen JDK", model.OnCheck && model.HasProfile && model.Items.First(i => i.Item.Id == "jdk").Ok && Environment.GetEnvironmentVariable("JAVA_HOME") == java);

        // The same with one answer: other tools, and the files stay
        await Click(w, "NavTools"); await Click(w, "ClearTools"); await Until(() => model.Idle, "clear"); await Settle(w); var sums = Directory.GetFiles(project, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.ReadAllText); string opened = null; System.Collections.Generic.Dictionary<string, string> with = null; model.StartTerminal = (f, v) => { opened = f; with = v; };
        await Click(w, "FixButton"); await Until(() => model.HasDialog, "tools"); await Settle(w); Check("only the environment is left to change", !model.Dialog.HasOther && model.Items.First(i => i.Item.Id == "jdk").Bad); await Click(w, "DialogAccept"); await Until(() => model.HasDialog, "ready"); await Settle(w); Page(w, "4b-ready", language, dark);
        Check("the tools changed and the files did not", model.HasProfile && model.Items.First(i => i.Item.Id == "jdk").Ok && sums.All(x => File.ReadAllText(x.Key) == x.Value) && Environment.GetEnvironmentVariable("JAVA_HOME") == java); model.Answer(true); await Settle(w);
        Check("the terminal gets the tools", !model.HasTerminal || opened == project && with["JAVA_HOME"].Contains("jdk-21.0.5"));

        // Real build
        model.Page = 2; await Settle(w); await Click(w, "BuildButton"); await Until(() => model.HasDialog, "build question"); await Settle(w);
        Check("a build starts only after a question", model.Log.Length == 0); Page(w, "5-build-question", language, dark);
        await Click(w, "DialogAccept"); await Until(() => model.Idle && model.HasBuildResult, "build"); await Settle(w);
        Check("the build runs with the tools of the project", model.BuildOk && model.Log.Contains("build apk --debug") && model.Log.Contains("jdk-21.0.5") && model.Log.Contains("Built app-debug.apk"), model.Log + model.Message);
        Page(w, "6-build", language, dark);
        File.WriteAllText(Path.Combine(project, "fail.txt"), ""); await Click(w, "BuildButton"); await Until(() => model.HasDialog, "question"); model.Answer(true); await Until(() => model.Busy, "start"); await Until(() => model.Idle && !model.Building, "failing build"); await Settle(w);
        Check("a failed build is not hidden", model.BuildBad && model.BuildResult.Contains("4")); File.Delete(Path.Combine(project, "fail.txt"));
        var app = Os.Join(project, "android/app/build.gradle.kts"); var plainApp = File.ReadAllText(app); File.WriteAllText(app, plainApp + "\nandroid { productFlavors { create(\"prod\") { }\n create(\"dev\") { } } }\n"); await model.Recheck(); model.Page = 2; await Settle(w);
        await Click(w, "BuildButton"); await Until(() => model.HasDialog, "question"); Check("an app with flavors is built with one", model.Dialog.Text.Contains("flutter build apk --debug --flavor dev"), model.Dialog.Text); model.Answer(false); await Settle(w); File.WriteAllText(app, plainApp); await model.Recheck(); model.Page = 2; await Settle(w);
        if (!dark)
        {
            File.WriteAllText(Path.Combine(project, "slow.txt"), ""); var clock = System.Diagnostics.Stopwatch.StartNew();
            await Click(w, "BuildButton"); await Until(() => model.HasDialog, "question"); model.Answer(true); await Until(() => model.Busy && model.Log.Contains("java "), "slow build"); await Settle(w);
            await Click(w, "StopButton"); await Until(() => model.Idle && !model.Building, "stop"); File.Delete(Path.Combine(project, "slow.txt"));
            Check("a build can be stopped", clock.Elapsed.TotalSeconds < 15 && !model.HasBuildResult && model.HasMessage);

            // No connection: a message and no crash
            model.Page = 0; await Settle(w); await Click(w, w.GetVisualDescendants().OfType<Button>().First(b => b.DataContext is ItemView v && v.Item.Id == "compile-sdk" && (string)b.Content == v.Action));
            await Until(() => model.Idle && model.HasMessage, "install without a connection"); Check("no connection gives a message", model.Message.Length > 10 && !model.HasDialog);
        }
        model.Page = 0; await model.Undo2(); await Settle(w);
        Check("undo", File.ReadAllText(Os.Join(project, "android/gradle/wrapper/gradle-wrapper.properties")) == before && !model.CanUndo);
        await model.Items.First(i => i.Item.Id == "gradle").CopyCommands(); Check("copy a command", copied != null && copied.StartsWith("gradlew wrapper"));
        await model.Open(Path.Combine(work, "nothing")); Check("a wrong folder gives a message and keeps the project", model.HasMessage && model.Project == project);
        w.Width = 900; w.Height = 600; await model.Recheck(); await Settle(w); Page(w, "7-small", language, dark);
        Check("the project is remembered", new MainModel(Path.Combine(work, name + "-data")).Recent.SequenceEqual(new[] { project }));
        // The language button makes the same window again in the other language.
        if (Os.Windows)
        {
            var data = Environment.GetEnvironmentVariable("APPDATA"); Environment.SetEnvironmentVariable("APPDATA", Path.Combine(work, "account"));
            var next = await OtherLanguage<MainWindow>(w); await Until(() => model.Idle, "check in the other language"); await Settle(next);
            Check("the language button", !w.IsVisible && next.FlowDirection != w.FlowDirection && next.Title == w.Title && model.Project == project && model.Items.Any(i => i.StatusText == (language == "ar" ? "Compatible" : "\u0645\u062A\u0648\u0627\u0641\u0642")));
            Environment.SetEnvironmentVariable("APPDATA", data); w = (MainWindow)next;
        }
        w.Close(); await Settle(w);
    }

    static async Task Undo2(this MainModel m) { var t = m.Undo(); await Until(() => m.HasDialog, "undo question"); m.Answer(true); await t; }
}
