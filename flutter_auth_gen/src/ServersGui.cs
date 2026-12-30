using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Runtime.InteropServices;

namespace FlutterAuthGen
{
    public static class ServersGui
    {
        static readonly string SettingsFile = Path.Combine(Environment.GetEnvironmentVariable("APPDATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"FlutterAuthGen\servers.json");
        static readonly string[] TextFields = { "Request", "Response", "LoginPath", "RegisterPath", "RegisterResponse", "RefreshPath", "RefreshResponse", "LogoutPath", "ProfilePath", "SendCodePath", "ApiKeyHeader" };
        static readonly Dictionary<string, AuthServer> running = new Dictionary<string, AuthServer>();
        static Dictionary<string, ServerConfig> saved = new Dictionary<string, ServerConfig>();
        static Window window;
        static ApisPage apis;
        static readonly System.Windows.Threading.DispatcherTimer clock = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };

        [STAThread]
        public static void Main()
        {
            var app = Ui.Start("#B4400C", "#FFAB73", ThemeChoice.Read());
            window = Ui.Window("ServersWindow.xaml");
            window.Find<Image>("Logo").Source = Ui.Icon();
            ThemeChoice.Attach(window.Find<Button>("ThemeButton"));
            LanguageChoice.Attach(window.Find<Button>("LanguageButton"), window);
            try
            {
                if (File.Exists(SettingsFile)) saved = new JavaScriptSerializer().Deserialize<Dictionary<string, ServerConfig>>(File.ReadAllText(SettingsFile)) ?? saved;
            }
            catch (Exception e) { Log(Lang.T("لم تُقرأ الإعدادات المحفوظة: ") + e.Message); }
            apis = new ApisPage(window, Path.Combine(Path.GetDirectoryName(SettingsFile), "apis.json"), () => running.Values, Log);
            var tabs = window.Find<ListBox>("Tabs");
            tabs.SelectionChanged += (s, e) =>
            {
                window.Find<UIElement>("ServersSection").Visibility = tabs.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
                window.Find<UIElement>("ApisSection").Visibility = tabs.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
            };
            clock.Start();
            var cards = window.Find<Grid>("Cards");
            for (var i = 0; i < AuthKind.All.Length; i++)
            {
                if (i % 2 == 0) cards.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var card = Card(AuthKind.All[i]);
                Grid.SetRow(card, i / 2); Grid.SetColumn(card, i % 2);
                cards.Children.Add(card);
            }
            ((Button)window.FindName("ClearLog")).Click += (s, e) => ((TextBox)window.FindName("Log")).Clear();
            window.Closed += (s, e) => { foreach (var x in running.Values) x.Stop(); };
            app.Run(window);
        }

        static void Open(string url)
        {
            try { System.Diagnostics.Process.Start(url); Log(Lang.T("فُتح ") + url); }
            catch (System.ComponentModel.Win32Exception) { Log(Lang.T("لم يُفتح المتصفح. افتح الرابط بنفسك: ") + url); }
        }

        static void Copy(string text)
        {
            try { Clipboard.SetText(text); Log(Lang.T("نُسخ ") + text); }
            catch (COMException) { Log(Lang.T("برنامج آخر يستخدم الحافظة. أعد المحاولة.")); }
        }

        static void Log(string line)
        {
            window.Dispatcher.BeginInvoke(new Action(() =>
            {
                var t = (TextBox)window.FindName("Log");
                if (t.Text.Length > 300000) t.Text = t.Text.Substring(150000);
                t.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + line + "\n");
                t.ScrollToEnd();
            }));
        }

        static readonly Dictionary<string, string> Glyphs = new Dictionary<string, string>
        {
            { "jwt_refresh", "\uE72C" }, { "jwt", "\uE8D7" }, { "permanent", "\uE72E" }, { "oauth2", "\uE71B" }, { "otp", "\uE8BD" }, { "session", "\uE81C" }, { "api_key", "\uE943" }, { "basic", "\uE77B" }
        };

