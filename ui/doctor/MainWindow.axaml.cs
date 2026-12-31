using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using Toolkit;

namespace ProjectDoctorApp
{
    public partial class MainWindow : ToolWindow
    {
        readonly MainModel model;
        public MainWindow() : this(new MainModel()) { } // for the designer

        public MainWindow(MainModel model)
        {
            this.model = model; DataContext = model;
            InitializeComponent();
            Icon = new WindowIcon(Logo.Picture(64));
            model.OnWindow = a => Dispatcher.UIThread.Post(a);
            model.Copy = async s => { if (Clipboard != null) await Clipboard.SetTextAsync(s); };
            model.PickFolder = async start =>
            {
                var from = start.Length > 0 ? await StorageProvider.TryGetFolderFromPathAsync(start) : null;
                var f = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { SuggestedStartLocation = from });
                return f.Count == 0 ? null : f[0].TryGetLocalPath();
            };
            Questions.Behind = Main;
            Buttons(ThemeButton, LanguageButton, name => model.Theme = name, () => new MainWindow(model));
            model.PropertyChanged += OnModel;
            Closed += (s, e) => { model.PropertyChanged -= OnModel; if (!Replaced) model.Stop(); else if (model.Idle) _ = model.Recheck(); };
            DragDrop.SetAllowDrop(this, true);
            AddHandler(DragDrop.DropEvent, async (s, e) => { var f = e.DataTransfer.TryGetFiles()?.FirstOrDefault()?.TryGetLocalPath(); if (f != null && Directory.Exists(f)) await model.Open(f); });
        }

        void OnModel(object s, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainModel.Log)) Dispatcher.UIThread.Post(() => LogBox.CaretIndex = LogBox.Text?.Length ?? 0);
            if (e.PropertyName is nameof(MainModel.OnCheck) or nameof(MainModel.Summary)) Dispatcher.UIThread.Post(() => CheckScroll.Offset = default, DispatcherPriority.Background);
        }

        static ItemView View(object s) { return (ItemView)((Control)s).DataContext; }
        async void OnChoose(object s, RoutedEventArgs e) { await model.Choose(); }
        async void OnRecent(object s, RoutedEventArgs e) { await model.Open((string)((Control)s).DataContext); }
        async void OnRecheck(object s, RoutedEventArgs e) { await model.Recheck(); }
        async void OnAskFlutter(object s, RoutedEventArgs e) { await model.AskFlutter(); }
        async void OnFix(object s, RoutedEventArgs e) { await model.Fix(); }
        async void OnUndo(object s, RoutedEventArgs e) { await model.Undo(); }
        async void OnAction(object s, RoutedEventArgs e) { await View(s).Act(); }
        async void OnCopy(object s, RoutedEventArgs e) { await View(s).CopyCommands(); }
        async void OnCopyLog(object s, RoutedEventArgs e) { await model.CopyLog(); }
        async void OnBrowse(object s, RoutedEventArgs e) { await model.Browse((string)((Control)s).Tag); }
        async void OnSaveTools(object s, RoutedEventArgs e) { await model.SaveTools(); }
        async void OnClearTools(object s, RoutedEventArgs e) { await model.ClearTools(); }
        async void OnBuildStart(object s, RoutedEventArgs e) { await model.Build(); }
        void OnTerminal(object s, RoutedEventArgs e) { model.OpenTerminal(); }
        void OnStop(object s, RoutedEventArgs e) { model.Stop(); }
    }

    /// <summary>The picture of the app: a checked list on the violet of this tool, in the same shape as the other tools.</summary>
    public class Logo : Control
    {
        static readonly IBrush Back = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative), GradientStops = { new GradientStop(Color.Parse("#8B62E0"), 0), new GradientStop(Color.Parse("#4B2794"), 1) } }.ToImmutable();
        public override void Render(DrawingContext c) { using (c.PushTransform(Matrix.CreateScale(Bounds.Width / 64, Bounds.Height / 64))) Draw(c); }

        static void Draw(DrawingContext c)
        {
            c.DrawRectangle(Back, null, new RoundedRect(new Rect(3, 3, 58, 58), 14));
            c.DrawRectangle(Brushes.White, null, new RoundedRect(new Rect(17, 15, 30, 36), 5));
            c.DrawRectangle(new SolidColorBrush(Color.Parse("#CDBBF5")), null, new RoundedRect(new Rect(24, 11, 16, 9), 4));
            var pen = new Pen(new SolidColorBrush(Color.Parse("#5B34AE")), 5, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
            c.DrawGeometry(null, pen, new PolylineGeometry(new[] { new Point(24, 35), new Point(30, 41), new Point(40, 29) }, false));
        }

        public static Bitmap Picture(int size)
        {
            var b = new RenderTargetBitmap(new PixelSize(size, size));
            using (var c = b.CreateDrawingContext()) using (c.PushTransform(Matrix.CreateScale(size / 64.0, size / 64.0))) Draw(c);
            return b;
        }
    }
}
