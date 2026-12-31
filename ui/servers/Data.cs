using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using FlutterAuthGen;
using Toolkit;

namespace AuthServersApp
{
    public class DataRow : Notify
    {
        public readonly Collection Item; string count = ""; public DataRow(Collection c) { Item = c; }
        public string Route => Item.Route; public string Info => (Item.Protected ? Lang.T("محمي") : Lang.T("عام")) + Lang.T("، في البداية: ") + Item.Items().Count;
        public string Count { get => count; set => Set(ref count, value); }
        public string EditId => "edit_data_" + Item.Name; public string DeleteId => "delete_data_" + Item.Name;
    }

    /// <summary>The page for one list of items, or for the users and roles.</summary>
    public class DataEditor : Notify
    {
        internal readonly Collection Old; public readonly bool Roles; string path, wrap, error = ""; bool locked;
        public DataEditor(Collection c) { Old = c; c ??= new Collection { Seed = "[\n  { \"id\": 1, \"title\": \"First\" },\n  { \"id\": 2, \"title\": \"Second\" }\n]" }; path = c.Path; wrap = c.Wrap; locked = c.Protected; Seed.Text = c.Seed; Request.Text = c.Request; single = c.WrapItem; id = c.IdField; }
        public DataEditor(string roles) { Roles = true; Seed.Text = roles; }
        readonly string id = "id"; string single = "data";
        public bool IsList => !Roles; public string Title => Roles ? Lang.T("المستخدمون والأدوار") : Old == null ? Lang.T("بيانات جديدة") : Lang.T("تعديل البيانات");
        public string Hint => Roles ? Lang.T("الصلاحية مثل products:read أو products:create أو products:* أو *. حساب المثال والحسابات الجديدة تأخذ DefaultRoles. تعمل التغييرات عند التشغيل التالي.")
            : Lang.T("يعمل GET وPOST وPUT وPATCH وDELETE على هذا المسار، ويتغير ما يرجعه السيرفر فعلًا. جرّب ?q= و?sort=-price و?page=1&limit=10 و?price_gte=5.");
        public string SeedTitle => Roles ? "JSON" : Lang.T("البيانات الأولية (قائمة JSON)");
        public JsonText Seed { get; } = new(); public JsonText Request { get; } = new();
        public string Path { get => path; set => Set(ref path, value); } public bool Protected { get => locked; set => Set(ref locked, value); }
        public string Wrap { get => wrap; set { if (single == wrap) single = value; Set(ref wrap, value); } }
        public string Error { get => error; set => Set(ref error, value); }
        internal Collection Read() { var c = new Collection { Path = (path ?? "").Trim(), Protected = locked, Wrap = (wrap ?? "").Trim(), WrapItem = (single ?? "").Trim(), IdField = id, Seed = Seed.Text.Trim(), Request = Request.Text.Trim() }; c.Validate(); return c; }
    }

    /// <summary>The lists that requests really change, and who may change them.</summary>
    public class DataModel : Notify
    {
        class Access { public Dictionary<string, List<string>> Roles = new(); public List<string> DefaultRoles = new(); public List<TestUser> Users = new(); }
        readonly ServersModel model; DataEditor editor; public DataModel(ServersModel model) { this.model = model; }
        public ObservableCollection<DataRow> Rows { get; } = new(); public bool IsEmpty => Rows.Count == 0;
        public DataEditor Editor { get => editor; private set { if (Set(ref editor, value)) { Raise(nameof(HasEditor)); model.PageChanged(); } } } public bool HasEditor => editor != null;
        public bool Keep { get => model.Shared.DataFile.Length > 0; set { if (value == Keep) return; model.Shared.DataFile = value ? "data.db" : ""; model.StoreShared(); Raise(nameof(Keep)); model.Write(Lang.T("يعمل هذا الاختيار عند التشغيل التالي للسيرفر.")); } }
        public string RolesText => model.Shared.Roles.Count == 0 ? Lang.T("لا توجد أدوار، فكل من سجّل الدخول يستطيع كل شيء.") : Lang.T("الأدوار: ") + string.Join(", ", model.Shared.Roles.Keys) + Lang.T("   •   المستخدمون: ") + model.Shared.Users.Count;

