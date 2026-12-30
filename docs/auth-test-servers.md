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

> [!WARNING]
> For testing only. Accounts are kept in memory until the server stops, and passwords are not hashed. Never put these servers on the internet.
