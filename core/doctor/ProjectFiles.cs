using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ProjectDoctor
{
    /// <summary>One value of the project and where it is written. Value is null when the file has something that cannot be read without running it.</summary>
    public class Setting
    {
        public string Value, Raw = "", File = ""; public int Line;
        /// <summary>The name in the Gradle extension of Flutter when the project leaves the value to Flutter, such as compileSdkVersion.</summary>
        public string FromFlutter;
        public string Place => File.Length == 0 ? "" : File + (Line > 0 ? ":" + Line : "");
    }

    /// <summary>A text file of the project. Files are only ever read.</summary>
    public class TextFile
    {
        public readonly string Name, Text;
        public TextFile(string name, string text) { Name = name; Text = text.Replace("\r\n", "\n").Replace('\r', '\n').TrimStart('\uFEFF'); }
        public int LineAt(int index) { return Text.AsSpan(0, index).Count('\n') + 1; }
        public Setting At(int index, string raw, string value = null) { return new Setting { Raw = raw, Value = value, File = Name, Line = LineAt(index) }; }
    }

    public static class Properties
    {
        /// <summary>The format of java.util.Properties: escapes, comments, and lines that go on after a backslash.</summary>
        public static Dictionary<string, Setting> Parse(TextFile f)
        {
            var result = new Dictionary<string, Setting>();
            var lines = f.Text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var first = i + 1; var line = lines[i].TrimStart();
                if (line.Length == 0 || line[0] == '#' || line[0] == '!') continue;
                while (Regex.Match(line, @"\\*$").Length % 2 == 1) { line = line.Substring(0, line.Length - 1); if (++i >= lines.Length) break; line += lines[i].TrimStart(); }
                var at = 0;
                while (at < line.Length && line[at] != '=' && line[at] != ':' && !char.IsWhiteSpace(line[at])) at += line[at] == '\\' ? 2 : 1;
                at = Math.Min(at, line.Length);
                var value = Regex.Replace(line.Substring(at), @"^\s*[=:]?\s*", "");
                result[Unescape(line.Substring(0, at))] = new Setting { Value = Unescape(value).TrimEnd(), Raw = value, File = f.Name, Line = first };
            }
            return result;
        }

        static string Unescape(string s)
        {
            return Regex.Replace(s, @"\\(u[0-9a-fA-F]{4}|.)", m =>
            {
                var c = m.Groups[1].Value;
                return c.Length == 5 ? ((char)Convert.ToInt32(c.Substring(1), 16)).ToString() : c == "n" ? "\n" : c == "t" ? "\t" : c == "r" ? "\r" : c == "f" ? "\f" : c;
            });
        }
    }

    /// <summary>The part of YAML that pubspec files use for maps. Lists and long texts are skipped. Keys are joined with "/".</summary>
    public static class Yaml
    {
        public static Dictionary<string, Setting> Parse(TextFile f)
        {
            var result = new Dictionary<string, Setting>();
            var stack = new List<(int Indent, string Key)>();
            var lines = f.Text.Split('\n'); var skip = -1;
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i]; var body = line.TrimStart(' ');
                if (body.Trim().Length == 0 || body[0] == '#') continue;
                var indent = line.Length - body.Length;
                if (skip >= 0) { if (indent > skip) continue; skip = -1; }
                if (body[0] == '\t') throw new FormatException(f.Name + ":" + (i + 1) + "  " + Lang.T("لا يقبل YAML علامة Tab في بداية السطر."));
                if (body.StartsWith("- ") || body == "-" || body.StartsWith("---") || body.StartsWith("...")) { if (body[0] == '-' && !body.StartsWith("---")) skip = indent; continue; }
                var m = Regex.Match(body, "^(\"[^\"]*\"|'[^']*'|[^:#]+?)\\s*:(?:\\s+(.*))?$");
                if (!m.Success) throw new FormatException(f.Name + ":" + (i + 1) + "  " + Lang.T("سطر غير مفهوم في ملف YAML: ") + body.Trim());
                while (stack.Count > 0 && stack[^1].Indent >= indent) stack.RemoveAt(stack.Count - 1);
                stack.Add((indent, Plain(m.Groups[1].Value)));
                var path = string.Join("/", stack.Select(s => s.Key)); var raw = m.Groups[2].Value.Trim();
                if (Regex.IsMatch(raw, @"^[|>][+-]?\d?$")) { skip = indent; continue; }
                var flow = Regex.Match(raw, @"^\{(.*)\}\s*(#.*)?$");
                if (flow.Success) foreach (var part in flow.Groups[1].Value.Split(','))
                    {
                        var kv = part.Split(':', 2);
                        if (kv.Length == 2) result[path + "/" + Plain(kv[0].Trim())] = new Setting { Value = Plain(kv[1].Trim()), Raw = kv[1].Trim(), File = f.Name, Line = i + 1 };
                    }
                result[path] = new Setting { Value = flow.Success ? "" : Plain(raw), Raw = raw, File = f.Name, Line = i + 1 };
            }
            return result;
        }

        static string Plain(string s)
        {
            if (s.Length > 0 && (s[0] == '"' || s[0] == '\'')) { var end = s.IndexOf(s[0], 1); if (end > 0) return s.Substring(1, end - 1); }
            return Regex.Replace(s, @"(^|\s+)#.*$", "").Trim();
        }
    }

    /// <summary>gradle/libs.versions.toml.</summary>
    public class Catalog
    {
        readonly Dictionary<string, Setting> versions = new(), plugins = new(), libraries = new();
        readonly Dictionary<string, string> pluginIds = new(), modules = new();
        static string Key(string s) { return s.Replace('-', '.').Replace('_', '.').ToLowerInvariant(); }

        public static Catalog Parse(TextFile f)
        {
            var c = new Catalog(); var section = ""; var lines = f.Text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var first = i + 1; var line = Clean(lines[i]);
                var head = Regex.Match(line, @"^\[([\w-]+)\]$");
                if (head.Success) { section = head.Groups[1].Value; continue; }
                var m = Regex.Match(line, "^\"?([\\w.-]+)\"?\\s*=\\s*(.+)$");
                if (!m.Success) continue;
                var value = m.Groups[2].Value;
                while (value.Count(x => x == '{') > value.Count(x => x == '}') && i + 1 < lines.Length) value += " " + Clean(lines[++i]);
                string Field(string name) { var x = Regex.Match(value, "(?:^|[{,\\s])" + Regex.Escape(name) + "\\s*=\\s*\"([^\"]*)\""); return x.Success ? x.Groups[1].Value : null; }
                var text = Regex.Match(value, "^\"([^\"]*)\"$"); var key = Key(m.Groups[1].Value);
                var s = new Setting { Raw = value, File = f.Name, Line = first };
                if (section == "versions") { s.Value = text.Success ? text.Groups[1].Value : Field("strictly") ?? Field("require") ?? Field("prefer"); c.versions[key] = s; continue; }
                if (section != "plugins" && section != "libraries") continue;
                string id;
                if (text.Success)
                {
                    var at = text.Groups[1].Value.LastIndexOf(':');
                    if (at < 0) continue;
                    id = text.Groups[1].Value.Substring(0, at); s.Value = text.Groups[1].Value.Substring(at + 1);
                }
                else
                {
                    id = section == "plugins" ? Field("id") : Field("module") ?? Field("group") + ":" + Field("name");
                    s.Value = Field("version"); s.Raw = Field("version.ref") ?? s.Raw;
                    if (s.Value == null && Field("version.ref") != null) c.refs.Add((s, Key(Field("version.ref"))));
                }
                (section == "plugins" ? c.pluginIds : c.modules)[key] = id;
                (section == "plugins" ? c.plugins : c.libraries)[key] = s;
            }
            foreach (var (s, name) in c.refs) if (c.versions.TryGetValue(name, out var v)) { s.Value = v.Value; s.Line = v.Line; }
            return c;
        }
        readonly List<(Setting, string)> refs = new();
        static string Clean(string line) { return Regex.Replace(line, "^((?:[^\"#]|\"[^\"]*\")*)#.*$", "$1").Trim(); }

        public Setting Version(string accessor) { return versions.GetValueOrDefault(Key(accessor)); }
        public Setting Plugin(string accessor, string id) { return pluginIds.GetValueOrDefault(Key(accessor)) == id ? plugins[Key(accessor)] : null; }
        public Setting Library(string accessor, string module) { return modules.GetValueOrDefault(Key(accessor)) == module ? libraries[Key(accessor)] : null; }
    }

    /// <summary>
    /// Reads the plain settings of Gradle files in Groovy and Kotlin. These files are programs, so a value that is
    /// computed cannot be known without running Gradle, and stays without a value.
    /// </summary>
    public class Gradle
    {
        readonly List<TextFile> files = new();
        readonly Dictionary<string, Setting> variables = new();
        readonly Dictionary<string, Setting> properties, local;
        readonly Catalog catalog;

        public Gradle(IEnumerable<TextFile> sources, Dictionary<string, Setting> properties, Dictionary<string, Setting> local, Catalog catalog)
        {
            this.properties = properties; this.local = local; this.catalog = catalog;
            foreach (var f in sources.Where(f => f != null)) files.Add(new TextFile(f.Name, WithoutComments(f.Text)));
            foreach (var f in files)
            {
                foreach (Match m in Regex.Matches(f.Text, "(?m)(?:^|[\\s{;.])(?<n>[A-Za-z_]\\w*)(?:\\s*:\\s*\\w+)?\\s*=\\s*(?<v>'[^'\\n]*'|\"[^\"\\n]*\"|\\d+)(?=\\s*(?:[;}]|$))")) Add(f, m);
                foreach (Match m in Regex.Matches(f.Text, "\\bval\\s+(?<n>\\w+)\\s+by\\s+extra\\s*\\(\\s*(?<v>[^)\\n]+)\\)")) Add(f, m);
                foreach (Match m in Regex.Matches(f.Text, "\\bextra\\s*\\[\\s*[\"'](?<n>\\w+)[\"']\\s*\\]\\s*=\\s*(?<v>'[^'\\n]*'|\"[^\"\\n]*\"|\\d+)")) Add(f, m);
                foreach (Match m in Regex.Matches(f.Text, "\\b(?:extra\\.)?set\\s*\\(\\s*[\"'](?<n>\\w+)[\"']\\s*,\\s*(?<v>'[^'\\n]*'|\"[^\"\\n]*\"|\\d+)\\s*\\)")) Add(f, m);
            }
        }

        void Add(TextFile f, Match m)
        {
            var name = m.Groups["n"].Value; var s = f.At(m.Groups["v"].Index, m.Groups["v"].Value);
            // Two different values: which one counts depends on the order in which Gradle runs the files.
            if (variables.TryGetValue(name, out var old) && old.Raw != s.Raw) s.Raw = "";
            variables[name] = s;
        }

        /// <summary>Comments become spaces, so that every position and line stays the same.</summary>
        public static string WithoutComments(string s)
        {
            var b = new StringBuilder(s); var i = 0;
            void Blank(int from, int to) { for (var k = from; k < to; k++) if (b[k] != '\n') b[k] = ' '; }
            while (i < s.Length)
            {
                var c = s[i];
                if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') { var end = s.IndexOf('\n', i); if (end < 0) end = s.Length; Blank(i, end); i = end; }
                else if (c == '/' && i + 1 < s.Length && s[i + 1] == '*') { var end = s.IndexOf("*/", i + 2, StringComparison.Ordinal); end = end < 0 ? s.Length : end + 2; Blank(i, end); i = end; }
                else if (c == '"' || c == '\'')
                {
                    var quote = string.CompareOrdinal(s, i, new string(c, 3), 0, 3) == 0 ? new string(c, 3) : c.ToString();
                    i += quote.Length;
                    while (i < s.Length && string.CompareOrdinal(s, i, quote, 0, quote.Length) != 0 && !(quote.Length == 1 && s[i] == '\n')) i += s[i] == '\\' ? 2 : 1;
                    i = Math.Min(s.Length, i + (i < s.Length && s[i] == '\n' ? 0 : quote.Length));
                }
                else i++;
            }
            return b.ToString();
        }

        // ---- Values ----

        Setting Resolve(TextFile f, int index, string raw, int depth = 0)
        {
            var s = f.At(index, raw);
            var e = raw.Trim();
            while (true)
            {
                var short_ = Regex.Replace(e, @"\s*(\.(toInteger|toInt|toString|trim|get)\(\)|\s+as\s+(Integer|int|Int|String))$", "");
                short_ = Regex.Replace(short_, @"^(?:Integer\.(?:parseInt|valueOf)|Integer|JavaVersion\.toVersion)\((.*)\)$", "$1").Trim();
                if (short_ == e) break;
                e = short_;
            }
            if (depth > 8) return s;
            var text = Regex.Match(e, "^(['\"])((?:(?!\\1).)*)\\1$");
            if (text.Success)
            {
                var only = text.Groups[1].Value == "\"" ? Regex.Match(text.Groups[2].Value, @"^\$(?:\{([^}]+)\}|([A-Za-z_][\w.]*))$") : Match.Empty;
                if (only.Success) return Copy(Resolve(f, index, only.Groups[1].Value + only.Groups[2].Value, depth + 1), s);
                var ok = true;
                var value = text.Groups[2].Value;
                if (text.Groups[1].Value == "\"") value = Regex.Replace(value, @"\$\{([^}]+)\}|\$([A-Za-z_][\w.]*)", m => { var v = Resolve(f, index, m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value, depth + 1); if (v.Value == null) ok = false; return v.Value; });
                s.Value = ok ? value : null;
                return s;
            }
            if (Regex.IsMatch(e, @"^\d+(\.\d+)*$")) { s.Value = e; return s; }
            var java = Regex.Match(e, @"^(?:JavaVersion\.)?VERSION_(?:1_)?(\d+)$|^(?:[\w.]*\.)?JvmTarget\.JVM_(?:1_)?(\d+)$");
            if (java.Success) { s.Value = java.Groups[1].Value + java.Groups[2].Value; return s; }
            var flutter = Regex.Match(e, @"^(?:project\.)?flutter\.(\w+)$");
            if (flutter.Success) { s.FromFlutter = flutter.Groups[1].Value; return s; }
            var fromCatalog = Regex.Match(e, @"^libs\.versions\.([\w.]+?)(\.asProvider\(\))?$");
            if (fromCatalog.Success) return Copy(catalog?.Version(fromCatalog.Groups[1].Value), s);
            var property = Regex.Match(e, "^\\w*[pP]roperties\\.getProperty\\(\\s*['\"]([^'\"]+)['\"]\\s*\\)$");
            if (property.Success) return Copy(local.GetValueOrDefault(property.Groups[1].Value), s);
            var name = Regex.Match(e, "^(?:(?:rootProject|project)\\.)?(?:ext\\.|extra\\.)?(?:(?:findProperty|property)\\(\\s*['\"](?<n>[\\w.]+)['\"]\\s*\\)|(?:extra|ext|rootProject\\.extra)?\\[\\s*['\"](?<n>\\w+)['\"]\\s*\\]|(?<n>[A-Za-z_]\\w*))(?:!!)?$");
            if (!name.Success) return s;
            var n = name.Groups["n"].Value;
            if (variables.TryGetValue(n, out var v) && v.Raw.Length > 0) return Copy(Resolve(files.First(x => x.Name == v.File), 0, v.Raw, depth + 1), s, v);
            return Copy(variables.ContainsKey(n) ? null : properties.GetValueOrDefault(n), s);
        }

        static Setting Copy(Setting from, Setting to, Setting place = null)
        {
            if (from == null) return to;
            to.Value = from.Value; to.FromFlutter = from.FromFlutter;
            if (from.Value != null) { to.File = (place ?? from).File; to.Line = (place ?? from).Line; }
            return to;
        }

        /// <summary>The first setting with one of these names, for example "compileSdk = 36" or "compileSdkVersion 36". Null when it is not there.</summary>
        public Setting Find(string file, string block, params string[] names)
        {
            foreach (var f in files.Where(f => file == null || f.Name.Contains(file)))
            {
                var (from, to) = block == null ? (0, f.Text.Length) : Block(f.Text, block);
                foreach (Match m in Regex.Matches(f.Text, @"(?<=^|[\s{;]|\bandroid\.|\bdefaultConfig\.)(?<!\b(?:def|val|var)\s+)(?:" + string.Join("|", names) + @")(?=[\s=(])[ \t]*(=|\()?[ \t]*", RegexOptions.Multiline))
                {
                    if (m.Index < from || m.Index >= to) continue;
                    var at = m.Index + m.Length; var raw = Expression(f.Text, at, m.Groups[1].Value == "(");
                    if (raw.Length > 0) return Resolve(f, at, raw);
                }
            }
            return null;
        }

        /// <summary>compileSdk { version = release(36) { minorApiLevel = 1 } }, the newer form of Android Gradle Plugin.</summary>
        public Setting FindRelease(string file, string block)
        {
            foreach (var f in files.Where(f => f.Name.Contains(file)))
            {
                var (from, to) = Block(f.Text, block);
                if (from == to) continue;
                var body = f.Text.Substring(from, to - from);
                var m = Regex.Match(body, @"\brelease\s*\(\s*([^)\s]+)\s*\)");
                if (!m.Success) return f.At(from, body.Trim());
                var major = Resolve(f, from + m.Index, m.Groups[1].Value);
                var minor = Regex.Match(body, @"\bminorApiLevel\s*=\s*(\d+)");
                if (major.Value != null && minor.Success && minor.Groups[1].Value != "0") major.Value += "." + minor.Groups[1].Value;
                return major;
            }
            return null;
        }

        /// <summary>Where the content of "name { ... }" is. Both numbers are equal when there is no such block.</summary>
        static (int, int) Block(string s, string name)
        {
            var m = Regex.Match(s, @"(?<![\w.])" + name + @"\s*\{");
            if (!m.Success) return (0, 0);
            var depth = 1; var i = m.Index + m.Length;
            for (; i < s.Length && depth > 0; i++) depth += s[i] == '{' ? 1 : s[i] == '}' ? -1 : 0;
            return (m.Index + m.Length, depth == 0 ? i - 1 : s.Length);
        }

        static string Expression(string s, int at, bool inBrackets)
        {
            var depth = 0; var i = at; var quote = '\0';
            for (; i < s.Length && s[i] != '\n'; i++)
            {
                var c = s[i];
                if (quote != '\0') { if (c == quote) quote = '\0'; continue; }
                if (c == '"' || c == '\'') quote = c;
                else if (c == '(' || c == '[' || c == '{') { if (c == '{' && depth == 0) break; depth++; }
                else if (c == ')' || c == ']' || c == '}') { if (depth == 0) break; depth--; }
                else if (c == ';' && depth == 0) break;
            }
            return s.Substring(at, i - at).Trim();
        }

        /// <summary>The version of a plugin from a plugins block, a version catalog or a buildscript classpath. Null when none of them names it.</summary>
        public Setting Plugin(string id, string shortKotlin, string module)
        {
            var ids = Regex.Escape(id);
            foreach (var f in files)
            {
                var pattern = "\\bid\\s*\\(?\\s*(['\"])" + ids + "\\1\\s*\\)?\\s*\\.?version\\s*\\(?\\s*(?<e>\"[^\"\\n]*\"|'[^'\\n]*'|[^\\s)]+(?:\\(\\))?)";
                if (shortKotlin != null) pattern += "|\\bkotlin\\s*\\(\\s*\"" + shortKotlin + "\"\\s*\\)\\s*\\.?version\\s*\\(?\\s*(?<e>\"[^\"\\n]*\"|[^\\s)]+(?:\\(\\))?)";
                var m = Regex.Match(f.Text, pattern);
                if (m.Success) return Resolve(f, m.Groups["e"].Index, m.Groups["e"].Value);
                m = Regex.Match(f.Text, "(['\"])" + Regex.Escape(module) + ":(?<e>[^'\"\\n]+)\\1");
                if (m.Success) return Resolve(f, m.Index, "\"" + m.Groups["e"].Value.Split('@')[0] + "\"");
                if (catalog == null) continue;
                foreach (Match a in Regex.Matches(f.Text, @"\blibs\.(plugins\.)?([\w.]+)"))
                {
                    var s = a.Groups[1].Success ? catalog.Plugin(a.Groups[2].Value, id) : catalog.Library(a.Groups[2].Value, module);
                    if (s != null) return s;
                }
            }
            return null;
        }

        public bool Has(string pattern) { return files.Any(f => Regex.IsMatch(f.Text, pattern)); }
        public Setting First(string pattern) { foreach (var f in files) { var m = Regex.Match(f.Text, pattern); if (m.Success) return Resolve(f, m.Groups[1].Index, m.Groups[1].Value); } return null; }
    }
}
