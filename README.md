<p align="center"><img src="docs/images/banner.png" alt="Flutter Dev Toolkit: set up Android, generate the app with working auth, and test it against a local backend"></p>

<div align="center">

[![Build](https://github.com/Mohammad657/flutter-dev-toolkit/actions/workflows/build.yml/badge.svg)](https://github.com/Mohammad657/flutter-dev-toolkit/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/Mohammad657/flutter-dev-toolkit?color=1560c4)](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-0e7a55)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-444c56)

**[Website](https://mohammad657.github.io/flutter-dev-toolkit/)** &nbsp;·&nbsp; **[Download](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest)** &nbsp;·&nbsp; **[Documentation](docs/README.md)** &nbsp;·&nbsp; **[العربية](README.ar.md)** &nbsp;·&nbsp; **[Report a bug](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose)**

</div>

Flutter Dev Toolkit is a set of three free Windows apps that take you from an empty computer to a Flutter app with tested sign-in. Paste an example of your API and get a complete project. Then run a local backend that expires tokens when you tell it to.

## See a token refresh happen

![A token expires, the next request returns 401, the refresh returns a new token and the request succeeds](docs/images/token-refresh.gif)

The access token lives for six seconds. The next request gets `401`, `/auth/refresh` returns a new token, and the request works again. No backend, no waiting for an hour.

## The tools

### <img src="docs/images/icon-auth.png" width="28" align="top" alt=""> Flutter Auth Generator

Paste a sign-in request and its response. The generator finds the tokens, the user and the form fields, and writes a project that passes `flutter analyze` and its own tests.

- **Complete sign-in:** sign-in, sign-up, sign-out and a restored session
- **Token refresh done right:** one refresh for all waiting requests, then each one is repeated
- **Clean Architecture:** Dio, Cubit, `get_it`, `go_router` and secure storage
- **Grows with the app:** add a feature or an API call later, from the model to the page and its test

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/add-feature-dark.png">
  <img src="docs/images/add-feature-light.png" alt="Adding a feature to a project from an example response">
</picture>

[Read the guide](docs/auth-generator.md)

### <img src="docs/images/icon-server.png" width="28" align="top" alt=""> Auth Test Servers

One click starts a local backend for JWT, OAuth2, OTP, sessions, API keys or Basic auth.

- **Control the token:** set its life in seconds, minutes or hours, or expire it now
- **Create any endpoint:** your path, request, status, response and delay
- **Switch to an error in one click:** change `200` to `500` while the app runs
- **Try it in the browser:** Swagger and Scalar pages for every server

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/custom-apis-dark.png">
  <img src="docs/images/custom-apis-light.png" alt="Custom endpoints, each with its own status">
</picture>

[Read the guide](docs/auth-test-servers.md)

### <img src="docs/images/icon-sdk.png" width="28" align="top" alt=""> Android SDK Manager

Everything `flutter doctor` asks for on Android, without installing Android Studio.

- **Guided setup:** JDK, command-line tools, licenses, packages, and the connection to Flutter
- **The right versions:** recommendations come from your installed Flutter
- **Safe downloads:** official sources, verified checksums, and interrupted downloads that continue

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/sdk-manager-dark.png">
  <img src="docs/images/sdk-manager-light.png" alt="Recommended Android packages">
</picture>

[Read the guide](docs/android-sdk-manager.md)

## Get started

1. Download the installer for your system from the [latest release](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest). Each one has all the tools.

   | System | File |
   |---|---|
   | Windows 10 or 11, 64-bit | `FlutterDevToolkit-Setup.exe` |
   | Ubuntu 22.04, Debian 12 or newer, x64 | `FlutterDevToolkit-linux-x64.deb` |
   | macOS 14 or newer with Apple silicon | `FlutterDevToolkit-macos-arm64.pkg` |

2. Run it. On Windows it installs for your account only, needs no administrator rights, and takes the place of the two older tools. On Linux use `sudo apt install ./FlutterDevToolkit-linux-x64.deb`.
3. Follow the [quick start](docs/quick-start.md) to build an app and see its token refresh.

The generator also needs Flutter and Git. The packages for Linux and macOS are tested on GitHub only.

> [!NOTE]
> The windows are in English and Arabic. The generated code, command line options and documentation are in English. The installers are not digitally signed, so SmartScreen may show a warning: see [how to check a download](docs/troubleshooting.md#windows-shows-a-smartscreen-warning).

## Use it from the command line

Everything in the generator and the servers also works from scripts and coding agents:

```powershell
authgen create project.json              # a new project
authgen feature feature.json             # a new feature or API call
authserver jwt_refresh server.json       # a local backend
```

Ready-made files are in [`examples`](examples).

## Documentation

| | |
|---|---|
| [Quick start](docs/quick-start.md) | From installation to a refreshed token |
| [Flutter Auth Generator](docs/auth-generator.md) | What it writes, adding features, all options |
| [Auth Test Servers](docs/auth-test-servers.md) | Kinds of auth, token life, your own endpoints |
| [Android SDK Manager](docs/android-sdk-manager.md) | Setup, packages, JDK, what it changes |
| [Workspace](docs/workspace.md) | From an API contract to a tested app in seven steps |
| [Flutter Environment Manager](docs/environment-manager.md) | Flutter versions, phones, emulators, disk space |
| [Project Doctor](docs/project-doctor.md) | Check whether a project fits your computer |
| [API contracts](docs/api-contracts.md) | A local backend from OpenAPI or Postman |
| [Troubleshooting](docs/troubleshooting.md) | Common problems and their fixes |

## Contributing

Bug reports, ideas and pull requests are welcome in English or Arabic. The whole project builds with one script and nothing to install:

```powershell
git clone https://github.com/Mohammad657/flutter-dev-toolkit.git
cd flutter-dev-toolkit
powershell -ExecutionPolicy Bypass -File build.ps1
```

Start with [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[MIT](LICENSE). The code that the generator writes is yours.

<sub>An independent project, not affiliated with Google. Flutter and Android are trademarks of Google LLC.</sub>
