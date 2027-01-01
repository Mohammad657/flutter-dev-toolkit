<div dir="rtl">

# المساهمة

شكرًا لمساعدتك. البلاغات والمساهمات مرحّب بها بالعربية أو الإنجليزية. الإصلاح الصغير يمكن أن يأتي مباشرة في pull request. أما التغيير الأكبر فافتح له issue أولًا، حتى لا يعمل أحد دون فائدة.

## التجهيز

تحتاج إلى Git و[‎.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). وعلى غير ويندوز تحتاج أيضًا إلى PowerShell 7 ‏(`pwsh`). الموقع لا يحتاج إلا Perl، وهو يأتي مع Git for Windows.

```powershell
git clone https://github.com/Mohammad657/flutter-dev-toolkit.git
cd flutter-dev-toolkit
```

## البناء والاختبار

على ويندوز تُختبر طريقتا البناء، وتقارن الثانية نتائجها بالأولى:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File test.ps1
powershell -ExecutionPolicy Bypass -File test-net.ps1
```

على Linux وmacOS:

```bash
pwsh test-net.ps1
```

| السكربت | ما يفعله |
|---|---|
| `build.ps1` | يبني برامج ويندوز الأقدم بمترجم C# الموجود في .NET Framework |
| `test.ps1` | يختبرها. مع `-Gui` يضغط في النوافذ الحقيقية أيضًا، فلا تلمس الماوس |
| `test-net.ps1` | يبني كل شيء ويختبره على ‎.NET 10، ويكتب البرامج في `artifacts/bin`. يشغّل `-Only "contract"` المجموعات التي تحمل هذا الاسم |
| `test-flutter.ps1` | ينشئ عشرين تطبيقًا حقيقيًا ويدخلها إلى السيرفرات المحلية. يحتاج Flutter والإنترنت ونحو خمس دقائق. يحدد `-Flutter <path>` نسخة Flutter. لا يشغّله GitHub بعد |
| `package.ps1` | ينشئ مثبّت النظام الذي يعمل عليه في `dist`. يشغّل `-Test` كل ما فيه. أما `-Install` فيثبّته ويزيله فعلًا، فاستخدمه على جهاز للاختبار فقط |

تستخدم النوافذ في `ui` مكتبة [Avalonia](https://avaloniaui.net)، وينزّل أول بناء حزمها (نحو 280 ميغابايت) من nuget.org. قد ترسل مهام البناء فيها إحصاءات إلى صانعيها، وتوقف السكربتات ذلك. في البناء الذي تشغّله بنفسك اضبط `AVALONIA_TELEMETRY_OPTOUT=1`.

لبناء تطبيقات حقيقية من نافذة Project Doctor، لكل منها JDK خاص، شغّل `DoctorWindowTests <work folder> --real <project> <JDK>`. يحتاج Flutter وAndroid SDK.

## أين تجد كل شيء

| المجلد | المحتوى |
|---|---|
| `flutter_auth_gen/src` | ينشئ `Engine.cs` المشاريع، ويضيف إليها `Features.cs`، والسيرفرات في `AuthServer.cs` و`CustomApi.cs` |
| `flutter_auth_gen/templates` | كود Flutter للمشروع الجديد |
| `flutter_auth_gen/feature_templates` | كود Flutter للميزة الجديدة |
| `android_sdk_manager/src` | الحزم والتراخيص وإصدارات JDK. المنطق منفصل عن النافذة في `App.cs` |
| `core` | العقود وProject Doctor والبيئة ومساحة العمل، على ‎.NET 10 |
| `core/doctor/versions.txt` | جداول الإصدارات الرسمية مع مصدرها وتاريخها |
| `cli` | برنامج صغير لكل أمر |
| `ui` | نوافذ كل الأنظمة: `workspace` و`generator` و`servers` و`sdk` و`doctor`، والمظهر المشترك في `common`. تستخدمها مجلدات `tests` دون شاشة |
| `shared` | المظهر والأيقونات واللغات، و`Os.cs` وفيه كل ما يختلف بين الأنظمة |
| `installer` | ما تُصنع منه المثبّتات الثلاثة |
| `docs`، `site` | الأدلة، والموقع الذي يُصنع منها |
| `examples` | ملفات للأوامر، وتطبيق كامل |

تشرح [البنية الداخلية](architecture.md) كيف تعمل الأجزاء معًا.

## قواعد الكود

- يجب أن تُترجم ملفات مجلدات `src` كـ C# 5: لا `$""` ولا `?.` ولا `nameof`. الكود الموجود في ‎.NET 10 فقط يوضع داخل `#if NET`. ملفات `core` و`cli` و`ui` تستطيع استخدام C# الحديث.
- تأخذ المحركات أسماء البرامج والمجلدات والعمليات من `Os`. لا `.exe` ولا `\` ولا registry دون `Os.Windows`.
- اكتب نص المستخدم بالعربية داخل `Lang.T("...")`، أو `{c:T '...'}` في النوافذ، وأضف نصه الإنجليزي إلى `shared/lang/en.txt`. تفشل الاختبارات دونه.
- ملفات PowerShell التي فيها نص عربي تحتاج UTF-8 مع BOM.
- في النص العربي ضع `\u200E` قبل الكود وبعده، مثل `products/{id}`، وإلا ظهر بترتيب خاطئ.
- بعد تغيير قالب أنشئ مشروعًا وشغّل فيه `flutter analyze` و`flutter test`.
- لا توافق على ترخيص Android في الكود أبدًا. يجب أن يقرأه المستخدم ويوافق عليه بنفسه.

## التوثيق

الأدلة ملفات Markdown في `docs`، ونظيراتها العربية في `docs/ar`. قائمة الصفحات في `site/nav.txt`. ابنِ الموقع وشاهده:

```bash
perl site/build.pl
perl site/serve.pl
```

ثم افتح <http://localhost:8080/flutter-dev-toolkit/>. يتوقف البناء إذا لم يوجد رابط أو صورة أو عنوان.

```bash
perl site/check.pl
```

يجد هذا الفحص ما أصبح قديمًا: خيارًا غير موثّق، أو قيمة افتراضية تختلف عن الكود، أو ترجمة ناقصة، أو إصدارًا أو اسم ملف خاطئًا.

| بعد تغيير | افعل هذا |
|---|---|
| أمر أو نص مساعدته | يكتب `perl site/sync.pl <folder with the programs>` نص المساعدة في الدليلين |
| مفتاح في ملف إعدادات | أضفه إلى `docs/generator-options.md` أو `docs/server-options.md` وإلى النظير العربي |
| دليل | غيّر اللغتين. يجب أن يتطابق الكود والعناوين |
| نافذة | التقط الصور من جديد، راجع `site/shots/Shots.cs` |
| اسم الموقع أو شعاره | غيّر `site/brand.txt`. الاسم موجود أيضًا في الأدلة والمثبّتات والنوافذ |
| شكل الموقع | يصنع `site/pictures.html` اللافتة والصور الزجاجية من جديد |

## Pull requests

اجعل كل pull request لتغيير واحد، واذكر ما يختلف على المستخدم، وأضف اختبارًا له. لا تضع أبدًا توكنات أو كلمات مرور أو بيانات عملاء حقيقية.

مشاكل الأمان لا تُكتب في issue. راجع [SECURITY.md](../../SECURITY.md).

## نشر إصدار

هذا لصاحب المشروع.

1. حدّث `Version` في `installer/setup.txt`، و`CHANGELOG.md` مع نظيره العربي، و`RELEASE.md`.
2. شغّل `perl site/check.pl`، فهو يقارن بين هذه الأماكن.
3. ادفع وسمًا مثل `v1.3.0`.

يبني GitHub Actions مثبّتات الأنظمة الثلاثة ويختبرها وينشرها. ويُنشر الموقع عندما يصل تغيير فيه إلى `main`.

</div>
