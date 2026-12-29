# Flutter Auth Generator

أداة ويندوز تنشئ مشروع Flutter فارغًا بمعمارية Clean Architecture، فيه Dio وAuth كامل حسب الـ API الخاص بك.

- `dist/FlutterAuthGen-Setup.exe`: ملف التنصيب. يدعم `/silent` و`/nodesktop` و`/dir=`.
- `dist/FlutterAuthGen.exe`: الواجهة الرسومية.
- `dist/authgen.exe`: سطر الأوامر، مناسب لوكلاء مثل Claude وCodex:
  `authgen analyze|preview|create config.json`
  مفاتيح الملف هي حقول `GenConfig` في `src/Engine.cs`.
  `authgen feature-plan|feature config.json`: يعرض أو يضيف ميزة أو طلب API إلى مشروع أنشأته الأداة. المفاتيح هي حقول `FeatureConfig` في `src/Features.cs`.
- `templates/`: قوالب كود Flutter للمشروع الجديد، و`feature_templates/` للميزات. عدّلها ثم شغّل `build.ps1`.
- `tests/gui.ps1`: اختبارات بالنقر على نافذتي الأداتين. الجزء `feature` يحتاج نسخة من مشروع في `-Project`. لتشغيل كل الاختبارات: `../test.ps1 -Gui`.
- التصميم والأيقونات والمثبّت في `../shared/`، وهو مطلوب للبناء.

المتطلبات: Flutter وGit. بناء الأداة نفسها لا يحتاج تثبيت شيء.

## سيرفرات تجربة الـ Auth

- `dist/AuthServers.exe`: زر لكل نوع Auth (ثمانية أنواع). يسأل عن شكل الطلب والرد، ثم يشغّل السيرفر.
- **الـ APIs الخاصة بك:** النوع والمسار والطلب والرد والحالة والتأخير. قائمة واحدة لكل السيرفرات، وتتغيّر وهي تعمل. في ملف الإعداد النصي: المفتاح `Apis`، وحقوله في `CustomApi` داخل `src/CustomApi.cs`.
- مدة الـ access token تتغيّر من بطاقة السيرفر وهو يعمل، أو بالمفتاح `TokenSeconds`.
- لكل سيرفر يعمل صفحتا توثيق وتجربة: `/swagger` و`/scalar`، وملف الوصف `/openapi.json`. الصفحتان تحتاجان الإنترنت لتحميل ملفاتهما من cdn.jsdelivr.net، والطلبات نفسها تبقى على جهازك.
- `dist/authserver.exe`: النسخة النصية: `authserver <kind> [config.json]`. شغّلها دون معاملات لعرض الأنواع.
  مفاتيح الملف هي حقول `ServerConfig` في `src/AuthServer.cs`.
- `tests/servers.ps1`: اختبارات السيرفرات بطلبات HTTP حقيقية.

السيرفرات للتجربة فقط: الحسابات في الذاكرة وتختفي عند الإيقاف، وكلمات المرور غير مشفّرة.
