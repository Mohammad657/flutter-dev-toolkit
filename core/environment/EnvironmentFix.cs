using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ProjectDoctor;
using SdkManager;

namespace FlutterEnvironment
{
    /// <summary>Other tools for one project, so that its files can stay as they are. An empty part does not change.</summary>
    public class EnvironmentPlan
    {
        /// <summary>A Flutter of this computer, or the version to download.</summary>
        public FlutterSdk Flutter; public string FlutterDownload = "";
        public JdkInfo Jdk; public int JdkDownload;
        /// <summary>What other tools cannot solve.</summary>
        public readonly List<string> Left = new();
        /// <summary>Packages of the Android SDK that are missing. Each has a license, so the person installs it.</summary>
        public readonly List<string> Packages = new();
        public bool Empty => Flutter == null && FlutterDownload.Length == 0 && Jdk == null && JdkDownload == 0;

        public List<string> Steps()
        {
            var s = new List<string>();
            if (Flutter != null) s.Add("Flutter " + Flutter.Version + Lang.T("، مثبت على الجهاز")); if (FlutterDownload.Length > 0) s.Add("Flutter " + FlutterDownload + Lang.T("، يُنزَّل بجانب الإصدار الحالي"));
            if (Jdk != null) s.Add("JDK " + Jdk.Version + Lang.T("، مثبت على الجهاز")); if (JdkDownload > 0) s.Add("JDK " + JdkDownload + Lang.T("، يُنزَّل"));
            return s;
        }

        /// <summary>What is still to do, or an empty text.</summary>
        public string Rest()
        {
            var s = new List<string>(); if (Packages.Count > 0) s.Add(Lang.T("حزم Android تُثبَّت بعد ذلك: ") + string.Join(Lang.T("، "), Packages)); if (Left.Count > 0) s.Add(Lang.T("يبقى دون حل: ") + string.Join(Lang.T("، "), Left));
            return string.Join("\n", s);
        }
    }

    /// <summary>
    /// Solves what Project Doctor found with other tools in place of other project files. The choice is a profile, so other projects,
    /// JAVA_HOME and the settings of Flutter stay as they are.
    /// </summary>
    public class EnvironmentFix
    {
        /// <summary>The two files of a Flutter version that say what its builds accept. Null when it has none. Only the version number is sent.</summary>
        public Func<string, CancellationToken, Task<(string Limits, string Needs)?>> Sources = Official;
        static readonly string[] ByFlutter = { "flutter", "gradle", "agp", "kotlin" };

        static async Task<(string, string)?> Official(string version, CancellationToken ct)
        {
            var root = "https://raw.githubusercontent.com/flutter/flutter/" + version + "/packages/flutter_tools/gradle/src/main/";
            async Task<string> Get(params string[] files)
            {
                foreach (var f in files) { using var a = await Http.Client.GetAsync(root + f, ct).ConfigureAwait(false); if (a.StatusCode == HttpStatusCode.NotFound) continue; a.EnsureSuccessStatusCode(); return await a.Content.ReadAsStringAsync(ct).ConfigureAwait(false); }
                return null;
            }
            var limits = Get("kotlin/DependencyVersionChecker.kt", "kotlin/dependency_version_checker.gradle.kts"); var needs = Get("kotlin/FlutterExtension.kt", "groovy/flutter.groovy");
            return await limits.ConfigureAwait(false) is { } l ? (l, await needs.ConfigureAwait(false) ?? "") : null;
        }

        static int Bad(Report r) { return r.Items.Count(i => ByFlutter.Contains(i.Id) && i.Status >= Status.Missing); }
        static int Soft(Report r) { return r.Items.Count(i => ByFlutter.Contains(i.Id) && i.Status == Status.Warning); }

