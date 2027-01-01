<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://github.com/Mohammad657/flutter-dev-toolkit/raw/c1df5c9/assets/readme/banner-dark.svg">
  <img src="https://github.com/Mohammad657/flutter-dev-toolkit/raw/c1df5c9/assets/readme/banner-light.svg" alt="Flutter Dev Toolkit. From API contract to tested Flutter app." width="100%">
</picture>
</p>

This version fixes what a check of every tool on a real Windows computer found. It has no new tools, and settings and projects stay.

**[Website](https://mohammad657.github.io/flutter-dev-toolkit/)** &nbsp;·&nbsp; **[Quick start](https://mohammad657.github.io/flutter-dev-toolkit/docs/quick-start.html)** &nbsp;·&nbsp; **[Documentation](https://mohammad657.github.io/flutter-dev-toolkit/docs/)** &nbsp;·&nbsp; **[العربية](https://github.com/Mohammad657/flutter-dev-toolkit/blob/main/README.ar.md)**

## Download

| System | Needs | File |
|---|---|---|
| **Windows** | Windows 10 or 11, x64 | [FlutterDevToolkit-Setup.exe](https://github.com/Mohammad657/flutter-dev-toolkit/releases/download/v1.2.1/FlutterDevToolkit-Setup.exe) |
| **Linux** | Ubuntu 22.04, Debian 12 or newer, x64 | [FlutterDevToolkit-linux-x64.deb](https://github.com/Mohammad657/flutter-dev-toolkit/releases/download/v1.2.1/FlutterDevToolkit-linux-x64.deb) |
| **macOS** | macOS 14 or newer, Apple silicon | [FlutterDevToolkit-macos-arm64.pkg](https://github.com/Mohammad657/flutter-dev-toolkit/releases/download/v1.2.1/FlutterDevToolkit-macos-arm64.pkg) |

On Windows no administrator rights are needed, and the older Flutter Auth Generator and Android SDK Manager are replaced. Settings and projects stay.

> [!IMPORTANT]
> The installers are not digitally signed, so Windows and macOS may show a warning. Compare the file with [SHA256SUMS.txt](https://github.com/Mohammad657/flutter-dev-toolkit/releases/download/v1.2.1/SHA256SUMS.txt) before you open it. [How to check](https://mohammad657.github.io/flutter-dev-toolkit/docs/installation.html#check-your-download)

## What is fixed

- **Apps with flavors** build in the test build of Project Doctor. It said that they failed, also when the build was good
- **Arabic windows** show English names, paths and numbers in the right order, and no first letter is cut
- **The start page of a generated app** opens its pages
- **A backend that does not answer**, or that asks for a sign-in, is no longer called a difference from the contract
- **Project Doctor** names one version for each problem, and asks only for the steps that are still needed after a fix
- **Clear messages** for a wrong pairing code, for no connected device and for broken JSON

`workspace backend` and `apicontract check` now end with exit code 1 when nothing answers.

All changes are in the [changelog](https://github.com/Mohammad657/flutter-dev-toolkit/blob/main/CHANGELOG.md).

## What is in it

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://github.com/Mohammad657/flutter-dev-toolkit/raw/c1df5c9/assets/readme/screenshots/overview-dark.webp">
  <img src="https://github.com/Mohammad657/flutter-dev-toolkit/raw/c1df5c9/assets/readme/screenshots/overview-light.webp" alt="Three windows of the toolkit: Workspace, Auth Test Servers and Project Doctor" width="100%">
</picture>
</p>

| Tool | What it is for |
|---|---|
| **[Workspace](https://mohammad657.github.io/flutter-dev-toolkit/docs/workspace.html)** | The whole way from an API contract to the real backend, in seven steps |
| **[Flutter Auth Generator](https://mohammad657.github.io/flutter-dev-toolkit/docs/auth-generator.html)** | Flutter apps with sign-in, and features from a contract |
| **[Auth Test Servers](https://mohammad657.github.io/flutter-dev-toolkit/docs/auth-test-servers.html)** | Local backends for eight kinds of sign-in, with data and errors on demand |
| **[Flutter Environment Manager](https://mohammad657.github.io/flutter-dev-toolkit/docs/environment-manager.html)** | Flutter versions, Android SDK, JDK, devices and disk space |
| **[Project Doctor](https://mohammad657.github.io/flutter-dev-toolkit/docs/project-doctor.html)** | Finds and fixes versions that do not work together |
| **[Command line](https://mohammad657.github.io/flutter-dev-toolkit/docs/cli.html)** | Seven commands with the same engines, for scripts and CI |

## Known limits

- The installers for Linux and macOS were tested on GitHub only, not on a real computer.
- Android Studio and other editors do not know the tools that were chosen for one project.
- More is in [platforms and status](https://mohammad657.github.io/flutter-dev-toolkit/docs/platforms.html).

<div dir="rtl">

## بالعربية

يصلح هذا الإصدار ما وجده فحص كل الأدوات على جهاز ويندوز حقيقي: تجربة بناء التطبيقات التي لها Flavors، وترتيب النص العربي في النوافذ، والصفحة الرئيسية للتطبيق المُنشأ، ورسائل أوضح. تبقى إعداداتك ومشاريعك كما هي.

**[الموقع](https://mohammad657.github.io/flutter-dev-toolkit/ar/)** &nbsp;·&nbsp; **[البداية السريعة](https://mohammad657.github.io/flutter-dev-toolkit/ar/docs/quick-start.html)** &nbsp;·&nbsp; **[تعريف المشروع](https://github.com/Mohammad657/flutter-dev-toolkit/blob/main/README.ar.md)** &nbsp;·&nbsp; **[سجل التغييرات](https://github.com/Mohammad657/flutter-dev-toolkit/blob/main/docs/ar/changelog.md)**

</div>
