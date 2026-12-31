# Auth Test Servers

Local backends for testing sign-in, tokens and error handling.

![A token expires and is refreshed](images/token-refresh.gif)

## Kinds of authentication

| Kind | Port | The app sends | Refresh |
|---|---|---|---|
| `jwt_refresh` | 8001 | `Authorization: Bearer` | Yes, and the refresh token changes each time |
| `jwt` | 8002 | `Authorization: Bearer` | No |
| `permanent` | 8003 | `Authorization: Bearer` | Not needed, the token does not expire |
| `oauth2` | 8004 | `Authorization: Bearer`, after a form-urlencoded password grant | Yes |
| `otp` | 8005 | `Authorization: Bearer`, after a code to a phone number | Yes |
| `session` | 8006 | A session cookie | No |
| `api_key` | 8007 | `X-API-Key` | No |
| `basic` | 8008 | `Authorization: Basic` | No |

You can change the port, paths, header name, and the shape of the requests and responses before you start a server.

**Sign in** with the values in the example request: `user@example.com` and `secret123`, unless you changed them. Apps can also register new accounts. For OTP, no message is sent: the code is shown in the log.

## Built-in endpoints

| Endpoint | Purpose |
|---|---|
| `POST /auth/login` | Sign in |
| `POST /auth/register` | Create an account |
| `POST /auth/refresh` | Get new tokens |
| `POST /auth/logout` | End the session |
| `GET /me` | The signed-in user |
| Any other path | Protected. Returns `200` if the sign-in is valid |

`oauth2` and `otp` use other paths. The log lists the paths when a server starts.

## Control the token

- **Before you start:** set the life of the access token in seconds, minutes or hours.
- **While it runs:** change it on the card and choose **Apply**. It is used for new tokens. A token that was already sent keeps its own end time.
- **Expire now:** **Expire tokens** ends every access token. The next request gets a `401`, and the refresh token still works.
- **End the sessions:** **End sessions** also ends the refresh tokens, so the user must sign in again.

> [!TIP]
> Apps made with Flutter Auth Generator refresh 10 seconds before the end. Use 20 seconds or more, or each request refreshes the token first.

## Create your own endpoints

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/api-editor-dark.png">
  <img src="images/api-editor-light.png" alt="Editing an endpoint">
</picture>

Open **My APIs**. The list is shared by all servers, and a change works at once.

| Setting | Notes |
|---|---|
| Method and path | `GET`, `POST`, `PUT`, `PATCH`, `DELETE`. Use `products/{id}` for a variable |
| Request | An example to check against. Missing fields and wrong types get a `422`. Empty accepts everything |
| Status | Each status keeps its own response, so you can switch back and forth |
| Response | Any JSON: an object, a list or nothing |
| Protected | Needs a valid sign-in |
| Delay | Up to 60 seconds, to see loading states |

**Return what the app sent.** `{{name}}` is replaced with a value of the path, the query or the request body:

```json
{ "message": "Created", "data": { "id": "{{id}}", "title": "{{title}}" } }
```

A status of 400 or more is sent for every request, without checking the body first. Responses are fixed: a `POST` does not change what `GET` returns.

## Connect your app

| App runs on | Address |
|---|---|
| Windows or web | `http://localhost:8001/` |
| Android emulator | `http://10.0.2.2:8001/` |
| A real phone | Turn on **Allow devices on the network to connect**, then use the address in the log |

Every server also has `/swagger`, `/scalar` and `/openapi.json`. The two pages load their files from cdn.jsdelivr.net, but your requests stay on your computer.

## Command line

```powershell
authserver                            # list the kinds
authserver jwt_refresh server.json    # Ctrl+C stops it
```

### Save every request

```powershell
authserver jwt_refresh server.json --requests requests.jsonl
```

Each line of the file is one JSON object with the request, the answer, the headers, the status and the time in milliseconds. New lines are added to a file that exists. Tokens, passwords, codes and cookies are replaced with `••••••` before anything is written, and a body that is not JSON or a form is left out. Other data, such as emails, stays readable.

See [`examples/server.json`](../examples/server.json). Useful keys:

| Key | Meaning |
|---|---|
| `Port`, `Lan` | Port, and whether other devices can connect |
| `TokenSeconds` | Life of the access token |
| `Request`, `Response` | Shapes of sign-in, as JSON |
| `LoginPath`, `RegisterPath`, `RefreshPath`, `LogoutPath`, `ProfilePath` | Paths |
| `Apis` | Your endpoints: `Method`, `Path`, `Protected`, `Request`, `Status`, `Responses`, `DelaySeconds` |

### Conditional answers

An endpoint can have `Rules`. The first rule that fits answers, and the request is not checked against the example:

```json
{
  "Method": "GET", "Path": "products",
  "Responses": { "200": { "data": [] } },
  "Rules": [
    { "When": ["query.page > 1", "header.X-Role = admin"], "Status": 200, "Response": { "page": "{{page}}" } },
    { "When": "header.X-Role missing", "Status": 403 }
  ]
}
```

All lines of `When` must be true. Each one starts with `query.`, `header.`, `body.` or `path.`, then a name (`body.user.tags.0` for nested values), then `=`, `!=`, `>`, `<`, `contains`, `exists` or `missing`. Without `Response`, the saved answer for that status is sent. `DelaySeconds` works here too.

### Scenarios

```powershell
authserver jwt_refresh --scenario refresh_fails
```

| Scenario | What happens | What the app should do |
|---|---|---|
| `token_expires` | The next request gets a `401` | Refresh and repeat the request |
| `refresh_fails` | The token expires and the refresh is refused | Go back to the sign-in page |
| `parallel` | Three requests get a `401` together | Send one refresh only. The log counts them |
| `timeout` | A request waits for a minute and gets no answer | Show an error, and stay usable |
| `disconnect` | Two connections are closed without an answer | Show an error and allow another try |
| `flaky` | `503` twice, then a slow answer | Recover |
| `refresh_offline` | The connection breaks during the refresh | Keep the user signed in |

