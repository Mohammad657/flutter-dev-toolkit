# Set up a computer for Flutter

Prepare a computer so that `flutter doctor` finds everything for Android, without Android Studio.

| | |
|---|---|
| **Goal** | A JDK and the Android packages that your Flutter needs |
| **You need** | [The toolkit](../installation.md), Git, and about 3 GB of free space |
| **Difficulty** | Easy |

## 1. Install Flutter

If you have no Flutter yet, follow the [official guide](https://docs.flutter.dev/get-started/install) and add its `bin` folder to the `PATH`. Open a new terminal and check it:

```powershell
flutter --version
```

The toolkit does not install the first Flutter. It can [download more versions](../environment-manager.md#flutter-versions) beside it later.

## 2. See what is missing

```powershell
androidsdk status
```

On a new computer it looks like this:

```text
Android SDK   C:\Users\you\AppData\Local\Android\Sdk   (not there yet)
Flutter       3.50.4   C:\src\flutter
  needs         platforms;android-36         missing
  needs         ndk;28.2.13676358            missing
JDK           not found
```

## 3. Install a JDK

```powershell
androidsdk jdk 21
```

The last line of the output has the command that lets Flutter use it. Run that line:

```powershell
flutter config --jdk-dir "C:\Users\you\AppData\Local\FlutterSdkManager\jdk\temurin-21"
```

## 4. Install the Android packages

Use the versions that `status` named:

```powershell
androidsdk install "cmdline-tools;latest" platform-tools "platforms;android-36" "build-tools;36.0.0" "ndk;28.2.13676358"
```

The tool shows the list with sizes, then the Android license. Read it and type `yes` if you agree. Nothing is installed otherwise.

> [!TIP]
> The window does steps 2 to 5 with buttons: open **Flutter Environment Manager** and follow **Home**.

## 5. Connect the SDK to Flutter

```powershell
flutter config --android-sdk "$env:LOCALAPPDATA\Android\Sdk"
```

## Check the result

```powershell
flutter doctor
```

The line **Android toolchain** has a green mark. `androidsdk status` now says `installed` beside both lines that begin with `needs`.

To start an emulator as well:

```powershell
androidsdk install emulator "system-images;android-36;google_apis;x86_64"
flutterenv create Pixel_9 --image "system-images;android-36;google_apis;x86_64" --model pixel_9
flutterenv start Pixel_9
```

`start` waits until Android is ready and prints the name of the device, such as `emulator-5554`.

## If something goes wrong

| You see | Do this |
|---|---|
| `The license ... is not accepted yet` and exit code `3` | The command ran in a script. Run `androidsdk accept android-sdk-license` in a terminal |
| `flutter doctor` still finds no licenses | Its own check covers more licenses. Run `flutter doctor --android-licenses` |
| The emulator is very slow | Turn on virtualization in the BIOS of the computer |
| Flutter uses another JDK | Run the `flutter config --jdk-dir` line of step 3 again |

## Related

- [Android SDK and JDK](../android-sdk-manager.md)
- Next: [generate an app with sign-in](generate-an-app.md)
