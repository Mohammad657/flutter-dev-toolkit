<div dir="rtl">

# اختبار فشل التجديد

قد يفشل التجديد بطريقتين تحتاجان ردّي فعل متعاكسين. إذا رفضه السيرفر فقد انتهت الجلسة. وإذا انقطعت الشبكة فقط وجب أن يبقى المستخدم في حسابه.

| | |
|---|---|
| **الهدف** | دليل على أن التطبيق يميّز بين الحالتين |
| **تحتاج** | تطبيقًا [مربوطًا بسيرفر تجريبي](connect-a-test-server.md) |
| **الصعوبة** | متوسط |

## 1. السيرفر يرفض

```powershell
authserver jwt_refresh --scenario refresh_fails
```

سجّل الدخول، ثم افعل شيئًا يرسل طلبًا:

```text
Scenario: expire  GET /me
GET /me -> 401  Token expired
Scenario: revoke  POST /auth/refresh  (the scenario has ended)
POST /auth/refresh -> 401  Invalid refresh token
```

**يجب أن** ينتقل التطبيق إلى صفحة الدخول مرة واحدة. سجّل الدخول من جديد: انتهى السيناريو، ويعمل كل شيء.

ابحث عن هذه الأخطاء: تبقى الصفحة وتعرض خطأ إلى الأبد، أو يطلب التطبيق التجديد مرة بعد مرة، أو تبقى البيانات القديمة ظاهرة.

## 2. الشبكة تنقطع

أوقف السيرفر وشغّله بالسيناريو الآخر:

```powershell
authserver jwt_refresh --scenario refresh_offline
```

سجّل الدخول وأرسل طلبًا:

```text
Scenario: expire  GET /me
GET /me -> 401  Token expired
Scenario: disconnect  POST /auth/refresh  (the scenario has ended)
POST /auth/refresh -> the connection was closed without an answer
```

**يجب أن** يعرض التطبيق خطأ ويبقي المستخدم في حسابه. أعد المحاولة في التطبيق، وينجح التجديد هذه المرة.

## 3. الحالتان في اختبار واحد

يستطيع سيناريو خاص بك أن يلعبهما واحدة بعد الأخرى:

```json title="server.json"
{
  "Port": 8001,
  "Scenario": [
    { "On": "api", "Do": "expire" },
    { "On": "refresh", "Do": "disconnect" },
    { "On": "api", "Do": "expire", "Times": 1 },
    { "On": "refresh", "Do": "revoke" }
  ]
}
```

```powershell
authserver jwt_refresh server.json
```

## تحقق من النتيجة

في التطبيقات المولَّدة اختبار لكل حالة:

```powershell
flutter test test/core/network/dio_interceptor_test.dart
```

ابحث عن `a rejected refresh ends the session` و`a network error during refresh keeps the session`.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| يخرج المستخدم في الجزء 2 | ينهي التطبيق الجلسة عند كل خطأ. أنهها فقط مع `400` و`401` و`403` |
| يحتاج السيناريو توكنًا ينتهي | شغّلت نوعًا بلا تجديد. استخدم `jwt_refresh` أو `oauth2` أو `otp` |
| لا يحدث شيء في التطبيق | ليس في هذه الصفحة طلب. اسحب للتحديث أو افتح قائمة |

## صفحات ذات صلة

- [سيناريوهات خاصة بك](../test-server-endpoints.md#your-own-scenarios)
- [تجديد التوكن في التطبيق المولَّد](../generated-project.md#the-token-refresh)

</div>
