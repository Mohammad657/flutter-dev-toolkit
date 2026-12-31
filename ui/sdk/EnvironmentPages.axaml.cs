using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AndroidSdkApp
{
    public partial class EnvironmentPages : UserControl
    {
        public static readonly StyledProperty<int> PageProperty = AvaloniaProperty.Register<EnvironmentPages, int>(nameof(Page));
        /// <summary>The number in the list of pages of the window.</summary>
        public int Page { get => GetValue(PageProperty); set => SetValue(PageProperty, value); }
        public EnvironmentPages() { InitializeComponent(); }
        EnvironmentModel Model => (EnvironmentModel)DataContext;

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e); if (e.Property != PageProperty) return;
            PageVersions.IsVisible = Page == 7; PageDevices.IsVisible = Page == 8; PageSpace.IsVisible = Page == 9; PageEnvironment.IsVisible = Page == 10; IsVisible = Page >= 7;
        }

        static T Row<T>(object s) { return (T)((Control)s).DataContext; }
        void OnRelease(object s, SelectionChangedEventArgs e) { if (Releases.SelectedItem is string v) Model.Wanted = v; }
        async void OnInstallVersion(object s, RoutedEventArgs e) { await Model.InstallVersion(); }
        void OnCancel(object s, RoutedEventArgs e) { Model.Cancel(); }
        async void OnPin(object s, RoutedEventArgs e) { await Model.Pin(Row<VersionRow>(s)); }
        async void OnDeleteVersion(object s, RoutedEventArgs e) { await Model.DeleteVersion(Row<VersionRow>(s)); }
        async void OnRestartAdb(object s, RoutedEventArgs e) { await Model.RestartAdb(); }
        async void OnLoadDevices(object s, RoutedEventArgs e) { await Model.LoadDevices(); }
        async void OnUnplug(object s, RoutedEventArgs e) { await Model.Unplug(Row<DeviceRow>(s)); }
        async void OnDisconnect(object s, RoutedEventArgs e) { await Model.Disconnect(Row<DeviceRow>(s)); }
        async void OnShowLog(object s, RoutedEventArgs e) { Model.StopLog(); Model.LogDevice = Row<DeviceRow>(s); LogTitle.BringIntoView(); await Model.StartLog(); }
        async void OnSearch(object s, RoutedEventArgs e) { await Model.Search(); }
        async void OnUseNearby(object s, RoutedEventArgs e) { await Model.UseNearby(Row<NearbyRow>(s)); }
        async void OnPair(object s, RoutedEventArgs e) { await Model.Pair(); }
        async void OnConnect(object s, RoutedEventArgs e) { await Model.Connect(); }
        async void OnStart(object s, RoutedEventArgs e) { await Model.Start(Row<AvdRow>(s), false); }
        async void OnColdStart(object s, RoutedEventArgs e) { await Model.Start(Row<AvdRow>(s), true); }
        async void OnStop(object s, RoutedEventArgs e) { await Model.Stop(Row<AvdRow>(s)); }
        async void OnDeleteAvd(object s, RoutedEventArgs e) { await Model.DeleteAvd(Row<AvdRow>(s)); }
        async void OnCreateAvd(object s, RoutedEventArgs e) { await Model.CreateAvd(); }
        async void OnStartLog(object s, RoutedEventArgs e) { await Model.StartLog(); }
        void OnStopLog(object s, RoutedEventArgs e) { Model.StopLog(); }
        void OnClearLog(object s, RoutedEventArgs e) { Model.ClearLog(); }
        async void OnAddProject(object s, RoutedEventArgs e) { await Model.AddProject(); }
        async void OnMeasure(object s, RoutedEventArgs e) { await Model.Measure(); }
        async void OnClean(object s, RoutedEventArgs e) { await Model.Clean(); }
        async void OnLoadChecks(object s, RoutedEventArgs e) { await Model.LoadChecks(); }
        async void OnExport(object s, RoutedEventArgs e) { await Model.Export(); }
        async void OnImport(object s, RoutedEventArgs e) { await Model.Import(); }
        async void OnInstallMissing(object s, RoutedEventArgs e) { await Model.InstallMissing(); }
    }
}
