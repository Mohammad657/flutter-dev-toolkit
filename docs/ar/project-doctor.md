<div dir="rtl">

# Project Doctor

يخبرك هل يناسب مشروع Flutter موجود أدوات جهازك، قبل أن يفشل البناء بخطأ طويل. يقرأ الفحص الملفات فقط ولا يغيّر شيئًا في المشروع. أما الإصلاح والـ profile فأوامر منفصلة.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/doctor-dark.webp">
  <img src="../images/ar/doctor-light.webp" alt="إصدار Gradle أقدم مما يحتاجه Android Gradle Plugin، والـ JDK أحدث مما يقبله Gradle">
</picture>

```powershell
projectdoctor C:\path\to\my_app
```

## ما الذي يقارنه

| الجزء | يُقارن بـ |
|---|---|
| ‏Flutter وDart | ‏`pubspec.yaml` و`pubspec.lock` والإصدار الذي يثبّته FVM |
| ‏Gradle | ‏Android Gradle Plugin، وحدود إصدار Flutter لديك |
| ‏Android Gradle Plugin | ‏`compileSdk`، وحدود إصدار Flutter لديك |
| ‏Kotlin | ‏Gradle وAndroid Gradle Plugin |
| ‏JDK | ‏Gradle وAndroid Gradle Plugin وFlutter. يجد الـ JDK الذي يستخدمه Flutter فعلًا |
| ‏Android SDK | المجلد، والحزم التي يحتاجها المشروع، والترخيص |

يقرأ ملفات Gradle بلغتي Groovy وKotlin، و`gradle.properties` و`local.properties` وGradle wrapper وversion catalogs.

## النتائج

| النتيجة | المعنى |
|---|---|
| ✅ متوافق | تعمل الإصدارات معًا |
| ⚠️ يحتاج انتباهًا | قد يعمل، لكنه يحتاج نظرة |
| ❌ غير متوافق | سيتوقف البناء على الأغلب |
| ⬇️ غير مثبت | شيء ناقص على الجهاز |
| ❔ تعذّر التحقق | لم يمكن فحصه، والأداة لا تخمّن |

تأتي كل مشكلة مع سببها وحلها ومصدرها الرسمي، والإصدارات الموجودة على جهازك التي تصلح. إذا لم يحدد المشروع إصدارًا بعينه رأيت النطاق المناسب.

## الخيارات

| الخيار | ما يفعله |
|---|---|
| `--problems` | يعرض ما يحتاج انتباهًا فقط |
| `--json` | النتيجة للسكربتات ووكلاء البرمجة |
| `--flutter` | يشغّل أيضًا `flutter doctor -v` و`flutter analyze --suggestions`. يكتب الثاني ملفات، لذلك يعمل في نسخة مؤقتة من ملفات Gradle |
| `--offline` | لا يحمّل قائمة إصدارات Flutter الرسمية |

رموز الخروج: `0` لا شيء غير متوافق أو ناقص، و`1` فشل الفحص، و`2` استخدام خاطئ، و`3` يوجد شيء غير متوافق أو ناقص.

## أصلح البيئة أو المشروع

يسأل **إصلاح التوافق** أين يكون التغيير.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/doctor-fix-dark.webp">
  <img src="../images/ar/doctor-fix-light.webp" alt="السؤال عن مكان الإصلاح: في البيئة أو في المشروع">
</picture>

```mermaid
flowchart TD
    check[الفحص] --> where{أين يكون<br>الإصلاح؟}
    where -->|البيئة| find[البحث عن Flutter وJDK<br>يقبلان المشروع]
    where -->|المشروع| diff[عرض الإصدارات الجديدة<br>سطرًا سطرًا]
    find --> profile([profile لهذا<br>المشروع وحده])
    diff --> copy[حفظ نسخة] --> write([تتغير الملفات])
    write -.->|تراجع| check
    profile -.->|مسح| check
```

