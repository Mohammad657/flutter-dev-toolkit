using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Toolkit;

namespace AuthGeneratorApp
{
    public partial class MainWindow : ToolWindow
    {
        readonly GeneratorModel model;
        public MainWindow() : this(new GeneratorModel()) { } // for the designer

        public MainWindow(GeneratorModel model)
        {
            this.model = model; DataContext = model;
            InitializeComponent();
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://AuthGeneratorApp/auth.png")));
            AppArabic.Content = "\u0627\u0644\u0639\u0631\u0628\u064A\u0629"; // the name of the language in that language
            // Braces have a meaning in layout files.
            RefreshNote.Text = Lang.T("إذا تركت الطلب فارغًا يُرسل توكن التحديث باسمه الظاهر في رد تسجيل الدخول. اكتب {} إذا كان التوكن يُرسل في Authorization. الرد الافتراضي مثل رد تسجيل الدخول.");
            FPathNote.Text = Lang.T("اكتب المتغيّر بين قوسين، مثل \u200Eproducts/{id}\u200E. وما بعد علامة ؟ يصبح مدخلات لها هذه القيم الافتراضية.");
            model.OnWindow = a => Dispatcher.UIThread.Post(a);
            model.PickFolder = async start =>
            {
                var from = start.Length > 0 ? await StorageProvider.TryGetFolderFromPathAsync(start) : null;
                var f = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { SuggestedStartLocation = from });
                return f.Count == 0 ? null : f[0].TryGetLocalPath();
            };
            model.PickFlutter = async () =>
            {
                var name = Os.Script("flutter");
                var f = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { FileTypeFilter = new[] { new FilePickerFileType(name) { Patterns = new[] { name } } } });
                return f.Count == 0 ? null : f[0].TryGetLocalPath();
            };
            model.PickContract = async () =>
            {
                var f = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { FileTypeFilter = new[] { new FilePickerFileType("OpenAPI, Swagger, Postman") { Patterns = new[] { "*.yaml", "*.yml", "*.json" } } } });
                return f.Count == 0 ? null : f[0].TryGetLocalPath();
            };
            model.OpenFolder = path => Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(path));
            Buttons(ThemeButton, LanguageButton, SharedTheme.Save, () => { model.Translate(); return new MainWindow(model); });
            model.Log.PropertyChanged += OnLog; model.Feature.Log.PropertyChanged += OnLog;
            Closed += (s, e) => { model.Log.PropertyChanged -= OnLog; model.Feature.Log.PropertyChanged -= OnLog; if (!Replaced) model.Cancel(); };
        }

        void OnLog(object s, System.ComponentModel.PropertyChangedEventArgs e) { var box = s == model.Log ? Log : FLog; Dispatcher.UIThread.Post(() => box.CaretIndex = box.Text?.Length ?? 0); }

        void OnBack(object s, RoutedEventArgs e) { model.Back(); }
        void OnNext(object s, RoutedEventArgs e) { model.Next(); }
        void OnAnalyze(object s, RoutedEventArgs e) { model.Analyze(); }
        void OnCancel(object s, RoutedEventArgs e) { model.Cancel(); }
        void OnUndo(object s, RoutedEventArgs e) { model.Feature.Undo(); }
        async void OnPreview(object s, RoutedEventArgs e) { await model.Start(true); }
        async void OnCreateProject(object s, RoutedEventArgs e) { await model.Start(false); }
        async void OnOpen(object s, RoutedEventArgs e) { await model.Open(); }
        async void OnContract(object s, RoutedEventArgs e) { await model.Feature.OpenContract(); }
        void OnAll(object s, RoutedEventArgs e) { model.Feature.ChooseAll(true); }
        void OnNone(object s, RoutedEventArgs e) { model.Feature.ChooseAll(false); }
        void OnDiff(object s, RoutedEventArgs e) { model.Feature.ShowDiff(); }
        void OnCloseDiff(object s, RoutedEventArgs e) { model.Feature.CloseDiff(); }
        async void OnAddDiff(object s, RoutedEventArgs e) { model.Feature.CloseDiff(); await model.Feature.Add(); }
        protected override void OnKeyDown(Avalonia.Input.KeyEventArgs e) { if (e.Key == Avalonia.Input.Key.Escape && model.Feature.HasDiff) { model.Feature.CloseDiff(); e.Handled = true; } base.OnKeyDown(e); }
        void OnSavePreset(object s, RoutedEventArgs e) { model.SavePreset(); }
        async void OnOpenPresets(object s, RoutedEventArgs e) { await model.OpenPresets(); }
        async void OnBrowseTemplates(object s, RoutedEventArgs e) { await model.BrowseTemplates(); }
        async void OnSaveTemplates(object s, RoutedEventArgs e) { await model.SaveTemplates(); }
        async void OnAdd(object s, RoutedEventArgs e) { await model.Feature.Add(); }
        async void OnBrowseOutput(object s, RoutedEventArgs e) { await model.BrowseOutput(); }
        async void OnBrowseFlutter(object s, RoutedEventArgs e) { await model.BrowseFlutter(); }
        async void OnBrowseProject(object s, RoutedEventArgs e) { await model.Feature.Browse(); }
    }
}
