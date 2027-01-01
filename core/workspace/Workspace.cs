using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ApiContract;
using FlutterAuthGen;
using ProjectDoctor;
using SdkManager;

namespace FlutterWorkspace
{
    public enum StepState { Done, Next, Waiting, Problem }
    public class WorkspaceStep { public int Number; public string Id = "", Title = "", Detail = ""; public StepState State; }

    /// <summary>What the last run of a step gave. It belongs to this computer and is not in the workspace file.</summary>
    public class StepResult
    {
        public string Step { get; set; } = ""; public bool Ok { get; set; } public List<string> Values { get; set; } = new(); public DateTime Time { get; set; }
        /// <summary>The real backend could not be compared.</summary>
        [JsonIgnore] public bool Obstacle => Step == "backend" && !Ok && Values.Count > 3 && Values[3].Length > 0;
        /// <summary>Made when it is shown, so that it follows the language.</summary>
        [JsonIgnore] public string Text
        {
            get
            {
                string V(int i) => i < Values.Count ? Values[i] : ""; var all = string.Join(Lang.T("، "), Values.Select(v => v == "app" ? Lang.T("التطبيق ضد السيرفر التجريبي") : v));
                return Step switch
                {
                    "doctor" => Ok ? Lang.T("لا يوجد ما يمنع البناء.") : Lang.T("يحتاج إصلاحًا: ") + all, "test" => Ok ? Lang.T("نجح الفحص والاختبارات، والتطبيق يفهم السيرفر التجريبي.") : Lang.T("لم ينجح: ") + all,
                    _ => Ok ? Lang.T("طابقت الردود العقد: ") + V(1) + Lang.T("، ولم تُجرَّب: ") + V(2) : V(1) == "0" ? Lang.T("لم يُجرَّب أي طلب.") : V(3).Length > 0 ? ApiContract.Obstacle.Text(V(3)) : Lang.T("فروق قد تكسر التطبيق: ") + V(0)
                };
            }
        }
    }

    /// <summary>The choices for a new app.</summary>
    public class AppOptions { public string Name = "", Platforms = "android", Language = "", State = "cubit", Models = "plain", Flutter = ""; public bool Offline; }

    /// <summary>One file that connects a contract, the test servers, an app and the real backend. Each tool also works without it.</summary>
    public class Workspace
    {
        public const string FileName = "workspace.json";
        public int Version { get; set; } = 1; public string Name { get; set; } = "";
        /// <summary>Paths from the folder of this file. An app can also be somewhere else, and then it is a whole path.</summary>
        public string Contract { get; set; } = ""; public string Servers { get; set; } = "servers.json"; public string App { get; set; } = "";
        /// <summary>The address of the real backend. No tokens belong in this file.</summary>
        public string Backend { get; set; } = "";
        [JsonIgnore] public string Folder { get; private set; } = "";

        static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        string At(string path) { return path.Length == 0 ? "" : Path.IsPathRooted(path) ? path : Path.GetFullPath(Os.Join(Folder, path)); }
        [JsonIgnore] public string ContractFile => At(Contract); [JsonIgnore] public string ServersPath => At(Servers); [JsonIgnore] public string AppFolder => At(App);

        // ---- The file ----

        public static Workspace Create(string folder, string name)
        {
            folder = Os.Trim(Path.GetFullPath(folder)); if (File.Exists(Path.Combine(folder, FileName))) throw new UserException(Lang.T("توجد مساحة عمل في هذا المجلد: ") + folder);
            var w = new Workspace { Folder = folder, Name = string.IsNullOrWhiteSpace(name) ? Path.GetFileName(folder) : name.Trim() }; Directory.CreateDirectory(folder); w.Save(); return w;
        }

