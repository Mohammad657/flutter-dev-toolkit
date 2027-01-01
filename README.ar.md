<a name="top"></a>

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/banner-dark.svg">
  <img src="assets/readme/ar/banner-light.svg" alt="Flutter Dev Toolkit. من عقد الـ API إلى تطبيق Flutter مجرَّب." width="100%">
</picture>
</p>

<div align="center" dir="rtl">

**أنشئ تطبيق Flutter بتسجيل دخول كامل، وشغّل له سيرفرًا محليًا يفشل حين تطلب، واعرف لماذا لا يُبنى مشروعك.**<br>
خمس نوافذ وسبعة أوامر في مثبّت مجاني واحد.

<a href="https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest"><img src="assets/readme/ar/download.svg" alt="نزّل الأدوات" height="48"></a>

**[الموقع](https://mohammad657.github.io/flutter-dev-toolkit/ar/)** &nbsp;·&nbsp; **[التوثيق](docs/ar/README.md)** &nbsp;·&nbsp; **[ابدأ الآن](#quick-start)** &nbsp;·&nbsp; **[أبلغ عن خطأ](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose)**

[![آخر إصدار](https://img.shields.io/github/v/release/Mohammad657/flutter-dev-toolkit?label=release&labelColor=14223a&color=1273de)](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest)
[![حالة البناء](https://img.shields.io/github/actions/workflow/status/Mohammad657/flutter-dev-toolkit/build.yml?branch=main&label=build&labelColor=14223a)](https://github.com/Mohammad657/flutter-dev-toolkit/actions/workflows/build.yml)
[![الأنظمة](https://img.shields.io/badge/platforms-Windows%20%7C%20Linux%20%7C%20macOS-1273de?labelColor=14223a)](#download)
[![الرخصة: MIT](https://img.shields.io/badge/license-MIT-1273de?labelColor=14223a)](LICENSE)
[![المساهمات مرحّب بها](https://img.shields.io/badge/pull_requests-welcome-1273de?labelColor=14223a)](docs/ar/contributing.md)

[English](README.md) &nbsp;|&nbsp; العربية

</div>

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/screenshots/overview-dark.webp">
  <img src="assets/readme/ar/screenshots/overview-light.webp" alt="ثلاث نوافذ من الأدوات: مساحة العمل بخطواتها السبع، ومراقبة الطلبات في Auth Test Servers، وProject Doctor" width="100%">
</picture>
</p>

<div dir="rtl">

## لماذا Flutter Dev Toolkit؟

| ما يعطّلك | ما تفعله الأدوات |
|---|---|
| تكتب كود تسجيل الدخول من جديد لكل تطبيق، وتجديد التوكن أكثر ما ينكسر فيه | تكتبه من مثال واحد للطلب والرد، مع اختبارات للتجديد المتزامن وانقطاع الشبكة |
| السيرفر غير جاهز، أو لا يعطيك الخطأ الذي تريد أن تراه | تشغّل سيرفرًا على جهازك، تُنهي فيه التوكن أو تقطع الاتصال متى شئت |
| مشروع من السنة الماضية يتوقف في Gradle برسالة طويلة | تسمّي الإصدارات التي لا تتوافق، مع السبب والمصدر الرسمي، وتصلحها |
| البناء لـ Android يعني تجهيز JDK وSDK وتراخيص | تثبّت ما يطلبه إصدار Flutter عندك، دون Android Studio |

التطبيق المولَّد كود Flutter عادي، لا يعتمد على أي حزمة من هذه الأدوات. ولا حساب ولا تتبّع.

## تعرّف على الأدوات

| الأداة | لماذا تستخدمها | تفتحها من |
|---|---|---|
| **[مساحة العمل](#workspace)** | الطريق كله من العقد إلى السيرفر الحقيقي. [الدليل](docs/ar/workspace.md) | نافذة أو `workspace` |
| **[Flutter Auth Generator](#auth-generator)** | تطبيقات بتسجيل دخول، وميزات جديدة لها. [الدليل](docs/ar/auth-generator.md) | نافذة أو `authgen` |
| **[Auth Test Servers](#auth-test-servers)** | سيرفرات محلية للدخول والبيانات والأخطاء. [الدليل](docs/ar/auth-test-servers.md) | نافذة أو `authserver` |
| **[عقود الـ API](#api-contracts)** | من OpenAPI وSwagger وPostman إلى سيرفر أو تطبيق. [الدليل](docs/ar/api-contracts.md) | ثلاث نوافذ أو `apicontract` |
| **[Android SDK Manager](#android-sdk)** | حزم Android وتراخيصها وإصدارات JDK. [الدليل](docs/ar/android-sdk-manager.md) | نافذة أو `androidsdk` |
| **[Flutter Environment Manager](#environment-manager)** | إصدارات Flutter والأجهزة ومساحة القرص. [الدليل](docs/ar/environment-manager.md) | النافذة نفسها أو `flutterenv` |
| **[Project Doctor](#project-doctor)** | الإصدارات التي لا تعمل معًا. [الدليل](docs/ar/project-doctor.md) | نافذة أو `projectdoctor` |

تعمل كل أداة وحدها، على ويندوز وLinux وmacOS، بالعربية والإنجليزية.

## كيف تعمل معًا

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/workflow-dark.svg">
  <img src="assets/readme/ar/workflow-light.svg" alt="يصير عقد الـ API سيرفرًا تجريبيًا محليًا وتطبيق Flutter. يفحص Project Doctor التطبيق، وتصل الاختبارات بين الاثنين، وبعد المقارنة ينتقل التطبيق إلى السيرفر الحقيقي." width="100%">
</picture>
</p>

عقد واحد يصنع السيرفر والتطبيق معًا، فيتفقان من أول تشغيل. ولا يدخل عنوان السيرفر الحقيقي إلى التطبيق إلا بعد مقارنة ردوده بالعقد.

<a name="quick-start"></a>

## البداية السريعة

تحتاج إلى [الأدوات](#download) و[Flutter](https://docs.flutter.dev/install) وGit.

**1.** على ويندوز أضف الأوامر إلى هذه الطرفية. وهي جاهزة على Linux وmacOS، لكن اسم `workspace` هناك `flutter-workspace`.

<div dir="ltr">

```powershell
$env:Path += ";$env:LOCALAPPDATA\Programs\FlutterDevToolkit"
```

</div>

**2.** خذ ملف OpenAPI أو Swagger أو Postman لديك، أو [`shop-api.yaml`](examples/shop-api.yaml) من هذا المستودع، ونفّذ:

<div dir="ltr">

```powershell
workspace new shop
cd shop
workspace contract ../shop-api.yaml
workspace server                       # a local backend with its data
workspace app my_shop                  # a Flutter app with every feature
workspace test                         # signs in and reads every list
```

</div>

**3.** شغّل السيرفر بالأمر `workspace start`، ثم افتح التطبيق من طرفية ثانية:

<div dir="ltr">

```powershell
cd shop/my_shop
flutter run --flavor dev
```

</div>

تفضّل النوافذ، أو ليس لديك عقد؟ يصنع دليل [البداية السريعة](docs/ar/quick-start.md) تطبيقًا في نحو عشر دقائق دون طرفية.

## الأدوات

<a name="workspace"></a>

### <img src="docs/images/icon-workspace.png" alt="" width="26" align="top"> مساحة العمل

سبع خطوات تأخذك من العقد إلى تطبيق يعمل مع سيرفره الحقيقي.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/screenshots/workspace-dark.webp">
  <img src="assets/readme/ar/screenshots/workspace-light.webp" alt="تسأل نافذة مساحة العمل عن اسم التطبيق الجديد وإدارة الحالة والمودلز" width="100%">
</picture>
</p>

- تقرأ OpenAPI وSwagger وPostman، وتصنع ميزة لكل جزء من العقد
- تجمع كل شيء في ملف `workspace.json` واحد بلا توكنات، مكانه Git
- تعرض الجديد حين يتغيّر العقد، وتضيفه وحده إلى السيرفر والتطبيق
- ترفض الانتقال إلى السيرفر الحقيقي ما دام هناك فرق قد يكسر التطبيق

<div dir="ltr">

```powershell
workspace backend https://api.example.com --token-env SHOP_TOKEN    # sends only GET
workspace switch                                                    # shows the change first
```

</div>

**[الدليل](docs/ar/workspace.md)** &nbsp;·&nbsp; [الانتقال إلى السيرفر الحقيقي](docs/ar/tutorials/move-to-the-real-backend.md)

<a name="auth-generator"></a>

### <img src="docs/images/icon-auth.png" alt="" width="26" align="top"> Flutter Auth Generator

يكتب مشروع Flutter بتسجيل دخول كامل من أمثلة الـ API لديك.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/screenshots/generator-dark.webp">
  <img src="assets/readme/ar/screenshots/generator-light.webp" alt="مثال لطلب تسجيل الدخول ورده. يجد المولّد فيهما التوكن والمستخدم وحقول النموذج" width="100%">
</picture>
</p>

| جزء التطبيق | ما تختاره |
|---|---|
| تسجيل الدخول | JWT وOAuth2 وOpenID Connect مع PKCE، ورمز برسالة أو بريد، وSession Cookie وAPI Key وBasic Auth |
| الجلسة | تجديد تلقائي، مرة واحدة لكل الطلبات المنتظرة. وانقطاع الشبكة لا يُخرج المستخدم |
| البنية | Clean Architecture مع Cubit أو Bloc أو Riverpod، ومودلز عادية أو JSON Serializable أو Freezed |
| الميزات | قوائم بصفحات وبحث وتصفية، ونماذج، ورفع وتنزيل، وWebSocket وServer-Sent Events |
| التشغيل | بيئات dev وstaging وprod، والعمل دون اتصال، والاختبارات |

<div dir="ltr">

```powershell
authgen create project.json          # a new app, analyzed and tested
authgen feature-diff feature.json    # every new line, before it is written
authgen feature feature.json         # adds the feature
```

</div>

اقرأ تطبيقًا مولَّدًا كاملًا في [`examples/shop_app`](examples/shop_app)، أو جرّب [`project.json`](examples/project.json).

**[الدليل](docs/ar/auth-generator.md)** &nbsp;·&nbsp; [المشروع المولَّد](docs/ar/generated-project.md) &nbsp;·&nbsp; [إضافة الميزات](docs/ar/add-features.md) &nbsp;·&nbsp; [كل الإعدادات](docs/ar/generator-options.md)

<a name="auth-test-servers"></a>

### <img src="docs/images/icon-server.png" alt="" width="26" align="top"> Auth Test Servers

سيرفرات على جهازك لثمانية أنواع من تسجيل الدخول، تعمل مع أي تطبيق، بـ Flutter أو بغيره.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/screenshots/servers-dark.webp">
  <img src="assets/readme/ar/screenshots/servers-light.webp" alt="مراقبة السيرفر التجريبي: يرجع طلب بالرد 401، فيتجدّد التوكن، ثم ينجح الطلب" width="100%">
</picture>
</p>

- تُنهي التوكنات والجلسات بزر واحد، أو تشغّل سيناريو مثل رفض التجديد
- تقدّم مساراتك أنت بشروط وتأخير وأخطاء
- تحفظ بيانات تتغيّر فعلًا، بصفحات وبحث وأدوار، وفي SQLite إن شئت
- ترسل رسائل حيّة عبر WebSocket وServer-Sent Events
- تصف نفسها في Swagger وScalar، وتخفي التوكنات وكلمات المرور من السجل

<div dir="ltr">

```powershell
authserver jwt_refresh --scenario refresh_fails    # does your app go back to the sign-in page?
```

</div>

<details>
<summary><b>شاهد التوكن ينتهي ثم يعود</b></summary>

<br>

<img src="docs/images/ar/token-refresh.webp" alt="ينتهي توكن السيرفر التجريبي، فيرجع الطلب التالي 401، ثم يعطي التجديد توكنًا جديدًا وينجح الطلب" width="100%">

عمر هذا التوكن خمس ثوانٍ. يرجع الطلب التالي `401`، ويعطي التجديد توكنًا جديدًا، ثم ينجح الطلب.

</details>

**[الدليل](docs/ar/auth-test-servers.md)** &nbsp;·&nbsp; [البيانات والاتصالات الحيّة](docs/ar/test-server-data.md) &nbsp;·&nbsp; [مساراتك الخاصة](docs/ar/test-server-endpoints.md) &nbsp;·&nbsp; [‏Docker وCI](docs/ar/automation.md)

<a name="api-contracts"></a>

### <img src="assets/readme/icons/contracts.svg" alt="" width="26" align="top"> عقود الـ API

تقرأ وصف الـ API، وتحوّله إلى شيء يعمل.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/screenshots/contracts-dark.webp">
  <img src="assets/readme/ar/screenshots/contracts-light.webp" alt="طلبات ملف OpenAPI، مختارة لتصير ميزات في التطبيق" width="100%">
</picture>
</p>

- تقرأ OpenAPI 3 وSwagger 2 وPostman 2، وتحوّل بينها
- تصنع المسارات والبيانات للسيرفرات التجريبية، أو الميزات للتطبيق
- تكشف ما سيفقده التطبيق في نسخة أخرى من العقد، أو في سيرفر يعمل

<div dir="ltr">

```powershell
apicontract mock shop-api.yaml --project servers.json --data
apicontract compare shop-api.yaml https://api.example.com/openapi.json
```

</div>

**[الدليل](docs/ar/api-contracts.md)** &nbsp;·&nbsp; [استيراد OpenAPI](docs/ar/tutorials/import-openapi.md) &nbsp;·&nbsp; [استيراد Postman](docs/ar/tutorials/import-postman.md)

<a name="android-sdk"></a>

### <img src="docs/images/icon-sdk.png" alt="" width="26" align="top"> Android SDK Manager

كل ما يطلبه `flutter doctor` على Android، دون تثبيت Android Studio.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/screenshots/android-dark.webp">
  <img src="assets/readme/ar/screenshots/android-light.webp" alt="الحزم التي يحتاجها Flutter المثبّت، مع كل إصدارات منصة Android" width="100%">
</picture>
</p>

- يقرأ الإصدارات الموصى بها من Flutter الموجود عندك
- يثبّت Temurin JDK بإصدار 17 أو 21 أو 25، وكل حزم المستودع الرسمي
- يعرض كل ترخيص كاملًا. القرار لك، ويمكنك التراجع عنه
- يتحقق من كل تنزيل، ويكمل التنزيل الذي توقف

<div dir="ltr">

```powershell
androidsdk status
androidsdk install "platforms;android-36" platform-tools
androidsdk jdk 21
```

</div>

**[الدليل](docs/ar/android-sdk-manager.md)** &nbsp;·&nbsp; [جهّز جهازك لـ Flutter](docs/ar/tutorials/set-up-flutter.md)

<a name="environment-manager"></a>

### <img src="docs/images/icon-sdk.png" alt="" width="26" align="top"> Flutter Environment Manager

إصدارات Flutter والهواتف والمحاكيات ومساحة القرص، في نافذة Android SDK نفسها.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/screenshots/environment-dark.webp">
  <img src="assets/readme/ar/screenshots/environment-light.webp" alt="هاتف جاهز، وآخر ينتظر الإذن، والاقتران بلا سلك، ومحاكي" width="100%">
</picture>
</p>

- يحفظ عدة إصدارات من Flutter جنبًا إلى جنب، في المجلد الذي يستخدمه FVM
- يشغّل المحاكيات وينشئها، ويربط الهواتف، ويقرأ Logcat
- يقيس ما يحتفظ به Gradle وPub وAndroid، ويحمي ما تحتاجه مشاريعك
- ينقل الإعداد إلى جهاز آخر بملف واحد

<div dir="ltr">

```powershell
flutterenv install 3.35.0
flutterenv use 3.35.0 --project my_shop --yes
flutterenv space                                 # deletes nothing
```

</div>

**[الدليل](docs/ar/environment-manager.md)**

<a name="project-doctor"></a>

### <img src="docs/images/icon-doctor.png" alt="" width="26" align="top"> Project Doctor

يقارن المشروع بجهازك قبل أن يفشل البناء. والفحص لا يغيّر شيئًا.

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/screenshots/doctor-dark.webp">
  <img src="assets/readme/ar/screenshots/doctor-light.webp" alt="يوضح Project Doctor أن Gradle قديم وأن الـ JDK أحدث من اللازم، مع حل لكل منهما" width="100%">
</picture>
</p>

- يقارن Flutter وDart وGradle وAndroid Gradle Plugin وKotlin والـ JDK والـ Android SDK
- يعطيك لكل مشكلة سببها وحلها وصفحتها الرسمية
- يصلح ملفات المشروع بعد عرض كل سطر، ويمكنه التراجع
- أو يترك الملفات كما هي، ويعطي هذا المشروع وحده Flutter وJDK خاصين به

<div dir="ltr">

```powershell
projectdoctor old_app --problems
projectdoctor fix old_app                  # new versions in its files
projectdoctor fix old_app --environment    # other tools for this project only
```

</div>

**[الدليل](docs/ar/project-doctor.md)** &nbsp;·&nbsp; [شخّص مشروعًا](docs/ar/tutorials/diagnose-a-project.md)

<a name="command-line"></a>

### <img src="assets/readme/icons/cli.svg" alt="" width="26" align="top"> سطر الأوامر

تستخدم الأوامر السبعة محركات النوافذ نفسها، فتعمل أيضًا في السكربتات وفي CI ومع وكلاء البرمجة.

<div dir="ltr">

```powershell
$env:FDT_LANG = 'ar'                                # messages in Arabic
projectdoctor my_shop --json                        # a result for programs
authserver --project servers.json --requests log.jsonl
apicontract check shop-api.yaml --url http://localhost:8002 --token-env SHOP_TOKEN
```

</div>

- الأوامر التي تغيّر مشروعًا أو تحذف شيئًا أو تبدّل عنوانًا تعرض ذلك أولًا. وتحتاج في السكربت إلى <code dir="ltr">--yes</code>.
- رمز الخروج `0` يعني تم، و`1` فشل، و`2` استخدام خاطئ، و`3` أن هناك ما يستحق النظر.
- تُقرأ التوكنات من المتغيرات، ولا تُعرض أبدًا.

**[كل الأوامر والخيارات](docs/ar/cli.md)** &nbsp;·&nbsp; [سكربت كامل](docs/ar/tutorials/automate-with-the-cli.md)

## حالة حقيقية: ينتهي التوكن والتطبيق مفتوح

أصعب جزء في تسجيل الدخول يصعب أن تراه مع سيرفر حقيقي، وهنا يكفيه أمر واحد. هذا ناتج تشغيل حقيقي:

<div dir="ltr">

```console
$ authserver jwt_refresh --scenario token_expires
...
POST /auth/login -> 200
Scenario: expire  GET /me  (the scenario has ended)
GET /me -> 401  Token expired
POST /auth/refresh -> 200
GET /me -> 200
```

</div>

1. **وجّه تطبيقك إلى السيرفر.** العنوان <code dir="ltr">http://10.0.2.2:8001/</code> في محاكي Android، و<code dir="ltr">http://localhost:8001/</code> على الجهاز نفسه.
2. **سجّل الدخول** بالبريد `user@example.com` وكلمة المرور `secret123`، ثم افتح أي صفحة ترسل طلبًا.
3. **اقرأ السجل.** رد `401` واحد، وتجديد واحد، ثم الطلب نفسه مرة أخرى. يجب ألا يلاحظ المستخدم شيئًا.
4. **صعّب الاختبار.** ينهي `parallel` التوكن لثلاثة طلبات معًا، ويرفض `refresh_fails` التجديد، ويقطع `refresh_offline` الاتصال أثناءه.
5. **انتقل.** حين يجهز السيرفر الحقيقي يقارنه `workspace backend` بعقدك، ويغيّر `workspace switch` العنوان.

تطبيق المولّد يجتاز هذه الحالات، ومعه اختباراتها. المزيد في [التوكن المنتهي](docs/ar/tutorials/expired-tokens.md) و[فشل التجديد](docs/ar/tutorials/failed-refresh.md).

<a name="download"></a>

## التنزيل والتثبيت

| النظام | المتطلبات | الملف | القناة |
|---|---|---|---|
| **ويندوز** | ويندوز 10 أو 11، x64 | [FlutterDevToolkit-Setup.exe](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-Setup.exe) | مستقرة |
| **Linux** | ‏Ubuntu 22.04 أو Debian 12 أو أحدث، x64 | [FlutterDevToolkit-linux-x64.deb](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-linux-x64.deb) | مستقرة |
| **macOS** | ‏macOS 14 أو أحدث، بمعالج Apple | [FlutterDevToolkit-macos-arm64.pkg](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-macos-arm64.pkg) | مستقرة |

تعطيك الروابط آخر إصدار دائمًا. في كل مثبّت جميع الأدوات، ومعها بيئة التشغيل التي تحتاجها. ولا يحتاج على ويندوز صلاحيات المدير. وعلى النظامين الآخرين:

<div dir="ltr">

```bash
sudo apt install ./FlutterDevToolkit-linux-x64.deb                   # Linux
sudo installer -pkg FlutterDevToolkit-macos-arm64.pkg -target /      # macOS
```

</div>

</div>

> [!IMPORTANT]
> المثبّتات غير موقّعة رقميًا، فقد يعرض ويندوز وmacOS تنبيهًا. قارن الملف مع [SHA256SUMS.txt](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/SHA256SUMS.txt) قبل أن تفتحه.

<div dir="rtl">

<details>
<summary><b>تحقق من الملف</b></summary>

<br>

<div dir="ltr">

```powershell
Get-FileHash .\FlutterDevToolkit-Setup.exe -Algorithm SHA256         # Windows
```

</div>

<div dir="ltr">

```bash
sha256sum FlutterDevToolkit-linux-x64.deb                            # Linux
shasum -a 256 FlutterDevToolkit-macos-arm64.pkg                      # macOS
```

</div>

</details>

<details>
<summary><b>ما جُرّب، وأين</b></summary>

<br>

لا توجد نسخة تجريبية منفصلة من الأدوات. الحزم الثلاث من الإصدار المستقر نفسه، لكنها لم تُجرَّب بالقدر نفسه:

| | ويندوز | Linux | macOS |
|---|---|---|---|
| النوافذ والأوامر | جهاز حقيقي وGitHub | ‏GitHub فقط | ‏GitHub فقط |
| إنشاء تطبيقات حقيقية | عشرون نوعًا من التطبيقات | لم يُجرَّب بعد | لم يُجرَّب بعد |

ولم يُجرَّب كذلك البناء لـ iOS، ولا الهاتف بلا سلك، ولا سيرفر إنتاج حقيقي. القائمة كاملة في [الأنظمة وحالة الدعم](docs/ar/platforms.md).

</details>

المزيد عن التثبيت والتحديث والإزالة في [دليل التثبيت](docs/ar/installation.md).

## البنية الداخلية

<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/ar/architecture-dark.svg">
  <img src="assets/readme/ar/architecture-light.svg" alt="خمس نوافذ وسبعة أوامر تستدعي المحركات نفسها، وتتشارك المحركات طبقة واحدة للغات والأنظمة، وتعمل على ‎.NET 10" width="100%">
</picture>
</p>

تستدعي النافذة وأمرها الكود نفسه، فتعطيان النتيجة نفسها. ولا تسأل المحركات عن النظام مباشرة: كل ما يختلف بين ويندوز وLinux وmacOS في مكان واحد.

<details>
<summary><b>قرارات تستحق المعرفة</b></summary>

<br>

- **خطة قبل التغيير.** يصنع المولّد أولًا قائمة بالملفات الجديدة والمتغيّرة. هذه القائمة هي ما تراه، وما يُكتب، وما يعيده التراجع.
- **صيغة واحدة للعقود.** تُقرأ OpenAPI وSwagger وPostman إلى صيغة واحدة، فيعمل كل ناتج مع كل مصدر. وما لا يُفهم يُذكر، ولا يُهمل بصمت.
- **لا تخمين في Project Doctor.** يقرأ ملفات Gradle نصًا، ويأخذ الحدود من إصدار Flutter عندك ومن الجداول الرسمية، ويقول عن الباقي "غير معروف".
- **سيرفر صغير.** لا تستخدم السيرفرات التجريبية إطار ويب. تُخفى الأسرار قبل حفظ أي طلب، ولا يتصل بها غير جهازك إلا إذا سمحت.

التفاصيل في [البنية الداخلية](docs/ar/architecture.md)، ومعها كل اتصال بالإنترنت تجريه الأدوات.

</details>

<details>
<summary><b>التقنيات</b></summary>

<br>

| الجزء | مبني بـ |
|---|---|
| المحركات والأوامر | ‏C# على ‎.NET 10، وYamlDotNet لملفات YAML، وSQLite لبيانات السيرفرات |
| النوافذ | [Avalonia](https://avaloniaui.net) |
| التطبيقات المولَّدة | ‏Dart وFlutter مع Dio و`get_it` و`go_router` و`flutter_secure_storage`. وCubit أو Bloc أو Riverpod للحالة، وFreezed أو JSON Serializable إن اخترتهما |
| المثبّتات والاختبارات | ‏PowerShell وGitHub Actions، على الأنظمة الثلاثة |
| الموقع | ‏Markdown وPerl، دون إطار |

</details>

## التوثيق

| القسم | الصفحات |
|---|---|
| **البداية** | [نظرة عامة](docs/ar/README.md) · [التثبيت](docs/ar/installation.md) · [البداية السريعة](docs/ar/quick-start.md) · [الأنظمة وحالة الدعم](docs/ar/platforms.md) |
| **أدلة الأدوات** | [مساحة العمل](docs/ar/workspace.md) · [المولّد](docs/ar/auth-generator.md) · [السيرفرات التجريبية](docs/ar/auth-test-servers.md) · [العقود](docs/ar/api-contracts.md) · [Android SDK](docs/ar/android-sdk-manager.md) · [البيئة](docs/ar/environment-manager.md) · [Project Doctor](docs/ar/project-doctor.md) |
| **الدروس** | [الدروس الاثنا عشر](docs/ar/tutorials/README.md) · [أنشئ تطبيقًا](docs/ar/tutorials/generate-an-app.md) · [ميزات من عقد](docs/ar/tutorials/features-from-a-contract.md) · [سيرفر وهمي](docs/ar/tutorials/mock-backend.md) |
| **المرجع** | [سطر الأوامر](docs/ar/cli.md) · [إعدادات المولّد](docs/ar/generator-options.md) · [إعدادات السيرفرات](docs/ar/server-options.md) |
| **البنية** | [الأدوات](docs/ar/architecture.md) · [المشروع المولَّد](docs/ar/generated-project.md) |
| **المساعدة** | [حل المشاكل](docs/ar/troubleshooting.md) · [الأسئلة](docs/ar/faq.md) · [الدعم](SUPPORT.md) |
| **التطوير** | [المساهمة](docs/ar/contributing.md) · [‏CI وDocker والوكلاء](docs/ar/automation.md) · [سجل التغييرات](docs/ar/changelog.md) |

في [الموقع](https://mohammad657.github.io/flutter-dev-toolkit/ar/) الأدلة نفسها مع بحث، و[أمثلة تفاعلية](https://mohammad657.github.io/flutter-dev-toolkit/ar/docs/playground.html) تعمل داخل متصفحك.

## البناء من المصدر

تحتاج إلى Git و[‎.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). وعلى Linux وmacOS تحتاج أيضًا إلى PowerShell 7.

<div dir="ltr">

```powershell
git clone https://github.com/Mohammad657/flutter-dev-toolkit.git
cd flutter-dev-toolkit
```

</div>

| المهمة | ويندوز | Linux وmacOS |
|---|---|---|
| بناء كل شيء واختباره | `powershell -ExecutionPolicy Bypass -File test-net.ps1` | `pwsh test-net.ps1` |
| صنع المثبّت في `dist` | `powershell -ExecutionPolicy Bypass -File package.ps1` | `pwsh package.ps1` |

تُكتب البرامج في `artifacts/bin`. ويشرح دليل [المساهمة](docs/ar/contributing.md) بقية السكربتات، ومنها الذي يصنع عشرين تطبيقًا حقيقيًا ويسجّل الدخول في كل منها.

## أسئلة شائعة

<details>
<summary><b>ما الأنظمة المدعومة؟</b></summary>

<br>

ويندوز 10 و11 بمعالج x64، وUbuntu 22.04 وDebian 12 أو أحدث بمعالج x64، وmacOS 14 أو أحدث بمعالج Apple. لا توجد حزمة لأجهزة Mac بمعالج Intel، ولا لويندوز وLinux على ARM.

</details>

<details>
<summary><b>من يملك الكود المولَّد؟</b></summary>

<br>

أنت. استخدمه في أي تطبيق. ولا يحتاج إلى الأدوات بعد ذلك.

</details>

<details>
<summary><b>هل أحتاج إلى سيرفر؟</b></summary>

<br>

لا. تعمل السيرفرات التجريبية على جهازك. وتنتقل لاحقًا إلى سيرفرك بأي لغة كُتب، ما دام يجيب كما يقول عقدك أو مثالك.

</details>

<details>
<summary><b>أي إصدار من Flutter أحتاج؟</b></summary>

<br>

يستخدم المولّد Flutter الموجود عندك، وجُرّب مع 3.50.4. وهو يحلل كل مشروع جديد ويختبره، فتعرف فورًا إن كان إصدار آخر لا يناسب. أما السيرفرات التجريبية فلا تحتاج إلى Flutter.

</details>

<details>
<summary><b>ما أنواع تسجيل الدخول؟</b></summary>

<br>

تقدّم السيرفرات JWT مع التجديد ودونه، والتوكن الدائم، وOAuth2، والرموز، وSession Cookie، وAPI Key، وBasic Auth. وفي سيرفر `oauth2` أيضًا الدخول من المتصفح مع PKCE وOpenID Connect. ويكتب المولّد تطبيقات لكل منها.

</details>

<details>
<summary><b>هل أحتاج إلى Android Studio؟</b></summary>

<br>

ليس للبناء. تثبّت الأدوات الـ JDK وحزم Android والمحاكيات. وإن أحببته محررًا فيمكن للاثنين استخدام مجلد SDK نفسه.

</details>

<details>
<summary><b>ماذا يعمل دون إنترنت؟</b></summary>

<br>

السيرفرات التجريبية، وقراءة العقود، وفحص Project Doctor مع <code dir="ltr">--offline</code>. أما إنشاء تطبيق جديد فينزّل حزمه من pub.dev. ويمكن للتطبيقات المولَّدة أن تعمل دون اتصال إن اخترت ذلك.

</details>

<details>
<summary><b>هل هناك نسخة تجريبية؟</b></summary>

<br>

لا، الإصدارات كلها مستقرة. والنسخ التجريبية التي تستطيع إظهارها في النافذة تخص Android SDK لا هذه الأدوات. وما لم يُجرَّب من الإصدار بكل الطرق مذكور في [الأنظمة وحالة الدعم](docs/ar/platforms.md).

</details>

## المساهمة

البلاغات والأفكار والمساهمات مرحّب بها، بالعربية أو الإنجليزية. ابدأ من [دليل المساهمة](docs/ar/contributing.md)، فهو يشرح كيف تبني وتختبر وتجد طريقك.

- [أبلغ عن خطأ أو اقترح أو اسأل](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose)
- [البلاغات المفتوحة](https://github.com/Mohammad657/flutter-dev-toolkit/issues) و[طلبات الدمج](https://github.com/Mohammad657/flutter-dev-toolkit/pulls)
- [قواعد السلوك](CODE_OF_CONDUCT.md)

وجدت مشكلة أمان؟ لا تكتب تفاصيلها في issue من فضلك. يقول [SECURITY.md](SECURITY.md) ما العمل.

## الرخصة

[MIT](LICENSE). لك أن تستخدم الأدوات وتعدّلها وتشاركها، ما دام نص الرخصة معها. والكود الذي يكتبه لك المولّد ملكك.

</div>

<div align="center" dir="rtl">

<br>

<img src="assets/readme/logo.svg" alt="" width="52">

**Flutter Dev Toolkit**

[الموقع](https://mohammad657.github.io/flutter-dev-toolkit/ar/) &nbsp;·&nbsp; [التوثيق](docs/ar/README.md) &nbsp;·&nbsp; [الإصدارات](https://github.com/Mohammad657/flutter-dev-toolkit/releases) &nbsp;·&nbsp; [سجل التغييرات](docs/ar/changelog.md) &nbsp;·&nbsp; [إلى الأعلى](#top)

إن وفّرت عليك الأدوات وقتًا، فنجمة منك تساعد مطوري Flutter الآخرين على إيجادها.

<sub>يطوّره <a href="https://github.com/Mohammad657">Mohammad657</a>. مشروع مستقل غير تابع لـ Google.<br>‏Flutter وAndroid علامتان تجاريتان لشركة Google LLC.</sub>

</div>
