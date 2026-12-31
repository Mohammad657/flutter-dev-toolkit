using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using SdkManager;

namespace ProjectDoctor
{
    /// <summary>The official tables of versions.txt.</summary>
    public static class Versions
    {
        public class Table { public string Source = "", Read = ""; public List<string[]> Rows = new(); }
        public record Agp(string Name, Revision Gradle, int Jdk, string BuildTools);
        public record Kotlin(Revision MinGradle, Revision MaxGradle, Revision MinAgp, Revision MaxAgp);

        static readonly Dictionary<string, Table> tables = Load();
        public static Table Get(string name) { return tables[name]; }

        static Dictionary<string, Table> Load()
        {
            var result = new Dictionary<string, Table>();
            Table t = null;
            using var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("versions.txt"));
            for (string line; (line = r.ReadLine()) != null;)
                if (line.StartsWith('[')) result[line.Trim('[', ']')] = t = new Table();
                else if (line.StartsWith("# source ") && t != null) t.Source = Regex.Match(line, @"https://\S+").Value;
                else if (line.StartsWith("# read ") && t != null) t.Read = line.Substring(7);
                else if (line.Length > 0 && line[0] != '#') t.Rows.Add(line.Split('|').Select(c => c.Trim()).ToArray());
            return result;
        }

        static Revision Rev(string s) { return s == "-" ? null : Revision.Parse(s); }
        static string Cut(Revision v, int parts) { return string.Join(".", v.ToString().Split('-')[0].Split('.').Concat(new[] { "0", "0" }).Take(parts)); }
        public static bool AtLeast(Revision v, Revision min) { return min == null || v.CompareTo(min) >= 0; }
        /// <summary>8.14 as the last version includes 8.14.9.</summary>
        public static bool AtMost(Revision v, Revision max) { return max == null || Revision.Parse(Cut(v, max.ToString().Split('.').Length)).CompareTo(max) <= 0; }

        /// <summary>Null when the table has no row for this Java version.</summary>
        public static bool? JavaRunsGradle(int java, Revision gradle)
        {
            var row = Get("java-gradle").Rows.FirstOrDefault(r => r[0] == java + "");
            return row == null ? null : AtLeast(gradle, Rev(row[1])) && AtMost(gradle, Rev(row[2]));
        }
        public static List<int> JavaFor(Revision gradle) { return Get("java-gradle").Rows.Select(r => int.Parse(r[0])).Where(j => JavaRunsGradle(j, gradle) == true).ToList(); }
        /// <summary>The first Gradle that runs on this Java, or null.</summary>
        public static Revision GradleForJava(int java) { var row = Get("java-gradle").Rows.FirstOrDefault(r => r[0] == java + ""); return row == null ? null : Rev(row[1]); }

        public static Agp FindAgp(Revision v)
        {
            var row = v == null ? null : Get("agp").Rows.FirstOrDefault(r => r[0] == Cut(v, 2));
            return row == null ? null : new Agp(row[0], Rev(row[1]), int.Parse(row[2]), row[3]);
        }

        /// <summary>The least Android Gradle Plugin for an API level such as 36 or 36.1, or null.</summary>
        public static Revision AgpForApi(string api) { var row = Get("api-agp").Rows.FirstOrDefault(r => Rev(r[0]).CompareTo(Rev(api)) == 0); return row == null ? null : Rev(row[1]); }
        public static Revision OldestListedApi { get { return Rev(Get("api-agp").Rows[0][0]); } }

