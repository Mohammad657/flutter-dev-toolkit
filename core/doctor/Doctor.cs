using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using SdkManager;

namespace ProjectDoctor
{
    /// <summary>From good to bad. The worst one is the result of an item.</summary>
    public enum Status { Compatible, Unknown, Warning, Missing, Incompatible }

    /// <summary>The result for one part of the project or of this computer.</summary>
    public class Item
    {
        /// <summary>Id does not depend on the language, for scripts.</summary>
        public string Id, Title, Current = "", Required = "", Place = "", Source = "";
        public Status Status;
        public readonly List<string> Reasons = new(), Fixes = new(), Alternatives = new(), Commands = new();

        public Item Add(Status status, string reason, string fix = null, string command = null)
        {
            if (status > Status) Status = status;
            Reasons.Add(reason);
            if (fix != null && !Fixes.Contains(fix)) Fixes.Add(fix);
            if (command != null) Commands.Add(command);
            return this;
        }
    }

    public class Report
    {
        public ProjectInfo Project; public Machine Machine;
        public readonly List<Item> Items = new();
        public FlutterSdk Flutter; public JdkInfo Jdk; public string AndroidSdk;
        /// <summary>The JDK versions that Gradle, Android Gradle Plugin and Flutter all accept. Null when it is unknown.</summary>
        public List<int> JavaRange;
        public Status Worst => Items.Count == 0 ? Status.Unknown : Items.Max(i => i.Status);
    }

    /// <summary>
    /// Compares a project with this computer. It reads files and changes nothing. A good result is no promise that the build
    /// works, because plugins and the code itself are not checked.
    /// </summary>
    public class Doctor
    {
        const string LicenseHash = "24333f8a63b6825ea9c5514f83c2829b004d1fee"; // of the current text of android-sdk-license
        readonly ProjectInfo p; readonly Machine m; readonly Report r;
        Revision gradle, agp, kotlin; Versions.Agp agpRow; List<LocalPackage> packages = new(); bool after;

        Doctor(ProjectInfo project, Machine machine) { p = project; m = machine; r = new Report { Project = p, Machine = m }; }

        public static Report Check(ProjectInfo project, Machine machine) { var d = new Doctor(project, machine); d.Run(); return d.r; }
        /// <summary>The same checks as if these values were already written. Nothing is written.</summary>
        public static Report After(Report r, IEnumerable<Edit> edits) { var d = new Doctor(r.Project.With(edits), r.Machine) { after = true }; d.Run(); return d.r; }

        static string F(string text, params object[] values) { return string.Format(text, values); }
        Item Item(string id, string title, Setting s = null)
        {
            var i = new Item { Id = id, Title = title, Current = s?.Value ?? "", Place = s?.Place ?? "" };
            r.Items.Add(i);
            return i;
        }

        void Run()
        {
            if (p.Problems.Count > 0)
            {
                var files = Item("files", Lang.T("ملفات المشروع"));
                foreach (var x in p.Problems) files.Add(Status.Unknown, Lang.T("تعذّرت قراءة الملف: ") + x);
            }
            if (!p.UsesFlutter && p.Problems.Count == 0) Item("project", Lang.T("المشروع")).Add(Status.Warning, Lang.T("لا يذكر pubspec.yaml مكتبة flutter، فهذا مشروع Dart وليس تطبيق Flutter."));
            CheckFlutter();
            if (!p.HasAndroid) return; // iOS, web and the desktop have no versions in the project that can be compared
            gradle = Revision.Parse(p.Gradle?.Value); agp = Revision.Parse(p.Agp?.Value); kotlin = Revision.Parse(p.Kotlin?.Value);
            agpRow = Versions.FindAgp(agp);
            CheckGradle(); CheckAgp(); CheckKotlin(); CheckJdk(); CheckJavaTarget(); CheckSdk(); CheckPath(); if (!after) OneVersion();
        }

        // ---- Flutter ----

        static bool IsPin(FlutterSdk f, string pin)
        {
            var name = pin.Split('@')[0]; name = name.Substring(name.LastIndexOf('/') + 1);
            return f.Version == name || string.Equals(Path.GetFileName(f.Root), pin, StringComparison.OrdinalIgnoreCase);
        }

