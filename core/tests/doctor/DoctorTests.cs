using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ProjectDoctor;
using SdkManager;

/// <summary>Usage: DoctorTests work-folder. Pretend projects and a pretend computer, so the result does not depend on this one.</summary>
static class DoctorTests
{
    static int passed, failed;
    static void Check(string name, bool ok, string info = "") { if (ok) passed++; else failed++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (ok ? "" : "   " + info)); }

    static string work; static int count;

    // ---- A new Kotlin project as Flutter 3.50 writes it ----

    static Dictionary<string, string> Kts(string agp = "9.3.1", string kotlin = "2.4.20", string gradle = "9.5.0") => new()
    {
        ["pubspec.yaml"] = "name: demo\nenvironment:\n  sdk: ^3.10.0\ndependencies:\n  flutter:\n    sdk: flutter\n",
        ["android/settings.gradle.kts"] = "plugins {\n    id(\"dev.flutter.flutter-plugin-loader\") version \"1.0.0\"\n    id(\"com.android.application\") version \"" + agp + "\" apply false\n    id(\"org.jetbrains.kotlin.android\") version \"" + kotlin + "\" apply false\n}\n",
        ["android/build.gradle.kts"] = "allprojects { repositories { google() } }\n",
        ["android/app/build.gradle.kts"] = "android {\n    compileSdk = flutter.compileSdkVersion\n    ndkVersion = flutter.ndkVersion\n    compileOptions {\n        sourceCompatibility = JavaVersion.VERSION_17\n    }\n    defaultConfig {\n        minSdk = flutter.minSdkVersion\n        targetSdk = flutter.targetSdkVersion\n    }\n}\n",
        ["android/gradle/wrapper/gradle-wrapper.properties"] = "distributionUrl=https\\://services.gradle.org/distributions/gradle-" + gradle + "-all.zip\n"
    };

    // ---- An old Groovy project ----

    static Dictionary<string, string> Groovy() => new()
    {
        ["pubspec.yaml"] = "name: old_app\nenvironment:\n  sdk: '>=2.17.0 <3.0.0'\nflutter:\n  uses-material-design: true\n",
        ["android/settings.gradle"] = "include ':app'\n",
        ["android/build.gradle"] = "buildscript {\n    ext.kotlin_version = '1.7.10'\n    // classpath 'com.android.tools.build:gradle:1.0.0'\n    dependencies {\n        classpath 'com.android.tools.build:gradle:7.2.0'\n        classpath \"org.jetbrains.kotlin:kotlin-gradle-plugin:$kotlin_version\"\n    }\n}\n",
        ["android/app/build.gradle"] = "def localProperties = new Properties()\ndef minVersion = 21\nandroid {\n    compileSdkVersion 33\n    ndkVersion \"25.1.8937393\"\n    compileOptions { sourceCompatibility JavaVersion.VERSION_1_8 }\n    defaultConfig {\n        minSdkVersion minVersion\n        targetSdkVersion localProperties.getProperty('flutter.targetSdkVersion').toInteger()\n    }\n}\n",
        ["android/local.properties"] = "flutter.targetSdkVersion=33\n",
        ["android/gradle/wrapper/gradle-wrapper.properties"] = "distributionUrl=https\\://services.gradle.org/distributions/gradle-7.5-bin.zip\n"
    };

    static string Write(Dictionary<string, string> files)
    {
        var root = Path.Combine(work, "p" + ++count);
        foreach (var f in files.Where(f => f.Value != null)) { var path = Os.Join(root, f.Key); Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, f.Value); }
        return root;
    }

    static string Sums(string root) { return string.Join("\n", Directory.GetFileSystemEntries(root, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).Select(f => f + (File.Exists(f) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))) + File.GetLastWriteTimeUtc(f).Ticks : ""))); }

    const string Limits = "val warnGradleVersion: Version = Version(9, 5, 0)\nval errorGradleVersion: Version = Version(9, 3, 1)\nval warnJavaVersion: JavaVersion = JavaVersion.VERSION_17\nval errorJavaVersion: JavaVersion = JavaVersion.VERSION_17\nval warnAGPVersion: AndroidPluginVersion = AndroidPluginVersion(9, 3, 1)\nval errorAGPVersion: AndroidPluginVersion = AndroidPluginVersion(9, 1, 1)\nval warnKGPVersion: Version = Version(2, 4, 20)\nval errorKGPVersion: Version = Version(2, 4, 10)\ninternal val warnMinSdkVersion: Int = 24\ninternal val errorMinSdkVersion: Int = 23\n";
    static FlutterSdk New(string version = "3.50.4", string dart = "3.14.4", string folder = "f350")
    {
        var f = new FlutterSdk { Root = Path.Combine(work, folder), Version = version, Dart = dart, Needs = new FlutterNeeds { CompileSdk = "36", Ndk = "28.2.13676358", MinSdk = "24", TargetSdk = "36" } };
        f.ParseLimits(Limits);
        return f;
    }
    static FlutterSdk Old() { return new FlutterSdk { Root = Path.Combine(work, "f37"), Version = "3.7.12", Dart = "2.19.6", Needs = new FlutterNeeds { CompileSdk = "33", Ndk = "23.1.7779620", MinSdk = "16", TargetSdk = "33" } }; }
    static JdkInfo Jdk(string version) { return new JdkInfo { Path = Path.Combine(work, "jdk-" + version), Version = version, Vendor = "Test" }; }

    static Machine Computer(string jdk = "21.0.5", params string[] packages)
    {
        var sdk = Path.Combine(work, "sdk"); Directory.CreateDirectory(Path.Combine(sdk, "licenses"));
        File.WriteAllText(Path.Combine(sdk, "licenses", "android-sdk-license"), "\n24333f8a63b6825ea9c5514f83c2829b004d1fee");
        var all = packages.Length > 0 ? packages : new[] { "platforms;android-36", "platforms;android-33", "ndk;28.2.13676358", "ndk;25.1.8937393", "build-tools;36.0.0", "build-tools;30.0.3", "cmdline-tools;latest" };
        var m = new Machine { AndroidSdk = sdk, Flutters = { New() }, Jdks = { Jdk("27.0.1"), Jdk("21.0.5"), Jdk("17.0.9"), Jdk("11.0.20") }, FlutterJdkSource = "JAVA_HOME", Packages = _ => all.Select(p => new LocalPackage { Path = p, Name = p, Revision = Revision.Parse("1") }).ToList() };
        m.FlutterJdk = jdk == null ? null : m.Jdks.First(j => j.Version == jdk);
        return m;
    }

    static Report Run(Dictionary<string, string> files, Machine m = null)
    {
        var root = Write(files); var before = Sums(root);
        var r = Doctor.Check(ProjectInfo.Load(root), m ?? Computer());
        if (before != Sums(root)) Check("the project is unchanged: " + root, false);
        return r;
    }
    static string All(Report r) { return string.Join(", ", r.Items.Select(i => i.Id + "=" + i.Status + (i.Status == Status.Compatible ? "" : " (" + string.Join(" ", i.Reasons) + ")"))); }
    static void Expect(string name, Report r, params (string Id, Status Status)[] expected)
    {
        var wrong = expected.Where(e => r.Items.FirstOrDefault(i => i.Id == e.Id)?.Status != e.Status).ToList();
        Check(name, wrong.Count == 0, string.Join(", ", wrong) + "   got " + All(r));
    }
    static Item Of(Report r, string id) { return r.Items.First(i => i.Id == id); }
    static Dictionary<string, string> With(Dictionary<string, string> files, string name, string text) { files[name] = text; return files; }
    static Dictionary<string, string> App(string android) { return With(Kts(), "android/app/build.gradle.kts", android); }

    static int Main(string[] a)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        work = Path.GetFullPath(a[0]); Files.TryDelete(work); Directory.CreateDirectory(work);

        Console.WriteLine("-- versions and constraints");
        var order = new[] { "3.9.0", "3.10.0-0.0.pre", "3.10.0-1.4.pre", "3.10.0-12.1.pre", "3.10.0", "3.10.1", "3.24.0" };
        Check("previews come before their release", order.Reverse().Select(PubVersion.Parse).OrderBy(x => x).Select(x => x.ToString()).SequenceEqual(order));
        foreach (var (range, version, ok) in new[] { ("^3.5.0", "3.5.0", true), ("^3.5.0", "3.99.1", true), ("^3.5.0", "4.0.0", false), ("^3.5.0", "3.4.9", false), ("^0.5.1", "0.6.0", false), ("^0.0.3", "0.0.4", false), (">=3.0.0 <4.0.0", "3.14.4", true), (">=3.0.0 <4.0.0", "4.0.0-1.0.pre", false),
            (">= 3.0.0  < 3.5.0", "3.5.0", false), (">3.0.0", "3.0.0", false), ("<=3.5.0", "3.5.0", true), ("any", "1.0.0", true), ("3.24.0", "3.24.0", true), ("3.24.0", "3.24.1", false), (">=3.5.0-0 <4.0.0", "3.5.0-1.0.pre", true) })
            Check(range + (ok ? " allows " : " refuses ") + version, PubRange.Parse(range)?.Allows(PubVersion.Parse(version)) == ok);
        Check("text that is no constraint", PubRange.Parse("three") == null && PubRange.Parse("") == null && PubRange.Parse("^3.x") == null);
        Check("Dart 3 reads <3.0.0 as <4.0.0 with null safety only", PubRange.Parse(">=2.12.0 <3.0.0").ForDart().Allows(PubVersion.Parse("3.5.0")) && !PubRange.Parse(">=2.10.0 <3.0.0").ForDart().Allows(PubVersion.Parse("3.5.0")));

        Console.WriteLine("-- official tables");
        foreach (var t in new[] { "java-gradle", "agp", "api-agp", "kotlin" }) Check("table " + t + " has a source, a date and rows", Versions.Get(t).Source.StartsWith("https://") && DateTime.TryParse(Versions.Get(t).Read, out _) && Versions.Get(t).Rows.Count > 5 && Versions.Get(t).Rows.All(r => r.Length == Versions.Get(t).Rows[0].Length));
        Func<string, Revision> rev = Revision.Parse;
        Check("Java and Gradle", Versions.JavaRunsGradle(17, rev("7.2")) == false && Versions.JavaRunsGradle(17, rev("7.3")) == true && Versions.JavaRunsGradle(11, rev("8.14.9")) == true && Versions.JavaRunsGradle(11, rev("9.0.0")) == false && Versions.JavaRunsGradle(99, rev("9.0.0")) == null);
        Check("range for Gradle 8.5", string.Join(",", Versions.JavaFor(rev("8.5"))) == "8,9,10,11,12,13,14,15,16,17,18,19,20,21");
        Check("Android Gradle Plugin rows", Versions.FindAgp(rev("8.7.3")).Gradle.ToString() == "8.9" && Versions.FindAgp(rev("8.10.0")).Name == "8.10" && Versions.FindAgp(rev("99.0")) == null);
        Check("Kotlin rows", Versions.FindKotlin(rev("1.9.24")).MaxGradle.ToString() == "8.1.1" && Versions.FindKotlin(rev("2.0.10")) == null);

        Console.WriteLine("-- files");
        var pr = Properties.Parse(new TextFile("x", "# note\n sdk.dir=C\\:\\\\Users\\\\a b\\\\Sdk\r\nlong = one \\\n   two\nname: v\nu=\\u0041\nempty=\nkey value\n"));
        Check("properties", pr["sdk.dir"].Value == "C:\\Users\\a b\\Sdk" && pr["sdk.dir"].Line == 2 && pr["long"].Value == "one two" && pr["name"].Value == "v" && pr["name"].Line == 5 && pr["u"].Value == "A" && pr["empty"].Value == "" && pr["key"].Value == "value");
        var y = Yaml.Parse(new TextFile("y", "name: demo # x\ndescription: >\n  long: text\n  more\nenvironment:\n  sdk: \">=3.0.0 <4.0.0\"\n  flutter: '3.24.0'\nlist:\n  - a: 1\n    b: 2\ndependencies:\n  flutter: {sdk: flutter}\n  x: ^1.0.0\n"));
        Check("YAML", y["name"].Value == "demo" && y["environment/sdk"].Value == ">=3.0.0 <4.0.0" && y["environment/sdk"].Line == 6 && y["environment/flutter"].Value == "3.24.0" && y["dependencies/flutter/sdk"].Value == "flutter" && y["dependencies/x"].Value == "^1.0.0" && !y.ContainsKey("description/long"));
        Check("comments keep lines and strings", Gradle.WithoutComments("a // x\n/* b\n c */ d \"http://e\" '/*'").Replace(" ", "") == "a\n\nd\"http://e\"'/*'");

        Console.WriteLine("-- values in Gradle files");
        var g = ProjectInfo.Load(Write(Groovy()));
        Check("old Groovy project", g.Agp.Value == "7.2.0" && g.Agp.Line == 5 && g.Kotlin.Value == "1.7.10" && g.Kotlin.Line == 2 && g.Gradle.Value == "7.5" && g.CompileSdk.Value == "33" && g.MinSdk.Value == "21" && g.TargetSdk.Value == "33" && g.TargetSdk.File == "android/local.properties" && g.Ndk.Value == "25.1.8937393" && g.JavaTarget.Value == "8" && g.UsesFlutter,
            string.Join(" ", new[] { g.Agp, g.Kotlin, g.Gradle, g.CompileSdk, g.MinSdk, g.TargetSdk, g.Ndk, g.JavaTarget }.Select(s => s == null ? "null" : s.Value + "@" + s.Place)));
        var k = ProjectInfo.Load(Write(Kts()));
        Check("new Kotlin project", k.Agp.Value == "9.3.1" && k.Agp.Place == "android/settings.gradle.kts:3" && k.CompileSdk.Value == null && k.CompileSdk.FromFlutter == "compileSdkVersion" && k.MinSdk.FromFlutter == "minSdkVersion" && k.JavaTarget.Value == "17");
        var files = App("val api by extra(35)\nandroid {\n  compileSdk = api\n  buildToolsVersion = \"35.0.0\"\n  defaultConfig { minSdk = libs.versions.min.sdk.get().toInt(); targetSdk = (findProperty(\"target\") as String).toInt() }\n}\nkotlin { jvmToolchain(17) }\n");
        files["android/settings.gradle.kts"] = "plugins { id(\"org.gradle.toolchains.foojay-resolver-convention\") version \"0.8.0\" }\n"; files["android/build.gradle.kts"] = "plugins {\n  alias(libs.plugins.android.application) apply false\n  alias(libs.plugins.kotlin.android) apply false\n}\n";
        files["android/gradle/libs.versions.toml"] = "[versions]\nagp = \"8.7.3\" # note\nkotlin = { strictly = \"2.1.0\" }\nmin-sdk = \"24\"\n[plugins]\nandroid-application = { id = \"com.android.application\", version.ref = \"agp\" }\nkotlin-android = {\n  id = \"org.jetbrains.kotlin.android\", version.ref = \"kotlin\" }\n";
        var c = ProjectInfo.Load(Write(files));
        Check("version catalog", c.Agp?.Value == "8.7.3" && c.Agp.Place == "android/gradle/libs.versions.toml:2" && c.Kotlin?.Value == "2.1.0" && c.MinSdk?.Value == "24", c.Agp?.Value + " " + c.Kotlin?.Value + " " + c.MinSdk?.Value);
        Check("extra, toolchain and a value that Gradle would compute", c.CompileSdk.Value == "35" && c.BuildTools.Value == "35.0.0" && c.Toolchain.Value == "17" && c.ToolchainDownload && c.TargetSdk.Value == null);
        Check("newer form of compileSdk", ProjectInfo.Load(Write(App("android {\n  compileSdk {\n    version = release(36) { minorApiLevel = 1 }\n  }\n}\n"))).CompileSdk.Value == "36.1");
        Check("quoted older form", ProjectInfo.Load(Write(App("android { compileSdkVersion(\"android-34\") }\n"))).CompileSdk.Value == "34");
        Check("two values of one variable are not guessed", ProjectInfo.Load(Write(With(App("val v = 34\nandroid { compileSdk = v }\n"), "android/build.gradle.kts", "val v = 35\n"))).CompileSdk.Value == null);

        Console.WriteLine("-- limits of Flutter");
        var f = New();
        Check("new format", f.Error["Gradle"].ToString() == "9.3.1" && f.Warn["AGP"].ToString() == "9.3.1" && f.Error["Java"].Major == 17 && f.Error["MinSdk"].Major == 23);
        var o = new FlutterSdk(); o.ParseLimits("        val errorJavaVersion: JavaVersion = JavaVersion.VERSION_1_1\n        val warnJavaVersion: JavaVersion = JavaVersion.VERSION_11\n        val errorKGPVersion: Version = Version(1, 7, 0)\n");
        Check("older format", o.Error["Java"].Major == 1 && o.Warn["Java"].Major == 11 && o.Error["KGP"].ToString() == "1.7.0");
        var needs = Flutter.ParseNeeds("val compileSdkVersion: Int = 36\nval minSdkVersion: Int = 24\nval targetSdkVersion: Int = 35\nval ndkVersion: String = \"28.2.1\"");
        Check("values that Flutter gives", needs.CompileSdk == "36" && needs.MinSdk == "24" && needs.TargetSdk == "35" && needs.Ndk == "28.2.1");

        Console.WriteLine("-- compatible");
        var good = Run(Kts());
        Check("a new project on a ready computer", good.Items.All(i => i.Status == Status.Compatible) && good.Items.Count >= 12, All(good));
        Check("the range of JDKs comes from Gradle and the plugin", Of(good, "jdk").Required == "JDK 17 - 26" && string.Join(",", good.JavaRange.Take(2)) == "17,18" && Of(good, "jdk").Alternatives.Count == 1);
        Check("the range is shown when the project has no exact version", Of(good, "flutter").Required.Contains("^3.10.0") && !Of(good, "flutter").Required.Contains("FVM"));
        var releases = Computer(); releases.Releases = new[] { ("3.50.4", "3.14.4"), ("3.38.0", "3.10.0"), ("3.35.0", "3.9.0") }.Select(x => new FlutterRelease { Version = x.Item1, Dart = x.Item2, Channel = "stable", Hash = "h" + x.Item1 }).ToList();
        var ranged = Run(With(Kts(), ".metadata", "version:\n  revision: \"h3.38.0\"\n"), releases);
        Check("releases give a range of Flutter versions", Of(ranged, "flutter").Required.Contains("3.38.0") && Of(ranged, "flutter").Required.Contains("3.50.4") && !Of(ranged, "flutter").Required.Contains("3.35.0") && Of(ranged, "flutter").Reasons.Any(x => x.Contains("3.38.0")), Of(ranged, "flutter").Required);
        var plain = Kts(); foreach (var n in plain.Keys.Where(n => n.StartsWith("android")).ToList()) plain.Remove(n);
        Check("a project without Android is only checked for Flutter", Run(plain).Items.Single().Id == "flutter");

        Console.WriteLine("-- incompatible");
        var newJdk = Run(Kts(), Computer("27.0.1"));
        Expect("JDK too new for Gradle", newJdk, ("jdk", Status.Incompatible), ("gradle", Status.Compatible));
        Check("the installed JDKs that fit are named", Of(newJdk, "jdk").Alternatives.Count == 2 && Of(newJdk, "jdk").Alternatives[0].Contains("21.0.5") && Of(newJdk, "jdk").Fixes.Count == 1);
        Expect("JDK too old", Run(Kts(), Computer("11.0.20")), ("jdk", Status.Incompatible));
        var oldGradle = Run(Kts(gradle: "9.4.0"));
        Expect("Gradle too old for the plugin", oldGradle, ("gradle", Status.Incompatible));
        Check("the needed version is named", Of(oldGradle, "gradle").Required == "9.5.0+" && Of(oldGradle, "gradle").Commands[0].EndsWith("9.5.0"));
        var all = Run(Kts("8.1.0", "1.7.10", "7.5"));
        Check("one advice for Gradle, the same as the fix", Of(all, "gradle").Fixes.Count(f => f.Contains("9.")) == 1 && Of(all, "gradle").Fixes[0].Contains("9.5.0") && Of(all, "gradle").Commands.SequenceEqual(new[] { "gradlew wrapper --gradle-version 9.5.0" }) && Of(all, "agp").Fixes.Count(f => f.Contains("9.")) == 1 && Of(all, "agp").Fixes[0].Contains("9.3.1"), string.Join("|", Of(all, "gradle").Fixes.Concat(Of(all, "gradle").Commands).Concat(Of(all, "agp").Fixes)));
        foreach (var (name, code, flavor) in new[] {
            ("no flavors", "android { buildTypes { release { } } }", ""), ("dev is taken first", "android { flavorDimensions += \"env\"\n productFlavors {\n create(\"prod\") { dimension = \"env\" }\n create(\"dev\") { dimension = \"env\"\n manifestPlaceholders[\"x\"] = \"{\" + \"}\" }\n } }", "dev"),
            ("Groovy", "android {\n productFlavors {\n all { x 1 }\n free { }\n paid { }\n }\n}", "free"), ("two dimensions", "flavorDimensions 'shop', 'env'\nproductFlavors {\n prod { dimension 'env' }\n dev { dimension 'env' }\n red { dimension 'shop' }\n}", "redDev") })
            Check("flavor: " + name, ProjectInfo.FlavorOf(code) == flavor, ProjectInfo.FlavorOf(code));
        Check("the usual flavor of pubspec.yaml needs no name", ProjectInfo.Load(Write(With(With(Kts(), "pubspec.yaml", "name: a\nenvironment:\n  sdk: ^3.10.0\nflutter:\n  default-flavor: prod\n"), "android/app/build.gradle.kts", "android { productFlavors { create(\"prod\") { } } }"))).Flavor == "" && ProjectInfo.Load(Write(With(Kts(), "android/app/build.gradle.kts", "android { productFlavors { create(\"prod\") { } } }"))).Flavor == "prod");
        Expect("Flutter refuses old versions", Run(Kts("8.7.3", "2.1.0", "8.10.2")), ("gradle", Status.Incompatible), ("agp", Status.Incompatible), ("kotlin", Status.Incompatible));
        Expect("Flutter warns first", Run(Kts("9.2.0", "2.4.10", "9.4.1")), ("gradle", Status.Warning), ("agp", Status.Warning), ("kotlin", Status.Warning));
        var dart = Computer(); dart.Flutters.Insert(0, Old());
        var wrong = Run(Kts(), dart);
        Expect("Flutter too old for the project", wrong, ("flutter", Status.Incompatible));
        Check("the fitting Flutter is named", Of(wrong, "flutter").Alternatives.Single().Contains("3.50.4"));
        var oldComputer = Computer("11.0.20"); oldComputer.Flutters = new() { Old(), New() };
        Expect("an old project with its own tools", Run(Groovy(), oldComputer), ("flutter", Status.Compatible), ("gradle", Status.Compatible), ("jdk", Status.Compatible), ("compile-sdk", Status.Compatible), ("target-sdk", Status.Compatible));
        Expect("Kotlin older than the Gradle it needs", Run(Kts(kotlin: "2.4.20", gradle: "7.5"), oldComputer), ("kotlin", Status.Incompatible));
        Expect("minSdk below the limit of Flutter", Run(App("android {\n compileSdk = 36\n defaultConfig {\n minSdk = 21\n targetSdk = 36\n }\n}")), ("min-sdk", Status.Incompatible));
        Expect("Java in the code newer than the JDK", Run(App("android { compileSdk = 36\n compileOptions { sourceCompatibility = JavaVersion.VERSION_21 } }"), Computer("17.0.9")), ("java-target", Status.Incompatible));
        Expect("the lock file has a higher limit", Run(With(Kts(), "pubspec.lock", "packages:\n  a:\n    version: \"1.0.0\"\nsdks:\n  dart: \">=3.20.0 <4.0.0\"\n  flutter: \">=3.60.0\"\n")), ("flutter", Status.Incompatible));

        Console.WriteLine("-- warnings");
        Expect("targetSdk above compileSdk", Run(App("android {\n compileSdk = 35\n defaultConfig {\n minSdk = 24\n targetSdk = 36\n }\n}")), ("target-sdk", Status.Warning));
        Expect("paths that do not exist", Run(With(Kts(), "android/local.properties", "sdk.dir=" + (Os.Windows ? "C\\:\\\\no\\\\sdk" : "/no/sdk") + "\nflutter.sdk=/no/flutter\n")), ("android-sdk", Status.Warning), ("flutter-path", Status.Warning), ("flutter", Status.Compatible));
        Expect("compileSdk newer than the plugin", Run(App("android { compileSdk = 37 }"), Computer("21.0.5", "platforms;android-37.0", "build-tools;36.0.0")), ("agp", Status.Compatible), ("compile-sdk", Status.Compatible), ("cmdline-tools", Status.Warning));
        Expect("upper limit of Flutter", Run(With(Kts(), "pubspec.yaml", "name: d\nenvironment:\n  sdk: ^3.10.0\n  flutter: '>=3.38.0 <3.40.0'\nflutter:\n")), ("flutter", Status.Warning));
        Expect("a Dart package", Run(With(plain, "pubspec.yaml", "name: d\nenvironment:\n  sdk: ^3.10.0\n")), ("project", Status.Warning));

        Console.WriteLine("-- missing");
        var none = Run(Kts(), Computer("21.0.5", "platforms;android-35"));
        Expect("packages", none, ("compile-sdk", Status.Missing), ("ndk", Status.Missing), ("build-tools", Status.Missing), ("cmdline-tools", Status.Warning));
        Check("the package, the command and what is there", Of(none, "compile-sdk").Commands[0] == "androidsdk install \"platforms;android-36\"" && Of(none, "compile-sdk").Alternatives.Single() == "platforms;android-35");
        Expect("no JDK", Run(Kts(), Computer(null)), ("jdk", Status.Missing));
        Expect("no Android SDK", Run(Kts(), new Machine { Flutters = { New() } }), ("android-sdk", Status.Missing), ("compile-sdk", Status.Missing));
        Expect("no Flutter", Run(Kts(), new Machine()), ("flutter", Status.Missing), ("compile-sdk", Status.Unknown));
        var fvm = Run(With(Kts(), ".fvmrc", "{\n  \"flutter\": \"3.44.0\"\n}"));
        Expect("a version that FVM pins is not here", fvm, ("flutter", Status.Missing));
        Check("no values are taken from another Flutter", fvm.Flutter == null && Of(fvm, "compile-sdk").Status == Status.Unknown);
        var pinned = Computer(); pinned.Flutters.Add(New("3.44.0", "3.12.0", "3.44.0"));
        Check("a version that FVM pins is used, not the one in the PATH", Run(With(Kts(), ".fvm/fvm_config.json", "{\"flutterSdkVersion\": \"3.44.0\", \"flavors\": {}}"), pinned).Flutter.Version == "3.44.0");
        Expect("toolchain without a download", Run(App("android { compileSdk = 36 }\nkotlin { jvmToolchain(19) }")), ("toolchain", Status.Missing));
        Expect("no Gradle wrapper", Run(With(Kts(), "android/gradle/wrapper/gradle-wrapper.properties", null)), ("gradle", Status.Missing), ("jdk", Status.Unknown));
        Expect("JDK of gradle.properties does not exist", Run(With(Kts(), "android/gradle.properties", "org.gradle.java.home=/no/jdk\n")), ("jdk", Status.Missing));
        var licenses = Computer(); var license = Path.Combine(licenses.AndroidSdk, "licenses", "android-sdk-license");
        File.WriteAllText(license, "\nd56f5187479451eabf01fb78af6dfcb131a6481e"); Expect("an older license text", Run(Kts(), licenses), ("licenses", Status.Warning));
        File.Delete(license); Expect("no accepted license", Run(Kts(), licenses), ("licenses", Status.Missing)); Computer();

        Console.WriteLine("-- unknown");
        Expect("values that Gradle computes", Run(App("android {\n compileSdk = rootProject.file(\"v\").readText().toInt()\n defaultConfig { minSdk = maxOf(21, flutter.minSdkVersion) }\n}")), ("compile-sdk", Status.Unknown), ("min-sdk", Status.Unknown), ("target-sdk", Status.Unknown));
        Expect("versions newer than the tables", Run(Kts("12.0.0", "9.0.0", "15.0")), ("gradle", Status.Unknown), ("agp", Status.Unknown), ("kotlin", Status.Unknown), ("jdk", Status.Compatible));
        Expect("no version of the plugin", Run(With(Kts(), "android/settings.gradle.kts", "include(\":app\")\n")), ("agp", Status.Unknown), ("gradle", Status.Unknown), ("kotlin", Status.Unknown));
        var broken = Run(With(With(Kts(), "pubspec.yaml", "name: x\n\tbad"), ".fvmrc", "{ \"flutter\": "));
        Expect("broken files", broken, ("files", Status.Unknown), ("flutter", Status.Unknown), ("gradle", Status.Compatible));
        Check("each broken file is named", Of(broken, "files").Reasons.Count == 2, All(broken));
        Expect("cut Gradle file", Run(App("android {\n compileSdk = ")), ("compile-sdk", Status.Unknown));
        Expect("a file that ends in a text or comment", Run(App("android { compileSdk = 36 }\nval x = \"open")), ("compile-sdk", Status.Compatible));
        Expect("empty Android folder files", Run(new() { ["pubspec.yaml"] = "", ["android/app/build.gradle"] = "", ["android/gradle/wrapper/gradle-wrapper.properties"] = "" }), ("gradle", Status.Unknown), ("agp", Status.Unknown), ("compile-sdk", Status.Unknown));
        foreach (var folder in new[] { Path.Combine(work, "nothing"), work }) { Exception e = null; try { ProjectInfo.Load(folder); } catch (Exception x) { e = x; } Check("not a project: clear error", e is UserException); }

        Console.WriteLine("-- suggestions of Flutter");
        var box = "│ General Info      │\n│ [√] App Name: check  │\n│ [X] Java/Gradle/KGP/Android Gradle Plugin: Incompatible Gradle/AGP versions.  │\n│        │\n│ Gradle Version: 8.4, AGP Version: 9.3.1  │\n│ Update Gradle to at least \"9.5.0\". │\n└──────┘".Split('\n');
        var s = FlutterChecks.Parse(0, box);
        Check("a problem with its details", s.Status == Status.Incompatible && s.Reasons[0].Contains("9.5.0") && s.Reasons[0].StartsWith("Incompatible Gradle"), string.Join("|", s.Reasons));
        Check("no problem", FlutterChecks.Parse(0, new[] { "│ [√] Java/Gradle/KGP/Android Gradle Plugin: compatible java/gradle/agp/kgp │", "└──┘" }).Status == Status.Compatible);
        Check("a version without this option", FlutterChecks.Parse(64, new[] { "Could not find an option named \"suggestions\"." }).Status == Status.Unknown);

        FixerTests();
        ProfileTests();
        Console.WriteLine("\n" + passed + " passed, " + failed + " failed");
        return failed;
    }

    static Exception Error(Action run) { try { run(); return null; } catch (Exception e) { return e; } }
    static Report Look(string root, Machine m = null) { return Doctor.Check(ProjectInfo.Load(root), m ?? Computer()); }

    static void FixerTests()
    {
        Console.WriteLine("-- fixes");
        var fixer = new ProjectFixer(Path.Combine(work, "backups"));
        var root = Write(Kts("8.7.3", "2.1.0", "8.10.2")); var before = Sums(root);
        var plan = ProjectFixer.Plan(Look(root));
        Check("all three versions together", string.Join(", ", plan.Edits.OrderBy(e => e.Item).Select(e => e.Item + " " + e.To)) == "agp 9.3.1, gradle 9.5.0, kotlin 2.4.20", string.Join(", ", plan.Edits));
        Check("planning changes nothing", before == Sums(root));
        var ancient = Write(Kts("8.1.0", "1.7.10", "7.5")); var was = Look(ancient); var steps = ProjectFixer.Plan(was);
        Check("the old versions ask for an older JDK", was.Items.Any(i => i.Id == "jdk" && i.Status >= Status.Warning), All(was));
        Check("steps that the fix makes needless are not left for the person", steps.Edits.Count == 3 && !steps.Notes.Any(n => n.StartsWith("JDK") || n.StartsWith("Build-Tools")), string.Join("|", steps.Notes));
        Check("the difference shows only these lines", plan.Files.Sum(f => f.Diff().Count) == 6 && plan.Files.SelectMany(f => f.Diff()).Any(l => l.StartsWith("+ 3: ") && l.Contains("version \"9.3.1\" apply false")), string.Join("|", plan.Files.SelectMany(f => f.Diff())));
        Check("a large step is mentioned", plan.Notes.Any(n => n.Contains("8.7.3") && n.Contains("9.3.1")));
        fixer.Apply(plan);
        Check("after the fix everything fits", Look(root).Items.All(i => i.Status == Status.Compatible), All(Look(root)));
        fixer.Undo(root);
        Check("undo gives the same bytes back", Contents(root) == Contents(Write(Kts("8.7.3", "2.1.0", "8.10.2"))) && fixer.Backups(root).Count == 0);
        Check("nothing to undo twice", Error(() => fixer.Undo(root)) is UserException);

        var odd = Write(Kts(gradle: "9.4.0")); var file = Os.Join(odd, "android/gradle/wrapper/gradle-wrapper.properties");
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes("# ملاحظة\r\ndistributionUrl=https\\://services.gradle.org/distributions/gradle-9.4.0-bin.zip\r\nlast=1")).ToArray();
        File.WriteAllBytes(file, bytes);
        var p2 = ProjectFixer.Plan(Look(odd)); fixer.Apply(p2);
        Check("encoding, line ends and the kind of archive stay", Encoding.UTF8.GetString(File.ReadAllBytes(file)) == Encoding.UTF8.GetString(bytes).Replace("9.4.0", "9.5.0"));
        File.AppendAllText(file, "\r\nmine=1");
        Check("undo does not overwrite a later edit", Error(() => fixer.Undo(odd)) is UserException && File.ReadAllText(file).Contains("mine=1"));
        fixer.Undo(odd, true); Check("undo with force", File.ReadAllBytes(file).SequenceEqual(bytes));
        var stale = ProjectFixer.Plan(Look(odd)); File.AppendAllText(file, "\n#");
        Check("a file that changed since the preview is not touched", Error(() => fixer.Apply(stale)) is UserException && File.ReadAllText(file).Contains("9.4.0"));

        var sum = Write(With(Kts(gradle: "9.4.0"), "android/gradle/wrapper/gradle-wrapper.properties", "distributionUrl=https\\://services.gradle.org/distributions/gradle-9.4.0-bin.zip\ndistributionSha256Sum=abc\n"));
        var withSum = ProjectFixer.Plan(Look(sum));
        Check("a stored checksum is not broken", withSum.Files.Count == 0 && withSum.Notes.Any(n => n.Contains("sha256")));
        var old = Computer("11.0.20"); old.Flutters = new() { Old() };
        var groovy = Groovy(); groovy["android/build.gradle"] = groovy["android/build.gradle"].Replace("1.7.10", "2.1.0"); var g = Write(groovy);
        var gp = ProjectFixer.Plan(Look(g, old));
        Check("a variable is changed where it is written, with names that Gradle uses", gp.Edits.Any(e => e.Item == "agp" && e.From == "7.2.0" && e.To == "7.3.1") && gp.Edits.Any(e => e.Item == "gradle" && e.To == "7.6.3"), string.Join(", ", gp.Edits));
        var min = Write(App("android {\n compileSdk = 35\n defaultConfig {\n minSdk = 21\n targetSdk = 36\n }\n}")); var mp = ProjectFixer.Plan(Look(min)); fixer.Apply(mp);
        Check("minSdk and compileSdk", File.ReadAllText(Os.Join(min, "android/app/build.gradle.kts")) == "android {\n compileSdk = 36\n defaultConfig {\n minSdk = 24\n targetSdk = 36\n }\n}", string.Join(", ", mp.Edits));
        var twice = Write(With(Kts(), "android/settings.gradle.kts", "plugins { id(\"com.android.application\") version \"8.7.3\"; id(\"com.android.library\") version \"8.7.3\" }\n"));
        var tp = ProjectFixer.Plan(Look(twice));
        Check("a line with the value twice is left to the person", !tp.Edits.Any(e => e.Item == "agp") && tp.Notes.Any(n => n.Contains("settings.gradle.kts:1")));
        Check("nothing to do", ProjectFixer.Plan(Look(Write(Kts()))).Files.Count == 0 && Error(() => fixer.Apply(new FixPlan())) is UserException);
    }
    static string Contents(string root) { return string.Join("\n", Directory.GetFiles(root, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).Select(f => Path.GetRelativePath(root, f) + Convert.ToHexString(File.ReadAllBytes(f)))); }

    /// <summary>A pretend Flutter that writes which tools it was given.</summary>
    static string FakeFlutter(string version)
    {
        var root = Path.Combine(work, "tools", "flutter " + version); Directory.CreateDirectory(Path.Combine(root, "bin"));
        File.WriteAllText(Path.Combine(root, "version"), version);
        var program = Path.Combine(root, "bin", Os.Script("flutter"));
        File.WriteAllText(program, Os.Windows ? "@echo off\r\n(echo " + version + "& echo %JAVA_HOME%& type \"%APPDATA%\\.flutter_settings\") > \"%~1\"\r\nping -n 2 127.0.0.1 >nul\r\nexit /b 7\r\n"
            : "#!/bin/sh\n{ echo " + version + "; echo \"$JAVA_HOME\"; cat \"$XDG_CONFIG_HOME/settings\"; } > \"$1\"\nsleep 1\nexit 7\n");
        Os.SetMode(program, 0x1ED);
        Directory.CreateDirectory(Path.Combine(root, "packages", "flutter_tools")); File.WriteAllText(Path.Combine(root, "packages", "flutter_tools", "pubspec.yaml"), "");
        return root;
    }
    static string FakeJdk(string version)
    {
        var root = Path.Combine(work, "tools", "jdk-" + version); Directory.CreateDirectory(Path.Combine(root, "bin"));
        File.WriteAllText(Path.Combine(root, "release"), "JAVA_VERSION=\"" + version + "\"\nIMPLEMENTOR=\"Test\"\n"); File.WriteAllText(Path.Combine(root, "bin", Os.Program("javac")), "");
        return root;
    }

    static void ProfileTests()
    {
        Console.WriteLine("-- profiles");
        // The real settings of this account are out of reach.
        var home = Path.Combine(work, "account"); Directory.CreateDirectory(Path.Combine(home, "dart")); File.WriteAllText(Path.Combine(home, "dart", "pub-tokens.json"), "{}");
        Environment.SetEnvironmentVariable(Os.Windows ? "APPDATA" : "XDG_CONFIG_HOME", home);
        var settings = Flutter.SettingsFile;
        if (!settings.StartsWith(home)) { Console.WriteLine("      skipped: this account has an older settings file of Flutter"); return; }
        File.WriteAllText(settings, "{\"jdk-dir\": \"/global/jdk\", \"enable-web\": true}");
        var store = new Profiles(Path.Combine(work, "profiles"));
        string one = Write(Kts()), two = Write(Kts()), f1 = FakeFlutter("3.50.4"), f2 = FakeFlutter("3.22.0"), j1 = FakeJdk("21.0.5"), j2 = FakeJdk("17.0.9");
        Check("without a choice nothing is special", store.Get(one).Empty && store.Variables(store.Get(one)).Count == 0);
        store.Save(new Profile { Project = one, Flutter = f1, Jdk = j1 }); store.Save(new Profile { Project = two + Path.DirectorySeparatorChar, Flutter = f2, Jdk = j2 });
        Check("each project keeps its own", store.Get(one).Jdk == j1 && store.Get(two).Flutter == f2 && !store.Get(one).Empty);
        Check("a folder without the tool is refused", Error(() => store.Save(new Profile { Project = one, Jdk = work })) is UserException && Error(() => store.Save(new Profile { Project = one, Flutter = work })) is UserException && store.Get(one).Jdk == j1);

        string globalBefore = File.ReadAllText(settings), javaBefore = Environment.GetEnvironmentVariable("JAVA_HOME"), projectBefore = Sums(one);
        string out1 = Path.Combine(work, "o1.txt"), out2 = Path.Combine(work, "o2.txt"); int code1 = 0, code2 = 0;
        var t1 = new System.Threading.Thread(() => code1 = store.Run(store.Get(one), "flutter", new[] { out1 })); var t2 = new System.Threading.Thread(() => code2 = store.Run(store.Get(two), "flutter", new[] { out2 }));
        t1.Start(); t2.Start(); t1.Join(); t2.Join();
        string r1 = File.ReadAllText(out1), r2 = File.ReadAllText(out2);
        Check("two projects run at the same time with their own Flutter", r1.StartsWith("3.50.4") && r2.StartsWith("3.22.0") && code1 == 7 && code2 == 7, r1 + r2);
        Check("and their own JDK, also in the settings of Flutter", r1.Contains(j1) && r1.Contains(JsonName(j1)) && r2.Contains(JsonName(j2)) && !r1.Contains("/global/jdk") && !r2.Contains(JsonName(j1)), r1);
        Check("other settings of Flutter are kept", r1.Contains("\"enable-web\": true"));
        Check("nothing global changed", File.ReadAllText(settings) == globalBefore && Environment.GetEnvironmentVariable("JAVA_HOME") == javaBefore && Sums(one) == projectBefore);
        var own = store.Variables(store.Get(one))[Os.Windows ? "APPDATA" : "XDG_CONFIG_HOME"];
        Check("sign-ins to package servers are shared", File.Exists(Path.Combine(own, "dart", "pub-tokens.json")));
        if (Os.Windows) Check("text that cmd.exe would run is refused", Error(() => store.Run(store.Get(one), "flutter", new[] { "a & calc" })) is UserException && Error(() => store.Run(store.Get(one), "flutter", new[] { "%PATH%" })) is UserException);
        Check("a program that does not exist", Error(() => store.Run(store.Get(one), "no-such-program", Array.Empty<string>())) is UserException);

        var m = Computer("27.0.1"); Profiles.Apply(store.Get(one), m);
        var r = Look(one, m);
        Check("the check looks at the tools of the profile", r.Jdk.Path == j1 && r.Flutter.Root == f1 && Of(r, "jdk").Status == Status.Compatible, All(r));
        Files.TryDelete(j1); var gone = Computer(); Profiles.Apply(store.Get(one), gone);
        Expect("a folder that was deleted", Look(one, gone), ("profile", Status.Missing));
        store.Save(new Profile { Project = one }); Check("clear removes only this project", store.Get(one).Empty && !store.Get(two).Empty && !Directory.Exists(own) && File.Exists(Path.Combine(home, "dart", "pub-tokens.json")));
        File.WriteAllText(Path.Combine(work, "profiles", "profiles.json"), "{broken");
        Check("a damaged file is not overwritten", Error(() => store.Save(new Profile { Project = one, Jdk = j2 })) is UserException && File.ReadAllText(Path.Combine(work, "profiles", "profiles.json")) == "{broken");
    }
    static string JsonName(string path) { return path.Replace("\\", "\\\\"); }
}