        static Button SmallButton(string text, string id, string tip)
        {
            var b = new Button { Content = text, FontSize = 12.5, Padding = new Thickness(11, 0, 11, 0), MinHeight = 32, Margin = new Thickness(0, 0, 6, 6), ToolTip = tip };
            AutomationProperties.SetAutomationId(b, id);
            return b;
        }

        static UIElement Card(AuthKind kind)
        {
            var glyph = Ui.Text(Glyphs[kind.Id], "Icon");
            glyph.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
            var box = new Border { Child = glyph, VerticalAlignment = VerticalAlignment.Top };
            box.SetResourceReference(FrameworkElement.StyleProperty, "IconBox");
            var texts = new StackPanel { Margin = new Thickness(14, 0, 0, 0) };
            var title = Ui.Text(kind.Title, "H2");
            title.FontSize = 15;
            texts.Children.Add(title);
            var about = Ui.Text(kind.Description, "Muted", new Thickness(0, 2, 0, 0));
            about.FontSize = 12.5; about.MinHeight = 36;
            texts.Children.Add(about);
            var head = new DockPanel();
            head.Children.Add(box); head.Children.Add(texts);

            var dot = new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            var status = Ui.Text(Lang.T("متوقف"), "Muted");
            AutomationProperties.SetAutomationId(status, "status_" + kind.Id);
            var state = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            state.Children.Add(dot); state.Children.Add(status);
            var main = new Button { MinWidth = 92 };
            AutomationProperties.SetAutomationId(main, "start_" + kind.Id);
            DockPanel.SetDock(main, Dock.Right);
            var foot = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
            foot.Children.Add(main); foot.Children.Add(state);

            var swagger = SmallButton("Swagger", "swagger_" + kind.Id, Lang.T("فتح صفحة Swagger في المتصفح"));
            var scalar = SmallButton("Scalar", "scalar_" + kind.Id, Lang.T("فتح صفحة Scalar في المتصفح"));
            var copy = SmallButton(Lang.T("نسخ الرابط"), "copy_" + kind.Id, Lang.T("لتطبيق ويندوز أو الويب"));
            var copyEmulator = SmallButton(Lang.T("رابط المحاكي"), "emulator_" + kind.Id, Lang.T("نسخ الرابط الذي يستخدمه محاكي Android"));
            var expire = SmallButton(Lang.T("إنهاء صلاحية التوكنات"), "expire_" + kind.Id, Lang.T("لتجربة تحديث التوكن دون انتظار"));
            var revoke = SmallButton(Lang.T("إلغاء الجلسات"), "revoke_" + kind.Id, Lang.T("لتجربة خروج المستخدم إجباريًا"));
            var tools = new WrapPanel { Margin = new Thickness(0, 14, 0, -6) };
            foreach (var b in new[] { swagger, scalar, copy, copyEmulator, expire, revoke }) tools.Children.Add(b);
            var time = new DurationInput(kind.Id);
            var apply = SmallButton(Lang.T("تطبيق"), "apply_" + kind.Id, Lang.T("للتوكنات القادمة، والسيرفر يعمل"));
            apply.Margin = new Thickness(8, 0, 0, 0); apply.VerticalAlignment = VerticalAlignment.Center;
            time.View.Children.Add(apply);
            var left = Ui.Text("", "Muted", new Thickness(0, 8, 0, 0));
            AutomationProperties.SetAutomationId(left, "left_" + kind.Id);
            var life = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            life.Children.Add(Ui.Text(Lang.T("مدة الـ access token"), "Label")); life.Children.Add(time.View); life.Children.Add(left);
            Action tick = () =>
            {
                AuthServer s;
                if (!kind.Expires || !running.TryGetValue(kind.Id, out s)) return;
                var end = s.TokenExpiry;
                var rest = end == null ? TimeSpan.Zero : end.Value - DateTime.UtcNow;
                left.Text = end == null ? Lang.T("لا يوجد توكن بعد. سجّل الدخول من التطبيق.") : rest > TimeSpan.Zero ? Lang.T("ينتهي آخر توكن بعد ") + (rest.TotalHours >= 1 ? (int)rest.TotalHours + ":" : "") + rest.ToString(@"mm\:ss")
                    : kind.Refresh ? Lang.T("انتهى آخر توكن. الطلب التالي يرجع 401 ثم يبدأ التجديد.") : Lang.T("انتهى آخر توكن. الطلب التالي يرجع 401.");
                left.SetResourceReference(TextBlock.ForegroundProperty, end != null && rest <= TimeSpan.Zero ? "Warn" : "Text2");
            };
            clock.Tick += (o, e) => tick();
            var panel = new StackPanel();
            panel.Children.Add(head); panel.Children.Add(foot); panel.Children.Add(life); panel.Children.Add(tools);
            var card = new Border { Child = panel, Padding = new Thickness(18, 16, 18, 16), Margin = new Thickness(0, 0, 12, 12) };
            card.SetResourceReference(FrameworkElement.StyleProperty, "Card");

            Action refresh = () =>
            {
                AuthServer s;
                var on = running.TryGetValue(kind.Id, out s);
                status.Text = on ? Lang.T("يعمل على المنفذ ") + s.Config.Port : Lang.T("متوقف");
                status.SetResourceReference(TextBlock.ForegroundProperty, on ? "Ok" : "Text2");
                dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, on ? "Ok" : "Track");
                card.SetResourceReference(Border.BorderBrushProperty, on ? "Ok" : "Line");
                main.Content = on ? Lang.T("إيقاف") : Lang.T("تشغيل");
                main.SetResourceReference(FrameworkElement.StyleProperty, on ? "Danger" : "Primary");
                AutomationProperties.SetName(main, (on ? Lang.T("إيقاف ") : Lang.T("تشغيل ")) + kind.Title);
                tools.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
                life.Visibility = on && kind.Expires ? Visibility.Visible : Visibility.Collapsed;
                if (on && kind.Expires) { time.Seconds = s.Config.TokenSeconds; tick(); }
                expire.Visibility = kind.Expires ? Visibility.Visible : Visibility.Collapsed;
                revoke.Visibility = kind.Id != "basic" ? Visibility.Visible : Visibility.Collapsed;
                window.Find<TextBlock>("Running").Text = running.Count == 0 ? Lang.T("اختر نوع الـ Auth لتشغيل سيرفره. يمكن تشغيل أكثر من سيرفر معًا.") : Lang.T("السيرفرات العاملة: ") + running.Count;
            };
            refresh();
            swagger.Click += (o, e) => Open(running[kind.Id].Url(AuthServer.SwaggerPath));
            scalar.Click += (o, e) => Open(running[kind.Id].Url(AuthServer.ScalarPath));
            copy.Click += (o, e) => Copy("http://localhost:" + running[kind.Id].Config.Port);
            copyEmulator.Click += (o, e) => Copy("http://10.0.2.2:" + running[kind.Id].Config.Port);
            main.Click += (o, e) =>
            {
                AuthServer s;
                if (running.TryGetValue(kind.Id, out s))
                {
                    s.Stop();
                    running.Remove(kind.Id);
                    Log("[" + kind.Title + Lang.T("] توقف"));
                }
                else Ask(kind);
                refresh();
            };
            apply.Click += (o, e) =>
            {
                try { running[kind.Id].SetTokenSeconds(time.Seconds); }
                catch (InputException x) { Ui.Message(window, Lang.T("مدة التوكن"), x.Message); return; }
                Save(kind.Id, running[kind.Id].Config);
                Log("[" + kind.Title + Lang.T("] مدة التوكنات القادمة ") + time.Seconds + Lang.T(" ثانية. الحالي يبقى على وقته، واضغط \"إنهاء صلاحية التوكنات\" لتجديده الآن."));
            };
            expire.Click += (o, e) => { running[kind.Id].ExpireTokens(); tick(); Log("[" + kind.Title + Lang.T("] انتهت صلاحية التوكنات. الطلب التالي يرجع 401")); };
            revoke.Click += (o, e) => { running[kind.Id].RevokeAll(); Log("[" + kind.Title + Lang.T("] أُلغيت كل الجلسات")); };
            return card;
        }