        /// <summary>Reads only. An installed Flutter is better than a download, and of the downloads the newest one that the project fits.</summary>
        public async Task<EnvironmentPlan> Plan(Report r, CancellationToken ct)
        {
            var plan = new EnvironmentPlan(); var now = Bad(r); var best = r;
            // What is wrong between the files of the project, whatever Flutter builds them.
            var own = now == 0 ? 0 : Doctor.Check(r.Project, r.Machine.With(new FlutterSdk { Root = "", Version = "3.0.0", Dart = "3.0.0" })).Items.Count(i => i.Id != "flutter" && ByFlutter.Contains(i.Id) && i.Status >= Status.Missing);
            if (now > own)
            {
                foreach (var f in r.Machine.Flutters.Where(f => f != r.Flutter).OrderByDescending(f => PubVersion.Parse(f.Version) ?? new PubVersion(0, 0, 0)))
                {
                    var x = Doctor.Check(r.Project, r.Machine.With(f));
                    if (Bad(x) < Bad(best) || plan.Flutter != null && Bad(x) == Bad(best) && Soft(x) < Soft(best)) { best = x; plan.Flutter = f; }
                }
                if (Bad(best) > own)
                {
                    var tried = 0; var failed = 0; Exception why = null;
                    foreach (var v in r.Machine.Releases.Where(x => x.Channel == "stable").Select(x => (Release: x, Version: PubVersion.Parse(x.Version))).Where(x => x.Version != null).GroupBy(x => (x.Version.Major, x.Version.Minor)).Select(g => g.OrderByDescending(x => x.Version).First()).OrderByDescending(x => x.Version))
                    {
                        var f = new FlutterSdk { Root = "", Version = v.Release.Version, Dart = v.Release.Dart };
                        // Without the limits first: a version that does not fit the Dart of the project needs no look at its files.
                        if (Doctor.Check(r.Project, r.Machine.With(f)).Items.First(i => i.Id == "flutter").Status >= Status.Missing) continue;
                        if (++tried > 12) break;
                        try { if (await Sources(v.Release.Version, ct).ConfigureAwait(false) is not { } s) continue; f.ParseLimits(s.Limits); f.Needs = SdkManager.Flutter.ParseNeeds(s.Needs); }
                        catch (Exception e) when (!ct.IsCancellationRequested && (e is System.Net.Http.HttpRequestException || e is OperationCanceledException)) { failed++; why = e; if (failed == 3) break; continue; }
                        if (f.Error.Count == 0) continue;
                        var x = Doctor.Check(r.Project, r.Machine.With(f));
                        if (Bad(x) < Bad(best)) { best = x; plan.Flutter = null; plan.FlutterDownload = f.Version; }
                        if (Bad(best) <= own) break;
                    }
                    if (why != null && failed == tried) throw new UserException(Lang.T("تعذّرت قراءة متطلبات إصدارات Flutter من GitHub: ") + why.Message, why);
                }
            }
            Jdk(plan, ref best);
            foreach (var i in best.Items.Where(i => i.Status >= Status.Missing && !(i.Id == "jdk" && plan.JdkDownload > 0))) (i.Commands.Any(c => c.StartsWith("androidsdk install ")) ? plan.Packages : plan.Left).Add(i.Title);
            return plan;
        }

        static void Jdk(EnvironmentPlan plan, ref Report r)
        {
            static Item Of(Report x) { return x.Items.FirstOrDefault(i => i.Id == "jdk"); }
            if (Of(r) is not { Status: >= Status.Warning } item || r.JavaRange == null) return;
            var range = r.JavaRange;
            foreach (var j in r.Machine.Jdks.Where(j => range.Contains(j.Major)).OrderByDescending(j => j.Major == JdkManager.Recommended).ThenByDescending(j => j.Major))
            {
                var m = r.Machine.With(null); Profiles.Apply(new Profile { Jdk = j.Path }, m); var x = Doctor.Check(r.Project, m);
                // A JDK that is written in the Gradle settings wins over ours.
                if (Of(x).Status < Status.Warning) { plan.Jdk = j; r = x; return; }
            }
            if (r.Machine.UserGradleJavaHome == null && r.Project.GradleJavaHome == null)
                foreach (var c in item.Commands) if (c.StartsWith("androidsdk jdk ") && int.TryParse(c.Substring(15), out var major)) { plan.JdkDownload = major; return; }
        }

        /// <summary>Downloads what is missing and saves the choice for this project only.</summary>
        public async Task<Profile> Apply(string project, EnvironmentPlan plan, VersionManager versions, Profiles profiles, Func<int, CancellationToken, Task<JdkInfo>> jdk, Action<string> line, CancellationToken ct)
        {
            var p = profiles.Get(project);
            if (plan.FlutterDownload.Length > 0) p.Flutter = (versions.List(Array.Empty<string>()).FirstOrDefault(v => v.Managed && v.Name == plan.FlutterDownload) ?? await versions.Install(plan.FlutterDownload, line, ct).ConfigureAwait(false)).Root;
            else if (plan.Flutter != null) p.Flutter = plan.Flutter.Root;
            if (plan.JdkDownload > 0) p.Jdk = (await jdk(plan.JdkDownload, ct).ConfigureAwait(false)).Path; else if (plan.Jdk != null) p.Jdk = plan.Jdk.Path;
            profiles.Save(p); return p;
        }
    }
}