        internal void Show() { Rows.Clear(); foreach (var c in model.Shared.Collections) Rows.Add(new DataRow(c)); Raise(nameof(IsEmpty), nameof(Keep), nameof(RolesText)); Tick(); }
        public void Tick() { var s = model.Running.Values.FirstOrDefault(); foreach (var r in Rows) r.Count = s == null ? "" : Lang.T("الآن: ") + s.Count(r.Item.Name); }

        public void Edit(DataRow r) { Editor = new DataEditor(r?.Item); }
        public void EditRoles()
        {
            var a = model.Shared; var now = new Access { Roles = a.Roles, DefaultRoles = a.DefaultRoles, Users = a.Users };
            if (now.Roles.Count + now.Users.Count == 0) now = new Access { Roles = { ["admin"] = new() { "*" }, ["viewer"] = new() { "products:read" } }, DefaultRoles = { "viewer" }, Users = { new TestUser { Login = "admin@example.com", Password = "secret123", Roles = { "admin" } } } };
            Editor = new DataEditor(System.Text.Json.JsonSerializer.Serialize(new { now.Roles, now.DefaultRoles, Users = now.Users.Select(u => new { u.Login, u.Password, u.Roles, u.Values }) }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        }
        public void Close() { Editor = null; }

        public void Save()
        {
            var page = Editor; if (page == null) return;
            try
            {
                if (page.Roles)
                {
                    var a = page.Seed.Text.Trim().Length == 0 ? new Access() : new JavaScriptSerializer().ConvertToType<Access>(Analyzer.Parse(page.Seed.Text, "JSON"));
                    var unknown = a.DefaultRoles.Concat(a.Users.SelectMany(u => u.Roles)).FirstOrDefault(r => !a.Roles.ContainsKey(r)); if (unknown != null) throw new InputException(Lang.T("هذا الدور غير موجود في الأدوار: ") + unknown);
                    model.Shared.Roles = a.Roles; model.Shared.DefaultRoles = a.DefaultRoles; model.Shared.Users = a.Users;
                    if (model.Running.Count > 0) model.Write(Lang.T("يعمل هذا الاختيار عند التشغيل التالي للسيرفر."));
                }
                else
                {
                    var c = page.Read(); var list = model.Shared.Collections.Select(x => x == page.Old ? c : x).ToList(); if (page.Old == null) list.Add(c);
                    Change(list);
                }
                model.StoreShared(); Editor = null; Show();
            }
            catch (Exception e) when (e is InputException or InvalidOperationException) { page.Error = e.Message; }
        }

        void Change(List<Collection> list)
        {
            var twice = list.GroupBy(c => c.Route).FirstOrDefault(g => g.Count() > 1); if (twice != null) throw new InputException(Lang.T("مسار البيانات مكرر: ") + twice.Key);
            foreach (var s in model.Running.Values) s.SetCollections(list.Concat(model.Own(s).Collections));
            model.Shared.Collections = list;
        }

        public async Task Delete(DataRow r)
        {
            if (!await model.Sure(Lang.T("حذف البيانات؟"), Lang.T("لن يعمل المسار بعد الحذف: \u200E") + r.Route, Lang.T("حذف"))) return;
            Change(model.Shared.Collections.Where(c => c != r.Item).ToList()); model.StoreShared(); Show();
        }

        public async Task Reset()
        {
            if (!await model.Sure(Lang.T("إعادة البيانات إلى بدايتها؟"), Lang.T("يُحذف كل ما أضافته الطلبات أو عدّلته في السيرفرات العاملة."), Lang.T("إعادة"))) return;
            foreach (var s in model.Running.Values) s.ResetData(); Tick();
        }
    }
}
