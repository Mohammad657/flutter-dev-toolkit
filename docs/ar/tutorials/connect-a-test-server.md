<div dir="rtl">

# ربط التطبيق بسيرفر تجريبي

دع تطبيقًا مولَّدًا يسجّل الدخول إلى سيرفر يعمل على جهازك.

| | |
|---|---|
| **الهدف** | التطبيق على محاكٍ وقد سجّل الدخول، وكل طلب في الطرفية |
| **تحتاج** | تطبيق [الدرس السابق](generate-an-app.md) ومحاكي Android |
| **الصعوبة** | سهل |

## 1. شغّل السيرفر

```powershell
authserver jwt_refresh
```

```text
http://localhost:8001/
  http://localhost:8001/swagger  Swagger
  http://localhost:8001/scalar  Scalar
  POST /auth/login  Sign in
  POST /auth/register  Create account
  POST /auth/refresh  Refresh the token
  POST /auth/logout  Sign out
  GET /me  User details (protected)
  Any other path is protected and answers with 200 if the sign-in is valid. How it is sent: Authorization: Bearer <access_token>
```

اترك هذه الطرفية مفتوحة.

## 2. جرّبه دون التطبيق

في طرفية ثانية:

```powershell
$body = '{"email":"user@example.com","password":"secret123"}'
$answer = Invoke-RestMethod http://localhost:8001/auth/login -Method Post -ContentType application/json -Body $body
Invoke-RestMethod http://localhost:8001/me -Headers @{ Authorization = "Bearer $($answer.access_token)" }
```

```text
id name      email
-- ----      -----
 1 Test User user@example.com
```

## 3. شغّل التطبيق

```powershell
cd my_shop
flutter run
```

سجّل الدخول بـ `user@example.com` و`secret123`.

| يعمل التطبيق على | عنوان السيرفر |
|---|---|
| محاكي Android | `http://10.0.2.2:8001/`، كما في `project.json` |
| ويندوز أو متصفح على هذا الجهاز | `http://localhost:8001/` |
| هاتف حقيقي | `http://<address of your computer>:8001/`، وشغّل السيرفر بـ `--lan` |

لا يلزم إنشاء التطبيق من جديد لعنوان آخر:

```powershell
flutter run --dart-define=API_BASE_URL=http://localhost:8001/
```

## تحقق من النتيجة

تعرض الطرفية الأولى تسجيل الدخول:

```text
New token, expires at 01:24:05
POST /auth/login -> 200
```

أغلق التطبيق وافتحه من جديد. يبقى المستخدم في حسابه، لأن التوكنات في التخزين الآمن.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| تعذّر الاتصال | يحتاج المحاكي `10.0.2.2` لا `localhost`. هل ما زال السيرفر يعمل؟ |
| بيانات الدخول غير صحيحة | استخدم قيم مثال الطلب. ويعمل حساب جديد أيضًا حتى يتوقف السيرفر |
| المنفذ مستخدم | شغّل بملف فيه `{ "Port": 8011 }` واستخدم هذا المنفذ في التطبيق |
| لا يصل الهاتف إلى الجهاز | هل هما على Wi-Fi نفسها؟ اسمح للبرنامج إذا سأل جدار الحماية |

## صفحات ذات صلة

- [Auth Test Servers](../auth-test-servers.md)
- التالي: [اختبار توكن منتهٍ](expired-tokens.md)

</div>
