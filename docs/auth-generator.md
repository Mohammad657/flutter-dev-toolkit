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

## Kinds of sign-in

| Kind | Settings | Example |
|---|---|---|
| JWT, with or without refresh, and permanent tokens | `AuthType`: `bearer` | [`project.json`](../examples/project.json) |
| OAuth2 with a password | `SignInForm` and `RefreshForm` | [`oauth2.json`](../examples/sign-in/oauth2.json) |
| A code by SMS or email | `SendCodePath` and `SendCodeRequest` | [`otp.json`](../examples/sign-in/otp.json) |
| Session cookie | `AuthType`: `cookie` | [`session.json`](../examples/sign-in/session.json) |
| API key | `AuthType`: `api_key`, and `ApiKeyHeader` | [`api_key.json`](../examples/sign-in/api_key.json) |
| Basic Auth | `AuthType`: `basic` | [`basic.json`](../examples/sign-in/basic.json) |

Each one was tried as a real app that signs in to [Auth Test Servers](auth-test-servers.md). Cookies do not work on the web, because a browser does not give them to the app. The generator does not write Authorization Code with PKCE yet. In the new window, the kind is on the page for the token.

## Add a feature or an API call

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/add-feature-dark.png">
  <img src="images/add-feature-light.png" alt="Adding a feature">
</picture>

This works on projects that the generator created. Choose a new or an existing feature, then enter the method, the path and an example response.

- `products/{id}` gives the call an `id` parameter.
- `products?page=1` gives it an optional `page` with the default `1`.
- Request bodies can be JSON, form-urlencoded or multipart.

The tool writes the entity, model, data source, repository, use case, cubit, page and a test, and connects them. It then runs the checks. **Undo the addition** restores every file, also after the tool was closed. A file that you edited since then stops it.

**Show the changes** lists every file with its new and removed lines before anything is written.

A list with parameters such as `page`, `limit`, `q` or `sort` becomes a page that loads more while scrolling, with a search field and a filter sheet. A list without them stays simple.

## Add many requests from a contract

Choose **From an API contract** and open an OpenAPI, Swagger or Postman file. Choose the requests, look at the changes, and add them together. Requests that the app has already, and those for signing in, are not offered again.

Requests that belong together are connected:

| In the contract | In the app |
|---|---|
| `GET /products` and `GET /products/{id}` | The list opens an item |
| `POST /products` | A button for a new item. The list loads again after it |
| `PUT` or `PATCH /products/{id}` | An edit button. The form starts with the values of the item |
| `DELETE /products/{id}` | A delete button that asks first |
| A `multipart` body with a `binary` field | A button that chooses a file, and the progress of the upload |
| An answer that is a PDF, an image or another file | A page that saves the file, with its progress |

The same from the terminal, with [`examples/shop-api.yaml`](../examples/shop-api.yaml):

```powershell
apicontract features examples/shop-api.yaml --app my_shop --out features.json
authgen feature-diff features.json
authgen feature features.json
authgen feature-undo my_shop
```

Contracts work in the new window and in `apicontract`. Both need .NET 10 and are not in the installers yet. A list with a cursor instead of page numbers is not supported, and a download does not work in a browser.

## Command line

`authgen.exe` is in `%LOCALAPPDATA%\Programs\FlutterAuthGen`.

| Command | Result |
|---|---|
| `authgen analyze config.json` | Shows what the tool understood |
| `authgen preview config.json` | Shows the project without creating it |
| `authgen create config.json` | Creates the project |
| `authgen feature-plan config.json` | Shows what a feature would add |
| `authgen feature-diff config.json` | Shows every changed line, in the form of `git diff` |
| `authgen feature config.json` | Adds the feature, or a JSON list of them |
| `authgen feature-undo <project> [--force]` | Takes the last addition back. `--force` also throws away your edits in those files |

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
| `AuthType`, `ApiKeyHeader` | `bearer`, `X-API-Key` | How requests show who sends them |
| `SendCodePath`, `SendCodeRequest` | | The request that sends a code before signing in |
| `RefreshForm` | `false` | Send the refresh form-urlencoded |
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
| `Optional` | | Fields of the request that may stay empty |
| `Choices` | | Values of a filter, such as `{ "sort": ["price", "-price"] }` |
| `Download` | `false` | The answer is a file |

In a `multipart` request, the value `"@file"` is a file that the user chooses.

## Limits

- One architecture: Clean Architecture with Cubit.
- Features cannot be added to projects that were made another way.
