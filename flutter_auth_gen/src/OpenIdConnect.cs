using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace FlutterAuthGen
{
    /// <summary>Authorization Code with PKCE and OpenID Connect, next to the password sign-in of the OAuth2 server.</summary>
    public partial class AuthServer
    {
        public const string AuthorizePath = "/authorize", UserInfoPath = "/userinfo", DiscoveryPath = "/.well-known/openid-configuration", JwksPath = "/.well-known/jwks.json";
        const int CodeSeconds = 60;

        class Grant { public Account Account; public string Client, Redirect, Challenge, Nonce, Scope, Family; public DateTime Until; public bool Used; }
        readonly Dictionary<string, Grant> grants = new Dictionary<string, Grant>();
        RSA rsa; string rsaId;
        bool HasOpenId { get { return Kind.Id == "oauth2" && Config.OpenId; } }

        RSA Rsa
        {
            get
            {
                if (rsa != null) return rsa;
#if NET
                rsa = RSA.Create(2048);
#else
                rsa = new RSACng(2048);
#endif
                using (var h = SHA256.Create()) rsaId = Base64Url(h.ComputeHash(rsa.ExportParameters(false).Modulus)).Substring(0, 16);
                return rsa;
            }
        }

        /// <summary>The address that the app used, because an emulator calls this computer by another name.</summary>
        string Issuer(HttpRequest r) { var host = r.Header("Host"); return "http://" + (Regex.IsMatch(host, @"\A[A-Za-z0-9.\-:\[\]]+\z") ? host : "localhost:" + Config.Port); }

        bool AnswerOpenId(HttpRequest r, HttpResponse response)
        {
            if (!HasOpenId) return false;
            var path = Route(r.Path); var root = Issuer(r);
            if (r.Method == "GET" && path == DiscoveryPath)
                response.Json = Serialize(Map("issuer", root, "authorization_endpoint", root + AuthorizePath, "token_endpoint", root + Route(Config.LoginPath), "userinfo_endpoint", root + UserInfoPath, "jwks_uri", root + JwksPath, "response_types_supported", new object[] { "code" },
                    "grant_types_supported", new object[] { "authorization_code", "refresh_token", "password" }, "subject_types_supported", new object[] { "public" }, "id_token_signing_alg_values_supported", new object[] { "RS256" }, "scopes_supported", new object[] { "openid", "profile", "email", "phone", "offline_access" },
                    "token_endpoint_auth_methods_supported", new object[] { "none" }, "code_challenge_methods_supported", new object[] { "S256" }, "claims_supported", new object[] { "sub", "name", "email", "phone_number" }));
            else if (r.Method == "GET" && path == JwksPath)
            {
                var p = Rsa.ExportParameters(false);
                response.Json = Serialize(Map("keys", new object[] { Map("kty", "RSA", "use", "sig", "alg", "RS256", "kid", rsaId, "n", Base64Url(p.Modulus), "e", Base64Url(p.Exponent)) }));
            }
            else if (path == UserInfoPath && (r.Method == "GET" || r.Method == "POST")) { string token; response.Json = Serialize(Claims(Authenticate(r, out token), "openid profile email phone")); }
            else if (path == AuthorizePath && (r.Method == "GET" || r.Method == "POST")) Authorize(r, response);
            else if (path == Route(Config.LoginPath) && r.Method == "POST")
            {
                Dictionary<string, object> body;
                try { body = Body(r); } catch (ApiError) { return false; }
                object grant;
                if (!body.TryGetValue("grant_type", out grant) || !"authorization_code".Equals(grant)) return false;
                Exchange_(r, body, response);
            }
            else return false;
            return true;
        }

        static string Text(Dictionary<string, object> d, string name) { object v; return d.TryGetValue(name, out v) ? v as string ?? "" : ""; }

        /// <summary>Apps on this computer and in the emulator, and addresses that belong to an app. Another website would get the codes otherwise.</summary>
        bool RedirectAllowed(string address)
        {
            if (Config.RedirectUris != null && Config.RedirectUris.Count > 0) return Config.RedirectUris.Contains(address);
            Uri u;
            if (!Uri.TryCreate(address, UriKind.Absolute, out u) || u.Fragment.Length > 0) return false;
            if (u.Scheme == "http" || u.Scheme == "https") return u.IsLoopback || u.Host == "10.0.2.2" || u.Host.EndsWith(".localhost");
            return !new[] { "javascript", "data", "file", "vbscript", "about", "blob" }.Contains(u.Scheme);
        }

        static void Redirect(HttpResponse response, string address, params string[] pairs)
        {
            var query = string.Join("&", Enumerable.Range(0, pairs.Length / 2).Where(i => pairs[i * 2 + 1].Length > 0).Select(i => pairs[i * 2] + "=" + Uri.EscapeDataString(pairs[i * 2 + 1])));
            response.Status = 302; response.Json = ""; Add(response, "Location", address + (address.Contains("?") ? "&" : "?") + query);
        }

        void Authorize(HttpRequest r, HttpResponse response)
        {
            var q = r.Method == "GET" ? Form(r.Query) : Form(Encoding.UTF8.GetString(r.Body));
            string client = Text(q, "client_id"), back = Text(q, "redirect_uri"), state = Text(q, "state"), challenge = Text(q, "code_challenge"), problem = null;
            // Without a good address the answer stays here, as the standard asks.
            if (client.Length == 0) problem = "client_id is missing";
            else if (!string.IsNullOrEmpty(Config.ClientId) && client != Config.ClientId) problem = "client_id is unknown: " + client;
            else if (!RedirectAllowed(back)) problem = "redirect_uri is not allowed: " + back;
            if (problem != null) { Page(response, 400, Lang.T("لا يمكن تسجيل الدخول"), "<p class=bad>" + WebUtility.HtmlEncode(problem) + "</p>"); return; }
            if (Text(q, "response_type") != "code") { Redirect(response, back, "error", "unsupported_response_type", "state", state); return; }
            if (!Regex.IsMatch(challenge, @"\A[A-Za-z0-9_-]{43}\z") || Text(q, "code_challenge_method") != "S256") { Redirect(response, back, "error", "invalid_request", "error_description", "PKCE with S256 is required", "state", state); return; }
            Account account = null; var wrong = false;
            if (r.Method == "POST")
            {
                account = FindAccount(Text(q, "username"));
                if (account == null || account.Pass != Text(q, "password")) { account = null; wrong = true; }
            }
            else if (Text(q, "prompt") == "none")
            {
                // For tests without a browser: the account in login_hint is signed in at once.
                account = FindAccount(Text(q, "login_hint"));
                if (account == null) { Redirect(response, back, "error", "login_required", "state", state); return; }
            }
            if (account == null)
            {
                var hidden = string.Join("", new[] { "response_type", "client_id", "redirect_uri", "scope", "state", "nonce", "code_challenge", "code_challenge_method" }.Select(n => "<input type=hidden name=" + n + " value=\"" + WebUtility.HtmlEncode(Text(q, n)) + "\">"));
                Page(response, 200, Lang.T("تسجيل الدخول"), "<p>" + WebUtility.HtmlEncode(client) + "</p>" + (wrong ? "<p class=bad>" + Lang.T("الاسم أو كلمة المرور غير صحيحة.") + "</p>" : "") + "<form method=post action=\"" + AuthorizePath + "\">" + hidden
                    + "<label>" + Lang.T("اسم المستخدم") + "<input name=username autofocus value=\"" + WebUtility.HtmlEncode(r.Method == "POST" ? Text(q, "username") : Text(q, "login_hint").Length > 0 ? Text(q, "login_hint") : accounts[0].Name) + "\"></label><label>" + Lang.T("كلمة المرور") + "<input name=password type=password></label><button>" + Lang.T("دخول") + "</button></form>");
                return;
            }
            var code = Base64Url(Random(32));
            grants[code] = new Grant { Account = account, Client = client, Redirect = back, Challenge = challenge, Nonce = Text(q, "nonce"), Scope = Text(q, "scope"), Until = DateTime.UtcNow.AddSeconds(CodeSeconds), Family = Guid.NewGuid().ToString("N") };
            Redirect(response, back, "code", code, "state", state);
        }

        static void Page(HttpResponse response, int status, string title, string body)
        {
            response.Status = status; response.ContentType = "text/html; charset=utf-8"; Add(response, "X-Frame-Options", "DENY");
            response.Json = "<!DOCTYPE html><html lang=" + Lang.Code + " dir=" + (Lang.Arabic ? "rtl" : "ltr") + "><meta charset=utf-8><meta name=viewport content=\"width=device-width\"><title>" + title + "</title><style>:root{color-scheme:light dark}body{font:16px system-ui,sans-serif;max-width:340px;margin:12vh auto;padding:0 20px}label{display:block;margin:14px 0}input:not([type=hidden]){display:block;width:100%;box-sizing:border-box;font:inherit;padding:9px;margin-top:5px}button{font:inherit;padding:10px 26px}.bad{color:#c0392b}</style><h1>" + title + "</h1>" + body + "</html>";
        }

        void Exchange_(HttpRequest r, Dictionary<string, object> body, HttpResponse response)
        {
            Grant g; var code = Text(body, "code"); string problem = null;
            if (!grants.TryGetValue(code, out g)) problem = "The code is unknown";
            else if (g.Used) { EndFamily(g.Family); problem = "The code was already used"; } // somebody else may have it, so its tokens end too
            else if (g.Until < DateTime.UtcNow) problem = "The code has expired";
            else if (g.Client != Text(body, "client_id")) problem = "client_id is another one";
            else if (g.Redirect != Text(body, "redirect_uri")) problem = "redirect_uri is another one";
            else
            {
                var verifier = Text(body, "code_verifier");
                using (var h = SHA256.Create()) if (!Regex.IsMatch(verifier, @"\A[A-Za-z0-9._~-]{43,128}\z") || Base64Url(h.ComputeHash(Encoding.ASCII.GetBytes(verifier))) != g.Challenge) problem = "code_verifier does not fit";
            }
            // A code can be tried once, also with a wrong verifier.
            if (g != null) g.Used = true;
            if (problem != null) { response.Status = 400; response.Json = Serialize(Map("error", "invalid_grant", "error_description", problem)); return; }
            var token = NewToken(g.Account, g.Family); var refreshToken = NewRefresh(g.Account, g.Family);
            var answer = Map("access_token", token, "token_type", "Bearer", "expires_in", Config.TokenSeconds, "scope", g.Scope);
            if (refreshToken != null) answer["refresh_token"] = refreshToken;
            if (g.Scope.Split(' ').Contains("openid")) answer["id_token"] = IdToken(Issuer(r), g, token);
            response.Json = Serialize(answer);
        }

        string IdToken(string issuer, Grant g, string accessToken)
        {
            var now = DateTime.UtcNow; var key = Rsa; var claims = Claims(g.Account, g.Scope);
            claims["iss"] = issuer; claims["aud"] = g.Client; claims["iat"] = Unix(now); claims["auth_time"] = Unix(now); claims["exp"] = Unix(now.AddSeconds(Config.TokenSeconds));
            if (g.Nonce.Length > 0) claims["nonce"] = g.Nonce;
            using (var h = SHA256.Create()) claims["at_hash"] = Base64Url(h.ComputeHash(Encoding.ASCII.GetBytes(accessToken)).Take(16).ToArray());
            var data = Base64Url(Encoding.UTF8.GetBytes(Serialize(Map("alg", "RS256", "typ", "JWT", "kid", rsaId)))) + "." + Base64Url(Encoding.UTF8.GetBytes(Serialize(claims)));
            return data + "." + Base64Url(key.SignData(Encoding.ASCII.GetBytes(data), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        }

        Dictionary<string, object> Claims(Account a, string scope)
        {
            var s = scope.Split(' '); var d = Map("sub", (a.Id ?? 1).ToString()); object v;
            if (s.Contains("profile")) { d["name"] = a.Values.TryGetValue("name", out v) ? v : a.Name; d["preferred_username"] = a.Name; if (HasRoles) d["roles"] = a.Roles; }
            if (s.Contains("email")) { var mail = a.Values.TryGetValue("email", out v) ? v as string : a.Name.Contains("@") ? a.Name : null; if (mail != null) { d["email"] = mail; d["email_verified"] = true; } }
            if (s.Contains("phone") && a.Values.TryGetValue("phone", out v)) d["phone_number"] = v;
            return d;
        }
    }
}
