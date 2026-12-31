using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Toolkit;

namespace WorkspaceApp
{
    public partial class MainWindow : ToolWindow
    {
        readonly WorkspaceModel model;
        public MainWindow() : this(new WorkspaceModel()) { } // for the designer

        public MainWindow(WorkspaceModel model)
        {
            this.model = model; DataContext = model; InitializeComponent();
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://WorkspaceApp/workspace.png"))); Questions.Behind = Main;
            AppArabic.Content = "\u0627\u0644\u0639\u0631\u0628\u064A\u0629"; // the name of the language in that language
            model.OnWindow = a => { if (Dispatcher.UIThread.CheckAccess()) a(); else Dispatcher.UIThread.Post(a); };
            model.PickFolder = async title => (await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title })).FirstOrDefault()?.TryGetLocalPath();
            model.PickFile = async title => (await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title, FileTypeFilter = new[] { new FilePickerFileType("OpenAPI, Swagger, Postman") { Patterns = new[] { "*.yaml", "*.yml", "*.json" } } } })).FirstOrDefault()?.TryGetLocalPath();
            model.OpenFolder = p => Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(p));
            Buttons(ThemeButton, LanguageButton, SharedTheme.Save, () => { model.ClosePages(); model.Translate(); return new MainWindow(model); });
            model.PropertyChanged += OnChanged; Closed += (s, e) => { model.PropertyChanged -= OnChanged; if (!Replaced) { model.Cancel(); model.StopServers(); } };
        }

        void OnChanged(object s, System.ComponentModel.PropertyChangedEventArgs e) { if (e.PropertyName == nameof(WorkspaceModel.Log)) Dispatcher.UIThread.Post(() => Log.CaretIndex = Log.Text?.Length ?? 0); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.Key == Key.Escape && model.HasPage) { model.ClosePages(); e.Handled = true; } base.OnKeyDown(e); }

        static T Row<T>(object s) { return (T)((Control)s).DataContext; }
        async void OnCreate(object s, RoutedEventArgs e) { await model.Create(); }
        async void OnOpen(object s, RoutedEventArgs e) { await model.Open(); }
        void OnLeave(object s, RoutedEventArgs e) { model.Leave(); }
        void OnTool(object s, RoutedEventArgs e) { model.StartTool(Row<ToolRow>(s)); }
        async void OnDo(object s, RoutedEventArgs e) { await model.Do(Row<StepRow>(s)); }
        async void OnAlso(object s, RoutedEventArgs e) { await model.Also(Row<StepRow>(s)); }
        void OnCancel(object s, RoutedEventArgs e) { model.Cancel(); }
        void OnClosePages(object s, RoutedEventArgs e) { model.ClosePages(); }
        async void OnMakeApp(object s, RoutedEventArgs e) { await model.MakeApp(); }
        async void OnCheckBackend(object s, RoutedEventArgs e) { await model.CheckBackend(); }
    }
}
