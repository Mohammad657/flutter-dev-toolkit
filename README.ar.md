<p align="center">
  <img src="docs/images/ar/banner.webp" alt="Flutter Dev Toolkit. ملف واحد. تطبيق كامل.">
</p>

<div align="center">

[![Build](https://github.com/Mohammad657/flutter-dev-toolkit/actions/workflows/build.yml/badge.svg)](https://github.com/Mohammad657/flutter-dev-toolkit/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/Mohammad657/flutter-dev-toolkit?color=1560c4)](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-0e7a55)](LICENSE)

**[الموقع](https://mohammad657.github.io/flutter-dev-toolkit/ar/)** &nbsp;·&nbsp; **[التنزيل](#التثبيت)** &nbsp;·&nbsp; **[البداية السريعة](docs/ar/quick-start.md)** &nbsp;·&nbsp; **[التوثيق](docs/ar/README.md)** &nbsp;·&nbsp; **[الدروس](docs/ar/tutorials/README.md)** &nbsp;·&nbsp; **[English](README.md)**

</div>

<div dir="rtl">

يكتب Flutter Dev Toolkit تطبيق Flutter بتسجيل دخول كامل، ويشغّل سيرفرًا محليًا يفشل متى أردت، ويفحص هل يستطيع جهازك بناءه. خمس نوافذ وسبعة أوامر في مثبّت مجاني واحد لويندوز وLinux وmacOS.

**استخدمه عندما** لا يكون السيرفر جاهزًا بعد، أو تريد أن ترى ما يفعله تطبيقك مع توكن منتهٍ، أو لا يعود مشروع من السنة الماضية يُبنى.

![ينتهي توكن السيرفر التجريبي، فيرجع الطلب التالي 401، ثم يعطي التجديد توكنًا جديدًا وينجح الطلب](docs/images/ar/token-refresh.webp)

<p align="center"><sub>توكن عمره خمس ثوانٍ. يرجع الطلب التالي <code>401</code>، ويعطي التجديد توكنًا جديدًا، ثم ينجح الطلب. دون سيرفر حقيقي ودون انتظار ساعة.</sub></p>

## الأدوات

| | الأداة | ما تفعله لك | الأمر |
|---|---|---|---|
| <img src="docs/images/icon-workspace.png" alt="" width="28"> | **[مساحة العمل](docs/ar/workspace.md)** | تنتقل من ملف OpenAPI أو Postman إلى تطبيق يتصل بالسيرفر الحقيقي في سبع خطوات | `workspace` |
| <img src="docs/images/icon-auth.png" alt="" width="28"> | **[Flutter Auth Generator](docs/ar/auth-generator.md)** | يكتب التطبيق من أمثلة الـ API: الدخول وتجديد التوكن والميزات واختباراتها | `authgen` |
| <img src="docs/images/icon-server.png" alt="" width="28"> | **[Auth Test Servers](docs/ar/auth-test-servers.md)** | تعطيك ثمانية أنواع من الدخول على جهازك، مع بيانات وأدوار وأخطاء وانقطاعات عند الطلب | `authserver` |
| <img src="docs/images/icon-sdk.png" alt="" width="28"> | **[Flutter Environment Manager](docs/ar/environment-manager.md)** | يثبّت JDK وAndroid SDK دون Android Studio، ويدير إصدارات Flutter والأجهزة ومساحة القرص | `androidsdk`، `flutterenv` |
| <img src="docs/images/icon-doctor.png" alt="" width="28"> | **[Project Doctor](docs/ar/project-doctor.md)** | يخبرك أي إصدارات Gradle وKotlin وJDK وFlutter لا تعمل معًا، ويصلحها | `projectdoctor` |
| <img src="docs/images/icon-workspace.png" alt="" width="28"> | **[عقود الـ API](docs/ar/api-contracts.md)** | تحوّل العقد إلى سيرفر أو تطبيق، وتقارنه بالـ API الحقيقي | `apicontract` |

### من العقد إلى التطبيق

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ar/workspace-dark.webp">
  <img src="docs/images/ar/workspace-light.webp" alt="نافذة مساحة العمل بسبع خطوات، اكتمل منها العقد والسيرفر والتطبيق">
</picture>

### كل سطر جديد قبل كتابته

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ar/generator-diff-dark.webp">
  <img src="docs/images/ar/generator-diff-light.webp" alt="يعرض المولّد الأسطر التي سيضيفها إلى الـ router">
</picture>

### لماذا لا يُبنى المشروع

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ar/doctor-dark.webp">
  <img src="docs/images/ar/doctor-light.webp" alt="يوضح Project Doctor أن Gradle قديم والـ JDK أحدث من اللازم">
</picture>

## التثبيت

| النظام | الملف |
|---|---|
| ويندوز 10 أو 11، ‏64 بت | [FlutterDevToolkit-Setup.exe](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-Setup.exe) |
| ‏Ubuntu 22.04 أو Debian 12 أو أحدث، x64 | [FlutterDevToolkit-linux-x64.deb](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-linux-x64.deb) |
| ‏macOS 14 أو أحدث بمعالج Apple | [FlutterDevToolkit-macos-arm64.pkg](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest/download/FlutterDevToolkit-macos-arm64.pkg) |

لا يحتاج على ويندوز صلاحيات المدير. ويحتاج إنشاء التطبيقات أيضًا إلى Flutter وGit. [كل شيء عن التثبيت](docs/ar/installation.md)

> [!NOTE]
> المثبّتات غير موقّعة رقميًا، فقد يعرض ويندوز وmacOS تنبيهًا. [تحقق من الملف](docs/ar/installation.md#تحقق-من-الملف) بالبصمات المنشورة.

## البداية السريعة

بالنوافذ اتبع [البداية السريعة](docs/ar/quick-start.md). وفي الطرفية يأخذ هذا [عقدًا](examples/shop-api.yaml) إلى تطبيق مجرَّب:

```powershell
workspace new shop
cd shop
workspace contract ../shop-api.yaml    # OpenAPI, Swagger or Postman
workspace server                       # a local backend with its data
workspace app my_shop                  # a Flutter app with every feature
workspace test                         # the app signs in and reads every list
```

وتعمل كل أداة وحدها أيضًا:

```powershell
authserver jwt_refresh --scenario refresh_fails    # how does your app react?
authgen create project.json                        # an app from examples
projectdoctor my_old_app --problems                # what does not fit?
```

على ويندوز [أضف الأوامر إلى `PATH`](docs/ar/installation.md#ويندوز) أولًا. على Linux وmacOS اسم `workspace` هو `flutter-workspace`. المزيد في دليل [سطر الأوامر](docs/ar/cli.md).

## ما يعمل على كل نظام

| | ويندوز | Linux | macOS |
|---|---|---|---|
| كل النوافذ والأوامر | نعم | نعم | نعم |
| مجرَّب على | جهاز حقيقي وGitHub | ‏GitHub فقط | ‏GitHub فقط |
| إنشاء تطبيقات حقيقية | مجرَّب، 20 نوعًا | لم يُجرَّب بعد | لم يُجرَّب بعد |

الإصدار الحالي هو 1.2.0، ولا توجد نسخة تجريبية منفصلة. الأجزاء التي لم تُجرَّب بكل الطرق، مثل البناء لـ iOS والهاتف بلا سلك، مذكورة في [الأنظمة وحالة الدعم](docs/ar/platforms.md).

<details>
<summary><b>ما في التطبيق المولَّد</b></summary>

- ‏Clean Architecture مع Dio و`get_it` و`go_router` وتخزين آمن
- ‏Cubit أو Bloc أو Riverpod، بمودلز عادية أو JSON Serializable أو Freezed
- ‏JWT وOAuth2 وOpenID Connect مع PKCE والرموز والـ cookies وAPI keys وBasic Auth
- تجديد واحد لكل الطلبات المنتظرة، وجلسة لا تنتهي بانقطاع الشبكة
- قوائم بصفحات وبحث وتصفية، ونماذج، ورفع وتنزيل، ورسائل حيّة
- ‏Flavors، والعمل دون اتصال، واختبار لكل طلب

في [`examples/shop_app`](examples/shop_app) تطبيق كامل للقراءة. ويشرحه [المشروع المولَّد](docs/ar/generated-project.md).

</details>

<details>
<summary><b>كيف بُنيت الأدوات</b></summary>

```mermaid
flowchart LR
    windows[Windows<br>ui/] --> core[core/]
    commands[Commands<br>cli/] --> core
    core --> gen[Generator<br>and servers]
    core --> sdk[Android SDK<br>and JDK]
```

تستخدم النافذة وأمرها المحرك نفسه. كُتبت بلغة C#، وتعمل على ‎.NET 10، ومعها نسختها منه. لا تتبّع ولا حساب. [البنية الداخلية](docs/ar/architecture.md)

</details>

## المساهمة

البلاغات والأفكار والمساهمات مرحّب بها بالعربية أو الإنجليزية. تشرح [المساهمة](docs/ar/contributing.md) كيف تبني وتختبر وتجد طريقك. والأسئلة في الأماكن المذكورة في [SUPPORT.md](SUPPORT.md).

وجدت مشكلة أمان؟ لا تفتح لها issue من فضلك. يقول [SECURITY.md](SECURITY.md) ما العمل.

## الرخصة

[MIT](LICENSE). الكود الذي يكتبه المولّد ملكك.

<sub>مشروع مستقل غير تابع لـ Google. ‏Flutter وAndroid علامتان تجاريتان لشركة Google LLC.</sub>

</div>
