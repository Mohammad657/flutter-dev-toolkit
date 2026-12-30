using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using SdkManager;

namespace ProjectDoctor
{
    /// <summary>What a Flutter project says about the versions it needs. Reading changes nothing.</summary>
    public class ProjectInfo
    {
        public string Root, Name = "";
        /// <summary>False for a Dart package without Flutter.</summary>
        public bool UsesFlutter, HasAndroid;
        /// <summary>Files that exist but could not be read or understood.</summary>
        public readonly List<string> Problems = new();
        public readonly List<string> Files = new();

        /// <summary>The Flutter version that FVM pins, or the name of a channel.</summary>
        public Setting FlutterPin;
        public Setting Dart, Flutter, LockDart, LockFlutter;
        public string CreatedRevision = "";
        public Setting LocalFlutter, LocalSdk;
        public Setting Gradle, Agp, Kotlin, CompileSdk, TargetSdk, MinSdk, Ndk, BuildTools, JavaTarget, Toolchain, DaemonJdk, GradleJavaHome;
        public bool ToolchainDownload, OverridePathCheck, GradleWrapper;

        public string AppFile = "android/app/build.gradle";

        TextFile Read(string name)
        {
            var path = Os.Join(Root, name);
            if (!File.Exists(path)) return null;
            Files.Add(name);
            try
            {
                if (new FileInfo(path).Length > 5 << 20) throw new IOException(Lang.T("الملف أكبر من المتوقع."));
                return new TextFile(name, File.ReadAllText(path));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Problems.Add(name + ": " + e.Message); return null; }
        }

        T Try<T>(string name, Func<TextFile, T> parse, T otherwise)
        {
            var f = Read(name);
            if (f == null) return otherwise;
            try { return parse(f); }
            catch (Exception e) when (e is FormatException || e is JsonException || e is InvalidOperationException || e is ArgumentException) { Problems.Add(e.Message.StartsWith(name) ? e.Message : name + ": " + e.Message); return otherwise; }
        }

        public static ProjectInfo Load(string folder)
        {
            var root = Os.Trim(Path.GetFullPath(folder));
            if (!Directory.Exists(root)) throw new UserException(Lang.T("المجلد غير موجود: ") + root);
            // The android folder or lib is often chosen by mistake.
            if (!File.Exists(Path.Combine(root, "pubspec.yaml"))) throw new UserException(Lang.T("هذا المجلد ليس مشروع Flutter، لأن pubspec.yaml غير موجود فيه: ") + root);
            var p = new ProjectInfo { Root = root };
            p.ReadPubspec();
            p.ReadFvm();
            p.HasAndroid = Directory.Exists(Path.Combine(root, "android"));
            if (p.HasAndroid) p.ReadAndroid();
            return p;
        }

        static readonly Dictionary<string, Setting> Nothing = new();

        void ReadPubspec()
        {
            var y = Try("pubspec.yaml", Yaml.Parse, Nothing);
            Name = y.GetValueOrDefault("name")?.Value ?? "";
            Dart = y.GetValueOrDefault("environment/sdk"); Flutter = y.GetValueOrDefault("environment/flutter");
            UsesFlutter = y.GetValueOrDefault("dependencies/flutter/sdk")?.Value == "flutter" || y.ContainsKey("flutter");
            var l = Try("pubspec.lock", Yaml.Parse, Nothing);
            LockDart = l.GetValueOrDefault("sdks/dart"); LockFlutter = l.GetValueOrDefault("sdks/flutter");
            CreatedRevision = Try(".metadata", Yaml.Parse, Nothing).GetValueOrDefault("version/revision")?.Value ?? "";
        }

