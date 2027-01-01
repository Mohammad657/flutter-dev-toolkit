using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Toolkit
{
    /// <summary>
    /// Arabic with names, paths and numbers inside. Direction marks around the foreign parts keep the full stop at the end of a sentence,
    /// and "?page=2" or "12 MB" in their own order. The marks are added only where the text is shown, and a copy does not have them.
    /// </summary>
    public static class Bidi
    {
        const char Left = '\u200E', Right = '\u200F'; const string Arabic = "\u0600-\u06FF";
        static readonly Regex HasArabic = new("[" + Arabic + "]"), Word = new(@"\S+"), Latin = new("[A-Za-z]"), Digit = new("[0-9]");

        /// <summary>For text in a window from right to left.</summary>
        public static string Show(string text) { return string.IsNullOrEmpty(text) ? text : string.Join("\n", text.Split('\n').Select(l => l.EndsWith('\r') ? Line(l.Substring(0, l.Length - 1)) + "\r" : Line(l))); }

        /// <summary>For a log or a field from left to right: the Arabic part of a line reads from right to left as a whole.</summary>
        public static string InLeftToRight(string text)
        {
            if (string.IsNullOrEmpty(text) || !HasArabic.IsMatch(text)) return text;
            return string.Join("\n", text.Split('\n').Select(line =>
            {
                var m = HasArabic.Match(line); if (!m.Success) return line;
                // A bracket or a quote before the first letter belongs to the Arabic part.
                var at = m.Index; while (at > 0 && "(\"«[".Contains(line[at - 1])) at--;
                // The name of the server in "[JWT] متصل" does not.
                var end = line.TrimEnd('\r').Length;
                return line.Substring(0, at) + "\u202B" + Line(line.Substring(at, end - at)) + "\u202C" + line.Substring(end);
            }));
        }

        static string Line(string line)
        {
            if (!Latin.IsMatch(line) && !Digit.IsMatch(line)) return line;
            // The point of a list stays on the right side.
            if (!HasArabic.IsMatch(line)) return line.StartsWith("• ") ? "•" + Right + " " + Left + line.Substring(2) + Left : Left + line + Left;
            var words = Word.Matches(line); var b = new StringBuilder(); var at = 0;
            for (var i = 0; i < words.Count; i++)
            {
                var w = words[i]; b.Append(line, at, w.Index - at); at = w.Index + w.Length;
                if (w.Value == "•") { b.Append(Right).Append(w.Value).Append(Right); continue; }
                // "12 MB" is one value, but "12" before an Arabic word is not.
                var value = Digit.IsMatch(w.Value) && i + 1 < words.Count && Regex.IsMatch(words[i + 1].Value, @"^[A-Za-z]{1,3}\b");
                b.Append(Part(w.Value, value, i + 1 < words.Count && Regex.IsMatch(words[i + 1].Value, "^[A-Za-z<]")));
            }
            b.Append(line, at, line.Length - at);
            return b.Append(Right).ToString();
        }

        /// <summary>One word. Arabic letters can be joined to a foreign name, and marks of the sentence follow it.</summary>
        static string Part(string word, bool value, bool goesOn)
        {
            if (!Latin.IsMatch(word) && !value) return word;
            return Regex.Replace(word, "[^" + Arabic + "\u200E\u200F]+", m =>
            {
                if (!Latin.IsMatch(m.Value) && !value) return m.Value;
                var start = 0; while (start < m.Length && "(\"«".Contains(m.Value[start])) start++;
                var end = m.Length; if (goesOn && m.Index + m.Length == word.Length && m.Value[end - 1] is not (')' or '"' or '»')) return m.Value.Substring(0, start) + Left + m.Value.Substring(start) + Left; // "Authorization: Bearer"
                while (end > start && ".,:;!\"»".Contains(m.Value[end - 1])) end--;
                // A closing bracket stays with the name when it was opened there, as in "run()".
                if (m.Value.EndsWith(".)")) end = m.Length - 1; // a whole English sentence in brackets
                while (end > start && m.Value[end - 1] == ')' && m.Value.Substring(start, end - start).Count(c => c == '(') < m.Value.Substring(start, end - start).Count(c => c == ')')) end--;
                // "?" can only start a part of an address. At the end it belongs to the sentence.
                if (end == start) return m.Value;
                return m.Value.Substring(0, start) + Left + m.Value.Substring(start, end - start) + Left + (end < m.Length ? Right + m.Value.Substring(end) + Right : "");
            });
        }

        public static string Plain(string text) { return text == null ? null : Regex.Replace(text, "[\u200E\u200F\u202B\u202C]", ""); }

        /// <summary>For the text of a log: Text="{Binding Log, Mode=OneWay, Converter={x:Static c:Bidi.Log}}"</summary>
        public static readonly IValueConverter Log = new FuncValueConverter<string, string>(InLeftToRight);

        // ---- Every text of the windows ----

        static readonly AttachedProperty<string> Given = AvaloniaProperty.RegisterAttached<TextBlock, string>("Given", typeof(Bidi));
        static bool started, writing;

        /// <summary>From now on every TextBlock is shown this way, also the ones in buttons and lists.</summary>
        public static void Start()
        {
            if (started) return; started = true;
            TextBlock.TextProperty.Changed.AddClassHandler<TextBlock>((t, e) => { if (writing) return; t.SetValue(Given, e.NewValue as string); Write(t); });
            Visual.FlowDirectionProperty.Changed.AddClassHandler<TextBlock>((t, e) => Write(t));
            SelectableTextBlock.CopyingToClipboardEvent.AddClassHandler<SelectableTextBlock>((t, e) => Copy(t, t.SelectedText, e));
            TextBox.CopyingToClipboardEvent.AddClassHandler<TextBox>((t, e) => { if (t.IsReadOnly) Copy(t, t.SelectedText, e); });
        }

        static void Write(TextBlock t)
        {
            var given = t.GetValue(Given); if (string.IsNullOrEmpty(given)) return;
            // Code and paths from left to right stay as they are. Only the gray hint of a field is a sentence.
            var text = t.FlowDirection == FlowDirection.RightToLeft ? Show(given) : t.TemplatedParent is TextBox ? InLeftToRight(given) : given;
            if (text == t.Text) return;
            writing = true; try { t.SetCurrentValue(TextBlock.TextProperty, text); } finally { writing = false; }
        }

        static async void Copy(Control c, string selected, RoutedEventArgs e)
        {
            var plain = Plain(selected); if (plain == selected || TopLevel.GetTopLevel(c)?.Clipboard is not { } clipboard) return;
            e.Handled = true; await Avalonia.Input.Platform.ClipboardExtensions.SetTextAsync(clipboard, plain);
        }
    }
}