Write your own as a list in the key `Scenario`. A step waits for a request that fits `On`, and the next step comes after `Times` requests:

```json
"Scenario": [
  { "On": "GET /products", "Do": "answer", "Status": 429, "Times": 2 },
  { "On": "api", "Do": "delay", "Seconds": 3 }
]
```

`On` is `api` (every path except the ones for signing in), `login`, `refresh`, `any` or a route. `Do` is `expire`, `revoke`, `together`, `answer`, `delay`, `timeout` or `disconnect`.

### One file for each project

```powershell
authserver --project servers.json
```

The file has `Servers`, with a `Kind` and the keys above for each one, and `Apis` that all of them share. See [`examples/servers-project.json`](../examples/servers-project.json). You can keep it in Git with the app. The example account is in it, so use only pretend passwords.

### Data that really changes

```json
"DataFile": "shop.db",
"Collections": [
  { "Path": "products", "Request": { "title": "x", "price": 1.5 }, "Seed": [{ "id": 1, "title": "Pen", "price": 2.5 }] }
]
```

`GET`, `POST`, `PUT`, `PATCH` and `DELETE` work on `/products` and `/products/{id}`: what `POST` adds is in the next `GET`. `Request` is an example whose fields are required.

| In the address | Meaning |
|---|---|
| `?title=Pen`, `?id=1,5` | The field has this value, or one of these |
| `?price_gte=5`, `_lte`, `_gt`, `_lt`, `_ne`, `_like` | Compare |
| `?q=blue pen` | Items with all these words |
| `?sort=-price,title` | Order, `-` from high to low |
| `?page=2&limit=10` | One page. The answer has `total` and `pages` |

A list answer is `{ "data": [...], "total": 3 }`. `Wrap` sets the name of the list and `WrapItem` the one for a single item. With an empty text there is nothing around it, and the number is in the header `X-Total-Count`.

`"Cursor": "cursor", "Next": "meta.next_cursor"` gives a cursor in place of page numbers. The cursor is the ID of the last item, and `null` after the last part.

With `DataFile`, the items stay in an SQLite file after a restart. This needs the program of the [new package](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest). `POST /_test/reset` or `authserver --reset` brings back the first items. Your own endpoints win over data on the same path, so you can still try an error.

`apicontract mock shop.yaml --project servers.json --data` makes this from a contract.

### Users and roles

```json
"Roles": { "admin": ["*"], "editor": ["products:*"], "viewer": ["products:read"] },
"DefaultRoles": ["viewer"],
"Users": [{ "Login": "admin@example.com", "Password": "secret123", "Roles": ["admin"], "Values": { "name": "Adam" } }]
```

Data needs `products:read`, `products:create`, `products:update` or `products:delete`. An endpoint of yours can name a `Permission`. Without it the answer is `403`. The example account and new accounts get `DefaultRoles`. The roles are in `GET /me` and in the token. Without `Roles`, everybody who signed in may do everything.

### Messages without a request: WebSocket and Server-Sent Events

```json
"Live": [
  { "Path": "events", "Changes": "products", "Messages": [{ "After": 1, "Event": "hello", "Data": { "text": "Hi" } }] },
  { "Path": "chat", "Chat": true }
]
```

The same path works both ways: `ws://localhost:8001/events` is a WebSocket, and a normal `GET` is Server-Sent Events. The token goes in `Authorization`, or in `?access_token=` where a browser cannot send a header. `"Protected": false` turns it off.

| Key | Meaning |
|---|---|
| `Messages` | What each new client gets. `After` is the wait in seconds. `"Repeat": true` starts again after the last one |
| `Changes` | Lists from `Collections`. Each change is sent as `products.created`, `products.updated` or `products.deleted` |
| `Chat` | What one WebSocket client writes goes to all of them |

`POST /_test/push` with `{ "path": "events", "event": "order", "data": { "id": 7 } }` sends a message to everybody now. `POST /_test/close` breaks every connection, to see whether the app connects again. With Server-Sent Events, a client that comes back with `Last-Event-ID` gets the pushed messages it missed. A WebSocket gets `{ "event": ..., "data": ... }`, or only the data when there is no event name. Messages are text, up to 1 MB.

### Authorization Code with PKCE, and OpenID Connect

`oauth2` has these next to the password grant. They were tried with two .NET client libraries, not yet with a Flutter package:

| Path | |
|---|---|
| `/.well-known/openid-configuration` | Where everything is. Give the app `http://localhost:8004` as the issuer |
| `/authorize` | A sign-in page in the browser. `S256` PKCE is required |
| `/oauth/token` | Changes the code for tokens, with a signed `id_token` when the scope has `openid` |
| `/userinfo`, `/.well-known/jwks.json` | The profile, and the key of the signature |

A code works once and for 60 seconds. The app can come back to `localhost`, `10.0.2.2` or an own scheme such as `com.example.app:/callback`. `RedirectUris` allows only the addresses in it, `ClientId` allows one client, and `"OpenId": false` turns all of this off. This is `http`, so the app must allow insecure connections while you test.

### Docker and CI

```powershell
docker build -t auth-test-servers .
docker run --rm -p 127.0.0.1:8001:8001 auth-test-servers jwt_refresh
```

Inside the container the server listens on every address, so write `127.0.0.1:` in `-p` to keep it on your computer.

> [!WARNING]
> For testing only. Accounts are kept in memory until the server stops, and passwords are not hashed. Never put these servers on the internet.
