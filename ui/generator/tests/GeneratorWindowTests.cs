using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AuthGeneratorApp;
using static Harness;

/// <summary>The same checks as in gui.ps1 -Part gen and -Part feature, and more, on every system. A pretend Flutter stands in for the real one.</summary>
static class GeneratorWindowTests
{
    class Setup { public static AppBuilder BuildAvaloniaApp() { return Without<App>(); } }
    static Task Main(string[] a) { return Run(a, typeof(Setup), Window); }

    const string SignIn = "{\n  \"data\": {\n    \"access_token\": \"eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.abc\",\n    \"refresh_token\": \"r1\",\n    \"user\": { \"id\": 1, \"name\": \"Test\" }\n  }\n}";

    /// <summary>create makes the folders that the real one makes. A file named slow.txt or fail.txt next to it changes the answer.</summary>
    static string Flutter(string folder)
    {
        var bin = Path.Combine(folder, "flutter sdk", "bin"); Directory.CreateDirectory(bin); var file = Path.Combine(bin, Os.Script("flutter"));
        File.WriteAllText(file, Os.Windows
            ? "@echo off\r\nif exist \"%~dp0slow.txt\" ping -n 30 127.0.0.1 >nul\r\nif \"%1\"==\"analyze\" if exist \"%~dp0fail.txt\" exit /b 1\r\nif not \"%1\"==\"create\" exit /b 0\r\n:next\r\nset last=%~1\r\nshift\r\nif not \"%~1\"==\"\" goto next\r\nmd \"%last%\\lib\" \"%last%\\test\" \"%last%\\android\\app\\src\\main\"\r\necho name: %last%> \"%last%\\pubspec.yaml\"\r\n(echo dependencies:& echo   dio: ^^5.0.0& echo   get_it: ^^9.0.0& echo   go_router: ^^18.0.0& echo   flutter_bloc: ^^9.0.0)>> \"%last%\\pubspec.yaml\"\r\necho void main() {}> \"%last%\\lib\\main.dart\"\r\n"
            : "#!/bin/sh\nhere=$(dirname \"$0\")\n[ -f \"$here/slow.txt\" ] && sleep 30\n[ \"$1\" = analyze ] && [ -f \"$here/fail.txt\" ] && exit 1\n[ \"$1\" = create ] || exit 0\nfor last; do :; done\nmkdir -p \"$last/lib\" \"$last/test\" \"$last/android/app/src/main\"\necho \"name: $last\" > \"$last/pubspec.yaml\"\nprintf 'dependencies:\\n  dio: ^5.0.0\\n  get_it: ^9.0.0\\n  go_router: ^18.0.0\\n  flutter_bloc: ^9.0.0\\n' >> \"$last/pubspec.yaml\"\necho 'void main() {}' > \"$last/lib/main.dart\"\n");
        Os.SetMode(file, 0x1ED); return file;
    }
    static string Tree(string root) { return string.Join("\n", Directory.GetFiles(root, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).Select(f => f + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))))); }

    static async Task Window(string language, bool dark)
    {
        var folder = Path.Combine(Work, language + (dark ? "-dark" : "-light")); Directory.CreateDirectory(Path.Combine(folder, "out")); Environment.SetEnvironmentVariable("LOCALAPPDATA", Path.Combine(folder, "local")); Environment.SetEnvironmentVariable(Os.Windows ? "APPDATA" : "XDG_CONFIG_HOME", Path.Combine(folder, "account"));
        var flutter = Flutter(folder); var model = new GeneratorModel(Path.Combine(folder, "settings"), flutter); var w = new MainWindow(model); w.Show(); await Settle(w);
        string opened = null; model.OpenFolder = p => { opened = p; return Task.CompletedTask; }; model.PickFolder = _ => Task.FromResult(Path.Combine(folder, "out"));
        Check("the direction and the language of the app follow the window", w.FlowDirection == (language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight) && model.AppLanguage == (language == "ar" ? 0 : 1));
        await Type(w, "ProjectName", "gui_demo"); await Type(w, "BaseUrl", "https://api.example.com/"); await Click(w, "BrowseOutput"); Check("the folder is chosen", model.OutputDir == Path.Combine(folder, "out")); Page(w, "1-project", language, dark);

        await Click(w, "NextButton"); await Type(w, "SignInResponse", "{\"data\": {"); Check("broken JSON is noticed", model.SignInResponse.Bad && Get<TextBlock>(w, "SignInResponseCheck").Text.Length > 3);
        await Click(w, "NavCreate"); Check("the review explains what is wrong", model.StatusBad && Get<TextBlock>(w, "Status").Text.Length > 5);
        await Click(w, "CreateButton"); await Until(() => model.Idle, "refused"); Check("nothing is made from wrong data", model.StatusBad && Directory.GetFileSystemEntries(Path.Combine(folder, "out")).Length == 0);
        await Click(w, "NavSignIn"); await Type(w, "SignInResponse", SignIn); Check("valid JSON is noticed", model.SignInResponse.Good); Page(w, "2-sign-in", language, dark);
        await Click(w, "NavSignUp"); Check("sign up is optional", !Shown(Get<Control>(w, "SignUpPanel"))); await Click(w, "SignUpEnabled"); await Type(w, "SignUpRequest", "{\"name\": \"Test\", \"email\": \"a@b.co\", \"password\": \"secret\"}"); await Type(w, "SignUpResponse", "{\"message\": \"ok\"}"); Page(w, "3-sign-up", language, dark);
        await Click(w, "NavToken"); await Click(w, "TokenPermanent"); Check("a permanent token has no refresh", !Shown(Get<Control>(w, "RefreshPanel"))); model.TokenMode = 0; await Settle(w); await Type(w, "RefreshPath", "auth/refresh");
        await Click(w, "FixPaths"); await Type(w, "AccessTokenPath", "data.nothing"); Page(w, "4-token", language, dark); await Click(w, "NavCreate"); Check("a wrong place of the token is explained", model.StatusBad, model.Summary);
        await Click(w, "NavToken"); await Click(w, "FixPaths"); await Click(w, "NavCreate"); Check("the review shows the found token", model.StatusOk && model.Summary.Contains("data.access_token"), model.Summary + model.Status);

        await Click(w, "PreviewButton"); await Until(() => model.Idle, "preview"); await Settle(w); var demo = Path.Combine(folder, "out", "gui_demo"); var files = Directory.GetFiles(demo, "*.dart", SearchOption.AllDirectories);
        Check("the preview writes the code of the project", model.StatusOk && files.Length > 20 && files.Any(f => f.Contains("sign_up")) && files.Any(f => File.ReadAllText(f).Contains("auth/refresh")) && model.Log.Text.Length > 10, model.Status);
        Check("the language of the app is in the code", files.Any(f => Regex.IsMatch(File.ReadAllText(f), "[\u0600-\u06FF]")) == (language == "ar")); Page(w, "5-create", language, dark);
        await Click(w, "OpenButton"); for (var i = 0; i < 40 && opened == null; i++) await Task.Delay(25); Check("the folder opens", opened == demo, "opened " + opened + ", can open " + model.CanOpen + ", button " + Get<Button>(w, "OpenButton").Bounds + " " + Get<Button>(w, "OpenButton").IsEffectivelyEnabled + " " + Shown(Get<Button>(w, "OpenButton")));
        await Click(w, "CreateButton"); await Until(() => model.Idle, "used folder"); Check("a folder that is not empty is not touched", model.StatusBad && Directory.GetFiles(demo, "*.dart", SearchOption.AllDirectories).Length == files.Length);

        // The structure of the app, saved for another project
        await Click(w, "NavProject"); await Click(w, "StateRiverpod"); await Click(w, "ModelsFreezed"); await Click(w, "OfflineApp"); await Click(w, "Flavors"); await Type(w, "StagingUrl", "https://staging.example.com"); Page(w, "1b-structure", language, dark);
        await Type(w, "PresetName", "a/b"); await Click(w, "SavePreset"); Check("a wrong name of a preset is explained", model.StatusBad && model.PresetNames.Count == 0); await Type(w, "PresetName", "My shop"); await Click(w, "SavePreset"); Check("a preset is saved", model.StatusOk && model.PresetNames.Single() == "My shop" && !File.ReadAllText(Path.Combine(folder, "settings", "presets", "My shop.json")).Contains(folder.Replace("\\", "\\\\")), model.Status);
        await Click(w, "StateCubit"); await Click(w, "ModelsPlain"); await Click(w, "OfflineApp"); await Click(w, "Flavors"); var name = model.ProjectName; var second = new GeneratorModel(Path.Combine(folder, "settings"), flutter) { ProjectName = "other", Preset = "My shop" };
        Check("another project uses it", second.State == 2 && second.Models == 2 && second.OfflineApp && second.Flavors && second.StagingUrl == "https://staging.example.com" && second.ProjectName == "other" && second.SignInResponse.Text == model.SignInResponse.Text, second.Status);
        model.PickFolder = _ => Task.FromResult(Path.Combine(folder, "my templates")); await Click(w, "SaveTemplates"); Check("the templates are copied", model.StatusOk && File.Exists(Path.Combine(folder, "my templates", "feature", "guard.ftmpl")), model.Status); await Type(w, "Templates", "");

        // The other ways of signing in
        await Click(w, "NavToken"); await Click(w, "AuthCookie"); Check("a cookie has no refresh", !Shown(Get<Control>(w, "RefreshPanel")) && model.AuthHint.Contains("cookie", StringComparison.OrdinalIgnoreCase)); await Click(w, "NavCreate"); await Settle(w); Check("the review names the cookie", model.StatusOk && model.Summary.Contains("Session Cookie"), model.Summary + model.Status);
        await Click(w, "NavToken"); await Click(w, "AuthKey"); await Type(w, "KeyHeader", "bad header"); await Click(w, "NavCreate"); await Settle(w); Check("a wrong header is explained", model.StatusBad && model.Status.Contains("X-API-Key"), model.Status); await Click(w, "NavToken"); await Type(w, "KeyHeader", "X-Shop-Key"); await Click(w, "SendsCode"); Page(w, "4b-kinds", language, dark);
        await Click(w, "NavCreate"); await Settle(w); Check("a code needs a field of the sign-in", model.StatusBad && model.Status.Contains("phone"), model.Status); await Click(w, "NavToken"); await Type(w, "CodeRequest", "{\"email\": \"user@example.com\"}"); await Click(w, "NavCreate"); await Settle(w); Check("a code first", model.StatusOk && model.Summary.Contains("X-Shop-Key") && model.Summary.Contains("email"), model.Summary + model.Status);
        await Click(w, "NavToken"); await Click(w, "SendsCode"); await Click(w, "AuthBearer"); Check("Bearer again", Shown(Get<Control>(w, "RefreshPanel")));
        await Click(w, "InBrowser"); await Click(w, "NavCreate"); await Settle(w); Check("the browser needs a client ID", model.StatusBad && model.Status.Contains("Client ID", StringComparison.OrdinalIgnoreCase), model.Status); await Click(w, "NavToken"); await Type(w, "ClientId", "my-app"); Page(w, "4c-browser", language, dark); var joins = model.SignUpEnabled; model.SignUpEnabled = false; await Click(w, "NavCreate"); await Settle(w);
        Check("the review names the address to come back to", model.Summary.Contains("://signin"), model.Summary + model.Status); model.SignUpEnabled = joins; await Click(w, "NavToken"); await Click(w, "InBrowser");

        // A project with the pretend Flutter
        await Click(w, "NavProject"); await Type(w, "ProjectName", "real_demo"); await Click(w, "NavCreate");
        var slow = Path.Combine(Path.GetDirectoryName(flutter), "slow.txt"); File.WriteAllText(slow, ""); var clock = System.Diagnostics.Stopwatch.StartNew();
        await Click(w, "CreateButton"); Check("other pages wait while it works", !Get<Control>(w, "Nav").IsEffectivelyEnabled && Shown(Get<Control>(w, "CancelButton"))); await Task.Delay(300); await Click(w, "CancelButton"); await Until(() => model.Idle, "cancel"); File.Delete(slow);
        Check("creating can be canceled", clock.Elapsed.TotalSeconds < 10 && model.StatusBad, model.Status);
        await Click(w, "CreateButton"); await Until(() => model.Idle, "create"); await Settle(w); var root = Path.Combine(folder, "out", "real_demo");
        Check("the project is created and checked", model.StatusOk && File.ReadAllText(Path.Combine(root, "lib", "main.dart")).Length > 50 && model.Log.Text.Contains("> flutter analyze"), model.Status + model.Log.Text);

        // A feature in it
        await Click(w, "NavFeature"); var f = model.Feature; Check("the new project is chosen for features", f.Project == root && !f.HintBad && f.Hint.Contains("auth, home"), f.Hint);
        await Type(w, "FProject", folder); Check("a folder that is no project is explained", f.HintBad && f.Hint.Contains("pubspec"), f.Hint); await Type(w, "FProject", root);
        var start = Tree(root); await Type(w, "FName", "products"); await Type(w, "FPath", "products?page=1"); await Type(w, "FResponse", "{\"data\": ["); await Click(w, "FAdd"); await Until(() => model.Idle, "refused");
        Check("broken JSON changes nothing", Tree(root) == start && model.StatusBad && model.Status.Contains("JSON"), model.Status);
        await Type(w, "FResponse", "{\"data\": [{\"id\": 1, \"title\": \"Phone\", \"price\": 10.5}]}"); await Until(() => f.Summary.Contains("List<Product>"), "summary"); Check("the summary shows the model", true); Page(w, "6-feature", language, dark);
        await Click(w, "FAdd"); await Until(() => model.Idle, "add"); await Settle(w); var first = Tree(root);
        Check("the feature is added and checked", model.StatusOk && first != start && File.Exists(Os.Join(root, "lib/features/products/domain/entities/product.dart")) | Directory.Exists(Os.Join(root, "lib/features/products")) && model.Status.Contains("context.push"), model.Status + f.Log.Text);
        Check("the feature is chosen for the next request", f.IsOld && f.Chosen == "products" && f.Path == "" && f.CanUndo);
        await Click(w, "FPost"); await Type(w, "FPath", "products"); await Type(w, "FRequest", "{\"title\": \"Phone\", \"price\": 10.5}"); await Until(() => f.Summary.Contains("price: double"), "summary of the request"); Page(w, "7-request", language, dark);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(flutter), "fail.txt"), ""); await Click(w, "FAdd"); await Until(() => model.Idle, "add request"); await Settle(w); Check("a failed check is not hidden", model.StatusBad && f.CanUndo && Tree(root) != first, model.Status);
        await Click(w, "FUndo"); Check("undo gives back every file", Tree(root) == first && f.CanUndo, model.Status);
        // Several requests of a contract, first as a diff
        File.Delete(Path.Combine(Path.GetDirectoryName(flutter), "fail.txt"));
        var examples = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(examples, "examples"))) examples = Path.GetDirectoryName(examples);
        await Click(w, "FByContract"); await Click(w, "FAdd"); await Settle(w); Check("a missing contract is explained", model.StatusBad && Tree(root) == first, model.Status);
        model.PickContract = () => Task.FromResult(Path.Combine(examples, "examples", "project.json")); await Click(w, "FContract"); await Settle(w); Check("a file that is no contract is explained", model.StatusBad && !f.HasContract, model.Status);
        model.PickContract = () => Task.FromResult(Path.Combine(examples, "examples", "shop-api.yaml")); await Click(w, "FContract"); await Until(() => f.Rows.Count == 12, "contract"); await Settle(w);
        Check("what the app has is not offered", f.Rows.Count(r => r.Can) == 10 && f.Rows.Where(r => !r.Can).All(r => !r.Chosen && r.Note.Length > 5), string.Join(", ", f.Rows.Where(r => r.Can).Select(r => r.Text)));
        await Click(w, "FNone"); await Until(() => f.Rows.All(r => !r.Chosen), "none"); await Click(w, "FAdd"); await Settle(w); Check("nothing chosen is explained", model.StatusBad && Tree(root) == first); await Click(w, "FAll"); await Click(w, "request_delete_products_id"); await Settle(w); Check("one request can be left out", f.Rows.Count(r => r.Chosen) == 9);
        await Until(() => f.Summary.Contains("getOrders"), "summary of the contract"); Page(w, "7b-contract", language, dark);
        await Click(w, "FDiff"); await Settle(w); Check("the diff is shown and nothing is written", f.HasDiff && Tree(root) == first && f.Diff.Files.Any(x => x.Path == "lib/app/router.dart" && !x.IsNew && x.Lines.Any(l => l.Added)) && f.Diff.Files.Any(x => x.IsNew)); f.Diff.File = f.Diff.Files.First(x => x.Path == "lib/app/router.dart"); await Settle(w); Page(w, "7c-diff", language, dark);
        await Click(w, "DiffClose"); Check("back from the diff", !f.HasDiff); await Click(w, "FDiff"); await Click(w, "DiffAdd"); await Until(() => model.Idle, "add contract"); await Settle(w); Check("the whole contract is added", model.StatusOk && File.Exists(Os.Join(root, "lib/features/orders/presentation/pages/get_orders_page.dart")) && File.Exists(Os.Join(root, "lib/features/products/presentation/pages/update_product_page.dart")), model.Status + f.Log.Text);
        Check("only the one that was left out is offered now", f.Rows.Count(r => r.Can) == 1, string.Join(", ", f.Rows.Where(r => r.Can).Select(r => r.Text)));
        var later = new GeneratorModel(Path.Combine(folder, "settings"), flutter) { }; Check("undo is there after a restart", later.Feature.Project == root && later.Feature.CanUndo); later.Feature.Undo(); Check("and gives back every file", Tree(root) == first, later.Status); f.SetShown(true); await Settle(w);
        await Click(w, "FByHand");

        var next = await OtherLanguage<MainWindow>(w); Check("the language changes and the fields stay", next.FlowDirection != w.FlowDirection && Toolkit.Bidi.Plain(Get<TextBlock>(next, "PageTitle").Text) == model.PageTitle && f.Project == root && model.ProjectName == "real_demo"); w = (MainWindow)next;
        w.Width = 920; w.Height = 620; Lang.Use(language == "ar" ? "en" : "ar"); await Settle(w); foreach (var p in new[] { 0, 3, 5 }) { model.Page = p; await Settle(w); Page(w, "8-small-" + p, language == "ar" ? "en" : "ar", dark); }
        Check("the project is remembered", new GeneratorModel(Path.Combine(folder, "settings"), flutter).Feature.Project == root);
        var notes = Path.Combine(folder, "notes"); Directory.CreateDirectory(notes); var own = Path.Combine(notes, "servers.json"); File.WriteAllText(own, "{}"); File.WriteAllText(Path.Combine(notes, "project.txt"), own); Check("the file of the test servers is not taken for an app", new GeneratorModel(notes, flutter).Feature.Project == "");
        File.WriteAllText(Path.Combine(notes, "project.txt"), root); Check("the app from before 1.2.1 is found", new GeneratorModel(notes, flutter).Feature.Project == root);
        w.Close(); await Settle(w);
    }
}