        void CheckFlutter()
        {
            var pin = p.FlutterPin?.Value;
            var i = Item("flutter", "Flutter", p.FlutterPin);
            i.Source = "https://dart.dev/tools/pub/pubspec#sdk-constraints";
            // The lock file knows what the packages need too, so its lower limit can be higher.
            var limits = new List<(bool Dart, PubRange Range, Setting From)>();
            foreach (var (dart, s) in new[] { (true, p.Dart), (false, p.Flutter), (true, p.LockDart), (false, p.LockFlutter) })
            {
                if (s == null || s.Value.Length == 0) continue;
                var range = PubRange.Parse(s.Value);
                if (range == null) i.Add(Status.Unknown, F(Lang.T("لم أفهم شرط الإصدار {0} في {1}."), s.Value, s.Place));
                else limits.Add((dart, dart ? range.ForDart() : range, s));
            }
            string Problem(FlutterSdk f, out bool soft)
            {
                soft = false;
                foreach (var (dart, range, from) in limits)
                {
                    var v = PubVersion.Parse(dart ? f.Dart : f.Version);
                    if (v == null || range.Allows(v)) continue;
                    // Older Dart versions do not look at the upper limit of Flutter.
                    soft = !dart && !range.Below(v);
                    return F(Lang.T("يحتاج المشروع {0} {1} بحسب {2}، وفي هذا الإصدار {0} {3}."), dart ? "Dart" : "Flutter", range.Text, from.Place, v);
                }
                return null;
            }
            bool Known(FlutterSdk f) { return limits.All(l => PubVersion.Parse(l.Dart ? f.Dart : f.Version) != null); }

            var fitting = m.Flutters.Where(f => Known(f) && Problem(f, out _) == null).ToList();
            var fits = m.Releases.Where(x => x.Channel == "stable").Where(x => limits.All(l => { var v = PubVersion.Parse(l.Dart ? x.Dart : x.Version); return v != null && l.Range.Allows(v); })).Select(x => PubVersion.Parse(x.Version)).Where(v => v != null).OrderBy(v => v).ToList();
            var ranges = string.Join(", ", limits.Where(l => l.From == p.Dart || l.From == p.Flutter).Select(l => (l.Dart ? "Dart " : "Flutter ") + l.Range.Text));
            if (pin != null) i.Required = pin + " (FVM)";
            else i.Required = ranges + (fits.Count == 0 || limits.Count == 0 ? "" : fits.Count == 1 ? " (Flutter " + fits[0] + ")" : F(Lang.T(" (إصدارات Flutter المستقرة من {0} إلى {1})"), fits[0], fits[^1]));

            FlutterSdk used;
            if (m.BrokenProfile.Count > 0) Item("profile", "Environment Profile").Add(Status.Missing, Lang.T("مجلد اختاره Profile لم يعد موجودًا: ") + string.Join(", ", m.BrokenProfile), Lang.T("اختر الأدوات من جديد لهذا المشروع."));
            if (m.ProfileFlutter != null)
            {
                used = m.ProfileFlutter;
                if (pin != null && !IsPin(used, pin)) i.Add(Status.Warning, F(Lang.T("يثبّت المشروع Flutter {0} عبر FVM، واختار Profile إصدارًا آخر."), pin));
            }
            else if (pin != null)
            {
                used = m.Flutters.FirstOrDefault(f => IsPin(f, pin));
                if (used == null)
                {
                    i.Current = "";
                    i.Add(Status.Missing, F(Lang.T("يثبّت المشروع Flutter {0} عبر FVM، وهذا الإصدار غير موجود على الجهاز."), pin), Lang.T("ثبّت الإصدار المطلوب بأداة FVM داخل مجلد المشروع."), "fvm install");
                    i.Alternatives.AddRange(fitting.Select(f => f.ToString()));
                    return; // the limits of another Flutter would say nothing about this project
                }
            }
            else
            {
                var local = p.LocalFlutter?.Value;
                used = local == null ? null : m.Flutters.FirstOrDefault(f => string.Equals(f.Root, Os.Trim(local.Replace('/', Path.DirectorySeparatorChar)), Os.PathCase));
                if (local != null && used == null) Item("flutter-path", Lang.T("مسار Flutter"), p.LocalFlutter).Add(Status.Warning, F(Lang.T("المسار المكتوب في {0} لا يحتوي Flutter."), p.LocalFlutter.Place), Lang.T("شغّل flutter pub get في المشروع، فيكتب Flutter المسار الصحيح."), "flutter pub get");
                used ??= m.Flutters.FirstOrDefault();
            }
            if (used == null)
            {
                i.Add(Status.Missing, Lang.T("لم أجد Flutter على هذا الجهاز."), Lang.T("ثبّت إصدارًا ضمن النطاق المطلوب من docs.flutter.dev."));
                return;
            }
            r.Flutter = used;
            i.Current = used.Version + (used.Dart.Length > 0 ? " (Dart " + used.Dart + ")" : ""); i.Place = used.Root;
            var problem = Problem(used, out var warning);
            i.Alternatives.AddRange(fitting.Where(f => f != used).Select(f => f.ToString()));
            if (problem != null) i.Add(warning ? Status.Warning : Status.Incompatible, problem, i.Alternatives.Count > 0 ? Lang.T("استخدم لهذا المشروع أحد الإصدارات البديلة المثبتة.") : Lang.T("ثبّت إصدارًا ضمن النطاق المطلوب، ويمكن لأداة FVM أن تربطه بهذا المشروع وحده."));
            else if (limits.Count == 0) i.Add(Status.Unknown, Lang.T("لا يحدد pubspec.yaml أي إصدار من Dart أو Flutter."));
            else if (!Known(used)) i.Add(Status.Unknown, Lang.T("لم أعرف إصدار Flutter أو Dart في هذا المجلد. شغّل flutter --version مرة واحدة ثم أعد الفحص."), null, "flutter --version");
            else if (i.Status == Status.Compatible) i.Add(Status.Compatible, Lang.T("الإصدار ضمن النطاق الذي يطلبه المشروع."));
            var created = m.Releases.FirstOrDefault(x => x.Hash == p.CreatedRevision && p.CreatedRevision.Length > 0);
            if (created != null) i.Reasons.Add(F(Lang.T("أُنشئ المشروع أو رُحّل آخر مرة بإصدار Flutter {0}."), created.Version));
        }

