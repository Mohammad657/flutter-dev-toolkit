using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace FlutterAuthGen
{
    /// <summary>
    /// The pages are written once, for Cubit. This turns them into pages for Bloc or Riverpod. The classes that hold the state have a template for each style.
    /// </summary>
    static class StateStyle
    {
        public static readonly string[] All = { "cubit", "bloc", "riverpod" };

        public static string Folder(string style) { return style == "riverpod" ? "providers" : style; }
        public static string File(string style) { return style == "riverpod" ? "provider" : style; }
        public static string Holder(string style) { return style == "riverpod" ? "Notifier" : style == "bloc" ? "Bloc" : "Cubit"; }

        /// <summary>The path of a file or an import.</summary>
        public static string Path(string text, string style) { return style == "cubit" ? text : Regex.Replace(text, @"presentation/cubit/(\w+?)(_cubit)?\.dart", m => "presentation/" + Folder(style) + "/" + m.Groups[1].Value + (m.Groups[2].Success ? "_" + File(style) : "") + ".dart"); }

        /// <summary>families: classes with one provider for each value, and the Dart code of that value.</summary>
        public static string Convert(string code, string style, Dictionary<string, string> families = null)
        {
            if (style == "cubit") return code;
            code = Path(code, style);
            if (style == "bloc") return Regex.Replace(Regex.Replace(code, @"\b(\w+)Cubit\b", "$1Bloc"), @"\bcubit\b", "bloc");

            var state = code.Contains("flutter_bloc.dart"); if (!state && !Regex.IsMatch(code, @"\bBloc|Cubit\b")) return code;
            Func<string, string> provider = name => char.ToLowerInvariant(name[0]) + name.Substring(1) + "Provider" + (families != null && families.ContainsKey(name) ? "(" + families[name] + ")" : "");
            var listeners = new List<string>();
            // The outer ones first. What they contain is found in the next rounds.
            for (Match m; (m = Regex.Match(code, @"\b(BlocBuilder|BlocConsumer|BlocListener|BlocProvider|MultiBlocProvider)\b(?:<(\w+)Cubit\b)?")).Success;)
            {
                var kind = m.Groups[1].Value; var open = code.IndexOf('(', m.Index); var close = DartCode.Close(code, open); var args = Arguments(code.Substring(open + 1, close - open - 1)); var p = m.Groups[2].Success ? provider(m.Groups[2].Value) : "";
                if (args.ContainsKey("listener")) listeners.Add("ref.listen(" + p + ", " + Regex.Replace(args["listener"], @"\A\(context, state\)", "(_, state)") + ");");
                string now;
                if (!args.ContainsKey("builder")) now = args["child"];
                else
                {
                    var b = args["builder"].Substring("(context, state)".Length).TrimStart(); var watch = "final state = ref.watch(" + p + ");\n";
                    now = "Consumer(\nbuilder: (context, ref, _) {\n" + watch + (b.StartsWith("=>") ? "return " + b.Substring(2).Trim() + ";\n}" : b.Substring(1)) + ",\n)";
                }
                code = code.Substring(0, m.Index) + now + code.Substring(close + 1);
            }
            code = Regex.Replace(code, @"\bcontext\s*\.read<(\w+)Cubit>\(\)(\s*\.load\((?:widget\.)?params\))?", m => "ref.read(" + provider(m.Groups[1].Value) + ".notifier)" + (m.Groups[2].Success ? ".load()" : ""));
            code = Regex.Replace(code, @"\bcubit\b", "notifier");
            if (Regex.IsMatch(code, @"\bref\."))
            {
                code = code.Replace("extends StatelessWidget", "extends ConsumerWidget").Replace("extends StatefulWidget", "extends ConsumerStatefulWidget");
                code = Regex.Replace(code, @"\bState<(\w+Page)>", "ConsumerState<$1>");
                if (code.Contains("extends ConsumerWidget")) code = code.Replace("Widget build(BuildContext context) {", "Widget build(BuildContext context, WidgetRef ref) {");
            }
            if (listeners.Count > 0) { var at = Regex.Match(code, @"Widget build\([^)]*\) \{\n"); code = code.Insert(at.Index + at.Length, string.Join("\n", listeners) + "\n"); }
            // Only what is still used
            code = Regex.Replace(code, @"import '[^']*/(?:domain/entities/(\w+)|core/presentation/(paged_state))\.dart';\n", m => Regex.IsMatch(code, @"\b" + Regex.Replace(m.Groups[1].Value + m.Groups[2].Value, "(?:^|_)([a-z0-9])", x => x.Groups[1].Value.ToUpperInvariant()) + @"\b") ? m.Value : "");
            code = Regex.Replace(code, @"import '[^']*/presentation/providers/(\w+)_provider\.dart';\n", m => Regex.IsMatch(code, @"\b" + Regex.Replace(m.Groups[1].Value, "_([a-z0-9])", x => x.Groups[1].Value.ToUpperInvariant()) + @"Provider\b") ? m.Value : "");
            return Regex.Replace(code, "import 'package:flutter_bloc/flutter_bloc.dart';\n", Regex.IsMatch(code, @"\bConsumer|WidgetRef") ? "import 'package:flutter_riverpod/flutter_riverpod.dart';\n" : "");
        }

        /// <summary>The named arguments of a call.</summary>
        static Dictionary<string, string> Arguments(string text)
        {
            var result = new Dictionary<string, string>(); var start = 0;
            // One more bracket at the end, so that the search for it steps over strings and brackets inside.
            for (var i = 0; i <= text.Length; i++)
            {
                if (i < text.Length && "([{".IndexOf(text[i]) >= 0) { i = DartCode.Close(text, i); continue; }
                if (i < text.Length && text[i] == '\'') { for (i++; i < text.Length && text[i] != '\''; i++) if (text[i] == '\\') i++; continue; }
                if (i < text.Length && text[i] != ',') continue;
                // A comma between type arguments is not the end: Map<String, int>
                var part = text.Substring(start, i - start); if (i < text.Length && part.Count(c => c == '<') > part.Replace("=>", "").Count(c => c == '>')) continue;
                var m = Regex.Match(part, @"\A\s*(\w+):\s*([\s\S]*?)\s*\z"); if (m.Success) result[m.Groups[1].Value] = m.Groups[2].Value; start = i + 1;
            }
            return result;
        }
    }
}
