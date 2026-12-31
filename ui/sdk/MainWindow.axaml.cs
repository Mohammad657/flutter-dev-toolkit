using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using SdkManager;
using Toolkit;

namespace AndroidSdkApp
{
    public partial class MainWindow : ToolWindow
    {
        readonly SdkModel model; bool sure;
        public MainWindow() : this(new SdkModel()) { } // for the designer

        public MainWindow(SdkModel model, bool first = true)
        {
            this.model = model; DataContext = model;
            InitializeComponent();
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://AndroidSdkApp/sdk.png")));
            model.OnWindow = a => { if (Dispatcher.UIThread.CheckAccess()) a(); else Dispatcher.UIThread.Post(a); };
            model.PickFolder = async title => (await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title })).FirstOrDefault()?.TryGetLocalPath();
            model.PickFile = async title => (await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title })).FirstOrDefault()?.TryGetLocalPath();
            model.SaveFile = async name => (await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { SuggestedFileName = name, DefaultExtension = "json" }))?.TryGetLocalPath();
            model.OpenFolder = p => Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(p));
            Questions.Behind = Main;
            Packages.AddHandler(KeyDownEvent, OnPackageKey, RoutingStrategies.Tunnel); // before the list uses the key itself
            Buttons(ThemeButton, LanguageButton, model.SaveTheme, () => { model.Translate(); return new MainWindow(model, false); });
            if (first) Opened += async (s, e) => await model.Reload();
            Closing += OnClosing; Closed += (s, e) => { if (!Replaced) model.Environment.Cancel(); };
        }

        async void OnClosing(object s, WindowClosingEventArgs e)
        {
            if (sure || Replaced || !model.HasUnfinished) return;
            e.Cancel = true; if (model.HasDialog || !await model.MayClose()) return;
            model.CancelAll(); model.Environment.Cancel(); sure = true; Close();
        }

        static TRow Row<TRow>(object s) { return (TRow)((Control)s).DataContext; }
        async void OnRefresh(object s, RoutedEventArgs e) { await model.Reload(true); }
        async void OnReload(object s, RoutedEventArgs e) { await model.Reload(); }
        async void OnOpenSdk(object s, RoutedEventArgs e) { await model.OpenSdk(); }
        async void OnChangeSdk(object s, RoutedEventArgs e) { await model.ChangeSdk(); }
        void OnStep(object s, RoutedEventArgs e) { model.Page = Row<Step>(s).Page; }
        async void OnInstallEssentials(object s, RoutedEventArgs e) { await model.InstallEssentials(); }
        async void OnInstallPackages(object s, RoutedEventArgs e) { await model.InstallPackages(); }
        async void OnRemovePackages(object s, RoutedEventArgs e) { await model.RemovePackages(); }
        /// <summary>Space chooses the row, because the check boxes are not in the tab order of a long list.</summary>
        void OnPackageKey(object s, KeyEventArgs e) { if (e.Key == Key.Space && Packages.SelectedItem is PackageRow r) { r.Selected = !r.Selected; e.Handled = true; } }
        async void OnDownloadJdk(object s, RoutedEventArgs e) { await model.DownloadJdk(Row<JdkCard>(s).Release); }
        async void OnAddJdk(object s, RoutedEventArgs e) { await model.AddJdk(); }
        async void OnChangeJdkRoot(object s, RoutedEventArgs e) { await model.ChangeJdkRoot(); }
        async void OnJavaHome(object s, RoutedEventArgs e) { await model.SetJavaHome(Row<JdkRow>(s).Info); }
        async void OnLinkJdk(object s, RoutedEventArgs e) { await model.LinkJdk(Row<JdkRow>(s).Info); }
        async void OnAcceptLicense(object s, RoutedEventArgs e) { await model.AcceptLicense(); }
        async void OnRejectLicense(object s, RoutedEventArgs e) { await model.RejectLicense(); }
        async void OnChangeFlutter(object s, RoutedEventArgs e) { await model.ChangeFlutter(); }
        async void OnLinkSdk(object s, RoutedEventArgs e) { await model.LinkSdk(); }
        void OnOpenJdk(object s, RoutedEventArgs e) { model.Page = 3; }
        async void OnPlatform(object s, RoutedEventArgs e) { await model.Toggle(Row<FlutterPlatform>(s), ((ToggleButton)s).IsChecked == true); }
        async void OnUseBrowser(object s, RoutedEventArgs e) { await model.UseBrowser(Row<BrowserRow>(s).Path); }
        async void OnResetBrowser(object s, RoutedEventArgs e) { await model.UseBrowser(null); }
        async void OnPickBrowser(object s, RoutedEventArgs e) { await model.PickBrowser(); }
        async void OnRunDoctor(object s, RoutedEventArgs e) { await model.RunDoctor(); }
        async void OnFixDoctor(object s, RoutedEventArgs e) { var r = Row<DoctorRow>(s); if (r.Fix == "browser") BrowserCard.BringIntoView(); else await model.FixDoctor(r); }
        void OnCancelJob(object s, RoutedEventArgs e) { model.Cancel(Row<JobRow>(s)); }
        void OnRetryJob(object s, RoutedEventArgs e) { model.Retry(Row<JobRow>(s)); }
        void OnCancelJobs(object s, RoutedEventArgs e) { model.CancelAll(); }
        void OnClearJobs(object s, RoutedEventArgs e) { model.ClearJobs(); }
    }
}
