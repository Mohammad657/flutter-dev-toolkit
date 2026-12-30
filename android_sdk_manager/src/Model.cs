using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

#if !NET
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
#endif

namespace SdkManager
{
    /// <summary>An error with a text for the user.</summary>
    public class UserException : Exception
    {
        public UserException(string message, Exception inner = null) : base(message, inner) { }
    }

    /// <summary>A package version such as 36.1.0 or 38.0.0-rc2.</summary>
    public class Revision : IComparable<Revision>
    {
        readonly long[] parts;
        public readonly int Preview;

        public Revision(IEnumerable<long> parts, int preview) { this.parts = parts.ToArray(); Preview = preview; }

        public static Revision Parse(string text)
        {
            var m = Regex.Match(text ?? "", @"^\s*v?(\d+(?:\.\d+)*)(?:[\s.-]*(?:rc|alpha|beta|preview)[\s.-]*(\d+))?", RegexOptions.IgnoreCase);
            if (!m.Success) return null;
            long n;
            return new Revision(m.Groups[1].Value.Split('.').Select(p => long.TryParse(p, out n) ? n : 0), m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0);
        }

        public long Major { get { return parts[0]; } }

        public int CompareTo(Revision o)
        {
            if (o == null) return 1;
            for (var i = 0; i < Math.Max(parts.Length, o.parts.Length); i++)
            {
                var c = (i < parts.Length ? parts[i] : 0).CompareTo(i < o.parts.Length ? o.parts[i] : 0);
                if (c != 0) return c;
            }
            // A preview is older than the release with the same number.
            return (Preview == 0 ? int.MaxValue : Preview).CompareTo(o.Preview == 0 ? int.MaxValue : o.Preview);
        }

        public override string ToString() { return string.Join(".", parts) + (Preview > 0 ? "-rc" + Preview : ""); }
    }

    public enum Category { Platforms, Tools, SystemImages, Other }
    public enum PackageState { Available, Installed, Update }

    public class RemotePackage
    {
        public string Path, Name, LicenseId, Url, Checksum, ChecksumType = "sha1", Codename = "";
        public Revision Revision;
        public long Size;
        public int Channel;
        public bool Obsolete;
        public Dictionary<string, Revision> Dependencies = new Dictionary<string, Revision>();
        /// <summary>The element from the repository, for writing package.xml.</summary>
        public XElement Xml;

        public bool Stable { get { return Channel == 0 && Revision.Preview == 0 && Codename.Length == 0 && Path.IndexOf("canary", StringComparison.OrdinalIgnoreCase) < 0 && !Regex.IsMatch(Path, @"-rc\d+$|-beta\d*$|-alpha\d*$"); } }
        public string FileName { get { return Url == null ? "" : Url.Substring(Url.LastIndexOf('/') + 1); } }
    }

    public class LocalPackage
    {
        public string Path, Name, Directory;
        public Revision Revision;
    }

    /// <summary>One row of the package list: what is installed joined with what is available.</summary>
    public class PackageItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        bool selected;

        public string Path { get; set; }
        public LocalPackage Local { get; set; }
        public RemotePackage Remote { get; set; }

        public string Name { get { return Remote != null && !string.IsNullOrEmpty(Remote.Name) ? Remote.Name : Local != null && !string.IsNullOrEmpty(Local.Name) ? Local.Name : Path; } }
        public bool Obsolete { get { return Remote != null && Remote.Obsolete; } }
        public bool Preview { get { return Remote != null ? !Remote.Stable : Local.Revision != null && Local.Revision.Preview > 0; } }

        public PackageState State
        {
            get
            {
                if (Local == null) return PackageState.Available;
                return Remote != null && Remote.Revision.CompareTo(Local.Revision) > 0 ? PackageState.Update : PackageState.Installed;
            }
        }

        public string StateText { get { return State == PackageState.Installed ? Lang.T("مثبتة") : State == PackageState.Update ? Lang.T("يتوفر تحديث") : Lang.T("متاحة"); } }
        public string VersionText
        {
            get
            {
                if (State == PackageState.Update) return Local.Revision + " ← " + Remote.Revision;
                return (Local != null ? Local.Revision : Remote.Revision) + "";
            }
        }
        public string SizeText { get { return Remote == null || Remote.Size == 0 ? "" : Format.Size(Remote.Size); } }
        public string Tag { get { return Obsolete ? Lang.T("قديمة") : Preview ? Lang.T("تجريبية") : ""; } }

        public Category Category { get { return CategoryOf(Path); } }

        public static Category CategoryOf(string path)
        {
            if (path.StartsWith("platforms;")) return Category.Platforms;
            if (path.StartsWith("system-images;")) return Category.SystemImages;
            if (Regex.IsMatch(path, "^(build-tools|cmdline-tools|platform-tools|tools|emulator|ndk|ndk-bundle|cmake|lldb|skiaparser)(;|$)")) return Category.Tools;
            return Category.Other;
        }

