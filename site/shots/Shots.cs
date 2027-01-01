using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using FlutterAuthGen;
using FlutterEnvironment;
using ProjectDoctor;
using SdkManager;
using SkiaSharp;
using static Harness;

/// <summary>
/// Takes the pictures of the documentation from the real windows, in English and Arabic, light and dark.
/// Usage: Shots work-folder docs/images workspace|generator|servers|sdk|doctor|film
/// The work folder is deleted first and its path is seen in the pictures, so give a short one such as C:\demo\shop. "sdk" reads the official list of packages.
/// The windows, the servers and the generated code are real. The phones, the disk and the project of Project Doctor are examples.
/// </summary>
static class Shots
{
    const double Scale = 1.5; const int Quality = 72;
    static string images; static readonly HttpClient http = new();
    const string SignIn = "{\"email\":\"user@example.com\",\"password\":\"secret123\"}";

    static Task Main(string[] a)
    {
        images = Path.GetFullPath(a[1]);
        var (setup, run) = a[2] switch
        {
            "workspace" => (typeof(W), (Func<string, bool, Task>)Workspace), "generator" => (typeof(G), Generator), "servers" => (typeof(S), Servers),
            "sdk" => (typeof(E), Sdk), "doctor" => (typeof(D), Doctor), "film" => (typeof(S), Film), _ => throw new ArgumentException(a[2])
        };
        return Run(new[] { a[0] }, setup, async (l, d) => { SdkManager.Files.TryDelete(Work); Directory.CreateDirectory(Work); foreach (var v in new[] { "LOCALAPPDATA", "APPDATA", "XDG_CONFIG_HOME" }) Environment.SetEnvironmentVariable(v, Path.Combine(Work, "account")); await run(l, d); });
    }
    class W { public static AppBuilder BuildAvaloniaApp() { return Without<WorkspaceApp.App>(); } }
    class G { public static AppBuilder BuildAvaloniaApp() { return Without<AuthGeneratorApp.App>(); } }
    class S { public static AppBuilder BuildAvaloniaApp() { return Without<AuthServersApp.App>(); } }
    class E { public static AppBuilder BuildAvaloniaApp() { return Without<AndroidSdkApp.App>(); } }
    class D { public static AppBuilder BuildAvaloniaApp() { return Without<ProjectDoctorApp.App>(); } }

    // ---- Pictures ----

