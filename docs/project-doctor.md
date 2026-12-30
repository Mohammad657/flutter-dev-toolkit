# Project Doctor

Tells you whether an existing Flutter project fits the tools on your computer, before a build fails with a long error. It reads files only and changes nothing in the project.

> [!NOTE]
> Project Doctor is a terminal program that is not in the installers yet. A window for it is planned. Until then, build it from the source with the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet run --project cli/projectdoctor -- C:\path\to\my_app
```

## What it compares

| Part | Compared with |
|---|---|
| Flutter and Dart | `pubspec.yaml`, `pubspec.lock` and the version that FVM pins |
| Gradle | Android Gradle Plugin, and the limits of your Flutter version |
| Android Gradle Plugin | `compileSdk`, and the limits of your Flutter version |
| Kotlin | Gradle and Android Gradle Plugin |
| JDK | Gradle, Android Gradle Plugin and Flutter. It finds the JDK that Flutter really uses |
| Android SDK | The folder, the packages the project needs, and the license |

It reads Gradle files in Groovy and Kotlin, `gradle.properties`, `local.properties`, the Gradle wrapper and version catalogs.

## Results

| Result | Meaning |
|---|---|
| ✅ Compatible | The versions work together |
| ⚠️ Warning | It can work, but needs attention |
| ❌ Incompatible | The build will most likely stop |
| ⬇️ Missing | Something is not installed |
| ❔ Unknown | It could not be checked, and the tool does not guess |

Each problem comes with the reason, a fix, the official source, and versions on your computer that would work. When the project names no exact version, you see the range that fits.

## Options

| Option | What it does |
|---|---|
| `--problems` | Shows only what needs attention |
| `--json` | The result for scripts and AI tools |
| `--flutter` | Also runs `flutter doctor -v` and `flutter analyze --suggestions`. The second one writes files, so it runs in a temporary copy of the Gradle files |
| `--offline` | Does not load the official list of Flutter releases |

Exit codes: `0` nothing is incompatible or missing, `1` the check failed, `2` wrong usage, `3` something is incompatible or missing.

## Limits

- A good result does not promise that the build works. Plugins and your code are not checked.
- Gradle files are programs. A value that is computed is Unknown, and values that a flavor changes are not read.
- The version tables come from the official pages of Gradle, Android and Kotlin, read on 2026-12-30. A newer version than the tables is Unknown.
- Only the versions for Android are compared. iOS, web and desktop projects are checked for Flutter and Dart.

Nothing about your project is sent anywhere. The only connection is the download of Flutter's public release list, at most once a day.
