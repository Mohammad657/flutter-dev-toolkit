# Flutter Auth Generator

Creates a Flutter project with working sign-in from examples of your API, and adds features to it later. You paste a request and its response. The generator finds the tokens, the user and the form fields, and writes a project that passes `flutter analyze` and its own tests.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/generator-sign-in-dark.webp">
  <img src="images/generator-sign-in-light.webp" alt="An example sign-in request and its response in the generator">
</picture>

It has a window with six pages, and the command `authgen` with the same engine.

## What it reads from your examples

| In the example | Becomes |
|---|---|
| Each field of the sign-in request | A field on the page, with a suitable keyboard and validation |
| `access_token`, `token`, `jwt` and similar names, at any depth | The access token |
| `refresh_token` | Automatic refresh |
| `user`, `profile`, `account` and similar | The user entity and model |
| A value that starts with `=`, such as `"device": "=mobile"` | A constant that is sent but not shown |

Use invented values. Only the names and types matter. When a name is unusual, tell the tool where the value is, for example `data.my_token`: on **Token and session** in the window, or with `AccessTokenPath`, `RefreshTokenPath` and `UserPath`.

## Kinds of sign-in

| Kind | Settings | Example |
|---|---|---|
| JWT, with or without refresh, and permanent tokens | `AuthType`: `bearer` | [`project.json`](../examples/project.json) |
| OAuth2 with a password | `SignInForm` and `RefreshForm` | [`oauth2.json`](../examples/sign-in/oauth2.json) |
| A browser: OAuth2 or OpenID Connect with PKCE | `AuthorizePath` and `ClientId` | [`pkce.json`](../examples/sign-in/pkce.json) |
| A code by SMS or email | `SendCodePath` and `SendCodeRequest` | [`otp.json`](../examples/sign-in/otp.json) |
| Session cookie | `AuthType`: `cookie` | [`session.json`](../examples/sign-in/session.json) |
| API key | `AuthType`: `api_key`, and `ApiKeyHeader` | [`api_key.json`](../examples/sign-in/api_key.json) |
| Basic Auth | `AuthType`: `basic` | [`basic.json`](../examples/sign-in/basic.json) |

Each one was tried on Windows as a real app that signs in to [Auth Test Servers](auth-test-servers.md). In the window, the kind is on the page **Token and session**.

Some things do not go together, and the tool says so before it writes anything:

- Only Bearer tokens can be refreshed.
- A session cookie does not work on the web, because a browser does not give it to the app.
- Sign-in with a browser is for Android and iOS, and has no page for new accounts. That page is at the server.
- Basic Auth needs a field for the user and one for the password.

### Sign-in with a browser

The user types the password on the page of the server, and the app never sees it. `SignInPath` is then the address of the tokens, and `SignInRequest` is not needed.

Register the address to come back to at the server. It is made from the name of the app, such as `com.example.my-app://signin`, or is your `RedirectUri`. An `https` address is refused, because it needs files on your website.

The app does not read the ID token, so show the user with a request of your own, such as `userinfo`. After signing out, the browser can still know the user. iOS was not tried.

## Structure of the app

The architecture is always Clean Architecture. These parts can be chosen, and the features that you add later follow the same choice:

| Key | Values | Meaning |
|---|---|---|
| `State` | `cubit`, `bloc`, `riverpod` | How pages get their state |
| `Models` | `plain`, `json_serializable`, `freezed` | Models of the features. The two others run `build_runner`. The models for signing in stay plain |
| `Offline` | `true`, `false` | [Offline use](generated-project.md#offline-use) |
| `DevUrl`, `StagingUrl` | An address | [Flavors](generated-project.md#flavors). `BaseUrl` is then the one of `prod` |

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/generator-structure-dark.webp">
  <img src="images/generator-structure-light.webp" alt="Riverpod, Freezed, offline use and three environments are chosen">
</picture>

## Create a project

In the window, go through the pages and choose **Create project** on **Review and create**. **Preview the code only** writes `lib` and `test` without Flutter, to read the code first.

In the terminal:

```powershell
authgen analyze project.json     # what the tool understood
authgen preview project.json     # the code, without running Flutter
authgen create project.json      # the whole project, analyzed and tested
```

`analyze` of the [example file](../examples/project.json) gives:

```text
Token: access_token, not a JWT in the example
Refresh token: refresh_token
User details: user
Sign-in fields: email, password
Session: the token is refreshed automatically
```

`create` runs `flutter create`, adds the newest compatible packages, writes the code, and runs `flutter analyze` and `flutter test`. The exit code is `0` only when both pass. It never writes into a folder that is not empty.

## Saved settings and your own templates

**Saved settings.** The window keeps all pages under a name, for the next project. The files are in the folder of your settings and contain your examples, so use invented values.

**Your own templates.** Write the templates to a folder, change some of them, and delete the others. The ones that you deleted come from the program:

```powershell
authgen templates my-templates
authgen create project.json --templates my-templates
```

The folder can also be chosen in the window. A mistake in a template is reported with its name.

## Limits

- One architecture: Clean Architecture with `dio`, `get_it` and `go_router`.
- GetX and Provider are not written.
- Features can be added to a project that was made another way only when it has the [same structure](add-features.md#a-project-that-was-made-another-way).
- Apps are for Android, iOS, web and Windows. `macos` and `linux` cannot be chosen.

## Related

- [The generated project](generated-project.md): its folders, the refresh, flavors, offline use and tests
- [Add features to an app](add-features.md)
- [All options](generator-options.md)
- [Generate an app with sign-in](tutorials/generate-an-app.md), step by step
