<div dir="rtl">

# كتابة سيرفر تجريبي يدويًا

لا يوجد عقد بعد، والتطبيق لا يستطيع الانتظار. اكتب سيرفرًا فيه بيانات وقاعدة ورد بطيء وأدوار في ملف واحد.

| | |
|---|---|
| **الهدف** | سيرفر لتطبيق ملاحظات في ملف واحد تحفظه في Git |
| **تحتاج** | [الأدوات](../installation.md) |
| **الصعوبة** | متوسط |

## 1. السيرفر وبياناته

الملف كاملًا هو [`examples/mock-backend.json`](../../../examples/mock-backend.json). يبدأ بسيرفر واحد وقائمة واحدة:

```json title="mock-backend.json"
{
  "Version": 1,
  "Servers": [{ "Kind": "jwt_refresh", "Port": 8001, "TokenSeconds": 60 }],
  "Collections": [
    {
      "Path": "notes",
      "Request": { "text": "Buy milk" },
      "Seed": [
        { "id": 1, "text": "First note", "done": false },
        { "id": 2, "text": "Second note", "done": true }
      ]
    }
  ]
}
```

‏`Request` مثال لملاحظة جديدة، لذلك `text` مطلوب.

## 2. مسار بقاعدة

المسارات التي ليست قوائم توضع في `Apis`. يعمل هذا الكوبون إلا إذا كان رمزه `EXPIRED`:

```json
{
  "Method": "GET",
  "Path": "coupons/{code}",
  "Responses": { "200": { "code": "{{code}}", "discount": 10 } },
  "Rules": [
    { "When": "path.code = EXPIRED", "Status": 422, "Response": { "message": "The coupon {{code}} has expired" } }
  ]
}
```

## 3. صفحة بطيئة للمدراء

```json
{
  "Method": "GET",
  "Path": "reports",
  "Permission": "reports:read",
  "DelaySeconds": 2,
  "Responses": { "200": { "total": 12 } }
}
```

تقول الأدوار من يملك الصلاحية، وهي بجانب `Servers`:

```json
{
  "Roles": { "admin": ["*"], "member": ["notes:*"] },
  "DefaultRoles": ["member"],
  "Users": [
    { "Login": "admin@example.com", "Password": "secret123", "Roles": ["admin"], "Values": { "name": "Adam" } }
  ]
}
```

## 4. شغّله

```powershell
authserver --project mock-backend.json
```

## تحقق من النتيجة

```powershell
function SignIn($email) { (Invoke-RestMethod http://localhost:8001/auth/login -Method Post -ContentType application/json -Body "{`"email`":`"$email`",`"password`":`"secret123`"}").access_token }
$me = @{ Authorization = "Bearer $(SignIn user@example.com)" }
Invoke-RestMethod http://localhost:8001/notes -Method Post -Headers $me -ContentType application/json -Body '{"text":"Third note"}'
Invoke-RestMethod "http://localhost:8001/notes?done=true" -Headers $me
```

هذه هي الردود، والحالة في أولها:

| الطلب | الرد |
|---|---|
| `GET /notes` | `200`، ملاحظتان و`"total":2` |
| `POST /notes` مع `{"text":"Third note"}` | `201`، مع `"id":3` |
| `POST /notes` مع `{}` | `422`، `"text":["This field is required"]` |
| `GET /notes?done=true` | `200`، ملاحظة واحدة |
| `GET /coupons/SPRING` | `200`، `{"code":"SPRING","discount":10}` |
| `GET /coupons/EXPIRED` | `422`، `The coupon EXPIRED has expired` |
| `GET /reports` كـ `user@example.com` | `403`، `Missing permission: reports:read` |
| `GET /reports` كـ `admin@example.com` | `200` بعد ثانيتين |

## خطوات تالية

- يبقي `"DataFile": "notes.db"` الملاحظات بعد إعادة التشغيل.
- يرسل `"Live": [{ "Path": "events", "Changes": "notes" }]` كل تغيير إلى التطبيق.
- يصنع `apicontract convert mock-backend.json --to openapi --out notes-api.json` أول عقد لفريق السيرفر.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| مفتاح غير معروف في ملف المشروع | في الاسم خطأ إملائي. تُحسب الأحرف الكبيرة والصغيرة |
| `405 Use GET or POST` | تحتاج `PUT` و`PATCH` و`DELETE` معرّفًا، مثل `/notes/1` |
| تختفي التغييرات بعد إعادة التشغيل | هذا طبيعي دون `DataFile` |

## صفحات ذات صلة

- [طلباتك الخاصة](../test-server-endpoints.md) و[البيانات](../test-server-data.md)
- [كل المفاتيح](../server-options.md)

</div>
