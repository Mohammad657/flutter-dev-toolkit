# Server options

The keys of the files that `authserver` reads. Requests and responses can be written as JSON, or as JSON inside a text. A key that you leave out has its default, and an unknown key is an error.

## One server

For `authserver <kind> server.json`, and for each entry of `Servers` in a project file, which also has `Kind`. See [`examples/server.json`](../examples/server.json).

| Key | Default | Meaning |
|---|---|---|
| `Kind` | | One of the [eight kinds](auth-test-servers.md#kinds-of-sign-in). In a project file only |
| `Port` | 8001 to 8008 | Each kind has its own |
| `Lan` | `false` | Other devices can connect |
| `TokenSeconds` | `300` | Life of the access token. `jwt` has 3600 |
| `Request` | email and password | Example of the sign-in. Its values are the test account |
| `Response` | tokens and a user | Shape of the answer. The server fills in the tokens and the user |
| `LoginPath` | `auth/login` | Sign-in. `oauth/token` for `oauth2`, `auth/verify-code` for `otp` |
| `RegisterPath` | `auth/register` | New accounts. Empty turns it off |
| `RegisterResponse` | like `Response` | Without a token in it, the user signs in afterwards |
| `RefreshPath` | `auth/refresh` | Refresh. `oauth/token` for `oauth2` |
| `RefreshResponse` | like `Response` | Without a refresh token in it, the old one stays valid |
| `LogoutPath` | `auth/logout` | Sign-out |
| `ProfilePath` | `me` | The signed-in user |
| `SendCodePath` | `auth/send-code` | Sends the code, for `otp` |
| `ApiKeyHeader` | `X-API-Key` | Header of the key, for `api_key` |
| `Apis` | | [Your endpoints](#an-endpoint) |
| `Scenario` | | Name of a ready scenario, or [steps](#a-step-of-a-scenario) |
| `Collections` | | [Data that changes](#data) |
| `DataFile` | | SQLite file for the data. Empty: in memory |
| `Live` | | [WebSocket and Server-Sent Events](#a-live-connection) |
| `Users` | | More accounts: `Login`, `Password`, `Roles`, `Values` |
| `Roles` | | Name of a role and its permissions |
| `DefaultRoles` | | Roles of the example account and of new accounts |
| `OpenId` | `true` | Sign-in with a browser on `oauth2` |
| `ClientId` | | The only client that `oauth2` accepts. Empty: all |
| `RedirectUris` | | The only addresses to come back to. Empty: this computer, the emulator and schemes of apps |

## A project file

For `authserver --project servers.json`. Everything beside `Servers` belongs to every server in the file. See [`examples/servers-project.json`](../examples/servers-project.json).

| Key | Meaning |
|---|---|
| `Version` | `1` |
| `Servers` | List of servers, at most one of each kind |
| `Apis`, `Collections`, `Live`, `Users`, `Roles`, `DefaultRoles` | As above, for all servers |
| `DataFile` | From the folder of this file, when it is not a whole path |

## An endpoint

| Key | Default | Meaning |
|---|---|---|
| `Method` | `GET` | `GET`, `POST`, `PUT`, `PATCH` or `DELETE` |
| `Path` | | Such as `products/{id}` |
| `Protected` | `true` | Needs a valid sign-in |
| `Permission` | | What a role needs, such as `reports:read` |
| `Request` | | Example body to check against. Empty: accepts everything |
| `Status` | `200` | Status of the answer, from 200 to 599 |
| `Responses` | | One body for each status |
| `DelaySeconds` | `0` | Wait before the answer, up to 60 |
| `Rules` | | Conditional answers: `When`, `Status`, `Response`, `DelaySeconds` |

## Data

| Key | Default | Meaning |
|---|---|---|
| `Path` | | Such as `products` or `shops/items` |
| `IdField` | `id` | Field with the ID |
| `Protected` | `true` | Needs a valid sign-in |
| `Wrap` | `data` | Name of the list in the answer. Empty: the list alone |
| `WrapItem` | `data` | Name around a single item |
| `Cursor` | | Name of the cursor in the address, such as `cursor` |
| `Next` | | Place of the next cursor in the answer |
| `Seed` | | The first items |
| `Request` | | Example of a new item. Its fields are required |

## A live connection

| Key | Default | Meaning |
|---|---|---|
| `Path` | | Such as `events` |
| `Protected` | `true` | Needs a valid sign-in |
| `Messages` | | List of `After`, `Event` and `Data` |
| `Repeat` | `false` | Starts the messages again |
| `Chat` | `false` | Messages of one client go to all |
| `Changes` | | Names of data, separated by commas, or `*` |

## A step of a scenario

| Key | Default | Meaning |
|---|---|---|
| `On` | `api` | `api`, `login`, `refresh`, `any` or a route |
| `Do` | `answer` | `expire`, `revoke`, `together`, `answer`, `delay`, `timeout`, `disconnect` |
| `Times` | `1` | For how many requests, up to 1000 |
| `Status` | `503` | For `answer` |
| `Response` | | For `answer` |
| `Seconds` | `2` | For `delay` and `timeout`, up to 300 |

## Related

- [Commands of `authserver`](cli.md#authserver)
- [Your own endpoints](test-server-endpoints.md) and [data](test-server-data.md), with examples
