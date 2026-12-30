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

    /// <summary>Finds places in Dart code. Knows strings and comments, so brackets inside them do not count.</summary>
    static class DartCode
    {
        /// <summary>The position of the bracket that closes the one at <paramref name="open"/>.</summary>
        public static int Close(string s, int open)
        {
            for (var i = open + 1; i < s.Length;)
            {
                var c = s[i];
                if (c == '(' || c == '[' || c == '{') i = Close(s, i) + 1;
                else if (c == ')' || c == ']' || c == '}') return i;
                else if (c == '\'' || c == '"') i = StringEnd(s, i);
                else if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') i = End(s, "\n", i);
                else if (c == '/' && i + 1 < s.Length && s[i + 1] == '*') i = End(s, "*/", i + 2);
                else i++;
            }
            throw new InputException(Lang.T("كود الملف غير مكتمل الأقواس."));
        }

        static int End(string s, string what, int from)
        {
            var i = s.IndexOf(what, from, StringComparison.Ordinal);
            return i < 0 ? s.Length : i + what.Length;
        }

        static int StringEnd(string s, int i)
        {
            var raw = i > 0 && s[i - 1] == 'r' && (i < 2 || !char.IsLetterOrDigit(s[i - 2]) && s[i - 2] != '_' && s[i - 2] != '$');
            var quote = i + 2 < s.Length && s[i + 1] == s[i] && s[i + 2] == s[i] ? new string(s[i], 3) : s[i].ToString();
            for (i += quote.Length; i < s.Length;)
            {
                if (string.CompareOrdinal(s, i, quote, 0, quote.Length) == 0) return i + quote.Length;
                if (!raw && s[i] == '\\') i += 2;
                else if (!raw && s[i] == '$' && i + 1 < s.Length && s[i + 1] == '{') i = Close(s, i + 1) + 1;
                else i++;
            }
            return s.Length;
        }

        /// <summary>Inserts text before the bracket that closes the block whose opening bracket ends the match.</summary>
        public static string Append(string code, string pattern, string text, string file, bool list = false)
        {
            var m = Regex.Match(code, pattern);
            if (!m.Success) throw new InputException(Lang.T("لم أجد في الملف ") + file + Lang.T(" المكان الذي أضيف فيه الكود. هل تغيّرت بنيته؟"));
            var open = m.Index + m.Length - 1;
            var end = Close(code, open);
            var at = end;
            while (char.IsWhiteSpace(code[at - 1])) at--;
            var comma = list && code[at - 1] != ',' && at - 1 != open ? "," : "";
            return code.Substring(0, at) + comma + "\n" + text + "\n" + code.Substring(end);
        }

        public static string InClass(string code, string name, string text, string file) { return Append(code, @"\bclass\s+" + name + @"\b[^{]*\{", text, file); }

        public static string Import(string code, string uri)
        {
            if (Regex.IsMatch(code, "^import\\s+['\"]" + Regex.Escape(uri) + "['\"]", RegexOptions.Multiline)) return code;
            var line = "import '" + uri + "';";
            var all = Regex.Matches(code, @"^import\s[^;]+;", RegexOptions.Multiline);
            if (all.Count == 0) return line + "\n\n" + code;
            var last = all[all.Count - 1];
            return code.Insert(last.Index + last.Length, "\n" + line);
        }
    }

    /// <summary>The files a request creates and changes. Nothing is on the disk before <see cref="Apply"/>.</summary>
    public class FeaturePlan
    {
        public string Root, Route, Summary;
        public readonly SortedDictionary<string, string> Created = new SortedDictionary<string, string>(StringComparer.Ordinal);
        public readonly SortedDictionary<string, string> Changed = new SortedDictionary<string, string>(StringComparer.Ordinal);
        public readonly List<string> Notes = new List<string>();
        readonly Dictionary<string, byte[]> before = new Dictionary<string, byte[]>(), after = new Dictionary<string, byte[]>();

        /// <summary>True after the files were written, also when a check failed or was cancelled.</summary>
        public bool Written { get; private set; }

        internal string Full(string path) { return Path.Combine(Root, path.Replace('/', Path.DirectorySeparatorChar)); }

        /// <summary>Writes the files, then formats and checks. Returns true when every check passed.</summary>
        public bool Apply(string flutter, Action<string> log, Runner runner)
        {
            foreach (var f in Changed) before[f.Key] = File.ReadAllBytes(Full(f.Key));
            try
            {
                foreach (var f in Created)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Full(f.Key)));
                    using (var s = new FileStream(Full(f.Key), FileMode.CreateNew)) { var b = new UTF8Encoding(false).GetBytes(f.Value); s.Write(b, 0, b.Length); }
                    after[f.Key] = null;
                    log("+ " + f.Key);
                }
                foreach (var f in Changed) { after[f.Key] = null; File.WriteAllText(Full(f.Key), f.Value, new UTF8Encoding(false)); log("~ " + f.Key); }
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                Restore(after.Keys.ToList());
                throw new InputException(Lang.T("تعذّرت الكتابة، وأعدت كل شيء كما كان: ") + e.Message);
            }
            Written = true;
            try
            {
                if (string.IsNullOrWhiteSpace(flutter) || !File.Exists(flutter)) { log(Lang.T("لم أجد Flutter، فلم يُفحص الكود. حدّد مساره في صفحة المشروع.")); return false; }
                var dart = Path.Combine(Path.GetDirectoryName(flutter), "dart.bat");
                if (File.Exists(dart)) runner.Run(dart, "format " + string.Join(" ", Created.Keys.Concat(Changed.Keys).Where(p => p.EndsWith(".dart")).Select(p => "\"" + p + "\"")), Root);
                Remember();
                var analyzed = runner.Run(flutter, "analyze", Root) == 0;
                log(analyzed ? Lang.T("✓ flutter analyze بلا مشاكل") : Lang.T("✗ flutter analyze أظهر ملاحظات، راجعها أعلاه"));
                var tests = Created.Keys.Where(p => p.EndsWith("_test.dart")).ToList();
                var tested = tests.Count == 0 || runner.Run(flutter, "test " + string.Join(" ", tests.Select(p => "\"" + p + "\"")), Root) == 0;
                if (tests.Count > 0) log(tested ? Lang.T("✓ نجح اختبار الطلب") : Lang.T("✗ فشل اختبار الطلب، راجعه أعلاه"));
                return analyzed && tested;
            }
            finally { Remember(); }
        }

        void Remember()
        {
            foreach (var k in after.Keys.ToList()) if (after[k] == null && File.Exists(Full(k))) after[k] = File.ReadAllBytes(Full(k));
        }

        /// <summary>Puts everything back, unless a file was edited in the meantime.</summary>
        public void Undo()
        {
            var edited = after.Where(f => f.Value == null || !File.Exists(Full(f.Key)) || !File.ReadAllBytes(Full(f.Key)).SequenceEqual(f.Value)).Select(f => f.Key).ToList();
            if (edited.Count > 0) throw new InputException(Lang.T("لم أتراجع، لأن هذه الملفات تغيّرت بعد الإضافة:\n") + string.Join("\n", edited));
            Restore(after.Keys.ToList());
            after.Clear();
            Written = false;
        }

        void Restore(List<string> paths)
        {
            foreach (var p in paths)
            {
                if (before.ContainsKey(p)) { File.WriteAllBytes(Full(p), before[p]); continue; }
                File.Delete(Full(p));
                for (var d = Path.GetDirectoryName(Full(p)); d.Length > Root.Length && !Directory.EnumerateFileSystemEntries(d).Any(); d = Path.GetDirectoryName(d)) Directory.Delete(d);
            }
        }
    }

    public static class Features
    {
        static readonly string[] Needed = { "pubspec.yaml", "lib/app/app.dart", "lib/app/injection.dart", "lib/app/router.dart", "lib/core/constants/app_strings.dart", "lib/core/error/error_mapper.dart", "lib/core/error/failure.dart", "lib/core/error/result.dart", "lib/core/network/api_endpoints.dart", "lib/core/utils/json_reader.dart", "lib/core/utils/validators.dart" };
        // Names of Flutter, Dart, Dio and this project that a model must not take.
        static readonly string[] TakenNames = ("Action Align Badge Banner Border Builder Card Center Checkbox Chip Color Column Container Cubit DataTable DateTime Dialog Dio Divider Drawer Duration Err Error Exception Failure Feedback Flow Form FormData Function Future Headers Hero Icon Image Iterable Key List Locale Map Material MenuItem Navigator Notification Object Ok Options Padding Page Placeholder Radio Record Response Result Route Row Router Set Size Slider Stack State Step Stepper Stream String Switch Tab Table Text Theme Title Tooltip Type Uri Widget").Split(' ');
        static readonly string[] DataKeys = { "data", "result", "results", "items", "payload", "response", "content", "records", "rows", "list", "docs" };
        static readonly string[] MetaKeys = ("success status message msg code statuscode error errors meta links pagination paging total count size page pages limit offset perpage pagesize currentpage lastpage totalpages totalcount totalitems next previous prev hasmore hasnext timestamp path ok").Split(' ');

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
            if (missing.Count > 0) throw new InputException(Lang.T("هذا القسم يعمل مع المشاريع التي أنشأتها هذه الأداة. الناقص: ") + string.Join(Lang.T("، "), missing.Take(3)));
            var dir = Path.Combine(root, "lib", "features");
            return Directory.Exists(dir) ? Directory.GetDirectories(dir).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToList() : new List<string>();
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

        static string Resource(string name)
        {
            using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("feature/" + name + ".ftmpl"), Encoding.UTF8)) return r.ReadToEnd().Replace("\r", "");
        }

        static string Lines(int indent, IEnumerable<string> lines) { return Generator.Lines(indent, lines); }

        static object Shorten(object v)
        {
            var l = v as object[]; var d = v as Dictionary<string, object>;
            if (l != null) return l.Take(2).Select(Shorten).ToArray();
            return d != null ? d.ToDictionary(kv => kv.Key, kv => Shorten(kv.Value)) : v;
        }

        public static FeaturePlan Plan(FeatureConfig c)
        {
            var root = (c.ProjectDir ?? "").Trim().TrimEnd('\\', '/');
            var features = List(root);
            var plan = new FeaturePlan { Root = root };
            var texts = new Dictionary<string, string>();
            var windows = new HashSet<string>();
            Func<string, string> read = path =>
            {
                string t;
                if (texts.TryGetValue(path, out t)) return t;
                t = File.ReadAllText(plan.Full(path));
                if (t.Contains("\r\n")) { windows.Add(path); t = t.Replace("\r\n", "\n"); }
                return texts[path] = t;
            };
            Action<string, Func<string, string>> edit = (path, change) =>
            {
                var old = read(path);
                var now = change(old);
                if (now == old) return;
                texts[path] = now;
                if (plan.Created.ContainsKey(path)) plan.Created[path] = now; else plan.Changed[path] = now;
            };
            Action<string, string> create = (path, text) =>
            {
                if (File.Exists(plan.Full(path))) throw new InputException(Lang.T("الملف موجود، ولن أكتب فوقه: ") + path);
                plan.Created[path] = texts[path] = text.TrimEnd() + "\n";
            };

            // ---- What the user wants ----
            var pkgMatch = Regex.Match(read("pubspec.yaml"), @"^name:\s*['""]?(\w+)", RegexOptions.Multiline);
            if (!pkgMatch.Success) throw new InputException(Lang.T("لم أجد اسم المشروع في pubspec.yaml."));
            var pkg = pkgMatch.Groups[1].Value;
            var language = read("lib/app/app.dart").Contains("TextDirection.rtl") ? "ar" : "en";
            var feature = Snake((c.Feature ?? "").Trim());
            if (!Regex.IsMatch(feature, @"\A[a-z][a-z0-9_]*\z")) throw new InputException(c.NewFeature ? Lang.T("اكتب اسم الميزة بأحرف إنجليزية، مثل products.") : Lang.T("اختر الميزة."));
            if (c.NewFeature && features.Contains(feature)) throw new InputException(Lang.T("الميزة ") + feature + Lang.T(" موجودة. اختر \"ميزة موجودة\" لتضيف إليها."));
            if (!c.NewFeature && !features.Contains(feature)) throw new InputException(Lang.T("الميزة ") + feature + Lang.T(" غير موجودة في المشروع."));
            var method = (c.Method ?? "").Trim().ToUpperInvariant();
            if (!new[] { "GET", "POST", "PUT", "PATCH", "DELETE" }.Contains(method)) throw new InputException(Lang.T("نوع الطلب يجب أن يكون GET أو POST أو PUT أو PATCH أو DELETE."));
            var isGet = method == "GET"; var hasBody = method == "POST" || method == "PUT" || method == "PATCH";

            // ---- Path ----
            var url = (c.Path ?? "").Trim();
            var baseUrl = Regex.Match(read("lib/core/network/api_endpoints.dart"), @"defaultValue:\s*'([^']+)'").Groups[1].Value;
            if (baseUrl.Length > 0 && url.StartsWith(baseUrl, StringComparison.OrdinalIgnoreCase)) url = url.Substring(baseUrl.Length);
            var query = url.Contains("?") ? url.Substring(url.IndexOf('?') + 1) : "";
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
            foreach (var part in query.Split('&').Where(p => p.Length > 0))
            {
                var kv = part.Split(new[] { '=' }, 2);
                var key = Uri.UnescapeDataString(kv[0]); var text = kv.Length > 1 ? Uri.UnescapeDataString(kv[1].Replace('+', ' ')) : "";
                if (Regex.IsMatch(text, @"^\{.*\}$")) text = "";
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
            }
            object response = string.IsNullOrWhiteSpace(c.Response) ? null : Analyzer.Parse(c.Response, Lang.T("مثال الرد"));
            if (response != null && !(response is IDictionary || response is object[])) throw new InputException(Lang.T("مثال الرد: يجب أن يبدأ بـ { أو [ ."));
            if (isGet && response == null) throw new InputException(Lang.T("الصق مثالًا من رد الـ API، ومنه يُبنى المودل."));
            var dataPath = new List<string>(); Shape data = null;
            if (response != null)
            {
                var wanted = (c.DataPath ?? "").Trim();
                dataPath = wanted.Length == 0 ? Locate(response) : wanted.Split('.').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
                var value = Analyzer.Get(response, dataPath);
                if (value == null && wanted.Length > 0) throw new InputException(Lang.T("مكان البيانات \"") + wanted + Lang.T("\" غير موجود في مثال الرد."));
                var map = value as Dictionary<string, object>;
                var nothing = wanted.Length == 0 && map != null && map.Keys.All(IsMeta);
                if (!nothing) data = Shape.Of(new[] { value }, language);
                if (data != null && data.Kind == "list")
                    throw new InputException(((object[])value).Length == 0 ? Lang.T("القائمة في مثال الرد فارغة. ضع فيها عنصرًا واحدًا على الأقل لأعرف حقوله.") : Lang.T("عناصر القائمة في مثال الرد مختلفة الأنواع، فلا يمكن بناء مودل منها."));
                if (data != null && data.Kind == "map") data = null;
                if (data == null && isGet) throw new InputException(Lang.T("لم أجد بيانات في مثال الرد. حدّد مكانها يدويًا في \"الأسماء ومكان البيانات\"، مثل data.items."));
            }

            // ---- Names ----
            var segments = Regex.Replace(url, "^https?://[^/]+", "").Split('/').Where(s => s.Length > 0 && !s.Contains("{") && !s.StartsWith(":") && !Regex.IsMatch(s, @"^(v?\d+|api|me|my)$", RegexOptions.IgnoreCase) && Regex.IsMatch(s, "[A-Za-z]")).ToList();
            var noun = Camel(segments.Count > 0 ? segments.Last() : feature);
            var one = Singular(noun);
            var list = data != null && data.IsList;
            var action = (c.ActionName ?? "").Trim();
            if (action.Length > 0 && !Regex.IsMatch(action, @"\A[A-Za-z][A-Za-z0-9_]*\z")) throw new InputException(Lang.T("اسم الدالة: أحرف إنجليزية وأرقام فقط، مثل getProducts."));
            action = Camel(action.Length > 0 ? action : (isGet ? "get" : method == "POST" ? "create" : method == "DELETE" ? "delete" : "update") + Pascal(list && isGet ? noun : one));
            var Action = Pascal(action); var action_ = Snake(action);
            var dirOf = "lib/features/" + feature + "/";
            var dart = Directory.GetFiles(Path.Combine(root, "lib"), "*.dart", SearchOption.AllDirectories);
            var classes = new HashSet<string>(dart.SelectMany(f => Regex.Matches(File.ReadAllText(f), @"^[a-z ]*\b(?:class|enum|mixin|typedef)\s+(\w+)", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value)));
            if (TakenNames.Contains(Action) || classes.Overlaps(new[] { Action, Action + "Cubit", Action + "Page", Action + "Params" }))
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
                    if (isGet && !list) NameClasses(data, name + "Details", new HashSet<string>());
                    if (!isGet || list || Exists(plan, dirOf, data) && !Same(plan, dirOf, data)) NameClasses(data, Action + "Result", new HashSet<string>());
                    plan.Notes.Add(Lang.T("المودل ") + name + Lang.T(" موجود بحقول مختلفة، فسمّيت الجديد ") + data.ClassName + ".");
                }
                if (Same(plan, dirOf, data)) plan.Notes.Add(Lang.T("المودل ") + data.ClassName + Lang.T(" موجود بالحقول نفسها، فسأستخدمه."));
                else WriteClasses(data, dirOf, pkg, create);
                var unknown = new List<string>(); Unknown(data, unknown);
                if (unknown.Count > 0) plan.Notes.Add(Lang.T("القيمة null في المثال، فاعتبرتها نصًا: ") + string.Join(Lang.T("، "), unknown) + ".");
            }

            // ---- Shared code ----
            var vars = new Dictionary<string, string>(); var flags = new HashSet<string>();
            vars["pkg"] = pkg;
            vars["material"] = Regex.IsMatch(read("lib/app/app.dart"), "package:material_ui/material_ui.dart") ? "package:material_ui/material_ui.dart" : "package:flutter/material.dart";
            Func<string, string> render = name => Generator.Template(Resource(name), name, vars, flags);
            var withPage = c.Page && method != "DELETE";
            foreach (var f in new[] { "lib/core/error/guard.dart", "lib/core/presentation/request_state.dart", "lib/core/presentation/failure_view.dart" })
                if (!File.Exists(plan.Full(f)) && (withPage || !f.EndsWith("failure_view.dart"))) create(f, render(Path.GetFileNameWithoutExtension(f)));
            edit("lib/core/utils/json_reader.dart", t =>
            {
                foreach (Match m in Regex.Matches(Resource("readers"), @"^\S.*?\b(read\w+)[<(][\s\S]*?;\n", RegexOptions.Multiline))
                    if (!Regex.IsMatch(t, @"\b" + m.Groups[1].Value + "[<(]")) t = t.TrimEnd() + "\n\n" + m.Value;
                return t;
            });
            var strings = read("lib/core/constants/app_strings.dart");
            var newStrings = new List<string>();
            Action<string, string> text_ = (name, value) => { if (!Regex.IsMatch(strings, @"\b" + name + @"\s*=") && !newStrings.Any(s => s.Contains(" " + name + " ="))) newStrings.Add("static const " + name + " = " + Dart.Str(value) + ";"); };

            // ---- Request code ----
            var paramFile = "lib/features/" + feature + "/domain/entities/" + action_ + "_params.dart";
            var hasParams = all.Count > 0;
            if (hasParams)
                create(paramFile, "class " + Action + "Params {\n  const " + Action + "Params({\n" + Lines(4, all.Select(p => (p.Default != null ? "" : p.Field.Nullable ? "" : "required ") + "this." + p.Field.Name + (p.Default != null ? " = " + p.Default : "") + ",")) + "\n  });\n\n" + Lines(2, all.Select(p => "final " + p.Field.DartType + " " + p.Field.Name + ";")) + "\n}");
            var type = data == null ? "void" : data.Type("");
            var remoteType = data == null ? "void" : data.Type("Model");
            var signature = hasParams ? Action + "Params params" : "";
            var pass = hasParams ? "params" : "";

            var constant = action;
            var endpoints = read("lib/core/network/api_endpoints.dart"); var routerText = read("lib/app/router.dart");
            Func<string, string, bool> has = (code, name) => Regex.IsMatch(code, @"\b(static|String)\s[^=;(]*\b" + name + @"\b");
            if (has(endpoints, constant) || has(routerText, constant)) constant = Camel(feature) + Action;
            if (has(endpoints, constant) || has(routerText, constant)) throw new InputException(Lang.T("الاسم ") + constant + Lang.T(" مستخدم في ApiEndpoints أو Routes. اكتب اسمًا آخر للدالة."));
            var pathParams = all.Where(p => p.InPath).ToList();
            edit("lib/core/network/api_endpoints.dart", t => DartCode.InClass(t, "ApiEndpoints", pathParams.Count == 0 ? "  static const " + constant + " = " + endpoint + ";"
                : "  static String " + constant + "(" + string.Join(", ", pathParams.Select(p => "String " + p.Field.Name)) + ") =>\n      " + endpoint + ";", "api_endpoints.dart"));

            var call = new List<string> { "ApiEndpoints." + constant + (pathParams.Count == 0 ? "" : "(" + string.Join(", ", pathParams.Select(p => "params." + p.Field.Name)) + ")") + "," };
            var queries = all.Where(p => p.InQuery).ToList();
            if (queries.Count > 0) call.Add("queryParameters: {" + string.Join(", ", queries.Select(p => Dart.Str(p.Key) + ": " + (p.Field.Nullable ? "?" : "") + "params." + p.Field.Name)) + "},");
            if (body != null)
            {
                var code = Generator.Body(body);
                call.Add("data: " + (c.BodyType == "multipart" ? "FormData.fromMap(" + code + ")" : code) + ",");
                if (c.BodyType == "urlencoded") call.Add("options: Options(contentType: Headers.formUrlEncodedContentType),");
            }
            var at = dataPath.Count == 0 ? "response.data" : "readPath(response.data, const " + Dart.Path(dataPath) + ")";
            var remote = new StringBuilder("  Future<" + remoteType + "> " + action + "(" + signature + ") async {\n    final response = await {{dio}}." + method.ToLowerInvariant() + "<dynamic>(\n" + Lines(6, call) + "\n    );\n    ensureSuccess(response.data);\n");
            if (data != null)
            {
                remote.Append("    final data = " + (data.IsList ? "readList(" + at + ")" : data.Kind == "object" ? "readMap(" + at + ")" : data.Read(at)) + ";\n");
                remote.Append("    if (data == null) throw ApiException(serverMessage(response.data));\n    return " + (data.IsList ? data.Read("data") : data.Kind == "object" ? data.ClassName + "Model.fromJson(data)" : "data") + ";\n");
            }
            remote.Append("  }");
            var contract = "  Future<Result<" + type + ">> " + action + "(" + signature + ");";
            var implementation = "  @override\n  Future<Result<" + type + ">> " + action + "(" + signature + ") =>\n      guard(() => {{remote}}." + action + "(" + pass + "));";

            // ---- Layers ----
            var own = "package:" + pkg + "/features/" + feature + "/";
            var imports = new List<string>(); // of the contract: the entity and the params
            if (data != null && data.IsClass) imports.Add(own + "domain/entities/" + Snake(data.ClassName) + ".dart");
            if (hasParams) imports.Add(own + "domain/entities/" + action_ + "_params.dart");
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
                new[] { "package:dio/dio.dart", core + "error/error_mapper.dart", core + "network/api_endpoints.dart", dataPath.Count > 0 || data != null ? core + "utils/json_reader.dart" : null, modelImport, hasParams ? own + "domain/entities/" + action_ + "_params.dart" : null }));

            vars["action"] = action; vars["Action"] = Action; vars["action_"] = action_; vars["Type"] = type; vars["Repository"] = layers.ContractClass;
            vars["signature"] = signature; vars["pass"] = pass;
            vars["repositoryImport"] = own + layers.Contract.Substring(dirOf.Length);
            vars["imports"] = string.Join("\n", imports.Select(i => "import '" + i + "';"));
            if (data == null) flags.Add("void");
            create(dirOf + "domain/usecases/" + action_ + ".dart", render("usecase"));
            create(dirOf + "presentation/cubit/" + action_ + "_cubit.dart", render(isGet ? "load_cubit" : "submit_cubit"));

            // ---- Dependency injection ----
            var register = "register" + vars["Feature"]; var injection = dirOf + feature + "_injection.dart";
            if (!File.Exists(plan.Full(injection)))
            {
                create(injection, render("injection"));
                edit("lib/app/injection.dart", t => DartCode.Import(DartCode.Append(t, @"\bvoid\s+configureDependencies\s*\([^)]*\)\s*\{", "  " + register + "(getIt);", "injection.dart"), own + feature + "_injection.dart"));
            }
            var registrations = new List<string>();
            if (fresh)
            {
                registrations.Add("..registerLazySingleton<" + layers.RemoteClass + ">(() => " + layers.RemoteClass + "(getIt()))");
                registrations.Add("..registerLazySingleton<" + layers.ContractClass + ">(() => " + layers.ImplClass + "(getIt()))");
            }
            registrations.Add("..registerLazySingleton<" + Action + ">(() => " + Action + "(getIt()))");
            registrations.Add("..registerFactory<" + Action + "Cubit>(() => " + Action + "Cubit(getIt()))");
            edit(injection, t => import(DartCode.Append(t, @"\bvoid\s+" + register + @"\s*\([^)]*\)\s*\{", "  getIt\n" + Lines(4, registrations) + ";", injection), new[] {
                fresh ? own + layers.Remote.Substring(dirOf.Length) : null, fresh ? own + layers.Impl.Substring(dirOf.Length) : null, fresh ? vars["repositoryImport"] : null,
                own + "domain/usecases/" + action_ + ".dart", own + "presentation/cubit/" + action_ + "_cubit.dart" }));

            // ---- Page and route ----
            if (withPage)
            {
                var title = (c.PageTitle ?? "").Trim();
                text_(action + "Title", title.Length > 0 ? title : list && isGet ? Human(feature) : Human(isGet ? one : action));
                text_("retry", language == "ar" ? "إعادة المحاولة" : "Try again");
                string page;
                if (isGet) page = LoadPage(data, all, vars, flags, text_, language);
                else page = FormPage(all, vars, flags, text_, language, plan);
                if (pathParams.Count > 0) flags.Add("path");
                if (hasParams) flags.Add("params");
                create(dirOf + "presentation/pages/" + action_ + "_page.dart", render(page));
                var routePath = "/" + feature.Replace('_', '-') + "/" + action_.Replace('_', '-');
                var pattern = routePath + string.Concat(pathParams.Select(p => "/:" + p.Field.Name));
                var given = string.Join(", ", pathParams.Select(p => p.Field.Name + ": state.pathParameters['" + p.Field.Name + "']!"));
                var route = new List<string> { "GoRoute(", "  path: Routes." + constant + ",", "  builder: (context, state) {" };
                if (isGet && hasParams) route.Add("    " + (given.Length > 0 ? "final" : "const") + " params = " + Action + "Params(" + given + ");");
                route.Add("    return BlocProvider<" + Action + "Cubit>(");
                route.Add("      create: (_) => getIt" + (isGet ? "<" + Action + "Cubit>()..load(" + pass + ")," : "(),"));
                if (isGet) route.Add("      child: " + (hasParams ? "" : "const ") + Action + "Page(" + (hasParams ? "params: params" : "") + "),");
                else
                {
                    route.Add("      child: " + Action + "Page(");
                    route.AddRange(pathParams.Select(p => "        " + p.Field.Name + ": state.pathParameters['" + p.Field.Name + "']!,"));
                    route.Add("        onDone: () {"); route.Add("          if (context.canPop()) context.pop();"); route.Add("        },"); route.Add("      ),");
                }
                route.AddRange(new[] { "    );", "  },", ")," });
                edit("lib/app/router.dart", t =>
                {
                    t = DartCode.InClass(t, "Routes", "  static const " + constant + " = " + Dart.Str(pattern) + ";" + (pathParams.Count == 0 ? "" :
                        "\n  static String " + constant + "Path(" + string.Join(", ", pathParams.Select(p => "String " + p.Field.Name)) + ") =>\n      '" + routePath + string.Concat(pathParams.Select(p => "/${Uri.encodeComponent(" + p.Field.Name + ")}")) + "';"), "router.dart");
                    t = DartCode.Append(t, @"\bGoRouter\s*\([\s\S]*?\broutes:\s*(?:<\w+>)?\s*\[", Lines(6, route), "router.dart", true);
                    return import(t, new[] { "package:flutter_bloc/flutter_bloc.dart", isGet && hasParams ? own + "domain/entities/" + action_ + "_params.dart" : null, own + "presentation/cubit/" + action_ + "_cubit.dart", own + "presentation/pages/" + action_ + "_page.dart" });
                });
                plan.Route = "context.push(Routes." + (pathParams.Count == 0 ? constant : constant + "Path(" + string.Join(", ", pathParams.Select(p => p.Field.Name)) + ")") + ");";
            }
            if (newStrings.Count > 0) edit("lib/core/constants/app_strings.dart", t => DartCode.InClass(t, "AppStrings", Lines(2, newStrings), "app_strings.dart"));

            // ---- Test ----
            if (layers.Simple)
            {
                if (!File.Exists(plan.Full("test/helpers/fake_adapter.dart"))) create("test/helpers/fake_adapter.dart", render("fake_adapter"));
                var sample = Shorten(response ?? new Dictionary<string, object>());
                vars["method"] = method; vars["path"] = Dart.Str(testPath.ToString()); vars["response"] = Dart.Literal(sample, null);
                Func<Param, string> argument = p => p.InPath ? "'1'" : Dart.Literal(p.Field.Kind == "string" && !(p.Field.Sample is string) ? "a" : p.Field.Sample, null);
                var needed = all.Where(p => p.Default == null && !(p.InQuery && p.Field.Nullable)).ToList();
                vars["args"] = hasParams ? "const " + Action + "Params(" + string.Join(", ", needed.Select(p => p.Field.Name + ": " + argument(p))) + ")" : "";
                vars["RemoteClass"] = layers.RemoteClass; vars["ImplClass"] = layers.ImplClass;
                vars["remoteImport"] = own + layers.Remote.Substring(dirOf.Length); vars["implImport"] = own + layers.Impl.Substring(dirOf.Length);
                vars["paramsImport"] = hasParams ? "import '" + own + "domain/entities/" + action_ + "_params.dart';" : "";
                vars["entityImport"] = data != null && data.IsClass ? "import '" + imports[0] + "';" : "";
                var checks = new List<string>();
                if (queries.Any(p => p.Default != null)) checks.Add("expect(sent.queryParameters, {" + string.Join(", ", queries.Where(p => p.Default != null).Select(p => Dart.Str(p.Key) + ": " + p.Default)) + "});");
                if (body != null && c.BodyType != "multipart") checks.Add("expect(sent.data, " + Dart.Literal(body, v => v is FieldRef ? argument(all.First(p => p.Field == ((FieldRef)v).Field)) : null) + ");");
                if (data != null)
                {
                    var value = Analyzer.Get(sample, dataPath);
                    if (list) checks.Add("expect(value, hasLength(" + (data.Kind == "objects" ? ((object[])value).Count(x => x != null) : ((object[])value).Count(x => x != null)) + "));");
                    var first = data.Kind == "objects" ? ((object[])value).FirstOrDefault(x => x != null) : value;
                    var known = data.IsClass ? data.Fields.FirstOrDefault(f => (f.Kind == "string" || f.Kind == "int") && Analyzer.Get(first, new[] { f.Key }) is string == (f.Kind == "string") && Analyzer.Get(first, new[] { f.Key }) != null) : null;
                    if (known != null) checks.Add("expect(value" + (list ? ".first" : "") + "." + known.Name + ", " + Dart.Literal(Analyzer.Get(first, new[] { known.Key }), null) + ");");
                    if (checks.Any(x => x.Contains("(value"))) flags.Add("value");
                }
                vars["checks"] = Lines(4, checks);
                create("test/features/" + feature + "/" + action_ + "_test.dart", render("test"));
            }
            else plan.Notes.Add(Lang.T("لا أكتب اختبارًا هنا، لأن طبقات الميزة ") + feature + Lang.T(" مبنية بشكل خاص."));

            foreach (var p in windows.Where(plan.Changed.ContainsKey)) plan.Changed[p] = plan.Changed[p].Replace("\n", "\r\n");
            plan.Summary = Summary(plan, method, url, action, all, data, dataPath, withPage, c.PageTitle);
            return plan;
        }

        static string Summary(FeaturePlan plan, string method, string url, string action, List<Param> all, Shape data, List<string> dataPath, bool page, string title)
        {
            const string ltr = "\u200E", end = "\u200E";
            var s = new StringBuilder();
            s.AppendLine(Lang.T("الطلب: ") + ltr + method + " " + url + end);
            s.AppendLine(Lang.T("الدالة: ") + ltr + action + end + Lang.T("، وترجع ") + (data == null ? Lang.T("نجاح أو فشل بلا بيانات") : ltr + data.Type("") + end));
            if (all.Count > 0) s.AppendLine(Lang.T("المدخلات: ") + ltr + string.Join(", ", all.Select(p => p.Field.Name + ": " + p.Field.DartType)) + end);
            if (data != null)
            {
                s.AppendLine(Lang.T("مكان البيانات في الرد: ") + (dataPath.Count == 0 ? Lang.T("الرد كله") : ltr + string.Join(".", dataPath) + end));
                if (data.IsClass) s.AppendLine(Lang.T("حقول ") + ltr + data.ClassName + end + ": " + ltr + string.Join(", ", data.Fields.Select(f => f.Name + ": " + f.FieldType)) + end);
            }
            s.AppendLine(Lang.T("الصفحة: ") + (!page ? Lang.T("بلا صفحة") : method == "GET" ? (data.IsList ? Lang.T("قائمة") : Lang.T("تفاصيل")) + Lang.T(" مع تحميل وخطأ وإعادة محاولة") : Lang.T("نموذج إدخال مع تحقق ورسالة نجاح")));
            s.Append(Lang.T("الملفات: ") + plan.Created.Count + Lang.T(" جديدة، و") + plan.Changed.Count + Lang.T(" تُعدَّل"));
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
        static bool Exists(FeaturePlan plan, string dir, Shape s) { return File.Exists(plan.Full(EntityFile(dir, s))) || File.Exists(plan.Full(ModelFile(dir, s))) || s.Fields.Where(f => f.IsClass).Any(f => Exists(plan, dir, f)); }

        /// <summary>True when the feature already has these classes with at least these fields.</summary>
        static bool Same(FeaturePlan plan, string dir, Shape s)
        {
            string entity = plan.Full(EntityFile(dir, s)), model = plan.Full(ModelFile(dir, s));
            if (!File.Exists(entity) || !File.Exists(model) || !File.ReadAllText(model).Contains(s.ClassName + "Model.fromJson(")) return false;
            var fields = Regex.Matches(File.ReadAllText(entity), @"^\s*final\s+(.+?)\s+(\w+);", RegexOptions.Multiline).Cast<Match>().ToLookup(m => m.Groups[2].Value, m => m.Groups[1].Value);
            return s.Fields.All(f => fields.Contains(f.Name) && (f.Unknown || fields[f.Name].First() == f.FieldType) && (!f.IsClass || Same(plan, dir, f)));
        }

        static void WriteClasses(Shape s, string dir, string pkg, Action<string, string> create)
        {
            var package = "package:" + pkg + "/" + dir.Substring(4);
            var inner = s.Fields.Where(f => f.IsClass).ToList();
            var b = new StringBuilder();
            foreach (var f in inner) b.AppendLine("import '" + package + "domain/entities/" + Snake(f.ClassName) + ".dart';");
            if (inner.Count > 0) b.AppendLine();
            b.Append("class " + s.ClassName + " {\n  const " + s.ClassName + "({\n" + Lines(4, s.Fields.Select(f => "this." + f.Name + (f.IsList ? " = const []" : "") + ",")) + "\n  });\n\n" + Lines(2, s.Fields.Select(f => "final " + f.FieldType + " " + f.Name + ";")) + "\n}");
            create(EntityFile(dir, s), b.ToString().Replace("\r", ""));
            b.Clear();
            b.AppendLine("import 'package:" + pkg + "/core/utils/json_reader.dart';");
            foreach (var f in inner) b.AppendLine("import '" + package + "data/models/" + Snake(f.ClassName) + "_model.dart';");
            b.AppendLine("import '" + package + "domain/entities/" + Snake(s.ClassName) + ".dart';");
            b.Append("\nclass " + s.ClassName + "Model extends " + s.ClassName + " {\n  const " + s.ClassName + "Model({\n" + Lines(4, s.Fields.Select(f => "super." + f.Name + ",")) + "\n  });\n\n  factory " + s.ClassName + "Model.fromJson(Map<String, dynamic> json) => " + s.ClassName + "Model(\n" +
                Lines(4, s.Fields.Select(f => f.Name + ": " + f.Read("json[" + Dart.Str(f.Key) + "]") + ",")) + "\n  );\n}");
            var model = b.ToString().Replace("\r", "");
            if (!Regex.IsMatch(model, @"\bread\w+\(")) model = model.Substring(model.IndexOf('\n') + 1);
            create(ModelFile(dir, s), model);
            foreach (var f in inner) WriteClasses(f, dir, pkg, create);
        }

        static void Unknown(Shape s, List<string> names) { foreach (var f in s.Fields) { if (f.Unknown) names.Add(f.Name); Unknown(f, names); } }

        // ---- Existing layers ----

        class Layers { public string Name, Contract, ContractClass, Impl, ImplClass, RemoteField, Remote, RemoteClass, DioField; /* created by this tool */ public bool Simple; }

        static Layers FindLayers(FeaturePlan plan, string dir, Func<string, string> read)
        {
            Func<string, List<string>> files = sub => Directory.Exists(plan.Full(dir + sub)) ? Directory.GetFiles(plan.Full(dir + sub), "*.dart", SearchOption.AllDirectories).Select(f => f.Substring(plan.Root.Length + 1).Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).ToList() : new List<string>();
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

        // ---- Pages ----

        static string LoadPage(Shape data, List<Param> all, Dictionary<string, string> vars, HashSet<string> flags, Action<string, string> text, string language)
        {
            if (data.IsList)
            {
                text("noData", language == "ar" ? "لا توجد بيانات" : "Nothing here yet");
                Func<Shape, string> show = f => "Text(" + (f.Kind == "string" ? "item." + f.Name + " ?? ''" : "'${item." + f.Name + " ?? ''}'") + ")";
                if (data.Kind == "values") { vars["tile"] = "Text(" + (data.ItemKind == "string" ? "item" : "'$item'") + ")"; vars["subtitle"] = ""; return "list_page"; }
                var scalars = data.Fields.Where(f => f.IsScalar).ToList();
                Func<string, Shape, Shape> pick = (names, not) => names.Split(' ').Select(n => scalars.FirstOrDefault(f => f != not && Analyzer.Norm(f.Key) == n)).FirstOrDefault(f => f != null);
                var title = pick("title name fullname label username subject email code", null) ?? scalars.FirstOrDefault(f => f.Kind == "string") ?? scalars.FirstOrDefault();
                var second = pick("description subtitle body summary price amount total status email phone date createdat", title);
                vars["tile"] = title == null ? "Text('${index + 1}')" : show(title);
                vars["subtitle"] = second == null ? "" : "                      subtitle: " + show(second) + ",";
                if (title != null || second != null) flags.Add("item");
                return "list_page";
            }
            var rows = new List<string>();
            foreach (var f in data.Fields.Where(f => f.IsScalar))
            {
                var name = "field" + Pascal(f.Name);
                text(name, f.Label);
                rows.AddRange(new[] { "ListTile(", "  title: const Text(AppStrings." + name + "),", "  subtitle: Text(" + (f.Kind == "string" ? "data." + f.Name + " ?? '-'" : "'${data." + f.Name + " ?? '-'}'") + "),", ")," });
            }
            if (rows.Count == 0 && !data.IsClass) rows.Add("ListTile(title: Text('$data')),");
            if (rows.Count > 0) flags.Add("rows");
            vars["rows"] = Lines(16, rows);
            return "details_page";
        }

        static string FormPage(List<Param> all, Dictionary<string, string> vars, HashSet<string> flags, Action<string, string> text, string language, FeaturePlan plan)
        {
            text("save", language == "ar" ? "حفظ" : "Save");
            text("saved", language == "ar" ? "تم الحفظ" : "Saved");
            var fields = all.Where(p => !p.InPath && !p.InQuery).Select(p => p.Field).ToList();
            var lists = fields.Where(f => f.Kind == "list").ToList();
            var inputs = fields.Except(lists).ToList();
            var typed = inputs.Where(f => f.Kind != "bool").ToList();
            if (lists.Count > 0) plan.Notes.Add(Lang.T("هذه الحقول قوائم أو كائنات، فترسلها الصفحة فارغة حتى تضيف لها مدخلًا: ") + string.Join(Lang.T("، "), lists.Select(f => f.Name)) + ".");
            if (typed.Any(f => !f.Nullable || f.Kind != "string")) flags.Add("validators");
            var path = all.Where(p => p.InPath).ToList();
            vars["pageArgs"] = string.Concat(path.Select(p => "required this." + p.Field.Name + ", "));
            vars["pageFields"] = Lines(2, path.Select(p => "final String " + p.Field.Name + ";"));
            vars["state"] = Lines(2, inputs.Select(f => f.Kind == "bool" ? "bool _" + f.Name + " = " + (true.Equals(f.Sample) ? "true" : "false") + ";" : "final _" + f.Name + " = TextEditingController();"));
            if (typed.Count > 0) flags.Add("dispose");
            vars["dispose"] = Lines(4, typed.Select(f => "_" + f.Name + ".dispose();"));
            var args = path.Select(p => p.Field.Name + ": widget." + p.Field.Name + ",").Concat(fields.Select(f =>
                f.Kind != "list" ? f.Name + ": " + Generator.Read(f) + "," : "// Add an input for this value.\n        " + f.Name + ": const " + (f.ListType.StartsWith("Map") ? "{}" : "[]") + ",")).ToList();
            vars["submit"] = all.Count == 0 ? "" : args.Count == 0 ? "const " + vars["Action"] + "Params()" : "\n      " + vars["Action"] + "Params(\n" + Lines(8, args) + "\n      ),\n    ";
            var w = new List<string>();
            foreach (var f in inputs)
            {
                text(f.LabelConst, f.Label);
                if (f.Kind == "bool") w.AddRange(new[] { "SwitchListTile(", "  title: const Text(AppStrings." + f.LabelConst + "),", "  contentPadding: EdgeInsets.zero,", "  value: _" + f.Name + ",", "  onChanged: (value) => setState(() => _" + f.Name + " = value),", ")," });
                else
                {
                    w.AddRange(new[] { "TextFormField(", "  controller: _" + f.Name + ",", "  decoration: const InputDecoration(", "    labelText: AppStrings." + f.LabelConst + ",", "    border: OutlineInputBorder(),", "  )," });
                    if (f.Password) w.Add("  obscureText: true,");
                    var keyboard = f.Email ? "TextInputType.emailAddress" : f.Phone ? "TextInputType.phone" : f.Kind == "int" ? "TextInputType.number" : f.Kind == "double" ? "const TextInputType.numberWithOptions(decimal: true)" : null;
                    if (keyboard != null) w.Add("  keyboardType: " + keyboard + ",");
                    if (!f.Nullable) w.Add("  validator: Validators." + (f.Email ? "email" : f.Kind == "int" ? "integer" : f.Kind == "double" ? "decimal" : "required") + ",");
                    w.Add("  textInputAction: TextInputAction." + (f == typed.Last() ? "done" : "next") + ",");
                    if (f == typed.Last()) w.Add("  onFieldSubmitted: (_) => _submit(),");
                    w.Add("),");
                }
                w.Add("const SizedBox(height: 16),");
            }
            vars["fields"] = Lines(16, w);
            return "form_page";
        }
    }
}
