<div dir="rtl">

# Android SDK Manager

يجهّز ويندوز لبناء تطبيقات Flutter لنظام Android، دون تثبيت Android Studio.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/sdk-manager-dark.png">
  <img src="../images/ar/sdk-manager-light.png" alt="الحزم الموصى بها">
</picture>

## التجهيز في خمس خطوات

تعرض صفحة **البداية** ما هو جاهز وما ينقصك:

1. تثبيت JDK
2. تثبيت Android Command-line Tools
3. قراءة تراخيص Android والموافقة عليها
4. تثبيت الحزم الأساسية
5. ربط الـ SDK والـ JDK بـ Flutter، ثم تشغيل `flutter doctor`

## الصفحات

| الصفحة | وظيفتها |
|---|---|
| ANDROID FLUTTER | الحزم التي يحتاجها Flutter. تُقرأ الإصدارات الموصى بها من نسخة Flutter لديك |
| كل الحزم | البحث والتثبيت والتحديث والحذف لكل حزم المستودع الرسمي |
| JDK | ‏Temurin 17 و21 و25، و`JAVA_HOME`، والـ JDK الذي يستخدمه Flutter |
| التراخيص | النص الكامل لكل ترخيص |
| Flutter والمنصات | ربط الـ SDK، وتشغيل المنصات أو إيقافها، واختيار متصفح Flutter web |
| التنزيلات | التقدم والإلغاء وإعادة المحاولة. التنزيل المتوقف يكمل من مكانه |

## أي JDK أختار؟

| JDK | إصدار Gradle المطلوب |
|---|---|
| 17 | 7.3 أو أحدث |
| **21، الموصى به** | 8.5 أو أحدث |
| 25 | 9.1 أو أحدث |

تجد إصدار Gradle في مشروعك داخل `android/gradle/wrapper/gradle-wrapper.properties`.

## مصدر الملفات

تأتي حزم Android من `dl.google.com/android/repository`، وهو المستودع الذي يستخدمه Android Studio. وتأتي إصدارات الـ JDK من Eclipse Adoptium. تُفحص بصمة كل حزمة قبل تثبيتها، وإذا فشل التثبيت تبقى النسخة القديمة كما هي.

ويمكنك ترك العمل لأداة Google نفسها، `sdkmanager` أو Android CLI، من القائمة في صفحة الحزم.

## ما يغيّره على جهازك

- مجلد الـ SDK الذي تختاره
- `%LOCALAPPDATA%\FlutterSdkManager`: الإعدادات وإصدارات الـ JDK
- `JAVA_HOME` و`CHROME_EXECUTABLE` وإعدادات Flutter، فقط عندما تضغط الزر الخاص بها

لا توافق الأداة على أي ترخيص بدلًا عنك. وعند حذفها يبقى الـ SDK والـ JDK وإعدادات Flutter كما هي.

</div>
