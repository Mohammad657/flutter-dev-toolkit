# Contributing

Thank you for helping. Issues and pull requests are welcome in English or Arabic.

## Build and test

You need only Windows. The build uses the C# compiler that is part of .NET Framework.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File test.ps1
```

The programs are written to the `dist` folder of each tool. If you changed a window, also run `test.ps1 -Gui`. It clicks through the real windows with separate settings, so leave the mouse alone.

### Terminal programs on .NET 10

The same engines also build on .NET 10, as `authgen`, `authserver` and `androidsdk`. `projectdoctor` exists only there. You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). On Windows, run `build.ps1` first, because the test compares the results with those programs.

```powershell
powershell -ExecutionPolicy Bypass -File test-net.ps1
```

The windows in `ui` use [Avalonia](https://avaloniaui.net), and the first build downloads its packages (about 280 MB) from nuget.org. Its build tasks can send usage statistics to its makers. `test-net.ps1` turns this off. For your own builds, set `AVALONIA_TELEMETRY_OPTOUT=1`.

On Linux and macOS, use `pwsh test-net.ps1`. GitHub runs the same tests on all three systems. They do not create a project with a real Flutter or install real Android packages there, and there is no release for these systems yet. The programs are written to `artifacts/bin`. Run `androidsdk help` to see its commands.

After `test-net.ps1`, `test-flutter.ps1 -Flutter <path>` makes twenty real apps, one for each kind of sign-in and each way to build them. It signs in to the local servers with each one, and uses the features of `examples/shop-api.yaml` and `examples/feed-api.yaml`. It needs the internet and takes about five minutes. GitHub does not run it yet.

`package.ps1 -Test` makes the installer for the system it runs on, in `dist`, then starts every program and window in it for a moment. `-Install` also installs and removes it for real, so use that only on a computer for tests. Give programs different names also when upper and lower case do not count, because Windows and macOS see them as the same file.

To build real apps from the window of Project Doctor, each with its own JDK, run `DoctorWindowTests <work folder> --real <project> <JDK> [<project> <JDK>]`. It needs Flutter and the Android SDK, and Gradle may download files.

## Find your way around

| Folder | Contents |
|---|---|
| `flutter_auth_gen/src` | `Engine.cs` creates projects, `Features.cs` adds to them, `AuthServer.cs` and `CustomApi.cs` are the servers |
| `flutter_auth_gen/templates` | Flutter code of a new project |
| `flutter_auth_gen/feature_templates` | Flutter code of a new feature |
| `android_sdk_manager/src` | The logic is separate from the window in `App.cs` |
| `shared` | Theme, icons, installer and build functions |
| `shared/src/Os.cs` | Everything that is different between Windows, Linux and macOS |
| `core`, `cli` | The .NET 10 projects. They use the source files of the tools |
| `ui` | The windows for every system: `doctor` for Project Doctor, `servers` for Auth Test Servers, `generator` for Flutter Auth Generator and `sdk` for Android SDK Manager, with the shared look in `common`. The `tests` folders use them without a screen. Texts are written as `{c:T 'Arabic text'}` |
| `core/doctor` | Project Doctor. `versions.txt` has the official version tables with their source and date |
| `shared/lang` | The English texts. The code has the Arabic ones |
| `docs`, `examples` | Guides, and files for the command line tools |

## Website

The website is built from `site/` and the guides in `docs/`, with Perl only (it comes with Git for Windows). This command writes it to `_site` and checks every local link:

```bash
perl site/build.pl
```

A push to `main` publishes it. Keep the English guide in `docs/` and the Arabic one in `docs/ar/` in step.

## Rules of the code

- Files in the `src` folders must compile as C# 5: no `$""`, `?.` or `nameof`. Code that only .NET 10 has goes inside `#if NET`. Files in `core` and `cli` can use new C#.
- Engines take the names of programs, folders and processes from `Os`. No `.exe`, `\` or registry without `Os.Windows`.
- Write a text for the user in Arabic inside `Lang.T("...")`, and add its English text to `shared/lang/en.txt`. The tests fail without it.
- PowerShell files with Arabic text need UTF-8 with BOM.
- In Arabic text, put `\u200E` before and after code such as `products/{id}`, or it is shown in the wrong order.
- After a change to a template, generate a project and run `flutter analyze` and `flutter test` in it.
- Never accept an Android license in code. The user must read and accept it.

## Pull requests

Keep a pull request to one change, say what is different for the user, and add a test for it. Never include real tokens, passwords or customer data.

## Publish a version

1. Update `Version` in `installer/setup.txt`, `CHANGELOG.md` and `RELEASE.md`.
2. Push a tag such as `v1.1.0`.

GitHub Actions builds, tests and publishes the installers of the three systems.
