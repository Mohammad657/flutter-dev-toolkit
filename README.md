<p align="center">
  <img src="docs/images/banner.webp" alt="Flutter Dev Toolkit. One file. The whole app.">
</p>

<div align="center">

[![Build](https://github.com/Mohammad657/flutter-dev-toolkit/actions/workflows/build.yml/badge.svg)](https://github.com/Mohammad657/flutter-dev-toolkit/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/Mohammad657/flutter-dev-toolkit?color=1560c4)](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-0e7a55)](LICENSE)

**[Website](https://mohammad657.github.io/flutter-dev-toolkit/)** &nbsp;·&nbsp; **[Download](#install)** &nbsp;·&nbsp; **[Quick start](docs/quick-start.md)** &nbsp;·&nbsp; **[Documentation](docs/README.md)** &nbsp;·&nbsp; **[Tutorials](docs/tutorials/README.md)** &nbsp;·&nbsp; **[العربية](README.ar.md)**

</div>

Flutter Dev Toolkit writes a Flutter app with working sign-in, runs a local backend that fails when you tell it to, and checks whether your computer can build it. Five windows and seven commands, in one free installer for Windows, Linux and macOS.

**Use it when** the backend is not ready yet, when you want to see what your app does with an expired token, or when a project from last year does not build any more.

![The token of a test server ends. The next request gets a 401, the refresh gives a new token, and the request works](docs/images/token-refresh.webp)

<p align="center"><sub>A token that lives for five seconds. The next request gets <code>401</code>, the refresh gives a new token, and the request works again. No backend, and no waiting for an hour.</sub></p>

## The tools

| | Tool | What it does for you | Command |
|---|---|---|---|
| <img src="docs/images/icon-workspace.png" alt="" width="28"> | **[Workspace](docs/workspace.md)** | Goes from an OpenAPI or Postman file to an app that talks to the real backend, in seven steps | `workspace` |
| <img src="docs/images/icon-auth.png" alt="" width="28"> | **[Flutter Auth Generator](docs/auth-generator.md)** | Writes the app from examples of your API: sign-in, token refresh, features and their tests | `authgen` |
| <img src="docs/images/icon-server.png" alt="" width="28"> | **[Auth Test Servers](docs/auth-test-servers.md)** | Gives you eight kinds of sign-in on your computer, with data, roles, errors and broken connections on demand | `authserver` |
| <img src="docs/images/icon-sdk.png" alt="" width="28"> | **[Flutter Environment Manager](docs/environment-manager.md)** | Installs the JDK and Android SDK without Android Studio, and manages Flutter versions, devices and disk space | `androidsdk`, `flutterenv` |
| <img src="docs/images/icon-doctor.png" alt="" width="28"> | **[Project Doctor](docs/project-doctor.md)** | Tells you which versions of Gradle, Kotlin, JDK and Flutter do not work together, and fixes them | `projectdoctor` |
| <img src="docs/images/icon-workspace.png" alt="" width="28"> | **[API contracts](docs/api-contracts.md)** | Turns a contract into a backend or an app, and compares it with the real API | `apicontract` |

### From a contract to an app

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/workspace-dark.webp">
  <img src="docs/images/workspace-light.webp" alt="The Workspace window with seven steps. Contract, test server and app are done">
</picture>

### Every new line, before it is written

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/generator-diff-dark.webp">
  <img src="docs/images/generator-diff-light.webp" alt="The generator shows the lines that it will add to the router">
</picture>

### Why a project does not build

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/doctor-dark.webp">
  <img src="docs/images/doctor-light.webp" alt="Project Doctor explains that Gradle is too old and the JDK too new">
</picture>

## Install

| System | File |
|---|---|
| Windows 10 or 11, 64-bit | [FlutterDevToolkit-Setup.exe](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-Setup.exe) |
| Ubuntu 22.04, Debian 12 or newer, x64 | [FlutterDevToolkit-linux-x64.deb](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-linux-x64.deb) |
| macOS 14 or newer with Apple silicon | [FlutterDevToolkit-macos-arm64.pkg](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-macos-arm64.pkg) |

On Windows it needs no administrator rights. Making apps also needs Flutter and Git. [All about installing](docs/installation.md)

> [!NOTE]
> The installers are not digitally signed, so Windows and macOS may show a warning. [Check your download](docs/installation.md#check-your-download) with the published checksums.

## Quick start

With the windows, follow the [quick start](docs/quick-start.md). In the terminal, this takes [a contract](examples/shop-api.yaml) to a tested app:

```powershell
workspace new shop
cd shop
workspace contract ../shop-api.yaml    # OpenAPI, Swagger or Postman
workspace server                       # a local backend with its data
workspace app my_shop                  # a Flutter app with every feature
workspace test                         # the app signs in and reads every list
```

Each tool also works alone:

```powershell
authserver jwt_refresh --scenario refresh_fails    # how does your app react?
authgen create project.json                        # an app from examples
projectdoctor my_old_app --problems                # what does not fit?
```

On Windows, [add the commands to the `PATH`](docs/installation.md#windows) first. On Linux and macOS, `workspace` is called `flutter-workspace`. More is in the [command line](docs/cli.md) guide.

## What works where

| | Windows | Linux | macOS |
|---|---|---|---|
| All windows and commands | Yes | Yes | Yes |
| Tried on | A real computer and GitHub | GitHub only | GitHub only |
| Making real apps | Tried, 20 kinds | Not tried yet | Not tried yet |

Version 1.2.0 is the current release, and there is no separate preview. Parts that were not tried in every way, such as iOS builds and phones without a cable, are listed in [platforms and status](docs/platforms.md).

<details>
<summary><b>What is in a generated app</b></summary>

- Clean Architecture with Dio, `get_it`, `go_router` and secure storage
- Cubit, Bloc or Riverpod, with plain, JSON Serializable or Freezed models
- JWT, OAuth2, OpenID Connect with PKCE, codes, cookies, API keys and Basic Auth
- One refresh for all requests that wait, and a session that survives a lost network
- Lists with pages, search and filters, forms, uploads, downloads and live messages
- Flavors, offline use, and a test for each request

[`examples/shop_app`](examples/shop_app) is a whole one to read. [The generated project](docs/generated-project.md) explains it.

</details>

<details>
<summary><b>How the toolkit is built</b></summary>

```mermaid
flowchart LR
    windows[Windows<br>ui/] --> core[core/]
    commands[Commands<br>cli/] --> core
    core --> gen[Generator<br>and servers]
    core --> sdk[Android SDK<br>and JDK]
```

A window and its command use the same engine. It is written in C#, runs on .NET 10, and brings its own runtime. There is no telemetry and no account. [Architecture](docs/architecture.md)

</details>

## Contributing

Reports, ideas and pull requests are welcome in English or Arabic. [CONTRIBUTING.md](CONTRIBUTING.md) shows how to build, test and find your way. Questions go to the places in [SUPPORT.md](SUPPORT.md).

Found a security problem? Please do not open an issue. [SECURITY.md](SECURITY.md) says what to do.

## License

[MIT](LICENSE). The code that the generator writes is yours.

<sub>An independent project, not affiliated with Google. Flutter and Android are trademarks of Google LLC.</sub>
