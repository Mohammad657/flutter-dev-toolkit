<div dir="rtl">

# عقود الـ API

يقرأ وصف الـ API، ويصنع منه سيرفرًا محليًا أو ميزات تطبيق، ويجد ما يختلف في السيرفر الحقيقي. هو الأمر `apicontract`، وجزء من نوافذ [السيرفرات](auth-test-servers.md) و[المولّد](add-features.md) و[مساحة العمل](workspace.md).

```mermaid
flowchart LR
    files[OpenAPI, Swagger,<br>Postman] --> read[القارئ]
    servers[servers.json] --> read
    read --> mock[mock] --> backend([سيرفر تجريبي])
    read --> features[features] --> app([ميزات Flutter])
    read --> convert[convert] --> other([صيغة أخرى])
    read --> compare[compare, check] --> report([الفروق])
```

## ما يقرؤه

| الصيغة | الإصدارات |
|---|---|
| OpenAPI | ‏3.0 و3.1، بصيغة JSON أو YAML |
| Swagger | ‏2، بصيغة JSON أو YAML |
| Postman | ‏Collections 2.0 و2.1 |
| Auth Test Servers | [ملفات المشاريع](server-options.md#a-project-file) |

```powershell
apicontract show examples/shop-api.yaml
```

```text
Shop 1.0.0   http://localhost:8001
Sign-in: bearer

  POST   /auth/login                              200   object
* GET    /products                                200   object
* POST   /products                                201   OneProduct
* GET    /products/{id}                           200   OneProduct
...
12 requests. The sign * means that a sign-in is needed.
```

الأجزاء التي لا تُفهم تُعرض بعلامة `!`، ولا تُترك بصمت أبدًا.

## من العقد إلى السيرفر

```powershell
apicontract mock shop.yaml --project servers.json --data
authserver --project servers.json
```

يصنع `mock` لكل طلب في العقد مسارًا فيه رد لكل حالة. تُستخدم أمثلة العقد، وتناسب القيم الأخرى أنواعها. يجب أن تكون في `POST` الحقول المطلوبة، وإلا حصل على `422`.

| الخيار | المعنى |
|---|---|
| `--data` | تصبح القوائم [بيانات تتغير فعلًا](test-server-data.md) |
| `--kind jwt_refresh` | يحدد نوع الدخول. دونه يُختار من العقد |
| `--replace` | يأخذ المسارات الجديدة بدل مساراتك، ويبقي ردودك الشرطية |

إذا استوردت من جديد بقيت المسارات الموجودة كما عدّلتها.

## من العقد إلى التطبيق

```powershell
apicontract features shop.yaml --app my_shop --out features.json
authgen feature features.json
```

يجب أن يكون التطبيق من المولّد، أو له البنية نفسها. راجع [إضافة الميزات](add-features.md#many-requests-from-a-contract).

## التحويل

```powershell
apicontract convert shop.yaml --to postman --out shop.postman.json
apicontract convert servers.json --to openapi --out mock.json
```

الصيغ هي `openapi` ‏(3.0.3) و`swagger` ‏(2.0) و`postman` ‏(2.1). لا يُكتب أبدًا فوق ملف موجود. لا تُكتب التوكنات، بل أسماء المتغيرات فقط مثل `{{token}}`.

> [!NOTE]
> في مجموعة Postman أمثلة وليست فيها أنواع. تضيع أسماء الأنواع المشتركة عند التحويل إليها، ويصبح حقل التصفية الذي بلا مثال نصًا.

<a id="compare-two-contracts"></a>

## قارن بين عقدين

```powershell
apicontract compare servers.json https://api.example.com/openapi.json
```

تدل `✕` على فرق قد يكسر تطبيقًا صُنع للعقد الأول: طلب أو حقل ناقص، أو نوع آخر، أو قيمة قد تصبح `null`، أو حقل صار مطلوبًا. وتدل `·` على بقية الفروق.

## قارن بسيرفر يعمل

```powershell
$env:SHOP_TOKEN = "..."
apicontract check shop.yaml --url https://api.example.com --token-env SHOP_TOKEN
```

يرسل هذا طلبات ويقارن الردود. تُرسل `GET` فقط.

| الخيار | المعنى |
|---|---|
| `--token-env NAME` | المتغير الذي فيه توكن Bearer |
| `--api-key-env X-API-Key=NAME` | ‏header والمتغير الذي فيه قيمته |
| `--changes` | يرسل أيضًا `POST` و`PUT` و`PATCH` و`DELETE` |

> [!WARNING]
> قد يغيّر `--changes` بيانات حقيقية. استخدمه مع نظام اختبار فقط.

لا يُرسل التوكن إلا إلى العنوان الذي تكتبه. لا تُتبع عناوين إعادة التوجيه، لأنها قد تأخذه إلى سيرفر آخر.

| رمز الخروج | المعنى |
|---|---|
| 0 | لا فرق يكسر التطبيق |
| 1 | تعذّر التنفيذ، أو لم يرد السيرفر |
| 2 | استخدام خاطئ |
| 3 | فروق قد تكسر التطبيق، أو السيرفر يطلب تسجيل الدخول |

## الحدود

- ليس في OpenAPI وصف لـ WebSocket. ضع على طلب `GET` كهذا `x-websocket: true`. يُقرأ `text/event-stream` على أنه Server-Sent Events. لا يجرّب `check` أيًا منهما.
- لا تُقرأ الإشارات إلى ملفات أخرى، ولا webhooks وcallbacks، ولا سكربتات Postman، ولا المحتوى الذي ليس JSON ولا نموذجًا.
- من `oneOf` و`anyOf` يُستخدم الخيار الأول فقط.
- لا تُقرأ حدود مثل `minLength` و`pattern` ولا تُكتب.
- يستطيع `check` فتح صفحة عنصر فقط إذا أعطت قائمته `id` أو كان في العقد مثال. ولا يرفع ملفات.

## صفحات ذات صلة

- [استيراد ملف OpenAPI](tutorials/import-openapi.md) و[مجموعة Postman](tutorials/import-postman.md) خطوة بخطوة
- [كل أوامر `apicontract`](cli.md#apicontract)

</div>
