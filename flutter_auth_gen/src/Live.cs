using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace FlutterAuthGen
{
    /// <summary>A path that stays open and sends messages, as Server-Sent Events and as a WebSocket.</summary>
    public class LiveRoute
    {
        public string Path = "";
        public bool Protected = true;
        /// <summary>What every new client gets, as a JSON list: [{ "After": 1, "Event": "message", "Data": { ... } }]. After is in seconds.</summary>
        public string Messages = "";
        /// <summary>Starts the messages again after the last one.</summary>
        public bool Repeat;
        /// <summary>What one WebSocket client writes goes to every client of this path.</summary>
        public bool Chat;
        /// <summary>Names of data, such as products, notes. Each change is sent as products.created, products.updated or products.deleted.</summary>
        public string Changes = "";

        public string Route { get { return "/" + (Path ?? "").Trim().Trim('/'); } }
        public LiveRoute Copy() { return (LiveRoute)MemberwiseClone(); }
        internal bool Follows(string collection) { return (Changes ?? "").Split(',').Select(x => x.Trim().Trim('/')).Any(x => x == collection || x == "*"); }

        internal class Message { public double After; public string Event = "", Data = "null"; }
        internal List<Message> Read()
        {
            var result = new List<Message>(); if (string.IsNullOrWhiteSpace(Messages)) return result;
            var list = Analyzer.Parse(Messages, Route) as object[];
            if (list == null || list.Any(x => !(x is Dictionary<string, object>))) throw new InputException(Route + Lang.T(": الرسائل يجب أن تكون قائمة كائنات JSON."));
            foreach (Dictionary<string, object> m in list)
            {
                object v; var x = new Message();
                foreach (var k in m.Keys) if (k != "After" && k != "Event" && k != "Data") throw new InputException("Unknown key in Messages: " + k);
                if (m.TryGetValue("After", out v)) { if (v is string || !(v is IConvertible)) throw new InputException(Route + ": After"); x.After = Convert.ToDouble(v); }
                if (!(x.After >= 0 && x.After <= 3600)) throw new InputException(Route + ": After 0 - 3600");
                if (m.TryGetValue("Event", out v)) x.Event = v as string ?? "";
                if (m.TryGetValue("Data", out v)) x.Data = AuthServer.Serialize(v);
                result.Add(x);
            }
            return result;
        }

        public void Validate()
        {
            if (!Regex.IsMatch(Route, @"\A(/[\w.-]+)+\z")) throw new InputException(Lang.T("مسار البث غير صحيح: ") + Path);
            var m = Read();
            if (Repeat && m.Count > 0 && m.Sum(x => x.After) < 0.1) throw new InputException(Route + Lang.T(": الرسائل المتكررة تحتاج انتظارًا بينها (After)."));
        }
    }

    /// <summary>One open client. Text goes out from several threads, so each write is whole.</summary>
    class LiveClient
    {
        const int MaxMessage = 1024 * 1024;
        readonly Stream stream; readonly object one = new object(); volatile bool closed;
        public readonly bool Socket; public readonly string Route;
        public LiveClient(Stream stream, bool socket, string route) { this.stream = stream; Socket = socket; Route = route; }
        public bool Closed { get { return closed; } }

        void Write(byte[] head, byte[] body)
        {
            if (closed) return;
            try { lock (one) { stream.Write(head, 0, head.Length); stream.Write(body, 0, body.Length); stream.Flush(); } }
            catch (IOException) { End(); }
            catch (ObjectDisposedException) { closed = true; }
        }

        public void Begin(Action first)
        {
            try { lock (one) first(); }
            catch (IOException) { End(); }
            catch (ObjectDisposedException) { closed = true; }
        }

        public void End() { closed = true; try { stream.Dispose(); } catch (IOException) { } }

        void Frame(int kind, byte[] body)
        {
            var n = body.Length; byte[] head;
            if (n < 126) head = new[] { (byte)(0x80 | kind), (byte)n };
            else if (n < 65536) head = new[] { (byte)(0x80 | kind), (byte)126, (byte)(n >> 8), (byte)n };
            else head = new[] { (byte)(0x80 | kind), (byte)127, (byte)0, (byte)0, (byte)0, (byte)0, (byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n };
            Write(head, body);
        }

        public void Text(string text) { if (Socket) Frame(1, Encoding.UTF8.GetBytes(text)); }

        public void Send(long id, string name, string json)
        {
            if (Socket) { Text(name.Length == 0 ? json : "{\"event\":" + AuthServer.Serialize(name) + ",\"data\":" + json + "}"); return; }
            // JSON from the serializer has no line ends, so one data line is enough.
            Write(new byte[0], Encoding.UTF8.GetBytes((id > 0 ? "id: " + id + "\n" : "") + (name.Length > 0 ? "event: " + Regex.Replace(name, "[\r\n]", " ") + "\n" : "") + "data: " + json + "\n\n"));
        }

        /// <summary>Shows that the server is still there, and finds clients that went away without a word.</summary>
        public void Beat() { if (Socket) Frame(9, new byte[0]); else Write(new byte[0], Encoding.ASCII.GetBytes(": still here\n\n")); }

        public void Close(int code) { if (closed) return; if (Socket) Frame(8, new[] { (byte)(code >> 8), (byte)code }); End(); }

        /// <summary>Says why, then waits a moment for the client to leave. Closing at once with unread data would throw the answer away.</summary>
        void Refuse(int code)
        {
            Frame(8, new[] { (byte)(code >> 8), (byte)code }); closed = true;
            var until = DateTime.UtcNow.AddSeconds(2); var b = new byte[65536]; stream.ReadTimeout = 1000;
            while (DateTime.UtcNow < until && stream.Read(b, 0, b.Length) > 0) { }
        }

        bool Fill(byte[] b) { for (var at = 0; at < b.Length;) { var n = stream.Read(b, at, b.Length - at); if (n == 0) return false; at += n; } return true; }

        /// <summary>Reads until the client leaves. text gets each whole message.</summary>
        public void Listen(Action<string> text)
        {
            try
            {
                if (!Socket) { var b = new byte[256]; while (!closed && stream.Read(b, 0, b.Length) > 0) { } return; }
                var message = new MemoryStream(); var first = 0;
                while (!closed)
                {
                    var h = new byte[2]; if (!Fill(h)) return;
                    var kind = h[0] & 15; var last = (h[0] & 128) != 0; long n = h[1] & 127;
                    // The standard: clients always hide their frames with a mask, and control frames are small and whole.
                    if ((h[1] & 128) == 0 || (h[0] & 112) != 0 || kind >= 8 && (!last || n > 125)) { Refuse(1002); return; }
                    if (n == 126) { var b = new byte[2]; if (!Fill(b)) return; n = b[0] << 8 | b[1]; }
                    else if (n == 127) { var b = new byte[8]; if (!Fill(b)) return; n = 0; foreach (var x in b) n = n << 8 | x; }
                    if (n < 0 || n + message.Length > MaxMessage) { Refuse(1009); return; }
                    var mask = new byte[4]; if (!Fill(mask)) return;
                    var body = new byte[n]; if (!Fill(body)) return;
                    for (var i = 0; i < body.Length; i++) body[i] ^= mask[i % 4];
                    if (kind == 8) { Close(body.Length >= 2 ? body[0] << 8 | body[1] : 1000); return; }
                    if (kind == 9) { Frame(10, body); continue; }
                    if (kind == 10) continue;
                    if (kind == 0 == (first == 0) || kind > 2) { Refuse(1002); return; }
                    if (kind != 0) first = kind;
                    message.Write(body, 0, body.Length);
                    if (!last) continue;
                    if (first == 1) text(Encoding.UTF8.GetString(message.ToArray())); else { Refuse(1003); return; }
                    message.SetLength(0); first = 0;
                }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            finally { End(); }
        }

        /// <summary>The answer that turns a request into a WebSocket.</summary>
        public static string Accept(string key) { using (var h = SHA1.Create()) return Convert.ToBase64String(h.ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11"))); }
    }

    public partial class AuthServer
    {
        class Sent { public long Id; public string Route, Event, Data; }
        List<LiveRoute> live = new List<LiveRoute>();
        readonly List<LiveClient> clients = new List<LiveClient>(); readonly List<Sent> history = new List<Sent>(); long lastSent; Timer beat;
        public const string PushPath = "/_test/push", ClosePath = "/_test/close";

        public int LiveClients { get { lock (clients) return clients.Count(c => !c.Closed); } }
        public int LiveOn(string route) { return Open(route).Count; }

        /// <summary>Replaces the live paths. Clients of a path that is gone are closed.</summary>
        public void SetLive(IEnumerable<LiveRoute> list)
        {
            var copy = list.Select(x => x.Copy()).ToList();
            foreach (var l in copy) { l.Validate(); if (Routes().Contains(l.Route)) throw new InputException(Lang.T("المسار \u200E") + l.Route + Lang.T("\u200E يستخدمه الـ Auth في سيرفر ") + Kind.Title + "."); }
            var twice = copy.GroupBy(l => l.Route).FirstOrDefault(g => g.Count() > 1);
            if (twice != null) throw new InputException(Lang.T("مسار البث مكرر: ") + twice.Key);
            lock (gate) live = copy;
            foreach (var c in Open(null).Where(c => !copy.Any(l => l.Route == c.Route))) c.Close(1001);
        }

        List<LiveClient> Open(string route) { lock (clients) { clients.RemoveAll(c => c.Closed); return clients.Where(c => route == null || c.Route == route).ToList(); } }

        /// <summary>Sends a message to every client of a path. data is JSON.</summary>
        public int Push(string route, string name, string data)
        {
            Sent s;
            lock (clients) { s = new Sent { Id = ++lastSent, Route = route, Event = name ?? "", Data = data }; history.Add(s); if (history.Count > 200) history.RemoveAt(0); }
            var to = Open(route); foreach (var c in to) c.Send(s.Id, s.Event, s.Data);
            return to.Count;
        }

        /// <summary>Breaks every open connection, to see whether the app connects again.</summary>
        public void CloseLive() { foreach (var c in Open(null)) c.End(); }

        // Slow clients must not hold up the data, but the changes stay in their order.
        readonly Queue<Action> later = new Queue<Action>(); bool sending;
        void Later(Action a)
        {
            lock (later) { later.Enqueue(a); if (sending) return; sending = true; }
            ThreadPool.QueueUserWorkItem(_ => { while (true) { Action next; lock (later) { if (later.Count == 0) { sending = false; return; } next = later.Dequeue(); } next(); } });
        }

        void Changed(Collection c, string what, object item) { foreach (var l in live.Where(l => l.Follows(c.Name))) { var route = l.Route; var data = Serialize(item); Later(() => Push(route, c.Name + "." + what, data)); } }

        bool AnswerLive(HttpRequest r, HttpResponse response)
        {
            if (live.Count == 0) return false;
            var path = Route(r.Path);
            if (r.Method == "POST" && path == ClosePath) { CloseLive(); response.Status = 204; return true; }
            if (r.Method == "POST" && path == PushPath)
            {
                var b = Body(r); object data; b.TryGetValue("data", out data); var to = Route(Text(b, "path"));
                if (!live.Any(l => l.Route == to)) throw new ApiError(422, "path must be one of: " + string.Join(", ", live.Select(l => l.Route)));
                response.Json = Serialize(Map("clients", Push(to, Text(b, "event"), Serialize(data)))); return true;
            }
            var route = live.FirstOrDefault(l => l.Route == path);
            if (route == null) return false;
            if (r.Method != "GET") throw new ApiError(405, "Use GET");
            if (route.Protected)
            {
                // Browsers cannot send a header with these connections, so the token may be in the address.
                object given; if (r.Header("Authorization").Length == 0 && Form(r.Query).TryGetValue("access_token", out given)) r.Headers["Authorization"] = "Bearer " + given;
                string token; Need(Authenticate(r, out token), route.Route.Substring(1) + ":read");
            }
            var socket = r.Header("Upgrade").Equals("websocket", StringComparison.OrdinalIgnoreCase); long after; long.TryParse(r.Header("Last-Event-ID"), out after);
            if (socket)
            {
                if (r.Header("Sec-WebSocket-Version") != "13" || r.Header("Sec-WebSocket-Key").Length == 0) { Add(response, "Sec-WebSocket-Version", "13"); throw new ApiError(426, "WebSocket version 13 is needed"); }
                response.Status = 101; Add(response, "Upgrade", "websocket"); Add(response, "Connection", "Upgrade"); Add(response, "Sec-WebSocket-Accept", LiveClient.Accept(r.Header("Sec-WebSocket-Key")));
                var asked = r.Header("Sec-WebSocket-Protocol").Split(',')[0].Trim(); if (asked.Length > 0) Add(response, "Sec-WebSocket-Protocol", asked);
            }
            else { response.ContentType = "text/event-stream; charset=utf-8"; Add(response, "X-Accel-Buffering", "no"); }
            response.Live = (stream, head) => Serve(route, new LiveClient(stream, socket, route.Route), after, head);
            return true;
        }

        void Serve(LiveRoute route, LiveClient c, long after, Action head)
        {
            // A client that has its answer gets every message from then on: it is on the list first, and the messages wait for the headers.
            c.Begin(() =>
            {
                List<Sent> missed;
                lock (clients)
                {
                    clients.Add(c); missed = after > 0 ? history.Where(s => s.Route == route.Route && s.Id > after).ToList() : new List<Sent>();
                    if (beat == null) beat = new Timer(_ => { foreach (var x in Open(null)) x.Beat(); }, null, 15000, 15000);
                }
                head(); foreach (var s in missed) c.Send(s.Id, s.Event, s.Data);
            });
            log(Lang.T("اتصال مفتوح: ") + route.Route + (c.Socket ? "  WebSocket" : "  SSE"));
            var messages = route.Read();
            if (messages.Count > 0) new Thread(() =>
            {
                do foreach (var m in messages)
                    {
                        for (var left = m.After; left > 0 && !c.Closed; left -= 0.2) Thread.Sleep((int)(Math.Min(left, 0.2) * 1000));
                        if (c.Closed) return;
                        c.Send(0, m.Event, m.Data);
                    }
                while (route.Repeat);
            }) { IsBackground = true }.Start();
            c.Listen(text => { if (route.Chat) foreach (var x in Open(route.Route)) x.Text(text); });
            log(Lang.T("أُغلق الاتصال: ") + route.Route);
        }

        void StopLive() { if (beat != null) beat.Dispose(); foreach (var c in Open(null)) c.Close(1001); }
    }
}
