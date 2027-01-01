# Diagnose a project

A project from a colleague, or your own after a year, does not build. Find out which versions do not fit, and fix the smallest thing.

| | |
|---|---|
| **Goal** | The reason, and a project that builds |
| **You need** | [The toolkit](../installation.md) and a Flutter project with Android |
| **Difficulty** | Easy |

## 1. Check it

```powershell
projectdoctor old_app --problems
```

```text
old_app   C:\apps\old_app

❌ Gradle  9.4.0   [Incompatible]
     Needed: 9.5.0+
     Android Gradle Plugin 9.3.1 needs Gradle 9.5.0 or newer.
     Flutter will soon drop support for versions older than 9.5.0.
     Place: android/gradle/wrapper/gradle-wrapper.properties:1
     Fix: Update it to 9.5.0 or newer.
       > gradlew wrapper --gradle-version 9.5.0
     Source: https://developer.android.com/build/releases/about-agp

Incompatible: 1   Compatible: 11
This only compares versions. It does not promise that the build works.
```

Nothing was changed. The exit code is `3`, because something is incompatible.

Read it from the top: what is wrong, why, where it is written, and which official page says so.

## 2. Decide where to fix it

| Choose | When |
|---|---|
| `fix --environment` | The project must stay as it is, for example because others build it with older tools |
| `fix` | The project should move to newer versions |

Here, two files of the project do not fit each other. No other tool on the computer can solve that, so the project has to change.

## 3. See the change

```powershell
projectdoctor fix old_app
```

```text
android/gradle/wrapper/gradle-wrapper.properties
  - 1: distributionUrl=https\://services.gradle.org/distributions/gradle-9.4.0-all.zip
  + 1: distributionUrl=https\://services.gradle.org/distributions/gradle-9.5.0-all.zip

Apply these changes? Type "yes":
```

Type `yes`. A copy of the file is kept outside the project, and the check runs again.

## 4. Build

```powershell
cd old_app
flutter build apk --debug
```

The window has the same on **Try the build**.

## Check the result

```powershell
projectdoctor old_app --problems
```

No problem is listed, and the exit code is `0`. To go back:

```powershell
projectdoctor undo old_app
```

## A project that needs an older Flutter

If the project needs older tools, let it have its own:

```powershell
projectdoctor fix old_app --environment
projectdoctor run old_app -- flutter build apk --debug
```

The tool looks for a Flutter and a JDK that accept the project, and downloads what is missing after you agree. Other projects do not notice it.

## If something goes wrong

| You see | Do this |
|---|---|
| ❔ Unknown | The value is computed in a Gradle file, or newer than the tables. Look at the place that is named |
| No change can be applied | The version is not written as plain text. The output says what to change by hand |
| The build still fails | Versions are only one reason. Look at the first error of Gradle, and at the plugins |
| The editor uses the old tools | Start it from the terminal of the project, or build with `projectdoctor run` |

## Related

- [Project Doctor](../project-doctor.md)
- [Which JDK?](../android-sdk-manager.md#which-jdk)