        /// <summary>The limits that the Gradle plugin of this Flutter version checks in every build.</summary>
        void FlutterLimit(Item i, string name, Revision v)
        {
            if (r.Flutter == null || v == null) return;
            if (r.Flutter.Error.TryGetValue(name, out var error) && v.CompareTo(error) < 0) { i.Add(Status.Incompatible, F(Lang.T("يوقف Flutter {0} البناء مع إصدار أقدم من {1}."), r.Flutter.Version, error), F(Lang.T("ارفع الإصدار إلى {0} أو أحدث."), r.Flutter.Warn.GetValueOrDefault(name) ?? error)); i.Fixes.Add(Lang.T("أو استخدم لهذا المشروع وحده إصدار Flutter يقبله، وتبقى ملفات المشروع كما هي.")); }
            else if (r.Flutter.Warn.TryGetValue(name, out var warn) && v.CompareTo(warn) < 0) i.Add(Status.Warning, F(Lang.T("سيتوقف Flutter قريبًا عن دعم الإصدارات الأقدم من {0}."), warn), F(Lang.T("ارفع الإصدار إلى {0} أو أحدث."), warn));
        }

        /// <summary>Each check names the version that it needs itself. Together they need the one that a fix writes, so only that is advised.</summary>
        void OneVersion()
        {
            List<Edit> edits; try { edits = ProjectFixer.Plan(r).Edits; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return; }
            var raise = Lang.T("ارفع الإصدار إلى {0} أو أحدث."); var around = raise.Split("{0}");
            foreach (var e in edits)
            {
                var i = r.Items.FirstOrDefault(x => x.Id == e.Item); if (i == null) continue;
                var at = i.Fixes.FindIndex(f => f.StartsWith(around[0]) && f.EndsWith(around[1])); if (at < 0) continue;
                i.Fixes.RemoveAll(f => f.StartsWith(around[0]) && f.EndsWith(around[1])); i.Fixes.Insert(at, F(raise, e.To));
                if (e.Item == "gradle") { i.Commands.RemoveAll(c => c.StartsWith("gradlew wrapper ")); i.Commands.Add("gradlew wrapper --gradle-version " + e.To); }
            }
        }

