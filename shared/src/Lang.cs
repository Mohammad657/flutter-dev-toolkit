using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// The language of the tools. The code is written with the Arabic text, and lang/en.txt has the English one.
/// All the tools share one choice. Without a choice they follow the language of the system.
/// </summary>
public static class Lang
{
    static string code;
    static Dictionary<string, string> english;

    static string FilePath { get { return Path.Combine(Environment.GetEnvironmentVariable("APPDATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FlutterDevToolkit", "language.txt"); } }

    /// <summary>"ar" or "en". The variable FDT_LANG is for scripts and tests.</summary>
    public static string Code { get { return code ?? (code = Known(Environment.GetEnvironmentVariable("FDT_LANG")) ?? Known(Saved()) ?? (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? "ar" : "en")); } }
    public static bool Arabic { get { return Code == "ar"; } }

    static string Known(string s) { s = (s ?? "").Trim(); return s == "ar" || s == "en" ? s : null; }
    static string Saved()
    {
        try { return File.Exists(FilePath) ? File.ReadAllText(FilePath) : null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>For windows that can be made again in the other language.</summary>
    public static void Use(string value) { code = Known(value) ?? code; }

    /// <summary>For the next start. The running window keeps its language.</summary>
    public static void Save(string value) { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)); File.WriteAllText(FilePath, value); }

    /// <summary>The text in the chosen language. Spaces at both ends stay, because many texts are parts of a line.</summary>
    public static string T(string arabic)
    {
        if (Arabic) return arabic;
        var key = Key(arabic); string text;
        if (key.Length == 0 || !English.TryGetValue(key, out text)) return arabic;
        arabic = Unmarked(arabic);
        var start = arabic.Length - arabic.TrimStart(' ', '\n').Length; var end = arabic.TrimEnd(' ', '\n').Length;
        return arabic.Substring(0, start) + text + arabic.Substring(end);
    }

    /// <summary>Direction marks are only needed inside Arabic.</summary>
    static string Unmarked(string s) { return s.Replace("\u200E", "").Replace("\u200F", ""); }
    static string Key(string s) { return Unmarked(s).Trim(' ', '\n'); }

    static Dictionary<string, string> English
    {
        get
        {
            if (english != null) return english;
            var d = new Dictionary<string, string>();
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("en.txt"))
            using (var r = new StreamReader(s, Encoding.UTF8))
            {
                // Two lines for each text: Arabic, then English after "= ".
                string line, arabic = null;
                while ((line = r.ReadLine()) != null)
                    if (line.StartsWith("= ") && arabic != null) { d[arabic] = line.Substring(2).Replace("\\n", "\n").Replace("\\s", " "); arabic = null; }
                    else if (line.Length > 0 && line[0] != '#') arabic = line.Replace("\\n", "\n");
            }
            return english = d;
        }
    }

    /// <summary>Translates a layout file and turns it from right to left into left to right.</summary>
    public static string Layout(string xaml)
    {
        if (Arabic) return xaml;
        xaml = xaml.Replace("FlowDirection=\"RightToLeft\"", "FlowDirection=\"LeftToRight\"").Replace("FlowDirection=\"LeftToRight\" TextAlignment=\"Right\"", "TextAlignment=\"Left\"")
            .Replace("Property=\"TextAlignment\" Value=\"Right\"", "Property=\"TextAlignment\" Value=\"Left\"")
            // The window buttons: the close button is the first one from the edge, so they keep their direction and move to the other side.
            .Replace("x:Name=\"Caption\" FlowDirection=\"LeftToRight\" Orientation=\"Horizontal\" HorizontalAlignment=\"Left\"", "x:Name=\"Caption\" FlowDirection=\"RightToLeft\" Orientation=\"Horizontal\" HorizontalAlignment=\"Right\"");
        return Regex.Replace(xaml, "=\"([^\"]*[\u0600-\u06FF][^\"]*)\"", m => "=\"" + WebUtility.HtmlEncode(T(WebUtility.HtmlDecode(m.Groups[1].Value))) + "\"");
    }
}
