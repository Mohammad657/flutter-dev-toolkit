using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SdkManager;

namespace FlutterEnvironment
{
    public class Device
    {
        public string Serial = "", State = "", Model = "", Avd = "";
        public bool Emulator => Serial.StartsWith("emulator-"); public bool Wireless => !Emulator && (Serial.Contains(':') || Serial.Contains("._adb"));
        public bool Ready => State == "device";
        /// <summary>What the user has to do, or empty.</summary>
        public string Hint => State == "unauthorized" ? Lang.T("وافق على رسالة USB debugging على شاشة الجهاز.") : State == "offline" ? Lang.T("الجهاز لا يرد. افصله ثم صِله من جديد.") : State == "no permissions" ? Lang.T("لا يملك حسابك إذن USB لهذا الجهاز. أضف قواعد udev.") : "";
        public override string ToString() { return Serial + "  " + State + "  " + (Avd.Length > 0 ? Avd : Model); }
    }

    /// <summary>A phone in the same network that waits for a connection.</summary>
    public class NearbyDevice { public string Name = "", Address = ""; /// <summary>It shows a code, and is not paired yet.</summary>
        public bool Pairing; }

    public class LogLine
    {
        public string Time = "", Level = "", Tag = "", Text = ""; public int Pid;
        /// <summary>One line of "adb logcat -v threadtime", or null.</summary>
        public static LogLine Parse(string line)
        {
            var m = Regex.Match(line, @"^(\d\d-\d\d \d\d:\d\d:\d\d\.\d+)\s+(\d+)\s+\d+\s+([VDIWEFA])\s(.*?)\s*: ?(.*)$");
            return m.Success ? new LogLine { Time = m.Groups[1].Value, Pid = int.Parse(m.Groups[2].Value), Level = m.Groups[3].Value, Tag = m.Groups[4].Value, Text = m.Groups[5].Value } : null;
        }
        public override string ToString() { return Time.Substring(6) + " " + Level + " " + Tag + ": " + Text; }
    }

    public class LogFilter
    {
        public const string Levels = "VDIWEF";
        public string Level = "V", Text = "", Package = "";
        public bool Shows(LogLine l) { return Levels.IndexOf(l.Level == "A" ? "F" : l.Level, StringComparison.Ordinal) >= Levels.IndexOf(Level, StringComparison.Ordinal) && (Text.Length == 0 || (l.Tag + ": " + l.Text).Contains(Text, StringComparison.OrdinalIgnoreCase)); }
    }

    /// <summary>The devices of this computer. A phone is paired only with the code that its screen shows.</summary>
    public class Adb
    {
        readonly Shell shell; readonly string program; bool ready;
        public Adb(string sdk, Shell shell = null) { this.shell = shell ?? new Shell(); program = Path.Combine(sdk, "platform-tools", Os.Program("adb")); }
        public bool Installed => shell.Exists(program);

        async Task<string> Ask(IEnumerable<string> args, CancellationToken ct, int seconds = 30, string input = null)
        {
            if (!Installed) throw new UserException(Lang.T("platform-tools غير مثبتة. ثبّتها من صفحة ANDROID FLUTTER."));
            if (!ready) { ready = true; await Task.Run(() => shell.Service(program, new[] { "start-server" }), ct).ConfigureAwait(false); }
            var (code, text) = await shell.Run(program, args, ct, seconds, input).ConfigureAwait(false);
            // Some commands end with 0 also when they failed.
            if (code != 0 || Regex.IsMatch(text, @"^(error|failed|cannot|unable)\b|: failed|failed to connect", RegexOptions.IgnoreCase | RegexOptions.Multiline)) throw new UserException(text.Length == 0 ? "adb: " + code : text.Split('\n').Last(l => l.Trim().Length > 0).Trim());
            return text;
        }

        static string Serial(string s) { if (!Regex.IsMatch(s ?? "", @"\A[\w.:\[\]%()-][\w .:\[\]%()-]*\z")) throw new UserException(Lang.T("رقم الجهاز غير صحيح: ") + s); return s; }

        public async Task<List<Device>> Devices(CancellationToken ct)
        {
            var list = Parse(await Ask(new[] { "devices", "-l" }, ct).ConfigureAwait(false));
            foreach (var d in list.Where(d => d.Emulator && d.Ready)) try { d.Avd = (await Ask(new[] { "-s", d.Serial, "emu", "avd", "name" }, ct, 5).ConfigureAwait(false)).Split('\n')[0].Trim(); } catch (UserException) { }
            return list;
        }

        public static List<Device> Parse(string text)
        {
            return text.Split('\n').Select(l => Regex.Match(l.Trim(), @"^(\S.*?)\s+(device|offline|unauthorized|authorizing|recovery|sideload|bootloader|no permissions|connecting)\b(.*)$")).Where(m => m.Success)
                .Select(m => new Device { Serial = m.Groups[1].Value, State = m.Groups[2].Value, Model = Regex.Match(m.Groups[3].Value, @"\bmodel:(\S+)").Groups[1].Value.Replace('_', ' ') }).ToList();
        }

        // ---- Without a cable ----

        static string Address(string s) { s = (s ?? "").Trim(); var m = Regex.Match(s, @"\A([A-Za-z0-9.-]+|\[[0-9a-fA-F:]+\]):(\d{1,5})\z"); if (!m.Success || int.Parse(m.Groups[2].Value) is 0 or > 65535) throw new UserException(Lang.T("اكتب العنوان والمنفذ كما يظهران على الهاتف، مثل 192.168.1.20:37123")); return s; }