        /// <summary>The file, or a folder that has it.</summary>
        public static Workspace Load(string path)
        {
            path = Path.GetFullPath(path); var file = Directory.Exists(path) ? Path.Combine(path, FileName) : path; if (!File.Exists(file)) throw new UserException(Lang.T("لا توجد مساحة عمل هنا: ") + path);
            Workspace w; try { w = JsonSerializer.Deserialize<Workspace>(File.ReadAllText(file)); } catch (JsonException e) { throw new UserException(Lang.T("ملف مساحة العمل ليس صحيحًا: ") + e.Message, e); }
            if (w == null || w.Name == null || w.Contract == null || w.Servers == null || w.App == null || w.Backend == null) throw new UserException(Lang.T("ملف مساحة العمل ليس صحيحًا: ") + file);
            if (w.Version != 1) throw new UserException(Lang.T("هذا الملف من إصدار أحدث من الأداة: ") + file); w.Folder = Path.GetDirectoryName(file); return w;
        }

        public void Save() { Profiles.Atomic(Path.Combine(Folder, FileName), new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(this, Json) + "\n")); }
        string Relative(string path) { var r = Path.GetRelativePath(Folder, Path.GetFullPath(path)); return Path.IsPathRooted(r) || r.StartsWith("..") ? Path.GetFullPath(path) : r.Replace('\\', '/'); }

        // ---- Results of this computer ----

        string ResultsFile => Path.Combine(Profiles.DefaultFolder, "workspaces", Profiles.Id(Folder) + ".json"); Dictionary<string, StepResult> results;
        [JsonIgnore] public Dictionary<string, StepResult> Results { get { if (results == null) try { results = File.Exists(ResultsFile) ? JsonSerializer.Deserialize<Dictionary<string, StepResult>>(File.ReadAllText(ResultsFile)) : new(); } catch (Exception e) when (e is IOException || e is JsonException || e is UnauthorizedAccessException) { results = new(); } return results; } }
        void Remember(string step, bool ok, IEnumerable<string> values) { Results[step] = new StepResult { Step = step, Ok = ok, Values = values.ToList(), Time = DateTime.UtcNow }; Store(); }
        void Store() { try { Profiles.Atomic(ResultsFile, Encoding.UTF8.GetBytes(JsonSerializer.Serialize(Results, Json))); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } }
        void Forget(params string[] steps) { foreach (var s in steps) Results.Remove(s); Store(); }

        // ---- Where things stand ----

