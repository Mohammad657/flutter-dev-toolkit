using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Web.Script.Serialization;

namespace FlutterAuthGen
{
    public static class Gui
    {
        static Window window;
        static Runner runner;
        static string lastRoot;
        static FeaturePage feature;

        static T Find<T>(string name) where T : class { return (T)window.FindName(name); }
        static string Text(string name) { return Find<TextBox>(name).Text.Trim(); }
        static bool On(string name) { return Find<CheckBox>(name).IsChecked == true; }

        static readonly string[] Pages = { "PageProject", "PageSignIn", "PageSignUp", "PageToken", "PageCreate", "PageFeature" };
        static readonly string[] Titles = { Lang.T("المشروع"), Lang.T("تسجيل الدخول"), Lang.T("إنشاء حساب"), Lang.T("التوكن والجلسة"), Lang.T("المراجعة والإنشاء"), Lang.T("إضافة ميزة أو API") };
        static readonly string[] Hints =
        {
            Lang.T("اسم المشروع ومكانه والمنصات التي تحتاجها."), Lang.T("الصق مثالًا من الطلب والرد، والأداة تبني الصفحة وطبقات الكود منهما."), Lang.T("صفحة اختيارية لتسجيل مستخدم جديد."),
            Lang.T("كيف تبقى الجلسة، وماذا يحدث عند انتهاء التوكن."), Lang.T("راجع ما اكتشفته الأداة ثم أنشئ المشروع."),
            Lang.T("أضف إلى مشروع أنشأته الأداة: الصق مثال الرد، وتُكتب كل طبقات الـ Clean Architecture.")
        };
        static readonly string[] TokenHints = { Lang.T("تتحدد من بياناتك: إذا كتبت مسار التحديث تُحدَّث الجلسة، وإلا فالتوكن ثابت."), Lang.T("عند انتهاء التوكن يطلب التطبيق توكنًا جديدًا ثم يعيد الطلب."), Lang.T("لا يوجد تحديث. رد 401 يخرج المستخدم.") };

        static void Show(string name, bool on) { Find<UIElement>(name).Visibility = on ? Visibility.Visible : Visibility.Collapsed; }
        static void OnToggle(string name, Action<bool> action) { var c = Find<CheckBox>(name); c.Checked += (s, e) => action(true); c.Unchecked += (s, e) => action(false); }

        [STAThread]
        public static void Main()
        {
            var app = Ui.Start("#1560C4", "#7DB8FF", ThemeChoice.Read());
            window = Ui.Window("MainWindow.xaml");
            Find<Image>("Logo").Source = Ui.Icon();
            ThemeChoice.Attach(Find<Button>("ThemeButton"));
            LanguageChoice.Attach(Find<Button>("LanguageButton"), window);
            if (!Lang.Arabic) Find<ListBox>("AppLanguage").SelectedIndex = 1;
            Find<TextBox>("OutputDir").Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var flutter = Generator.FindFlutter();
            Find<TextBox>("FlutterPath").Text = flutter;
            Find<TextBlock>("FlutterHint").Text = flutter.Length > 0 ? Lang.T("عُثر على Flutter تلقائيًا.")
                : Lang.T("لم أجد Flutter على الجهاز. ثبّته مع Git ثم اختر flutter.bat من مجلد bin. المعاينة تعمل بدونه.");
            foreach (var n in new[] { "SignInRequest", "SignInResponse", "SignUpRequest", "SignUpResponse", "FRequest", "FResponse" }) CheckJson(n);
            Find<TextBox>("SignInRequest").Text = "{\n  \"email\": \"user@example.com\",\n  \"password\": \"secret\"\n}";

            var nav = Find<ListBox>("Nav");
            nav.SelectionChanged += (s, e) => ShowPage(nav.SelectedIndex);
            Find<Button>("BackButton").Click += (s, e) => nav.SelectedIndex--;
            Find<Button>("NextButton").Click += (s, e) => nav.SelectedIndex++;
            Find<Button>("BrowseOutput").Click += (s, e) =>
            {
                var p = Ui.PickFolder(window, Lang.T("اختر مجلد الحفظ"), Text("OutputDir"));
                if (p != null) Find<TextBox>("OutputDir").Text = p;
            };
            Find<Button>("BrowseFlutter").Click += (s, e) =>
            {
                var d = new Microsoft.Win32.OpenFileDialog { Filter = "flutter.bat|flutter.bat" };
                if (d.ShowDialog(window) == true) Find<TextBox>("FlutterPath").Text = d.FileName;
            };
            OnToggle("SignUpEnabled", on => Show("SignUpPanel", on));
            OnToggle("FixPaths", on => Show("PathsPanel", on));
            var mode = Find<ListBox>("TokenMode");
            Action token = () => { Show("RefreshPanel", mode.SelectedIndex != 2); Find<TextBlock>("TokenHint").Text = TokenHints[mode.SelectedIndex]; };
            mode.SelectionChanged += (s, e) => token();
            token();
            Find<Button>("AnalyzeButton").Click += (s, e) => Analyze();
            Find<Button>("CreateButton").Click += (s, e) => Start(false);
            Find<Button>("PreviewButton").Click += (s, e) => Start(true);
            Find<Button>("CancelButton").Click += (s, e) => { if (runner != null) runner.Cancel(); };
            Find<Button>("OpenButton").Click += (s, e) => { if (Directory.Exists(lastRoot)) Process.Start("explorer.exe", "\"" + lastRoot + "\""); };
            feature = new FeaturePage(window, ShowStatus, () => Text("FlutterPath"), on => Find<ListBox>("Nav").IsEnabled = !on);
            window.Closing += (object s, CancelEventArgs e) => { feature.Cancel(); if (runner != null) runner.Cancel(); };
            ShowPage(0);
            app.Run(window);
        }

