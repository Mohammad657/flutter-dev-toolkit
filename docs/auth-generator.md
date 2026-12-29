# Flutter Auth Generator

Creates a Flutter project with working authentication from examples of your API, and adds features to it later.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/auth-generator-dark.png">
  <img src="images/auth-generator-light.png" alt="The sign-in page of the generator">
</picture>

## What it reads from your examples

| In the example | Becomes |
|---|---|
| Each field of the sign-in request | A field on the page, with a suitable keyboard and validation |
| `access_token`, `token`, `jwt` and similar names, at any depth | The access token |
| `refresh_token` | Automatic refresh |
| `user`, `profile`, `account` and similar | The user entity and model |
| A value that starts with `=`, such as `"device": "=mobile"` | A constant that is sent but not shown |

Use invented values. Only the names and types matter.

## What it writes

```text
lib/
├── app/                  app, router, dependency injection
├── core/
│   ├── error/            failures, results, mapping of server errors
│   ├── network/          Dio client, auth interceptor, token refresher
│   ├── session/          who is signed in
│   ├── storage/          secure storage of the tokens
│   └── utils/            JSON readers, validators
└── features/
    ├── auth/
    │   ├── data/         data source, models, repository
    │   ├── domain/       entities, repository contract, use cases
    │   └── presentation/ cubits, pages, widgets
    └── home/
test/                     interceptor, response model, navigation
```

Packages: `dio`, `flutter_bloc`, `get_it`, `go_router` and `flutter_secure_storage`. The newest compatible versions are added when the project is created.

## How the token refresh works

```mermaid
sequenceDiagram
    participant App
    participant Interceptor
    participant API
    App->>Interceptor: GET /products
    Interceptor->>API: GET /products with the old token
    API-->>Interceptor: 401
    Interceptor->>API: POST /auth/refresh
    API-->>Interceptor: new tokens
    Interceptor->>API: GET /products with the new token
    API-->>App: 200
```

- Requests that fail together share one refresh.
- A JWT is refreshed 10 seconds before it ends, so most requests never see a `401`.
- The user is signed out only when the server rejects the refresh, not when the network fails.
- The token is never sent to another host.

## Add a feature or an API call

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/add-feature-dark.png">
  <img src="images/add-feature-light.png" alt="Adding a feature">
</picture>

This works on projects that the generator created. Choose a new or an existing feature, then enter the method, the path and an example response.

- `products/{id}` gives the call an `id` parameter.
- `products?page=1` gives it an optional `page` with the default `1`.
- Request bodies can be JSON, form-urlencoded or multipart.

The tool writes the entity, model, data source, repository, use case, cubit, page and a test, and connects them. It then runs the checks. **تراجع عن الإضافة** (Undo) restores every file.

## Command line

`authgen.exe` is in `%LOCALAPPDATA%\Programs\FlutterAuthGen`.

| Command | Result |
|---|---|
| `authgen analyze config.json` | Shows what the tool understood |
| `authgen preview config.json` | Shows the project without creating it |
| `authgen create config.json` | Creates the project |
| `authgen feature-plan config.json` | Shows what a feature would add |
| `authgen feature config.json` | Adds the feature |

The exit code is `0` on success.

### Project options

See [`examples/project.json`](../examples/project.json). Examples of requests and responses are JSON text.

| Key | Default | Meaning |
|---|---|---|
| `ProjectName`, `OutputDir` | | Name and parent folder |
| `Org` | `com.example` | Organization for the app ID |
| `Platforms` | `android,ios` | Any of `android`, `ios`, `web`, `windows` |
| `Language` | `ar` | Language of the app: `ar` or `en` |
| `BaseUrl` | | Address of the API |
| `SignInPath`, `SignInRequest`, `SignInResponse` | | Sign-in |
| `SignInForm`, `SignUpForm` | `false` | Send form-urlencoded instead of JSON |
| `SignUpEnabled` | `false` | Turns on `SignUpPath`, `SignUpRequest` and `SignUpResponse` |
| `TokenMode` | `auto` | `auto`, `refresh` or `permanent` |
| `RefreshPath`, `RefreshRequest`, `RefreshResponse` | | Token refresh |
| `LogoutPath` | | Optional sign-out request |
| `AccessTokenPath`, `RefreshTokenPath`, `UserPath` | detected | Paths such as `data.token`, if detection is wrong |
| `FlutterPath` | detected | Folder of Flutter |

### Feature options

See [`examples/feature.json`](../examples/feature.json).

| Key | Default | Meaning |
|---|---|---|
| `ProjectDir`, `Feature` | | Project folder and feature name |
| `NewFeature` | `true` | `false` adds to an existing feature |
| `Method`, `Path` | `GET` | The API call |
| `Request`, `BodyType` | `json` | Example body; `json`, `multipart` or `urlencoded` |
| `Response` | | Example response |
| `Page`, `PageTitle` | `true` | Create a page |
| `DataPath` | detected | Where the data is, such as `data.items` |
| `ActionName`, `ModelName` | proposed | Your own names |

## Limits

- One architecture: Clean Architecture with Cubit.
- Features cannot be added to projects that were made another way.