    static string Root { get { var d = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(d, "examples"))) d = Path.GetDirectoryName(d); return d; } }
    static async Task Open(Window w, int width = 1180, int height = 800) { w.Width = width; w.Height = height; w.Show(); w.SetRenderScaling(Scale); await Settle(w); }
    static byte[] Frame(Window w, int quality)
    {
        using var frame = w.CaptureRenderedFrame(); using var m = new MemoryStream(); frame.Save(m, new PngBitmapEncoderOptions()); m.Position = 0;
        using var picture = SKImage.FromEncodedData(m); using var data = picture.Encode(SKEncodedImageFormat.Webp, quality); return data.ToArray();
    }
    static async Task Take(Window w, string name, string language, bool dark)
    {
        w.MouseMove(new Point(1, 1)); w.FocusManager?.Focus(null); await Settle(w);
        var file = Path.Combine(images, language == "ar" ? "ar" : "", name + (dark ? "-dark" : "-light") + ".webp"); Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllBytes(file, Frame(w, Quality)); Console.WriteLine(Path.GetFileName(file) + "   " + new FileInfo(file).Length / 1024 + " KB");
    }
    static async Task<(int Code, string Text)> Ask(string url, string body = null, string token = null)
    {
        using var m = new HttpRequestMessage(body == null ? HttpMethod.Get : HttpMethod.Post, url); if (body != null) m.Content = new StringContent(body, Encoding.UTF8, "application/json");
        if (token != null) m.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token); using var r = await http.SendAsync(m); return ((int)r.StatusCode, await r.Content.ReadAsStringAsync());
    }
    static string Field(string json, string name) { return Regex.Match(json, "\"" + name + "\"\\s*:\\s*\"?([^\",}]+)").Groups[1].Value; }

    // ---- The windows ----

    static async Task Workspace(string language, bool dark)
    {
        var flutter = WorkspaceTests.Flutter(Work); var tools = Path.Combine(Work, "tools"); Directory.CreateDirectory(tools); foreach (var t in new[] { "AuthGeneratorApp", "AuthServersApp", "AndroidSdkApp", "ProjectDoctorApp" }) File.WriteAllText(Path.Combine(tools, Os.Program(t)), "");
        var model = new WorkspaceApp.WorkspaceModel(Path.Combine(Work, "account", "workspace.txt"), flutter, tools); var w = new WorkspaceApp.MainWindow(model); await Open(w);
        var place = Path.Combine(Work, "shop"); Directory.CreateDirectory(place); model.PickFolder = _ => Task.FromResult(place); model.PickFile = _ => Task.FromResult(Path.Combine(Root, "examples", "shop-api.yaml"));
        await Take(w, "workspace-start", language, dark); await Type(w, "NewName", "Shop"); await Click(w, "Create"); await Click(w, "do_contract"); await Until(() => model.Idle && model.Steps[1].Done, "contract"); await Click(w, "do_server"); await Until(() => model.Idle && model.Steps[2].Done, "server"); await Settle(w);
        await Click(w, "do_app"); await Type(w, "AppName", "my_shop"); await Take(w, "workspace-app", language, dark); await Click(w, "MakeApp"); await Until(() => model.Idle, "app"); await Settle(w);
        await Click(w, "also_server"); await Until(() => model.Serving, "serve"); var u = "http://localhost:" + ServersFile.Load(Path.Combine(place, "servers.json")).Servers[0].Port;
        var token = Field((await Ask(u + "/auth/login", SignIn)).Text, "access_token"); foreach (var p in new[] { "/products?page=1&limit=20", "/products/1", "/orders" }) await Ask(u + p, null, token); await Ask(u + "/products", "{\"title\":\"Pen\",\"price\":2.5}", token); await Task.Delay(200); await Settle(w);
        await Take(w, "workspace", language, dark); await Click(w, "also_server"); w.Close(); await Settle(w);
    }

    static async Task Generator(string language, bool dark)
    {
        var flutter = WorkspaceTests.Flutter(Work); var model = new AuthGeneratorApp.GeneratorModel(Path.Combine(Work, "account"), flutter); var w = new AuthGeneratorApp.MainWindow(model); await Open(w);
        model.PickFolder = _ => Task.FromResult(Work); await Type(w, "ProjectName", "my_shop"); await Type(w, "BaseUrl", "https://api.example.com/"); await Click(w, "BrowseOutput"); await Click(w, "StateRiverpod"); await Click(w, "ModelsFreezed"); await Click(w, "OfflineApp"); await Click(w, "Flavors");
        await Type(w, "StagingUrl", "https://staging.example.com/"); Get<Control>(w, "StagingUrl").BringIntoView(); await Take(w, "generator-structure", language, dark); await Click(w, "StateCubit"); await Click(w, "ModelsPlain"); await Click(w, "OfflineApp"); await Click(w, "Flavors");
        await Click(w, "NavSignIn"); await Type(w, "SignInPath", "auth/login"); await Type(w, "SignInRequest", "{\n  \"email\": \"user@example.com\",\n  \"password\": \"secret123\",\n  \"device\": \"=mobile\"\n}");
        await Type(w, "SignInResponse", "{\n  \"access_token\": \"eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.abc\",\n  \"refresh_token\": \"r1\",\n  \"expires_in\": 300,\n  \"user\": {\n    \"id\": 1,\n    \"name\": \"Test User\",\n    \"email\": \"user@example.com\"\n  }\n}"); await Take(w, "generator-sign-in", language, dark);
        await Click(w, "NavToken"); await Type(w, "RefreshPath", "auth/refresh"); await Type(w, "LogoutPath", "auth/logout"); await Click(w, "NavCreate"); await Click(w, "CreateButton"); await Until(() => model.Idle, "create"); await Settle(w); await Take(w, "generator-create", language, dark);
        await Click(w, "NavFeature"); await Click(w, "FByContract"); var contract = Path.Combine(Work, "shop-api.yaml"); File.Copy(Path.Combine(Root, "examples", "shop-api.yaml"), contract, true); model.PickContract = () => Task.FromResult(contract); await Click(w, "FContract"); var f = model.Feature; await Until(() => f.Rows.Count > 5 && f.Summary.Length > 40, "contract"); await Settle(w);
        await Take(w, "generator-contract", language, dark); await Click(w, "FDiff"); await Settle(w); f.Diff.File = f.Diff.Files.First(x => x.Path == "lib/app/router.dart"); await Take(w, "generator-diff", language, dark); w.Close(); await Settle(w);
    }

    static async Task<(AuthServersApp.ServersModel, Window, string)> Started(string life)
    {
        var model = new AuthServersApp.ServersModel(Path.Combine(Work, "account")); var w = new AuthServersApp.MainWindow(model); await Open(w); model.Copy = _ => Task.CompletedTask; model.Browse = _ => Task.FromResult(true);
        await Click(w, "start_jwt_refresh"); await Click(w, "StartButton"); await Until(() => model.Running.Count == 1, "server"); var card = model.Cards.First(c => c.Id == "jwt_refresh"); card.Time.Unit = 0; await Type(w, "time_jwt_refresh", life); await Click(w, "apply_jwt_refresh"); return (model, w, "http://localhost:8001");
    }

    static async Task Servers(string language, bool dark)
    {
        var (model, w, u) = await Started("30"); var r = await Ask(u + "/auth/login", SignIn); var token = Field(r.Text, "access_token");
        await Click(w, "TabData"); await Click(w, "AddData"); await Type(w, "DataPath", "products"); await Type(w, "DataSeed", "[\n  { \"id\": 1, \"title\": \"Phone\", \"price\": 10.5 },\n  { \"id\": 2, \"title\": \"Pen\", \"price\": 2.5 }\n]"); await Type(w, "DataRequest", "{\"title\": \"Pen\", \"price\": 2.5}"); await Take(w, "servers-data", language, dark); await Click(w, "SaveData");
        foreach (var p in new[] { "/products?sort=-price", "/products/1", "/me" }) await Ask(u + p, null, token); await Ask(u + "/products", "{\"title\":\"Lamp\",\"price\":19}", token); await Ask(u + "/products", "{\"title\":\"Lamp\"}", token);
        await Click(w, "TabServers"); model.Cards.First(c => c.Id == "jwt_refresh").Tick(); await Task.Delay(150); await Settle(w); await Take(w, "servers", language, dark);
        await Click(w, "expire_jwt_refresh"); await Ask(u + "/products", null, token); r = await Ask(u + "/auth/refresh", "{\"refresh_token\":\"" + Field(r.Text, "refresh_token") + "\"}"); token = Field(r.Text, "access_token"); await Ask(u + "/products", null, token);
        await Click(w, "TabRequests"); await Until(() => model.Requests.Rows.Count > 8, "requests"); model.Requests.Selected = model.Requests.Rows.First(x => x.Title == "GET /products" && !x.Ok); await Take(w, "servers-monitor", language, dark);
        await Click(w, "TabApis"); await Click(w, "AddApi"); await Type(w, "ApiPath", "coupons/{code}"); await Click(w, "SectionRules"); await Click(w, "AddRule"); var rule = model.Editor.Rules[0]; rule.When = "path.code = EXPIRED"; rule.Status = "422 Unprocessable Entity"; rule.Response.Text = "{\"message\": \"The coupon {{code}} has expired\"}";
        await Click(w, "AddRule"); rule = model.Editor.Rules[1]; rule.When = "header.X-Role != admin\nquery.all exists"; rule.Status = "403 Forbidden"; rule.Response.Text = "{\"message\": \"Not allowed\"}"; await Settle(w); await Take(w, "servers-rules", language, dark); await Click(w, "SaveApi");
        await Click(w, "TabScenarios"); await Click(w, "preset_refresh_fails"); await Take(w, "servers-scenarios", language, dark); model.StopAll(); w.Close(); await Settle(w);
    }

    /// <summary>One animated picture: a token ends, the next request gets a 401, and the refresh gives a new one. Every request is real.</summary>
    static async Task Film(string language, bool dark)
    {
        if (!dark) return;
        var (model, w, u) = await Started("5"); await Click(w, "ClearLog"); var frames = new List<(byte[] Picture, int Time)>(); w.Width = 1180; w.Height = 560; await Settle(w); var card = model.Cards.First(c => c.Id == "jwt_refresh");
        async Task Shot(int ms) { card.Tick(); await Task.Delay(60); await Settle(w); frames.Add((Frame(w, 70), ms)); }
        await Shot(900); var r = await Ask(u + "/auth/login", SignIn); var token = Field(r.Text, "access_token"); await Shot(1100); await Ask(u + "/me", null, token); await Shot(900);
        for (var i = 0; i < 5; i++) { await Task.Delay(940); await Shot(700); }
        await Ask(u + "/me", null, token); await Shot(1500); r = await Ask(u + "/auth/refresh", "{\"refresh_token\":\"" + Field(r.Text, "refresh_token") + "\"}"); await Shot(1300); await Ask(u + "/me", null, Field(r.Text, "access_token")); await Shot(3200);
        var file = Path.Combine(images, language == "ar" ? "ar" : "", "token-refresh.webp"); var size = SKBitmap.DecodeBounds(frames[0].Picture); File.WriteAllBytes(file, Animation(size.Width, size.Height, frames)); Console.WriteLine("token-refresh.webp   " + new FileInfo(file).Length / 1024 + " KB"); model.StopAll(); w.Close(); await Settle(w);
    }

    /// <summary>Puts WebP pictures into one file that repeats. See https://developers.google.com/speed/webp/docs/riff_container.</summary>
    static byte[] Animation(int width, int height, List<(byte[] Picture, int Time)> frames)
    {
        static byte[] N(int v, int bytes) => Enumerable.Range(0, bytes).Select(i => (byte)(v >> 8 * i)).ToArray();
        static byte[] Chunk(string name, params byte[][] parts) { var body = parts.SelectMany(p => p).ToArray(); return Encoding.ASCII.GetBytes(name).Concat(N(body.Length, 4)).Concat(body).Concat(new byte[body.Length % 2]).ToArray(); }
        static byte[] Inside(byte[] file) { for (var at = 12; at < file.Length;) { var name = Encoding.ASCII.GetString(file, at, 4); var n = BitConverter.ToInt32(file, at + 4); if (name is "VP8 " or "VP8L") return file[at..(at + 8 + n + n % 2)]; at += 8 + n + n % 2; } throw new InvalidDataException("no picture"); }
        var all = new List<byte[]> { Encoding.ASCII.GetBytes("WEBP"), Chunk("VP8X", new byte[] { 2, 0, 0, 0 }, N(width - 1, 3), N(height - 1, 3)), Chunk("ANIM", N(0, 4), N(0, 2)) };
        foreach (var f in frames) all.Add(Chunk("ANMF", N(0, 3), N(0, 3), N(width - 1, 3), N(height - 1, 3), N(f.Time, 3), new byte[] { 2 }, Inside(f.Picture)));
        return Chunk("RIFF", all.ToArray());
    }

    static async Task Sdk(string language, bool dark)
    {
        var sdk = Path.Combine(Work, "android-sdk"); var account = Path.Combine(Work, "account"); void Put(string file, string text) { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, text); }
        void Flutter(string root, string version, string dart) { Put(Os.Join(root, "bin/" + Os.Script("flutter")), ""); Put(Os.Join(root, "bin/cache/flutter.version.json"), "{\"flutterVersion\": \"" + version + "\", \"dartSdkVersion\": \"" + dart + "\"}"); Put(Os.Join(root, "packages/flutter_tools/pubspec.yaml"), "name: flutter_tools\n"); Put(Os.Join(root, "packages/flutter_tools/gradle/src/main/kotlin/FlutterExtension.kt"), "val compileSdkVersion: Int = 36\nval minSdkVersion: Int = 24\nval targetSdkVersion: Int = 36\nval ndkVersion: String = \"28.2.13676358\"\n"); }
        var flutter = Path.Combine(Work, "flutter"); Flutter(flutter, "3.50.4", "3.14.4"); Flutter(Path.Combine(Work, "fvm", "versions", "3.35.0"), "3.35.0", "3.9.0"); var jdk = Path.Combine(Work, "jdk-21"); Put(Path.Combine(jdk, "release"), "JAVA_VERSION=\"21.0.5\"\nIMPLEMENTOR=\"Eclipse Adoptium\"\n"); Put(Os.Join(jdk, "bin/" + Os.Program("javac")), "");
        Put(Path.Combine(account, "FlutterSdkManager", "settings.json"), JsonSerializer.Serialize(new { SdkPath = sdk, FlutterPath = Os.Join(flutter, "bin/" + Os.Script("flutter")), Theme = "", JdkRoot = "", Previews = false, UseGoogleTools = false, ExtraJdks = new[] { jdk } }));
        Put(Os.Join(sdk, "platform-tools/source.properties"), "Pkg.Desc=Android SDK Platform-Tools\nPkg.Revision=36.0.0\n"); const string image = "system-images;android-36;google_apis;x86_64"; Put(Os.Join(sdk, image.Replace(';', '/') + "/source.properties"), "Pkg.Revision=1\nPkg.Path=" + image + "\n");
        var home = Path.Combine(Work, "home"); var avds = Path.Combine(home, ".android", "avd"); Put(Path.Combine(avds, "Pixel_9.ini"), "path=" + Path.Combine(avds, "Pixel_9.avd")); Put(Path.Combine(avds, "Pixel_9.avd", "config.ini"), "abi.type=x86_64\nhw.device.name=pixel_9\nimage.sysdir.1=" + image.Replace(';', '/') + "\n");
        // A big file that takes no room on the disk.
        void Big(string file, long bytes) { Directory.CreateDirectory(Path.GetDirectoryName(file)); using var s = File.Create(file); if (Os.Windows) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("fsutil", "sparse setflag \"" + file + "\"") { CreateNoWindow = true, RedirectStandardOutput = true })?.WaitForExit(); s.SetLength(bytes); }
        var gradle = Path.Combine(home, ".gradle"); Big(Path.Combine(gradle, "caches", "9.5.0", "files.bin"), 812_000_000); Big(Path.Combine(gradle, "caches", "modules-2", "libraries.bin"), 1_640_000_000); Big(Path.Combine(gradle, "wrapper", "dists", "gradle-8.14-all", "gradle.bin"), 389_000_000); Big(Path.Combine(home, "local", "Pub", "Cache", "hosted", "packages.bin"), 447_000_000); Big(Path.Combine(home, ".pub-cache", "hosted", "packages.bin"), 447_000_000);
        var shell = new Example(); var model = new AndroidSdkApp.SdkModel(null, "http://127.0.0.1:9/", shell, home, Path.Combine(Work, "fvm")); var w = new AndroidSdkApp.MainWindow(model); await Open(w); await Until(() => !model.Loading && model.Packages.Count > 50, "the official list"); await Settle(w);
        await Take(w, "sdk-home", language, dark); await Click(w, "NavEssentials"); await Click(w, "more_platforms"); await Take(w, "sdk-packages", language, dark); var pages = model.Environment;
        await Click(w, "NavVersions"); await Until(() => pages.Idle, "versions"); await Take(w, "environment-versions", language, dark); await Click(w, "NavDevices"); await Until(() => pages.Idle && pages.Devices.Count == 2, "devices"); await Click(w, "StartLog"); await Until(() => pages.Lines.Count > 1, "log"); await Settle(w); Get<Control>(w, "NavDevices").BringIntoView(); await Take(w, "environment-devices", language, dark);
        await Click(w, "NavSpace"); await Click(w, "MeasureSpace"); await Until(() => pages.Idle && pages.HasSpace, "measure"); await Settle(w); await Click(w, "space_gradle-dist:gradle-8.14-all"); await Take(w, "environment-space", language, dark); w.Close(); await Settle(w);
    }

    /// <summary>Two phones for the page of the devices.</summary>
    class Example : Shell
    {
        public override Task<(int Code, string Text)> Run(string file, IEnumerable<string> args, CancellationToken ct, int seconds = 60, string input = null, Action<string> line = null, string folder = null)
        {
            var all = string.Join(" ", args); var text = all.Contains("devices -l") ? "List of devices attached\nR5CT10ABCDE device model:Pixel_9\n2A111FDH200 unauthorized" : all.Contains("logcat") ? "12-31 16:23:01.123  1  5 I flutter : GET /products -> 401\n12-31 16:23:01.190  1  5 I flutter : POST /auth/refresh -> 200\n12-31 16:23:01.241  1  5 I flutter : GET /products -> 200" : "";
            if (line != null) foreach (var l in text.Split('\n')) line(l); return Task.FromResult((0, text));
        }
        public override bool Exists(string file) { return Path.GetFileNameWithoutExtension(file) is "adb" or "emulator"; }
        public override string Find(string name) { return name; }
    }

    static async Task Doctor(string language, bool dark)
    {
        void Put(string name, string text) { var f = Os.Join(Work, name); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, text); }
        Put("my_shop/pubspec.yaml", "name: my_shop\nenvironment:\n  sdk: ^3.10.0\ndependencies:\n  flutter:\n    sdk: flutter\n"); Put("my_shop/android/settings.gradle.kts", "plugins {\n    id(\"com.android.application\") version \"9.3.1\" apply false\n    id(\"org.jetbrains.kotlin.android\") version \"2.4.20\" apply false\n}\n");
        Put("my_shop/android/app/build.gradle.kts", "android {\n    compileSdk = 36\n    defaultConfig {\n        minSdk = 24\n        targetSdk = 36\n    }\n}\n"); Put("my_shop/android/gradle/wrapper/gradle-wrapper.properties", "distributionUrl=https\\://services.gradle.org/distributions/gradle-9.4.0-all.zip\n");
        foreach (var v in new[] { "21.0.5", "27.0.1" }) { Put("jdk-" + v + "/release", "JAVA_VERSION=\"" + v + "\"\nIMPLEMENTOR=\"Eclipse Adoptium\"\n"); Put("jdk-" + v + "/bin/" + Os.Program("javac"), ""); }
        Put("flutter/version", "3.50.4"); Put("flutter/bin/cache/dart-sdk/version", "3.14.4"); Put("flutter/bin/" + Os.Script("flutter"), ""); Put("android-sdk/licenses/android-sdk-license", "\n24333f8a63b6825ea9c5514f83c2829b004d1fee"); Directory.CreateDirectory(Path.Combine(Work, "android-sdk", "platforms"));
        JdkInfo Jdk(string v) => JdkManager.Read(Path.Combine(Work, "jdk-" + v)); var project = Path.Combine(Work, "my_shop");
        var model = new ProjectDoctorApp.MainModel(Path.Combine(Work, "account"))
        {
            Releases = (_, _) => Task.FromResult(new List<FlutterRelease>()), Repository = () => new Repository(Path.Combine(Work, "cache"), "http://127.0.0.1:9/"),
            Detect = _ => { var m = new Machine { AndroidSdk = Path.Combine(Work, "android-sdk"), Jdks = { Jdk("27.0.1"), Jdk("21.0.5") }, FlutterJdk = Jdk("27.0.1"), FlutterJdkSource = "JAVA_HOME", Flutters = { FlutterSdk.Read(Path.Combine(Work, "flutter"), "PATH") } }; m.Packages = _ => new[] { "platforms;android-36", "build-tools;36.0.0", "cmdline-tools;latest" }.Select(x => new LocalPackage { Path = x, Revision = Revision.Parse("1") }).ToList(); return m; }
        };
        var w = new ProjectDoctorApp.MainWindow(model); await Open(w); model.PickFolder = _ => Task.FromResult(project); await Click(w, "ChooseFirst"); await Until(() => model.Idle && model.HasReport, "check"); await Settle(w); await Take(w, "doctor", language, dark);
        await Click(w, "FixButton"); await Until(() => model.HasDialog, "question"); await Settle(w); await Take(w, "doctor-fix", language, dark); w.Close(); await Settle(w);
    }
}
