using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using FlutterAuthGen;
using Toolkit;

namespace AuthServersApp
{
    /// <summary>One request in the list, with its details.</summary>
    public class RequestRow
    {
        static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        public readonly Exchange Item; public RequestRow(Exchange item) { Item = item; }
        public string Time => Item.Time.ToLocalTime().ToString("HH:mm:ss"); public string Method => Item.Method; public string Target => Item.Target; public string Status => Item.Status + ""; public string Duration => Item.Milliseconds + " ms"; public string Server => AuthKind.Find(Item.Server).Title;
        public bool Ok => Item.Status < 400; public bool Warn => Item.Status is >= 400 and < 500; public bool Bad => Item.Status >= 500;
        public string Title => Item.Method + " " + Item.Target; public string StatusText => Item.Status + " " + HttpServer.Reason(Item.Status);
        public string Request => Text(Item.RequestHeaders, Item.RequestBody); public string Response => Text(Item.ResponseHeaders, Item.ResponseBody);

        static string Text(List<KeyValuePair<string, string>> headers, string body)
        {
            if (body.StartsWith('{') || body.StartsWith('[')) try { using var d = JsonDocument.Parse(body); body = JsonSerializer.Serialize(d, Pretty); } catch (JsonException) { }
            return (string.Join("\n", headers.Select(h => h.Key + ": " + h.Value)) + "\n\n" + body).Trim();
        }
    }

    /// <summary>The page with the requests of all servers. The engine has already hidden tokens and passwords.</summary>
    public class RequestsModel : Notify
    {
        const int Kept = 500;
        readonly List<RequestRow> all = new(); string search = ""; bool onlyErrors; RequestRow selected; List<RequestRow> rows = new();
        /// <summary>Asks where to save. The text is the proposed name.</summary>
        public Func<string, Task<string>> PickSave = _ => Task.FromResult<string>(null);
        public Action<string> Tell = _ => { };

        public List<RequestRow> Rows { get => rows; private set { if (Set(ref rows, value)) Raise(nameof(IsEmpty)); } }
        public RequestRow Selected { get => selected; set { if (Set(ref selected, value)) Raise(nameof(HasSelected)); } } public bool HasSelected => selected != null;
        public string Search { get => search; set { if (Set(ref search, value ?? "")) Fill(); } }
        public bool OnlyErrors { get => onlyErrors; set { if (Set(ref onlyErrors, value)) Fill(); } }
        public bool IsEmpty => rows.Count == 0; public bool HasAny => all.Count > 0;

        public void Add(Exchange e) { all.Insert(0, new RequestRow(e)); if (all.Count > Kept) all.RemoveAt(all.Count - 1); Fill(); }
        void Fill()
        {
            var words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries); var before = selected;
            Rows = all.Where(r => (!onlyErrors || !r.Ok) && words.All(w => (r.Title + " " + r.StatusText + " " + r.Item.RequestBody + " " + r.Item.ResponseBody).Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
            Selected = before != null && rows.Contains(before) ? before : null; Raise(nameof(HasAny));
        }
        public void Clear() { all.Clear(); Fill(); }

        /// <summary>Saves what the list shows, the oldest first.</summary>
        public async Task Save()
        {
            var file = await PickSave("requests.jsonl"); if (file == null) return;
            try { File.WriteAllText(file, string.Concat(rows.AsEnumerable().Reverse().Select(r => r.Item.ToJson() + "\n")), new UTF8Encoding(false)); Tell(Lang.T("حُفظت الطلبات في ") + file); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Tell(Lang.T("لم تُحفظ الطلبات: ") + e.Message); }
        }
    }
}