        static void Ask(AuthKind kind)
        {
            var d = Ui.Window("ServersDialog.xaml");
            d.Owner = window;
            d.Title = Lang.T("إعداد سيرفر ") + kind.Title;
            d.Find<TextBlock>("Heading").Text = d.Title;
            d.Find<TextBlock>("Subheading").Text = kind.Description;
            var sections = d.Find<ListBox>("Sections");
            sections.SelectionChanged += (s, e) => { d.Find<UIElement>("BodySection").Visibility = sections.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed; d.Find<UIElement>("SettingsSection").Visibility = sections.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed; };
            var time = new DurationInput("dialog");
            d.Find<ContentControl>("TokenTime").Content = time.View;
            d.Find<TextBlock>("TokenTimeHint").Text = kind.Refresh ? Lang.T("بعدها يرجع السيرفر 401 ويبدأ التطبيق التجديد. التطبيق المُنشأ بالأداة يجدّد قبل الانتهاء بـ 10 ثوانٍ، فاختر 20 ثانية أو أكثر للتجربة.") : Lang.T("بعدها يرجع السيرفر 401 ويسجّل المستخدم الدخول من جديد.");
            Func<string, TextBox> box = n => (TextBox)d.FindName(n);
            Action<ServerConfig> fill = c =>
            {
                foreach (var n in TextFields) box(n).Text = (string)typeof(ServerConfig).GetField(n).GetValue(c) ?? "";
                box("Port").Text = c.Port.ToString();
                time.Seconds = c.TokenSeconds;
                ((CheckBox)d.FindName("Lan")).IsChecked = c.Lan;
            };
            ServerConfig old;
            fill(saved.TryGetValue(kind.Id, out old) && old != null ? old : kind.Defaults);
            Action<string, bool> show = (n, on) => ((UIElement)d.FindName(n)).Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            show("TokenTimeRow", kind.Expires); show("SendCodeRow", kind.SendCode); show("RegisterRow", kind.Register); show("RefreshRow", kind.Refresh); show("ApiKeyRow", kind.KeyHeader);
            ((Button)d.FindName("ResetButton")).Click += (s, e) => fill(kind.Defaults);
            ((Button)d.FindName("StartButton")).Click += (s, e) =>
            {
                try
                {
                    var c = new ServerConfig { Kind = kind.Id, Lan = ((CheckBox)d.FindName("Lan")).IsChecked == true };
                    foreach (var n in TextFields) typeof(ServerConfig).GetField(n).SetValue(c, box(n).Text.Trim());
                    if (!int.TryParse(box("Port").Text.Trim(), out c.Port)) throw new InputException(Lang.T("رقم المنفذ غير صحيح."));
                    if (kind.Expires) c.TokenSeconds = time.Seconds;
                    var server = new AuthServer(c, line => Log("[" + kind.Title + "] " + line));
                    apis.Give(server);
                    server.Start();
                    running[kind.Id] = server;
                    Save(kind.Id, c);
                    Announce(kind, server);
                    d.DialogResult = true;
                }
                catch (InputException x) { ((TextBlock)d.FindName("Error")).Text = x.Message; }
            };
            d.ShowDialog();
        }

        static void Announce(AuthKind kind, AuthServer s)
        {
            var c = s.Config;
            Log("[" + kind.Title + Lang.T("] يعمل"));
            Log("    http://localhost:" + c.Port + Lang.T("        (تطبيق ويندوز أو الويب)"));
            Log("    http://10.0.2.2:" + c.Port + Lang.T("        (محاكي Android)"));
            if (c.Lan)
            {
                try
                {
                    foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName()).Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)))
                        Log("    http://" + ip + ":" + c.Port + Lang.T("        (هاتف على نفس الشبكة)"));
                }
                catch (SocketException) { }
            }
            foreach (var line in s.Describe()) Log("    " + line);
        }

        static void Save(string id, ServerConfig c)
        {
            saved[id] = c;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
                File.WriteAllText(SettingsFile, new JavaScriptSerializer().Serialize(saved), new UTF8Encoding(false));
            }
            catch (IOException e) { Log(Lang.T("لم تُحفظ الإعدادات: ") + e.Message); }
            catch (UnauthorizedAccessException e) { Log(Lang.T("لم تُحفظ الإعدادات: ") + e.Message); }
        }
    }
}
