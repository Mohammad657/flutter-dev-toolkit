using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace FlutterAuthGen
{
    /// <summary>One API request to add to a project that this tool created. Also the format of the CLI config file.</summary>
    public class FeatureConfig
    {
        public string ProjectDir = "";
        public string FlutterPath = "";
        public string Feature = "";
        /// <summary>True: a new feature. False: add to a feature that exists.</summary>
        public bool NewFeature = true;
        /// <summary>GET, POST, PUT, PATCH or DELETE.</summary>
        public string Method = "GET";
        /// <summary>For example products/{id} or products?page=1.</summary>
        public string Path = "";
        public string Request = "";
        /// <summary>json, multipart or urlencoded.</summary>
        public string BodyType = "json";
        public string Response = "";
        public bool Page = true;
        public string PageTitle = "";
        /// <summary>Optional names that replace the proposed ones.</summary>
        public string ActionName = "";
        public string ModelName = "";
        /// <summary>Where the data is in the response, like data.items. A dot means the whole response.</summary>
        public string DataPath = "";
        /// <summary>Empty for a request. sse or websocket for a connection that stays open: Response is then one message.</summary>
        public string Live = "";
        /// <summary>The answer of a GET is a file, not JSON.</summary>
        public bool Download;
        /// <summary>Fields of the request that may be missing. The form does not require them.</summary>
        public List<string> Optional = new List<string>();
        /// <summary>The values that a parameter of the address can have, such as { "sort": ["price", "-price"] }.</summary>
        public Dictionary<string, List<string>> Choices = new Dictionary<string, List<string>>();
    }

    /// <summary>The type of a JSON value, found from one or more examples of it.</summary>
    class Shape
    {
        public string Key, Name, ClassName, Label;
        /// <summary>string, int, double, bool, date, map, list, any, object, objects or values.</summary>
        public string Kind;
        public string ItemKind;
        public bool Unknown; // every example was null
        public List<Shape> Fields = new List<Shape>();

        static readonly Dictionary<string, string> Types = new Dictionary<string, string> { { "string", "String" }, { "int", "int" }, { "double", "double" }, { "bool", "bool" }, { "date", "DateTime" }, { "map", "Map<String, dynamic>" }, { "list", "List<dynamic>" }, { "any", "Object" } };
        static readonly Dictionary<string, string> Readers = new Dictionary<string, string> { { "string", "readString" }, { "int", "readInt" }, { "double", "readDouble" }, { "bool", "readBool" }, { "date", "readDateTime" }, { "map", "readMap" }, { "list", "readList" } };

        public bool IsClass { get { return Kind == "object" || Kind == "objects"; } }
        public bool IsList { get { return Kind == "objects" || Kind == "values"; } }
        public bool IsScalar { get { return Kind == "string" || Kind == "int" || Kind == "double" || Kind == "bool" || Kind == "date"; } }

        /// <summary>Without the question mark.</summary>
        public string Type(string suffix)
        {
            if (Kind == "object") return ClassName + suffix;
            if (Kind == "objects") return "List<" + ClassName + suffix + ">";
            if (Kind == "values") return "List<" + Types[ItemKind] + ">";
            return Types[Kind];
        }

        public string FieldType { get { return Type("") + (IsList ? "" : "?"); } }

        public string Read(string json)
        {
            if (Kind == "object") return "readObject(" + json + ", " + ClassName + "Model.fromJson)";
            if (Kind == "objects") return "readObjects(" + json + ", " + ClassName + "Model.fromJson)";
            if (Kind == "values") return "readValues(" + json + ", " + Readers[ItemKind] + ")";
            return Kind == "any" ? json : Readers[Kind] + "(" + json + ")";
        }

        public static Shape Of(IEnumerable<object> examples, string language)
        {
            var all = examples.Where(x => x != null).ToList();
            if (all.Count == 0) return new Shape { Kind = "string", Unknown = true };
            if (all.All(x => x is Dictionary<string, object>))
            {
                var s = new Shape { Kind = "object" };
                var maps = all.Cast<Dictionary<string, object>>().ToList();
                foreach (var key in maps.SelectMany(m => m.Keys).Distinct())
                {
                    var f = Of(maps.Where(m => m.ContainsKey(key)).Select(m => m[key]), language);
                    f.Key = key;
                    f.Name = FlutterAuthGen.Fields.DartName(key, s.Fields.Select(x => x.Name));
                    f.Label = Labels.For(key, new Field(), language);
                    s.Fields.Add(f);
                }
                if (s.Fields.Count == 0) s.Kind = "map";
                return s;
            }
            if (all.All(x => x is object[]))
            {
                var items = all.Cast<object[]>().SelectMany(x => x).ToList();
                var item = Of(items, language);
                if (item.Kind == "object") { item.Kind = "objects"; return item; }
                return item.IsScalar && !item.Unknown ? new Shape { Kind = "values", ItemKind = item.Kind } : new Shape { Kind = "list" };
            }
            var kinds = all.Select(FlutterAuthGen.Fields.KindOf).Distinct().ToList();
            if (kinds.Contains("map") || kinds.Contains("list")) return new Shape { Kind = "any" };
            if (kinds.All(k => k == "int" || k == "double")) return new Shape { Kind = kinds.Contains("double") ? "double" : "int" };
            if (kinds.Count > 1) return new Shape { Kind = "string" };
            return new Shape { Kind = kinds[0] == "string" && all.All(IsDate) ? "date" : kinds[0] };
        }

        static bool IsDate(object value)
        {
            DateTime d;
            return Regex.IsMatch((string)value, @"^\d{4}-\d\d-\d\d([T ]\d\d:\d\d(:\d\d(\.\d+)?)?(Z|[+-]\d\d:?\d\d)?)?$") && DateTime.TryParse((string)value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d);
        }
    }

    /// <summary>A value that the caller of the request gives.</summary>
    class Param { public Field Field; public string Key, Default; public bool InPath, InQuery; }

    public static partial class Features
    {
        static readonly string[] Needed = { "pubspec.yaml", "lib/app/app.dart", "lib/app/injection.dart", "lib/app/router.dart", "lib/core/constants/app_strings.dart", "lib/core/error/error_mapper.dart", "lib/core/error/failure.dart", "lib/core/error/result.dart", "lib/core/network/api_endpoints.dart", "lib/core/utils/json_reader.dart", "lib/core/utils/validators.dart" };
        // Names of Flutter, Dart, Dio and this project that a model must not take.
        static readonly string[] TakenNames = ("Action Align Badge Banner Bloc Border Builder Card Center Checkbox Chip Color Column Consumer Container Cubit CursorPage DataTable DateTime Dialog Dio Divider Drawer Duration Err Error Exception Failure Feedback Flow Form FormData Function Future Headers Hero Icon Image Iterable Key List Locale Map Material MenuItem Navigator Notification Notifier Object Ok Options Padding Page Placeholder Provider Radio Record Ref Response Result Route Row Router Set Size Slider Stack State Step Stepper Stream String Switch Tab Table Text Theme Title Tooltip Type Uri Widget").Split(' ');
        static readonly string[] DataKeys = { "data", "result", "results", "items", "payload", "response", "content", "records", "rows", "list", "docs" };
        static readonly string[] MetaKeys = ("success status message msg code statuscode error errors meta links pagination paging total count size page pages limit offset perpage pagesize currentpage lastpage totalpages totalcount totalitems nextcursor nextpagecursor nextpagetoken nexttoken continuationtoken endcursor cursor cursors pageinfo hasnextpage next previous prev hasmore hasnext timestamp path ok").Split(' ');

        /// <summary>The names are normalized: small letters and digits only.</summary>
        public static bool IsPageKey(string name) { return Regex.IsMatch(name, @"\A(page|pageno|pagenumber|pageindex|currentpage)\z"); }
        public static bool IsLimitKey(string name) { return Regex.IsMatch(name, @"\A(limit|perpage|pagesize|size|take|count)\z"); }

        /// <summary>A parameter that says where the next part of a list starts.</summary>
        public static bool IsCursorKey(string name) { return Regex.IsMatch(name, @"\A(cursor|nextcursor|pagecursor|aftercursor|pagetoken|nextpagetoken|nexttoken|continuationtoken|after)\z") || AfterItem(name); }
        /// <summary>The cursor is the key of the last item.</summary>
        public static bool AfterItem(string name) { return Regex.IsMatch(name, @"\A(startingafter|startafter|afterid|lastid)\z"); }
        static readonly string[] NextKeys = { "nextcursor", "nextpagecursor", "nextpagetoken", "nexttoken", "continuationtoken", "endcursor", "next", "after", "cursor" };

        /// <summary>Where a list answer has the next cursor, such as meta.next_cursor. Null when it has none.</summary>
        public static List<string> NextCursor(object answer) { return FindKey(answer, NextKeys, v => !(v is bool)); }

        static List<string> FindKey(object answer, string[] keys, Func<object, bool> fits)
        {
            var found = new List<KeyValuePair<int, List<string>>>(); var open = new Queue<KeyValuePair<List<string>, object>>(); open.Enqueue(new KeyValuePair<List<string>, object>(new List<string>(), answer));
            while (open.Count > 0)
            {
                var at = open.Dequeue(); var map = at.Value as Dictionary<string, object>; if (map == null) continue;
                foreach (var kv in map)
                {
                    var path = at.Key.Concat(new[] { kv.Key }).ToList(); var i = Array.IndexOf(keys, Analyzer.Norm(kv.Key));
                    if (i >= 0 && !(kv.Value is IDictionary) && !(kv.Value is object[]) && fits(kv.Value)) found.Add(new KeyValuePair<int, List<string>>(i, path));
                    open.Enqueue(new KeyValuePair<List<string>, object>(path, kv.Value));
                }
            }
            return found.OrderBy(x => x.Key).Select(x => x.Value).FirstOrDefault();
        }

        static string Pascal(string name) { return char.ToUpperInvariant(name[0]) + name.Substring(1); }
        static string Snake(string name) { return Regex.Replace(Regex.Replace(name, "([a-z0-9])([A-Z])", "$1_$2"), "[^A-Za-z0-9]+", "_").Trim('_').ToLowerInvariant(); }
        static string Human(string name) { var s = Snake(name).Replace('_', ' '); return s.Length == 0 ? s : Pascal(s); }
        static string Camel(string name) { return Fields.DartName(name, new string[0]); }

        static string Singular(string word)
        {
            var w = word.ToLowerInvariant();
            foreach (var x in new[] { "children|child", "people|person", "statuses|status", "movies|movie", "news|news", "series|series" })
                if (w.EndsWith(x.Split('|')[0])) return word.Substring(0, word.Length - x.Split('|')[0].Length + 1) + x.Split('|')[1].Substring(1);
            if (w.EndsWith("ies") && w.Length > 4) return word.Substring(0, word.Length - 3) + "y";
            if (Regex.IsMatch(w, "(ss|x|ch|sh)es$")) return word.Substring(0, word.Length - 2);
            return Regex.IsMatch(w, "[^sui]s$") || w.EndsWith("us") && w == "menus" ? word.Substring(0, word.Length - 1) : word;
        }

        /// <summary>The features of a project. Throws when it is not a project of this tool.</summary>
        public static List<string> List(string root)
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root)) throw new InputException(Lang.T("اختر مجلد المشروع."));
            var missing = Needed.Where(f => !File.Exists(Path.Combine(root, f))).ToList();
            if (missing.Contains("pubspec.yaml")) throw new InputException(Lang.T("هذا ليس مجلد مشروع Flutter: لا يوجد pubspec.yaml."));
            if (missing.Count > 0) throw new InputException(Lang.T("هذا القسم يعمل مع المشاريع التي أنشأتها هذه الأداة، أو التي لها البنية نفسها. الناقص: ") + string.Join(Lang.T("، "), missing.Take(3)));
            var dir = Path.Combine(root, "lib", "features");
            return Directory.Exists(dir) ? Directory.GetDirectories(dir).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToList() : new List<string>();
        }

        /// <summary>One thing that the added code uses, and whether the project has it.</summary>
        public class Need { public string File, What; public bool Found; }

        /// <summary>Looks for everything that the added code uses. A project that was made in another way can be used only when all of it is there.</summary>
        public static List<Need> Check(string root)
        {
            var result = new List<Need>();
            Action<string, string, string> need = (file, what, pattern) =>
            {
                var full = Path.Combine(root, file.Replace('/', Path.DirectorySeparatorChar));
                result.Add(new Need { File = file, What = what, Found = File.Exists(full) && Regex.IsMatch(File.ReadAllText(full), pattern, RegexOptions.Multiline) });
            };
            foreach (var p in new[] { "dio", "get_it", "go_router" }) need("pubspec.yaml", p, "^  " + p + ":");
            need("pubspec.yaml", "flutter_bloc / flutter_riverpod", "^  (flutter_bloc|flutter_riverpod):");
            need("lib/app/injection.dart", "getIt", @"\bgetIt\s*="); need("lib/app/injection.dart", "configureDependencies()", @"\bvoid\s+configureDependencies\s*\([^)]*\)\s*\{"); need("lib/app/injection.dart", "Dio", @"registerLazySingleton<Dio>|registerSingleton<Dio>");
            need("lib/app/router.dart", "class Routes", @"\bclass\s+Routes\b"); need("lib/app/router.dart", "GoRouter(routes: [])", @"\bGoRouter\s*\([\s\S]*?\broutes:\s*(?:<\w+>)?\s*\[");
            need("lib/core/constants/app_strings.dart", "class AppStrings", @"\bclass\s+AppStrings\b"); foreach (var s in new[] { "networkError", "unknownError" }) need("lib/core/constants/app_strings.dart", "AppStrings." + s, @"\bconst\s+(String\s+)?" + s + @"\b");
            foreach (var s in new[] { "ApiException", "ensureSuccess", "mapDioException", "serverMessage" }) need("lib/core/error/error_mapper.dart", s, @"\b" + s + @"\b");
            foreach (var s in new[] { "Failure", "NetworkFailure", "UnauthorizedFailure", "ServerFailure" }) need("lib/core/error/failure.dart", "class " + s, @"\bclass\s+" + s + @"\b");
            foreach (var s in new[] { "Result", "Ok", "Err" }) need("lib/core/error/result.dart", "class " + s + "<T>", @"\bclass\s+" + s + @"<\w+>");
            need("lib/core/network/api_endpoints.dart", "class ApiEndpoints", @"\bclass\s+ApiEndpoints\b");
            foreach (var s in new[] { "readPath", "readString", "readInt", "readDouble", "readBool", "readMap", "readList" }) need("lib/core/utils/json_reader.dart", s + "()", @"\b" + s + @"\s*\(");
            foreach (var s in new[] { "required", "email", "integer", "decimal" }) need("lib/core/utils/validators.dart", "Validators." + s, @"\bstatic\s+String\?\s+" + s + @"\s*\(");
            return result;
        }

        static List<string> Locate(object json)
        {
            var path = new List<string>();
            while (path.Count < 4)
            {
                var d = Analyzer.Get(json, path) as Dictionary<string, object>;
                if (d == null || d.Keys.Any(k => Regex.IsMatch(Analyzer.Norm(k), "^(id|uuid)$"))) break;
                var inner = d.Where(kv => kv.Value is IDictionary || kv.Value is object[]).Select(kv => kv.Key).ToList();
                var next = DataKeys.Select(k => inner.FirstOrDefault(x => Analyzer.Norm(x) == k)).FirstOrDefault(x => x != null);
                if (next == null)
                {
                    var own = d.Keys.Where(k => !IsMeta(k)).ToList();
                    if (own.Count == 1 && inner.Contains(own[0])) next = own[0];
                }
                if (next == null) break;
                path.Add(next);
            }
            return path;
        }

        static bool IsMeta(string key) { var n = Analyzer.Norm(key); return MetaKeys.Contains(n) || DataKeys.Contains(n); }

        static object ReadBody(object json, List<Param> all, string language)
        {
            var result = new Dictionary<string, object>();
            foreach (var kv in (Dictionary<string, object>)json)
            {
                var text = kv.Value as string;
                var map = kv.Value as Dictionary<string, object>;
                if (map != null && map.Count > 0) { result[kv.Key] = ReadBody(map, all, language); continue; }
                if (text == "@file") { var file = NewField(kv.Key, null, all, language); file.Kind = "file"; file.Nullable = false; all.Add(new Param { Field = file, Key = kv.Key }); result[kv.Key] = new FieldRef { Field = file }; continue; }
                if (text != null && text.StartsWith("=")) { result[kv.Key] = text.Substring(1); continue; }
                var f = NewField(kv.Key, kv.Value, all, language);
                if (map != null) { f.Kind = "list"; f.ListType = "Map<String, dynamic>"; }
                var list = kv.Value as object[];
                if (list != null)
                {
                    var s = Shape.Of(new object[] { list }, language);
                    f.ListType = s.Kind == "objects" ? "List<Map<String, dynamic>>" : s.Kind == "values" ? (s.ItemKind == "date" ? "List<String>" : s.Type("")) : "List<dynamic>";
                }
                all.Add(new Param { Field = f, Key = kv.Key });
                result[kv.Key] = new FieldRef { Field = f };
            }
            return result;
        }

        static Field NewField(string key, object sample, List<Param> all, string language)
        {
            // The fields of the form get the same treatment as those of the sign-in page.
            var one = new List<Field>();
            Fields.Read(new Dictionary<string, object> { { key, sample is IDictionary ? null : sample is object[] ? null : sample } }, one, language);
            var f = one[0];
            f.Name = Fields.DartName(key, all.Select(p => p.Field.Name));
            if (sample is object[]) f.Kind = "list";
            if (sample is object[] || sample is IDictionary) { f.Nullable = false; f.Sample = sample; }
            f.Confirm = false;
            return f;
        }

        static string Resource(string name) { return Generator.TemplateText("feature/" + name + ".ftmpl"); }

        static string Lines(int indent, IEnumerable<string> lines) { return Generator.Lines(indent, lines); }

        /// <summary>Adds to the injection file of the feature, and makes it when there is none.</summary>
        static void Inject(FeaturePlan plan, string dir, string feature, string own, Func<string, string> render, List<string> registrations, IEnumerable<string> uris)
        {
            var register = "register" + Pascal(Camel(feature)); var injection = dir + feature + "_injection.dart";
            if (!plan.Exists(injection))
            {
                plan.Create(injection, render("injection"));
                plan.Edit("lib/app/injection.dart", t => DartCode.Import(DartCode.Append(t, @"\bvoid\s+configureDependencies\s*\([^)]*\)\s*\{", "  " + register + "(getIt);", "injection.dart"), own + feature + "_injection.dart"));
            }
            plan.Edit(injection, t => uris.Where(u => u != null).Aggregate(DartCode.Append(t, @"\bvoid\s+" + register + @"\s*\([^)]*\)\s*\{", (registrations.Count == 1 ? "  getIt" + registrations[0].Substring(1) : "  getIt\n" + Lines(4, registrations)) + ";", injection), DartCode.Import));
        }

        static string Equality(string name, List<Param> all)
        {
            var one = all.Count == 1; Func<Param, string> field = p => p.Field.Name;
            return "\n\n  // Two pages with the same values share one state.\n  @override\n  bool operator ==(Object other) =>\n      other is " + name + string.Concat(all.Select(p => " &&\n      other." + field(p) + " == " + field(p))) + ";\n\n  @override\n  int get hashCode => " + (one ? field(all[0]) + ".hashCode" : "Object.hashAll([" + string.Join(", ", all.Select(field)) + "])") + ";";
        }

        static object Shorten(object v)
        {
            var l = v as object[]; var d = v as Dictionary<string, object>;
            if (l != null) return l.Take(2).Select(Shorten).ToArray();
            return d != null ? d.ToDictionary(kv => kv.Key, kv => Shorten(kv.Value)) : v;
        }

        public static FeaturePlan Plan(FeatureConfig c)
        {
            return Plan(new[] { c });
        }

        /// <summary>Several requests as one addition. A new feature may come more than once: the first request creates it.</summary>
        public static FeaturePlan Plan(IEnumerable<FeatureConfig> requests)
        {
            var all = requests.ToList(); if (all.Count == 0) throw new InputException(Lang.T("اختر طلبًا واحدًا على الأقل."));
            var root = Os.Trim((all[0].ProjectDir ?? "").Trim()); List(root);
            var lost = Check(root).Where(n => !n.Found).ToList();
            if (lost.Count > 0) throw new InputException(Lang.T("بنية المشروع مختلفة، ولن أكتب فيه كودًا لا يعمل. الناقص:\n") + string.Join("\n", lost.Take(8).Select(n => "\u200E" + n.File + ": " + n.What + "\u200E")));
            var plan = new FeaturePlan { Root = root }; var parts = new List<string>(); var fresh = new HashSet<string>();
            foreach (var c in all)
            {
                try { parts.Add(Add(plan, c, fresh)); }
                catch (InputException e) { if (all.Count == 1) throw; throw new InputException("\u200E" + c.Method + " " + c.Path + "\u200E: " + e.Message); }
                plan.Notes.Clear();
            }
            foreach (var x in plan.Later) x();
            var files = Lang.T("الملفات: ") + plan.Created.Count + Lang.T(" جديدة، و") + plan.Changed.Count + Lang.T(" تُعدَّل");
            plan.Summary = all.Count == 1 ? parts[0].Replace("{{files}}", files) : Lang.T("الطلبات: ") + all.Count + "\n" + files + "\n\n" + string.Join("\n\n", parts.Select(p => p.Replace("{{files}}\n", "").Replace("\n{{files}}", "")));
            return plan;
        }

        static string Add(FeaturePlan plan, FeatureConfig c, HashSet<string> freshFeatures)
        {
            var root = plan.Root; var features = plan.Features();
            Func<string, string> read = plan.Read; Action<string, Func<string, string>> edit = plan.Edit; Action<string, string> create = plan.Create;

            // ---- What the user wants ----
            var pkgMatch = Regex.Match(read("pubspec.yaml"), @"^name:\s*['""]?(\w+)", RegexOptions.Multiline);
            if (!pkgMatch.Success) throw new InputException(Lang.T("لم أجد اسم المشروع في pubspec.yaml."));
            var pkg = pkgMatch.Groups[1].Value;
            var language = read("lib/app/app.dart").Contains("TextDirection.rtl") ? "ar" : "en";
            var feature = Snake((c.Feature ?? "").Trim());
            if (!Regex.IsMatch(feature, @"\A[a-z][a-z0-9_]*\z")) throw new InputException(c.NewFeature ? Lang.T("اكتب اسم الميزة بأحرف إنجليزية، مثل products.") : Lang.T("اختر الميزة."));
            if (c.NewFeature && features.Contains(feature) && !freshFeatures.Contains(feature)) throw new InputException(Lang.T("الميزة ") + feature + Lang.T(" موجودة. اختر \"ميزة موجودة\" لتضيف إليها."));
            if (!c.NewFeature && !features.Contains(feature)) throw new InputException(Lang.T("الميزة ") + feature + Lang.T(" غير موجودة في المشروع."));
            if (c.NewFeature) freshFeatures.Add(feature);
            var method = (c.Method ?? "").Trim().ToUpperInvariant();
            if (!new[] { "GET", "POST", "PUT", "PATCH", "DELETE" }.Contains(method)) throw new InputException(Lang.T("نوع الطلب يجب أن يكون GET أو POST أو PUT أو PATCH أو DELETE."));
            var isGet = method == "GET"; var hasBody = method == "POST" || method == "PUT" || method == "PATCH";

            // ---- Path ----
            var url = (c.Path ?? "").Trim();
            var baseUrl = Regex.Match(read("lib/core/network/api_endpoints.dart"), @"defaultValue:\s*'([^']+)'").Groups[1].Value;
            if (baseUrl.Length > 0 && url.StartsWith(baseUrl, StringComparison.OrdinalIgnoreCase)) url = url.Substring(baseUrl.Length);
            var queryText = url.Contains("?") ? url.Substring(url.IndexOf('?') + 1) : "";
            if (url.Contains("?")) url = url.Substring(0, url.IndexOf('?'));
            if (!Regex.IsMatch(url, "^https?://")) url = url.TrimStart('/');
            if (url.Length == 0) throw new InputException(Lang.T("اكتب مسار الـ API، مثل products أو \u200Eproducts/{id}\u200E."));
            if (Regex.IsMatch(url, @"\s")) throw new InputException(Lang.T("مسار الـ API فيه مسافة."));
            var all = new List<Param>();
            var endpoint = new StringBuilder("'"); var testPath = new StringBuilder();
            var position = 0;
            Action<string> literal = t => { endpoint.Append(Dart.Str(t).Trim('\'')); testPath.Append(t); };
            foreach (Match m in Regex.Matches(url, @"\{([^{}/]+)\}|(?<=/):([A-Za-z_]\w*)"))
            {
                var key = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                var f = NewField(key, "1", all, language);
                f.Password = f.Email = f.Phone = false;
                all.Add(new Param { Field = f, Key = key, InPath = true });
                literal(url.Substring(position, m.Index - position));
                endpoint.Append("${Uri.encodeComponent(" + f.Name + ")}");
                testPath.Append("1");
                position = m.Index + m.Length;
            }
            literal(url.Substring(position));
            endpoint.Append("'");
            foreach (var part in queryText.Split('&').Where(p => p.Length > 0))
            {
                var kv = part.Split(new[] { '=' }, 2);
                var key = Uri.UnescapeDataString(kv[0]); var text = kv.Length > 1 ? Uri.UnescapeDataString(kv[1].Replace('+', ' ')) : "";
                if (Regex.IsMatch(text, @"^\{.*\}$")) text = "";
                // The cursor of an example is not where the list starts.
                if (isGet && Analyzer.Norm(key) != "after" && IsCursorKey(Analyzer.Norm(key))) text = "";
                int n; object value = text.Length == 0 ? null : text == "true" || text == "false" ? text == "true" : int.TryParse(text, out n) && n.ToString() == text ? (object)n : text;
                all.Add(new Param { Field = NewField(key, value, all, language), Key = key, InQuery = true, Default = value == null ? null : Dart.Literal(value, null) });
            }

            // ---- Request and response ----
            object body = null;
            if (hasBody && !string.IsNullOrWhiteSpace(c.Request))
            {
                var json = Analyzer.Parse(c.Request, Lang.T("مثال الطلب")) as Dictionary<string, object>;
                if (json == null) throw new InputException(Lang.T("مثال الطلب: يجب أن يكون JSON كائنًا يبدأ بـ { ."));
                if (json.Count > 0) body = ReadBody(json, all, language);
                // A switch is always on or off, so it is always sent.
                if (c.Optional != null) foreach (var p in all.Where(p => !p.InPath && !p.InQuery && p.Field.Kind != "bool" && c.Optional.Contains(p.Key))) p.Field.Nullable = p.Field.Omit = true;
            }
            var upload = all.Any(p => p.Field.Kind == "file"); var download = c.Download; var progress = upload || download;
            var live = (c.Live ?? "").Trim(); var isLive = live.Length > 0;
            if (isLive && (live != "sse" && live != "websocket" || !isGet || download)) throw new InputException(Lang.T("الاتصال المفتوح يكون sse أو websocket مع GET."));
            if (upload && c.BodyType != "multipart") throw new InputException(Lang.T("إرسال ملف يحتاج النوع multipart."));
            if (download && !isGet) throw new InputException(Lang.T("تنزيل ملف يحتاج طلب GET."));
            object response = download || string.IsNullOrWhiteSpace(c.Response) ? null : Analyzer.Parse(c.Response, Lang.T("مثال الرد"));
            if (response != null && !(response is IDictionary || response is object[])) throw new InputException(Lang.T("مثال الرد: يجب أن يبدأ بـ { أو [ ."));
            if (isGet && response == null && !download && !isLive) throw new InputException(Lang.T("الصق مثالًا من رد الـ API، ومنه يُبنى المودل."));
            var dataPath = new List<string>(); Shape data = null;
            if (response != null)
            {
                var wanted = (c.DataPath ?? "").Trim();
                dataPath = wanted.Length == 0 && isLive ? new List<string>() : wanted.Length == 0 ? Locate(response) : wanted.Split('.').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
                var value = Analyzer.Get(response, dataPath);
                if (value == null && wanted.Length > 0) throw new InputException(Lang.T("مكان البيانات \"") + wanted + Lang.T("\" غير موجود في مثال الرد."));
                var map = value as Dictionary<string, object>;
                var nothing = wanted.Length == 0 && map != null && map.Keys.All(IsMeta);
                if (!nothing) data = Shape.Of(new[] { value }, language);
                if (data != null && data.Kind == "list")
                    throw new InputException(((object[])value).Length == 0 ? Lang.T("القائمة في مثال الرد فارغة. ضع فيها عنصرًا واحدًا على الأقل لأعرف حقوله.") : Lang.T("عناصر القائمة في مثال الرد مختلفة الأنواع، فلا يمكن بناء مودل منها."));
                if (data != null && data.Kind == "map") data = null;
                if (isLive && data != null && data.Kind != "object") data = null;
                if (data == null && isGet && !isLive) throw new InputException(Lang.T("لم أجد بيانات في مثال الرد. حدّد مكانها يدويًا في \"الأسماء ومكان البيانات\"، مثل data.items."));
            }

            // ---- Names ----
            var segments = Regex.Replace(url, "^https?://[^/]+", "").Split('/').Where(s => s.Length > 0 && !s.Contains("{") && !s.StartsWith(":") && !Regex.IsMatch(s, @"^(v?\d+|api|me|my)$", RegexOptions.IgnoreCase) && Regex.IsMatch(s, "[A-Za-z]")).ToList();
            var noun = Camel(segments.Count > 0 ? segments.Last() : feature);
            var one = Singular(noun);
            var list = data != null && data.IsList;
            var action = (c.ActionName ?? "").Trim();
            if (action.Length > 0 && !Regex.IsMatch(action, @"\A[A-Za-z][A-Za-z0-9_]*\z")) throw new InputException(Lang.T("اسم الدالة: أحرف إنجليزية وأرقام فقط، مثل getProducts."));
            action = Camel(action.Length > 0 ? action : (isLive ? "watch" : download ? "download" : isGet ? "get" : method == "POST" ? "create" : method == "DELETE" ? "delete" : "update") + Pascal(list && isGet || isLive ? noun : one));
            var classes = new HashSet<string>(plan.Dart("lib").SelectMany(f => Regex.Matches(read(f), @"^[a-z ]*\b(?:class|enum|mixin|typedef)\s+(\w+)", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value)));
            Func<string, bool> taken = x => TakenNames.Contains(Pascal(x)) || classes.Overlaps(new[] { Pascal(x), Pascal(x) + StateStyle.Holder(plan.Style), Pascal(x) + "Event", Pascal(x) + "Page", Pascal(x) + "Params" });
            if ((c.ActionName ?? "").Trim().Length == 0 && taken(action))
            {
                // PUT and PATCH of one path, or the same word in two paths.
                var verb = Regex.Match(action, "^[a-z]+").Value; var whole = string.Concat(segments.Select((s, i) => Pascal(Camel(i < segments.Count - 1 ? Singular(s) : list && isGet ? s : Singular(s)))));
                action = new[] { method == "PATCH" ? "patch" + Pascal(one) : null, verb + whole, verb + Pascal(Camel(feature)) + Pascal(one), method.ToLowerInvariant() + whole }.FirstOrDefault(x => x != null && !taken(x)) ?? action;
            }
            var Action = Pascal(action); var action_ = Snake(action);
            var dirOf = "lib/features/" + feature + "/";
            if (taken(action))
                throw new InputException(Lang.T("الاسم ") + action + Lang.T(" مستخدم في المشروع. اكتب اسمًا آخر للدالة في \"الأسماء ومكان البيانات\"."));
            if (data != null && data.IsClass)
            {
                var custom = (c.ModelName ?? "").Trim();
                if (custom.Length > 0 && !Regex.IsMatch(custom, @"\A[A-Za-z][A-Za-z0-9_]*\z")) throw new InputException(Lang.T("اسم المودل: أحرف إنجليزية وأرقام فقط، مثل Product."));
                var name = Pascal(Camel(custom.Length > 0 ? custom : one));
                if (name.EndsWith("Model") && name.Length > 5) name = name.Substring(0, name.Length - 5);
                if (TakenNames.Contains(name)) name += "Item";
                NameClasses(data, name, new HashSet<string>());
                if (Exists(plan, dirOf, data) && !Same(plan, dirOf, data))
                {
                    if (custom.Length > 0) throw new InputException(Lang.T("المودل ") + name + Lang.T(" موجود في الميزة بحقول مختلفة. اكتب اسمًا آخر له."));
                    // One second model for the item, whichever request comes first. Not one for each request.
                    NameClasses(data, name + "Details", new HashSet<string>());
                    if (list && !Exists(plan, dirOf, data) || Exists(plan, dirOf, data) && !Same(plan, dirOf, data)) NameClasses(data, Action + "Result", new HashSet<string>());
                    plan.Notes.Add(Lang.T("المودل ") + name + Lang.T(" موجود بحقول مختلفة، فسمّيت الجديد ") + data.ClassName + ".");
                }
                if (Same(plan, dirOf, data)) plan.Notes.Add(Lang.T("المودل ") + data.ClassName + Lang.T(" موجود بالحقول نفسها، فسأستخدمه."));
                else WriteClasses(data, dirOf, pkg, create, plan.Models);
                var unknown = new List<string>(); Unknown(data, unknown);
                if (unknown.Count > 0) plan.Notes.Add(Lang.T("القيمة null في المثال، فاعتبرتها نصًا: ") + string.Join(Lang.T("، "), unknown) + ".");
            }

            // ---- Shared code ----
            var vars = new Dictionary<string, string>(); var flags = new HashSet<string>();
            vars["pkg"] = pkg;
            vars["material"] = Regex.IsMatch(read("lib/app/app.dart"), "package:material_ui/material_ui.dart") ? "package:material_ui/material_ui.dart" : "package:flutter/material.dart";
            Func<string, string> render = name => Generator.Template(Resource(name), name, vars, flags);
            if (plan.Offline) flags.Add("offlineApp");
            // A cursor needs its next value from the answer, or the key of the last item.
            var cursor = isGet && list ? all.FirstOrDefault(p => p.InQuery && p.Default == null && IsCursorKey(Analyzer.Norm(p.Key))) : null; var nextPath = cursor == null ? null : NextCursor(response); var lastId = cursor != null && nextPath == null && AfterItem(Analyzer.Norm(cursor.Key)) ? IdOf(data) : null;
            if (cursor != null && nextPath == null && lastId == null) { plan.Notes.Add(Lang.T("لا يحتوي مثال الرد على الـ cursor التالي، فتبقى القائمة بلا تحميل المزيد: ") + cursor.Key); cursor = null; }
            var withPage = c.Page && method != "DELETE"; var query = new ListQuery(all, cursor); var paged = withPage && isGet && list && query.Any;
            if (progress)
            {
                flags.Add("progress"); if (!plan.Exists("lib/core/files/progress.dart")) create("lib/core/files/progress.dart", render("progress"));
                foreach (var f in upload ? new[] { "app_file", "pick_file", "multipart_file" } : new[] { "downloads" }) if (!plan.Exists("lib/core/files/" + f + ".dart")) create("lib/core/files/" + f + ".dart", render(f));
                plan.Package(upload ? "file_selector" : "path_provider", upload ? "^1.1.0" : "^2.1.7");
                if (download) { flags.Add("download"); plan.Notes.Add(Lang.T("التنزيل يحفظ في مجلد التطبيق، ولا يعمل في المتصفح.")); }
            }
            if (cursor != null && !plan.Exists("lib/core/utils/cursor_page.dart")) create("lib/core/utils/cursor_page.dart", render("cursor_page"));
            foreach (var f in new[] { "lib/core/error/guard.dart", "lib/core/presentation/request_state.dart", "lib/core/presentation/failure_view.dart" }.Concat(paged ? new[] { "lib/core/presentation/paged_state.dart", "lib/core/presentation/paged_tail.dart" } : new string[0]))
                if (!plan.Exists(f) && (withPage || !f.EndsWith("failure_view.dart"))) create(f, render(Path.GetFileNameWithoutExtension(f)));
            edit("lib/core/utils/json_reader.dart", t =>
            {
                foreach (Match m in Regex.Matches(Resource("readers"), @"^\S.*?\b(read\w+)[<(][\s\S]*?;\n", RegexOptions.Multiline))
                    if (!Regex.IsMatch(t, @"\b" + m.Groups[1].Value + "[<(]")) t = t.TrimEnd() + "\n\n" + m.Value;
                return t;
            });

            // ---- Request code ----
            var paramFile = "lib/features/" + feature + "/domain/entities/" + action_ + "_params.dart";
            var hasParams = all.Count > 0;
            if (hasParams)
                create(paramFile, (upload ? "import 'package:" + pkg + "/core/files/app_file.dart';\n\n" : "") + (plan.Style == "riverpod" && all.All(p => p.InPath || p.InQuery) ? "import 'package:flutter/foundation.dart';\n\n@immutable\n" : "") + "class " + Action + "Params {\n  const " + Action + "Params({\n" + Lines(4, all.Select(p => (p.Default != null ? "" : p.Field.Nullable ? "" : "required ") + "this." + p.Field.Name + (p.Default != null ? " = " + p.Default : "") + ",")) + "\n  });\n\n" + Lines(2, all.Select(p => "final " + p.Field.DartType + " " + p.Field.Name + ";")) + (plan.Style == "riverpod" && all.All(p => p.InPath || p.InQuery) ? Equality(Action + "Params", all) : "") + "\n}");
            var type = download ? "String" : data == null ? "void" : data.Type("");
            var remoteType = download ? "String" : data == null ? "void" : data.Type("Model"); if (cursor != null) { type = "CursorPage" + type.Substring(4); remoteType = "CursorPage" + remoteType.Substring(4); }
            var signature = hasParams ? Action + "Params params" : "";
            var pass = hasParams ? "params" : ""; var simpleSignature = signature; var simplePass = pass;
            if (progress)
            {
                signature += (hasParams ? ", " : "") + (download ? "{required String folder, OnProgress? onProgress}" : "{OnProgress? onProgress}");
                pass += (hasParams ? ", " : "") + (download ? "folder: folder, " : "") + "onProgress: onProgress";
            }

            var constant = action;
            var endpoints = read("lib/core/network/api_endpoints.dart"); var routerText = read("lib/app/router.dart");
            Func<string, string, bool> has = (code, name) => Regex.IsMatch(code, @"\b(static|String)\s[^=;(]*\b" + name + @"\b");
            if (has(endpoints, constant) || has(routerText, constant)) constant = Camel(feature) + Action;
            if (has(endpoints, constant) || has(routerText, constant)) throw new InputException(Lang.T("الاسم ") + constant + Lang.T(" مستخدم في ApiEndpoints أو Routes. اكتب اسمًا آخر للدالة."));
            var pathParams = all.Where(p => p.InPath).ToList();
            edit("lib/core/network/api_endpoints.dart", t => DartCode.InClass(t, "ApiEndpoints", pathParams.Count == 0 ? "  static const " + constant + " = " + endpoint + ";"
                : "  static String " + constant + "(" + string.Join(", ", pathParams.Select(p => "String " + p.Field.Name)) + ") =>\n      " + endpoint + ";", "api_endpoints.dart"));

            if (isLive)
            {
                AddLive(plan, c, new PageWork { Plan = plan, Config = c, Url = url, Language = language, Feature = feature, Action = action, Action_ = action_, Pass = pass, Dir = dirOf, Own = "package:" + pkg + "/features/" + feature + "/", IsGet = true, Live = live, Vars = vars, Flags = flags, Self = new Link { Constant = constant, Action = action, Page = withPage, All = all, Data = data, Type = data == null ? "Object" : data.ClassName } }, signature, render);
                return Summary(plan, live == "sse" ? "SSE" : "WebSocket", url, action, all, data, dataPath, withPage, "Live");
            }
            var call = new List<string> { "ApiEndpoints." + constant + (pathParams.Count == 0 ? "" : "(" + string.Join(", ", pathParams.Select(p => "params." + p.Field.Name)) + ")") + "," };
            var queries = all.Where(p => p.InQuery).ToList();
            if (queries.Count > 0) call.Add("queryParameters: {" + string.Join(", ", queries.Select(p => Dart.Str(p.Key) + ": " + (p.Field.Nullable ? "?" : "") + "params." + p.Field.Name)) + "},");
            if (body != null)
            {
                var code = Dart.Literal(body, v => { var r = v as FieldRef; return r == null ? null : r.Field.Kind == "file" ? "multipartFile(params." + r.Field.Name + ")" : (r.Field.Omit ? "?" : "") + "params." + r.Field.Name; });
                call.Add("data: " + (c.BodyType == "multipart" ? "FormData.fromMap(" + code + ")" : code) + ",");
                if (upload) call.Add("onSendProgress: onProgress,");
            }
            // A file cannot wait on the device.
            var waits = plan.Offline && !isGet && !upload; var form = body != null && c.BodyType == "urlencoded";
            if (waits || form) call.Add("options: Options(" + string.Join(", ", new[] { form ? "contentType: Headers.formUrlEncodedContentType" : null, waits ? "extra: {Outbox.extra: true}" : null }.Where(x => x != null)) + "),");
            var at = dataPath.Count == 0 ? "response.data" : "readPath(response.data, const " + Dart.Path(dataPath) + ")";
            var remote = new StringBuilder("  Future<" + remoteType + "> " + action + "(" + signature + ") async {\n    final response = await {{dio}}." + method.ToLowerInvariant() + "<dynamic>(\n" + Lines(6, call) + "\n    );\n    ensureSuccess(response.data);\n");
            if (data != null)
            {
                remote.Append("    final data = " + (data.IsList ? "readList(" + at + ")" : data.Kind == "object" ? "readMap(" + at + ")" : data.Read(at)) + ";\n");
                if (cursor != null)
                {
                    var more = FindKey(response, new[] { "hasmore", "hasnextpage", "hasnext" }, v => v is bool); var from = lastId != null ? "items.isEmpty ? null : items.last." + lastId.Name : "readPath(response.data, const " + Dart.Path(nextPath) + ")";
                    remote.Append("    if (data == null) throw ApiException(serverMessage(response.data));\n    final items = " + data.Read("data") + ";\n    return CursorPage(\n      items: items,\n      next: nextCursor(\n        " + from + ",\n        " + Dart.Str(cursor.Key) + ",\n" + (more == null ? "" : "        more: readPath(response.data, const " + Dart.Path(more) + "),\n") + "      ),\n    );\n");
                }
                else remote.Append("    if (data == null) throw ApiException(serverMessage(response.data));\n    return " + (data.IsList ? data.Read("data") : data.Kind == "object" ? data.ClassName + "Model.fromJson(data)" : "data") + ";\n");
            }
            if (download)
            {
                call.Insert(1, "(headers) => downloadPath(folder, headers, " + Dart.Str(Snake(action.Substring(action.StartsWith("download") && action.Length > 8 ? 8 : 0))) + "),"); call.Add("onReceiveProgress: onProgress,");
                remote.Clear().Append("  Future<String> " + action + "(" + signature + ") async {\n    var path = '';\n    await {{dio}}.download(\n" + Lines(6, call).Replace("=> downloadPath(", "=> path = downloadPath(") + "\n    );\n    return path;\n");
            }
            remote.Append("  }");
            var contract = "  Future<Result<" + type + ">> " + action + "(" + signature + ");";
            var fetch = "{{remote}}." + action + "(" + pass + ")"; var mapped = plan.Models != "plain" && data != null && data.IsClass;
            var implementation = "  @override\n  Future<Result<" + type + ">> " + action + "(" + signature + ") =>\n      guard(" + (!mapped ? "() => " + fetch : cursor != null ? "() async => (await " + fetch + ").map((item) => item.toEntity())" : data.IsList ? "() async => [\n        for (final item in await " + fetch + ") item.toEntity(),\n      ]" : "() async => (await " + fetch + ").toEntity()") + ");";

            // ---- Layers ----
            var own = "package:" + pkg + "/features/" + feature + "/";
            var imports = new List<string>(); // of the contract: the entity and the params
            if (data != null && data.IsClass) imports.Add(own + "domain/entities/" + Snake(data.ClassName) + ".dart");
            if (hasParams) imports.Add(own + "domain/entities/" + action_ + "_params.dart");
            if (progress) imports.Add("package:" + pkg + "/core/files/progress.dart"); var cursorImport = "package:" + pkg + "/core/utils/cursor_page.dart"; if (cursor != null) imports.Add(cursorImport);
            var modelImport = data != null && data.IsClass ? own + "data/models/" + Snake(data.ClassName) + "_model.dart" : null;
            var layers = FindLayers(plan, dirOf, read);
            vars["Feature"] = Pascal(Camel(feature)); vars["feature"] = feature;
            var fresh = layers == null;
            if (fresh)
            {
                layers = new Layers { Name = vars["Feature"], Simple = true };
                layers.Contract = dirOf + "domain/repositories/" + feature + "_repository.dart"; layers.ContractClass = layers.Name + "Repository";
                layers.Impl = dirOf + "data/repositories/" + feature + "_repository_impl.dart"; layers.ImplClass = layers.Name + "RepositoryImpl"; layers.RemoteField = "_remote";
                layers.Remote = dirOf + "data/datasources/" + feature + "_remote_data_source.dart"; layers.RemoteClass = layers.Name + "RemoteDataSource"; layers.DioField = "_dio";
                create(layers.Contract, render("repository")); create(layers.Impl, render("repository_impl")); create(layers.Remote, render("remote_data_source"));
            }
            Func<string, IEnumerable<string>, string> import = (t, uris) => uris.Where(u => u != null).Aggregate(t, DartCode.Import);
            var core = "package:" + pkg + "/core/";
            edit(layers.Contract, t => import(DartCode.InClass(t, layers.ContractClass, contract, layers.Contract), new[] { core + "error/result.dart" }.Concat(imports)));
            edit(layers.Impl, t => import(DartCode.InClass(t, layers.ImplClass, "\n" + implementation.Replace("{{remote}}", layers.RemoteField), layers.Impl), new[] { core + "error/guard.dart", core + "error/result.dart" }.Concat(imports)));
            edit(layers.Remote, t => import(DartCode.InClass(t, layers.RemoteClass, "\n" + remote.ToString().Replace("{{dio}}", layers.DioField), layers.Remote),
                new[] { "package:dio/dio.dart", download ? null : core + "error/error_mapper.dart", progress ? core + "files/progress.dart" : null, waits ? core + "offline/outbox.dart" : null, upload ? core + "files/multipart_file.dart" : null, download ? core + "files/downloads.dart" : null, core + "network/api_endpoints.dart", cursor != null ? cursorImport : null, dataPath.Count > 0 || data != null ? core + "utils/json_reader.dart" : null, modelImport, hasParams ? own + "domain/entities/" + action_ + "_params.dart" : null }));

            vars["action"] = action; vars["Action"] = Action; vars["action_"] = action_; vars["Type"] = type; vars["Repository"] = layers.ContractClass;
            vars["signature"] = signature; vars["pass"] = pass;
            vars["repositoryImport"] = own + layers.Contract.Substring(dirOf.Length);
            if (progress) imports.RemoveAt(imports.Count - 1);
            vars["cubitPass"] = download ? simplePass + (hasParams ? ", " : "") + "folder: folder, onProgress: _onProgress" : upload ? simplePass + ", onProgress: _onProgress" : pass;
            vars["imports"] = string.Join("\n", imports.Select(i => "import '" + i + "';"));
            if (data == null && !download) flags.Add("void");
            Func<string, string> renderCubit = name => { vars["signature"] = simpleSignature; vars["pass"] = simplePass; return render(name); };
            if (paged) PagedVars(data, all, query, vars, flags);
            create(dirOf + "domain/usecases/" + action_ + ".dart", render("usecase"));
            // The list keeps the items, not the parts.
            if (paged && cursor != null) vars["imports"] = string.Join("\n", imports.Where(i => i != cursorImport).Select(i => "import '" + i + "';"));
            var style = plan.Style; var kind = "_" + StateStyle.File(style); Func<string, string> styled = path => StateStyle.Path(path, style);
            if (hasParams) flags.Add("params"); if (pathParams.Count > 0) flags.Add("path");
            vars["passDone"] = hasParams ? "params, done" : "done"; vars["eventPass"] = Regex.Replace(vars["cubitPass"], @"\bparams\b", "event.params");
            create(styled(dirOf + "presentation/cubit/" + action_ + "_cubit.dart"), renderCubit((paged ? "paged" : isGet && !download ? "load" : "submit") + kind)); flags.Remove("params"); flags.Remove("path");

            // ---- Dependency injection ----

            var registrations = new List<string>();
            if (fresh)
            {
                registrations.Add("..registerLazySingleton<" + layers.RemoteClass + ">(() => " + layers.RemoteClass + "(getIt()))");
                registrations.Add("..registerLazySingleton<" + layers.ContractClass + ">(() => " + layers.ImplClass + "(getIt()))");
            }
            registrations.Add("..registerLazySingleton<" + Action + ">(() => " + Action + "(getIt()))");
            // Riverpod makes its own objects.
            if (style != "riverpod") registrations.Add("..registerFactory<" + Action + StateStyle.Holder(style) + ">(() => " + Action + StateStyle.Holder(style) + "(getIt()))");
            Inject(plan, dirOf, feature, own, render, registrations, new[] {
                fresh ? own + layers.Remote.Substring(dirOf.Length) : null, fresh ? own + layers.Impl.Substring(dirOf.Length) : null, fresh ? vars["repositoryImport"] : null,
                own + "domain/usecases/" + action_ + ".dart", style == "riverpod" ? null : styled(own + "presentation/cubit/" + action_ + "_cubit.dart") });

            // ---- Page and route ----
            var self = new Link { Constant = constant, Action = action, Page = withPage, All = all, Data = data, Type = type, CubitImport = own + "presentation/cubit/" + action_ + "_cubit.dart", ParamsImport = hasParams ? own + "domain/entities/" + action_ + "_params.dart" : null, EntityImport = data != null && data.IsClass ? imports[0] : null };
            plan.Links[method + " " + PathShape(url)] = self;
            if (withPage)
            {
                if (hasBody && Unfilled(all).Count > 0) plan.Notes.Add(Lang.T("هذه الحقول قوائم أو كائنات، فترسلها الصفحة فارغة حتى تضيف لها مدخلًا: ") + string.Join(Lang.T("، "), Unfilled(all).Select(f => f.Name)) + ".");
                var work = new PageWork { Plan = plan, Config = c, Self = self, Url = url, Language = language, Feature = feature, Action = action, Action_ = action_, Pass = simplePass, Download = download, Dir = dirOf, Own = own, IsGet = isGet, List = list, Vars = new Dictionary<string, string>(vars), Flags = new HashSet<string>(flags), Query = query };
                work.Render = name => Generator.Template(Resource(name), name, work.Vars, work.Flags); plan.Later.Add(() => WritePage(work));
            }

            // ---- Test ----
            if (layers.Simple)
            {
                if (!plan.Exists("test/helpers/fake_adapter.dart")) create("test/helpers/fake_adapter.dart", render("fake_adapter"));
                var sample = Shorten(response ?? new Dictionary<string, object>());
                vars["method"] = method; vars["path"] = Dart.Str(testPath.ToString()); vars["response"] = Dart.Literal(sample, null);
                Func<Param, string> argument = p => p.InPath ? "'1'" : p.Field.Kind == "file" ? "AppFile.bytes('a.txt', [1, 2, 3])" : Dart.Literal(p.Field.Kind == "string" && !(p.Field.Sample is string) ? "a" : p.Field.Sample, null);
                var needed = all.Where(p => p.Default == null && !(p.InQuery && p.Field.Nullable)).ToList();
                vars["folder"] = download ? (hasParams ? ", " : "") + "folder: folder.path" : ""; if (upload) vars["fileImport"] = "import 'package:" + pkg + "/core/files/app_file.dart';"; else vars["fileImport"] = "";
                vars["args"] = hasParams ? (upload ? "" : "const ") + Action + "Params(" + string.Join(", ", needed.Select(p => p.Field.Name + ": " + argument(p))) + ")" : "";
                vars["RemoteClass"] = layers.RemoteClass; vars["ImplClass"] = layers.ImplClass;
                vars["remoteImport"] = own + layers.Remote.Substring(dirOf.Length); vars["implImport"] = own + layers.Impl.Substring(dirOf.Length);
                vars["paramsImport"] = hasParams ? "import '" + own + "domain/entities/" + action_ + "_params.dart';" : "";
                vars["entityImport"] = (data != null && data.IsClass ? "import '" + imports[0] + "';\n" : "") + (cursor != null ? "import '" + cursorImport + "';" : ""); var values = cursor != null ? "value.items" : "value";
                var checks = new List<string>();
                if (queries.Any(p => p.Default != null)) checks.Add("expect(sent.queryParameters, {" + string.Join(", ", queries.Where(p => p.Default != null).Select(p => Dart.Str(p.Key) + ": " + p.Default)) + "});");
                if (body != null && c.BodyType != "multipart") checks.Add("expect(sent.data, " + Dart.Literal(body, v => v is FieldRef ? argument(all.First(p => p.Field == ((FieldRef)v).Field)) : null) + ");");
                if (data != null)
                {
                    var value = Analyzer.Get(sample, dataPath);
                    if (list) checks.Add("expect(" + values + ", hasLength(" + (data.Kind == "objects" ? ((object[])value).Count(x => x != null) : ((object[])value).Count(x => x != null)) + "));");
                    var first = data.Kind == "objects" ? ((object[])value).FirstOrDefault(x => x != null) : value;
                    var known = data.IsClass ? data.Fields.FirstOrDefault(f => (f.Kind == "string" || f.Kind == "int") && Analyzer.Get(first, new[] { f.Key }) is string == (f.Kind == "string") && Analyzer.Get(first, new[] { f.Key }) != null) : null;
                    if (known != null) checks.Add("expect(" + values + (list ? ".first" : "") + "." + known.Name + ", " + Dart.Literal(Analyzer.Get(first, new[] { known.Key }), null) + ");");
                    var following = nextPath == null ? null : Analyzer.Get(sample, nextPath); if (following is string && ((string)following).Length > 0 && !((string)following).Contains("?") && FindKey(response, new[] { "hasmore", "hasnextpage", "hasnext" }, v => false.Equals(v)) == null) checks.Add("expect(value.next, " + Dart.Literal(following, null) + ");");
                    if (checks.Any(x => x.Contains("(value"))) flags.Add("value");
                }
                vars["checks"] = Lines(4, checks);
                create("test/features/" + feature + "/" + action_ + "_test.dart", render(download ? "download_test" : "test"));
            }
            else plan.Notes.Add(Lang.T("لا أكتب اختبارًا هنا، لأن طبقات الميزة ") + feature + Lang.T(" مبنية بشكل خاص."));

            return Summary(plan, method, url, action, all, data, dataPath, withPage, type);
        }

        static string Summary(FeaturePlan plan, string method, string url, string action, List<Param> all, Shape data, List<string> dataPath, bool page, string type)
        {
            const string ltr = "\u200E", end = "\u200E";
            var s = new StringBuilder();
            s.AppendLine(Lang.T("الطلب: ") + ltr + method + " " + url + end);
            s.AppendLine(Lang.T("الدالة: ") + ltr + action + end + Lang.T("، وترجع ") + (type == "Live" ? Lang.T("رسائل، كل واحدة ") + (data == null ? Lang.T("أي قيمة") : ltr + data.ClassName + end) : type == "String" && data == null ? Lang.T("مكان الملف المحفوظ") : data == null ? Lang.T("نجاح أو فشل بلا بيانات") : ltr + data.Type("") + end));
            if (all.Count > 0) s.AppendLine(Lang.T("المدخلات: ") + ltr + string.Join(", ", all.Select(p => p.Field.Name + ": " + p.Field.DartType)) + end);
            if (data != null)
            {
                s.AppendLine(Lang.T("مكان البيانات في الرد: ") + (dataPath.Count == 0 ? Lang.T("الرد كله") : ltr + string.Join(".", dataPath) + end));
                if (data.IsClass) s.AppendLine(Lang.T("حقول ") + ltr + data.ClassName + end + ": " + ltr + string.Join(", ", data.Fields.Select(f => f.Name + ": " + f.FieldType)) + end);
            }
            s.AppendLine(Lang.T("الصفحة: ") + (!page ? Lang.T("بلا صفحة") : type == "Live" ? Lang.T("رسائل حيّة مع إعادة الاتصال تلقائيًا") : type == "String" && data == null ? Lang.T("تنزيل ملف مع نسبة التقدم") : method == "GET" ? (data.IsList ? (new ListQuery(all).Any ? Lang.T("قائمة بصفحات وبحث وتصفية") : Lang.T("قائمة")) : Lang.T("تفاصيل")) + Lang.T(" مع تحميل وخطأ وإعادة محاولة") : Lang.T("نموذج إدخال مع تحقق ورسالة نجاح")));
            s.Append("{{files}}");
            foreach (var n in plan.Notes) s.Append("\n• " + n);
            return s.ToString();
        }

        // ---- Models ----

        static void NameClasses(Shape s, string name, HashSet<string> used)
        {
            while (!used.Add(name)) name += "Item";
            s.ClassName = name;
            foreach (var f in s.Fields.Where(f => f.IsClass))
            {
                var part = Pascal(Camel(f.Kind == "objects" ? Singular(f.Key) : f.Key));
                NameClasses(f, part.StartsWith(name) && part.Length > name.Length ? part : name + part, used);
            }
        }

        static string EntityFile(string dir, Shape s) { return dir + "domain/entities/" + Snake(s.ClassName) + ".dart"; }
        static string ModelFile(string dir, Shape s) { return dir + "data/models/" + Snake(s.ClassName) + "_model.dart"; }
        static bool Exists(FeaturePlan plan, string dir, Shape s) { return plan.Exists(EntityFile(dir, s)) || plan.Exists(ModelFile(dir, s)) || s.Fields.Where(f => f.IsClass).Any(f => Exists(plan, dir, f)); }

        /// <summary>True when the feature already has these classes with at least these fields.</summary>
        static bool Same(FeaturePlan plan, string dir, Shape s)
        {
            string entity = EntityFile(dir, s), model = ModelFile(dir, s);
            if (!plan.Exists(entity) || !plan.Exists(model) || !plan.Read(model).Contains(s.ClassName + "Model.fromJson(")) return false;
            var fields = Regex.Matches(plan.Read(entity), plan.Models == "freezed" ? @"^\s*(?:@Default\([^)]*\)\s+)?([A-Z].*?|int\??|bool\??|double\??)\s+(\w+),$" : @"^\s*final\s+(.+?)\s+(\w+);", RegexOptions.Multiline).Cast<Match>().ToLookup(m => m.Groups[2].Value, m => m.Groups[1].Value);
            return s.Fields.All(f => fields.Contains(f.Name) && (f.Unknown || fields[f.Name].First() == f.FieldType) && (!f.IsClass || Same(plan, dir, f)));
        }

        static void WriteClasses(Shape s, string dir, string pkg, Action<string, string> create, string models)
        {
            var package = "package:" + pkg + "/" + dir.Substring(4);
            var inner = s.Fields.Where(f => f.IsClass).ToList();
            var b = new StringBuilder();
            foreach (var f in inner) b.AppendLine("import '" + package + "domain/entities/" + Snake(f.ClassName) + ".dart';");
            if (inner.Count > 0) b.AppendLine();
            if (models == "freezed")
            {
                var name = Snake(s.ClassName);
                b.Insert(0, "import 'package:freezed_annotation/freezed_annotation.dart';\n"); if (inner.Count == 0) b.Append("\n");
                b.Append("part '" + name + ".freezed.dart';\n\n@freezed\nabstract class " + s.ClassName + " with _$" + s.ClassName + " {\n  const factory " + s.ClassName + "({\n" + Lines(4, s.Fields.Select(f => (f.IsList ? "@Default([]) " : "") + f.FieldType + " " + f.Name + ",")) + "\n  }) = _" + s.ClassName + ";\n}");
            }
            else b.Append("class " + s.ClassName + " {\n  const " + s.ClassName + "({\n" + Lines(4, s.Fields.Select(f => "this." + f.Name + (f.IsList ? " = const []" : "") + ",")) + "\n  });\n\n" + Lines(2, s.Fields.Select(f => "final " + f.FieldType + " " + f.Name + ";")) + "\n}");
            create(EntityFile(dir, s), b.ToString().Replace("\r", ""));
            if (models != "plain") { create(ModelFile(dir, s), MappedModel(s, package, pkg, inner, models == "freezed")); foreach (var f in inner) WriteClasses(f, dir, pkg, create, models); return; }
            b.Clear();
            b.AppendLine("import 'package:" + pkg + "/core/utils/json_reader.dart';");
            foreach (var f in inner) b.AppendLine("import '" + package + "data/models/" + Snake(f.ClassName) + "_model.dart';");
            b.AppendLine("import '" + package + "domain/entities/" + Snake(s.ClassName) + ".dart';");
            b.Append("\nclass " + s.ClassName + "Model extends " + s.ClassName + " {\n  const " + s.ClassName + "Model({\n" + Lines(4, s.Fields.Select(f => "super." + f.Name + ",")) + "\n  });\n\n  factory " + s.ClassName + "Model.fromJson(Map<String, dynamic> json) => " + s.ClassName + "Model(\n" +
                Lines(4, s.Fields.Select(f => f.Name + ": " + f.Read("json[" + Dart.Str(f.Key) + "]") + ",")) + "\n  );\n}");
            var model = b.ToString().Replace("\r", "");
            if (!Regex.IsMatch(model, @"\bread\w+\(")) model = model.Substring(model.IndexOf('\n') + 1);
            create(ModelFile(dir, s), model);
            foreach (var f in inner) WriteClasses(f, dir, pkg, create, models);
        }

        /// <summary>A model that json_serializable reads. The readers of the app stay in use, so a number that comes as text is no error here either.</summary>
        static string MappedModel(Shape s, string package, string pkg, List<Shape> inner, bool freezed)
        {
            var file = Snake(s.ClassName) + "_model"; var name = s.ClassName + "Model"; var helpers = new List<string>(); var usesReaders = false;
            var fields = s.Fields.Select(f =>
            {
                var type = f.Type("Model") + (f.IsList ? "" : "?"); var read = Regex.Match(f.Read("v"), @"\A(read\w+)\(v\)\z").Groups[1].Value;
                if (f.Kind != "any") usesReaders = true;
                if (f.Kind != "any" && read.Length == 0) { read = "_read" + Pascal(f.Name); helpers.Add(type + " " + read + "(Object? value) =>\n    " + f.Read("value") + ";"); }
                var key = new List<string>(); if (f.Key != f.Name) key.Add("name: " + Dart.Str(f.Key)); if (read.Length > 0) key.Add("fromJson: " + read);
                return new { f.Name, Type = type, Key = key.Count == 0 ? "" : "@JsonKey(" + string.Join(", ", key) + ")", f.IsList, Entity = f.Kind == "object" ? f.Name + "?.toEntity()" : f.Kind == "objects" ? "[for (final item in " + f.Name + ") item.toEntity()]" : f.Name };
            }).ToList();
            var b = new List<string> { "import 'package:" + (freezed ? "freezed_annotation/freezed_annotation" : "json_annotation/json_annotation") + ".dart';" };
            if (usesReaders) b.Add("import 'package:" + pkg + "/core/utils/json_reader.dart';");
            b.AddRange(inner.Select(f => "import '" + package + "data/models/" + Snake(f.ClassName) + "_model.dart';")); b.Add("import '" + package + "domain/entities/" + Snake(s.ClassName) + ".dart';"); b.Add("");
            if (freezed) b.Add("part '" + file + ".freezed.dart';"); b.Add("part '" + file + ".g.dart';"); b.Add("");
            if (freezed)
            {
                b.AddRange(new[] { "@Freezed(toJson: false)", "abstract class " + name + " with _$" + name + " {", "  const " + name + "._();", "", "  const factory " + name + "({" });
                b.AddRange(fields.Select(f => "    " + (f.IsList ? "@Default([]) " : "") + (f.Key.Length > 0 ? f.Key + " " : "") + f.Type + " " + f.Name + ",")); b.Add("  }) = _" + name + ";");
            }
            else { b.AddRange(new[] { "@JsonSerializable(createToJson: false)", "class " + name + " {", "  const " + name + "({" }); b.AddRange(fields.Select(f => "    this." + f.Name + (f.IsList ? " = const []" : "") + ",")); b.Add("  });"); }
            b.AddRange(new[] { "", "  factory " + name + ".fromJson(Map<String, dynamic> json) =>", "      _$" + name + "FromJson(json);", "" });
            if (!freezed) { b.AddRange(fields.SelectMany(f => new[] { f.Key.Length > 0 ? "  " + f.Key : null, "  final " + f.Type + " " + f.Name + ";" }).Where(x => x != null)); b.Add(""); }
            b.Add("  " + s.ClassName + " toEntity() => " + s.ClassName + "("); b.AddRange(fields.Select(f => "    " + f.Name + ": " + f.Entity + ",")); b.Add("  );"); b.Add("}");
            foreach (var h in helpers) { b.Add(""); b.Add(h); }
            return string.Join("\n", b);
        }

        static void Unknown(Shape s, List<string> names) { foreach (var f in s.Fields) { if (f.Unknown) names.Add(f.Name); Unknown(f, names); } }

        // ---- Existing layers ----

        class Layers { public string Name, Contract, ContractClass, Impl, ImplClass, RemoteField, Remote, RemoteClass, DioField; /* created by this tool */ public bool Simple; }

        static Layers FindLayers(FeaturePlan plan, string dir, Func<string, string> read)
        {
            Func<string, List<string>> files = sub => plan.Dart(dir + sub);
            var contracts = files("domain/repositories");
            if (contracts.Count == 0) return null;
            var feature = dir.Split('/')[2];
            var l = new Layers { Contract = contracts.FirstOrDefault(f => f.EndsWith("/" + feature + "_repository.dart")) ?? contracts[0] };
            var m = Regex.Match(read(l.Contract), @"\babstract\s+(?:interface\s+)?class\s+(\w+)");
            var problem = new InputException(Lang.T("طبقات الميزة ") + feature + Lang.T(" مختلفة عن بنية هذه الأداة، فلا أستطيع الإضافة إليها. المطلوب: Repository وRepositoryImpl وRemoteDataSource فيه Dio."));
            if (!m.Success) throw problem;
            l.ContractClass = m.Groups[1].Value;
            foreach (var f in files("data"))
            {
                m = Regex.Match(read(f), @"\bclass\s+(\w+)[^{]*\bimplements\b[^{]*\b" + l.ContractClass + @"\b");
                if (m.Success) { l.Impl = f; l.ImplClass = m.Groups[1].Value; break; }
            }
            if (l.Impl == null) throw problem;
            foreach (Match field in Regex.Matches(read(l.Impl), @"^\s*final\s+(\w+)\s+(\w+);", RegexOptions.Multiline))
                foreach (var f in files("data"))
                {
                    if (f == l.Impl || !Regex.IsMatch(read(f), @"^(?:final\s+|base\s+)?class\s+" + field.Groups[1].Value + @"\b", RegexOptions.Multiline)) continue;
                    var dio = Regex.Matches(read(f), @"^\s*final\s+Dio\s+(\w+);", RegexOptions.Multiline).Cast<Match>().Select(x => x.Groups[1].Value).Where(x => x.IndexOf("public", StringComparison.OrdinalIgnoreCase) < 0).FirstOrDefault();
                    if (dio == null) continue;
                    l.Remote = f; l.RemoteClass = field.Groups[1].Value; l.RemoteField = field.Groups[2].Value; l.DioField = dio;
                    l.Simple = Regex.IsMatch(read(f), l.RemoteClass + @"\(this\.\w+\)") && Regex.IsMatch(read(l.Impl), l.ImplClass + @"\(this\.\w+\)");
                    return l;
                }
            throw problem;
        }
    }
}
