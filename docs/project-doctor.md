# Project Doctor

Tells you whether an existing Flutter project fits the tools on your computer, before a build fails with a long error. The check reads files only and changes nothing in the project. Fixes and profiles are separate commands.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/project-doctor-dark.png">
  <img src="images/project-doctor-light.png" alt="A project whose Gradle and JDK do not fit">
</picture>

```powershell
projectdoctor C:\path\to\my_app
```

## The window

| Page | What it does |
|---|---|
| Check | The result of each part. Buttons switch the JDK or Flutter, install a missing package, or fix the versions in the project |
| Project tools | Another Flutter, JDK or Android SDK for this project only |
| Try the build | A real `flutter build apk --debug`, only after you agree. Its result is separate from the check |

Before a fix you see every changed line. Before a download you see the package, its size and its license.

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

## Fix the environment or the project

**Fix compatibility** asks where the change belongs:

- **In the environment:** other tools for this project only. The tool looks for a Flutter version that accepts the Gradle, Android Gradle Plugin and Kotlin of the project, first on this computer and then in the official releases, and for a JDK that fits. The files of the project and all other projects stay as they are. From the terminal: `projectdoctor fix <folder> --environment`.
- **In the project:** new versions in its files, as described below.

A new Flutter is downloaded beside the current one, into the folder that FVM uses, and that takes several minutes. To find it, only version numbers are asked from GitHub. A problem between two files of the project, such as a Gradle that is too old for its Android Gradle Plugin, can be solved in the project only.

## Fix the project files

`projectdoctor fix <folder>` suggests versions of Gradle, Android Gradle Plugin and Kotlin that work together, and corrects `compileSdk` and `minSdk` when they cause a problem. It shows every changed line and asks before it writes. A copy of the files is kept outside the project.

`projectdoctor undo <folder>` puts the files back. It stops when you edited one of them after the fix.

Only versions that are written as plain text are changed. For the rest, you see what to do yourself.

## Different tools for each project

A profile gives one project its own Flutter, JDK or Android SDK:

```powershell
projectdoctor profile C:\apps\old_app --flutter C:\flutter_3_22 --jdk C:\jdk-17
projectdoctor run C:\apps\old_app -- flutter build apk
```

Only programs that you start with `projectdoctor run`, or in the terminal that the **Project tools** page opens on Windows, use the profile. Android Studio and other editors do not know it when you start a build in them. `JAVA_HOME`, the `PATH` and `flutter config` stay as they are, so two projects can run at the same time with different versions. Flutter itself still writes its paths into `android/local.properties` of the project, as it always does.

`--clear` removes the profile.

## Limits

- A good result does not promise that the build works. Plugins and your code are not checked.
- Gradle files are programs. A value that is computed is Unknown, and values that a flavor changes are not read.
- The version tables come from the official pages of Gradle, Android and Kotlin, read on 2026-12-30. A newer version than the tables is Unknown.
- Android Studio and other editors do not know the profile when you start a build inside them.
- Only the versions for Android are compared. iOS, web and desktop projects are checked for Flutter and Dart.

Nothing about your project is sent anywhere. The only connection is the download of Flutter's public release list, at most once a day.