        public List<WorkspaceStep> Steps()
        {
            var list = new List<WorkspaceStep>(); void Add(string id, string title, bool done, string detail, bool problem = false) { list.Add(new WorkspaceStep { Number = list.Count + 1, Id = id, Title = title, Detail = detail, State = problem ? StepState.Problem : done ? StepState.Done : StepState.Waiting }); }
            void Try(string id, string title, string waiting, bool there, Func<(bool, string)> look) { if (!there) { Add(id, title, false, waiting); return; } try { var (ok, text) = look(); Add(id, title, ok, text); } catch (Exception e) when (e is UserException or InputException or IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException) { Add(id, title, false, e.Message, true); } }
            Contract c = null; Add("workspace", Lang.T("مساحة العمل"), true, Folder);
            Try("contract", Lang.T("عقد الـ API"), Lang.T("ملف OpenAPI أو Swagger أو Postman."), Contract.Length > 0, () => { c = LoadContract(); return (true, c.Title + "   •   " + c.Operations.Count + Lang.T(" طلب") + (c.Notes.Count > 0 ? "   •   " + Lang.T("ملاحظات: ") + c.Notes.Count : "")); });
            Try("server", Lang.T("سيرفر تجريبي"), Lang.T("سيرفر محلي ببيانات من العقد."), File.Exists(ServersPath), () => { var f = ServersFile.Load(ServersPath); return (f.Servers.Count > 0, string.Join(", ", f.Servers.Select(s => s.Kind + "  http://localhost:" + s.Port))); });
            Try("app", Lang.T("تطبيق Flutter"), Lang.T("مشروع كامل مع ميزة لكل جزء من العقد."), App.Length > 0 && File.Exists(Path.Combine(AppFolder, "pubspec.yaml")), () => { var fresh = c == null ? 0 : Generate.Requests(c, AppFolder).Count(r => r.Ready); return (fresh == 0, fresh == 0 ? App : Lang.T("طلبات في العقد وليست في التطبيق: ") + fresh); });
            foreach (var (id, title, waiting) in new[] { ("doctor", "Project Doctor", Lang.T("هل يناسب المشروع أدوات هذا الجهاز؟")), ("test", Lang.T("الاختبار"), Lang.T("الفحص والاختبارات، ثم التطبيق ضد السيرفر التجريبي.")), ("backend", Lang.T("الـ Backend الحقيقي"), Lang.T("مقارنته مع العقد، ثم التبديل إليه.")) })
            { var r = Results.GetValueOrDefault(id); Add(id, title, r?.Ok == true, r == null ? waiting : r.Text + "   •   " + r.Time.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), r?.Ok == false); }
            var next = list.FirstOrDefault(s => s.State != StepState.Done); if (next is { State: StepState.Waiting }) next.State = StepState.Next; return list;
        }

        // ---- 2. Contract ----

        public Contract LoadContract() { if (Contract.Length == 0) throw new UserException(Lang.T("اختر ملف العقد أولًا.")); if (!File.Exists(ContractFile)) throw new UserException(Lang.T("ملف العقد غير موجود: ") + ContractFile); return Mock.Load(ContractFile); }
        public Contract UseContract(string file) { var c = Mock.Load(Path.GetFullPath(file)); if (c.Operations.Count == 0) throw new UserException(Lang.T("لا يوجد طلب في هذا العقد.")); Contract = Relative(Inside(Path.GetFullPath(file))); Save(); Forget("test", "backend"); return c; }

        /// <summary>A contract from another folder is copied, so that the workspace can be shared and names no folder of this computer.</summary>
        string Inside(string file)
        {
            if (!Path.IsPathRooted(Relative(file))) return file; var to = Path.Combine(Folder, Path.GetFileName(file));
            if (File.Exists(to) && !string.Equals(to, ContractFile, Os.PathCase) && !File.ReadAllBytes(to).SequenceEqual(File.ReadAllBytes(file))) throw new UserException(Lang.T("يوجد ملف آخر بهذا الاسم في مساحة العمل: ") + to);
            File.Copy(file, to, true); return to;
        }

        // ---- 3. Test server ----

        /// <summary>Makes the server file, or adds what is new in the contract. Gives notes for the user.</summary>
        public (int New, int Kept, List<string> Notes) MakeServer(string kind = null, int port = 0)
        {
            var c = LoadContract(); var file = File.Exists(ServersPath) ? ServersFile.Load(ServersPath) : new ServersFile(); var notes = new List<string>(); var first = file.Servers.Count == 0;
            if (first) { var config = ServersFile.ReadConfig(AuthKind.Find(kind ?? Mock.KindFor(c)), new Dictionary<string, object>()); if (port > 0) config.Port = port; SignInLike(config, c, notes); file.Servers.Add(config); }
            var (added, _, kept) = Mock.AddTo(file, c, false, null, true); file.Save(ServersPath); notes.AddRange(c.Notes); Forget("test"); return (added, kept, notes);
        }

        static Operation Post(Contract c, string words) { return c.Operations.FirstOrDefault(o => o.Method == "POST" && !o.Path.Contains('{') && Regex.IsMatch(o.Path, "/(" + words + ")/?\\z", RegexOptions.IgnoreCase)); }
        static string Text(object v) { return JsonSerializer.Serialize(v, Json); }

        /// <summary>The server signs in with the paths and fields of the contract, as long as it understands them.</summary>
        static void SignInLike(ServerConfig config, Contract c, List<string> notes)
        {
            var login = Post(c, "login|signin|sign-in|log-in|token|authenticate"); if (login == null || config.Kind is "otp" or "oauth2") return;
            var copy = ServersFile.Copy(config); copy.LoginPath = login.Path.Trim('/');
            if ((login.BodyExample ?? (login.Body?.Type == "object" ? Examples.Of(login.Body) : null)) is Dictionary<string, object> { Count: > 0 } request) copy.Request = Text(request);
            var answer = login.Answers.FirstOrDefault(a => a.Key is >= 200 and < 300).Value; if ((answer?.Example ?? (answer?.Body == null ? null : Examples.Of(answer.Body))) is Dictionary<string, object> { Count: > 0 } response) copy.Response = Text(response);
            if (Post(c, "refresh|refresh[-_]token") is { } refresh) copy.RefreshPath = refresh.Path.Trim('/'); if (Post(c, "logout|signout|sign-out") is { } logout) copy.LogoutPath = logout.Path.Trim('/'); if (Post(c, "register|signup|sign-up") is { } register) copy.RegisterPath = register.Path.Trim('/');
            foreach (var complete in new[] { true, false })
            {
                // Without a token in the answer of the contract, the usual answer is used with the fields of the contract.
                if (!complete) copy.Response = config.Response;
                try { _ = new AuthServer(copy, _ => { }); config.LoginPath = copy.LoginPath; config.RefreshPath = copy.RefreshPath; config.LogoutPath = copy.LogoutPath; config.RegisterPath = copy.RegisterPath; config.Request = copy.Request; config.Response = copy.Response; if (!complete) notes.Add(Lang.T("لا يصف العقد مكان التوكن في رد الدخول، فيستخدم السيرفر شكله المعتاد.")); return; }
                catch (InputException e) { if (!complete) notes.Add(Lang.T("لم يستطع السيرفر استخدام طلب الدخول من العقد: ") + e.Message); }
            }
        }

        /// <summary>Starts every server of the file on this computer only. The caller stops them.</summary>
        public List<AuthServer> StartServers(Action<string> log)
        {
            if (!File.Exists(ServersPath)) throw new UserException(Lang.T("أنشئ السيرفر التجريبي أولًا.")); var started = new List<AuthServer>();
            try { foreach (var c in ServersFile.Load(ServersPath).Ready()) { var s = new AuthServer(c, log); s.Start(); started.Add(s); } return started; }
            catch { foreach (var s in started) s.Stop(); throw; }
        }

        // ---- 4. App ----

        /// <summary>The settings of an app that signs in to the first test server. The real backend has the same shape.</summary>
        public GenConfig AppFor(AppOptions o)
        {
            if (!File.Exists(ServersPath)) throw new UserException(Lang.T("أنشئ السيرفر التجريبي أولًا.")); var s = ServersFile.Load(ServersPath).Servers.FirstOrDefault() ?? throw new UserException(Lang.T("أنشئ السيرفر التجريبي أولًا.")); var kind = AuthKind.Find(s.Kind); var c = LoadContract();
            var g = new GenConfig
            {
                ProjectName = o.Name.Trim(), OutputDir = Folder, Platforms = o.Platforms, Language = o.Language.Length > 0 ? o.Language : Lang.Arabic ? "ar" : "en", State = o.State, Models = o.Models, Offline = o.Offline, FlutterPath = o.Flutter,
                BaseUrl = Backend.Length > 0 ? Backend : c.BaseUrl.StartsWith("https://") ? c.BaseUrl : "https://api.example.com/", DevUrl = "http://10.0.2.2:" + s.Port + "/", SignInPath = s.LoginPath, SignInRequest = s.Request, SignInResponse = s.Response, LogoutPath = s.LogoutPath,
                AuthType = s.Kind == "session" ? "cookie" : s.Kind == "api_key" ? "api_key" : s.Kind == "basic" ? "basic" : "bearer", ApiKeyHeader = s.ApiKeyHeader, TokenMode = kind.Refresh ? "refresh" : "permanent"
            };
            if (kind.Refresh) { g.RefreshPath = s.RefreshPath; g.RefreshResponse = s.RefreshResponse; if (s.Kind == "oauth2") { g.SignInForm = g.RefreshForm = true; g.RefreshRequest = "{\"grant_type\":\"=refresh_token\",\"refresh_token\":\"\"}"; } }
            if (kind.SendCode) { g.SendCodePath = s.SendCodePath; var id = Analyzer.Parse(s.Request, "Request") as Dictionary<string, object>; g.SendCodeRequest = Text(id.Where(x => !Regex.IsMatch(Analyzer.Norm(x.Key), "code|otp|pin")).ToDictionary(x => x.Key, x => x.Value)); }
            if (Post(c, "register|signup|sign-up") is { } register && kind.Register && (register.BodyExample ?? (register.Body?.Type == "object" ? Examples.Of(register.Body) : null)) is Dictionary<string, object> { Count: > 0 } body) { g.SignUpEnabled = true; g.SignUpPath = s.RegisterPath; g.SignUpRequest = Text(body); g.SignUpResponse = s.RegisterResponse.Length > 0 ? s.RegisterResponse : s.Response; }
            return g;
        }

        public bool MakeApp(AppOptions o, Action<string> log, Runner runner)
        {
            var config = AppFor(o); var ok = Generator.Create(config, log, runner); App = Relative(Path.Combine(Folder, config.ProjectName)); Save(); Forget("doctor", "test", "backend"); return ok;
        }

        /// <summary>An app that is there already. It must have the structure that the generator knows.</summary>
        public void UseApp(string folder) { Features.List(folder); var lost = Features.Check(folder).Where(n => !n.Found).ToList(); if (lost.Count > 0) throw new UserException(Lang.T("بنية المشروع مختلفة، ولن أكتب فيه كودًا لا يعمل. الناقص:\n") + string.Join("\n", lost.Take(8).Select(n => n.File + ": " + n.What))); App = Relative(folder); Save(); Forget("doctor", "test", "backend"); }

        /// <summary>The requests of the contract that the app does not have, as one addition. Null when there is nothing new.</summary>
        public FeaturePlan PlanFeatures() { if (App.Length == 0) throw new UserException(Lang.T("أنشئ التطبيق أولًا.")); var ready = Generate.Requests(LoadContract(), AppFolder).Where(r => r.Ready).Select(r => r.Config).ToList(); return ready.Count == 0 ? null : Features.Plan(ready); }
        public bool AddFeatures(FeaturePlan plan, string flutter, Action<string> log, Runner runner) { var ok = plan.Apply(flutter, log, runner); Forget("test"); return ok; }

        // ---- 5. Doctor ----

        public async Task<Report> Doctor(bool offline, CancellationToken ct)
        {
            if (App.Length == 0) throw new UserException(Lang.T("أنشئ التطبيق أولًا."));
            var project = ProjectInfo.Load(AppFolder); var machine = Machine.Detect(project); Profiles.Apply(new Profiles().Get(project.Root), machine); machine.Releases = await Machine.LoadReleases(offline, ct).ConfigureAwait(false);
            var r = ProjectDoctor.Doctor.Check(project, machine); var bad = r.Items.Where(i => i.Status >= Status.Missing).Select(i => i.Title).ToList(); Remember("doctor", bad.Count == 0, bad); return r;
        }

        // ---- 6. Tests ----

        public const string BackendTest = "test/backend_test.dart";

        /// <summary>A test that signs in through the app and reads every list, against a running backend. Without an address it is skipped.</summary>
        public string BackendTestCode()
        {
            var package = Regex.Match(File.ReadAllText(Path.Combine(AppFolder, "pubspec.yaml")), @"^name:\s*(\w+)", RegexOptions.Multiline).Groups[1].Value; var s = ServersFile.Load(ServersPath).Servers[0]; var a = Analyzer.Run(AppFor(new AppOptions { Name = package }));
            var imports = new SortedSet<string>(StringComparer.Ordinal); var reads = new List<string>(); string Lib(string path) => "import 'package:" + package + "/" + path + "';";
            foreach (var f in Directory.GetFiles(Path.Combine(AppFolder, "lib", "features"), "*.dart", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(Path.Combine(AppFolder, "lib"), f).Replace('\\', '/')).Where(f => f.Contains("/domain/usecases/get_")).OrderBy(f => f, StringComparer.Ordinal))
            {
                var code = File.ReadAllText(Os.Join(AppFolder, "lib/" + f)); var name = Regex.Match(code, @"\bclass (Get\w+)").Groups[1].Value; var call = Regex.Match(code, @"\bcall\(\s*(?:(\w+) params,?\s*)?\)"); if (name.Length == 0 || !call.Success) continue; var given = "";
                if (call.Groups[1].Success) { var file = f.Replace("/usecases/", "/entities/").Replace(".dart", "_params.dart"); var p = Os.Join(AppFolder, "lib/" + file); if (!File.Exists(p) || Regex.IsMatch(File.ReadAllText(p), @"\brequired this\.")) continue; given = "const " + call.Groups[1].Value + "()"; imports.Add(Lib(file)); }
                imports.Add(Lib(f)); reads.Add("    expect(await getIt<" + name + ">()(" + given + "), isA<Ok<Object?>>(), reason: '" + name + "');");
            }
            string Value(FlutterAuthGen.Field f) => f.Name + ": " + Dart.Literal(f.Sample, null);
            imports.UnionWith(new[] { "app/injection.dart", "core/error/result.dart", "features/auth/domain/entities/sign_in_params.dart", "features/auth/domain/usecases/sign_in.dart" }.Select(Lib)); if (a.CodeFields != null) imports.Add(Lib("features/auth/domain/usecases/send_code.dart"));
            var b = new StringBuilder("import 'dart:io';\n\nimport 'package:flutter_secure_storage/flutter_secure_storage.dart';\nimport 'package:flutter_test/flutter_test.dart';\n" + string.Join("\n", imports) + "\n\nconst _backend = String.fromEnvironment('API_BASE_URL');\n\n/// Signs in as the example user and reads every list:\n/// flutter test " + BackendTest + " --dart-define=API_BASE_URL=http://127.0.0.1:" + s.Port + "/\nvoid main() {\n  test('the app understands the backend', () async {\n");
            b.Append("    TestWidgetsFlutterBinding.ensureInitialized();\n    // The test binding answers every request with 400.\n    HttpOverrides.global = null;\n    FlutterSecureStorage.setMockInitialValues({});\n    configureDependencies();\n    addTearDown(getIt.reset);\n");
            if (a.CodeFields != null) b.Append("    expect(await getIt<SendCode>()(" + string.Join(", ", a.CodeFields.Select(Value)) + "), isA<Ok<void>>());\n");
            b.Append("    final signedIn = await getIt<SignIn>()(\n      const SignInParams(" + string.Join(", ", a.SignInFields.Select(Value)) + "),\n    );\n    expect(signedIn, isA<Ok<void>>(), reason: 'sign-in');\n\n" + string.Join("\n", reads) + "\n  }, skip: _backend.isEmpty);\n}\n"); return b.ToString();
        }

        /// <summary>Checks and tests the app, then runs it against its test server.</summary>
        public bool Test(string flutter, Action<string> log, Runner runner)
        {
            if (App.Length == 0) throw new UserException(Lang.T("أنشئ التطبيق أولًا.")); if (!File.Exists(flutter)) throw new UserException(Lang.T("لم أجد Flutter على جهازك.")); var file = Os.Join(AppFolder, BackendTest); var code = BackendTestCode();
            // The user may have changed it, so only an unchanged or missing one is written.
            if (!File.Exists(file)) File.WriteAllText(file, code, new UTF8Encoding(false)); var dart = Path.Combine(Path.GetDirectoryName(flutter), Os.Script("dart")); if (File.Exists(dart)) runner.Run(dart, "format " + BackendTest, AppFolder);
            var problems = new List<string>(); if (runner.Run(flutter, "analyze", AppFolder) != 0) problems.Add("flutter analyze"); if (runner.Run(flutter, "test", AppFolder) != 0) problems.Add("flutter test");
            var servers = StartServers(l => log("[server] " + l)); try { if (runner.Run(flutter, "test " + BackendTest + " --dart-define=API_BASE_URL=http://127.0.0.1:" + servers[0].Config.Port + "/", AppFolder) != 0) problems.Add("app"); } finally { foreach (var s in servers) s.Stop(); }
            Remember("test", problems.Count == 0, problems); return problems.Count == 0;
        }

        // ---- 7. The real backend ----

        /// <summary>The contract of the real backend, from a file or an address.</summary>
        public static async Task<Contract> LoadReal(string place, CancellationToken ct)
        {
            if (!place.StartsWith("http://") && !place.StartsWith("https://")) return Mock.Load(place);
            using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(30) }; return Reader.Read(await http.GetStringAsync(place, ct).ConfigureAwait(false), new Uri(place).Host);
        }

        /// <summary>Sends GET requests to the real backend and compares the answers with the contract. real: also its own contract.</summary>
        public async Task<(List<Checked> Answers, List<Difference> Contract)> CheckBackend(string url, Dictionary<string, string> headers, Contract real, Action<Checked> done, CancellationToken ct)
        {
            var c = LoadContract(); var answers = await new Probe(c, url, headers).Run(false, done, ct).ConfigureAwait(false); var differences = real == null ? new() : Compare.Contracts(c, real);
            var bad = answers.SelectMany(a => a.Differences).Concat(differences).Count(d => d.Breaking); var tried = answers.Count(a => a.Skipped.Length == 0); var ok = bad == 0 && tried > 0; Backend = url.TrimEnd('/') + "/"; Save();
            Remember("backend", ok, new[] { bad, tried, answers.Count - tried }.Select(n => n + "").Append(ApiContract.Obstacle.Of(answers))); return (answers, differences);
        }

        /// <summary>The address of the real backend in the app. Only after a check without breaking differences. Apply it with ProjectFixer.</summary>
        public FixPlan PlanSwitch(bool anyway = false)
        {
            if (App.Length == 0) throw new UserException(Lang.T("أنشئ التطبيق أولًا.")); if (Backend.Length == 0 || Results.GetValueOrDefault("backend") is not { } r) throw new UserException(Lang.T("افحص الـ Backend الحقيقي أولًا.")); if (!r.Ok && !anyway) throw new UserException((r.Obstacle ? Lang.T("لم أبدّل العنوان. ") : Lang.T("لا يطابق الـ Backend العقد، فلم أبدّل. ")) + r.Text);
            var plan = new FixPlan { Project = AppFolder };
            foreach (var (name, pattern) in new[] { ("lib/core/config/environment.dart", @"(\bprod\(\s*')([^']*)(')"), ("lib/core/network/api_endpoints.dart", @"('API_BASE_URL',\s*defaultValue:\s*')([^']*)(')") })
            {
                var file = Os.Join(AppFolder, name); if (!File.Exists(file)) continue; var before = File.ReadAllBytes(file); var text = Encoding.UTF8.GetString(before); var m = Regex.Match(text, pattern); if (!m.Success) continue;
                if (m.Groups[2].Value != Backend) plan.Files.Add(new FileChange { Name = name, Before = before, After = new UTF8Encoding(false).GetBytes(text.Remove(m.Groups[2].Index, m.Groups[2].Length).Insert(m.Groups[2].Index, Backend.Replace("\\", "\\\\").Replace("'", "\\'").Replace("$", "\\$"))) }); return plan;
            }
            throw new UserException(Lang.T("لم أجد عنوان الـ API في التطبيق."));
        }
    }
}