        /// <summary>Android 11 and later: Developer options, Wireless debugging, Pair device with pairing code.</summary>
        public async Task Pair(string address, string code, CancellationToken ct)
        {
            if (!Regex.IsMatch((code ?? "").Trim(), @"\A\d{6}\z")) throw new UserException(Lang.T("رمز الاقتران ستة أرقام تظهر على الهاتف."));
            // Not as an argument, because other programs can read those.
            var place = Address(address);
            // adb says little more than that it failed.
            try { await Ask(new[] { "pair", place }, ct, 30, code.Trim() + "\n").ConfigureAwait(false); }
            catch (UserException e) when (Installed) { var why = Regex.Replace(e.Message, "^(Enter pairing code:|adb: \\d+)\\s*", ""); throw new UserException(Lang.T("لم ينجح الاقتران. تأكد من الرمز والعنوان والمنفذ، فهي تتغير كل مرة تفتح فيها صفحة الاقتران.") + (why.Length > 0 ? "\n" + why : ""), e); }
        }
        public Task Connect(string address, CancellationToken ct) { return Ask(new[] { "connect", Address(address) }, ct, 20); }
        public Task Disconnect(string serial, CancellationToken ct) { return Ask(new[] { "disconnect", Serial(serial) }, ct); }

        /// <summary>A phone with a cable goes on without it. Gives its address.</summary>
        public async Task<string> Unplug(string serial, CancellationToken ct)
        {
            var route = await Ask(new[] { "-s", Serial(serial), "shell", "ip", "-f", "inet", "addr", "show", "wlan0" }, ct).ConfigureAwait(false);
            var ip = Regex.Match(route, @"\binet (\d+\.\d+\.\d+\.\d+)").Groups[1].Value; if (ip.Length == 0) throw new UserException(Lang.T("الهاتف غير متصل بشبكة Wi-Fi."));
            await Ask(new[] { "-s", serial, "tcpip", "5555" }, ct).ConfigureAwait(false); await Task.Delay(1500, ct).ConfigureAwait(false);
            await Connect(ip + ":5555", ct).ConfigureAwait(false); return ip + ":5555";
        }

        public async Task<List<NearbyDevice>> Nearby(CancellationToken ct) { return ParseServices(await Ask(new[] { "mdns", "services" }, ct, 10).ConfigureAwait(false)); }
        public static List<NearbyDevice> ParseServices(string text)
        {
            return text.Split('\n').Select(l => Regex.Match(l.Trim(), @"^(\S+)\s+_adb-tls-(pairing|connect)\._tcp\.?\s+(\S+:\d+)$")).Where(m => m.Success).Select(m => new NearbyDevice { Name = m.Groups[1].Value, Pairing = m.Groups[2].Value == "pairing", Address = m.Groups[3].Value }).ToList();
        }

        // ---- Work with a device ----

        public Task Install(string serial, string apk, CancellationToken ct) { if (!File.Exists(apk)) throw new UserException(Lang.T("الملف غير موجود: ") + apk); return Ask(new[] { "-s", Serial(serial), "install", "-r", apk }, ct, 300); }
        public async Task Restart(CancellationToken ct) { await Ask(new[] { "kill-server" }, ct).ConfigureAwait(false); await Ask(new[] { "start-server" }, ct).ConfigureAwait(false); }

        /// <summary>The apps that the user installed.</summary>
        public async Task<List<string>> Packages(string serial, CancellationToken ct) { return Regex.Matches(await Ask(new[] { "-s", Serial(serial), "shell", "pm", "list", "packages", "-3" }, ct).ConfigureAwait(false), @"^package:(\S+)", RegexOptions.Multiline).Select(m => m.Groups[1].Value).OrderBy(x => x, StringComparer.Ordinal).ToList(); }

        /// <summary>Gives the lines of the log until it is canceled. Nothing is kept or sent.</summary>
        public async Task Logcat(string serial, LogFilter filter, Action<LogLine> line, CancellationToken ct)
        {
            if (!Installed) throw new UserException(Lang.T("platform-tools غير مثبتة. ثبّتها من صفحة ANDROID FLUTTER."));
            var args = new List<string> { "-s", Serial(serial), "logcat", "-v", "threadtime", "-T", "200" };
            if (filter.Package.Length > 0)
            {
                if (!Regex.IsMatch(filter.Package, @"\A[A-Za-z][\w]*(\.[\w]+)+\z")) throw new UserException(Lang.T("اسم الحزمة غير صحيح. مثال: com.example.my_app"));
                string pid; try { pid = (await Ask(new[] { "-s", serial, "shell", "pidof", "-s", filter.Package }, ct).ConfigureAwait(false)).Trim(); } catch (UserException) { pid = ""; }
                if (!Regex.IsMatch(pid, @"\A\d+\z")) throw new UserException(Lang.T("التطبيق لا يعمل على الجهاز الآن: ") + filter.Package);
                args.Add("--pid=" + pid);
            }
            await shell.Run(program, args, ct, 0, null, l => { var x = LogLine.Parse(l); if (x != null && filter.Shows(x)) line(x); }).ConfigureAwait(false);
        }
    }
}
