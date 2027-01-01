<div dir="rtl">

# طلباتك الخاصة

أضف أي مسار إلى السيرفر التجريبي: ما يستقبله، وما يرد به، وكم ينتظر، ومتى يرد بشيء آخر.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/servers-rules-dark.webp">
  <img src="../images/ar/servers-rules-light.webp" alt="طلب له ردّان شرطيان">
</picture>

## أضف طلبًا

في النافذة افتح **الـ APIs الخاصة بي** واضغط **إضافة API**. القائمة مشتركة بين كل السيرفرات، ويعمل التغيير فورًا والتطبيق يعمل.

| الإعداد | ملاحظات |
|---|---|
| النوع والمسار | `GET` أو `POST` أو `PUT` أو `PATCH` أو `DELETE`. استخدم `products/{id}` لمتغيّر. ‏`products/new` يسبقه |
| الطلب | مثال للمقارنة. الحقول الناقصة والأنواع الخاطئة تحصل على `422`. فارغ: يقبل كل شيء |
| الحالة | لكل حالة ردها، فتستطيع التبديل بينها |
| الرد | أي JSON: كائن أو قائمة أو لا شيء |
| محمي | يحتاج دخولًا صحيحًا |
| التأخير | حتى 60 ثانية، لترى حالات التحميل |

في الملف يكون الطلب نفسه عنصرًا في `Apis`:

```json title="server.json"
{
  "Port": 8001,
  "TokenSeconds": 60,
  "Apis": [
    {
      "Method": "GET",
      "Path": "products?page=1",
      "Responses": { "200": { "data": [{ "id": 1, "title": "Phone", "price": 10.5 }] } }
    },
    {
      "Method": "POST",
      "Path": "products",
      "Request": { "title": "Phone", "price": 10.5 },
      "Status": 201,
      "Responses": { "201": { "message": "Created", "data": { "id": 2, "title": "{{title}}" } } }
    }
  ]
}
```

```powershell
authserver jwt_refresh server.json
```

ما يأتي بعد `?` في المسار لتوثيق السيرفر فقط، ولا يلزم أن يكون في الطلب.

## أعد ما أرسله التطبيق

تُستبدل `{{name}}` بقيمة من المسار أو العنوان أو محتوى الطلب:

```json
{ "message": "Created", "data": { "id": "{{id}}", "title": "{{title}}" } }
```

تُكتب القيمة التي داخل أخرى بنقطة، مثل `{{user.name}}`.

الردود ثابتة: لا يغيّر `POST` ما يعيده `GET` التالي. لذلك استخدم [بيانات تتغير](test-server-data.md).

## بدّل إلى خطأ

غيّر الحالة في القائمة من `200` إلى `500` فيحصل الطلب التالي على الخطأ. الحالة 400 أو أعلى تُرسل لكل طلب دون فحص محتواه.

## الردود الشرطية

يمكن أن يكون للطلب `Rules`. ترد أول قاعدة مناسبة، ولا يُقارن الطلب بالمثال عندها:

```json
{
  "Method": "GET",
  "Path": "products",
  "Responses": { "200": { "data": [] } },
  "Rules": [
    { "When": ["query.page > 1", "header.X-Role = admin"], "Status": 200, "Response": { "page": "{{page}}" } },
    { "When": "header.X-Role missing", "Status": 403 }
  ]
}
```

يجب أن تصح كل أسطر `When`. لكل سطر ثلاثة أجزاء:

| الجزء | القيم |
|---|---|
| المكان | `query.` أو `header.` أو `body.` أو `path.` ثم اسم. يصل `body.user.tags.0` إلى القيم الداخلية |
| المقارنة | `=`، `!=`، `>`، `<`، `contains`، `exists`، `missing` |
| القيمة | نص أو رقم. لا قيمة مع `exists` و`missing` |

دون `Response` يُرسل الرد المحفوظ لتلك الحالة. ويعمل `DelaySeconds` هنا أيضًا. في النافذة تجد القواعد في **ردود شرطية**.

<a id="your-own-scenarios"></a>

## سيناريوهات خاصة بك

السيناريو قائمة خطوات. تنتظر الخطوة طلبًا يناسب `On`، وتأتي التالية بعد `Times` من الطلبات. يُرد على الطلبات الأخرى كالمعتاد.

```json
{
  "TokenSeconds": 300,
  "Scenario": [
    { "On": "GET /products", "Do": "answer", "Status": 429, "Times": 2 },
    { "On": "api", "Do": "delay", "Seconds": 3 }
  ]
}
```

| `On` | الطلبات |
|---|---|
| `api` | كل المسارات ما عدا مسارات الدخول |
| `login`، `refresh` | هذه فقط |
| `any` | كلها |
| `GET /products/{id}` | مسار واحد |

| `Do` | ما يحدث |
|---|---|
| `expire` | تنتهي توكنات الدخول |
| `revoke` | تنتهي كل التوكنات، ومنها توكنات التجديد |
| `together` | ينتظر عدد `Times` من الطلبات بعضها، ثم تحصل كلها على `401`. من 2 إلى 20 |
| `answer` | يرسل `Status`، مع `Response` إن وُجد |
| `delay` | ينتظر `Seconds` ثم يرد كالمعتاد |
| `timeout` | ينتظر `Seconds` ثم يغلق دون رد |
| `disconnect` | يغلق فورًا دون رد |

ويمكن أن يكون `Scenario` اسم [سيناريو جاهز](auth-test-servers.md#play-a-scenario). في النافذة تجد في **السيناريوهات** الجاهزة منها وخطواتك، وتبدأها على سيرفر يعمل.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/servers-scenarios-dark.webp">
  <img src="../images/ar/servers-scenarios-light.webp" alt="سيناريوهات جاهزة، ينتظر أحدها خطوته الأولى">
</picture>

## الاستيراد والتصدير

ينشئ **استيراد عقد** طلبات من ملف OpenAPI أو Swagger أو Postman ويبقي طلباتك. ويكتب **تصدير** كل مسارات السيرفر كعقد. الأمر لكليهما هو [`apicontract`](api-contracts.md).

## صفحات ذات صلة

- [كل مفاتيح الملفات](server-options.md)
- [كتابة سيرفر تجريبي يدويًا](tutorials/mock-backend.md)

</div>
