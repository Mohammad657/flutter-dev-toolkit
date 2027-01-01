# Project Doctor

Tells you whether an existing Flutter project fits the tools on your computer, before a build fails with a long error. The check reads files only and changes nothing in the project. Fixes and profiles are separate commands.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/doctor-dark.webp">
  <img src="images/doctor-light.webp" alt="Gradle is too old for the Android Gradle Plugin, and the JDK is too new for Gradle">
</picture>

```powershell
projectdoctor C:\path\to\my_app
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
| `--json` | The result for scripts and coding agents |
| `--flutter` | Also runs `flutter doctor -v` and `flutter analyze --suggestions`. The second one writes files, so it runs in a temporary copy of the Gradle files |
| `--offline` | Does not load the official list of Flutter releases |

Exit codes: `0` nothing is incompatible or missing, `1` the check failed, `2` wrong usage, `3` something is incompatible or missing.

## Fix the environment or the project

**Fix compatibility** asks where the change belongs.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/doctor-fix-dark.webp">
  <img src="images/doctor-fix-light.webp" alt="The question where to fix: in the environment or in the project">
</picture>

```mermaid
flowchart TD
    check[Check] --> where{Where should<br>it be fixed?}
    where -->|environment| find[Find a Flutter and a JDK<br>that accept the project]
    where -->|project| diff[Show new versions<br>line by line]
    find --> profile([Profile for<br>this project only])
    diff --> copy[Keep a copy] --> write([Files changed])
    write -.->|undo| check
    profile -.->|clear| check
```

- **In the environment:** other tools for this project only. The tool looks for a Flutter version that accepts the Gradle, Android Gradle Plugin and Kotlin of the project, first on this computer and then in the official releases, and for a JDK that fits. The files of the project and all other projects stay as they are.
- **In the project:** new versions in its files.

A new Flutter is downloaded beside the current one, into the folder that FVM uses, and that takes several minutes. A problem between two files of the project, such as a Gradle that is too old for its Android Gradle Plugin, can be solved in the project only.

### In the terminal

```powershell
projectdoctor fix my_app                 # new versions in the files
projectdoctor fix my_app --environment   # other tools for this project
projectdoctor undo my_app                # puts the files back
```

`fix` suggests versions of Gradle, Android Gradle Plugin and Kotlin that work together, and corrects `compileSdk` and `minSdk` when they cause a problem. It shows every changed line and asks before it writes. In a script, nothing is written without `--yes`.

A copy of the files is kept outside the project. `undo` stops when you edited one of the files after the fix, and `--force` goes over your edits.

Only versions that are written as plain text are changed. For the rest, you see what to do yourself.

## Other tools for one project

A profile gives one project its own Flutter, JDK or Android SDK:

```powershell
projectdoctor profile C:\apps\old_app --flutter C:\flutter_3_22 --jdk C:\jdk-17
projectdoctor run C:\apps\old_app -- flutter build apk
```

Without options, `profile` shows the choice. `--clear` removes it. In the window, this is the page **Project tools**.

`JAVA_HOME`, the `PATH` and `flutter config` stay as they are, so two projects can run at the same time with different versions. Flutter itself still writes its paths into `android/local.properties` of the project, as it always does.

> [!IMPORTANT]
> Only programs that you start with `projectdoctor run`, or in the terminal that **Project tools** opens on Windows, use the profile. Android Studio and other editors do not know it.

## Try the build

This page of the window runs a real `flutter build apk --debug`, only after you agree. When the app has flavors, it builds `dev`, or the first one. Its result is separate from the check, because it can take minutes and Gradle may download files.

## Limits

- A good result does not promise that the build works. Plugins and your code are not checked.
- Gradle files are programs. A value that is computed is Unknown, and values that a flavor changes are not read.
- The version tables come from the official pages of Gradle, Android and Kotlin, read on 2026-12-30. A newer version than the tables is Unknown.
- Only the versions for Android are compared. iOS, web and desktop projects are checked for Flutter and Dart.

Nothing about your project is sent anywhere. The check loads Flutter's public list of releases, at most once a day. A fix in the environment also asks GitHub for the limits of Flutter versions, and sends only their version numbers.

## Related

- [Diagnose a project](tutorials/diagnose-a-project.md), step by step
- [All commands of `projectdoctor`](cli.md#projectdoctor)