        public static Kotlin FindKotlin(Revision v)
        {
            var row = v == null ? null : Get("kotlin").Rows.FirstOrDefault(r => AtLeast(v, Rev(r[0])) && AtMost(v, Rev(r[1])));
            return row == null ? null : new Kotlin(Rev(row[2]), Rev(row[3]), Rev(row[4]), Rev(row[5]));
        }
    }

    /// <summary>A Dart or Flutter version such as 3.24.0 or 3.25.0-0.1.pre.</summary>
    public class PubVersion : IComparable<PubVersion>
    {
        readonly int[] n; readonly string pre;
        PubVersion(int[] n, string pre) { this.n = n; this.pre = pre; }
        public PubVersion(int a, int b, int c) : this(new[] { a, b, c }, "") { }
        public int Major => n[0]; public int Minor => n[1]; public int Patch => n[2];
        public bool Preview => pre.Length > 0;

        public static PubVersion Parse(string s)
        {
            var m = Regex.Match(s ?? "", @"^\s*v?(\d{1,6})\.(\d{1,6})(?:\.(\d{1,6}))?(?:-([\w.-]+))?(?:\+\S*)?\s*$");
            return m.Success ? new PubVersion(new[] { int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0 }, m.Groups[4].Value) : null;
        }

        public int CompareTo(PubVersion o)
        {
            for (var i = 0; i < 3; i++) if (n[i] != o.n[i]) return n[i].CompareTo(o.n[i]);
            if (pre == o.pre) return 0;
            if (pre == "" || o.pre == "") return pre == "" ? 1 : -1; // a preview comes before its release
            string[] a = pre.Split('.', '-'), b = o.pre.Split('.', '-');
            for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
            {
                var c = int.TryParse(a[i], out var x) && int.TryParse(b[i], out var y) ? x.CompareTo(y) : string.CompareOrdinal(a[i], b[i]);
                if (c != 0) return c;
            }
            return a.Length.CompareTo(b.Length);
        }
        public override string ToString() { return string.Join(".", n) + (pre == "" ? "" : "-" + pre); }
    }

    /// <summary>A constraint of pubspec.yaml such as ^3.5.0 or ">=3.0.0 &lt;4.0.0".</summary>
    public class PubRange
    {
        public PubVersion Min, Max; public bool MinOpen, MaxClosed; public string Text;

        /// <summary>Null when the text is not a constraint.</summary>
        public static PubRange Parse(string s)
        {
            var r = new PubRange { Text = (s ?? "").Trim() };
            if (r.Text.Length == 0) return null;
            if (r.Text == "any") return r;
            var rest = r.Text;
            while (rest.Length > 0)
            {
                var m = Regex.Match(rest, @"^\s*(\^|>=|<=|>|<)?\s*([\w.+-]+)\s*");
                var v = m.Success ? PubVersion.Parse(m.Groups[2].Value) : null;
                if (v == null) return null;
                switch (m.Groups[1].Value)
                {
                    case "^": r.Min = v; r.Max = v.Major > 0 ? new PubVersion(v.Major + 1, 0, 0) : v.Minor > 0 ? new PubVersion(0, v.Minor + 1, 0) : new PubVersion(0, 0, v.Patch + 1); break;
                    case ">=": r.Min = v; break;
                    case ">": r.Min = v; r.MinOpen = true; break;
                    case "<": r.Max = v; break;
                    case "<=": r.Max = v; r.MaxClosed = true; break;
                    default: r.Min = r.Max = v; r.MaxClosed = true; break;
                }
                rest = rest.Substring(m.Length);
            }
            return r;
        }

        public bool Exact => Min != null && Max != null && MaxClosed && Min.CompareTo(Max) == 0;
        public bool Below(PubVersion v) { return Min != null && (MinOpen ? v.CompareTo(Min) <= 0 : v.CompareTo(Min) < 0); }
        public bool Above(PubVersion v)
        {
            if (Max == null) return false;
            // Below 4.0.0 does not mean a preview of 4.0.0.
            if (!MaxClosed && v.Preview && !Max.Preview && v.Major == Max.Major && v.Minor == Max.Minor && v.Patch == Max.Patch) return true;
            return MaxClosed ? v.CompareTo(Max) > 0 : v.CompareTo(Max) >= 0;
        }
        public bool Allows(PubVersion v) { return !Below(v) && !Above(v); }

        /// <summary>Dart 3 reads "below 3.0.0" as "below 4.0.0" when the project has null safety, that is from 2.12.</summary>
        public PubRange ForDart()
        {
            if (Min == null || Max == null || MaxClosed || Max.ToString() != "3.0.0" || Min.CompareTo(new PubVersion(2, 12, 0)) < 0) return this;
            return new PubRange { Min = Min, MinOpen = MinOpen, Max = new PubVersion(4, 0, 0), Text = Text };
        }
    }
}
