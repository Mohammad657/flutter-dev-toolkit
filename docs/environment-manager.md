# Flutter Environment Manager

Everything around the app: Flutter versions, the Android SDK and JDK, phones and emulators, disk space, and moving to another computer. One window, and two commands: `flutterenv` for this page, and [`androidsdk`](android-sdk-manager.md) for the SDK and JDK.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/environment-versions-dark.webp">
  <img src="images/environment-versions-light.webp" alt="Two Flutter versions beside each other">
</picture>

## Pages of the window

| Page | What it does |
|---|---|
| Home, ANDROID FLUTTER, All packages, JDK, Licenses, Flutter and platforms, Downloads | [Android SDK and JDK](android-sdk-manager.md) |
| Flutter versions | Download, choose for a project, delete |
| Devices and emulators | Connect phones, start and create emulators, read Logcat |
| Disk space | See what is big, and delete what you choose |
| This computer | What building for this system needs, and moving to another computer |

## Flutter versions

```powershell
flutterenv versions --available
flutterenv install 3.35.0
flutterenv use 3.35.0 --project my_shop
flutterenv remove 3.35.0
```

A version is downloaded with Git from the official repository, beside the others. The versions are in the folder of [FVM](https://fvm.app), so both programs can be used together. FVM itself is not needed.

`use` shows the change in `.fvmrc` and writes it with `--yes`. `projectdoctor undo` takes it back. Your usual Flutter and its settings stay as they are. `remove` deletes only versions in the folder of FVM, and none that a project uses.

> [!TIP]
> A [profile](project-doctor.md#other-tools-for-one-project) gives a project its Flutter without changing a file in it.

## Phones and emulators

```powershell
flutterenv devices
flutterenv logs --app com.example.my_shop --level W
flutterenv emulators
flutterenv start Pixel_9
flutterenv create Pixel_9 --image "system-images;android-36;google_apis;x86_64" --model pixel_9
flutterenv stop Pixel_9
```

These need `platform-tools`, and `emulator` with a system image for emulators. `create` without `--image` lists the images that are installed. `delete` shows the folder and its size, and deletes it with `--yes`.

`start --cold` starts Android again and not from the saved state. `start --test` runs the emulator without a window and keeps nothing that happens in it, for automatic tests.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/environment-devices-dark.webp">
  <img src="images/environment-devices-light.webp" alt="A phone that is ready, one that must allow USB debugging, and an emulator">
</picture>

### A phone without a cable

On the phone, open **Developer options**, **Wireless debugging** and **Pair device with pairing code** (Android 11 and later):

```powershell
flutterenv nearby
flutterenv pair 192.168.1.20:40001
flutterenv connect 192.168.1.20:37123
```

The two addresses have different ports. The code is asked for, so it is not in the history of the terminal. `flutterenv unplug <device>` lets a phone with a cable go on without it, also on older versions of Android.

This was not tried with a real phone yet.

## Disk space

```powershell
flutterenv space --project my_shop
flutterenv clean gradle-cache:9.5.0
```

`space` lists what Gradle, Pub, Android and Flutter keep, the biggest first. It deletes nothing. `clean` shows each folder with its size and what is in it, and deletes it only with `--yes`.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/environment-space-dark.webp">
  <img src="images/environment-space-light.webp" alt="Caches and downloads with their sizes. One is chosen">
</picture>

| What | After deleting it |
|---|---|
| Gradle versions, libraries and caches | Downloaded again, or the next build is slower once |
| Dart and Flutter packages | Every project needs `flutter pub get` again |
| System images, NDK and Flutter versions | Downloaded again |
| `build`, `.dart_tool`, `android/.gradle` and `ios/Pods` of a project | Made again by the next build |

What a known project, an emulator or your Flutter needs is shown, but cannot be deleted. Projects are known when you add them with `--project`, or when they have a profile. Before deleting, everything is looked at once more.

> [!CAUTION]
> Deleting cannot be undone. Look at the list first, and leave out `--yes` until you are sure.

## What building needs

`flutterenv check` looks for these and says how to get what is missing. It installs nothing.

| System | Looks for |
|---|---|
| Windows | Git, Visual Studio, the Windows SDK, Developer Mode |
| macOS | Git, Xcode, iOS simulators, CocoaPods |
| Linux | Git, Clang, CMake, Ninja, pkg-config, GTK 3, liblzma, KVM |

The exit code is `3` when something is missing.

## Another computer

```powershell
flutterenv export flutter-environment.json
flutterenv import flutter-environment.json
```

The file has the versions and the names of packages and emulators. It has no folders, no names of projects and no accepted licenses. `import` lists what is missing here, with the commands for it, and installs nothing. In the window, a button installs the missing Android packages and asks about each license.

## Related

- [Android SDK and JDK](android-sdk-manager.md)
- [All commands of `flutterenv`](cli.md#flutterenv)
- [Set up a computer for Flutter](tutorials/set-up-flutter.md)