        static void ShowPage(int i)
        {
            for (var n = 0; n < Pages.Length; n++) Show(Pages[n], n == i);
            Find<TextBlock>("PageTitle").Text = Titles[i];
            Find<TextBlock>("PageHint").Text = Hints[i];
            var last = Pages[i] == "PageCreate"; var adding = Pages[i] == "PageFeature";
            Show("NextButton", !last && !adding);
            Show("FeatureButtons", adding);
            Show("CreateButtons", last);
            Find<Button>("BackButton").Visibility = i == 0 || adding ? Visibility.Hidden : Visibility.Visible;
            ShowStatus("", true);
            if (last) Analyze();
            feature.SetShown(adding);
        }

        static void Analyze()
        {
            try { Find<TextBlock>("Summary").Text = Analyzer.Run(Read()).Summary().Trim(); ShowStatus("", true); }
            catch (InputException x) { Find<TextBlock>("Summary").Text = Lang.T("أكمل البيانات أولًا."); ShowStatus(x.Message, false); }
        }

        /// <summary>Says above the field whether the pasted JSON can be read.</summary>
        static void CheckJson(string name)
        {
            var box = Find<TextBox>(name); var label = Find<TextBlock>(name + "Check");
            box.TextChanged += (s, e) =>
            {
                var ok = false;
                try { ok = new JavaScriptSerializer().DeserializeObject(box.Text) != null; }
                catch (ArgumentException) { }
                catch (InvalidOperationException) { }
                label.Text = box.Text.Trim().Length == 0 ? "" : ok ? Lang.T("JSON صالح") : Lang.T("JSON غير مكتمل");
                label.SetResourceReference(TextBlock.ForegroundProperty, ok ? "Ok" : "Warn");
            };
        }

        static GenConfig Read()
        {
            var fix = On("FixPaths");
            var platforms = new[] { "Android", "Ios", "Web", "Windows" }.Where(p => On("P" + p)).Select(p => p.ToLowerInvariant());
            return new GenConfig
            {
                ProjectName = Text("ProjectName"), Org = Text("Org"), OutputDir = Text("OutputDir"), FlutterPath = Text("FlutterPath"), BaseUrl = Text("BaseUrl"),
                Platforms = string.Join(",", platforms), Language = Find<ListBox>("AppLanguage").SelectedIndex == 0 ? "ar" : "en",
                SignInPath = Text("SignInPath"), SignInRequest = Text("SignInRequest"), SignInResponse = Text("SignInResponse"), SignInForm = On("SignInForm"),
                SignUpEnabled = On("SignUpEnabled"), SignUpPath = Text("SignUpPath"), SignUpRequest = Text("SignUpRequest"), SignUpResponse = Text("SignUpResponse"), SignUpForm = On("SignUpForm"),
                TokenMode = new[] { "auto", "refresh", "permanent" }[Find<ListBox>("TokenMode").SelectedIndex],
                RefreshPath = Text("RefreshPath"), RefreshRequest = Text("RefreshRequest"), RefreshResponse = Text("RefreshResponse"), LogoutPath = Text("LogoutPath"),
                AccessTokenPath = fix ? Text("AccessTokenPath") : "", RefreshTokenPath = fix ? Text("RefreshTokenPath") : "", UserPath = fix ? Text("UserPath") : ""
            };
        }

        static void ShowStatus(string text, bool ok)
        {
            var t = Find<TextBlock>("Status");
            t.Text = text;
            t.SetResourceReference(TextBlock.ForegroundProperty, ok ? "Ok" : "Bad");
        }

        static void Append(string line)
        {
            window.Dispatcher.BeginInvoke(new Action(() => { var l = Find<TextBox>("Log"); l.AppendText(line + "\n"); l.ScrollToEnd(); }));
        }

        static void Busy(bool busy)
        {
            Find<Button>("CreateButton").IsEnabled = Find<Button>("PreviewButton").IsEnabled = !busy;
            Show("CancelButton", busy);
            if (busy) Show("OpenButton", false);
            Find<ListBox>("Nav").IsEnabled = Find<Button>("BackButton").IsEnabled = !busy;
        }

        static void Start(bool preview)
        {
            var config = Read();
            var r = runner = new Runner(Append);
            Find<TextBox>("Log").Clear();
            Busy(true);
            ShowStatus(Lang.T("جارٍ العمل..."), true);
            var thread = new Thread(() =>
            {
                string message; var ok = false;
                try
                {
                    if (preview) { Generator.Preview(config, Append); ok = true; message = Lang.T("كُتب كود المعاينة (lib وtest فقط)."); }
                    else { ok = Generator.Create(config, Append, r); message = ok ? Lang.T("المشروع جاهز، والفحص والاختبارات ناجحة.") : Lang.T("أُنشئ المشروع، لكن الفحص أظهر مشاكل. راجع السجل."); }
                }
                catch (InputException x) { message = x.Message; }
                catch (Exception x) { message = Lang.T("خطأ غير متوقع: ") + x.Message; Append(x.ToString()); }
                window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    runner = null;
                    Busy(false);
                    ShowStatus(message, ok);
                    lastRoot = Path.Combine(config.OutputDir, config.ProjectName);
                    Show("OpenButton", Directory.Exists(lastRoot));
                    if (!preview && Directory.Exists(lastRoot)) feature.SetProject(lastRoot);
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }
    }
}