using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace FlutterAuthGen
{
    /// <summary>What the pages of one addition know about each other: a list opens its items, and an item can be edited and deleted.</summary>
    class Link
    {
        public string Constant, Action, CubitImport, ParamsImport, EntityImport, Type; public bool Page; public List<Param> All; public Shape Data;
        public List<Param> Path { get { return All.Where(p => p.InPath).ToList(); } }
        /// <summary>True when the variables of the path are enough.</summary>
        public bool Plain { get { return All.All(p => p.InPath || p.Default != null || p.Field.Nullable); } }
        public string Open(IEnumerable<string> values) { var v = values.ToList(); return "context.push<bool>(Routes." + Constant + (v.Count == 0 ? "" : "Path(" + string.Join(", ", v) + ")"); }
    }

    public static partial class Features
    {
        internal static string PathShape(string url) { return Regex.Replace(Regex.Replace(url, "^https?://[^/]+", "").Trim('/'), @"\{[^}]*\}|(?<=/):[A-Za-z_]\w*", "{}"); }

        /// <summary>The parameters of a list that the user of the app changes.</summary>
        class ListQuery
        {
            public Param Page, Offset, Cursor, Search; public List<Param> Filters = new List<Param>();
            public bool Any { get { return Page != null || Offset != null || Cursor != null || Search != null || Filters.Count > 0; } }
            public ListQuery(List<Param> all, Param cursor = null)
            {
                Cursor = cursor;
                foreach (var p in all.Where(p => p.InQuery && p != cursor))
                {
                    var n = Analyzer.Norm(p.Key); var number = p.Field.Kind == "int" && p.Default != null; var free = p.Field.Kind == "string" && p.Field.Nullable;
                    if (number && Page == null && IsPageKey(n)) Page = p;
                    else if (number && Offset == null && Regex.IsMatch(n, @"\A(offset|skip|start)\z")) Offset = p;
                    else if (free && Search == null && Regex.IsMatch(n, @"\A(q|query|search|searchterm|keyword|keywords|term)\z")) Search = p;
                    else if (free && !IsLimitKey(n)) Filters.Add(p);
                }
            }
        }

        /// <summary>The key of an item. Without one an item cannot be opened.</summary>
        static Shape IdOf(Shape data) { return data.Kind != "objects" ? null : data.Fields.FirstOrDefault(f => (f.Kind == "int" || f.Kind == "string") && Regex.IsMatch(Analyzer.Norm(f.Key), @"\A(id|uuid)\z")); }

        class PageWork
        {
            public FeaturePlan Plan; public FeatureConfig Config; public Link Self; public string Live, Url, Language, Feature, Action, Action_, Pass, Dir, Own; public bool IsGet, List, Download; public Dictionary<string, string> Vars; public HashSet<string> Flags; public Func<string, string> Render; public ListQuery Query;
        }

        /// <summary>The page and its route. All requests of the addition are known here.</summary>
        static void WritePage(PageWork w)
        {
            var plan = w.Plan; var vars = w.Vars; var flags = w.Flags; var all = w.Self.All; var path = w.Self.Path; var data = w.Self.Data; var action = w.Action; var Action = Pascal(action); var ar = w.Language == "ar";
            var newStrings = new List<string>(); var strings = plan.Read("lib/core/constants/app_strings.dart");
            Action<string, string> text = (name, value) => { if (!Regex.IsMatch(strings, @"\b" + name + @"\s*=") && !newStrings.Any(s => s.Contains(" " + name + " ="))) newStrings.Add("static const " + name + " = " + Dart.Str(value) + ";"); };
            var human = Regex.Replace(PathShape(w.Url), @"\{\}|/+$", "").Split('/').LastOrDefault(x => x.Length > 0) ?? w.Feature; var title = (w.Config.PageTitle ?? "").Trim();
            text(action + "Title", title.Length > 0 ? title : w.List && w.IsGet ? Human(w.Feature) : Human(w.IsGet ? Singular(Camel(human)) : action));
            text("retry", ar ? "إعادة المحاولة" : "Try again");

            var shape = PathShape(w.Url); var links = plan.Links; Link open = null, create = null, edit = null, delete = null, item = null;
            var args = new List<string>(); var fields = new List<string>(); var callbacks = new List<string>(); var imports = new List<string>(); var routeImports = new List<string>(); var cubits = new List<string>();
            var mine = path.Select(p => "params." + p.Field.Name).ToList(); string page;
            if (w.Live != null)
            {
                page = "live_page"; text("noData", ar ? "لا توجد بيانات" : "Nothing here yet"); vars["subtitle"] = ""; vars["tile"] = "Text('${message.data}')"; vars["pageParams"] = all.Count > 0 ? "widget.params" : "";
                if (data != null) { ListPage(data, vars, flags, text, ar); if (vars["tile"].Contains("index")) vars["tile"] = "Text(message.event)"; }
                if (w.Live == "websocket") { flags.Add("socket"); text("message", ar ? "رسالة" : "Message"); text("send", ar ? "إرسال" : "Send"); }
                if (all.Count > 0) { args.Add("required this.params, "); fields.Add("final " + Action + "Params params;"); callbacks.Add("params: params,"); }
            }
            else if (w.Download)
            {
                text("download", ar ? "تنزيل" : "Download"); text("savedIn", ar ? "حُفظ الملف في:" : "The file was saved in:"); page = "download_page";
                if (all.Count > 0) { args.Add("required this.params, "); fields.Add("final " + Action + "Params params;"); callbacks.Add("params: params,"); }
            }
            else if (w.IsGet && w.List)
            {
                var id = IdOf(data);
                if (id != null && links.TryGetValue("GET " + shape + "/{}", out open) && open.Page && open.Plain) { flags.Add("open"); vars["id"] = id.Name; args.Add("required this.onOpen, "); fields.Add("final Future<bool?> Function(" + data.ClassName + " item) onOpen;"); callbacks.Add("onOpen: (item) => " + open.Open(mine.Concat(new[] { "'${item." + id.Name + "}'" })) + "),"); }
                if (links.TryGetValue("POST " + shape, out create) && create.Page) { flags.Add("create"); text("add", ar ? "إضافة" : "Add"); args.Add("required this.onCreate, "); fields.Add("final Future<bool?> Function() onCreate;"); callbacks.Add("onCreate: () => " + create.Open(mine) + "),"); }
                if (flags.Contains("open") || flags.Contains("create")) flags.Add("change");
                page = ListPage(data, vars, flags, text, ar);
                if (w.Query.Any) { page = "paged_page"; Paged(w, text, ar); }
                if (all.Count > 0 && (!w.Query.Any || path.Count > 0)) { args.Insert(0, "required this.params, "); fields.Insert(0, "final " + Action + "Params params;"); callbacks.Insert(0, "params: params,"); }
            }
            else if (w.IsGet)
            {
                page = DetailsPage(data, vars, flags, text);
                if (path.Count > 0 && data.Kind == "object")
                {
                    if ((links.TryGetValue("PUT " + shape, out edit) || links.TryGetValue("PATCH " + shape, out edit)) && edit.Page) { flags.Add("edit"); text("edit", ar ? "تعديل" : "Edit"); fields.Add("final Future<bool?> Function(" + data.ClassName + " data) onEdit;"); args.Add("required this.onEdit, "); callbacks.Add("onEdit: (data) => " + edit.Open(mine) + ", extra: data),"); }
                    if (links.TryGetValue("DELETE " + shape, out delete) && delete.Plain)
                    {
                        flags.Add("delete"); text("delete", ar ? "حذف" : "Delete"); text("deleteQuestion", ar ? "هل تريد الحذف؟" : "Delete this?"); text("cancel", ar ? "إلغاء" : "Cancel");
                        vars["Delete"] = Pascal(delete.Action); vars["DeleteType"] = delete.Type;
                        vars["deleteParams"] = Pascal(delete.Action) + "Params(" + string.Join(", ", delete.Path.Select((p, i) => p.Field.Name + ": widget.params." + path[i].Field.Name)) + ")";
                        imports.AddRange(new[] { delete.CubitImport, delete.ParamsImport, delete.EntityImport }); routeImports.Add(delete.CubitImport); cubits.Add(Pascal(delete.Action) + "Cubit");
                    }
                    if (flags.Contains("edit") || flags.Contains("delete")) page = "item_page";
                }
                vars["data"] = flags.Contains("rows") ? ":final data" : "";
                if (all.Count > 0) { args.Insert(0, "required this.params, "); fields.Insert(0, "final " + Action + "Params params;"); callbacks.Insert(0, "params: params,"); }
            }
            else
            {
                if (links.TryGetValue("GET " + shape, out item) && (path.Count == 0 || item.Data == null || item.Data.Kind != "object" || !item.Page)) item = null;
                var first = FormPage(all, vars, flags, text, ar, item == null ? null : item.Data);
                args.AddRange(path.Select(p => "required this." + p.Field.Name + ", ")); fields.AddRange(path.Select(p => "final String " + p.Field.Name + ";"));
                if (all.Any(p => p.Field.Kind == "file")) imports.AddRange(new[] { "app_file", "pick_file" }.Select(x => w.Own.Split('/')[0] + "/core/files/" + x + ".dart"));
                callbacks.AddRange(path.Select(p => p.Field.Name + ": state.pathParameters['" + p.Field.Name + "']!,"));
                if (first)
                {
                    args.Add("this.initial, "); fields.Add("\n/// What the fields show at first."); fields.Add("final " + item.Data.ClassName + "? initial;"); imports.Add(item.EntityImport); routeImports.Add(item.EntityImport);
                    callbacks.Add("initial: switch (state.extra) {"); callbacks.Add("  final " + item.Data.ClassName + " data => data,"); callbacks.Add("  _ => null,"); callbacks.Add("},");
                }
                callbacks.Add("onDone: () {"); callbacks.Add("  if (context.canPop()) context.pop(true);"); callbacks.Add("},"); page = "form_page";
            }
            vars["pageArgs"] = string.Concat(args); vars["pageFields"] = Lines(2, fields);
            vars["imports"] = string.Join("\n", vars["imports"].Split('\n').Concat(imports.Where(i => !string.IsNullOrEmpty(i)).Select(i => "import '" + i + "';")).Where(x => x.Length > 0).Distinct());
            // With Riverpod, pages with a value in their path have one state for each value.
            var families = new Dictionary<string, string>(); if (w.IsGet && !w.Download && all.Count > 0 && (page != "paged_page" || path.Count > 0)) families[Action] = page == "list_page" || page == "details_page" ? "params" : "widget.params";
            plan.Create(w.Dir + "presentation/pages/" + w.Action_ + "_page.dart", StateStyle.Convert(w.Render(page), plan.Style, families));

            // ---- Route ----
            var routePath = "/" + w.Feature.Replace('_', '-') + "/" + w.Action_.Replace('_', '-');
            var given = string.Join(", ", path.Select(p => p.Field.Name + ": state.pathParameters['" + p.Field.Name + "']!"));
            var route = new List<string> { "GoRoute(", "  path: Routes." + w.Self.Constant + ",", "  builder: (context, state) {" };
            if (w.IsGet && all.Count > 0) route.Add("    " + (given.Length > 0 ? "final" : "const") + " params = " + Action + "Params(" + given + ");");
            var constant = callbacks.Count == 0 || callbacks.Count == 1 && callbacks[0] == "params: params," && given.Length == 0 ? "const " : "";
            var child = constant + Action + "Page(" + string.Join("\n        ", new[] { "" }.Concat(callbacks)) + "\n      )";
            var main = "BlocProvider<" + Action + "Cubit>(\n      create: (_) => getIt" + (w.IsGet && !w.Download ? "<" + Action + "Cubit>()..load(" + w.Pass + ")" : "()") + ",";
            if (cubits.Count == 0) route.Add("    return " + main + "\n      child: " + child + ",\n    );");
            else route.Add("    return MultiBlocProvider(\n      providers: [\n" + main + "\n),\n" + string.Join("\n", cubits.Select(x => "BlocProvider<" + x + ">(create: (_) => getIt()),")) + "\n],\n      child: " + child + ",\n    );");
            route.AddRange(new[] { "  },", ")," }); var riverpod = plan.Style == "riverpod";
            var routeText = StateStyle.Convert(Lines(6, route), plan.Style);
            // Nothing but the page is left with Riverpod, and it loads itself.
            if (riverpod && !Regex.IsMatch(routeText, @"\bparams: params\b")) routeText = Regex.Replace(routeText, @"\n\s*(?:const|final) params = [^;]*;", "");
            plan.Edit("lib/app/router.dart", t =>
            {
                t = DartCode.InClass(t, "Routes", "  static const " + w.Self.Constant + " = " + Dart.Str(routePath + string.Concat(path.Select(p => "/:" + p.Field.Name))) + ";" + (path.Count == 0 ? "" :
                    "\n  static String " + w.Self.Constant + "Path(" + string.Join(", ", path.Select(p => "String " + p.Field.Name)) + ") =>\n      '" + routePath + string.Concat(path.Select(p => "/${Uri.encodeComponent(" + p.Field.Name + ")}")) + "';"), "router.dart");
                t = DartCode.Append(t, @"\bGoRouter\s*\([\s\S]*?\broutes:\s*(?:<\w+>)?\s*\[", routeText, "router.dart", true);
                return new[] { riverpod ? null : "package:flutter_bloc/flutter_bloc.dart", w.IsGet && routeText.Contains(Action + "Params(") ? w.Self.ParamsImport : null, riverpod ? null : StateStyle.Path(w.Self.CubitImport, plan.Style), w.Own + "presentation/pages/" + w.Action_ + "_page.dart" }.Concat(routeImports.Where(u => !riverpod || u == null || !u.Contains("/presentation/cubit/")).Select(u => u == null ? null : StateStyle.Path(u, plan.Style))).Where(u => !string.IsNullOrEmpty(u)).Aggregate(t, DartCode.Import);
            });
            // A form that a list opens is reached from there. The start page has the rest that needs no value.
            var fromList = !w.IsGet && links.TryGetValue("GET " + shape, out item) && item.Page;
            if (path.Count == 0 && !fromList) OnHome(plan, w.Own.Split('/')[0], action + "Title", w.Self.Constant);
            plan.Routes.Add("context.push(Routes." + (path.Count == 0 ? w.Self.Constant : w.Self.Constant + "Path(" + string.Join(", ", path.Select(p => p.Field.Name)) + ")") + ");");
            if (newStrings.Count > 0) plan.Edit("lib/core/constants/app_strings.dart", t => DartCode.InClass(t, "AppStrings", Lines(2, newStrings), "app_strings.dart"));
        }

        /// <summary>A row on the start page. An app from before 1.2.1, or one with another start page, stays as it is.</summary>
        static void OnHome(FeaturePlan plan, string package, string title, string route)
        {
            const string file = "lib/features/home/presentation/pages/home_page.dart", list = @"\bstatic\s+const\s+pages\s*=\s*<\(String,\s*String\)>\s*\["; if (!plan.Exists(file) || !Regex.IsMatch(plan.Read(file), list)) return;
            plan.Edit(file, t => DartCode.Import(DartCode.Append(t, list, "    (AppStrings." + title + ", Routes." + route + "),", "home_page.dart", true), package + "/app/router.dart"));
        }

        /// <summary>A connection that stays open: its source, the class that keeps the messages, and a page.</summary>
        static void AddLive(FeaturePlan plan, FeatureConfig c, PageWork w, string signature, Func<string, string> render)
        {
            var vars = w.Vars; var flags = w.Flags; var self = w.Self; var all = self.All; var data = self.Data; var Action = Pascal(w.Action); var style = plan.Style; var core = w.Own.Split('/')[0] + "/core/";
            if (!plan.Read("lib/core/network/dio_interceptor.dart").Contains("const authHeader")) throw new InputException(Lang.T("أنشأ إصدار أقدم من الأداة هذا المشروع، فلا يمكن إضافة اتصال مفتوح إليه."));
            if (plan.Exists("lib/core/network/token_refresher.dart")) flags.Add("refresher");
            if (!plan.Exists("lib/core/live/live_client.dart"))
            {
                plan.Create("lib/core/live/live_feed.dart", render("live_feed")); plan.Create("lib/core/live/live_client.dart", render("live_client")); plan.Create("test/core/live/live_client_test.dart", render("live_client_test"));
                plan.Edit("lib/app/injection.dart", t => DartCode.Import(DartCode.Append(t, @"\bvoid\s+configureDependencies\s*\([^)]*\)\s*\{", "  getIt.registerLazySingleton<LiveClient>(() => LiveClient(getIt(), getIt()" + (flags.Contains("refresher") ? ", getIt()" : "") + "));", "injection.dart"), core + "live/live_client.dart"));
            }
            plan.Notes.Add(Lang.T("الاتصال المفتوح لا يعمل في المتصفح."));
            var hasParams = all.Count > 0; var path = self.Path; vars["Feature"] = Pascal(Camel(w.Feature)); vars["feature"] = w.Feature; vars["action"] = w.Action; vars["Action"] = Action; vars["action_"] = w.Action_; vars["Item"] = self.Type; vars["signature"] = signature; vars["pass"] = w.Pass; vars["eventPass"] = hasParams ? "event.params" : ""; vars["constEvent"] = hasParams ? "" : "const ";
            self.CubitImport = w.Own + "presentation/cubit/" + w.Action_ + "_cubit.dart"; self.ParamsImport = hasParams ? w.Own + "domain/entities/" + w.Action_ + "_params.dart" : null; self.EntityImport = data == null ? null : w.Own + "domain/entities/" + Snake(data.ClassName) + ".dart";
            vars["imports"] = string.Join("\n", new[] { self.EntityImport, self.ParamsImport }.Where(x => x != null).Select(x => "import '" + x + "';"));
            if (hasParams) flags.Add("params");
            plan.Create(w.Dir + "domain/repositories/" + w.Action_ + "_source.dart", render("live_source"));
            var queries = all.Where(p => p.InQuery).ToList(); var lines = new List<string>();
            lines.Add("read: " + (data == null ? "(data) => data" : "(data) {\n      final json = readMap(data);\n      return json == null ? null : " + data.ClassName + "Model.fromJson(json)" + (plan.Models == "plain" ? "" : ".toEntity()") + ";\n    }") + ",");
            if (queries.Count > 0) lines.Add("query: {" + string.Join(", ", queries.Select(p => Dart.Str(p.Key) + ": params." + p.Field.Name)) + "},");
            if (w.Live == "websocket") lines.Add("socket: true,");
            if (data != null) flags.Add("model"); vars["modelImport"] = data == null ? "" : "import '" + w.Own + "data/models/" + Snake(data.ClassName) + "_model.dart';"; vars["liveArgs"] = Lines(4, lines);
            vars["endpoint"] = "ApiEndpoints." + self.Constant + (path.Count == 0 ? "" : "(" + string.Join(", ", path.Select(p => "params." + p.Field.Name)) + ")");
            plan.Create(w.Dir + "data/datasources/" + w.Action_ + "_live_source.dart", render("live_source_impl"));
            plan.Create(StateStyle.Path(w.Dir + "presentation/cubit/" + w.Action_ + "_cubit.dart", style), render("live_" + StateStyle.File(style)));
            flags.Remove("params"); flags.Remove("model");
            var registrations = new List<string> { "..registerLazySingleton<" + Action + "Source>(() => " + Action + "LiveSource(getIt()))" };
            if (style != "riverpod") registrations.Add("..registerFactory<" + Action + StateStyle.Holder(style) + ">(() => " + Action + StateStyle.Holder(style) + "(getIt()))");
            Inject(plan, w.Dir, w.Feature, w.Own, render, registrations, new[] { w.Own + "domain/repositories/" + w.Action_ + "_source.dart", w.Own + "data/datasources/" + w.Action_ + "_live_source.dart", style == "riverpod" ? null : StateStyle.Path(self.CubitImport, style) });
            if (!self.Page) return;
            if (!plan.Exists("lib/core/presentation/failure_view.dart")) plan.Create("lib/core/presentation/failure_view.dart", render("failure_view"));
            w.Vars = new Dictionary<string, string>(vars); w.Flags = new HashSet<string>(flags); w.Render = name => Generator.Template(Resource(name), name, w.Vars, w.Flags); w.Query = new ListQuery(new List<Param>()); plan.Later.Add(() => WritePage(w));
        }

        // ---- Kinds of pages ----

        static string ListPage(Shape data, Dictionary<string, string> vars, HashSet<string> flags, Action<string, string> text, bool ar)
        {
            text("noData", ar ? "لا توجد بيانات" : "Nothing here yet");
            Func<Shape, string> show = f => "Text(" + (f.Kind == "string" ? "item." + f.Name + " ?? ''" : "'${item." + f.Name + " ?? ''}'") + ")";
            if (data.Kind == "values") { vars["tile"] = "Text(" + (data.ItemKind == "string" ? "item" : "'$item'") + ")"; vars["subtitle"] = ""; flags.Add("item"); return "list_page"; }
            Shape title, second; Titles(data, out title, out second);
            vars["tile"] = title == null ? "Text('${index + 1}')" : show(title);
            vars["subtitle"] = second == null ? "" : "                      subtitle: " + show(second) + ",";
            if (title != null || second != null || flags.Contains("open")) flags.Add("item");
            return "list_page";
        }

        static void Titles(Shape data, out Shape title, out Shape second)
        {
            var scalars = data.Fields.Where(f => f.IsScalar).ToList();
            Func<string, Shape, Shape> pick = (names, not) => names.Split(' ').Select(n => scalars.FirstOrDefault(f => f != not && Analyzer.Norm(f.Key) == n)).FirstOrDefault(f => f != null);
            title = pick("title name fullname label username subject email code", null) ?? scalars.FirstOrDefault(f => f.Kind == "string") ?? scalars.FirstOrDefault();
            second = pick("description subtitle body summary price amount total status email phone date createdat", title);
        }

        static void Paged(PageWork w, Action<string, string> text, bool ar)
        {
            var q = w.Query; var vars = w.Vars; var flags = w.Flags; var state = new List<string>(); var sheet = new List<string>(); var clear = new List<string>();
            var args = w.Self.Path.Select(p => p.Field.Name + ": widget.params." + p.Field.Name).ToList();
            if (q.Search != null) { flags.Add("search"); text("search", ar ? "بحث" : "Search"); args.Add(q.Search.Field.Name + ": _search.text.trim().isEmpty ? null : _search.text.trim()"); }
            foreach (var p in q.Filters)
            {
                var name = p.Field.Name; List<string> choices; text(p.Field.LabelConst, p.Field.Label); state.Add("String? _" + name + ";"); clear.Add("_" + name + " = null;"); args.Add(name + ": _" + name);
                if (w.Config.Choices != null && w.Config.Choices.TryGetValue(p.Key, out choices) && choices.Count > 0)
                    sheet.AddRange(new[] { "DropdownButtonFormField<String?>(", "  initialValue: _" + name + ",", "  decoration: const InputDecoration(", "    labelText: AppStrings." + p.Field.LabelConst + ",", "    border: OutlineInputBorder(),", "  ),", "  items: const [", "    DropdownMenuItem(child: Text('-')),", string.Join("\n", choices.Distinct().Select(x => "DropdownMenuItem(value: " + Dart.Str(x) + ", child: Text(" + Dart.Str(x) + ")),")), "  ],", "  onChanged: (value) => _" + name + " = value,", ")," });
                else
                    sheet.AddRange(new[] { "TextFormField(", "  initialValue: _" + name + ",", "  decoration: const InputDecoration(", "    labelText: AppStrings." + p.Field.LabelConst + ",", "    border: OutlineInputBorder(),", "  ),", "  onChanged: (value) =>", "      _" + name + " = value.trim().isEmpty ? null : value.trim(),", ")," });
                sheet.Add("const SizedBox(height: 16),");
            }
            if (q.Filters.Count > 0) { flags.Add("filters"); text("filter", ar ? "تصفية" : "Filter"); text("apply", ar ? "تطبيق" : "Apply"); text("clearFilters", ar ? "مسح التصفية" : "Clear filters"); }
            vars["state"] = Lines(2, state); vars["filters"] = Lines(12, sheet); vars["clear"] = Lines(16, clear); vars["filtered"] = string.Join(" || ", q.Filters.Select(p => "_" + p.Field.Name + " != null"));
            vars["args"] = string.Join(", ", args); vars["const"] = args.Count == 0 ? "const " : "";
        }

        /// <summary>The cubit of a list with pages.</summary>
        static void PagedVars(Shape data, List<Param> all, ListQuery q, Dictionary<string, string> vars, HashSet<string> flags)
        {
            var id = IdOf(data); if (id != null) { flags.Add("known"); vars["id"] = id.Name; }
            if (q.Page != null) flags.Add("counted"); if (q.Cursor != null) flags.Add("cursor"); vars["part"] = q.Cursor != null ? "value.items" : "value";
            var limit = all.FirstOrDefault(p => p.InQuery && p.Field.Kind == "int" && p.Default != null && IsLimitKey(Analyzer.Norm(p.Key)));
            vars["done"] = q.Cursor != null ? "done" : q.Page == null && q.Offset == null ? "true" : id != null ? "fresh.isEmpty" : limit != null ? "value.length < params." + limit.Field.Name : "value.isEmpty";
            vars["Item"] = data.Kind == "objects" ? data.ClassName : data.Type("").Substring(5).TrimEnd('>');
            vars["next"] = Lines(8, all.Select(p => p.Field.Name + ": " + (p == q.Cursor ? "_next ?? " : "") + "params." + p.Field.Name + (p == q.Page ? " + _pages" : p == q.Offset ? " + (first ? 0 : state.items.length)" : "") + ","));
        }

        static string DetailsPage(Shape data, Dictionary<string, string> vars, HashSet<string> flags, Action<string, string> text)
        {
            var rows = new List<string>();
            foreach (var f in data.Fields.Where(f => f.IsScalar))
            {
                var name = "field" + Pascal(f.Name);
                text(name, f.Label);
                rows.AddRange(new[] { "ListTile(", "  title: const Text(AppStrings." + name + "),", "  subtitle: Text(" + (f.Kind == "string" ? "data." + f.Name + " ?? '-'" : "'${data." + f.Name + " ?? '-'}'") + "),", ")," });
            }
            if (rows.Count == 0 && !data.IsClass) rows.Add("ListTile(title: Text('$data')),");
            if (rows.Count > 0) flags.Add("rows");
            vars["rows"] = Lines(16, rows);
            return "details_page";
        }

        /// <summary>The fields that the page cannot fill.</summary>
        static List<Field> Unfilled(List<Param> all) { return all.Where(p => !p.InPath && !p.InQuery && p.Field.Kind == "list" && !p.Field.Omit).Select(p => p.Field).ToList(); }

        /// <summary>Gives true when some fields start with the values of the item.</summary>
        static bool FormPage(List<Param> all, Dictionary<string, string> vars, HashSet<string> flags, Action<string, string> text, bool ar, Shape item)
        {
            text("save", ar ? "حفظ" : "Save");
            text("saved", ar ? "تم الحفظ" : "Saved");
            var fields = all.Where(p => !p.InPath && !p.InQuery && !(p.Field.Omit && p.Field.Kind == "list")).Select(p => p.Field).ToList();
            var lists = fields.Where(f => f.Kind == "list").ToList();
            var inputs = fields.Except(lists).ToList();
            var files = inputs.Where(f => f.Kind == "file").ToList();
            var typed = inputs.Where(f => f.Kind != "bool" && f.Kind != "file").ToList();
            foreach (var f in files) if (!f.Nullable) text("chooseFile", ar ? "اختر الملف أولًا" : "Choose the file first");
            vars["files"] = Lines(4, files.SelectMany(f => new[] { "final " + f.Name + " = _" + f.Name + ";" }.Concat(f.Nullable ? new string[0] : new[] { "if (" + f.Name + " == null) {", "  _show(AppStrings.chooseFile);", "  return;", "}" })));
            if (typed.Any(f => !f.Nullable || f.Kind != "string")) flags.Add("validators");
            var path = all.Where(p => p.InPath).ToList(); var known = false;
            Func<Field, string> start = f =>
            {
                var key = all.First(p => p.Field == f).Key; var s = item == null || f.Password ? null : item.Fields.FirstOrDefault(x => x.Key == key && !x.Unknown); if (s == null || !s.IsScalar || (f.Kind == "bool") != (s.Kind == "bool")) return null;
                known = true; return "widget.initial?." + s.Name + (s.Kind == "string" || s.Kind == "bool" ? "" : s.Kind == "date" ? "?.toIso8601String()" : "?.toString()");
            };
            vars["state"] = Lines(2, inputs.Select(f =>
            {
                if (f.Kind == "file") return "AppFile? _" + f.Name + ";";
                var from = start(f); var normal = true.Equals(f.Sample) ? "true" : "false";
                return f.Kind == "bool" ? (from == null ? "bool _" + f.Name + " = " + normal : "late bool _" + f.Name + " = " + from + " ?? " + normal) + ";"
                    : (from == null ? "final _" + f.Name + " = TextEditingController()" : "late final _" + f.Name + " = TextEditingController(\n    text: " + from + ",\n  )") + ";";
            }));
            if (typed.Count > 0) flags.Add("dispose");
            vars["dispose"] = Lines(4, typed.Select(f => "_" + f.Name + ".dispose();"));
            var args = path.Select(p => p.Field.Name + ": widget." + p.Field.Name + ",").Concat(fields.Select(f =>
                f.Kind == "file" ? f.Name + ": " + f.Name + "," : f.Kind != "list" ? f.Name + ": " + Generator.Read(f) + "," : "// Add an input for this value.\n        " + f.Name + ": const " + (f.ListType.StartsWith("Map") ? "{}" : "[]") + ",")).ToList();
            vars["submit"] = all.Count == 0 ? "" : args.Count == 0 ? "const " + vars["Action"] + "Params()" : "\n      " + vars["Action"] + "Params(\n" + Lines(8, args) + "\n      ),\n    ";
            var w = new List<string>();
            foreach (var f in inputs)
            {
                text(f.LabelConst, f.Label);
                if (f.Kind == "bool") w.AddRange(new[] { "SwitchListTile(", "  title: const Text(AppStrings." + f.LabelConst + "),", "  contentPadding: EdgeInsets.zero,", "  value: _" + f.Name + ",", "  onChanged: (value) => setState(() => _" + f.Name + " = value),", ")," });
                else if (f.Kind == "file") w.AddRange(new[] { "OutlinedButton.icon(", "  onPressed: loading", "      ? null", "      : () async {", "          final file = await pickFile();", "          if (file == null || !mounted) return;", "          setState(() => _" + f.Name + " = file);", "        },", "  icon: const Icon(Icons.attach_file),", "  label: Text(_" + f.Name + "?.name ?? AppStrings." + f.LabelConst + "),", ")," });
                else
                {
                    w.AddRange(new[] { "TextFormField(", "  controller: _" + f.Name + ",", "  decoration: const InputDecoration(", "    labelText: AppStrings." + f.LabelConst + ",", "    border: OutlineInputBorder(),", "  )," });
                    if (f.Password) w.Add("  obscureText: true,");
                    var keyboard = f.Email ? "TextInputType.emailAddress" : f.Phone ? "TextInputType.phone" : f.Kind == "int" ? "TextInputType.number" : f.Kind == "double" ? "const TextInputType.numberWithOptions(decimal: true)" : null;
                    if (keyboard != null) w.Add("  keyboardType: " + keyboard + ",");
                    if (!f.Nullable) w.Add("  validator: Validators." + (f.Email ? "email" : f.Kind == "int" ? "integer" : f.Kind == "double" ? "decimal" : "required") + ",");
                    else if (f.Kind != "string") { w.Add("  validator: (value) => (value ?? '').trim().isEmpty"); w.Add("      ? null"); w.Add("      : Validators." + (f.Kind == "int" ? "integer" : "decimal") + "(value),"); }
                    w.Add("  textInputAction: TextInputAction." + (f == typed.Last() ? "done" : "next") + ",");
                    if (f == typed.Last()) w.Add("  onFieldSubmitted: (_) => _submit(),");
                    w.Add("),");
                }
                w.Add("const SizedBox(height: 16),");
            }

            vars["fields"] = Lines(16, w);
            return known;
        }
    }
}
