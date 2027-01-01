# Platforms and status

What runs where, and how well it was tried. "Tried" means that a person or a test used it, not that it should work.

## The toolkit

| | Windows 10 and 11, x64 | Linux, x64 | macOS 14, Apple silicon |
|---|---|---|---|
| Installer | `.exe`, no administrator | `.deb` | `.pkg` |
| Five windows, seven commands | Yes | Yes | Yes |
| Tried on | A real computer and GitHub | GitHub only | GitHub only |
| Digitally signed | No | No | No |
| Intel or ARM variant | No | No | No |
| Button that opens a terminal with the tools of a project | Yes | No, use `projectdoctor run` | No, use `projectdoctor run` |
| Setting `JAVA_HOME` from the window | Yes | No, set it in your shell | No, set it in your shell |

## Stable, and what to be careful with

Version 1.2.0 is the current release. There is no separate preview build of the toolkit. These parts are in the release and have not been tried in every way yet:

| Part | What was tried | What was not |
|---|---|---|
| Generated apps | Twenty apps on Windows, one for each kind of sign-in and each way to build them, against the test servers | Making them on Linux or macOS |
| iOS | The code is written, and settings are made | A build for iOS. That needs a Mac |
| Sign-in with a browser (PKCE) | The flow on the server and in tests | A real browser on iOS |
| Phones without a cable | Recorded answers of `adb` | A real phone |
| Move to the real backend | A second test server in its place | A production backend |
| Checks of build tools on macOS and Linux | Recorded answers of the programs | A real Mac |

> [!NOTE]
> The Android SDK has previews of its own. They are hidden until you ask for them, with **Previews** in the window or `--previews` in the command. That says nothing about the toolkit.

## Apps that the generator writes

| | Android | iOS | Web | Windows |
|---|---|---|---|---|
| Sign-in with JWT, OAuth2 password, code, API key, Basic | Yes | Yes | Yes | Yes |
| Session cookie | Yes | Yes | No, the browser keeps cookies to itself | Yes |
| Sign-in with a browser | Yes | Yes | No | No |
| Flavors in one command | `--flavor dev` | `--dart-define=FLAVOR=dev` | `--dart-define=FLAVOR=dev` | `--dart-define=FLAVOR=dev` |
| Downloads and live connections | Yes | Yes | No | Yes |

## The window and the command

Almost everything is in both. These are the differences:

| Only in the window | Only in the command |
|---|---|
| Expire tokens now, end sessions, and change the token life while a server runs | `authserver --requests`, which adds every request to a file as it comes |
| Watch the requests of all servers, search in them and save them | `projectdoctor --json` for scripts |
| Saved settings for new projects | `apicontract convert`, `compare` and `check` |
| A real test build in Project Doctor | `flutterenv start --test`, an emulator without a window |
| `JAVA_HOME`, the browser for Flutter web, and platforms on and off | `projectdoctor run`, which starts any program with the tools of a project |

## Versions of the tools

The toolkit has one version for everything in the installer. The changelog of 1.0.0 and 1.1.0 names a version for each tool, because they had separate installers then. The versions of Gradle, Kotlin and the others in [Project Doctor](project-doctor.md) come from tables that were read on 2026-12-30.
