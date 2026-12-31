# Flutter Environment Manager

Flutter versions, phones and emulators, disk space, and moving to another computer. It is a preview: the terminal program `flutterenv`, and four pages in the new window of [Android SDK Manager](android-sdk-manager.md). Both are in the [new package](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest), not in the installers.

## Flutter versions

```powershell
flutterenv versions --available
flutterenv install 3.35.0
flutterenv use 3.35.0 --project my_shop
```

The versions are in the folder of [FVM](https://fvm.app), so both programs can be used together. FVM itself is not needed. `use` shows the change in `.fvmrc` and writes it with `--yes`. `projectdoctor undo` takes it back. Your usual Flutter and its settings stay as they are.

A profile of [Project Doctor](project-doctor.md) can give a project its Flutter without changing a file.

## Phones and emulators

```powershell
flutterenv devices
flutterenv logs --app com.example.my_shop --level W
flutterenv emulators
flutterenv start My_Phone
```

To connect a phone without a cable, open **Developer options**, **Wireless debugging** and **Pair device with pairing code** on it (Android 11 and later):

```powershell
flutterenv pair 192.168.1.20:40001
flutterenv connect 192.168.1.20:37123
```

The two addresses have different ports. The code is asked for, so it is not in the history of the terminal. `flutterenv unplug <device>` lets a phone with a cable go on without it.

`start --test` runs an emulator without a window and keeps nothing that happens in it, for automatic tests.

## Disk space

```powershell
flutterenv space --project my_shop
flutterenv clean gradle-cache:9.5.0
```

`space` lists what Gradle, Pub, Android and Flutter keep, the biggest first. It deletes nothing. `clean` shows each folder with its size and what is in it, and deletes it only with `--yes`. Deleting cannot be undone.

What a known project, an emulator or your Flutter needs is shown, but cannot be deleted. Projects are known when you add them with `--project`, or when they have a profile. Before deleting, everything is looked at once more.

## What building needs

`flutterenv check` looks for Xcode, simulators and CocoaPods on macOS, for Clang, CMake, Ninja and GTK on Linux, and for Visual Studio, the Windows SDK and Developer Mode on Windows. It says how to get what is missing and installs nothing.

## Another computer

```powershell
flutterenv export flutter-environment.json
flutterenv import flutter-environment.json
```

The file has the versions and the names of packages and emulators. It has no folders, no names of projects and no accepted licenses. `import` lists what is missing with the commands for it. In the window, a button installs the missing Android packages and asks about each license.

## What was tried

On Windows, with a real Flutter download and a real emulator. The parts for macOS and Linux were tested only with recorded answers of their programs, and connecting a phone without a cable was not tried with a real phone.
