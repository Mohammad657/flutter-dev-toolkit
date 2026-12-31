using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Duende.IdentityModel.Client;
using Duende.IdentityModel.OidcClient;
using FlutterAuthGen;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

/// <summary>Signs in to the OAuth2 test server with two known OpenID Connect libraries, and tries what must be refused.</summary>
static class OidcTests
{
    static int passed, failed;
    static void Check(string name, bool ok, object info = null) { if (ok) passed++; else failed++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + (ok ? "" : "   " + info)); }
    static int FreePort() { var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var p = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); return p; }
    static readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });

    /// <summary>What a person does in the browser: opens the page, writes the password and is sent back to the app.</summary>
    static async Task<(HttpStatusCode Status, string Back, string Page)> SignIn(string start, string password = "secret123")
    {
        var page = await http.GetStringAsync(start); var form = Regex.Matches(page, "name=(\\w+) value=\"([^\"]*)\"").ToDictionary(m => m.Groups[1].Value, m => WebUtility.HtmlDecode(m.Groups[2].Value)); form["username"] = "user@example.com"; form["password"] = password;
        using var r = await http.PostAsync(new Uri(new Uri(start), "/authorize"), new FormUrlEncodedContent(form)); return (r.StatusCode, r.Headers.Location?.OriginalString ?? "", await r.Content.ReadAsStringAsync());
    }

    static async Task<int> Main()
    {
        Lang.Use("en"); var requests = new List<string>(); var config = ServersFile.ReadConfig(AuthKind.Find("oauth2"), new Dictionary<string, object> { ["Port"] = FreePort(), ["Users"] = new object[] { new Dictionary<string, object> { ["Login"] = "sara@example.com", ["Password"] = "other-pass", ["Values"] = new Dictionary<string, object> { ["name"] = "Sara" } } } });
        var server = new AuthServer(config, _ => { }); server.Seen = e => { lock (requests) requests.Add(e.ToJson()); }; server.Start(); var root = "http://localhost:" + config.Port; const string app = "com.example.shop:/signed-in";

        var client = new OidcClient(new OidcClientOptions { Authority = root, ClientId = "shop", RedirectUri = app, Scope = "openid profile email offline_access", Policy = new Policy { Discovery = new DiscoveryPolicy { RequireHttps = false } }, DisablePushedAuthorization = true });
        var state = await client.PrepareLoginAsync(); var back = await SignIn(state.StartUrl); Check("the page sends the person back to the app", back.Status == HttpStatusCode.Redirect && back.Back.StartsWith(app + "?code="), back);
        var result = await client.ProcessResponseAsync(back.Back, state); Check("OidcClient signs in", !result.IsError && result.User?.FindFirst("email")?.Value == "user@example.com" && result.RefreshToken?.Length > 20, result.Error + " " + result.ErrorDescription);

        var manager = new ConfigurationManager<OpenIdConnectConfiguration>(root + "/.well-known/openid-configuration", new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever { RequireHttps = false }); var found = await manager.GetConfigurationAsync();
        var rules = new TokenValidationParameters { ValidIssuer = found.Issuer, ValidAudience = "shop", IssuerSigningKeys = found.SigningKeys, ClockSkew = TimeSpan.Zero }; var token = await new JsonWebTokenHandler().ValidateTokenAsync(result.IdentityToken, rules);
        Check("Microsoft's library accepts the signature, issuer, audience and time", token.IsValid, token.Exception); rules.ValidAudience = "another"; Check("and not for another app", !(await new JsonWebTokenHandler().ValidateTokenAsync(result.IdentityToken, rules)).IsValid);
        var user = await client.GetUserInfoAsync(result.AccessToken); Check("user info", !user.IsError && user.Claims.Any(c => c.Type == "sub" && c.Value == token.Claims["sub"].ToString()), user.Error);
        var renewed = await client.RefreshTokenAsync(result.RefreshToken); Check("refresh", !renewed.IsError && renewed.AccessToken != result.AccessToken, renewed.Error);

        // A test without a browser, and another account
        state = await client.PrepareLoginAsync(new Parameters { { "prompt", "none" }, { "login_hint", "sara@example.com" } }); using (var r = await http.GetAsync(state.StartUrl)) result = await client.ProcessResponseAsync(r.Headers.Location.OriginalString, state); Check("without a page, as another account", result.User?.FindFirst("name")?.Value == "Sara", result.Error);

        // What must be refused
        async Task<string> Exchange(string code, string verifier, string redirect = app, string id = "shop") { using var r = await http.PostAsync(root + "/oauth/token", new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "authorization_code", ["code"] = code, ["redirect_uri"] = redirect, ["client_id"] = id, ["code_verifier"] = verifier })); return (int)r.StatusCode + " " + await r.Content.ReadAsStringAsync(); }
        async Task<(string Code, string Verifier)> Fresh() { var s = await client.PrepareLoginAsync(); return (Regex.Match((await SignIn(s.StartUrl)).Back, "code=([^&]+)").Groups[1].Value, s.CodeVerifier); }
        var (code, verifier) = await Fresh(); var wrong = await Exchange(code, new string('a', 43)); Check("a wrong verifier", wrong.StartsWith("400") && wrong.Contains("invalid_grant")); Check("and then the code is dead", (await Exchange(code, verifier)).StartsWith("400"));
        (code, verifier) = await Fresh(); var good = await Exchange(code, verifier); var access = Regex.Match(good, "\"access_token\":\"([^\"]+)").Groups[1].Value; var again = await Exchange(code, verifier); using (var m = new HttpRequestMessage(HttpMethod.Get, root + "/userinfo")) { m.Headers.Add("Authorization", "Bearer " + access); using var r = await http.SendAsync(m); Check("a code used twice ends its tokens", good.StartsWith("200") && again.StartsWith("400") && (int)r.StatusCode == 401, good + again); }
        (code, verifier) = await Fresh(); Check("another address", (await Exchange(code, verifier, "com.example.other:/x")).StartsWith("400")); (code, verifier) = await Fresh(); Check("another app", (await Exchange(code, verifier, app, "other")).StartsWith("400"));
        var link = state.StartUrl.Replace("prompt=none&", ""); async Task<(int, string, string)> Get(string u) { using var r = await http.GetAsync(u); return ((int)r.StatusCode, r.Headers.Location?.OriginalString ?? "", await r.Content.ReadAsStringAsync()); }
        var evil = await Get(Regex.Replace(link, "redirect_uri=[^&]+", "redirect_uri=" + Uri.EscapeDataString("https://evil.example/x"))); Check("another website never gets a code", evil.Item1 == 400 && evil.Item2 == "", evil);
        var script = await Get(Regex.Replace(link, "client_id=[^&]+", "client_id=" + Uri.EscapeDataString("\"><script>alert(1)</script>"))); Check("the page cannot be changed from outside", script.Item1 == 200 && !script.Item3.Contains("<script>"));
        Check("no PKCE", (await Get(Regex.Replace(link, "code_challenge=[^&]+", "x=1"))).Item2.Contains("error=invalid_request") && (await Get(link.Replace("code_challenge_method=S256", "code_challenge_method=plain"))).Item2.Contains("error=invalid_request"));
        var bad = await SignIn(link, "wrong"); Check("a wrong password shows the page again", bad.Status == HttpStatusCode.OK && bad.Page.Contains("not right") && !bad.Page.Contains("wrong\""), bad.Page);
        lock (requests) { var all = string.Join("\n", requests); Check("no code, token or password in the saved requests", !all.Contains(code) && !all.Contains(verifier) && !all.Contains(access) && !all.Contains("secret123") && !all.Contains(result.IdentityToken), requests.Count); }
        server.Stop(); config.OpenId = false; config.Port = FreePort(); server = new AuthServer(config, _ => { }); server.Start(); Check("it can be switched off", (await Get("http://localhost:" + config.Port + "/.well-known/openid-configuration")).Item1 == 401); server.Stop();
        Console.WriteLine("\n" + passed + " passed, " + failed + " failed"); return failed;
    }
}
