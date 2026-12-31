using System;
using System.Text.RegularExpressions;

namespace FlutterAuthGen
{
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
}
