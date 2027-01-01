# Contributing

Thank you for helping. Issues and pull requests are welcome in English or Arabic. Small fixes can go straight to a pull request. For a bigger change, open an issue first, so that nobody works for nothing.

## Set up

You need Git and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Outside Windows you also need PowerShell 7 (`pwsh`). The website needs only Perl, which comes with Git for Windows.

```powershell
git clone https://github.com/Mohammad657/flutter-dev-toolkit.git
cd flutter-dev-toolkit
```

## Build and test

On Windows, both ways to build are tested, and the second compares its results with the first:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File test.ps1
powershell -ExecutionPolicy Bypass -File test-net.ps1
```

On Linux and macOS:

```bash
pwsh test-net.ps1
```

| Script | What it does |
|---|---|
| `build.ps1` | Builds the older Windows programs with the C# compiler of .NET Framework |
| `test.ps1` | Tests them. `-Gui` also clicks through the real windows, so leave the mouse alone |
| `test-net.ps1` | Builds and tests everything on .NET 10. The programs are written to `artifacts/bin`. `-Only "contract"` runs the groups with this name |
| `test-flutter.ps1` | Makes twenty real apps and lets them sign in to the local servers. Needs Flutter, the internet and about five minutes. `-Flutter <path>` names the Flutter. GitHub does not run it yet |
| `package.ps1` | Makes the installer for the system it runs on, in `dist`. `-Test` starts everything in it. `-Install` installs and removes it for real, so use that only on a computer for tests |

The windows in `ui` use [Avalonia](https://avaloniaui.net), and the first build downloads its packages (about 280 MB) from nuget.org. Its build tasks can send usage statistics to its makers. The scripts turn this off. For your own builds, set `AVALONIA_TELEMETRY_OPTOUT=1`.

To build real apps from the window of Project Doctor, each with its own JDK, run `DoctorWindowTests <work folder> --real <project> <JDK>`. It needs Flutter and the Android SDK.

## Find your way around

| Folder | Contents |
|---|---|
| `flutter_auth_gen/src` | `Engine.cs` creates projects, `Features.cs` adds to them, `AuthServer.cs` and `CustomApi.cs` are the servers |
| `flutter_auth_gen/templates` | Flutter code of a new project |
| `flutter_auth_gen/feature_templates` | Flutter code of a new feature |
| `android_sdk_manager/src` | Packages, licenses and JDKs. The logic is separate from the window in `App.cs` |
| `core` | Contracts, Project Doctor, environment and workspace, on .NET 10 |
| `core/doctor/versions.txt` | The official version tables with their source and date |
| `cli` | One small program for each command |
| `ui` | The windows for every system: `workspace`, `generator`, `servers`, `sdk` and `doctor`, with the shared look in `common`. The `tests` folders use them without a screen |
| `shared` | Theme, icons, languages, and `Os.cs` with everything that differs between systems |
| `installer` | What the three installers are made from |
| `docs`, `site` | The guides, and the website that is made from them |
| `examples` | Files for the commands, and a whole app |

The [architecture](docs/architecture.md) explains how the parts work together.

## Rules of the code

- Files in the `src` folders must compile as C# 5: no `$""`, `?.` or `nameof`. Code that only .NET 10 has goes inside `#if NET`. Files in `core`, `cli` and `ui` can use new C#.
- Engines take the names of programs, folders and processes from `Os`. No `.exe`, `\` or registry without `Os.Windows`.
- Write a text for the user in Arabic inside `Lang.T("...")`, or `{c:T '...'}` in a window, and add its English text to `shared/lang/en.txt`. The tests fail without it.
- PowerShell files with Arabic text need UTF-8 with BOM.
- In Arabic text, put `\u200E` before and after code such as `products/{id}`, or it is shown in the wrong order.
- After a change to a template, generate a project and run `flutter analyze` and `flutter test` in it.
- Never accept an Android license in code. The user must read and accept it.

## Documentation

The guides are Markdown in `docs`, with their Arabic twins in `docs/ar`. The list of pages is `site/nav.txt`. Build and look at the website:

```bash
perl site/build.pl
perl site/serve.pl
```

Then open <http://localhost:8080/flutter-dev-toolkit/>. The build stops when a link, a picture or a heading does not exist.

```bash
perl site/check.pl
```

This check finds what is out of date: an option that is not documented, another default than in the code, a missing translation, or a wrong version or file name.

| After a change to | Do this |
|---|---|
| A command or its help | `perl site/sync.pl <folder with the programs>` writes the help into both guides |
| A key of a configuration file | Add it to `docs/generator-options.md` or `docs/server-options.md`, and to the Arabic twin |
| A guide | Change both languages. Code and headings must match |
| A window | Take the pictures again, see `site/shots/Shots.cs` |
| The name or the logo of the website | Change `site/brand.txt`. The guides, the installers and the windows have the name too |
| The look of the website | `site/pictures.html` makes the banner and the glass pictures again |

## Pull requests

Keep a pull request to one change, say what is different for the user, and add a test for it. Never include real tokens, passwords or customer data.

Security problems do not belong into an issue. See [SECURITY.md](SECURITY.md).

## Publish a version

This is for the maintainer.

1. Update `Version` in `installer/setup.txt`, `CHANGELOG.md` with its Arabic twin, and `RELEASE.md`.
2. Run `perl site/check.pl`. It compares these places.
3. Push a tag such as `v1.3.0`.

GitHub Actions builds, tests and publishes the installers of the three systems. The website is published when a change to it arrives on `main`.
