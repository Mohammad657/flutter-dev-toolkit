<a name="top"></a>

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/banner-dark.svg">
  <img src="assets/readme/banner-light.svg" alt="Flutter Dev Toolkit. From API contract to tested Flutter app." width="100%">
</picture>
</p>

<div align="center">

**Generate a Flutter app with working sign-in, give it a local backend that fails on cue, and find out why a project does not build.**<br>
Five windows and seven commands in one free installer.

<a href="https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest"><img src="assets/readme/download.svg" alt="Download the toolkit" height="48"></a>

**[Website](https://mohammad657.github.io/flutter-dev-toolkit/)** &nbsp;·&nbsp; **[Documentation](docs/README.md)** &nbsp;·&nbsp; **[Get started](#quick-start)** &nbsp;·&nbsp; **[Report a bug](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose)**

[![Latest release](https://img.shields.io/github/v/release/Mohammad657/flutter-dev-toolkit?label=release&labelColor=14223a&color=1273de)](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest)
[![Build](https://img.shields.io/github/actions/workflow/status/Mohammad657/flutter-dev-toolkit/build.yml?branch=main&label=build&labelColor=14223a)](https://github.com/Mohammad657/flutter-dev-toolkit/actions/workflows/build.yml)
[![Platforms](https://img.shields.io/badge/platforms-Windows%20%7C%20Linux%20%7C%20macOS-1273de?labelColor=14223a)](#download)
[![License: MIT](https://img.shields.io/badge/license-MIT-1273de?labelColor=14223a)](LICENSE)
[![Pull requests welcome](https://img.shields.io/badge/pull_requests-welcome-1273de?labelColor=14223a)](CONTRIBUTING.md)

English &nbsp;|&nbsp; [العربية](README.ar.md)

</div>

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/screenshots/overview-dark.webp">
  <img src="assets/readme/screenshots/overview-light.webp" alt="Three windows of the toolkit: Workspace with its seven steps, the request monitor of Auth Test Servers, and Project Doctor" width="100%">
</picture>
</p>

## Why Flutter Dev Toolkit?

| What slows you down | What the toolkit does |
|---|---|
| The sign-in code is written again for every app, and the token refresh is where it breaks | Writes it from one example request and response, with tests for parallel refreshes and lost connections |
| The backend is not ready, or cannot produce the error that you need to see | Runs a backend on your computer, where you end a token or drop a connection when you choose |
| A project from last year stops in Gradle with a long error | Names the versions that do not fit, with the reason and the official source, and fixes them |
| Building for Android means setting up a JDK, an SDK and licenses | Installs what your Flutter version asks for, without Android Studio |

The generated app is ordinary Flutter code without a package of this toolkit. There is no account and no telemetry.

## Explore the toolkit

| Tool | What it is for | Open it with |
|---|---|---|
| **[Workspace](#workspace)** | The whole way from a contract to the real backend. [Guide](docs/workspace.md) | Window or `workspace` |
| **[Flutter Auth Generator](#auth-generator)** | Apps with sign-in, and new features for them. [Guide](docs/auth-generator.md) | Window or `authgen` |
| **[Auth Test Servers](#auth-test-servers)** | Local backends for sign-in, data and errors. [Guide](docs/auth-test-servers.md) | Window or `authserver` |
| **[API contracts](#api-contracts)** | OpenAPI, Swagger and Postman to a backend or an app. [Guide](docs/api-contracts.md) | Three windows or `apicontract` |
| **[Android SDK Manager](#android-sdk)** | Android packages, licenses and JDKs. [Guide](docs/android-sdk-manager.md) | Window or `androidsdk` |
| **[Flutter Environment Manager](#environment-manager)** | Flutter versions, devices and disk space. [Guide](docs/environment-manager.md) | Same window or `flutterenv` |
| **[Project Doctor](#project-doctor)** | Versions that do not work together. [Guide](docs/project-doctor.md) | Window or `projectdoctor` |

Every tool works alone, on Windows, Linux and macOS, in English and Arabic.

## How it works

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/workflow-dark.svg">
  <img src="assets/readme/workflow-light.svg" alt="An API contract becomes a local test server and a Flutter app. Project Doctor checks the app, the tests connect both, and after a comparison the app moves to the real backend." width="100%">
</picture>
</p>

One contract makes both the backend and the app, so they agree from the first run. The address of the real backend goes into the app only after its answers were compared with the contract.

## Quick start

You need [the toolkit](#download), [Flutter](https://docs.flutter.dev/install) and Git.

**1.** On Windows, add the commands to this terminal. On Linux and macOS they are ready, and `workspace` is called `flutter-workspace`.

```powershell
$env:Path += ";$env:LOCALAPPDATA\Programs\FlutterDevToolkit"
```

**2.** Take your OpenAPI, Swagger or Postman file, or [`shop-api.yaml`](examples/shop-api.yaml) from this repository, and run:

```powershell
workspace new shop
cd shop
workspace contract ../shop-api.yaml
workspace server                       # a local backend with its data
workspace app my_shop                  # a Flutter app with every feature
workspace test                         # signs in and reads every list
```

**3.** Start the backend with `workspace start`. Then open the app from a second terminal:

```powershell
cd shop/my_shop
flutter run --flavor dev
```

Prefer windows, or have no contract? The [quick start guide](docs/quick-start.md) makes an app in about ten minutes without the terminal.

## The tools

<a name="workspace"></a>

### <img src="docs/images/icon-workspace.png" alt="" width="26" align="top"> Workspace

Seven steps that lead from a contract to an app on its real backend.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/screenshots/workspace-dark.webp">
  <img src="assets/readme/screenshots/workspace-light.webp" alt="The Workspace window asks for the name, state management and models of the new app" width="100%">
</picture>
</p>

- Reads OpenAPI, Swagger and Postman, and makes a feature for each part of the contract
- Keeps everything in one `workspace.json`, without tokens, that belongs into Git
- Shows what is new when the contract changes, and adds only that to the server and the app
- Refuses to switch to the real backend while a difference can break the app

```powershell
workspace backend https://api.example.com --token-env SHOP_TOKEN    # sends only GET
workspace switch                                                    # shows the change first
```

**[Guide](docs/workspace.md)** &nbsp;·&nbsp; [Move to the real backend](docs/tutorials/move-to-the-real-backend.md)

<a name="auth-generator"></a>

### <img src="docs/images/icon-auth.png" alt="" width="26" align="top"> Flutter Auth Generator

Writes a Flutter project with complete sign-in from examples of your API.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/screenshots/generator-dark.webp">
  <img src="assets/readme/screenshots/generator-light.webp" alt="An example sign-in request and its response. The generator finds the token, the user and the form fields in them" width="100%">
</picture>
</p>

| Part of the app | What you can choose |
|---|---|
| Sign-in | JWT, OAuth2, OpenID Connect with PKCE, a code by SMS or email, session cookie, API key, Basic Auth |
| Session | Automatic refresh, once for all requests that wait. A lost network does not sign the user out |
| Structure | Clean Architecture with Cubit, Bloc or Riverpod, and plain, JSON Serializable or Freezed models |
| Features | Lists with pages, search and filters, forms, uploads, downloads, WebSocket and Server-Sent Events |
| Delivery | Flavors for dev, staging and prod, offline use, and tests |

```powershell
authgen create project.json          # a new app, analyzed and tested
authgen feature-diff feature.json    # every new line, before it is written
authgen feature feature.json         # adds the feature
```

Read a whole generated app in [`examples/shop_app`](examples/shop_app), or try [`project.json`](examples/project.json).

**[Guide](docs/auth-generator.md)** &nbsp;·&nbsp; [The generated project](docs/generated-project.md) &nbsp;·&nbsp; [Add features](docs/add-features.md) &nbsp;·&nbsp; [All settings](docs/generator-options.md)

<a name="auth-test-servers"></a>

### <img src="docs/images/icon-server.png" alt="" width="26" align="top"> Auth Test Servers

Backends on your own computer for eight kinds of sign-in. They work with any app, in Flutter or not.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/screenshots/servers-dark.webp">
  <img src="assets/readme/screenshots/servers-light.webp" alt="The monitor of a test server: a request gets a 401, the token is refreshed, and the request works again" width="100%">
</picture>
</p>

- Ends tokens and sessions with one button, or plays a scenario such as a refused refresh
- Serves your own endpoints with conditions, delays and errors
- Keeps data that really changes, with pages, search, roles and optional SQLite
- Sends live messages over WebSocket and Server-Sent Events
- Describes itself with Swagger and Scalar, and hides tokens and passwords in its log

```powershell
authserver jwt_refresh --scenario refresh_fails    # does your app go back to the sign-in page?
```

<details>
<summary><b>Watch a token end and come back</b></summary>

<br>

<img src="docs/images/token-refresh.webp" alt="The token of a test server ends. The next request gets a 401, the refresh gives a new token, and the request works" width="100%">

This token lives for five seconds. The next request gets a `401`, the refresh gives a new token, and the request works again.

</details>

**[Guide](docs/auth-test-servers.md)** &nbsp;·&nbsp; [Data and live connections](docs/test-server-data.md) &nbsp;·&nbsp; [Your own endpoints](docs/test-server-endpoints.md) &nbsp;·&nbsp; [Docker and CI](docs/automation.md)

<a name="api-contracts"></a>

### <img src="assets/readme/icons/contracts.svg" alt="" width="26" align="top"> API contracts

Reads the description of an API, and turns it into something that runs.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/screenshots/contracts-dark.webp">
  <img src="assets/readme/screenshots/contracts-light.webp" alt="The requests of an OpenAPI file, chosen as features for an app" width="100%">
</picture>
</p>

- Reads OpenAPI 3, Swagger 2 and Postman 2, and converts between them
- Makes endpoints and data for the test servers, or features for an app
- Finds what an app would miss in another version of the contract, or in a running backend

```powershell
apicontract mock shop-api.yaml --project servers.json --data
apicontract compare shop-api.yaml https://api.example.com/openapi.json
```

**[Guide](docs/api-contracts.md)** &nbsp;·&nbsp; [Import OpenAPI](docs/tutorials/import-openapi.md) &nbsp;·&nbsp; [Import Postman](docs/tutorials/import-postman.md)

<a name="android-sdk"></a>

### <img src="docs/images/icon-sdk.png" alt="" width="26" align="top"> Android SDK Manager

Everything `flutter doctor` asks for on Android, without installing Android Studio.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/screenshots/android-dark.webp">
  <img src="assets/readme/screenshots/android-light.webp" alt="Packages that the installed Flutter needs, with every version of the Android platform" width="100%">
</picture>
</p>

- Reads the recommended versions from the Flutter that you have
- Installs Temurin JDK 17, 21 or 25, and every package of the official repository
- Shows each license in full. You decide, and can take it back
- Checks every download, and goes on with one that was stopped

```powershell
androidsdk status
androidsdk install "platforms;android-36" platform-tools
androidsdk jdk 21
```

**[Guide](docs/android-sdk-manager.md)** &nbsp;·&nbsp; [Set up a computer for Flutter](docs/tutorials/set-up-flutter.md)

<a name="environment-manager"></a>

### <img src="docs/images/icon-sdk.png" alt="" width="26" align="top"> Flutter Environment Manager

Flutter versions, phones, emulators and disk space, in the same window as the Android SDK.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/screenshots/environment-dark.webp">
  <img src="assets/readme/screenshots/environment-light.webp" alt="A phone that is ready, one that waits for permission, pairing without a cable, and an emulator" width="100%">
</picture>
</p>

- Keeps several Flutter versions beside each other, in the folder that FVM uses
- Starts and creates emulators, connects phones, and reads Logcat
- Measures what Gradle, Pub and Android keep, and protects what your projects need
- Moves a setup to another computer with one file

```powershell
flutterenv install 3.35.0
flutterenv use 3.35.0 --project my_shop --yes
flutterenv space                                 # deletes nothing
```

**[Guide](docs/environment-manager.md)**

<a name="project-doctor"></a>

### <img src="docs/images/icon-doctor.png" alt="" width="26" align="top"> Project Doctor

Compares a project with your computer before the build fails. The check changes nothing.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/screenshots/doctor-dark.webp">
  <img src="assets/readme/screenshots/doctor-light.webp" alt="Project Doctor explains that Gradle is too old and that the JDK is too new, with a fix for each" width="100%">
</picture>
</p>

- Compares Flutter, Dart, Gradle, Android Gradle Plugin, Kotlin, the JDK and the Android SDK
- Gives the reason, a fix and the official page for each problem
- Fixes the files of the project after showing each line, and can undo it
- Or leaves the files alone, and gives this one project its own Flutter and JDK

```powershell
projectdoctor old_app --problems
projectdoctor fix old_app                  # new versions in its files
projectdoctor fix old_app --environment    # other tools for this project only
```

**[Guide](docs/project-doctor.md)** &nbsp;·&nbsp; [Diagnose a project](docs/tutorials/diagnose-a-project.md)

<a name="command-line"></a>

### <img src="assets/readme/icons/cli.svg" alt="" width="26" align="top"> Command line

The seven commands use the same engines as the windows, so they also work in scripts, in CI and for coding agents.

```powershell
$env:FDT_LANG = 'en'                                # messages in English
projectdoctor my_shop --json                        # a result for programs
authserver --project servers.json --requests log.jsonl
apicontract check shop-api.yaml --url http://localhost:8002 --token-env SHOP_TOKEN
```

- Commands that change or delete something show it first, and need `--yes` in a script.
- Exit code `0` means done, `1` failed, `2` wrong usage, and `3` that there is something to look at.
- Tokens are read from variables and are never shown.

**[All commands and options](docs/cli.md)** &nbsp;·&nbsp; [A whole script](docs/tutorials/automate-with-the-cli.md)

## A real case: the token ends while the app is open

The hardest part of sign-in is hard to see with a real backend. Here it takes one command. This is the output of a real run:

```console
$ authserver jwt_refresh --scenario token_expires
...
POST /auth/login -> 200
Scenario: expire  GET /me  (the scenario has ended)
GET /me -> 401  Token expired
POST /auth/refresh -> 200
GET /me -> 200
```

1. **Point your app at the server.** Use `http://10.0.2.2:8001/` in an Android emulator, and `http://localhost:8001/` on the same computer.
2. **Sign in** with `user@example.com` and `secret123`, then open any page that sends a request.
3. **Read the log.** One `401`, one refresh, and the same request again. The user should notice nothing.
4. **Make it harder.** `parallel` ends the token for three requests together, `refresh_fails` refuses the refresh, and `refresh_offline` cuts the connection during it.
5. **Move on.** When the real backend is there, `workspace backend` compares it with your contract, and `workspace switch` changes the address.

An app of the generator passes these cases, and brings the tests for them. More in [expired tokens](docs/tutorials/expired-tokens.md) and [a refresh that fails](docs/tutorials/failed-refresh.md).

<a name="download"></a>

## Download and install

| System | Needs | File | Channel |
|---|---|---|---|
| **Windows** | Windows 10 or 11, x64 | [FlutterDevToolkit-Setup.exe](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-Setup.exe) | Stable |
| **Linux** | Ubuntu 22.04, Debian 12 or newer, x64 | [FlutterDevToolkit-linux-x64.deb](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-linux-x64.deb) | Stable |
| **macOS** | macOS 14 or newer, Apple silicon | [FlutterDevToolkit-macos-arm64.pkg](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-macos-arm64.pkg) | Stable |

The links always give the latest release. Each installer has all tools and its own .NET. On Windows it needs no administrator. On the other systems:

```bash
sudo apt install ./FlutterDevToolkit-linux-x64.deb                   # Linux
sudo installer -pkg FlutterDevToolkit-macos-arm64.pkg -target /      # macOS
```

> [!IMPORTANT]
> The installers are not digitally signed, so Windows and macOS may show a warning. Compare the file with [SHA256SUMS.txt](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/SHA256SUMS.txt) before you open it.

<details>
<summary><b>Check the file</b></summary>

<br>

```powershell
Get-FileHash .\FlutterDevToolkit-Setup.exe -Algorithm SHA256         # Windows
```

```bash
sha256sum FlutterDevToolkit-linux-x64.deb                            # Linux
shasum -a 256 FlutterDevToolkit-macos-arm64.pkg                      # macOS
```

</details>

<details>
<summary><b>What was tried, and where</b></summary>

<br>

There is no separate preview of the toolkit. All three packages belong to the same stable release, but they were not tried equally:

| | Windows | Linux | macOS |
|---|---|---|---|
| Windows and commands | A real computer, and GitHub | GitHub only | GitHub only |
| Making real apps | Twenty kinds of apps | Not tried yet | Not tried yet |

Builds for iOS, phones without a cable and a production backend were not tried either. [Platforms and status](docs/platforms.md) has the whole list.

</details>

More about installing, updating and removing is in the [installation guide](docs/installation.md).

## Architecture

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/architecture-dark.svg">
  <img src="assets/readme/architecture-light.svg" alt="Five windows and seven commands call the same engines, which share one layer for languages and systems and run on .NET 10" width="100%">
</picture>
</p>

A window and its command call the same code, so they give the same result. The engines never ask for a system directly: everything that differs between Windows, Linux and macOS is in one place.

<details>
<summary><b>Decisions worth knowing</b></summary>

<br>

- **A plan before a change.** The generator makes a list of new and changed files first. That list is what you see, what is written, and what the undo takes back.
- **One form for contracts.** OpenAPI, Swagger and Postman are read into the same form, so each output works with each input. Parts that are not understood are listed, never dropped in silence.
- **No guessing in Project Doctor.** It reads Gradle files as text, takes limits from your Flutter version and from official tables, and says "Unknown" for the rest.
- **A small server.** The test servers use no web framework. Secrets are hidden before a request is kept, and only this computer can connect unless you allow others.

[Architecture](docs/architecture.md) has the details, and every connection to the internet that the tools make.

</details>

<details>
<summary><b>Technology</b></summary>

<br>

| Part | Made with |
|---|---|
| Engines and commands | C# on .NET 10, YamlDotNet for YAML, SQLite for the data of the servers |
| Windows | [Avalonia](https://avaloniaui.net) |
| Generated apps | Dart and Flutter with Dio, `get_it`, `go_router` and `flutter_secure_storage`. Cubit, Bloc or Riverpod for state, Freezed or JSON Serializable if you choose them |
| Installers and tests | PowerShell and GitHub Actions, on all three systems |
| Website | Markdown and Perl, without a framework |

</details>

## Documentation

| Section | Pages |
|---|---|
| **Getting started** | [Overview](docs/README.md) · [Installation](docs/installation.md) · [Quick start](docs/quick-start.md) · [Platforms and status](docs/platforms.md) |
| **Tool guides** | [Workspace](docs/workspace.md) · [Generator](docs/auth-generator.md) · [Test servers](docs/auth-test-servers.md) · [Contracts](docs/api-contracts.md) · [Android SDK](docs/android-sdk-manager.md) · [Environment](docs/environment-manager.md) · [Project Doctor](docs/project-doctor.md) |
| **Tutorials** | [All twelve](docs/tutorials/README.md) · [Generate an app](docs/tutorials/generate-an-app.md) · [Features from a contract](docs/tutorials/features-from-a-contract.md) · [Mock backend](docs/tutorials/mock-backend.md) |
| **Reference** | [Command line](docs/cli.md) · [Generator settings](docs/generator-options.md) · [Server settings](docs/server-options.md) |
| **Architecture** | [The toolkit](docs/architecture.md) · [The generated project](docs/generated-project.md) |
| **Help** | [Troubleshooting](docs/troubleshooting.md) · [Questions](docs/faq.md) · [Support](SUPPORT.md) |
| **Development** | [Contributing](CONTRIBUTING.md) · [CI, Docker and agents](docs/automation.md) · [Changelog](CHANGELOG.md) |

The [website](https://mohammad657.github.io/flutter-dev-toolkit/) has the same guides with a search, and a [playground](https://mohammad657.github.io/flutter-dev-toolkit/docs/playground.html) that runs in your browser.

## Build from source

You need Git and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). On Linux and macOS you also need PowerShell 7.

```powershell
git clone https://github.com/Mohammad657/flutter-dev-toolkit.git
cd flutter-dev-toolkit
```

| To | Windows | Linux and macOS |
|---|---|---|
| Build and test everything | `powershell -ExecutionPolicy Bypass -File test-net.ps1` | `pwsh test-net.ps1` |
| Make the installer in `dist` | `powershell -ExecutionPolicy Bypass -File package.ps1` | `pwsh package.ps1` |

The programs are written to `artifacts/bin`. [CONTRIBUTING.md](CONTRIBUTING.md#build-and-test) explains the other scripts, such as the one that makes twenty real apps and signs in with each.

## FAQ

<details>
<summary><b>Which systems are supported?</b></summary>

<br>

Windows 10 and 11 on x64, Ubuntu 22.04 and Debian 12 or newer on x64, and macOS 14 or newer with Apple silicon. There is no package for Intel Macs, or for Windows and Linux on ARM.

</details>

<details>
<summary><b>Who owns the generated code?</b></summary>

<br>

You do. Use it in any app. It does not need the toolkit later.

</details>

<details>
<summary><b>Do I need a backend?</b></summary>

<br>

No. The test servers run on your computer. Later you move to your own backend, in any language, as long as it answers the way your contract or example says.

</details>

<details>
<summary><b>Which Flutter version do I need?</b></summary>

<br>

The generator uses the Flutter that you have, and was tried with 3.50.4. It analyzes and tests each new project, so you know at once if another version does not fit. The test servers need no Flutter.

</details>

<details>
<summary><b>Which kinds of sign-in are there?</b></summary>

<br>

The servers offer JWT with and without refresh, permanent tokens, OAuth2, codes, session cookies, API keys and Basic Auth. The `oauth2` server also has sign-in in a browser with PKCE and OpenID Connect. The generator writes apps for each of them.

</details>

<details>
<summary><b>Do I need Android Studio?</b></summary>

<br>

Not for building. The toolkit installs the JDK, the Android packages and emulators. Both can use the same SDK folder if you like it as an editor.

</details>

<details>
<summary><b>What works without the internet?</b></summary>

<br>

The test servers, reading contracts, and `projectdoctor --offline`. Making a new app downloads its packages from pub.dev. Generated apps can work offline too, if you choose it.

</details>

<details>
<summary><b>Is there a preview version?</b></summary>

<br>

No, only stable releases. The previews that you can turn on in the window belong to the Android SDK, and say nothing about the toolkit. Parts of a release that were not tried in every way are listed in [platforms and status](docs/platforms.md).

</details>

## Contributing

Reports, ideas and pull requests are welcome, in English or Arabic. Start with [CONTRIBUTING.md](CONTRIBUTING.md), which shows how to build, test and find your way.

- [Report a bug, suggest something or ask](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose)
- [Open issues](https://github.com/Mohammad657/flutter-dev-toolkit/issues) and [pull requests](https://github.com/Mohammad657/flutter-dev-toolkit/pulls)
- [Code of conduct](CODE_OF_CONDUCT.md)

Found a security problem? Please do not put the details into an issue. [SECURITY.md](SECURITY.md) says what to do.

## License

[MIT](LICENSE). You can use, change and share the toolkit, as long as the license text stays with it. Code that the generator writes for you is yours.

<div align="center">

<br>

<img src="assets/readme/logo.svg" alt="" width="52">

**Flutter Dev Toolkit**

[Website](https://mohammad657.github.io/flutter-dev-toolkit/) &nbsp;·&nbsp; [Documentation](docs/README.md) &nbsp;·&nbsp; [Releases](https://github.com/Mohammad657/flutter-dev-toolkit/releases) &nbsp;·&nbsp; [Changelog](CHANGELOG.md) &nbsp;·&nbsp; [Back to top](#top)

If it saved you an afternoon, a star helps other Flutter developers find it.

<sub>Maintained by <a href="https://github.com/Mohammad657">Mohammad657</a>. An independent project, not affiliated with Google.<br>Flutter and Android are trademarks of Google LLC.</sub>

</div>
