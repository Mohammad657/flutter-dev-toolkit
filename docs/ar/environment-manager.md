<div dir="rtl">

# Flutter Environment Manager

كل ما حول التطبيق: إصدارات Flutter، وAndroid SDK وJDK، والهواتف والمحاكيات، ومساحة القرص، والانتقال إلى جهاز آخر. نافذة واحدة وأمران: `flutterenv` لهذه الصفحة، و[`androidsdk`](android-sdk-manager.md) للـ SDK وJDK.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/environment-versions-dark.webp">
  <img src="../images/ar/environment-versions-light.webp" alt="إصداران من Flutter جنبًا إلى جنب">
</picture>

## صفحات النافذة

| الصفحة | ما تفعله |
|---|---|
| البداية، ANDROID FLUTTER، كل الحزم، JDK، التراخيص، Flutter والمنصات، التنزيلات | [‏Android SDK وJDK](android-sdk-manager.md) |
| إصدارات Flutter | التنزيل، والاختيار لمشروع، والحذف |
| الأجهزة والمحاكيات | ربط الهواتف، وتشغيل المحاكيات وإنشاؤها، وقراءة Logcat |
| مساحة القرص | رؤية ما هو كبير، وحذف ما تختاره |
| بيئة هذا الجهاز | ما يحتاجه البناء لهذا النظام، والانتقال إلى جهاز آخر |

<a id="flutter-versions"></a>

## إصدارات Flutter

```powershell
flutterenv versions --available
flutterenv install 3.35.0
flutterenv use 3.35.0 --project my_shop
flutterenv remove 3.35.0
```

يُنزَّل الإصدار بـ Git من المستودع الرسمي بجانب الإصدارات الأخرى. الإصدارات في مجلد [FVM](https://fvm.app)، فيمكن استخدام البرنامجين معًا، ولا حاجة إلى FVM نفسه.

يعرض `use` التغيير في `.fvmrc` ويكتبه مع `--yes`، ويعيده `projectdoctor undo`. يبقى Flutter المعتاد وإعداداته كما هي. لا يحذف `remove` إلا الإصدارات التي في مجلد FVM، ولا يحذف إصدارًا يستخدمه مشروع.

> [!TIP]
> يعطي [الـ profile](project-doctor.md#other-tools-for-one-project) المشروع نسخة Flutter خاصة به دون تغيير أي ملف فيه.

## الهواتف والمحاكيات

```powershell
flutterenv devices
flutterenv logs --app com.example.my_shop --level W
flutterenv emulators
flutterenv start Pixel_9
flutterenv create Pixel_9 --image "system-images;android-36;google_apis;x86_64" --model pixel_9
flutterenv stop Pixel_9
```

تحتاج هذه الأوامر `platform-tools`، وتحتاج المحاكيات `emulator` مع صورة نظام. يعرض `create` دون `--image` الصور المثبتة. ويعرض `delete` المجلد وحجمه، ويحذفه مع `--yes`.

يبدأ `start --cold` نظام Android من جديد وليس من الحالة المحفوظة. ويشغّل `start --test` المحاكي بلا نافذة ولا يحفظ ما يحدث فيه، للاختبارات الآلية.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/environment-devices-dark.webp">
  <img src="../images/ar/environment-devices-light.webp" alt="هاتف جاهز، وآخر يجب أن يسمح بـ USB debugging، ومحاكٍ">
</picture>

### هاتف بلا سلك

افتح في الهاتف **Developer options** ثم **Wireless debugging** ثم **Pair device with pairing code** ‏(Android 11 أو أحدث):

```powershell
flutterenv nearby
flutterenv pair 192.168.1.20:40001
flutterenv connect 192.168.1.20:37123
```

للعنوانين منفذان مختلفان. يُسأل عن الرمز، فلا يبقى في سجل الطرفية. يجعل `flutterenv unplug <device>` الهاتف الموصول بسلك يكمل دونه، حتى على إصدارات Android الأقدم.

لم يُجرَّب هذا مع هاتف حقيقي بعد.

## مساحة القرص

```powershell
flutterenv space --project my_shop
flutterenv clean gradle-cache:9.5.0
```

يعرض `space` ما تحتفظ به Gradle وPub وAndroid وFlutter، الأكبر أولًا، ولا يحذف شيئًا. ويعرض `clean` كل مجلد مع حجمه ومحتواه، ولا يحذفه إلا مع `--yes`.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/environment-space-dark.webp">
  <img src="../images/ar/environment-space-light.webp" alt="الملفات المؤقتة والتنزيلات مع أحجامها، واختير واحد منها">
</picture>

| ما يُحذف | ما يحدث بعده |
|---|---|
| إصدارات Gradle ومكتباته وذاكرته | يُنزَّل من جديد، أو يكون البناء التالي أبطأ مرة واحدة |
| حزم Dart وFlutter | يحتاج كل مشروع `flutter pub get` من جديد |
| صور النظام وNDK وإصدارات Flutter | تُنزَّل من جديد |
| `build` و`.dart_tool` و`android/.gradle` و`ios/Pods` في مشروع | ينشئها البناء التالي |

ما يحتاجه مشروع معروف أو محاكٍ أو Flutter لديك يُعرض ولا يمكن حذفه. يصبح المشروع معروفًا عندما تضيفه بـ `--project` أو يكون له profile. ويُفحص كل شيء مرة أخرى قبل الحذف.

> [!CAUTION]
> لا يمكن التراجع عن الحذف. انظر إلى القائمة أولًا، ولا تكتب `--yes` حتى تتأكد.

## ما يحتاجه البناء

يبحث `flutterenv check` عن هذه ويخبرك كيف تحصل على الناقص، ولا يثبّت شيئًا.

| النظام | يبحث عن |
|---|---|
| ويندوز | ‏Git وVisual Studio وWindows SDK وDeveloper Mode |
| ‏macOS | ‏Git وXcode ومحاكيات iOS وCocoaPods |
| ‏Linux | ‏Git وClang وCMake وNinja وpkg-config وGTK 3 وliblzma وKVM |

رمز الخروج `3` إذا نقص شيء.

## جهاز آخر

```powershell
flutterenv export flutter-environment.json
flutterenv import flutter-environment.json
```

في الملف الإصدارات وأسماء الحزم والمحاكيات. ليس فيه مجلدات ولا أسماء مشاريع ولا تراخيص مقبولة. يعرض `import` ما ينقص هنا مع أوامره، ولا يثبّت شيئًا. في النافذة زر يثبّت حزم Android الناقصة ويسأل عن كل ترخيص.

## صفحات ذات صلة

- [‏Android SDK وJDK](android-sdk-manager.md)
- [كل أوامر `flutterenv`](cli.md#flutterenv)
- [تجهيز جهاز لـ Flutter](tutorials/set-up-flutter.md)

</div>
