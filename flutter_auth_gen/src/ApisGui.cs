using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace FlutterAuthGen
{
    /// <summary>A number with a unit: seconds, minutes or hours.</summary>
    class DurationInput
    {
        static readonly int[] Units = { 1, 60, 3600 };
        public readonly TextBox Box = new TextBox { Width = 76, FlowDirection = FlowDirection.LeftToRight };
        public readonly ComboBox Unit = new ComboBox { Width = 104, Margin = new Thickness(8, 0, 0, 0), ItemsSource = new[] { Lang.T("ثانية"), Lang.T("دقيقة"), Lang.T("ساعة") }, SelectedIndex = 0 };
        public readonly StackPanel View = new StackPanel { Orientation = Orientation.Horizontal };

        public DurationInput(string id)
        {
            AutomationProperties.SetAutomationId(Box, "time_" + id); AutomationProperties.SetAutomationId(Unit, "unit_" + id);
            AutomationProperties.SetName(Box, Lang.T("مدة الـ access token")); AutomationProperties.SetName(Unit, Lang.T("وحدة المدة"));
            View.Children.Add(Box); View.Children.Add(Unit);
        }

        public int Seconds
        {
            get
            {
                long n;
                if (!long.TryParse(Box.Text.Trim(), out n) || n < 1 || n > int.MaxValue / 3600) throw new InputException(Lang.T("مدة التوكن غير صحيحة. اكتب رقمًا من 1 فأكثر."));
                return (int)n * Units[Unit.SelectedIndex];
            }
            set
            {
                Unit.SelectedIndex = value > 0 && value % 3600 == 0 ? 2 : value > 0 && value % 60 == 0 ? 1 : 0;
                Box.Text = (value / Units[Unit.SelectedIndex]).ToString();
            }
        }
    }

    /// <summary>The list of the user's own routes. One list for all servers, saved next to their settings.</summary>
    class ApisPage
    {
        readonly Window window;
        readonly string file;
        readonly Func<IEnumerable<AuthServer>> running;
        readonly Action<string> log;
        List<CustomApi> apis = new List<CustomApi>();

        public ApisPage(Window window, string file, Func<IEnumerable<AuthServer>> running, Action<string> log)
        {
            this.window = window; this.file = file; this.running = running; this.log = log;
            try { if (File.Exists(file)) apis = new JavaScriptSerializer().Deserialize<List<CustomApi>>(File.ReadAllText(file)) ?? apis; }
            catch (Exception e) { log(Lang.T("لم تُقرأ الـ APIs المحفوظة: ") + e.Message); }
            window.Find<Button>("AddApi").Click += (s, e) => Edit(null);
            Show();
        }

        /// <summary>Throws when a route does not fit to this server.</summary>
        public void Give(AuthServer server) { server.SetApis(apis); }

        /// <summary>Checks the new list, gives it to every running server and saves it.</summary>
        void Change(List<CustomApi> list)
        {
            var servers = running().ToList();
            foreach (var a in list) a.Validate();
            var twice = list.GroupBy(a => a.Shape).FirstOrDefault(g => g.Count() > 1);
            if (twice != null) throw new InputException(Lang.T("الـ API موجود من قبل: \u200E") + twice.Key + "\u200E.");
            foreach (var s in servers) s.CheckApis(list);
            foreach (var s in servers) s.SetApis(list);
            apis = list;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, new JavaScriptSerializer().Serialize(apis), new UTF8Encoding(false));
            }
            catch (IOException e) { log(Lang.T("لم تُحفظ الـ APIs: ") + e.Message); }
            catch (UnauthorizedAccessException e) { log(Lang.T("لم تُحفظ الـ APIs: ") + e.Message); }
        }

        static void FillStatuses(ComboBox box, int selected)
        {
            var all = CustomApi.Statuses.Concat(new[] { selected }).Distinct().OrderBy(x => x).ToList();
            box.ItemsSource = all.Select(x => x + " " + HttpServer.Reason(x)).ToList();
            box.SelectedIndex = all.IndexOf(selected);
        }

        static int StatusOf(ComboBox box) { return int.Parse(((string)box.SelectedItem).Substring(0, 3)); }

        void Show()
        {
            var list = window.Find<StackPanel>("ApiList");
            list.Children.Clear();
            window.Find<UIElement>("NoApis").Visibility = apis.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            for (var i = 0; i < apis.Count; i++) list.Children.Add(Row(apis[i], i));
        }

        UIElement Row(CustomApi api, int index)
        {
            var method = Ui.Text(api.Method, "Code"); method.FontWeight = FontWeights.SemiBold; method.Width = 62; method.TextAlignment = TextAlignment.Left; method.VerticalAlignment = VerticalAlignment.Center;
            method.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
            var path = Ui.Text(api.Route, "Code"); path.SetResourceReference(TextBlock.ForegroundProperty, "Text"); path.MaxWidth = 400; path.TextTrimming = TextTrimming.CharacterEllipsis; path.VerticalAlignment = VerticalAlignment.Center; path.ToolTip = api.Route;
            AutomationProperties.SetAutomationId(path, "api_" + index);
            var line = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = HorizontalAlignment.Left };
            line.Children.Add(method); line.Children.Add(path);

            var status = new ComboBox { Width = 200, FlowDirection = FlowDirection.LeftToRight, ToolTip = Lang.T("الحالة التي يرجعها السيرفر الآن") };
            AutomationProperties.SetAutomationId(status, "status_api_" + index); AutomationProperties.SetName(status, Lang.T("حالة رد ") + api.Route);
            FillStatuses(status, api.Status);
            status.SelectionChanged += (s, e) =>
            {
                var now = apis[index].Copy();
                now.Status = StatusOf(status);
                if (now.Status == apis[index].Status) return;
                if (!now.Responses.ContainsKey(now.Status.ToString())) now.Responses[now.Status.ToString()] = CustomApi.Example(now.Status, now.Method);
                Change(apis.Select((a, i) => i == index ? now : a).ToList());
                log(now.Method + " " + now.Route + Lang.T(" يرد الآن بـ ") + now.Status);
            };
            var info = Ui.Text((api.Protected ? Lang.T("محمي") : Lang.T("عام")) + (api.DelaySeconds > 0 ? Lang.T("، تأخير ") + api.DelaySeconds.ToString(CultureInfo.InvariantCulture) + Lang.T(" ث") : "") + (string.IsNullOrWhiteSpace(api.Request) ? "" : Lang.T("، يتحقق من الطلب")), "Muted");
            info.VerticalAlignment = VerticalAlignment.Center; info.Margin = new Thickness(12, 0, 0, 0);
            var edit = Quiet(Lang.T("تعديل"), "edit_api_" + index); edit.Click += (s, e) => Edit(index);
            var delete = Quiet(Lang.T("حذف"), "delete_api_" + index); delete.SetResourceReference(Control.ForegroundProperty, "Bad");
            delete.Click += (s, e) =>
            {
                if (!Ui.Confirm(window, Lang.T("حذف الـ API"), Lang.T("سيُحذف \u200E") + api.Method + " " + api.Route + Lang.T("\u200E مع ردوده المحفوظة."), Lang.T("حذف"), true)) return;
                Change(apis.Where((a, i) => i != index).ToList());
                Show();
            };
            var foot = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal };
            buttons.Children.Add(edit); buttons.Children.Add(delete);
            DockPanel.SetDock(buttons, Dock.Right);
            foot.Children.Add(buttons); foot.Children.Add(status); foot.Children.Add(info);
            var panel = new StackPanel(); panel.Children.Add(line); panel.Children.Add(foot);
            var card = new Border { Child = panel, Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 12, 10) };
            card.SetResourceReference(FrameworkElement.StyleProperty, "Card");
            return card;
        }

        static Button Quiet(string text, string id)
        {
            var b = new Button { Content = text };
            b.SetResourceReference(FrameworkElement.StyleProperty, "Quiet");
            AutomationProperties.SetAutomationId(b, id);
            return b;
        }

        void Edit(int? index)
        {
            var api = index == null ? new CustomApi() : apis[index.Value].Copy();
            var d = Ui.Window("ApiDialog.xaml");
            d.Owner = window;
            d.Title = index == null ? Lang.T("API جديد") : Lang.T("تعديل الـ API");
            d.Find<TextBlock>("ApiHeading").Text = d.Title;
            TextBox path = d.Find<TextBox>("ApiPath"), request = d.Find<TextBox>("ApiRequest"), response = d.Find<TextBox>("ApiResponse"), delay = d.Find<TextBox>("ApiDelay");
            var method = d.Find<ListBox>("ApiMethod"); var status = d.Find<ComboBox>("ApiStatus"); var locked = d.Find<CheckBox>("ApiProtected");
            CheckJson(request, d.Find<TextBlock>("ApiRequestCheck")); CheckJson(response, d.Find<TextBlock>("ApiResponseCheck"));
            method.SelectedIndex = Math.Max(0, Array.IndexOf(CustomApi.Methods, api.Method));
            path.Text = api.Path; request.Text = api.Request; locked.IsChecked = api.Protected; delay.Text = api.DelaySeconds.ToString(CultureInfo.InvariantCulture);
            FillStatuses(status, api.Status);
            var shown = api.Status; string example = null; // the text that was not typed by the user
            Action load = () =>
            {
                string text;
                example = null;
                if (!api.Responses.TryGetValue(shown.ToString(), out text)) text = example = CustomApi.Example(shown, CustomApi.Methods[method.SelectedIndex]);
                response.Text = text;
                response.IsEnabled = shown != 204;
            };
            Action keep = () => { if (response.Text != example) api.Responses[shown.ToString()] = response.Text; };
            Action layout = () =>
            {
                var body = CustomApi.Methods[method.SelectedIndex] != "GET";
                d.Find<UIElement>("ApiRequestPanel").Visibility = body ? Visibility.Visible : Visibility.Collapsed;
                d.Find<ColumnDefinition>("ApiRequestColumn").Width = body ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            };
            load(); layout();
            status.SelectionChanged += (s, e) => { keep(); shown = StatusOf(status); load(); };
            method.SelectionChanged += (s, e) => { layout(); if (response.Text == example) load(); };
            d.Find<Button>("SaveApi").Click += (s, e) =>
            {
                try
                {
                    var now = api.Copy();
                    now.Method = CustomApi.Methods[method.SelectedIndex]; now.Path = path.Text.Trim(); now.Protected = locked.IsChecked == true;
                    now.Request = now.Method == "GET" ? "" : request.Text.Trim();
                    now.Status = shown; now.Responses[shown.ToString()] = response.Text;
                    if (!double.TryParse(delay.Text.Trim().Length == 0 ? "0" : delay.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out now.DelaySeconds)) throw new InputException(Lang.T("التأخير يجب أن يكون رقمًا، مثل 2 أو 0.5."));
                    var list = apis.Select((a, i) => i == index ? now : a).ToList();
                    if (index == null) list.Add(now);
                    Change(list);
                    log((index == null ? Lang.T("أُضيف ") : Lang.T("عُدّل ")) + now.Method + " " + now.Route + Lang.T("، يرد بـ ") + now.Status);
                    d.DialogResult = true;
                }
                catch (InputException x) { d.Find<TextBlock>("ApiError").Text = x.Message; }
            };
            d.Loaded += (s, e) => path.Focus();
            if (d.ShowDialog() == true) Show();
        }

        static void CheckJson(TextBox box, TextBlock label)
        {
            box.TextChanged += (s, e) =>
            {
                var ok = true;
                try { Analyzer.Parse(box.Text, ""); } catch (InputException) { ok = false; }
                label.Text = box.Text.Trim().Length == 0 ? "" : ok ? Lang.T("JSON صالح") : Lang.T("JSON غير مكتمل");
                label.SetResourceReference(TextBlock.ForegroundProperty, ok ? "Ok" : "Warn");
            };
        }
    }
}
