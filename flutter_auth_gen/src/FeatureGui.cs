using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace FlutterAuthGen
{
    /// <summary>The page that adds a feature or a request to an existing project.</summary>
    class FeaturePage
    {
        static readonly string[] Methods = { "GET", "POST", "PUT", "PATCH", "DELETE" };
        static readonly string[] BodyTypes = { "json", "multipart", "urlencoded" };

        readonly Window window;
        readonly Action<string, bool> status;
        readonly Func<string> flutter;
        readonly Action<bool> busy;
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        FeaturePlan last;
        Runner runner;
        bool shown, failed;

        T Find<T>(string name) where T : class { return Ui.Find<T>(window, name); }
        string Text(string name) { return Find<TextBox>(name).Text.Trim(); }
        bool On(string name) { return Find<CheckBox>(name).IsChecked == true; }
        void Show(string name, bool on) { Find<UIElement>(name).Visibility = on ? Visibility.Visible : Visibility.Collapsed; }
        bool Existing { get { return Find<ListBox>("FTarget").SelectedIndex == 1; } }
        string Method { get { return Methods[Math.Max(0, Find<ListBox>("FMethod").SelectedIndex)]; } }

        static string SavedPath { get { return Path.Combine(Environment.GetEnvironmentVariable("APPDATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"FlutterAuthGen\project.txt"); } }

        public FeaturePage(Window window, Action<string, bool> status, Func<string> flutter, Action<bool> busy)
        {
            this.window = window; this.status = status; this.flutter = flutter; this.busy = busy;
            timer.Tick += (s, e) => { timer.Stop(); if (shown) Update(); };
            foreach (var n in new[] { "FName", "FPath", "FRequest", "FResponse", "FTitle", "FAction", "FModel", "FData" }) Find<TextBox>(n).TextChanged += (s, e) => Later();
            Find<TextBox>("FProject").TextChanged += (s, e) => LoadProject();
            foreach (var n in new[] { "FTarget", "FMethod", "FBody" }) Find<ListBox>(n).SelectionChanged += (s, e) => Layout();
            Find<ComboBox>("FList").SelectionChanged += (s, e) => Later();
            foreach (var n in new[] { "FPage", "FNames" }) { Find<CheckBox>(n).Checked += (s, e) => Layout(); Find<CheckBox>(n).Unchecked += (s, e) => Layout(); }
            Find<Button>("BrowseProject").Click += (s, e) =>
            {
                var p = Ui.PickFolder(window, Lang.T("اختر مجلد المشروع"), Text("FProject"));
                if (p != null) Find<TextBox>("FProject").Text = p;
            };
            Find<Button>("FAdd").Click += (s, e) => Add();
            Find<Button>("FUndo").Click += (s, e) => Undo();
            Find<Button>("FCancel").Click += (s, e) => Cancel();
            try { if (File.Exists(SavedPath)) Find<TextBox>("FProject").Text = File.ReadAllText(SavedPath).Trim(); }
            catch (IOException) { }
            Layout();
        }

        public void SetProject(string path) { Find<TextBox>("FProject").Text = path; }
        public void Cancel() { if (runner != null) runner.Cancel(); }

        public void SetShown(bool on)
        {
            shown = on;
            if (!on) return;
            LoadProject();
            Update();
        }

        void Later() { timer.Stop(); timer.Start(); }

        void Layout()
        {
            Show("FName", !Existing); Show("FList", Existing);
            Find<TextBlock>("FNameLabel").Text = Existing ? Lang.T("الميزة") : Lang.T("اسم الميزة بالإنجليزية");
            var body = Method != "GET" && Method != "DELETE";
            Show("FRequestPanel", body);
            Find<ColumnDefinition>("FRequestColumn").Width = body ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            Find<TextBlock>("FResponseLabel").Text = Method == "GET" ? Lang.T("مثال الرد") : Lang.T("مثال الرد (اختياري)");
            Show("FPageCard", Method != "DELETE");
            Show("FTitlePanel", On("FPage"));
            Show("FNamesPanel", On("FNames"));
            Later();
        }

        void LoadProject()
        {
            var hint = Find<TextBlock>("FProjectHint"); var list = Find<ComboBox>("FList");
            var selected = list.SelectedItem as string;
            try
            {
                var features = Features.List(Text("FProject"));
                hint.Text = Lang.T("الميزات الموجودة: ") + (features.Count == 0 ? Lang.T("لا شيء") : "\u200E" + string.Join(", ", features) + "\u200E");
                hint.SetResourceReference(TextBlock.ForegroundProperty, "Text2");
                list.ItemsSource = features;
                list.SelectedItem = features.Contains(selected) ? selected : null;
            }
            catch (Exception e)
            {
                if (!(e is InputException || e is IOException || e is UnauthorizedAccessException || e is ArgumentException)) throw;
                hint.Text = Text("FProject").Length == 0 ? Lang.T("اختر مشروعًا أنشأته بهذه الأداة.") : e.Message;
                hint.SetResourceReference(TextBlock.ForegroundProperty, Text("FProject").Length == 0 ? "Text2" : "Bad");
                list.ItemsSource = null;
            }
            Later();
        }

        FeatureConfig Read()
        {
            var names = On("FNames");
            return new FeatureConfig
            {
                ProjectDir = Text("FProject"), FlutterPath = flutter(), NewFeature = !Existing, Feature = Existing ? Find<ComboBox>("FList").SelectedItem as string ?? "" : Text("FName"),
                Method = Method, Path = Text("FPath"), Request = Text("FRequest"), Response = Text("FResponse"), BodyType = BodyTypes[Math.Max(0, Find<ListBox>("FBody").SelectedIndex)],
                Page = On("FPage"), PageTitle = Text("FTitle"), ActionName = names ? Text("FAction") : "", ModelName = names ? Text("FModel") : "", DataPath = names ? Text("FData") : ""
            };
        }

        FeaturePlan Plan(bool report)
        {
            string problem;
            try { var p = Features.Plan(Read()); Find<TextBlock>("FSummary").Text = p.Summary; if (failed) { failed = false; status("", true); } return p; }
            catch (InputException e) { problem = e.Message; }
            catch (IOException e) { problem = e.Message; }
            catch (UnauthorizedAccessException e) { problem = e.Message; }
            Find<TextBlock>("FSummary").Text = problem;
            if (report) { status(problem, false); failed = true; }
            return null;
        }

        void Update() { if (runner == null) Plan(false); }

        void Append(string line) { window.Dispatcher.BeginInvoke(new Action(() => { var l = Find<TextBox>("FLog"); l.AppendText(line + "\n"); l.ScrollToEnd(); })); }

        void SetBusy(bool on)
        {
            busy(on);
            Find<UIElement>("FAdd").IsEnabled = !on;
            foreach (var n in new[] { "FProject", "BrowseProject", "FTarget", "FName", "FList" }) Find<UIElement>(n).IsEnabled = !on;
            Show("FCancel", on);
            Show("FUndo", !on && last != null);
        }

        void Add()
        {
            var plan = Plan(true);
            if (plan == null) return;
            var path = flutter();
            try { Directory.CreateDirectory(Path.GetDirectoryName(SavedPath)); File.WriteAllText(SavedPath, plan.Root); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            var r = runner = new Runner(Append);
            Find<TextBox>("FLog").Clear();
            SetBusy(true);
            status(Lang.T("جارٍ الإضافة والفحص..."), true);
            var thread = new Thread(() =>
            {
                string message; var ok = false; var written = true;
                try { ok = plan.Apply(path, Append, r); message = ok ? Lang.T("أُضيف الطلب، والفحص ناجح.") : Lang.T("أُضيف الطلب، لكن الفحص لم ينجح كله. راجع السجل."); }
                catch (InputException x) { written = plan.Written; message = written ? x.Message + Lang.T(" الملفات أُضيفت، ويمكنك التراجع.") : x.Message; }
                catch (Exception x) { written = plan.Written; message = Lang.T("خطأ غير متوقع: ") + x.Message; Append(x.ToString()); }
                window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    runner = null;
                    if (written)
                    {
                        last = plan;
                        if (plan.Route != null) Append(Lang.T("لفتح الصفحة: ") + plan.Route);
                        // The next request usually goes into the same feature.
                        LoadProject();
                        Find<ListBox>("FTarget").SelectedIndex = 1;
                        var list = Find<ComboBox>("FList");
                        list.SelectedItem = list.Items.Cast<string>().FirstOrDefault(f => plan.Created.Keys.Any(k => k.StartsWith("lib/features/" + f + "/")));
                        Find<TextBox>("FPath").Clear(); Find<TextBox>("FRequest").Clear(); Find<TextBox>("FResponse").Clear(); Find<TextBox>("FTitle").Clear();
                        Find<TextBox>("FAction").Clear(); Find<TextBox>("FModel").Clear(); Find<TextBox>("FData").Clear();
                    }
                    SetBusy(false);
                    status(message + (written && plan.Route != null ? Lang.T("\nلفتح الصفحة: \u200E") + plan.Route + "\u200E" : ""), ok);
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }

        void Undo()
        {
            try { last.Undo(); }
            catch (InputException e) { status(Lang.T("لم أتراجع. راجع السجل."), false); Append(e.Message); return; }
            catch (IOException e) { status(e.Message, false); return; }
            last = null;
            Show("FUndo", false);
            LoadProject();
            status(Lang.T("أُزيلت الإضافة، وعاد المشروع كما كان."), true);
        }
    }
}
