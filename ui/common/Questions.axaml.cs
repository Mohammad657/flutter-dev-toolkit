using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Toolkit
{
    /// <summary>Shows the question of an Asking model over the window. While it is open, Behind cannot be used.</summary>
    public partial class Questions : UserControl
    {
        public Control Behind { get; set; }
        Asking model;

        public Questions()
        {
            InitializeComponent();
            DataContextChanged += (s, e) =>
            {
                if (model != null) model.PropertyChanged -= OnModel;
                model = DataContext as Asking;
                if (model != null) model.PropertyChanged += OnModel;
            };
        }

        void OnModel(object s, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(Asking.HasDialog)) return;
            if (Behind != null) Behind.IsEnabled = !model.HasDialog;
            if (model.HasDialog) Dispatcher.UIThread.Post(() => DialogCancel.Focus());
        }
        void OnYes(object s, RoutedEventArgs e) { model.Answer(true); }
        void OnOther(object s, RoutedEventArgs e) { model.AnswerOther(); }
        void OnNo(object s, RoutedEventArgs e) { model.Answer(false); }
    }
}
