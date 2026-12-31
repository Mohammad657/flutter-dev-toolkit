using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.ServerSentEvents;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FlutterAuthGen;

/// <summary>WebSocket and Server-Sent Events, with the clients that are part of .NET, and with broken frames from a plain socket.</summary>
static class LiveTests
{
    static int passed, failed;
    static void Check(string name, bool ok, object info = null) { if (ok) passed++; else failed++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (ok ? "" : "   " + info)); }
    static int FreePort() { var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var p = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); return p; }
    static CancellationToken Soon => new CancellationTokenSource(10000).Token;
    static readonly HttpClient http = new(); static string root, socket, token;

    static async Task<ClientWebSocket> Connect(string path, bool header = true) { var c = new ClientWebSocket(); if (header) c.Options.SetRequestHeader("Authorization", "Bearer " + token); await c.ConnectAsync(new Uri(socket + path), Soon); return c; }
    static Task Say(ClientWebSocket c, string text) => c.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, Soon);
    static async Task<string> Hear(ClientWebSocket c) { var all = new MemoryStream(); var b = new byte[4000]; while (true) { var r = await c.ReceiveAsync(b, Soon); if (r.MessageType == WebSocketMessageType.Close) return "closed " + (int?)r.CloseStatus; all.Write(b, 0, r.Count); if (r.EndOfMessage) return Encoding.UTF8.GetString(all.ToArray()); } }
    static async Task<(IAsyncEnumerator<SseItem<string>> Items, HttpResponseMessage Answer)> Events(string path, string last = null) { var m = new HttpRequestMessage(HttpMethod.Get, root + path); m.Headers.Add("Authorization", "Bearer " + token); if (last != null) m.Headers.Add("Last-Event-ID", last); var r = await http.SendAsync(m, HttpCompletionOption.ResponseHeadersRead, Soon); return (SseParser.Create(await r.Content.ReadAsStreamAsync()).EnumerateAsync(Soon).GetAsyncEnumerator(), r); }
    static async Task<SseItem<string>> Next(IAsyncEnumerator<SseItem<string>> e) => await e.MoveNextAsync() ? e.Current : new SseItem<string>("ended", "ended");
    static async Task<string> Post(string path, string body) { using var m = new HttpRequestMessage(HttpMethod.Post, root + path) { Content = new StringContent(body, null, "application/json") }; m.Headers.Add("Authorization", "Bearer " + token); using var r = await http.SendAsync(m); return (int)r.StatusCode + " " + await r.Content.ReadAsStringAsync(); }
    static async Task<string> Raw(byte[] frame) { using var c = new TcpClient("localhost", new Uri(root).Port); var s = c.GetStream(); s.ReadTimeout = 5000; s.Write(Encoding.ASCII.GetBytes("GET /open HTTP/1.1\r\nHost: x\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Version: 13\r\nSec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n\r\n")); var head = new StringBuilder(); while (!head.ToString().EndsWith("\r\n\r\n")) head.Append((char)s.ReadByte()); s.Write(frame); var b = new byte[4]; await s.ReadExactlyAsync(b, Soon); return head.ToString().Contains("s3pPLMBiTxaQ9kYGzzhZRbK+xOo=") ? (b[0] & 15) + " " + (b[2] << 8 | b[3]) : "wrong accept"; }

    static async Task<int> Main()
    {
        Lang.Use("en"); object L(params (string, object)[] p) => p.ToDictionary(x => x.Item1, x => x.Item2); var config = ServersFile.ReadConfig(AuthKind.Find("jwt_refresh"), new Dictionary<string, object> { ["Port"] = FreePort(), ["Collections"] = new object[] { L(("Path", "products")) }, ["Live"] = new object[] {
            L(("Path", "events"), ("Changes", "products"), ("Messages", new object[] { L(("Event", "hello"), ("Data", L(("n", 1)))), L(("After", 0.5), ("Data", "two\nlines")) })), L(("Path", "chat"), ("Chat", true)), L(("Path", "open"), ("Protected", false), ("Repeat", true), ("Messages", new object[] { L(("After", 0.2), ("Data", 5)) })) } });
        var server = new AuthServer(config, _ => { }); server.Start(); root = "http://localhost:" + config.Port; socket = "ws://localhost:" + config.Port;
        token = System.Text.RegularExpressions.Regex.Match(await Post("/auth/login", "{\"email\":\"user@example.com\",\"password\":\"secret123\"}"), "\"access_token\":\"([^\"]+)").Groups[1].Value;

        var (items, answer) = await Events("/events"); var one = await Next(items); var clock = Stopwatch.StartNew(); var two = await Next(items);
        Check("SSE: the messages of the settings", answer.Content.Headers.ContentType.MediaType == "text/event-stream" && one.EventType == "hello" && one.Data == "{\"n\":1}" && two.EventType == "message" && two.Data == "\"two\\nlines\"" && clock.ElapsedMilliseconds > 350, one + " " + two);
        var ws = await Connect("/events"); Check("WebSocket: the same messages", await Hear(ws) == "{\"event\":\"hello\",\"data\":{\"n\":1}}" && await Hear(ws) == "\"two\\nlines\"");
        var made = await Post("/products", "{\"title\":\"Pen\"}"); var change = await Next(items); Check("a change of data reaches both", change.EventType == "products.created" && change.Data.Contains("Pen") && (await Hear(ws)).Contains("products.created"), made + change);
        Check("a message from outside", (await Post("/_test/push", "{\"path\":\"events\",\"event\":\"order\",\"data\":{\"id\":7}}")) == "200 {\"clients\":2}" && (await Next(items)) is { EventType: "order", Data: "{\"id\":7}" } && (await Hear(ws)).Contains("order")); Check("a push to a wrong path", (await Post("/_test/push", "{\"path\":\"x\"}")).StartsWith("422"));
        var (missed, _) = await Events("/events", "1"); var first = await Next(missed); Check("what was missed comes after a new connection", first is { EventType: "order", EventId: "2" }, first.EventType + first.EventId);

        var a = await Connect("/chat"); var b = await Connect("/chat"); await Say(a, "مرحبا"); Check("chat reaches everybody", await Hear(a) == "مرحبا" && await Hear(b) == "مرحبا");
        var big = new string('x', 200000); await Say(b, big); Check("a long message", await Hear(a) == big && await Hear(b) == big);
        await a.SendAsync(Encoding.UTF8.GetBytes("in "), WebSocketMessageType.Text, false, Soon); await a.SendAsync(Encoding.UTF8.GetBytes("parts"), WebSocketMessageType.Text, true, Soon); Check("a message in parts", await Hear(b) == "in parts"); await Hear(a);
        await a.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", Soon); Check("closing", a.State == WebSocketState.Closed && a.CloseStatus == WebSocketCloseStatus.NormalClosure, a.State);

        async Task<bool> Refused(Func<Task> f) { try { await f(); return false; } catch (WebSocketException) { return true; } }
        Check("a protected path needs the token", await Refused(() => Connect("/chat", false))); using (var r = await http.GetAsync(root + "/events")) Check("SSE too", (int)r.StatusCode == 401);
        Check("the token can be in the address, as browsers need it", (await Connect("/chat?access_token=" + token, false)).State == WebSocketState.Open); var open = await Connect("/open", false); Check("repeated messages without sign-in", await Hear(open) == "5" && await Hear(open) == "5" && await Hear(open) == "5");
        Check("a frame without a mask is refused", await Raw(new byte[] { 0x81, 1, 65 }) == "8 1002"); Check("a frame that is too big is refused", await Raw(new byte[] { 0x81, 0xFF, 0, 0, 0, 0, 0x7F, 0, 0, 0 }) == "8 1009");
        var many = await Task.WhenAll(Enumerable.Range(0, 60).Select(_ => Connect("/chat"))); clock.Restart(); await Say(many[0], "all"); var heard = await Task.WhenAll(many.Select(Hear)); using (var r = await http.GetAsync(root + "/swagger")) Check("60 clients at once, and normal requests go on", heard.All(x => x == "all") && r.IsSuccessStatusCode && clock.ElapsedMilliseconds < 5000, clock.ElapsedMilliseconds);
        Check("breaking every connection", (await Post("/_test/close", "{}")).StartsWith("204") && await Refused(() => Hear(many[5])) && server.LiveClients == 0); Check("and connecting again", (await Connect("/chat")).State == WebSocketState.Open);
        var last = await Connect("/chat"); server.Stop(); Check("stop says goodbye", await Hear(last) == "closed 1001");
        Console.WriteLine("\n" + passed + " passed, " + failed + " failed"); return failed;
    }
}
