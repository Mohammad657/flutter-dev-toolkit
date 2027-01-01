<div dir="rtl">

# البيانات والأدوار والبث

قوائم تغيّرها الطلبات فعلًا، ومستخدمون لكل منهم صلاحياته، واتصالات تبقى مفتوحة.

## بيانات تتغير فعلًا

```json title="servers.json"
{
  "Version": 1,
  "Servers": [{ "Kind": "jwt_refresh" }],
  "DataFile": "shop.db",
  "Collections": [
    {
      "Path": "products",
      "Request": { "title": "x", "price": 1.5 },
      "Seed": [{ "id": 1, "title": "Pen", "price": 2.5 }]
    }
  ]
}
```

```powershell
authserver --project servers.json
```

تعمل `GET` و`POST` و`PUT` و`PATCH` و`DELETE` على `/products` و`/products/{id}`: ما يضيفه `POST` يظهر في `GET` التالي. و`Request` مثال حقوله مطلوبة.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/servers-data-dark.webp">
  <img src="../images/ar/servers-data-light.webp" alt="مسار القائمة وعناصرها الأولى وحقولها المطلوبة">
</picture>

### البحث والتصفية والترتيب

| في العنوان | المعنى |
|---|---|
| `?title=Pen`، `?id=1,5` | للحقل هذه القيمة، أو إحدى هذه القيم |
| `?price_gte=5`، `_lte`، `_gt`، `_lt`، `_ne`، `_like` | مقارنة |
| `?q=blue pen` | العناصر التي فيها كل هذه الكلمات |
| `?sort=-price,title` | الترتيب، و`-` من الأعلى إلى الأدنى |
| `?page=2&limit=10` | صفحة واحدة. في الرد `total` و`pages` |

في الصفحة 20 عنصرًا دون `limit`، و1000 على الأكثر.

### شكل الرد

رد القائمة هو `{ "data": [...], "total": 3 }`. يحدد `Wrap` اسم القائمة و`WrapItem` الاسم حول العنصر الواحد. مع نص فارغ لا يوجد شيء حولها، ويكون العدد في الـ header ‏`X-Total-Count`.

تعطي `"Cursor": "cursor", "Next": "meta.next_cursor"` مؤشرًا بدل أرقام الصفحات. المؤشر هو معرّف آخر عنصر، وقيمته `null` بعد آخر جزء.

### احتفظ بالبيانات

مع `DataFile` تبقى العناصر في ملف SQLite بعد إعادة التشغيل. دونه تختفي عند توقف السيرفر. يعيد `POST /_test/reset` أو `authserver --reset` العناصر الأولى.

[طلباتك الخاصة](test-server-endpoints.md) تسبق البيانات على المسار نفسه، فتستطيع تجربة خطأ رغم ذلك.

ينشئ `apicontract mock shop.yaml --project servers.json --data` كل هذا من عقد.

## المستخدمون والأدوار

```json
{
  "Roles": { "admin": ["*"], "editor": ["products:*"], "viewer": ["products:read"] },
  "DefaultRoles": ["viewer"],
  "Users": [
    { "Login": "admin@example.com", "Password": "secret123", "Roles": ["admin"], "Values": { "name": "Adam" } }
  ]
}
```

توضع هذه المفاتيح في الملف نفسه. تحتاج البيانات `products:read` أو `products:create` أو `products:update` أو `products:delete`. ويمكن لطلب خاص بك أن يذكر `Permission`. من دونها يكون الرد `403`.

يحصل حساب التجربة والحسابات الجديدة على `DefaultRoles`. الأدوار في `GET /me` وفي التوكن. دون `Roles` يستطيع كل من سجّل الدخول فعل كل شيء.

## WebSocket وServer-Sent Events

```json
{
  "Live": [
    { "Path": "events", "Changes": "products", "Messages": [{ "After": 1, "Event": "hello", "Data": { "text": "Hi" } }] },
    { "Path": "chat", "Chat": true }
  ]
}
```

يعمل المسار نفسه بالطريقتين: ‏`ws://localhost:8001/events` هو WebSocket، و`GET` العادي هو Server-Sent Events. يُرسل التوكن في `Authorization`، أو في `?access_token=` حيث لا يستطيع المتصفح إرسال header. ويوقف `"Protected": false` الحماية.

| المفتاح | المعنى |
|---|---|
| `Messages` | ما يصل كل عميل جديد. `After` هو الانتظار بالثواني. تعيد `"Repeat": true` الرسائل بعد آخرها |
| `Changes` | قوائم من `Collections`. يُرسل كل تغيير باسم `products.created` أو `products.updated` أو `products.deleted` |
| `Chat` | ما يكتبه عميل WebSocket يصل إلى الجميع |

### أرسل رسالة أو اقطع الاتصال

```bash
curl -X POST http://localhost:8001/_test/push -H "Content-Type: application/json" \
  -d '{"path":"events","event":"order","data":{"id":7}}'
curl -X POST http://localhost:8001/_test/close
```

يرسل `push` رسالة إلى الجميع الآن، ويقطع `close` كل اتصال لترى هل يعيد التطبيق الاتصال. مع Server-Sent Events يحصل العميل الذي يعود بـ `Last-Event-ID` على الرسائل المرسلة التي فاتته.

يصل WebSocket ‏`{ "event": ..., "data": ... }`، أو البيانات فقط إذا لم يكن للحدث اسم. الرسائل نصية، وحجمها حتى 1 ميغابايت.

> [!NOTE]
> المسارات تحت `/_test/` لا تحتاج تسجيل دخول. توجد فقط إذا كانت في السيرفر بيانات أو اتصالات مفتوحة.

## صفحات ذات صلة

- [كل مفاتيح الملفات](server-options.md)
- في [`examples/servers-project.json`](../../examples/servers-project.json) بيانات واتصال مفتوح وقواعد معًا

</div>