        static Revision Max(params Revision[] v) { return v.Where(x => x != null).OrderByDescending(x => x).FirstOrDefault(); }

        /// <summary>True when the version could be read. Otherwise the item says why not.</summary>
        static bool Readable(Item i, Setting s, Revision v, string where)
        {
            if (v != null) return true;
            if (s == null) i.Add(Status.Unknown, F(Lang.T("لم أجد هذا الإصدار في {0}."), where));
            else i.Add(Status.Unknown, F(Lang.T("القيمة محسوبة أو غير مفهومة، ولا يمكن معرفتها دون تشغيل Gradle: {0}"), s.Raw.Length > 80 ? s.Raw.Substring(0, 80) + "…" : s.Raw));
            return false;
        }

        void Fine(Item i, string text) { if (i.Status == Status.Compatible && i.Reasons.Count == 0) i.Reasons.Add(text); }

        // ---- Gradle, Android Gradle Plugin and Kotlin ----

        void CheckGradle()
        {
            var i = Item("gradle", "Gradle", p.Gradle); i.Source = Versions.Get("agp").Source;
            var least = Max(agpRow?.Gradle, r.Flutter?.Error.GetValueOrDefault("Gradle"));
            if (least != null) i.Required = least + "+";
            if (!p.GradleWrapper) { i.Add(Status.Missing, Lang.T("الملف gradle-wrapper.properties غير موجود، فلا يُعرف أي إصدار من Gradle يستخدمه المشروع."), Lang.T("أنشئ ملفات Android الناقصة بأمر flutter create داخل المشروع، بعد حفظ نسخة منه."), "flutter create --platforms android ."); return; }
            if (!Readable(i, p.Gradle, gradle, "gradle-wrapper.properties")) return;
            if (agp == null) i.Add(Status.Unknown, Lang.T("لم أعرف إصدار Android Gradle Plugin، فلا يمكن مقارنته مع Gradle."));
            else if (agpRow == null) i.Add(Status.Unknown, F(Lang.T("الإصدار {0} من Android Gradle Plugin غير موجود في الجدول الرسمي المحفوظ."), agp));
            else if (gradle.CompareTo(agpRow.Gradle) < 0) i.Add(Status.Incompatible, F(Lang.T("يحتاج Android Gradle Plugin {0} إلى Gradle {1} على الأقل."), agp, agpRow.Gradle), F(Lang.T("ارفع الإصدار إلى {0} أو أحدث."), least), "gradlew wrapper --gradle-version " + least);
            FlutterLimit(i, "Gradle", gradle);
            Fine(i, F(Lang.T("يناسب Android Gradle Plugin {0}."), agp));
        }

        void CheckAgp()
        {
            var i = Item("agp", "Android Gradle Plugin", p.Agp); i.Source = Versions.Get("api-agp").Source;
            var api = Api(p.CompileSdk, x => x.CompileSdk);
            var forApi = api == null ? null : Versions.AgpForApi(api);
            var least = Max(forApi, r.Flutter?.Error.GetValueOrDefault("AGP"));
            if (least != null) i.Required = least + "+";
            if (!Readable(i, p.Agp, agp, "settings.gradle, build.gradle")) return;
            FlutterLimit(i, "AGP", agp);
            if (forApi != null && agp.CompareTo(forApi) < 0) i.Add(Status.Warning, F(Lang.T("يستخدم المشروع Android API {0}، وأول إصدار يدعمه رسميًا هو {1}."), api, forApi), F(Lang.T("ارفع الإصدار إلى {0} أو أحدث."), least));
            if (agpRow == null) i.Add(Status.Unknown, F(Lang.T("الإصدار {0} من Android Gradle Plugin غير موجود في الجدول الرسمي المحفوظ."), agp));
            Fine(i, api == null ? Lang.T("الإصدار مدعوم.") : F(Lang.T("يدعم Android API {0}."), api));
        }

