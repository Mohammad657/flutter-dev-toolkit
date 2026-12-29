# Flutter Dev Toolkit

[العربية](README.ar.md)

Three small Windows tools for Flutter developers: prepare Android, generate an app with working authentication, and test it against a local backend. The windows are in Arabic, and the generated code and the command line options are in English.

| Tool | What it does |
|---|---|
| **Flutter Auth Generator** | Creates a Flutter project with Clean Architecture, Dio and complete sign-in from examples of your API. Later it adds features and API calls to the project. |
| **Auth Test Servers** | Runs a local backend for eight kinds of authentication, plus your own endpoints with any status and response. |
| **Android SDK Manager** | Installs the Android SDK and a JDK from the official sources and connects them to Flutter. |

![Flutter Auth Generator, sign-in page](docs/images/auth-generator.png)

## Install

Download from [Releases](../../releases/latest):

- `FlutterAuthGen-Setup.exe`: Flutter Auth Generator and Auth Test Servers
- `AndroidSdkManager-Setup.exe`: Android SDK Manager

They install for your account only and need no administrator rights. Silent install: `/silent`, with `/nodesktop` and `/dir="C:\folder"` if you want them.

Requirements: 64-bit Windows 10 or 11 with .NET Framework 4.8. The generator also needs Flutter and Git.

The installers are not digitally signed, so SmartScreen may show a warning. Compare the file with `SHA256SUMS.txt` in the release, or build it yourself:

```powershell
Get-FileHash .\FlutterAuthGen-Setup.exe
```

## Flutter Auth Generator

Paste an example request and response of your sign-in API. The tool finds the tokens, the user and the form fields, then writes the project:

- Layers for data, domain and presentation, with Cubit, `get_it` and `go_router`
- Sign-in, optional sign-up, sign-out and a restored session
- A Dio interceptor that adds the token, refreshes it once for all waiting requests and repeats them
- Tokens in `flutter_secure_storage`, readable error messages, and tests

**Add a feature or an API call** works on projects that the tool created. Give it a method, a path such as `products/{id}` and an example response. It writes the model, data source, repository, use case, cubit, page and test, runs the checks, and can undo the change.

Command line, with files from [`examples`](examples). The programs are in `%LOCALAPPDATA%\Programs\FlutterAuthGen`:

```powershell
authgen analyze examples\project.json       # what the tool understood
authgen create examples\project.json        # create the project
authgen feature-plan examples\feature.json  # show what would be added
authgen feature examples\feature.json       # add it
```

All keys are the fields of `GenConfig` in [Engine.cs](flutter_auth_gen/src/Engine.cs) and `FeatureConfig` in [Features.cs](flutter_auth_gen/src/Features.cs).

## Auth Test Servers

![Auth Test Servers with a running server](docs/images/auth-servers.png)

| Kind | Sent by the app |
|---|---|
| `jwt_refresh` | Bearer token that expires, and a refresh token that changes each time |
| `jwt` | Bearer token that expires, without refresh |
| `permanent` | Bearer token that does not expire |
| `oauth2` | OAuth2 password grant, form-urlencoded |
| `otp` | Code to a phone number, then a JWT |
| `session` | Session cookie |
| `api_key` | `X-API-Key` header |
| `basic` | HTTP Basic |

- **Token life:** choose seconds, minutes or hours, also while the server runs. A countdown shows when the last token ends, and one button expires all tokens to test the refresh.
- **Your own APIs:** choose method, path, request, status, response, protection and delay. Each status keeps its own response, so you can switch from 200 to 500 while the app runs.
- **Request check:** if you give an example request, missing fields and wrong types get a 422.
- **Values from the request:** `{{title}}` or `{{id}}` in a response is replaced with what the app sent.
- **Docs:** every server has `/swagger`, `/scalar` and `/openapi.json`. The two pages load their files from cdn.jsdelivr.net.

From the Android emulator, use `http://10.0.2.2:<port>/`.

```powershell
authserver                                   # list the kinds
authserver jwt_refresh examples\server.json
```

> [!WARNING]
> These servers are for testing only. Accounts are kept in memory and passwords are not hashed. The server listens on your computer only, unless you turn on network access.

## Android SDK Manager

![Android SDK Manager, recommended packages](docs/images/sdk-manager.png)

- Guides you through the JDK, command-line tools, licenses, packages and the connection to Flutter
- Recommends versions by reading your installed Flutter
- Searches, installs, updates and removes every package in the official repository
- Verifies the checksum of each download and continues interrupted ones
- Installs Temurin JDK 17, 21 or 25, and sets `JAVA_HOME` or the Flutter JDK only when you ask
- Shows each Android license and never accepts one for you

Packages come from `dl.google.com` and JDKs from Eclipse Adoptium. Nothing from Google or Adoptium is included in this repository.

## Privacy

The tools have no telemetry and no accounts. Settings stay in `%APPDATA%\FlutterAuthGen` and `%LOCALAPPDATA%\FlutterSdkManager`. Use invented values in example requests: they are saved in those settings.

## Build

You need only Windows. The build uses the C# compiler that is part of .NET Framework.

```powershell
git clone <repository address>
cd flutter-dev-toolkit
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File test.ps1
```

The programs are written to the `dist` folder of each project. `test.ps1 -Gui` also clicks through the real windows.

```text
flutter_auth_gen/      generator, test servers, Flutter templates, tests
android_sdk_manager/   SDK manager and tests
shared/                theme, icons, installer, build functions
examples/              files for the command line tools
```

See [CONTRIBUTING.md](CONTRIBUTING.md) to take part and [RELEASE.md](RELEASE.md) for what is in this version.

## License

[MIT](LICENSE). You own the code that the generator writes for you.

This is an independent project. It is not affiliated with Google. Flutter and Android are trademarks of Google LLC.
