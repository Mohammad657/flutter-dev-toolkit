<div dir="rtl">

# نظرة عامة

يرافق Flutter Dev Toolkit تطبيق Flutter من عقد الـ API حتى السيرفر الحقيقي. يكتب التطبيق، ويشغّل سيرفرًا محليًا يفشل متى أردت، ويجهّز Android، ويفحص هل يناسب المشروع جهازك.

أول مرة هنا؟ اتبع [البداية السريعة](quick-start.md). تأخذ تطبيقًا واحدًا من مجلد فارغ إلى توكن يتجدد.

## اختر حسب ما تريد فعله

<!-- cards -->
| أريد أن | استخدم | الأمر |
|---|---|---|
| أنتقل من ملف OpenAPI أو Postman إلى تطبيق مجرَّب | [مساحة العمل](workspace.md) | `workspace` |
| أنشئ تطبيق Flutter بتسجيل دخول، أو أضيف إليه ميزات | [Flutter Auth Generator](auth-generator.md) | `authgen` |
| أختبر الدخول والتوكن المنتهي والأخطاء دون سيرفر حقيقي | [Auth Test Servers](auth-test-servers.md) | `authserver` |
| أثبّت JDK وAndroid SDK | [Android SDK وJDK](android-sdk-manager.md) | `androidsdk` |
| أحتفظ بعدة إصدارات من Flutter، وأدير الهواتف والمحاكيات ومساحة القرص | [Flutter Environment Manager](environment-manager.md) | `flutterenv` |
| أعرف لماذا لا يُبنى مشروع على هذا الجهاز | [Project Doctor](project-doctor.md) | `projectdoctor` |
| أحوّل عقدًا إلى سيرفر، أو أقارنه بالسيرفر الحقيقي | [عقود الـ API](api-contracts.md) | `apicontract` |

للستة الأولى نوافذ. أما عقود الـ API فهي جزء من نوافذ السيرفرات والمولّد ومساحة العمل، ولها أمر خاص بها.

## كيف تتصل الأجزاء ببعضها

```mermaid
flowchart LR
    contract([عقد الـ API]) --> mock[سيرفر تجريبي]
    contract --> app[تطبيق Flutter]
    mock --> test[اختبارات التطبيق]
    app --> test
    env[Flutter, JDK,<br>Android SDK] --> doctor[Project Doctor]
    app --> doctor
    test --> real([السيرفر الحقيقي])
```

يعمل كل جزء وحده. تربط [مساحة العمل](workspace.md) بينها بملف واحد.

## إلى أين بعد ذلك

- [التثبيت](installation.md) و[ما يعمل على كل نظام](platforms.md)
- [الدروس](tutorials/README.md): مهام كاملة مع الأوامر ومخرجاتها
- [سطر الأوامر](cli.md): كل برنامج وخيار ورمز خروج
- [البنية الداخلية](architecture.md): كيف بُنيت الأدوات والتطبيقات المولَّدة
- [حل المشاكل](troubleshooting.md) و[أسئلة وأجوبة](faq.md)

النوافذ والرسائل بالعربية والإنجليزية. تتبع لغة النظام، وزر اللغة في أي نافذة يغيّرها فيها كلها.

</div>