        void CheckKotlin()
        {
            // Android Gradle Plugin 9 and later compile Kotlin themselves.
            if (p.Kotlin == null && agp != null && agp.Major >= 9) return;
            var i = Item("kotlin", "Kotlin", p.Kotlin); i.Source = Versions.Get("kotlin").Source;
            if (r.Flutter?.Error.GetValueOrDefault("KGP") is { } min) i.Required = min + "+";
            if (!Readable(i, p.Kotlin, kotlin, "settings.gradle, build.gradle")) return;
            FlutterLimit(i, "KGP", kotlin);
            var row = Versions.FindKotlin(kotlin);
            if (row == null) { i.Add(Status.Unknown, F(Lang.T("الإصدار {0} من Kotlin غير موجود في الجدول الرسمي المحفوظ."), kotlin)); return; }
            foreach (var (name, v, least, most) in new[] { ("Gradle", gradle, row.MinGradle, row.MaxGradle), ("Android Gradle Plugin", agp, row.MinAgp, row.MaxAgp) })
            {
                if (v == null) continue;
                if (!Versions.AtLeast(v, least)) i.Add(Status.Incompatible, F(Lang.T("يحتاج Kotlin {0} إلى {1} {2} على الأقل، وفي المشروع {3}."), kotlin, name, least, v), F(Lang.T("ارفع إصدار {0} إلى {1} أو أحدث."), name, least));
                else if (!Versions.AtMost(v, most)) i.Add(Status.Warning, F(Lang.T("اختُبر Kotlin {0} رسميًا حتى {1} {2}، وفي المشروع {3}. قد يعمل مع تحذيرات."), kotlin, name, most, v), Lang.T("ارفع إصدار Kotlin إن ظهرت مشاكل في البناء."));
            }
            Fine(i, Lang.T("يناسب إصداري Gradle وAndroid Gradle Plugin في المشروع."));
        }

        // ---- Java ----

        static string Range(List<int> v)
        {
            if (v.Count == 0) return "";
            return v.Count == 1 ? "JDK " + v[0] : "JDK " + v[0] + " - " + v[^1];
        }

        void CheckJdk()
        {
            var i = Item("jdk", "JDK"); i.Source = Versions.Get("java-gradle").Source;
            var least = Math.Max(agpRow?.Jdk ?? 0, (int)(r.Flutter?.Error.GetValueOrDefault("Java")?.Major ?? 0));
            if (gradle != null) r.JavaRange = Versions.JavaFor(gradle).Where(j => j >= least).ToList();
            if (r.JavaRange != null) i.Required = Range(r.JavaRange); else if (least > 0) i.Required = "JDK " + least + "+";

            JdkInfo used; string source, broken = null;
            var written = m.UserGradleJavaHome ?? p.GradleJavaHome?.Value;
            if (!string.IsNullOrEmpty(written)) { used = JdkManager.Read(written) ?? m.Jdks.FirstOrDefault(j => string.Equals(j.Path, written, Os.PathCase)); source = "org.gradle.java.home"; if (used == null) broken = written; }
            else if (int.TryParse(p.DaemonJdk?.Value, out var daemon)) { used = m.Jdks.FirstOrDefault(j => j.Major == daemon); source = "gradle-daemon-jvm.properties"; if (used == null) i.Add(Status.Missing, F(Lang.T("يطلب المشروع JDK {0} لتشغيل Gradle، وهو غير مثبت."), daemon), F(Lang.T("ثبّت JDK {0}."), daemon), Install(daemon)); }
            else { used = m.FlutterJdk; source = m.FlutterJdkSource; broken = m.BrokenJdk; }

            var fitting = r.JavaRange == null ? new() : m.Jdks.Where(j => r.JavaRange.Contains(j.Major)).ToList();
            i.Alternatives.AddRange(fitting.Where(j => used == null || !string.Equals(j.Path, used.Path, Os.PathCase)).Select(j => "JDK " + j.Version + "   " + j.Path));
            var switchTo = i.Alternatives.Count > 0 ? Lang.T("اختر لهذا المشروع أحد إصدارات JDK البديلة المثبتة.") : null;
            var best = r.JavaRange == null || r.JavaRange.Count == 0 ? 0 : JdkManager.Wanted.Contains(JdkManager.Recommended) && r.JavaRange.Contains(JdkManager.Recommended) ? JdkManager.Recommended : r.JavaRange.LastOrDefault(j => JdkManager.Wanted.Contains(j));
            var command = switchTo == null && best > 0 ? Install(best) : null;
            var fix = switchTo ?? (best > 0 ? F(Lang.T("ثبّت JDK {0}."), best) : null);
            if (used == null)
            {
                if (broken != null) i.Add(Status.Missing, F(Lang.T("يشير {0} إلى مجلد لا يحتوي JDK كاملًا: {1}"), source, broken), fix, command);
                else if (i.Status == Status.Compatible) i.Add(Status.Missing, Lang.T("لم أجد JDK يستخدمه Flutter على هذا الجهاز."), fix, command);
                return;
            }
            r.Jdk = used;
            i.Current = used.Version + (source.Length > 0 ? " (" + source + ")" : ""); i.Place = used.Path;
            if (gradle != null)
            {
                var runs = Versions.JavaRunsGradle(used.Major, gradle);
                if (runs == null) i.Add(Status.Unknown, F(Lang.T("الإصدار JDK {0} غير موجود في جدول Gradle الرسمي المحفوظ."), used.Major), fix);
                else if (runs == false)
                {
                    var from = Versions.GradleForJava(used.Major);
                    i.Add(Status.Incompatible, from != null && gradle.CompareTo(from) < 0 ? F(Lang.T("يعمل JDK {0} مع Gradle {1} أو أحدث، وفي المشروع Gradle {2}."), used.Major, from, gradle) : F(Lang.T("لم يعد Gradle {0} يعمل على JDK {1}."), gradle, used.Major), fix, command);
                }
            }
            else i.Add(Status.Unknown, Lang.T("لم أعرف إصدار Gradle، فلا يمكن معرفة أحدث JDK يناسبه."));
            if (agpRow != null && used.Major < agpRow.Jdk) i.Add(Status.Incompatible, F(Lang.T("يحتاج Android Gradle Plugin {0} إلى JDK {1} على الأقل."), agp, agpRow.Jdk), fix, command);
            FlutterLimit(i, "Java", Revision.Parse(used.Major + ""));
            Fine(i, F(Lang.T("يناسب Gradle {0} وAndroid Gradle Plugin {1}."), gradle, agp == null ? "?" : agp.ToString()));
        }

