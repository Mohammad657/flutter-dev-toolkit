<div dir="rtl">

# اختبار توكن منتهٍ

شاهد ما يفعله التطبيق عندما ينتهي توكن الدخول، وحده ومع عدة طلبات معًا.

| | |
|---|---|
| **الهدف** | دليل على أن التطبيق يجدّد مرة واحدة ويعيد كل طلب |
| **تحتاج** | تطبيقًا [مربوطًا بسيرفر تجريبي](connect-a-test-server.md) |
| **الصعوبة** | متوسط |

## 1. توكن ينتهي في وقته

احفظ هذا باسم `server.json`:

```json title="server.json"
{ "Port": 8001, "TokenSeconds": 30 }
```

```powershell
authserver jwt_refresh server.json
```

سجّل الدخول من التطبيق وانتظر. يجدّد التطبيق المولَّد توكن JWT قبل نهايته بعشر ثوانٍ مع الطلب التالي:

```text
POST /auth/refresh -> 200
GET /me -> 200
```

لا يوجد `401`، ولا يلاحظ المستخدم شيئًا.

## 2. توكن ينتهي قبل وقته

تنهي السيرفرات الحقيقية التوكنات قبل وقتها أحيانًا. يفعل السيناريو `token_expires` ذلك مع الطلب التالي:

```powershell
authserver jwt_refresh --scenario token_expires
```

سجّل الدخول، ثم افعل في التطبيق أي شيء يرسل طلبًا:

```text
Scenario: expire  GET /me  (the scenario has ended)
GET /me -> 401  Token expired
POST /auth/refresh -> 200
GET /me -> 200
```

في النافذة يفعل **إنهاء صلاحية التوكنات** على البطاقة الشيء نفسه في أي وقت.

## 3. عدة طلبات معًا

هذه أكثر حالة تخطئ فيها التطبيقات: تُحمَّل ثلاث صفحات معًا، وتحصل كلها على `401`، وتجدّد كل واحدة منها. يستخدم التجديد الثاني توكن تجديد قديمًا فيخرج المستخدم من حسابه.

```powershell
authserver jwt_refresh --scenario parallel
```

يحتجز السيرفر ثلاثة طلبات حتى تصل كلها، ثم يرد عليها كلها بـ `401`. افتح في تطبيقك صفحة ترسل ثلاثة طلبات، أو أرسلها من اختبار بـ `Future.wait`.

التطبيق الجيد يعطي هذا:

```text
Scenario: together  GET /me  (the scenario has ended)
GET /me -> 401  Token expired
GET /orders -> 401  Token expired
GET /products -> 401  Token expired
Scenario: one refresh arrived.
POST /auth/refresh -> 200
```

والتطبيق الذي لا يشارك التجديد يعطي هذا:

```text
Scenario: more than one refresh arrived. Number: 2. The app must share one refresh.
POST /auth/refresh -> 401  Refresh token was already used
```

## تحقق من النتيجة

في التطبيقات المولَّدة اختبار لهذه الحالة لا يحتاج سيرفرًا:

```powershell
flutter test test/core/network/dio_interceptor_test.dart
```

فيه اختبار اسمه `parallel 401 responses cause one refresh`.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| تجديد قبل كل طلب | مدة التوكن أقل من 20 ثانية. استخدم 30 أو أكثر |
| `Scenario: not enough parallel requests arrived within 10 seconds.` | أرسل التطبيق أقل من ثلاثة طلبات معًا |
| لا يفعل السيناريو شيئًا | ينتظر طلبًا ليس من طلبات الدخول. افتح صفحة تحمّل بيانات |

## صفحات ذات صلة

- [تجديد التوكن في التطبيق المولَّد](../generated-project.md#the-token-refresh)
- التالي: [اختبار فشل التجديد](failed-refresh.md)

</div>