        public bool Selected
        {
            get { return selected; }
            set { if (selected == value) return; selected = value; if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("Selected")); }
        }
    }

    public static class Format
    {
        public static string Size(double bytes)
        {
            if (bytes >= 1 << 30) return (bytes / (1 << 30)).ToString("0.00") + " GB";
            if (bytes >= 1 << 20) return (bytes / (1 << 20)).ToString("0.0") + " MB";
            return (bytes / 1024).ToString("0") + " KB";
        }

        public static string Time(double seconds)
        {
            if (seconds < 60) return Math.Max(1, (int)Math.Ceiling(seconds)) + Lang.T(" ث");
            if (seconds < 3600) return (int)(seconds / 60) + Lang.T(" د ") + (int)(seconds % 60) + Lang.T(" ث");
            return (int)(seconds / 3600) + Lang.T(" س ") + (int)(seconds % 3600 / 60) + Lang.T(" د");
        }
    }

    public enum JobState { Waiting, Downloading, Verifying, Installing, Done, Failed, Canceled }

    /// <summary>One download or install, shown on the downloads page.</summary>
    public class Job : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        readonly Queue<KeyValuePair<DateTime, long>> samples = new Queue<KeyValuePair<DateTime, long>>();
        DateTime shown;
        JobState state;
        string error = "";

        public string Title { get; private set; }
        public string FileName { get; set; }
        /// <summary>True when only a Google tool reports progress, and the percentage is for the whole operation.</summary>
        public bool Overall { get; set; }
        public long Bytes { get; private set; }
        public long Total { get; set; }
        public double Percent { get; private set; }
        public double Speed { get; private set; }
        public Exception Exception { get; private set; }

        public Job(string title) { Title = title; FileName = ""; }

        public JobState State
        {
            get { return state; }
            set { state = value; if (value == JobState.Installing || value == JobState.Verifying) Percent = 0; Raise(); }
        }
        public string Error { get { return error; } }
        public void Fail(Exception e) { Exception = e; error = e.Message; State = JobState.Failed; }
        public bool Finished { get { return state == JobState.Done || state == JobState.Failed || state == JobState.Canceled; } }
        public bool CanRetry { get { return state == JobState.Failed || state == JobState.Canceled; } }
        public bool Indeterminate { get { return !Finished && state != JobState.Waiting && Percent <= 0; } }
        public double BarValue { get { return state == JobState.Done ? 100 : Percent; } }

        public string StateText
        {
            get
            {
                switch (state)
                {
                    case JobState.Waiting: return Lang.T("في الانتظار");
                    case JobState.Downloading: return Overall ? Lang.T("التقدم الإجمالي") : Lang.T("جارٍ التنزيل");
                    case JobState.Verifying: return Lang.T("التحقق من البصمة");
                    case JobState.Installing: return Lang.T("جارٍ التثبيت");
                    case JobState.Done: return Lang.T("اكتمل");
                    case JobState.Failed: return Lang.T("فشل");
                    default: return Lang.T("أُلغي");
                }
            }
        }

        public string Detail
        {
            get
            {
                if (state == JobState.Failed) return error;
                if (Finished || state == JobState.Waiting) return Total > 0 ? Format.Size(Total) : "";
                var percent = Percent > 0 ? Percent.ToString("0") + "%" : "";
                if (Overall || state != JobState.Downloading) return percent;
                var s = percent + "   " + Format.Size(Bytes) + (Total > 0 ? Lang.T(" من ") + Format.Size(Total) : "");
                if (Speed > 0) s += "   " + Format.Size(Speed) + Lang.T("/ث");
                if (Speed > 0 && Total > Bytes) s += Lang.T("   متبقٍ ") + Format.Time((Total - Bytes) / Speed);
                return s.Trim();
            }
        }

        public void Report(long bytes)
        {
            Bytes = bytes;
            var now = DateTime.UtcNow;
            if ((now - shown).TotalMilliseconds < 200 && bytes != Total) return;
            shown = now;
            samples.Enqueue(new KeyValuePair<DateTime, long>(now, bytes));
            while (samples.Count > 2 && (now - samples.Peek().Key).TotalSeconds > 5) samples.Dequeue();
            var seconds = (now - samples.Peek().Key).TotalSeconds;
            Speed = seconds > 0.3 ? Math.Max(0, (bytes - samples.Peek().Value) / seconds) : 0;
            if (Total > 0) Percent = Math.Min(100, 100.0 * bytes / Total);
            Raise();
        }

        public void ReportPercent(double percent)
        {
            if (Math.Abs(percent - Percent) < 1 && percent < 100) return;
            Percent = percent;
            Raise();
        }

        void Raise() { var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs("")); }
    }
}
