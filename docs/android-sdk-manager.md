# Android SDK Manager

Prepares a Windows computer to build Flutter apps for Android, without Android Studio.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/sdk-manager-dark.png">
  <img src="images/sdk-manager-light.png" alt="Recommended packages">
</picture>

## Set up in five steps

The first page, **البداية** (Start), shows what is ready and what is missing:

1. Install a JDK
2. Install Android Command-line Tools
3. Read and accept the Android licenses
4. Install the required packages
5. Connect the SDK and JDK to Flutter, then run `flutter doctor`

## Pages

| Page | What it does |
|---|---|
| ANDROID FLUTTER | The packages Flutter needs. The recommended versions are read from your installed Flutter |
| كل الحزم (All packages) | Search, install, update and remove every package in the official repository |
| JDK | Temurin 17, 21 and 25, `JAVA_HOME`, and the JDK that Flutter uses |
| التراخيص (Licenses) | The full text of each license |
| Flutter والمنصات (Flutter and platforms) | Connect the SDK, turn platforms on or off, choose a browser for Flutter web |
| التنزيلات (Downloads) | Progress, cancel and retry. A stopped download continues where it ended |

## Which JDK?

| JDK | Gradle it needs |
|---|---|
| 17 | 7.3 or later |
| **21, recommended** | 8.5 or later |
| 25 | 9.1 or later |

The Gradle version of a project is in `android/gradle/wrapper/gradle-wrapper.properties`.

## Where the files come from

Android packages come from `dl.google.com/android/repository`, the repository that Android Studio uses. JDKs come from Eclipse Adoptium. The checksum of every package is verified before it is installed, and a failed installation leaves the old version in place.

You can also let Google's own `sdkmanager` or Android CLI do the work, from the list on the packages page.

## What it changes

- The SDK folder that you choose
- `%LOCALAPPDATA%\FlutterSdkManager`: settings and JDKs
- `JAVA_HOME`, `CHROME_EXECUTABLE` and the Flutter settings, only when you choose the button for it

It never accepts a license for you. Uninstalling the tool keeps the SDK, the JDKs and your Flutter settings.
