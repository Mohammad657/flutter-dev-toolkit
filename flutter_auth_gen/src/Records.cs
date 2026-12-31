using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace FlutterAuthGen
{
    /// <summary>A list of items that requests really change: GET, POST, PUT, PATCH and DELETE on one path.</summary>
    public class Collection
    {
        /// <summary>For example products, or shops/items.</summary>
        public string Path = "";
        public string IdField = "id";
        public bool Protected = true;
        /// <summary>The field that holds the items of a list answer. Empty: the answer is the list itself, and the number of all items is in the header X-Total-Count.</summary>
        public string Wrap = "data";
        /// <summary>The same for the answer with one item.</summary>
        public string WrapItem = "data";
        /// <summary>The parameter that starts after an item, such as cursor or starting_after. Empty: the list has page numbers.</summary>
        public string Cursor = "";
        /// <summary>Where the answer has the next cursor, such as next_cursor or meta.next_cursor.</summary>
        public string Next = "";
        /// <summary>The items at the start and after a reset, as a JSON list.</summary>
        public string Seed = "";
        /// <summary>An example of a new item. Its fields are required, with the same types. Empty: everything is accepted.</summary>
        public string Request = "";

        public string Route { get { return "/" + (Path ?? "").Trim().Trim('/'); } }
        /// <summary>The name in permissions, such as products:read.</summary>
        public string Name { get { return Route.Substring(1); } }
        public Collection Copy() { return (Collection)MemberwiseClone(); }

        public void Validate()
        {
            if (!Regex.IsMatch(Route, @"\A(/[\w.-]+)+\z")) throw new InputException(Lang.T("مسار البيانات غير صحيح. مثال: products: ") + Path);
            if (!Regex.IsMatch(IdField ?? "", @"\A\w+\z")) throw new InputException(Lang.T("اسم حقل المعرّف غير صحيح: ") + IdField);
            if (!Regex.IsMatch(Cursor ?? "", @"\A\w*\z") || !Regex.IsMatch(Next ?? "", @"\A(\w+(\.\w+)*)?\z")) throw new InputException(Name + Lang.T(": اسم الـ cursor أو مكانه غير صحيح."));
            if (!string.IsNullOrWhiteSpace(Request) && !(Analyzer.Parse(Request, Name) is Dictionary<string, object>)) throw new InputException(Name + Lang.T("، الطلب: يجب أن يكون JSON كائنًا يبدأ بـ { ."));
            var ids = new HashSet<string>();
            foreach (var i in Items()) if (i.ContainsKey(IdField) && !ids.Add(Text(i[IdField]))) throw new InputException(Name + Lang.T(": المعرّف مكرر في البيانات الأولية: ") + Text(i[IdField]));
        }

        public List<Dictionary<string, object>> Items()
        {
            if (string.IsNullOrWhiteSpace(Seed)) return new List<Dictionary<string, object>>();
            var list = Analyzer.Parse(Seed, Name + Lang.T("، البيانات الأولية")) as object[];
            if (list == null || list.Any(x => !(x is Dictionary<string, object>))) throw new InputException(Name + Lang.T("، البيانات الأولية: يجب أن تكون قائمة كائنات JSON تبدأ بـ [ ."));
            return list.Cast<Dictionary<string, object>>().ToList();
        }

        internal static string Text(object v) { return v == null ? "" : v is bool ? ((bool)v ? "true" : "false") : Convert.ToString(v, CultureInfo.InvariantCulture); }
    }

    /// <summary>Where the items are kept. Callers hold the lock of the server.</summary>
    public interface IRecords : IDisposable
    {
        /// <summary>False until Replace was called once, also in an earlier run.</summary>
        bool Has(string collection);
        List<Dictionary<string, object>> All(string collection);
        void Put(string collection, string id, Dictionary<string, object> item);
        bool Delete(string collection, string id);
        void Replace(string collection, List<KeyValuePair<string, Dictionary<string, object>>> items);
        /// <summary>A number that was never used in this collection.</summary>
        long NextId(string collection);
    }

    public class MemoryRecords : IRecords
    {
        readonly Dictionary<string, List<KeyValuePair<string, string>>> all = new Dictionary<string, List<KeyValuePair<string, string>>>(); readonly Dictionary<string, long> last = new Dictionary<string, long>();
        List<KeyValuePair<string, string>> Of(string c) { List<KeyValuePair<string, string>> l; if (!all.TryGetValue(c, out l)) all[c] = l = new List<KeyValuePair<string, string>>(); return l; }
        public bool Has(string c) { return all.ContainsKey(c); }
        // Kept as text, so that nobody changes an item without Put.
        public List<Dictionary<string, object>> All(string c) { return Of(c).Select(x => (Dictionary<string, object>)Analyzer.Parse(x.Value, c)).ToList(); }
        public void Put(string c, string id, Dictionary<string, object> item)
        {
            var l = Of(c); var i = l.FindIndex(x => x.Key == id); var row = new KeyValuePair<string, string>(id, AuthServer.Serialize(item)); long n;
            if (i < 0) l.Add(row); else l[i] = row;
            if (long.TryParse(id, out n)) last[c] = Math.Max(n, last.ContainsKey(c) ? last[c] : 0);
        }
        public bool Delete(string c, string id) { return Of(c).RemoveAll(x => x.Key == id) > 0; }
        public void Replace(string c, List<KeyValuePair<string, Dictionary<string, object>>> items) { all[c] = new List<KeyValuePair<string, string>>(); last.Remove(c); foreach (var i in items) Put(c, i.Key, i.Value); }
        public long NextId(string c) { return (last.ContainsKey(c) ? last[c] : 0) + 1; }
        public void Dispose() { }
    }

    /// <summary>Somebody who can sign in, next to the account of the example.</summary>
    public class TestUser { public string Login = "", Password = ""; public List<string> Roles = new List<string>(); public Dictionary<string, object> Values = new Dictionary<string, object>(); }

    public partial class AuthServer
    {
        /// <summary>Opens a file that keeps the items. Null in the build without a database.</summary>
        public static Func<string, IRecords> Database;
        List<Collection> collections = new List<Collection>();
        IRecords records = new MemoryRecords();
        static readonly string[] Reserved = { "q", "search", "sort", "order", "page", "limit", "per_page", "perpage", "pagesize", "page_size" };
        public const string ResetPath = "/_test/reset";

        void OpenRecords()
        {
            if (!string.IsNullOrWhiteSpace(Config.DataFile))
            {
                if (Database == null) throw new InputException(Lang.T("حفظ البيانات في ملف متاح في النسخة الجديدة فقط."));
                records = Database(Config.DataFile);
            }
            SetCollections(Config.Collections ?? new List<Collection>());
        }

        /// <summary>Replaces the collections, also while the server runs. Items that are already kept stay.</summary>
        public void SetCollections(IEnumerable<Collection> list)
        {
            var copy = list.Select(c => c.Copy()).ToList();
            foreach (var c in copy) c.Validate();
            var twice = copy.GroupBy(c => c.Route).FirstOrDefault(g => g.Count() > 1);
            if (twice != null) throw new InputException(Lang.T("مسار البيانات مكرر: ") + twice.Key);
            foreach (var c in copy) if (Routes().Any(r => r == c.Route || r.StartsWith(c.Route + "/"))) throw new InputException(Lang.T("المسار \u200E") + c.Route + Lang.T("\u200E يستخدمه الـ Auth في سيرفر ") + Kind.Title + ".");
            lock (gate) { collections = copy; foreach (var c in copy) if (!records.Has(c.Name)) Seed(c); }
        }

        void Seed(Collection c)
        {
            var next = 1L; var items = new List<KeyValuePair<string, Dictionary<string, object>>>(); var given = c.Items();
            foreach (var i in given) { long n; if (i.ContainsKey(c.IdField) && long.TryParse(Collection.Text(i[c.IdField]), out n)) next = Math.Max(next, n + 1); }
            foreach (var i in given) { if (!i.ContainsKey(c.IdField)) i[c.IdField] = next++; items.Add(new KeyValuePair<string, Dictionary<string, object>>(Collection.Text(i[c.IdField]), i)); }
            records.Replace(c.Name, items);
        }

        /// <summary>Every collection has the items of its start again.</summary>
        public void ResetData() { lock (gate) foreach (var c in collections) Seed(c); log(Lang.T("عادت البيانات إلى بدايتها.")); }
        public int Count(string collection) { lock (gate) return records.Has(collection) ? records.All(collection).Count : 0; }

        // ---- Requests ----

        bool AnswerRecords(HttpRequest r, HttpResponse response)
        {
            var path = Route(r.Path);
            if (collections.Count > 0 && path == ResetPath && r.Method == "POST") { ResetData(); response.Status = 204; return true; }
            // shops/items wins over shops.
            var c = collections.Where(x => path == x.Route || path.StartsWith(x.Route + "/") && path.IndexOf('/', x.Route.Length + 1) < 0).OrderByDescending(x => x.Route.Length).FirstOrDefault();
            if (c == null) return false;
            var id = path == c.Route ? null : path.Substring(c.Route.Length + 1);
            var action = r.Method == "GET" || r.Method == "HEAD" ? "read" : r.Method == "POST" ? "create" : r.Method == "DELETE" ? "delete" : "update";
            if (c.Protected) { string token; Need(Authenticate(r, out token), c.Name + ":" + action); }
            if (id == null)
            {
                if (action == "read") { List(c, Form(r.Query), response); return true; }
                if (action != "create") throw new ApiError(405, "Use GET or POST");
                Create(c, Body(r), response);
                return true;
            }
            if (action == "create") throw new ApiError(405, "Use GET, PUT, PATCH or DELETE");
            var item = records.All(c.Name).FirstOrDefault(i => Collection.Text(i[c.IdField]) == id);
            if (item == null) throw new ApiError(404, "Not found");
            if (action == "delete") { records.Delete(c.Name, id); Changed(c, "deleted", Map(c.IdField, item[c.IdField])); response.Status = 204; return true; }
            if (action == "update")
            {
                var body = Body(r); var kept = item[c.IdField];
                if (r.Method == "PUT") { CheckItem(c, body, true); item = body; }
                else { CheckItem(c, body, false); foreach (var kv in body) item[kv.Key] = kv.Value; }
                item[c.IdField] = kept; // the path says which item it is
                records.Put(c.Name, id, item);
                Changed(c, "updated", item);
            }
            response.Json = Serialize(One(c, item));
            return true;
        }

        object One(Collection c, Dictionary<string, object> item) { return string.IsNullOrEmpty(c.WrapItem) ? item : new Dictionary<string, object> { { c.WrapItem, item } }; }

        void Create(Collection c, Dictionary<string, object> body, HttpResponse response)
        {
            CheckItem(c, body, true);
            var all = records.All(c.Name); object given;
            if (!body.TryGetValue(c.IdField, out given) || given == null || Collection.Text(given).Length == 0)
                // The ids go on in the way they started.
                given = all.Count == 0 || all.All(i => { long n; return !(i[c.IdField] is string) && long.TryParse(Collection.Text(i[c.IdField]), out n); }) ? (object)records.NextId(c.Name) : Guid.NewGuid().ToString();
            else if (all.Any(i => Collection.Text(i[c.IdField]) == Collection.Text(given))) throw new ApiError(409, "This id exists");
            var item = new Dictionary<string, object> { { c.IdField, given } };
            foreach (var kv in body) if (kv.Key != c.IdField) item[kv.Key] = kv.Value;
            records.Put(c.Name, Collection.Text(given), item);
            Changed(c, "created", item);
            response.Status = 201; response.Json = Serialize(One(c, item));
            Add(response, "Location", c.Route + "/" + Uri.EscapeDataString(Collection.Text(given)));
        }

        /// <summary>All fields of the example must be there. For a change of some fields, only their types count.</summary>
        void CheckItem(Collection c, Dictionary<string, object> body, bool whole)
        {
            if (string.IsNullOrWhiteSpace(c.Request)) return;
            var want = ParseObject(c.Request, c.Name); var errors = new Dictionary<string, object>();
            if (!whole) want = want.Where(kv => body.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
            Check(want, body, "", false, errors);
            if (errors.Count > 0) throw new ApiError(422, "The given data was invalid", errors);
        }

        void List(Collection c, Dictionary<string, object> query, HttpResponse response)
        {
            var items = records.All(c.Name);
            Func<string, string> option = names => { foreach (var n in names.Split('|')) foreach (var q in query) if (q.Key.Equals(n, StringComparison.OrdinalIgnoreCase)) return (string)q.Value; return ""; };
            foreach (var q in query) if (!Reserved.Contains(q.Key.ToLowerInvariant()) && !q.Key.Equals(c.Cursor, StringComparison.OrdinalIgnoreCase)) { var f = q; items = items.Where(i => Fits(i, f.Key, (string)f.Value)).ToList(); }
            var words = option("q|search").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > 0) items = items.Where(i => { var text = string.Join("\n", Leaves(i).Select(l => Collection.Text(l.Value is object[] ? Serialize(l.Value) : l.Value))); return words.All(w => text.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0); }).ToList();
            var sort = option("sort");
            if (sort.Length > 0)
            {
                IOrderedEnumerable<Dictionary<string, object>> sorted = null; var down = option("order").Equals("desc", StringComparison.OrdinalIgnoreCase);
                foreach (var part in sort.Split(','))
                {
                    var name = part.TrimStart('-', '+'); var back = part.StartsWith("-") || down; var by = new ValueOrder();
                    Func<Dictionary<string, object>, object> field = i => Analyzer.Get(i, name.Split('.'));
                    sorted = sorted == null ? back ? items.OrderByDescending(field, by) : items.OrderBy(field, by) : back ? sorted.ThenByDescending(field, by) : sorted.ThenBy(field, by);
                }
                items = sorted.ToList();
            }
            var total = items.Count; int page, limit; var paged = option("page").Length > 0 || option("limit|per_page|perpage|pagesize|page_size").Length > 0;
            if (!int.TryParse(option("page"), out page)) page = 1;
            if (!int.TryParse(option("limit|per_page|perpage|pagesize|page_size"), out limit)) limit = 20;
            if (page < 1 || limit < 1 || limit > 1000) throw new ApiError(422, "page and limit must be 1 or more, and limit at most 1000");
            string next = null; var cursors = !string.IsNullOrEmpty(c.Cursor);
            if (cursors)
            {
                var from = option(c.Cursor); var at = from.Length == 0 ? 0 : items.FindIndex(i => Collection.Text(i[c.IdField]) == from) + 1;
                if (from.Length > 0 && at == 0) throw new ApiError(400, c.Cursor + " is not valid");
                items = items.Skip(at).Take(limit).ToList(); if (at + limit < total) next = Collection.Text(items.Last()[c.IdField]);
            }
            else if (paged) items = items.Skip((int)Math.Min(int.MaxValue, (page - 1L) * limit)).Take(limit).ToList();
            Add(response, "X-Total-Count", total + "");
            if (string.IsNullOrEmpty(c.Wrap)) { response.Json = Serialize(items); return; }
            var result = new Dictionary<string, object> { { c.Wrap, items }, { "total", total } };
            if (cursors) SetNext(result, c.Next, next); else if (paged) { result["page"] = page; result["limit"] = limit; result["pages"] = (total + limit - 1) / limit; }
            response.Json = Serialize(result);
        }

        static void SetNext(Dictionary<string, object> result, string path, object next)
        {
            if (string.IsNullOrEmpty(path)) return;
            var keys = path.Split('.'); foreach (var k in keys.Take(keys.Length - 1)) { object inner; if (!result.TryGetValue(k, out inner) || !(inner is Dictionary<string, object>)) result[k] = inner = new Dictionary<string, object>(); result = (Dictionary<string, object>)inner; }
            result[keys.Last()] = next;
        }

        /// <summary>price=5, price_gte=5, price_lte=5 or title_like=pen. Several values with commas mean one of them.</summary>
        static bool Fits(Dictionary<string, object> item, string name, string value)
        {
            var end = Regex.Match(name, "_(gte|lte|gt|lt|ne|like)$"); var op = end.Success && Analyzer.Get(item, name.Split('.')) == null ? end.Groups[1].Value : "";
            if (op.Length > 0) name = name.Substring(0, end.Index);
            var v = Analyzer.Get(item, name.Split('.'));
            if (op == "like") return Collection.Text(v).IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
            if (op == "gte" || op == "lte" || op == "gt" || op == "lt")
            {
                if (v == null) return false;
                decimal n; var c = new ValueOrder().Compare(v, v is string || !decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out n) ? (object)value : n);
                return op == "gte" ? c >= 0 : op == "lte" ? c <= 0 : op == "gt" ? c > 0 : c < 0;
            }
            var list = v as object[];
            var same = value.Split(',').Any(x => list != null ? list.Any(y => Collection.Text(y).Equals(x, StringComparison.OrdinalIgnoreCase)) : Collection.Text(v).Equals(x, StringComparison.OrdinalIgnoreCase));
            return op == "ne" ? !same : same;
        }

        /// <summary>Nothing, then numbers, then texts.</summary>
        class ValueOrder : IComparer<object>
        {
            static int Rank(object v) { return v == null ? 0 : v is bool ? 1 : v is string ? 3 : v is IFormattable ? 2 : 4; }
            public int Compare(object a, object b)
            {
                var r = Rank(a).CompareTo(Rank(b));
                if (r != 0 || a == null) return r;
                if (Rank(a) == 2) return Convert.ToDecimal(a, CultureInfo.InvariantCulture).CompareTo(Convert.ToDecimal(b, CultureInfo.InvariantCulture));
                return string.Compare(Collection.Text(a), Collection.Text(b), StringComparison.OrdinalIgnoreCase);
            }
        }

        // ---- Roles ----

        bool HasRoles { get { return Config.Roles != null && Config.Roles.Count > 0; } }

        void AddUsers()
        {
            foreach (var role in (Config.Users ?? new List<TestUser>()).SelectMany(u => u.Roles ?? new List<string>()).Concat(Config.DefaultRoles ?? new List<string>()))
                if (HasRoles && !Config.Roles.ContainsKey(role)) throw new InputException(Lang.T("هذا الدور غير موجود في الأدوار: ") + role);
            accounts[0].Roles = Config.DefaultRoles ?? new List<string>();
            foreach (var u in Config.Users ?? new List<TestUser>())
            {
                if (string.IsNullOrWhiteSpace(u.Login)) throw new InputException(Lang.T("اكتب اسم الدخول لكل مستخدم."));
                var a = FindAccount(u.Login);
                if (a == null)
                {
                    if (string.IsNullOrEmpty(u.Password) && !Kind.SendCode) throw new InputException(Lang.T("اكتب كلمة مرور للمستخدم ") + u.Login);
                    a = new Account { Id = nextId++, Name = u.Login, Pass = u.Password ?? "" }; accounts.Add(a);
                    a.Values[identifier] = u.Login;
                }
                foreach (var v in u.Values ?? new Dictionary<string, object>()) a.Values[Analyzer.Norm(v.Key)] = v.Value;
                a.Roles = u.Roles ?? new List<string>();
            }
        }

        List<string> Permissions(Account a) { return a.Roles.Where(r => Config.Roles.ContainsKey(r)).SelectMany(r => Config.Roles[r]).Distinct().ToList(); }

        /// <summary>* is everything, products:* everything about products. Without roles in the settings, everybody who signed in may do everything.</summary>
        void Need(Account a, string permission)
        {
            if (!HasRoles || string.IsNullOrWhiteSpace(permission)) return;
            if (!Permissions(a).Any(p => p == "*" || p == permission || p.EndsWith(":*") && permission.StartsWith(p.Substring(0, p.Length - 1)))) throw new ApiError(403, "Missing permission: " + permission);
        }

        // ---- Docs ----

        void AddRecordDocs(Dictionary<string, object> paths, object[] secured)
        {
            foreach (var c in collections)
            {
                var example = c.Items().FirstOrDefault() ?? (string.IsNullOrWhiteSpace(c.Request) ? new Dictionary<string, object>() : ParseObject(c.Request, c.Name)); if (!example.ContainsKey(c.IdField)) example = new Dictionary<string, object> { { c.IdField, 1 } }.Concat(example).ToDictionary(x => x.Key, x => x.Value);
                var fresh = string.IsNullOrWhiteSpace(c.Request) ? example.Where(x => x.Key != c.IdField).ToDictionary(x => x.Key, x => x.Value) : ParseObject(c.Request, c.Name);
                var list = string.IsNullOrEmpty(c.Wrap) ? (object)new object[] { example } : Map(c.Wrap, new object[] { example }, "total", 1); if (!string.IsNullOrEmpty(c.Cursor) && !string.IsNullOrEmpty(c.Wrap)) SetNext((Dictionary<string, object>)list, c.Next, Collection.Text(example[c.IdField])); var one = One(c, example); var id = new object[] { Map("name", "id", "in", "path", "required", true, "schema", Map("type", example[c.IdField] is string ? "string" : "integer")) };
                Func<string, string, object, object, Dictionary<string, object>> op = (title, status, answer, body) =>
                {
                    var o = Map("summary", title, "tags", new object[] { c.Name }, "operationId", title + "_" + Regex.Replace(c.Name, @"\W+", "_"), "responses", Map(status, answer == null ? Map("description", "No Content") : Content(HttpServer.Reason(int.Parse(status)), answer)));
                    if (body != null) o["requestBody"] = Json(body); if (c.Protected) o["security"] = secured; return o;
                };
                var get = op("list", "200", list, null); get["parameters"] = (string.IsNullOrEmpty(c.Cursor) ? new[] { "page", "limit" } : new[] { "limit" }).Select(n => (object)Map("name", n, "in", "query", "schema", Map("type", "integer"))).Concat((string.IsNullOrEmpty(c.Cursor) ? new[] { "q", "sort" } : new[] { c.Cursor, "q", "sort" }).Select(n => (object)Map("name", n, "in", "query", "schema", Map("type", "string")))).ToArray();
                if (!paths.ContainsKey(c.Route)) paths[c.Route] = Map(); var all = (Dictionary<string, object>)paths[c.Route];
                if (!all.ContainsKey("get")) all["get"] = get; if (!all.ContainsKey("post")) all["post"] = op("create", "201", one, fresh);
                var single = Map("parameters", id, "get", op("read", "200", one, null), "put", op("replace", "200", one, fresh), "patch", op("change", "200", one, fresh), "delete", op("delete", "204", null, null));
                if (!paths.ContainsKey(c.Route + "/{id}")) paths[c.Route + "/{id}"] = single;
            }
        }
    }
}
