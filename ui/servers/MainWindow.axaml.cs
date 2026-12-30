using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Toolkit;

namespace AuthServersApp
{
    public partial class MainWindow : ToolWindow
    {
        readonly ServersModel model; readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromMilliseconds(500) };
        public MainWindow() : this(new ServersModel()) { } // for the designer

        public MainWindow(ServersModel model)
        {
            this.model = model; DataContext = model;
            InitializeComponent();
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://AuthServersApp/server.png")));
            // Braces have a meaning in layout files.
            ApiHint.Text = Lang.T("لكل حالة ردها المحفوظ، والحالة المختارة هي التي يرجعها السيرفر. إذا كتبت مثالًا للطلب يتحقق السيرفر من الحقول وأنواعها ويرد بـ 422 عند الخطأ. لإرجاع قيمة أرسلها التطبيق اكتب اسمها هكذا: \u200E{{id}}\u200E أو \u200E{{title}}\u200E.");
            model.OnWindow = a => { if (Dispatcher.UIThread.CheckAccess()) a(); else Dispatcher.UIThread.Post(a); };
            model.Copy = async s => { if (Clipboard != null) await Clipboard.SetTextAsync(s); };
            model.Browse = url => Launcher.LaunchUriAsync(new Uri(url));
            model.Requests.PickSave = async name => (await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { SuggestedFileName = name }))?.TryGetLocalPath();
            Questions.Behind = Main;
            Buttons(ThemeButton, LanguageButton, SharedTheme.Save, () => { model.CloseSetup(); model.CloseEditor(); model.Translate(); return new MainWindow(model); });
            clock.Tick += (s, e) => model.Tick(); clock.Start();
            model.PropertyChanged += OnModel;
            Closed += (s, e) => { clock.Stop(); model.PropertyChanged -= OnModel; if (!Replaced) model.StopAll(); };
        }

        void OnModel(object s, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ServersModel.Log)) Dispatcher.UIThread.Post(() => Log.CaretIndex = Log.Text?.Length ?? 0);
            if (e.PropertyName == nameof(ServersModel.HasPage)) { Front.IsEnabled = !model.HasPage; if (model.HasEditor) Dispatcher.UIThread.Post(() => ApiPath.Focus()); else if (model.HasSetup) Dispatcher.UIThread.Post(() => StartButton.Focus()); }
        }

        /// <summary>Escape closes the open page and Enter starts or saves. In a JSON field Enter is a new line.</summary>
        protected override void OnKeyDown(Avalonia.Input.KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled || model.HasDialog || !model.HasPage) return;
            if (e.Key == Avalonia.Input.Key.Escape) { model.CloseSetup(); model.CloseEditor(); e.Handled = true; }
            else if (e.Key == Avalonia.Input.Key.Enter) { if (model.HasSetup) model.Start(); else model.SaveApi(); e.Handled = true; }
        }

        static Card Of(object s) { return (Card)((Control)s).DataContext; }
        static ApiRow Row(object s) { return (ApiRow)((Control)s).DataContext; }
        async void OnStartStop(object s, RoutedEventArgs e) { await Of(s).StartOrStop(); }
        async void OnApply(object s, RoutedEventArgs e) { await Of(s).Apply(); }
        async void OnOpen(object s, RoutedEventArgs e) { await Of(s).Open((string)((Control)s).Tag); }
        async void OnCopy(object s, RoutedEventArgs e) { await Of(s).Copy((string)((Control)s).Tag == "emulator"); }
        void OnExpire(object s, RoutedEventArgs e) { Of(s).Expire(); }
        void OnRevoke(object s, RoutedEventArgs e) { Of(s).Revoke(); }
        void OnClearLog(object s, RoutedEventArgs e) { model.ClearLog(); }
        async void OnSaveRequests(object s, RoutedEventArgs e) { await model.Requests.Save(); }
        void OnClearRequests(object s, RoutedEventArgs e) { model.Requests.Clear(); }
        void OnReset(object s, RoutedEventArgs e) { model.Setup.Reset(); }
        void OnStart(object s, RoutedEventArgs e) { model.Start(); }
        void OnCloseSetup(object s, RoutedEventArgs e) { model.CloseSetup(); }
        void OnAddApi(object s, RoutedEventArgs e) { model.EditApi(null); }
        void OnEditApi(object s, RoutedEventArgs e) { Row(s).Edit(); }
        async void OnDeleteApi(object s, RoutedEventArgs e) { await Row(s).Delete(); }
        void OnSaveApi(object s, RoutedEventArgs e) { model.SaveApi(); }
        void OnCloseEditor(object s, RoutedEventArgs e) { model.CloseEditor(); }
    }
}
