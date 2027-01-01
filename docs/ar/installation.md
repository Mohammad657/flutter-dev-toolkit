<div dir="rtl">

# التثبيت

مثبّت واحد فيه كل النوافذ والأوامر، ومعه نسخة ‎.NET الخاصة به، فلا تحتاج تثبيت شيء قبله.

## التنزيل

| النظام | الملف |
|---|---|
| ويندوز 10 أو 11، ‏64 بت | [FlutterDevToolkit-Setup.exe](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-Setup.exe) |
| ‏Ubuntu 22.04 أو Debian 12 أو أحدث، x64 | [FlutterDevToolkit-linux-x64.deb](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-linux-x64.deb) |
| ‏macOS 14 أو أحدث بمعالج Apple | [FlutterDevToolkit-macos-arm64.pkg](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-macos-arm64.pkg) |

لا توجد نسخة لأجهزة Mac بمعالج Intel، ولا لويندوز أو Linux على ARM. حزمتا Linux وmacOS مجرَّبتان على GitHub فقط. راجع [الأنظمة وحالة الدعم](platforms.md).

<a id="check-your-download"></a>

## تحقق من الملف

المثبّتات غير موقّعة رقميًا، فقد يعرض ويندوز وmacOS تنبيهًا. قارن البصمة مع [SHA256SUMS.txt](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/SHA256SUMS.txt) قبل فتح الملف. إذا تطابقتا فهو الملف الذي بناه GitHub Actions من هذا المستودع.

على ويندوز:

```powershell
Get-FileHash .\FlutterDevToolkit-Setup.exe -Algorithm SHA256
```

على Linux وmacOS:

```bash
sha256sum FlutterDevToolkit-linux-x64.deb
shasum -a 256 FlutterDevToolkit-macos-arm64.pkg
```

<a id="windows"></a>

## ويندوز

شغّل المثبّت. يثبّت لحسابك فقط ولا يحتاج صلاحيات المدير. البرامج في `%LOCALAPPDATA%\Programs\FlutterDevToolkit`، وتجد خمسة اختصارات في قائمة ابدأ.

يأخذ مكان المثبّتين القديمين Flutter Auth Generator وAndroid SDK Manager، وتبقى الإعدادات والمشاريع.

الأوامر ليست في `PATH`. أضفها للطرفية المفتوحة:

```powershell
$env:Path += ";$env:LOCALAPPDATA\Programs\FlutterDevToolkit"
```

ولتجدها في كل طرفية جديدة، أضف المجلد نفسه إلى `Path` الخاص بحسابك من **Edit environment variables for your account**.

<details>
<summary>التثبيت دون أسئلة</summary>

الخيار `/silent` لا يسأل شيئًا، و`/nodesktop` لا ينشئ اختصارًا على سطح المكتب، و`/dir="C:\path"` يختار المجلد. أما `/filesonly` فيفك الملفات فقط، دون اختصارات ودون تسجيل في قائمة التطبيقات المثبتة.

```powershell
.\FlutterDevToolkit-Setup.exe /silent /nodesktop
```

</details>

## Linux

```bash
sudo apt install ./FlutterDevToolkit-linux-x64.deb
```

البرامج في `/opt/flutter-dev-toolkit`، والأوامر في `PATH`، والنوافذ في القائمة.

## macOS

```bash
sudo installer -pkg FlutterDevToolkit-macos-arm64.pkg -target /
```

ينشئ هذا تطبيقًا واحدًا اسمه **Flutter Dev Toolkit** في مجلد Applications. يفتح مساحة العمل، ومنها تفتح بقية النوافذ. الأوامر في `/usr/local/bin`.

> [!NOTE]
> على Linux وmacOS اسم الأمر `workspace` هو `flutter-workspace`، لأن الاسم القصير عام جدًا هناك. بقية الأوامر بالاسم نفسه في كل مكان.

## تأكد أنه يعمل

```powershell
authserver jwt_refresh
```

يعرض السيرفر مساراته وينتظر. أوقفه بـ <kbd>Ctrl</kbd>+<kbd>C</kbd>.

## ما تحتاجه أيضًا

| من أجل | تحتاج |
|---|---|
| السيرفرات والعقود وAndroid SDK وJDK | لا شيء |
| إنشاء التطبيقات وإضافة الميزات | ‏Flutter وGit |
| تنزيل إصدار آخر من Flutter | ‏Git |
| البناء لـ Android | ‏JDK وحزم Android، و[تثبّتها](tutorials/set-up-flutter.md) الأدوات |

## الإزالة

على ويندوز من **التطبيقات المثبتة** في الإعدادات. على Linux بالأمر `sudo apt remove flutter-dev-toolkit`. على macOS احذف التطبيق من Applications والروابط السبعة في `/usr/local/bin`.

تبقى مشاريعك وإعداداتك، وكذلك Flutter وAndroid SDK وإصدارات JDK.

</div>
