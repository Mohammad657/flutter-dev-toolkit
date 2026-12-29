<div dir="rtl">

# Flutter Dev Toolkit

[English](README.md)

ثلاث أدوات ويندوز لمطوري Flutter: تجهيز Android، وإنشاء تطبيق بتسجيل دخول كامل، وتجربته على سيرفر محلي.

| الأداة | وظيفتها |
|---|---|
| **Flutter Auth Generator** | تنشئ مشروع Flutter بمعمارية Clean Architecture مع Dio وتسجيل دخول كامل من أمثلة الـ API، ثم تضيف إليه الميزات والطلبات. |
| **Auth Test Servers** | تشغّل سيرفرًا محليًا لثمانية أنواع من الـ Auth، مع APIs تحددها أنت بأي حالة ورد. |
| **Android SDK Manager** | تثبّت Android SDK وJDK من المصادر الرسمية وتربطهما بـ Flutter. |

![صفحة تسجيل الدخول في Flutter Auth Generator](docs/images/auth-generator.png)

## التنصيب

نزّل من [صفحة الإصدارات](../../releases/latest):

- `FlutterAuthGen-Setup.exe`: الأداتان Flutter Auth Generator وAuth Test Servers.
- `AndroidSdkManager-Setup.exe`: أداة Android SDK Manager.

التنصيب لحسابك فقط ودون صلاحيات المدير. للتنصيب الصامت: `/silent` مع `/nodesktop` و`/dir="C:\folder"` عند الحاجة.

المتطلبات: Windows 10 أو 11 (64-bit) مع .NET Framework 4.8. ويحتاج المولّد أيضًا إلى Flutter وGit.

الملفات غير موقّعة رقميًا، فقد يعرض SmartScreen تنبيهًا. قارن بصمة الملف مع `SHA256SUMS.txt` في صفحة الإصدار، أو ابنِ الأداة بنفسك.

## Flutter Auth Generator

الصق مثالًا لطلب تسجيل الدخول ورده. تستخرج الأداة التوكنات والمستخدم وحقول الصفحة، ثم تكتب المشروع:

- طبقات data وdomain وpresentation مع Cubit و`get_it` و`go_router`.
- تسجيل الدخول والخروج، وإنشاء الحساب اختياريًا، واستعادة الجلسة.
- ‏Interceptor يضيف التوكن، ويجدّده مرة واحدة لكل الطلبات المنتظرة، ثم يعيدها.
- حفظ التوكنات في `flutter_secure_storage`، ورسائل خطأ واضحة، واختبارات.

**إضافة ميزة أو API** تعمل على المشاريع التي أنشأتها الأداة. حدّد نوع الطلب والمسار ومثال الرد، فتكتب الأداة كل الطبقات والصفحة والاختبار، ثم تفحصها. ويمكنك التراجع عن الإضافة.

## Auth Test Servers

![سيرفر يعمل في Auth Test Servers](docs/images/auth-servers.png)

- **أنواع الـ Auth:** ‏JWT مع التجديد أو بدونه، وتوكن دائم، وOAuth2، وOTP، وSession Cookie، وAPI Key، وBasic.
- **مدة التوكن:** بالثواني أو الدقائق أو الساعات، وتتغيّر والسيرفر يعمل، مع عدّاد وزر لإنهاء الصلاحية فورًا.
- **الـ APIs الخاصة بك:** النوع والمسار والطلب والحالة والرد والحماية والتأخير. لكل حالة ردها المحفوظ.
- **التوثيق:** `/swagger` و`/scalar` و`/openapi.json` لكل سيرفر.

![قائمة الـ APIs الخاصة](docs/images/custom-apis.png)

من محاكي Android استخدم `http://10.0.2.2:<port>/`.

> [!WARNING]
> السيرفرات للتجربة فقط. الحسابات في الذاكرة، وكلمات المرور غير مشفّرة.

## Android SDK Manager

![الحزم الموصى بها في Android SDK Manager](docs/images/sdk-manager.png)

- خطوات مرتبة: JDK وأدوات سطر الأوامر والتراخيص والحزم والربط بـ Flutter.
- توصي بالإصدارات بعد قراءة نسخة Flutter المثبتة لديك.
- تتحقق من بصمة كل ملف، وتكمل التنزيل المتوقف من حيث توقف.
- تعرض نص كل ترخيص، ولا توافق عليه بدلًا عنك.

## سطر الأوامر

البرامج في `%LOCALAPPDATA%\Programs\FlutterAuthGen`، والملفات في مجلد [examples](examples).

<div dir="ltr">

```powershell
authgen create examples\project.json
authgen feature examples\feature.json
authserver jwt_refresh examples\server.json
```

</div>

## الخصوصية

لا تجمع الأدوات أي بيانات. الإعدادات محفوظة على جهازك فقط، ومعها أمثلة الطلبات التي تكتبها، فاستخدم فيها قيمًا وهمية.

## البناء

لا تحتاج إلا إلى ويندوز:

<div dir="ltr">

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File test.ps1
```

</div>

## الترخيص

[MIT](LICENSE)، والكود الذي تولّده الأداة لك. المشروع مستقل وغير تابع لـ Google.

</div>
