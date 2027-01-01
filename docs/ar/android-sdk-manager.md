<div dir="rtl">

# Android SDK وJDK

كل ما يطلبه `flutter doctor` لـ Android دون تثبيت Android Studio. هو الجزء الأول من نافذة [Flutter Environment Manager](environment-manager.md)، والأمر `androidsdk`.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/sdk-home-dark.webp">
  <img src="../images/ar/sdk-home-light.webp" alt="خمس خطوات: JDK وأدوات سطر الأوامر والتراخيص والحزم الأساسية والربط بـ Flutter">
</picture>

## التجهيز في خمس خطوات

تعرض صفحة **البداية** الجاهز والناقص:

1. تثبيت JDK
2. تثبيت Android Command-line Tools
3. قراءة تراخيص Android والموافقة عليها
4. تثبيت الحزم الأساسية
5. ربط الـ SDK والـ JDK بـ Flutter، ثم تشغيل `flutter doctor`

```mermaid
flowchart TD
    flutter[Flutter المثبت] -->|يحدد الإصدارات| choose[الحزم الموصى بها]
    repo[(مستودع Google)] --> choose
    choose --> license{هل قُبل<br>الترخيص؟}
    license -->|لا| you[تقرؤه أنت<br>وتقرر]
    you --> license
    license -->|نعم| load[تنزيل، أو إكمال<br>ما توقف]
    load --> sum{البصمة<br>مطابقة؟}
    sum -->|نعم| ready([ثُبّتت])
    sum -->|لا| old([حُذف الملف<br>وبقي القديم])
```

## الصفحات

| الصفحة | ما تفعله |
|---|---|
| ANDROID FLUTTER | الحزم التي يحتاجها Flutter. تُقرأ الإصدارات الموصى بها من Flutter المثبت |
| كل الحزم | البحث في كل حزم المستودع الرسمي وتثبيتها وتحديثها وإزالتها |
| JDK | ‏Temurin 17 و21 و25، و`JAVA_HOME`، والـ JDK الذي يستخدمه Flutter |
| التراخيص | النص الكامل لكل ترخيص، ويمكن سحب الموافقة أيضًا |
| Flutter والمنصات | ربط الـ SDK، وتشغيل المنصات وإيقافها، واختيار متصفح لـ Flutter web، وتشغيل `flutter doctor` |
| التنزيلات | التقدم والإلغاء والإعادة. التنزيل المتوقف يكمل من مكانه |

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/sdk-packages-dark.webp">
  <img src="../images/ar/sdk-packages-light.webp" alt="حزم Flutter المثبت مع كل إصدارات المنصة">
</picture>

## في الطرفية

```powershell
androidsdk status
androidsdk list "platforms;android-36"
androidsdk install "platforms;android-36" platform-tools
androidsdk update
androidsdk jdk 21
flutter config --jdk-dir "<the folder that was shown>"
```

يعرض `status` الـ SDK وحزمه وما يحتاجه Flutter لديك وإصدارات JDK على الجهاز. في `list` تعني `*` أن الحزمة مثبتة و`^` أن لها تحديثًا. يعرض `--installed` و`--updates` عددًا أقل.

ينزّل `jdk` نسخة Temurin إلى مجلد الأداة. لا يستخدمها Flutter حتى تطلب ذلك بالأمر الذي يُعرض.

### التراخيص في السكربت

يعرض `install` الترخيص ويسأل. لا يستطيع السكربت أن يجيب، فينتهي برمز الخروج `3` ويذكر اسم الترخيص. اقرأه ثم وافق عليه باسمه:

```powershell
androidsdk accept android-sdk-license          # shows the text and asks
androidsdk accept android-sdk-license --yes    # shows the text, no question
```

لا توافق الأدوات على ترخيص بدلًا عنك أبدًا.

<a id="which-jdk"></a>

## أي JDK؟

| JDK | يحتاج Gradle |
|---|---|
| 17 | ‏7.3 أو أحدث |
| **21، الموصى به** | ‏8.5 أو أحدث |
| 25 | ‏9.1 أو أحدث |

إصدار Gradle في المشروع مكتوب في `android/gradle/wrapper/gradle-wrapper.properties`. يقارن [Project Doctor](project-doctor.md) بينهما بدلًا عنك.

## من أين تأتي الملفات

حزم Android من `dl.google.com/android/repository`، وهو المستودع الذي يستخدمه Android Studio. إصدارات JDK من Eclipse Adoptium. تُفحص بصمة كل حزمة قبل تثبيتها، وإذا فشل التثبيت بقي الإصدار القديم مكانه.

دون اتصال تُعرض آخر قائمة حزم مع تاريخها.

ويمكن أن تجعل `sdkmanager` من Google أو Android CLI يقوم بالعمل، من القائمة في صفحة **كل الحزم**.

## ما يغيّره

- مجلد الـ SDK الذي تختاره. دون اختيار هو المجلد المعتاد: `%LOCALAPPDATA%\Android\Sdk` على ويندوز، و`~/Android/Sdk` على Linux، و`~/Library/Android/sdk` على macOS
- ‏`%LOCALAPPDATA%\FlutterSdkManager`: الإعدادات وإصدارات JDK وقائمة الحزم
- ‏`JAVA_HOME` و`CHROME_EXECUTABLE` وإعدادات Flutter، فقط عندما تضغط زرها

إزالة الأدوات تبقي الـ SDK وإصدارات JDK وإعدادات Flutter.

## عند حدوث مشكلة

| الرسالة | ما تفعله |
|---|---|
| البصمة لا تطابق | حُذف الملف. أعد المحاولة. إذا تكرر ذلك فهناك شيء في الشبكة يغيّر الملفات |
| يحتاج ترخيصًا | اقرأه ووافق عليه، كما سبق |
| `! No connection. This is the copy of ...` | القائمة قديمة. اتصل واضغط **تحديث** |
| `(it is a preview, add --previews)` | الحزمة ليست مستقرة بعد. اطلبها فقط إذا أردتها |

المزيد في [حل المشاكل](troubleshooting.md).

## صفحات ذات صلة

- [كل أوامر `androidsdk`](cli.md#androidsdk)
- [تجهيز جهاز لـ Flutter](tutorials/set-up-flutter.md) خطوة بخطوة

</div>
