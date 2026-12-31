<p align="center"><img src="docs/images/banner.png" alt="Flutter Dev Toolkit"></p>

<div align="center">

[![Build](https://github.com/Mohammad657/flutter-dev-toolkit/actions/workflows/build.yml/badge.svg)](https://github.com/Mohammad657/flutter-dev-toolkit/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/Mohammad657/flutter-dev-toolkit?color=1560c4)](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-0e7a55)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-444c56)

**[الموقع](https://mohammad657.github.io/flutter-dev-toolkit/ar/)** &nbsp;·&nbsp; **[التنزيل](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest)** &nbsp;·&nbsp; **[التوثيق](docs/ar/README.md)** &nbsp;·&nbsp; **[English](README.md)** &nbsp;·&nbsp; **[الإبلاغ عن خطأ](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose)**

</div>

<div dir="rtl">

ثلاثة تطبيقات ويندوز مجانية توصلك من جهاز فارغ إلى تطبيق Flutter بتسجيل دخول مجرَّب. الصق مثالًا من الـ API لتحصل على مشروع كامل، ثم شغّل سيرفرًا محليًا تنتهي فيه صلاحية التوكن متى أردت.

## شاهد التوكن وهو يتجدد

![توكن ينتهي، ثم 401، ثم تجديد، ثم ينجح الطلب](docs/images/ar/token-refresh.gif)

مدة التوكن هنا ست ثوانٍ. الطلب التالي يرجع <code dir="ltr">401</code>، ثم يعطي <code dir="ltr">/auth/refresh</code> توكنًا جديدًا وينجح الطلب. دون باك اند ودون انتظار ساعة.

## الأدوات

### &rlm;<img src="docs/images/icon-auth.png" width="28" align="top" alt=""> &rlm;Flutter Auth Generator

الصق طلب تسجيل الدخول ورده. تستخرج الأداة التوكنات والمستخدم وحقول الصفحة، وتكتب مشروعًا يجتاز <code dir="ltr">flutter analyze</code> واختباراته.

- **تسجيل دخول كامل:** دخول وإنشاء حساب وخروج واستعادة الجلسة.
- **تجديد صحيح للتوكن:** تجديد واحد لكل الطلبات المنتظرة، ثم تُعاد كلها.
- **معمارية نظيفة:** ‏Clean Architecture مع Dio وCubit وget_it وgo_router وتخزين آمن.
- **تكبر مع التطبيق:** أضف لاحقًا ميزة أو طلب API، من الـ model إلى الصفحة والاختبار.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ar/add-feature-dark.png">
  <img src="docs/images/ar/add-feature-light.png" alt="إضافة ميزة من مثال الرد">
</picture>

### &rlm;<img src="docs/images/icon-server.png" width="28" align="top" alt=""> &rlm;Auth Test Servers

زر واحد يشغّل سيرفرًا محليًا لـ JWT أو OAuth2 أو OTP أو Session أو API Key أو Basic.

- **تحكّم بالتوكن:** حدّد مدته بالثواني أو الدقائق أو الساعات، أو أنهِ صلاحيته الآن.
- **أنشئ أي API:** المسار والطلب والحالة والرد والتأخير كما تريد.
- **جرّب الأخطاء بنقرة:** حوّل الرد من 200 إلى 500 والتطبيق يعمل.
- **جرّبه من المتصفح:** صفحتا Swagger وScalar لكل سيرفر.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ar/custom-apis-dark.png">
  <img src="docs/images/ar/custom-apis-light.png" alt="الـ APIs الخاصة، لكل منها حالته">
</picture>

### &rlm;<img src="docs/images/icon-sdk.png" width="28" align="top" alt=""> &rlm;Android SDK Manager

كل ما يطلبه <code dir="ltr">flutter doctor</code> لـ Android، دون تثبيت Android Studio.

- **خطوات مرتبة:** ‏JDK وأدوات سطر الأوامر والتراخيص والحزم والربط بـ Flutter.
- **الإصدارات المناسبة:** تُقرأ من نسخة Flutter المثبتة لديك.
- **تنزيل آمن:** مصادر رسمية وبصمات مفحوصة، والتنزيل المتوقف يكمل من مكانه.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ar/sdk-manager-dark.png">
  <img src="docs/images/ar/sdk-manager-light.png" alt="حزم Android الموصى بها">
</picture>

## ابدأ الآن

1. نزّل المثبّت من [آخر إصدار](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest):
   - <code dir="ltr">FlutterAuthGen-Setup.exe</code>: المولّد وسيرفرات التجربة.
   - <code dir="ltr">AndroidSdkManager-Setup.exe</code>: أداة Android.
   - <code dir="ltr">FlutterDevToolkit</code>: حزم لويندوز وLinux وmacOS فيها كل البرامج الجديدة. فك الضغط وشغّل البرنامج دون تنصيب.
2. شغّله. التنصيب لحسابك فقط ودون صلاحيات المدير.
3. شغّل سيرفر «JWT + Refresh Token»، وأنشئ تطبيقًا يتصل به، ثم سجّل الدخول وراقب التجديد.

المتطلبات: Windows 10 أو 11 (64-bit) مع .NET Framework 4.8. ويحتاج المولّد أيضًا إلى Flutter وGit.

> [!NOTE]
> النوافذ بالعربية والإنجليزية. المثبّتات غير موقّعة رقميًا، فقد يعرض SmartScreen تنبيهًا. قارن بصمة الملف مع <code dir="ltr">SHA256SUMS.txt</code> في صفحة الإصدار.

## التوثيق

[البداية السريعة](docs/ar/quick-start.md)، و[المولّد](docs/ar/auth-generator.md)، و[السيرفرات](docs/ar/auth-test-servers.md)، و[Android](docs/ar/android-sdk-manager.md)، و[Project Doctor](docs/ar/project-doctor.md)، و[عقود الـ API](docs/ar/api-contracts.md) (نسخة أولية)، و[حل المشاكل](docs/ar/troubleshooting.md).

## المساهمة

نرحّب بالملاحظات والأفكار والتعديلات بالعربية أو الإنجليزية. ابدأ من [CONTRIBUTING.md](CONTRIBUTING.md).

## الترخيص

[MIT](LICENSE)، والكود الذي تولّده الأداة ملكك. المشروع مستقل وغير تابع لـ Google.

</div>
