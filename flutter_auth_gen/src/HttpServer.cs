using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace FlutterAuthGen
{
    public class HttpRequest
    {
        public string Method, Path, Query = "";
        public Dictionary<string, string> Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public byte[] Body = new byte[0];

        public string Header(string name) { string v; return Headers.TryGetValue(name, out v) ? v : ""; }
    }

    public class HttpResponse
    {
        public int Status = 200;
        public string Json = "", ContentType = "application/json; charset=utf-8";
        /// <summary>Close the connection without an answer.</summary>
        public bool Drop;
        /// <summary>Keeps the connection. It gets the raw connection on a thread of its own, and an action that writes the headers.</summary>
        public Action<Stream, Action> Live;
        public List<KeyValuePair<string, string>> Headers = new List<KeyValuePair<string, string>>();
    }

    /// <summary>
    /// A small HTTP/1.1 server on plain sockets. HttpListener is not used because it needs administrator
    /// rights for any host but localhost, and the Android emulator calls the computer 10.0.2.2.
    /// </summary>
    public class HttpServer
    {
        const int MaxHeader = 64 * 1024, MaxBody = 5 * 1024 * 1024;

        class BadRequest : Exception
        {
            public readonly int Status;
            public BadRequest(int status, string message) : base(message) { Status = status; }
        }

        readonly Func<HttpRequest, HttpResponse> handler;
        readonly Action<string> log;
        readonly List<TcpListener> listeners = new List<TcpListener>();
        volatile bool running;

        public HttpServer(Func<HttpRequest, HttpResponse> handler, Action<string> log) { this.handler = handler; this.log = log; }

        public void Start(int port, bool lan)
        {
            // Requests that wait on purpose must not hold up the others.
            int workers, ports; ThreadPool.GetMinThreads(out workers, out ports);
            if (workers < 64) ThreadPool.SetMinThreads(64, ports);
            try { Listen(lan ? IPAddress.Any : IPAddress.Loopback, port); }
            catch (SocketException e)
            {
                Stop();
                throw new InputException(Lang.T("تعذّر استخدام المنفذ ") + port + Lang.T(". قد يكون مشغولًا، جرّب رقمًا آخر. ") + e.Message);
            }
            // "localhost" may mean ::1. IPv6 can be turned off on the computer, and then IPv4 is enough.
            try { Listen(lan ? IPAddress.IPv6Any : IPAddress.IPv6Loopback, port); }
            catch (SocketException) { }
        }

        void Listen(IPAddress address, int port)
        {
            var l = new TcpListener(address, port);
            l.ExclusiveAddressUse = true;
            l.Start();
            running = true;
            listeners.Add(l);
            var t = new Thread(() => Accept(l)) { IsBackground = true };
            t.Start();
        }

        public void Stop()
        {
            running = false;
            foreach (var l in listeners) l.Stop();
            listeners.Clear();
        }

        void Accept(TcpListener l)
        {
            while (running)
            {
                TcpClient client;
                try { client = l.AcceptTcpClient(); }
                catch (SocketException) { if (running) continue; return; }
                catch (ObjectDisposedException) { return; }
                catch (InvalidOperationException) { return; } // stopped
                ThreadPool.QueueUserWorkItem(_ => Serve(client));
            }
        }

        void Serve(TcpClient client)
        {
            var keep = false;
            try
            {
                try
                {
                    client.ReceiveTimeout = client.SendTimeout = 15000;
                    var stream = client.GetStream();
                    HttpRequest request = null;
                    HttpResponse response;
                    try
                    {
                        request = Read(stream);
                        if (request == null) return; // opened and closed without a request
                        response = handler(request);
                    }
                    catch (BadRequest e) { response = new HttpResponse { Status = e.Status, Json = "{\"message\":\"" + e.Message + "\"}" }; }
                    catch (IOException) { throw; }
                    catch (Exception e)
                    {
                        log(Lang.T("خطأ داخلي: ") + e);
                        response = new HttpResponse { Status = 500, Json = "{\"message\":\"Internal server error\"}" };
                    }
                    if (response.Drop) return;
                    if (response.Live == null) { Write(stream, request, response); return; }
                    keep = true; client.ReceiveTimeout = 0;
                    new Thread(() => { using (client) response.Live(stream, () => Write(stream, request, response)); }) { IsBackground = true }.Start();
                }
                catch (IOException) { } // the client closed the connection or timed out
                catch (SocketException) { }
                catch (ObjectDisposedException) { }
            }
            finally { if (!keep) client.Close(); }
        }

        static HttpRequest Read(Stream s)
        {
            var total = 0;
            var first = ReadLine(s, ref total);
            if (first == null) return null;
            var parts = first.Split(' ');
            if (parts.Length != 3 || !parts[2].StartsWith("HTTP/1.")) throw new BadRequest(400, "Bad request line");
            var r = new HttpRequest { Method = parts[0].ToUpperInvariant() };
            var target = parts[1];
            Uri absolute;
            if (target.StartsWith("http", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(target, UriKind.Absolute, out absolute)) target = absolute.PathAndQuery;
            r.Path = Uri.UnescapeDataString(target.Split('?', '#')[0]);
            var mark = target.IndexOf('?');
            if (mark >= 0) r.Query = target.Substring(mark + 1).Split('#')[0];
            for (string line; !string.IsNullOrEmpty(line = ReadLine(s, ref total));)
            {
                var colon = line.IndexOf(':');
                if (colon <= 0) throw new BadRequest(400, "Bad header");
                r.Headers[line.Substring(0, colon).Trim()] = line.Substring(colon + 1).Trim();
            }
            if (r.Header("Expect").Equals("100-continue", StringComparison.OrdinalIgnoreCase))
            {
                var go = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
                s.Write(go, 0, go.Length);
            }
            if (r.Header("Transfer-Encoding").IndexOf("chunked", StringComparison.OrdinalIgnoreCase) >= 0) r.Body = ReadChunks(s);
            else if (r.Header("Content-Length").Length > 0)
            {
                int length;
                if (!int.TryParse(r.Header("Content-Length"), out length) || length < 0) throw new BadRequest(400, "Bad Content-Length");
                if (length > MaxBody) throw new BadRequest(413, "Body too large");
                r.Body = ReadBytes(s, length);
            }
            return r;
        }

        static string ReadLine(Stream s, ref int total)
        {
            var b = new List<byte>();
            while (true)
            {
                var c = s.ReadByte();
                if (c < 0) { if (b.Count == 0) return null; throw new BadRequest(400, "Unexpected end"); }
                if (++total > MaxHeader) throw new BadRequest(431, "Headers too large");
                if (c == '\n') break;
                b.Add((byte)c);
            }
            if (b.Count > 0 && b[b.Count - 1] == '\r') b.RemoveAt(b.Count - 1);
            return Encoding.UTF8.GetString(b.ToArray());
        }

        static byte[] ReadBytes(Stream s, int count)
        {
            var data = new byte[count];
            for (var at = 0; at < count;)
            {
                var n = s.Read(data, at, count - at);
                if (n == 0) throw new BadRequest(400, "Unexpected end");
                at += n;
            }
            return data;
        }

        static byte[] ReadChunks(Stream s)
        {
            var body = new MemoryStream();
            var total = 0;
            while (true)
            {
                int size;
                var line = (ReadLine(s, ref total) ?? "").Split(';')[0].Trim();
                if (!int.TryParse(line, System.Globalization.NumberStyles.AllowHexSpecifier, null, out size) || size < 0) throw new BadRequest(400, "Bad chunk");
                if (body.Length + size > MaxBody) throw new BadRequest(413, "Body too large");
                if (size == 0) { while (!string.IsNullOrEmpty(ReadLine(s, ref total))) { } return body.ToArray(); }
                body.Write(ReadBytes(s, size), 0, size);
                ReadLine(s, ref total);
            }
        }

        public static string Reason(int status)
        {
            switch (status)
            {
                case 101: return "Switching Protocols";
                case 200: return "OK";
                case 201: return "Created";
                case 202: return "Accepted";
                case 204: return "No Content";
                case 302: return "Found";
                case 400: return "Bad Request";
                case 401: return "Unauthorized";
                case 403: return "Forbidden";
                case 404: return "Not Found";
                case 405: return "Method Not Allowed";
                case 409: return "Conflict";
                case 415: return "Unsupported Media Type";
                case 422: return "Unprocessable Entity";
                case 429: return "Too Many Requests";
                case 500: return "Internal Server Error";
                case 502: return "Bad Gateway";
                case 503: return "Service Unavailable";
                default: return "Status";
            }
        }

        static void Write(Stream s, HttpRequest request, HttpResponse response)
        {
            var body = Encoding.UTF8.GetBytes(response.Json);
            var h = new StringBuilder("HTTP/1.1 " + response.Status + " " + Reason(response.Status) + "\r\n");
            if (response.Status != 204 && response.Status != 101) h.Append("Content-Type: " + response.ContentType + "\r\n" + (response.Live == null ? "Content-Length: " + body.Length + "\r\n" : ""));
            foreach (var x in response.Headers) h.Append(x.Key + ": " + x.Value + "\r\n");
            h.Append("Cache-Control: no-store\r\n" + (response.Status == 101 ? "" : "Connection: close\r\n") + "\r\n");
            var head = Encoding.UTF8.GetBytes(h.ToString());
            s.Write(head, 0, head.Length);
            if (response.Status != 204 && (request == null || request.Method != "HEAD")) s.Write(body, 0, body.Length);
            s.Flush();
        }
    }
}
