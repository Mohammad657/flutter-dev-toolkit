<div dir="rtl">

# Project Doctor

يخبرك هل يناسب مشروع Flutter موجود الأدوات المثبتة على جهازك، قبل أن يفشل البناء برسالة طويلة. الفحص يقرأ الملفات فقط ولا يغيّر شيئًا في المشروع. الإصلاح والـ Profiles أوامر منفصلة.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/project-doctor-dark.png">
  <img src="../images/ar/project-doctor-light.png" alt="مشروع لا يناسبه إصدارا Gradle وJDK">
</picture>

> [!NOTE]
> ‏Project Doctor نسخة أولية. هو في [الحزمة الجديدة](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest) وليس في المثبّتات. لبنائه من المصدر استخدم [‎.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). ينزّل أول بناء حزم Avalonia من nuget.org.

</div>

```powershell
dotnet run --project ui/doctor                                   # the window
dotnet run --project cli/projectdoctor -- C:\path\to\my_app      # the terminal program
```

<div dir="rtl">

## النافذة

| الصفحة | ماذا تفعل |
|---|---|
| الفحص | نتيجة كل جزء. الأزرار تبدّل JDK أو Flutter، أو تثبّت حزمة ناقصة، أو تصلح الإصدارات في المشروع |
| أدوات المشروع | نسخة أخرى من Flutter أو JDK أو Android SDK لهذا المشروع وحده |
| تجربة البناء | بناء حقيقي بالأمر `flutter build apk --debug` بعد موافقتك فقط، ونتيجته منفصلة عن الفحص |

قبل الإصلاح ترى كل سطر سيتغير، وقبل التنزيل ترى الحزمة وحجمها وترخيصها.

## ماذا يقارن؟

| الجزء | يُقارن مع |
|---|---|
| Flutter وDart | ‏`pubspec.yaml` و`pubspec.lock` والإصدار الذي يثبّته FVM |
| Gradle | ‏Android Gradle Plugin، وحدود إصدار Flutter لديك |
| Android Gradle Plugin | ‏`compileSdk`، وحدود إصدار Flutter لديك |
| Kotlin | ‏Gradle وAndroid Gradle Plugin |
| JDK | ‏Gradle وAndroid Gradle Plugin وFlutter. يجد JDK الذي يستخدمه Flutter فعلًا |
| Android SDK | المجلد، والحزم التي يحتاجها المشروع، والترخيص |

يقرأ ملفات Gradle بلغتي Groovy وKotlin، و`gradle.properties` و`local.properties` وGradle wrapper وملفات Version Catalog.

## النتائج

| النتيجة | معناها |
|---|---|
| ✅ متوافق | الإصدارات تعمل معًا |
| ⚠️ يحتاج انتباهًا | قد يعمل، لكنه يحتاج مراجعة |
| ❌ غير متوافق | سيتوقف البناء على الأغلب |
| ⬇️ غير مثبت | شيء مطلوب غير موجود على الجهاز |
| ❔ تعذّر التحقق | لم يمكن فحصه، والأداة لا تخمّن |

مع كل مشكلة تجد السبب والحل والمصدر الرسمي، والإصدارات المثبتة لديك التي تصلح بديلًا. وإذا لم يحدد المشروع إصدارًا دقيقًا، يُعرض النطاق المناسب.

## الخيارات

| الخيار | ماذا يفعل |
|---|---|
| `--problems` | يعرض ما يحتاج انتباهًا فقط |
| `--json` | النتيجة بصيغة للسكربتات وأدوات الذكاء الاصطناعي |
| `--flutter` | يشغّل أيضًا `flutter doctor -v` و`flutter analyze --suggestions`. الأمر الثاني يكتب ملفات، لذلك يعمل على نسخة مؤقتة من ملفات Gradle |
| `--offline` | لا ينزّل القائمة الرسمية لإصدارات Flutter |

رموز الخروج: `0` لا يوجد شيء غير متوافق أو ناقص، و`1` فشل الفحص، و`2` استخدام خاطئ، و`3` يوجد شيء غير متوافق أو ناقص.

## إصلاح ملفات المشروع

يقترح الأمر `projectdoctor fix <folder>` إصدارات متوافقة من Gradle وAndroid Gradle Plugin وKotlin، ويصحح `compileSdk` و`minSdk` عندما يسببان مشكلة. يعرض كل سطر سيتغير ويسألك قبل الكتابة، ويحفظ نسخة من الملفات خارج المشروع.

يعيد الأمر `projectdoctor undo <folder>` الملفات كما كانت، ويتوقف إذا عدّلت أحدها بعد الإصلاح.

لا تتغير إلا الإصدارات المكتوبة كنص بسيط. وما عداها يُعرض عليك ما تفعله بنفسك.

## أدوات مختلفة لكل مشروع

يعطي الـ Profile مشروعًا واحدًا نسخة خاصة من Flutter أو JDK أو Android SDK:

</div>

```powershell
projectdoctor profile C:\apps\old_app --flutter C:\flutter_3_22 --jdk C:\jdk-17
projectdoctor run C:\apps\old_app -- flutter build apk
```

<div dir="rtl">

لا يستخدم الـ Profile إلا البرامج التي تشغّلها بالأمر `projectdoctor run`. يبقى `JAVA_HOME` و`PATH` و`flutter config` كما هي، فيعمل مشروعان في الوقت نفسه بإصدارات مختلفة. ويكتب Flutter مساراته في `android/local.properties` داخل المشروع كعادته.

الخيار `--clear` يحذف الـ Profile.

## الحدود

- النتيجة الجيدة لا تضمن نجاح البناء. لا تُفحص الإضافات ولا كود التطبيق.
- ملفات Gradle برامج. القيمة المحسوبة نتيجتها «تعذّر التحقق»، ولا تُقرأ القيم التي تغيّرها الـ flavors.
- جداول الإصدارات من الصفحات الرسمية لـ Gradle وAndroid وKotlin، وقُرئت في 2026-12-30. الإصدار الأحدث منها نتيجته «تعذّر التحقق».
- لا يعرف Android Studio والمحررات الأخرى الـ Profile عندما تبدأ البناء من داخلها.
- تُقارن إصدارات Android فقط. مشاريع iOS والويب وسطح المكتب يُفحص فيها Flutter وDart.

لا يُرسل أي شيء عن مشروعك. الاتصال الوحيد هو تنزيل قائمة إصدارات Flutter العامة، مرة في اليوم على الأكثر.

</div>
