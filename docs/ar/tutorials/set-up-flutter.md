<div dir="rtl">

# تجهيز جهاز لـ Flutter

جهّز الجهاز حتى يجد `flutter doctor` كل ما يلزم لـ Android، دون Android Studio.

| | |
|---|---|
| **الهدف** | ‏JDK وحزم Android التي يحتاجها Flutter لديك |
| **تحتاج** | [الأدوات](../installation.md) وGit ونحو 3 غيغابايت من المساحة |
| **الصعوبة** | سهل |

## 1. ثبّت Flutter

إذا لم يكن Flutter لديك فاتبع [الدليل الرسمي](https://docs.flutter.dev/get-started/install)، وأضف مجلد `bin` إلى `PATH`. افتح طرفية جديدة وتأكد:

```powershell
flutter --version
```

لا تثبّت الأدوات أول Flutter. لكنها تستطيع لاحقًا [تنزيل إصدارات أخرى](../environment-manager.md#flutter-versions) بجانبه.

## 2. اعرف ما ينقص

```powershell
androidsdk status
```

على جهاز جديد يبدو هكذا:

```text
Android SDK   C:\Users\you\AppData\Local\Android\Sdk   (not there yet)
Flutter       3.50.4   C:\src\flutter
  needs         platforms;android-36         missing
  needs         ndk;28.2.13676358            missing
JDK           not found
```

## 3. ثبّت JDK

```powershell
androidsdk jdk 21
```

في آخر سطر من المخرجات الأمر الذي يجعل Flutter يستخدمه. شغّل ذلك السطر:

```powershell
flutter config --jdk-dir "C:\Users\you\AppData\Local\FlutterSdkManager\jdk\temurin-21"
```

## 4. ثبّت حزم Android

استخدم الإصدارات التي ذكرها `status`:

```powershell
androidsdk install "cmdline-tools;latest" platform-tools "platforms;android-36" "build-tools;36.0.0" "ndk;28.2.13676358"
```

تعرض الأداة القائمة مع الأحجام، ثم ترخيص Android. اقرأه واكتب `yes` إذا وافقت. لا يُثبَّت شيء في غير ذلك.

> [!TIP]
> تفعل النافذة الخطوات من 2 إلى 5 بالأزرار: افتح **Flutter Environment Manager** واتبع صفحة **البداية**.

## 5. اربط الـ SDK بـ Flutter

```powershell
flutter config --android-sdk "$env:LOCALAPPDATA\Android\Sdk"
```

## تحقق من النتيجة

```powershell
flutter doctor
```

بجانب سطر **Android toolchain** علامة خضراء. ويقول `androidsdk status` الآن `installed` بجانب السطرين اللذين يبدآن بـ `needs`.

لتشغيل محاكٍ أيضًا:

```powershell
androidsdk install emulator "system-images;android-36;google_apis;x86_64"
flutterenv create Pixel_9 --image "system-images;android-36;google_apis;x86_64" --model pixel_9
flutterenv start Pixel_9
```

ينتظر `start` حتى يصبح Android جاهزًا، ويطبع اسم الجهاز مثل `emulator-5554`.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| `The license ... is not accepted yet` ورمز الخروج `3` | شُغّل الأمر في سكربت. شغّل `androidsdk accept android-sdk-license` في طرفية |
| ما زال `flutter doctor` لا يجد التراخيص | يشمل فحصه تراخيص أكثر. شغّل `flutter doctor --android-licenses` |
| المحاكي بطيء جدًا | فعّل المحاكاة الافتراضية (virtualization) في BIOS |
| يستخدم Flutter ‏JDK آخر | شغّل سطر `flutter config --jdk-dir` من الخطوة 3 مرة أخرى |

## صفحات ذات صلة

- [‏Android SDK وJDK](../android-sdk-manager.md)
- التالي: [إنشاء تطبيق بتسجيل دخول](generate-an-app.md)

</div>
