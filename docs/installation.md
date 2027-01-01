# Installation

One installer has every window and every command. It brings its own .NET, so nothing has to be installed before it.

## Download

| System | File |
|---|---|
| Windows 10 or 11, 64-bit | [FlutterDevToolkit-Setup.exe](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-Setup.exe) |
| Ubuntu 22.04, Debian 12 or newer, x64 | [FlutterDevToolkit-linux-x64.deb](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-linux-x64.deb) |
| macOS 14 or newer with Apple silicon | [FlutterDevToolkit-macos-arm64.pkg](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-macos-arm64.pkg) |

There is no build for Intel Macs, for Windows on ARM or for Linux on ARM. The packages for Linux and macOS are tested on GitHub only. See [platforms and status](platforms.md).

## Check your download

The installers are not digitally signed, so Windows and macOS may show a warning. Compare the checksum with [SHA256SUMS.txt](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/SHA256SUMS.txt) before you open the file. If both are equal, it is the file that GitHub Actions built from this repository.

On Windows:

```powershell
Get-FileHash .\FlutterDevToolkit-Setup.exe -Algorithm SHA256
```

On Linux and macOS:

```bash
sha256sum FlutterDevToolkit-linux-x64.deb
shasum -a 256 FlutterDevToolkit-macos-arm64.pkg
```

## Windows

Run the installer. It installs for your account only and needs no administrator rights. The programs are in `%LOCALAPPDATA%\Programs\FlutterDevToolkit`, and five shortcuts are in the Start menu.

It takes the place of the older installers of Flutter Auth Generator and Android SDK Manager. Settings and projects stay.

The commands are not in the `PATH`. Add them for the open terminal:

```powershell
$env:Path += ";$env:LOCALAPPDATA\Programs\FlutterDevToolkit"
```

To have them in every new terminal, add the same folder to the `Path` of your account in **Edit environment variables for your account**.

<details>
<summary>Install without questions</summary>

`/silent` asks nothing, `/nodesktop` makes no shortcut on the desktop, and `/dir="C:\path"` chooses the folder. `/filesonly` only unpacks the files, without shortcuts and without an entry under installed apps.

```powershell
.\FlutterDevToolkit-Setup.exe /silent /nodesktop
```

</details>

## Linux

```bash
sudo apt install ./FlutterDevToolkit-linux-x64.deb
```

The programs are in `/opt/flutter-dev-toolkit`. The commands are in the `PATH`, and the windows are in the menu.

## macOS

```bash
sudo installer -pkg FlutterDevToolkit-macos-arm64.pkg -target /
```

This makes one app, **Flutter Dev Toolkit**, in the Applications folder. It opens the Workspace, which starts the other windows. The commands are in `/usr/local/bin`.

> [!NOTE]
> On Linux and macOS the command `workspace` is called `flutter-workspace`, because the short name is too general there. The others have the same name everywhere.

## Check that it works

```powershell
authserver jwt_refresh
```

The server lists its paths and waits. Stop it with <kbd>Ctrl</kbd>+<kbd>C</kbd>.

## What else you need

| For | You need |
|---|---|
| Test servers, contracts, Android SDK and JDK | Nothing |
| Making apps and adding features | Flutter and Git |
| Downloading another Flutter version | Git |
| Building for Android | A JDK and Android packages. The toolkit [installs them](tutorials/set-up-flutter.md) |

## Remove it

On Windows, use **Installed apps** in the settings. On Linux, `sudo apt remove flutter-dev-toolkit`. On macOS, delete the app from the Applications folder and the seven links in `/usr/local/bin`.

Your projects and settings stay, and so do Flutter, the Android SDK and the JDKs.
