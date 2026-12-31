<div dir="rtl">

# عقود الـ API

يقرأ `apicontract` وصف الـ API، وينشئ منه سيرفرًا محليًا، ويبيّن ما يختلف في السيرفر الحقيقي. هو برنامج طرفية في [الحزمة الجديدة](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest).

يقرأ OpenAPI 3.0 و3.1، وSwagger 2 ‏(JSON أو YAML)، ومجموعات Postman 2، وملفات مشاريع [Auth Test Servers](auth-test-servers.md).

## من العقد إلى سيرفر

```powershell
apicontract show shop.yaml
apicontract mock shop.yaml --project servers.json
authserver --project servers.json
```

ينشئ `mock` مسارًا لكل طلب، ومعه رد لكل حالة في العقد. تُستخدم أمثلة العقد، وتناسب القيم الأخرى أنواعها. يجب أن يحتوي `POST` الحقول المطلوبة، وإلا رد السيرفر بـ `422`. يُختار نوع الدخول من العقد، ويمكنك تحديده بـ `--kind jwt_refresh`.

إذا استوردت العقد مرة أخرى تبقى المسارات الموجودة كما عدّلتها. الخيار `--replace` يأخذ الجديدة ويحتفظ بردودك الشرطية.

## التحويل

```powershell
apicontract convert shop.yaml --to postman --out shop.postman.json
apicontract convert servers.json --to openapi --out mock.json
```

الصيغ هي `openapi` ‏(3.0.3) و`swagger` ‏(2.0) و`postman` ‏(2.1). لا يُكتب فوق ملف موجود أبدًا. ولا تُكتب التوكنات، بل أسماء متغيرات مثل `{{token}}` فقط.

## المقارنة مع السيرفر الحقيقي

```powershell
apicontract compare servers.json https://api.example.com/openapi.json
```

العلامة `✕` لفرق قد يكسر تطبيقًا صُنع للعقد الأول: طلب أو حقل غير موجود، أو نوع آخر، أو قيمة قد تصبح `null`، أو حقل صار مطلوبًا. والعلامة `·` للفروق الأخرى.

يرسل `check` طلبات إلى سيرفر يعمل ويقارن الردود:

```powershell
$env:SHOP_TOKEN = "..."
apicontract check shop.yaml --url https://api.example.com --token-env SHOP_TOKEN
```

تُرسل طلبات `GET` فقط. الخيار `--changes` يرسل أيضًا `POST` و`PUT` و`PATCH` و`DELETE`، وقد تغيّر بيانات حقيقية، فاستخدمه مع نظام تجريبي فقط. يُقرأ التوكن من متغير، ولا يُرسل إلا إلى العنوان الذي تكتبه.

| رمز الخروج | المعنى |
|---|---|
| 0 | لا يوجد فرق يكسر التطبيق |
| 1 | لم تكتمل العملية |
| 2 | استخدام خاطئ |
| 3 | فروق قد تكسر التطبيق |

## الحدود

- لا يصف OpenAPI الـ WebSocket. ضع `x-websocket: true` في طلب `GET` كهذا. يُقرأ `text/event-stream` كـ Server-Sent Events. لا يجرّب `check` أيًا منهما.
- يُذكر ما لم يُفهم بالعلامة `!`: المراجع إلى ملفات أخرى، وwebhooks وcallbacks، وسكربتات Postman، والمحتوى الذي ليس JSON ولا نموذجًا.
- يُستخدم الخيار الأول فقط من `oneOf` و`anyOf`.
- لا تُقرأ القيود مثل `minLength` و`pattern` ولا تُكتب.
- يفتح `check` صفحة العنصر فقط إذا أعطت القائمة `id`، أو كان في العقد مثال.

</div>
