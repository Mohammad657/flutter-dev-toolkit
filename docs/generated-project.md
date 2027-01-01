# The generated project

What the generator writes, and why it is built this way. The code is ordinary Flutter code without a package of this toolkit. It is yours, and you can change all of it.

<!-- demo: explorer -->

## Folders

```text
lib/
├── app/                  app, router, dependency injection
├── core/
│   ├── config/           flavors, if you chose them
│   ├── error/            failures, results, mapping of server errors
│   ├── network/          Dio client, auth interceptor, token refresher
│   ├── offline/          saved answers and waiting changes, if you chose them
│   ├── session/          who is signed in
│   ├── storage/          secure storage of the tokens
│   └── utils/            JSON readers, validators
└── features/
    ├── auth/
    │   ├── data/         data source, models, repository
    │   ├── domain/       entities, repository contract, use cases
    │   └── presentation/ state, pages, widgets
    └── home/
test/                     interceptor, response model, navigation
flutter_dev_toolkit.json  the choices, for features that are added later
```

The page in `home` has a row for each page that needs no value, and each feature that you add puts its own there.

Keep `flutter_dev_toolkit.json` in Git. Without it, later features are written for Cubit with plain models.

## Packages

| Always | For | Only when chosen |
|---|---|---|
| `dio` | Requests | |
| `get_it` | Dependency injection | |
| `go_router` | Pages and their addresses | |
| `flutter_secure_storage` | Tokens | |
| `flutter_bloc` | State | `flutter_riverpod` in its place |
| | Models | `json_annotation`, `json_serializable`, `freezed`, `build_runner` |
| | Offline use | `hive_ce`, `hive_ce_flutter` |
| | Sign-in with a browser | `flutter_web_auth_2`, `crypto` |

The newest compatible versions are added when the project is created.

## A request through the layers

<!-- demo: layers -->

```mermaid
flowchart LR
    page([Page]) --> state[Cubit, Bloc<br>or Notifier]
    state --> use[Use case]
    use --> contract[Repository<br>contract]
    contract --> repo[Repository]
    repo --> source[Data source<br>and model]
    source --> dio[Dio with<br>interceptor]
    dio --> api([API])
```

A request gives an `Ok` or an `Err` with a `Failure`, never an exception. Texts of the server are shown for errors below 500. Errors of 500 and above are technical, so the user sees a general text.

## The token refresh

```mermaid
sequenceDiagram
    participant App
    participant Interceptor
    participant API
    App->>Interceptor: GET /products
    Interceptor->>API: GET /products with the old token
    API-->>Interceptor: 401
    Interceptor->>API: POST /auth/refresh
    API-->>Interceptor: 200 with a new token
    Interceptor->>API: GET /products again
    API-->>App: 200
```

- **One refresh for all.** Requests that fail together wait for the same refresh, then each one is sent again once.
- **Before the end.** A JWT is refreshed 10 seconds before it ends, so most requests never see a `401`.
- **A wrong clock does no harm.** If a brand-new token already looks expired, the app waits for the `401` of the server.
- **The user stays signed in** when the network fails during the refresh. The session ends only when the server refuses it with `400`, `401` or `403`.
- **Only your API gets the token.** A full address of another server is requested without it.

### Several requests at once

```mermaid
sequenceDiagram
    participant A as Request A
    participant B as Request B
    participant R as Token refresher
    participant API
    A->>API: GET /products
    B->>API: GET /orders
    API-->>A: 401
    API-->>B: 401
    A->>R: refresh, please
    B->>R: refresh, please
    R->>API: POST /auth/refresh, only once
    API-->>R: 200 with a new token
    R-->>A: new token
    R-->>B: new token
    A->>API: GET /products again
    B->>API: GET /orders again
```

Try it with the [scenario `parallel`](tutorials/expired-tokens.md) of the test server, which counts the refreshes.

<!-- demo: token -->

## Flavors

With `DevUrl` or `StagingUrl`, the app has the environments `dev`, `staging` and `prod`:

```powershell
flutter run --flavor dev                       # Android
flutter run --dart-define=FLAVOR=dev           # other systems
```

On Android, `dev` and `staging` have an app ID and a name of their own, so they can be installed beside the real app. iOS schemes are not made. Without a flavor, a release uses `prod` and everything else uses the first one. A wrong name is an error, not another backend.

For one run, any address can be given. This works without flavors too:

```powershell
flutter run --dart-define=API_BASE_URL=http://192.168.1.5:8001/
```

## Offline use

Without a connection, pages show the last answers, and changes wait on the device. They are sent in their order when the connection is back. A bar tells the user about it, and shows a change that the server refuses. Things to know:

- A list does not show a new item before the server has it.
- Each change has an `Idempotency-Key`. A backend that does not know this header can carry out a change twice when an answer was lost.
- Files are not kept, so an upload needs a connection.
- Saved answers are deleted when the user signs out.

> [!WARNING]
> Saved answers and waiting changes are not encrypted. Do not choose offline use for data that must not be readable on a lost device.

## Where tokens are

Tokens are in `flutter_secure_storage`: the Keychain on iOS, and encryption with the Keystore on Android. If the storage cannot be read, for example after a device was restored, the user signs in again and the app does not crash.

## The tests

| Test | Checks |
|---|---|
| `test/core/network/dio_interceptor_test.dart` | One refresh for parallel requests, the end of the session, a network error, and that another server never gets the token |
| `test/features/auth/auth_response_model_test.dart` | Reading your example response, and a response without a token |
| `test/app/sign_up_navigation_test.dart` | The way to a new account, if you chose it |
| `test/core/config/environment_test.dart` | Each flavor has its own backend |
| `test/core/offline/offline_test.dart` | Saved answers, the order of changes, and that another user sees none of them |
| `test/features/auth/browser_sign_in_test.dart` | PKCE, and a page that was closed |

Run them with `flutter test`. They need no server.

## Unencrypted addresses

With an `http://` address, the generator allows unencrypted connections in the settings of Android and iOS, and says so. That is needed for the test server. Use `https` and remove these lines before you publish the app: `usesCleartextTraffic` in `AndroidManifest.xml` and `NSAppTransportSecurity` in `Info.plist`.

## An example to read

[`examples/shop_app`](../examples/shop_app) is a whole app that was made this way, with offline use, two flavors, uploads, downloads, live messages and its test server.
