# Auth Test Servers

Local backends for testing sign-in, tokens and error handling. Start one, point your app at it, and decide when a token ends or a request fails. They are ordinary HTTP servers, so they work with any app, in Flutter or not.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/servers-dark.webp">
  <img src="images/servers-light.webp" alt="Eight kinds of servers. One runs with a token life of 30 seconds">
</picture>

> [!WARNING]
> For testing only. Passwords are not hashed, and accounts are kept in memory until the server stops. Never put these servers on the internet.

## Kinds of sign-in

| Kind | Port | The app sends | Refresh |
|---|---|---|---|
| `jwt_refresh` | 8001 | `Authorization: Bearer` | Yes, and the refresh token changes each time |
| `jwt` | 8002 | `Authorization: Bearer` | No |
| `permanent` | 8003 | `Authorization: Bearer` | Not needed, the token does not expire |
| `oauth2` | 8004 | `Authorization: Bearer`, after a password or a browser | Yes |
| `otp` | 8005 | `Authorization: Bearer`, after a code to a phone number | Yes |
| `session` | 8006 | A session cookie | No |
| `api_key` | 8007 | `X-API-Key` | No |
| `basic` | 8008 | `Authorization: Basic` | No |

Before you start a server you can change the port, the paths, the header name, and the shape of the requests and responses. Several servers can run together.

**Sign in** with the values in the example request: `user@example.com` and `secret123`, unless you changed them. Apps can also register new accounts, except with a code. For `otp`, no message is sent: the code is shown in the log.

## Built-in paths

| Path | Purpose |
|---|---|
| `POST /auth/login` | Sign in |
| `POST /auth/register` | Create an account |
| `POST /auth/refresh` | Get new tokens |
| `POST /auth/logout` | End the session |
| `GET /me` | The signed-in user |
| `/swagger`, `/scalar`, `/openapi.json` | Pages to try the server, and its description |
| Any other path | Protected. Returns `200` if the sign-in is valid |

`oauth2` and `otp` use other paths. The log lists them when a server starts.

A request is compared with the example. A missing field or a wrong type gets a `422` with the names of the fields, as in many backends.

## Control the token

- **Before you start:** set the life of the access token in seconds, minutes or hours.
- **While it runs:** change it on the card and choose **Apply**. It is used for new tokens. A token that was already sent keeps its own end.
- **Expire now:** **Expire tokens** ends every access token. The next request gets a `401`, and the refresh token still works.
- **End the sessions:** **End sessions** also ends the refresh tokens, so the user must sign in again.

A refresh token that is used twice ends the whole session, as on servers that treat it as stolen.

> [!TIP]
> Apps made with Flutter Auth Generator refresh 10 seconds before the end. Use 20 seconds or more, or each request refreshes the token first.

## Connect your app

| App runs on | Address |
|---|---|
| The same computer, or a browser on it | `http://localhost:8001/` |
| Android emulator | `http://10.0.2.2:8001/` |
| A real phone | Turn on **Allow devices on the network to connect**, or start with `--lan`. Then use the address of your computer |

Flutter web can call the server from another port, because it answers with the right CORS headers.

## Play a scenario

Some cases are hard to reach by hand. A scenario plays them in order:

```powershell
authserver jwt_refresh --scenario refresh_fails
```

<!-- demo: scenario -->

| Scenario | What happens | What the app should do |
|---|---|---|
| `token_expires` | The next request gets a `401` | Refresh and repeat the request |
| `refresh_fails` | The token expires and the refresh is refused | Go back to the sign-in page |
| `parallel` | Three requests get a `401` together | Send one refresh only. The log counts them |
| `timeout` | A request waits for a minute and gets no answer | Show an error, and stay usable |
| `disconnect` | Two connections are closed without an answer | Show an error and allow another try |
| `flaky` | `503` twice, then a slow answer | Recover |
| `refresh_offline` | The connection breaks during the refresh | Keep the user signed in |

You can [write your own](test-server-endpoints.md#your-own-scenarios). Scenarios that expire a token need a kind of server whose token ends.

## Watch the requests

**Monitor** in the window shows the requests of all servers, with search and details. The last 200 of each server are kept.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/servers-monitor-dark.webp">
  <img src="images/servers-monitor-light.webp" alt="A request that got a 401, with its headers. The token is hidden">
</picture>

In the terminal, save them to a file with one JSON object in each line:

```powershell
authserver jwt_refresh server.json --requests requests.jsonl
```

New lines are added to a file that exists. Tokens, passwords, codes and cookies are replaced with `••••••` before anything is shown or written, and a body that is not JSON or a form is left out. Other data, such as emails, stays readable.

## OAuth2 and OpenID Connect with a browser

`oauth2` has these next to the password grant:

| Path | Purpose |
|---|---|
| `/.well-known/openid-configuration` | Where everything is. Give the app `http://localhost:8004` as the issuer |
| `/authorize` | A sign-in page in the browser. PKCE with `S256` is required |
| `/oauth/token` | Changes the code for tokens, with a signed `id_token` when the scope has `openid` |
| `/userinfo` | The profile |
| `/.well-known/jwks.json` | The key of the signature |

```mermaid
sequenceDiagram
    participant App
    participant Browser
    participant Server
    App->>Browser: open /authorize with a challenge
    Browser->>Server: name and password
    Server-->>Browser: 302 back to the app with a code
    Browser-->>App: com.example.my-app://signin?code=...
    App->>Server: POST /oauth/token with the verifier
    Server-->>App: 200 with access, refresh and ID token
```

A code works once and for 60 seconds. The app can come back to `localhost`, `10.0.2.2` or a scheme of its own such as `com.example.app:/callback`. `RedirectUris` allows only the addresses in it, `ClientId` allows one client, and `"OpenId": false` turns all of this off. This is `http`, so the app must allow unencrypted connections while you test.

It was tried with two .NET client libraries and with the apps of the generator.

## One file for each project

Keep servers, paths and data in one file, beside the app and in Git:

```powershell
authserver --project servers.json
```

In the window, use **Open a project file** and **Save as a project file**. See [`examples/servers-project.json`](../examples/servers-project.json) and [all keys](server-options.md). The example account is in the file, so use only invented passwords.

## Related

- [Your own endpoints](test-server-endpoints.md), conditional answers and scenarios
- [Data, roles and live messages](test-server-data.md)
- [A server from an API contract](api-contracts.md)
- [In a container and in CI](automation.md#docker)
