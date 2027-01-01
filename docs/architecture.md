# Architecture

How the toolkit is built, for people who want to change it or to know what runs on their computer. The architecture of the generated apps is in [the generated project](generated-project.md).

## The parts

```mermaid
flowchart TD
    windows[Windows<br>ui/] --> core[core/]
    commands[Commands<br>cli/] --> core
    core --> gen[flutter_auth_gen/src<br>generator and servers]
    core --> sdk[android_sdk_manager/src<br>SDK and JDK]
    gen --> shared[shared/src<br>language, systems]
    sdk --> shared
```

| Folder | What is in it |
|---|---|
| `flutter_auth_gen/src` | The generator: `Engine.cs` creates projects, `Features.cs` adds to them. The servers: `AuthServer.cs`, `CustomApi.cs`, `Records.cs`, `Scenario.cs`, `Live.cs`, `OpenIdConnect.cs` |
| `flutter_auth_gen/templates`, `feature_templates` | The Flutter code of a new project and of a new feature |
| `android_sdk_manager/src` | Packages, licenses, downloads and JDKs |
| `core/contract` | Reads, writes and compares contracts |
| `core/doctor` | Project Doctor. `versions.txt` has the official tables with their source and date |
| `core/environment` | Flutter versions, `adb`, emulators, disk space |
| `core/workspace` | The seven steps |
| `core/mock` | SQLite for the data of the servers |
| `cli` | One small program for each command |
| `ui` | One window for each tool, made with [Avalonia](https://avaloniaui.net), and the shared look in `common` |
| `shared` | Languages, everything that differs between systems, icons and the Windows installer |
| `installer`, `package.ps1` | The three installers |

The engines are written once. A window and its command call the same code, so they give the same result.

### Two ways to build

The files in the `src` folders compile with the C# compiler of .NET Framework, which is part of Windows, and with .NET 10. The first way makes the older windows of version 1.0 and 1.1. They are still built and tested, so that both give the same output, but they are not in the installers since 1.2.0. Everything in the installers is .NET 10.

## The generator

```mermaid
flowchart LR
    json[Example JSON] --> read[Analyzer finds token,<br>user and fields]
    read --> check{Settings<br>possible?}
    check -->|no| stop([Reason, nothing<br>written])
    check -->|yes| create[flutter create<br>pub add]
    create --> render[Templates]
    render --> style[Bloc or Riverpod<br>from Cubit]
    style --> tests[format, analyze,<br>test]
    tests --> done([Project])
```

- Templates are Dart files with `{{values}}` and `//#if` lines.
- Pages are written once, for Cubit, and turned into pages for Bloc or Riverpod. The classes that hold the state have a template for each.
- All input errors are found before the disk is touched.
- A feature is a plan first: a list of new and changed files. `feature-diff` shows it, and `feature` writes it. A copy of every changed file is kept for the undo.

## The test servers

```mermaid
flowchart TD
    request([Request]) --> scenario{Scenario step<br>fits?}
    scenario -->|answer, timeout| out([Answer])
    scenario -->|no, or only expire| api{Your endpoint?}
    api -->|yes| rules[Sign-in, rules,<br>check, status]
    api -->|no| oidc{Browser sign-in,<br>live or docs?}
    oidc -->|no| data{Data path?}
    data -->|yes| roles[Sign-in, permission,<br>list or item]
    data -->|no| auth[Login, refresh, logout,<br>me, or 200]
    rules --> record[Hide secrets,<br>log, monitor]
    oidc -->|yes| record
    roles --> record
    auth --> record
    record --> out
```

- The HTTP server is part of the program and uses no web framework.
- Accounts and sessions are in memory. JWTs are signed with a key that is made at each start, so old tokens are worthless after a restart.
- Tokens of one sign-in form a family. A refresh token that is used twice ends the family.
- Secrets are hidden before a request is kept, so nothing that shows or saves it can leak them.
- Without `--lan`, only this computer can connect.

## Contracts

OpenAPI, Swagger, Postman and the project files of the servers are read into one form. Everything else works with that form: endpoints for the servers, features for an app, other formats, and comparisons. Parts that are not understood become notes for the user.

A comparison has a direction. The app sends requests and reads answers, so a new required field breaks a request, and a missing field breaks an answer.

## Project Doctor

It reads the files of the project as text and never runs Gradle. Then it reads the limits from the Flutter version itself, and the rest from `versions.txt`. A version that is in no table is Unknown.

Writing is done by one class for the whole toolkit. It changes only versions that are plain text, keeps the bytes around them, saves a copy first, and refuses when the file changed after it was shown.

## Files on your computer

| Folder on Windows | What is in it |
|---|---|
| `%APPDATA%\FlutterDevToolkit` | The language |
| `%APPDATA%\FlutterAuthGen` | The theme, and settings and saved forms of the generator and the servers |
| `%LOCALAPPDATA%\FlutterDevToolkit` | Profiles, copies for undo, and results of workspaces |
| `%LOCALAPPDATA%\FlutterSdkManager` | SDK settings, JDKs, the list of packages |

On Linux and macOS, they are in the usual folders for settings and data of your account.

## Connections to the internet

There is no telemetry and no account. These connections are made only for what you do:

| When | Where |
|---|---|
| Installing packages or a JDK | `dl.google.com`, `api.adoptium.net` and the addresses it gives |
| Checking a project | Flutter's list of releases, at most once a day |
| Downloading or finding a Flutter version | `github.com/flutter/flutter`. Only a version number is sent |
| Making an app | `pub.dev`, by Flutter |
| Opening `/swagger` or `/scalar` of a test server | `cdn.jsdelivr.net`, by your browser |
| Comparing with a backend | The address that you give |

## Building and releasing

```mermaid
flowchart LR
    push[Push or<br>pull request] --> net[Build and test<br>Windows, Linux, macOS]
    push --> old[Older windows<br>Windows]
    push --> docker[Docker image<br>sign in and ask]
    net --> pack[Installer: install,<br>start, remove]
    pack --> tag{Tag v*?}
    old --> tag
    docker --> tag
    tag -->|yes| release([Release with<br>checksums])
```

Each installer is made and tried on its own system. A release is published only when all jobs pass, and has exactly three installers and `SHA256SUMS.txt`. How to do it is in [contributing](../CONTRIBUTING.md).

## This website

The guides are Markdown in `docs`. `site/build.pl` makes the website from them with Perl alone, which comes with Git for Windows. It draws the diagrams, colours the code, makes the search, and stops when a link or a heading does not exist.
