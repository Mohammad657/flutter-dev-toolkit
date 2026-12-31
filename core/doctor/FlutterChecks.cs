using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using SdkManager;

namespace ProjectDoctor
{
    /// <summary>
    /// Asks the Flutter of the project itself. "flutter analyze --suggestions" writes files into the project, so it runs in a
    /// temporary folder that has only the version files.
    /// </summary>
    public static class FlutterChecks
    {
        static readonly string[] Copied = { "android/gradle.properties", "android/settings.gradle", "android/settings.gradle.kts", "android/build.gradle", "android/build.gradle.kts",
            "android/app/build.gradle", "android/app/build.gradle.kts", "android/gradle/libs.versions.toml", "android/gradle/wrapper/gradle-wrapper.properties" };

        public static void Run(Report r, CancellationToken ct)
        {
            if (r.Flutter == null) return;
            var work = Path.Combine(Path.GetTempPath(), "fdoctor-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(work);
            try
            {
                var lines = new List<string>();
                Proc.Run(r.Flutter.Program, "--no-version-check doctor -v", work, lines.Add, ct);
                foreach (var s in SdkManager.Flutter.ParseDoctor(lines))
                {
                    var i = new Item { Id = "flutter-doctor", Title = "flutter doctor: " + s.Title };
                    i.Add(s.Status == "ok" ? Status.Compatible : s.Status == "partial" ? Status.Warning : Status.Missing, s.Status == "ok" ? "" : s.Details);
                    i.Reasons.RemoveAll(x => x.Length == 0);
                    r.Items.Add(i);
                }
                if (r.Project.HasAndroid) Suggestions(r, work, ct);
            }
            finally { Files.TryDelete(work); }
        }

        static void Suggestions(Report r, string work, CancellationToken ct)
        {
            foreach (var name in Copied)
            {
                var from = Os.Join(r.Project.Root, name); var to = Os.Join(work, name);
                if (!File.Exists(from)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(to)); File.Copy(from, to);
            }
            File.WriteAllText(Path.Combine(work, "pubspec.yaml"), "name: check\nenvironment:\n  sdk: \">=2.12.0 <4.0.0\"\ndependencies:\n  flutter:\n    sdk: flutter\n", new UTF8Encoding(false));
            var lines = new List<string>();
            var code = Proc.Run(r.Flutter.Program, "--no-version-check analyze --suggestions --no-pub", work, lines.Add, ct);
            var item = Parse(code, lines);
            r.Items.Add(item);
        }

        /// <summary>Reads the box that Flutter prints. Only the line about Java, Gradle, Kotlin and Android Gradle Plugin matters.</summary>
        public static Item Parse(int code, IEnumerable<string> lines)
        {
            var i = new Item { Id = "flutter-suggestions", Title = "flutter analyze --suggestions" };
            var text = lines.Select(l => l.Trim().Trim('│', '|').Trim()).ToList();
            var at = text.FindIndex(l => Regex.IsMatch(l, @"^\[.\] Java/Gradle"));
            if (code != 0 || at < 0) return i.Add(Status.Unknown, Lang.T("إصدار Flutter هذا لا يقدّم اقتراحات عن إصدارات Android."));
            var good = Regex.IsMatch(text[at], @"^\[[√✓]\]");
            var details = text.Skip(at + 1).TakeWhile(l => !Regex.IsMatch(l, @"^\[.\]|^[└─┘+-]+$")).Prepend(Regex.Replace(text[at], @"^\[.\]\s*[^:]*:\s*", "")).Where(l => l.Length > 0);
            return i.Add(good ? Status.Compatible : Status.Incompatible, string.Join("\n     ", details));
        }
    }
}
