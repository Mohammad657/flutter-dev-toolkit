using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using SdkManager;

namespace FlutterEnvironment
{
    public class SavedAvd { public string Name { get; set; } = ""; public string Image { get; set; } = ""; public string Device { get; set; } = ""; }

    /// <summary>What another computer needs to be like this one. It has versions only: no folders, no names of projects, no accounts and no accepted licenses.</summary>
    public class EnvironmentFile
    {
        public int Version { get; set; } = 1; public string System { get; set; } = "";
        public string Flutter { get; set; } = ""; public List<string> FlutterVersions { get; set; } = new(); public List<string> Packages { get; set; } = new();
        /// <summary>The major version of each JDK.</summary>
        public List<int> Jdks { get; set; } = new(); public Dictionary<string, bool> Platforms { get; set; } = new(); public List<SavedAvd> Emulators { get; set; } = new();

        static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        public static EnvironmentFile Read(string sdk, VersionManager versions, Emulators emulators, IEnumerable<JdkInfo> jdks)
        {
            var list = versions.List();
            return new EnvironmentFile
            {
                System = Os.AndroidName, Flutter = list.FirstOrDefault(v => v.Default)?.Name ?? "", FlutterVersions = list.Where(v => v.Managed).Select(v => v.Name).ToList(), Packages = new Sdk(sdk).Scan().Select(p => p.Path).OrderBy(x => x, StringComparer.Ordinal).ToList(),
                Jdks = jdks.Select(j => j.Major).Where(m => m > 0).Distinct().OrderBy(x => x).ToList(), Platforms = SdkManager.Flutter.Platforms().ToDictionary(p => p.Id, p => p.Enabled), Emulators = emulators.List().Where(a => !a.Broken && a.Image.Length > 0).Select(a => new SavedAvd { Name = a.Name, Image = a.Image, Device = a.Device }).ToList()
            };
        }

        public void Save(string file) { File.WriteAllText(file, JsonSerializer.Serialize(this, Json) + "\n"); }

        public static EnvironmentFile Load(string file)
        {
            EnvironmentFile e; try { e = JsonSerializer.Deserialize<EnvironmentFile>(File.ReadAllText(file)); } catch (JsonException x) { throw new UserException(Lang.T("ملف البيئة ليس صحيحًا: ") + x.Message, x); }
            if (e == null || e.Version != 1) throw new UserException(Lang.T("هذا الملف من إصدار أحدث من الأداة: ") + file);
            if (e.FlutterVersions == null || e.Packages == null || e.Jdks == null || e.Platforms == null || e.Emulators == null || e.Packages.Any(p => !Regex.IsMatch(p ?? "", @"\A[\w.;-]+\z"))) throw new UserException(Lang.T("ملف البيئة ليس صحيحًا: ") + file);
            return e;
        }

        /// <summary>What is in the file and not on this computer.</summary>
        public EnvironmentFile Missing(EnvironmentFile here)
        {
            // An image for the processor of the other computer is of no use on this one.
            bool Fits(string p) { return !p.StartsWith("system-images;") || p.EndsWith(Os.Arm ? ";arm64-v8a" : ";x86_64") || p.EndsWith(Os.Arm ? ";arm64-v8a" : ";x86"); }
            return new EnvironmentFile
            {
                System = System, Flutter = here.Flutter.Length == 0 ? Flutter : "", FlutterVersions = FlutterVersions.Except(here.FlutterVersions).Where(v => v != here.Flutter).ToList(), Packages = Packages.Except(here.Packages).Where(Fits).ToList(), Jdks = Jdks.Except(here.Jdks).ToList(),
                Platforms = Platforms.Where(p => here.Platforms.TryGetValue(p.Key, out var on) && on != p.Value).ToDictionary(p => p.Key, p => p.Value), Emulators = Emulators.Where(a => Fits(a.Image) && here.Emulators.All(x => x.Name != a.Name)).ToList()
            };
        }
        [System.Text.Json.Serialization.JsonIgnore] public bool Nothing => Flutter.Length == 0 && FlutterVersions.Count + Packages.Count + Jdks.Count + Platforms.Count + Emulators.Count == 0;
    }
}