- **في البيئة:** أدوات أخرى لهذا المشروع وحده. تبحث الأداة عن إصدار Flutter يقبل Gradle وAndroid Gradle Plugin وKotlin في المشروع، على هذا الجهاز أولًا ثم في الإصدارات الرسمية، وعن JDK مناسب. تبقى ملفات المشروع وكل المشاريع الأخرى كما هي.
- **في المشروع:** إصدارات جديدة في ملفاته.

يُنزَّل Flutter الجديد بجانب الحالي في المجلد الذي يستخدمه FVM، ويأخذ ذلك عدة دقائق. أما المشكلة بين ملفين في المشروع، مثل Gradle أقدم مما يحتاجه Android Gradle Plugin فيه، فتُحل في المشروع فقط.

### في الطرفية

```powershell
projectdoctor fix my_app                 # new versions in the files
projectdoctor fix my_app --environment   # other tools for this project
projectdoctor undo my_app                # puts the files back
```

يقترح `fix` إصدارات من Gradle وAndroid Gradle Plugin وKotlin تعمل معًا، ويصحح `compileSdk` و`minSdk` إذا سببا مشكلة. يعرض كل سطر يتغير ويسأل قبل الكتابة. في السكربت لا يُكتب شيء دون `--yes`.

تُحفظ نسخة من الملفات خارج المشروع. يتوقف `undo` إذا عدّلت أحد الملفات بعد الإصلاح، ويكتب `--force` فوق تعديلاتك.

لا تتغير إلا الإصدارات المكتوبة كنص بسيط. في غيرها ترى ما عليك فعله بنفسك.

<a id="other-tools-for-one-project"></a>

## أدوات أخرى لمشروع واحد

يعطي الـ profile مشروعًا واحدًا Flutter أو JDK أو Android SDK خاصًا به:

```powershell
projectdoctor profile C:\apps\old_app --flutter C:\flutter_3_22 --jdk C:\jdk-17
projectdoctor run C:\apps\old_app -- flutter build apk
```

دون خيارات يعرض `profile` الاختيار الحالي، ويزيله `--clear`. في النافذة هو صفحة **أدوات المشروع**.

يبقى `JAVA_HOME` و`PATH` و`flutter config` كما هي، فيمكن أن يعمل مشروعان في الوقت نفسه بإصدارات مختلفة. ويظل Flutter نفسه يكتب مساراته في `android/local.properties` كما يفعل دائمًا.

> [!IMPORTANT]
> لا يستخدم الـ profile إلا البرامج التي تشغّلها بـ `projectdoctor run`، أو من الطرفية التي تفتحها صفحة **أدوات المشروع** على ويندوز. لا يعرفه Android Studio ولا المحررات الأخرى.

## تجربة البناء

تشغّل هذه الصفحة في النافذة بناءً حقيقيًا بالأمر `flutter build apk --debug` بعد موافقتك فقط. إذا كانت للتطبيق Flavors فهي تبني `dev`، أو أولها. نتيجته منفصلة عن الفحص، لأنه قد يأخذ دقائق وقد ينزّل Gradle ملفات.

## الحدود

- النتيجة الجيدة لا تضمن نجاح البناء. لا تُفحص الإضافات ولا كودك.
- ملفات Gradle برامج. القيمة المحسوبة نتيجتها «تعذّر التحقق»، ولا تُقرأ القيم التي يغيّرها flavor.
- جداول الإصدارات من الصفحات الرسمية لـ Gradle وAndroid وKotlin، وقُرئت في 2026-12-30. الإصدار الأحدث من الجداول نتيجته «تعذّر التحقق».
- تُقارن إصدارات Android فقط. أما مشاريع iOS والويب وسطح المكتب فيُفحص فيها Flutter وDart.

لا يُرسل شيء عن مشروعك إلى أي مكان. يحمّل الفحص قائمة إصدارات Flutter العامة مرة واحدة في اليوم على الأكثر. ويسأل الإصلاح في البيئة GitHub عن حدود إصدارات Flutter، ولا يرسل إلا أرقامها.

## صفحات ذات صلة

- [تشخيص مشروع](tutorials/diagnose-a-project.md) خطوة بخطوة
- [كل أوامر `projectdoctor`](cli.md#projectdoctor)

</div>