        static string Install(int major) { return JdkManager.Wanted.Contains(major) ? "androidsdk jdk " + major : null; }

        void CheckJavaTarget()
        {
            var jdk = r.Jdk;
            if (p.Toolchain != null)
            {
                var i = Item("toolchain", "Java Toolchain", p.Toolchain);
                if (int.TryParse(p.Toolchain.Value, out var wanted))
                {
                    i.Required = "JDK " + wanted;
                    if (m.Jdks.Any(j => j.Major == wanted)) Fine(i, Lang.T("هذا الإصدار مثبت."));
                    else if (p.ToolchainDownload) i.Add(Status.Warning, F(Lang.T("سينزّل Gradle إصدار JDK {0} عند أول بناء، لأنه غير مثبت."), wanted), F(Lang.T("ثبّت JDK {0}."), wanted), Install(wanted));
                    else i.Add(Status.Missing, F(Lang.T("يترجم المشروع بإصدار JDK {0}، وهو غير مثبت."), wanted), F(Lang.T("ثبّت JDK {0}."), wanted), Install(wanted));
                }
                else Readable(i, p.Toolchain, null, "");
            }
            else if (p.JavaTarget != null && int.TryParse(p.JavaTarget.Value, out var target) && jdk != null && target > jdk.Major)
                Item("java-target", Lang.T("إصدار Java في الكود"), p.JavaTarget).Add(Status.Incompatible, F(Lang.T("يترجم المشروع لإصدار Java {0}، وJDK المستخدم هو {1}."), target, jdk.Major), F(Lang.T("استخدم JDK {0} أو أحدث."), target));
        }

        // ---- Android SDK ----

        /// <summary>The value in the project, or the one that the Flutter version gives.</summary>
        string Api(Setting s, Func<FlutterNeeds, string> fromFlutter) { return s?.Value ?? (s?.FromFlutter != null && r.Flutter?.Needs != null ? fromFlutter(r.Flutter.Needs) : null); }

        string Shown(Setting s, string value) { return s?.FromFlutter != null && value != null ? F(Lang.T("{0} (من Flutter {1})"), value, r.Flutter.Version) : value ?? ""; }

