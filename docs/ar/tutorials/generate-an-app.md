<div dir="rtl">

# إنشاء تطبيق بتسجيل دخول

أنشئ مشروع Flutter فيه تسجيل دخول وتجديد توكن واختبارات من ملف JSON واحد.

| | |
|---|---|
| **الهدف** | مشروع يجتاز `flutter analyze` واختباراته |
| **تحتاج** | [الأدوات](../installation.md) وFlutter وGit |
| **الصعوبة** | سهل |

## 1. صف الـ API

احفظ هذا باسم `project.json`. هو [`examples/project.json`](../../../examples/project.json) بتطبيق إنجليزي. اكتب `"Language": "ar"` لتطبيق عربي:

```json title="project.json"
{
  "ProjectName": "my_shop",
  "OutputDir": ".",
  "Platforms": "android,ios",
  "Language": "en",
  "BaseUrl": "http://10.0.2.2:8001/",
  "SignInPath": "auth/login",
  "SignInRequest": "{\"email\":\"user@example.com\",\"password\":\"secret123\"}",
  "SignInResponse": "{\"access_token\":\"a\",\"refresh_token\":\"r\",\"expires_in\":300,\"user\":{\"id\":1,\"name\":\"Test User\",\"email\":\"user@example.com\"}}",
  "RefreshPath": "auth/refresh",
  "RefreshRequest": "{\"refresh_token\":\"r\"}",
  "RefreshResponse": "{\"access_token\":\"a\",\"refresh_token\":\"r\",\"expires_in\":300}",
  "LogoutPath": "auth/logout"
}
```

الأمثلة JSON داخل نص، لذلك تحتاج كل `"` فيها إلى `\` قبلها. أما [النافذة](../auth-generator.md) فتأخذ JSON عاديًا.

## 2. اعرف ما فهمته الأداة

```powershell
authgen analyze project.json
```

```text
Token: access_token, not a JWT in the example
Refresh token: refresh_token
User details: user
Sign-in fields: email, password
Session: the token is refreshed automatically
```

إذا كان سطر خاطئًا فصححه الآن، مثلًا بـ `"AccessTokenPath": "data.token"`.

## 3. أنشئ المشروع

```powershell
authgen create project.json
```

نهاية المخرجات مختصرة:

```text
> flutter create --empty --org com.example --platforms android,ios my_shop
> flutter pub add dio flutter_secure_storage flutter_bloc get_it go_router
Note: the base URL uses http without encryption, so it was allowed in the Android and iOS settings. Use https before you publish.
> dart format lib test
> flutter analyze
No issues found!
> flutter test
✓ flutter analyze has no issues
✓ The tests passed
```

## تحقق من النتيجة

```powershell
cd my_shop
flutter test
```

انظر إلى `lib/core/network/token_refresher.dart` و`lib/features/auth`. يشرح [المشروع المولَّد](../generated-project.md) المجلدات.

## غيّر البنية

أضف أيًا من هذه الأسطر وأنشئ المشروع من جديد في مجلد فارغ:

```json
{
  "State": "riverpod",
  "Models": "freezed",
  "Offline": true,
  "DevUrl": "http://10.0.2.2:8001/",
  "StagingUrl": "https://staging.example.com/"
}
```

مع `DevUrl` اجعل `BaseUrl` عنوان السيرفر الحقيقي. لكل بيئة عنوان مختلف.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| الـ JSON غير صحيح | تنقص `\` أو فاصلة. تقول الرسالة في أي مفتاح |
| المجلد موجود وليس فارغًا | لا تكتب الأداة فوق مشروع أبدًا. اختر `ProjectName` أو مجلدًا آخر |
| لم يُعثر على Flutter | أضف `"FlutterPath": "C:\\src\\flutter\\bin\\flutter.bat"` |
| في الرد توكن تجديد ولا يوجد مسار | أضف `RefreshPath`، أو `"TokenMode": "permanent"` |

## صفحات ذات صلة

- [كل الخيارات](../generator-options.md)
- [ملفات لأنواع الدخول الأخرى](../../../examples/sign-in)
- التالي: [ربط التطبيق بسيرفر تجريبي](connect-a-test-server.md)

</div>