        void ReadFvm()
        {
            foreach (var (file, key) in new[] { (".fvmrc", "flutter"), (".fvm/fvm_config.json", "flutterSdkVersion") })
            {
                FlutterPin = Try(file, f =>
                {
                    using var d = JsonDocument.Parse(f.Text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                    return d.RootElement.ValueKind == JsonValueKind.Object && d.RootElement.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? f.At(Math.Max(0, f.Text.IndexOf(key, StringComparison.Ordinal)), v.GetString(), v.GetString()) : null;
                }, null);
                if (FlutterPin != null) return;
            }
        }

        void ReadAndroid()
        {
            var local = Try("android/local.properties", Properties.Parse, Nothing);
            LocalFlutter = local.GetValueOrDefault("flutter.sdk"); LocalSdk = local.GetValueOrDefault("sdk.dir");
            var properties = Try("android/gradle.properties", Properties.Parse, Nothing);
            GradleJavaHome = properties.GetValueOrDefault("org.gradle.java.home");
            OverridePathCheck = new[] { "android.overridePathCheck", "com.android.build.gradle.overridePathCheck" }.Any(k => properties.GetValueOrDefault(k)?.Value == "true");
            DaemonJdk = Try("android/gradle/gradle-daemon-jvm.properties", Properties.Parse, Nothing).GetValueOrDefault("toolchainVersion");

            var wrapper = Try("android/gradle/wrapper/gradle-wrapper.properties", Properties.Parse, null);
            GradleWrapper = wrapper != null;
            Gradle = wrapper?.GetValueOrDefault("distributionUrl");
            if (Gradle != null)
            {
                var m = Regex.Match(Gradle.Value, @"gradle-(\d+(?:\.\d+)+(?:-(?:rc|milestone)-\d+)?)-(?:all|bin)\.zip$");
                Gradle.Value = m.Success ? m.Groups[1].Value : null;
            }

            var catalog = Try("android/gradle/libs.versions.toml", Catalog.Parse, null);
            var g = new Gradle(new[] { "settings.gradle.kts", "settings.gradle", "build.gradle.kts", "build.gradle", "app/build.gradle.kts", "app/build.gradle" }.Select(n => Read("android/" + n)).ToList(), properties, local, catalog);
            if (Files.Contains("android/app/build.gradle.kts")) AppFile = "android/app/build.gradle.kts";
            Agp = g.Plugin("com.android.application", null, "com.android.tools.build:gradle");
            Kotlin = g.Plugin("org.jetbrains.kotlin.android", "android", "org.jetbrains.kotlin:kotlin-gradle-plugin") ?? g.Plugin("kotlin-android", null, "org.jetbrains.kotlin:kotlin-gradle-plugin");
            const string app = "android/app/build.gradle";
            CompileSdk = Api(g.Find(app, null, "compileSdkVersion", "compileSdk") ?? g.FindRelease(app, "compileSdk"));
            TargetSdk = Api(g.Find(app, null, "targetSdkVersion", "targetSdk") ?? g.FindRelease(app, "targetSdk"));
            MinSdk = Api(g.Find(app, "defaultConfig", "minSdkVersion", "minSdk") ?? g.FindRelease(app, "minSdk"));
            Ndk = g.Find(app, null, "ndkVersion"); BuildTools = g.Find(app, null, "buildToolsVersion");
            JavaTarget = g.Find(app, null, "sourceCompatibility");
            if (JavaTarget?.Value != null) JavaTarget.Value = Regex.Replace(JavaTarget.Value, @"^1\.", "");
            Toolchain = g.First(@"\bjvmToolchain\s*\(\s*([^)\s]+)\s*\)") ?? g.First(@"\bJavaLanguageVersion\.of\s*\(\s*([^)\s]+)\s*\)");
            ToolchainDownload = g.Has(@"org\.gradle\.toolchains\.foojay-resolver");
        }

        /// <summary>"android-34" is an older way to write 34.</summary>
        static Setting Api(Setting s)
        {
            if (s?.Value != null) { var m = Regex.Match(s.Value, @"^(?:android-)?(\d+(?:\.\d+)?)$"); s.Value = m.Success ? m.Groups[1].Value : null; }
            return s;
        }
    }
}