        void CheckSdk()
        {
            var local = m.ProfileSdk ? null : p.LocalSdk?.Value; var exists = local != null && Directory.Exists(local);
            var i = Item("android-sdk", "Android SDK"); i.Place = p.LocalSdk?.Place ?? "";
            r.AndroidSdk = exists ? Os.Trim(Path.GetFullPath(local)) : m.AndroidSdk;
            i.Current = r.AndroidSdk ?? "";
            if (local != null && !exists) i.Add(Status.Warning, F(Lang.T("المسار المكتوب في {0} غير موجود: {1}"), p.LocalSdk.Place, local), Lang.T("شغّل flutter pub get في المشروع، فيكتب Flutter المسار الصحيح."), "flutter pub get");
            else if (exists && m.AndroidSdk != null && !string.Equals(r.AndroidSdk, Os.Trim(m.AndroidSdk), Os.PathCase)) i.Add(Status.Warning, F(Lang.T("يستخدم المشروع مجلدًا غير الذي يستخدمه Flutter ({0})، وسيغيّره Flutter في أول تشغيل."), m.AndroidSdk));
            if (r.AndroidSdk == null) i.Add(Status.Missing, Lang.T("لم أجد Android SDK على هذا الجهاز."), Lang.T("ثبّت الحزم المطلوبة بأداة Android SDK Manager."));
            else
            {
                var bad = Sdk.PathProblem(r.AndroidSdk);
                if (bad != null) i.Add(Status.Warning, bad);
                packages = m.Packages(r.AndroidSdk);
                Fine(i, F(Lang.T("فيه {0} حزمة مثبتة."), packages.Count));
            }

            // compileSdk
            var compile = Api(p.CompileSdk, x => x.CompileSdk);
            var c = Item("compile-sdk", "compileSdk", p.CompileSdk); c.Current = Shown(p.CompileSdk, compile);
            if (compile == null) NoApi(c, p.CompileSdk);
            else
            {
                // 37 and 37.0 are the same level, and the packages have used both names.
                var names = compile.Contains('.') ? new[] { compile } : new[] { compile, compile + ".0" };
                var name = "platforms;android-" + (int.Parse(compile.Split('.')[0]) >= 37 && !compile.Contains('.') ? compile + ".0" : compile);
                Package(c, names.Select(n => "platforms;android-" + n), name);
            }

            // targetSdk and minSdk
            var target = Api(p.TargetSdk, x => x.TargetSdk);
            var t = Item("target-sdk", "targetSdk", p.TargetSdk); t.Current = Shown(p.TargetSdk, target);
            if (target == null) NoApi(t, p.TargetSdk);
            else if (compile != null && Revision.Parse(target).CompareTo(Revision.Parse(compile)) > 0) t.Add(Status.Warning, F(Lang.T("أعلى من compileSdk ({0})."), compile), Lang.T("اجعل compileSdk مساويًا له أو أعلى."));
            else Fine(t, Lang.T("لا يتجاوز compileSdk."));

            var min = Api(p.MinSdk, x => x.MinSdk);
            var n = Item("min-sdk", "minSdk", p.MinSdk); n.Current = Shown(p.MinSdk, min);
            if (r.Flutter?.Error.GetValueOrDefault("MinSdk") is { } lowest) n.Required = lowest + "+";
            if (min == null) NoApi(n, p.MinSdk);
            else
            {
                if (target != null && Revision.Parse(min).CompareTo(Revision.Parse(target)) > 0) n.Add(Status.Incompatible, F(Lang.T("أعلى من targetSdk ({0})."), target));
                FlutterLimit(n, "MinSdk", Revision.Parse(min));
                Fine(n, Lang.T("يقبله إصدار Flutter المستخدم."));
            }

            var ndk = Api(p.Ndk, x => x.Ndk);
            if (p.Ndk != null)
            {
                var k = Item("ndk", "NDK", p.Ndk); k.Current = Shown(p.Ndk, ndk);
                if (ndk == null) NoApi(k, p.Ndk); else Package(k, new[] { "ndk;" + ndk }, "ndk;" + ndk);
            }
            var tools = p.BuildTools?.Value ?? (p.BuildTools == null ? agpRow?.BuildTools : null);
            if (tools != null || p.BuildTools != null)
            {
                var b = Item("build-tools", "Build-Tools", p.BuildTools); b.Current = p.BuildTools == null ? F(Lang.T("{0} (من Android Gradle Plugin)"), tools) : tools ?? "";
                if (p.BuildTools == null) b.Source = Versions.Get("agp").Source;
                if (tools == null) Readable(b, p.BuildTools, null, ""); else Package(b, new[] { "build-tools;" + tools }, "build-tools;" + tools);
            }
            if (r.AndroidSdk == null) return;

            var line = Item("cmdline-tools", "Command-line Tools");
            var have = packages.Where(x => x.Path.StartsWith("cmdline-tools;")).ToList();
            line.Current = string.Join(", ", have.Select(x => x.Revision));
            if (have.Count == 0) line.Add(Status.Warning, Lang.T("غير مثبتة. يحتاجها Flutter لقراءة التراخيص وفحص بيئة Android."), Lang.T("ثبّت الحزمة الناقصة."), "androidsdk install \"cmdline-tools;latest\"");
            else Fine(line, Lang.T("مثبتة."));

            var l = Item("licenses", Lang.T("تراخيص Android")); l.Required = "android-sdk-license";
            var file = Path.Combine(r.AndroidSdk, "licenses", "android-sdk-license");
            string[] accepted;
            try { accepted = File.Exists(file) ? File.ReadAllLines(file).Select(x => x.Trim()).Where(x => x.Length > 0).ToArray() : Array.Empty<string>(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { l.Add(Status.Unknown, Lang.T("تعذّرت قراءة الملف: ") + e.Message); return; }
            const string accept = "androidsdk accept android-sdk-license";
            if (accepted.Length == 0) l.Add(Status.Missing, Lang.T("لم تُقبل بعد، فلا يستطيع Gradle تنزيل أي حزمة ناقصة."), Lang.T("اقرأ الترخيص واقبله بنفسك."), accept);
            else if (!accepted.Contains(LicenseHash, StringComparer.OrdinalIgnoreCase)) l.Add(Status.Warning, Lang.T("قُبل نص أقدم من الترخيص. الحزم الجديدة قد تطلب قبول النص الحالي."), Lang.T("اقرأ الترخيص واقبله بنفسك."), accept);
            else { l.Current = Lang.T("مقبول"); Fine(l, Lang.T("النص الحالي من الترخيص مقبول.")); }
        }

        void NoApi(Item i, Setting s)
        {
            if (s?.FromFlutter != null) i.Add(Status.Unknown, r.Flutter == null ? Lang.T("يأخذ المشروع هذه القيمة من Flutter، ولم أجد الإصدار المستخدم.") : Lang.T("يأخذ المشروع هذه القيمة من Flutter، ولم أجدها في الإصدار المستخدم."));
            else Readable(i, s, null, p.AppFile);
        }

        void Package(Item i, IEnumerable<string> names, string install)
        {
            i.Required = install;
            if (r.AndroidSdk == null) { i.Add(Status.Missing, Lang.T("لم أجد Android SDK على هذا الجهاز.")); return; }
            var found = packages.FirstOrDefault(x => names.Contains(x.Path));
            if (found != null) { Fine(i, F(Lang.T("الحزمة {0} مثبتة."), found.Path)); return; }
            i.Add(Status.Missing, F(Lang.T("الحزمة {0} غير مثبتة. قد ينزّلها Gradle عند البناء إن كان ترخيصها مقبولًا."), install), Lang.T("ثبّت الحزمة الناقصة."), "androidsdk install \"" + install + "\"");
            var kind = install.Split(';')[0] + ";";
            i.Alternatives.AddRange(packages.Where(x => x.Path.StartsWith(kind)).Select(x => x.Path));
        }

        void CheckPath()
        {
            if (!Os.Windows || p.OverridePathCheck || p.Root.All(c => c < 128)) return;
            Item("project-path", Lang.T("مسار المشروع")).Add(Status.Incompatible, Lang.T("في مسار المشروع حروف غير إنجليزية، ويوقف Android Gradle Plugin البناء على ويندوز لهذا السبب."), Lang.T("انقل المشروع إلى مسار بحروف إنجليزية فقط."));
            r.Items[^1].Current = p.Root;
        }
    }
}
