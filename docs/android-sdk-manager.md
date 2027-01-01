# Android SDK and JDK

Everything `flutter doctor` asks for on Android, without installing Android Studio. It is the first part of the window [Flutter Environment Manager](environment-manager.md), and the command `androidsdk`.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/sdk-home-dark.webp">
  <img src="images/sdk-home-light.webp" alt="Five steps: JDK, Command-line Tools, licenses, essential packages, and the connection to Flutter">
</picture>

## Set up in five steps

**Home** shows what is ready and what is missing:

1. Install a JDK
2. Install Android Command-line Tools
3. Read and accept the Android licenses
4. Install the essential packages
5. Connect the SDK and the JDK to Flutter, then run `flutter doctor`

```mermaid
flowchart TD
    flutter[Installed Flutter] -->|says which versions| choose[Recommended packages]
    repo[(Google's repository)] --> choose
    choose --> license{License<br>accepted?}
    license -->|no| you[You read it<br>and decide]
    you --> license
    license -->|yes| load[Download, or go on<br>where it stopped]
    load --> sum{Checksum fits?}
    sum -->|yes| ready([Installed])
    sum -->|no| old([File deleted,<br>old version stays])
```

## Pages

| Page | What it does |
|---|---|
| ANDROID FLUTTER | The packages Flutter needs. The recommended versions are read from your installed Flutter |
| All packages | Search, install, update and remove every package in the official repository |
| JDK | Temurin 17, 21 and 25, `JAVA_HOME`, and the JDK that Flutter uses |
| Licenses | The full text of each license. You can also take an acceptance back |
| Flutter and platforms | Connect the SDK, turn platforms on or off, choose a browser for Flutter web, run `flutter doctor` |
| Downloads | Progress, cancel and retry. A stopped download continues where it ended |

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/sdk-packages-dark.webp">
  <img src="images/sdk-packages-light.webp" alt="Packages for the installed Flutter, with all versions of the platform">
</picture>

## In the terminal

```powershell
androidsdk status
androidsdk list "platforms;android-36"
androidsdk install "platforms;android-36" platform-tools
androidsdk update
androidsdk jdk 21
flutter config --jdk-dir "<the folder that was shown>"
```

`status` shows the SDK, its packages, what your Flutter needs, and the JDKs on this computer. In `list`, `*` marks what is installed and `^` what has an update. `--installed` and `--updates` show fewer.

`jdk` downloads Temurin into the folder of the tool. Flutter does not use it before you say so, with the command that is shown.

### Licenses in a script

`install` shows the license and asks. A script cannot answer, so it ends with exit code `3` and names the license. Read it, then accept it by name:

```powershell
androidsdk accept android-sdk-license          # shows the text and asks
androidsdk accept android-sdk-license --yes    # shows the text, no question
```

The toolkit never accepts a license for you.

## Which JDK?

| JDK | Gradle it needs |
|---|---|
| 17 | 7.3 or later |
| **21, recommended** | 8.5 or later |
| 25 | 9.1 or later |

The Gradle version of a project is in `android/gradle/wrapper/gradle-wrapper.properties`. [Project Doctor](project-doctor.md) compares both for you.

## Where the files come from

Android packages come from `dl.google.com/android/repository`, the repository that Android Studio uses. JDKs come from Eclipse Adoptium. The checksum of every package is verified before it is installed, and a failed installation leaves the old version in place.

Without a connection, the last list of packages is shown, with its date.

You can also let Google's own `sdkmanager` or Android CLI do the work, from the list on the page **All packages**.

## What it changes

- The SDK folder that you choose. Without a choice, it is the usual one: `%LOCALAPPDATA%\Android\Sdk` on Windows, `~/Android/Sdk` on Linux and `~/Library/Android/sdk` on macOS
- `%LOCALAPPDATA%\FlutterSdkManager`: settings, JDKs and the list of packages
- `JAVA_HOME`, `CHROME_EXECUTABLE` and the settings of Flutter, only when you choose the button for it

Removing the toolkit keeps the SDK, the JDKs and your Flutter settings.

## When something goes wrong

| Message | What to do |
|---|---|
| The checksum does not match | The file was deleted. Try again. If it happens again, something in the network changes files |
| A license is needed | Read and accept it, see above |
| `! No connection. This is the copy of ...` | The list is old. Connect and choose **Refresh** |
| `(it is a preview, add --previews)` | The package is not stable yet. Ask for it only if you want it |

More is in [troubleshooting](troubleshooting.md).

## Related

- [All commands of `androidsdk`](cli.md#androidsdk)
- [Set up a computer for Flutter](tutorials/set-up-flutter.md), step by step
