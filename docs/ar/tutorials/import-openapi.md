<div dir="rtl">

# استيراد ملف OpenAPI

حوّل ملف OpenAPI إلى سيرفر تسجّل الدخول إليه، وفيه قوائم تتغير فعلًا.

| | |
|---|---|
| **الهدف** | سيرفر تجريبي فيه كل طلبات العقد |
| **تحتاج** | [الأدوات](../installation.md) وعقدًا. يستخدم هذا الدرس [`examples/shop-api.yaml`](../../../examples/shop-api.yaml) |
| **الصعوبة** | سهل |

## 1. انظر إلى العقد

```powershell
apicontract show shop-api.yaml
```

```text
Shop 1.0.0   http://localhost:8001
Sign-in: bearer

  POST   /auth/login                              200   object
* GET    /products                                200   object
* POST   /products                                201   OneProduct
* GET    /products/{id}                           200   OneProduct
* PUT    /products/{id}                           200   OneProduct
* DELETE /products/{id}                           204
* GET    /orders                                  200   object
* POST   /orders                                  201   object
* POST   /products/{id}/photo                     200   object
* GET    /orders/{id}/invoice                     200
* GET    /order-events                            200   Order
* GET    /chat                                    200

12 requests. The sign * means that a sign-in is needed.
```

تذكر الأسطر التي تبدأ بـ `!` الأجزاء التي لم تُفهم. اقرأها قبل أن تكمل.

## 2. أنشئ السيرفر

```powershell
apicontract mock shop-api.yaml --project servers.json --data
```

```text
servers.json
  New: 6, replaced: 0, kept: 0

authserver --project "servers.json"
```

أصبحت الطلبات الاثنا عشر ستة عناصر، لأن `--data` يصنع قائمة واحدة لكل طلبات `/products`، وواحدة لطلبات `/orders`.

## 3. شغّله

```powershell
authserver --project servers.json
```

ليس في هذا العقد تجديد، لذلك النوع `jwt` والمنفذ 8002.

## تحقق من النتيجة

في طرفية ثانية:

```powershell
$body = '{"email":"user@example.com","password":"secret123"}'
$token = (Invoke-RestMethod http://localhost:8002/auth/login -Method Post -ContentType application/json -Body $body).token
$me = @{ Authorization = "Bearer $token" }
Invoke-RestMethod http://localhost:8002/products -Method Post -Headers $me -ContentType application/json -Body '{"title":"Lamp","price":19}'
(Invoke-RestMethod "http://localhost:8002/products?q=lamp" -Headers $me).total
```

يطبع آخر سطر `1`: المنتج الذي أضفته في القائمة. وتعرض الصفحة `http://localhost:8002/swagger` كل الطلبات.

## عندما يتغير العقد

شغّل أمر `mock` نفسه من جديد. تُضاف الطلبات الجديدة وتبقى التي عدّلتها. ويأخذ `--replace` الجديدة مكانها.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| الصيغة غير معروفة | يجب أن يكون في أعلى الملف `openapi` أو `swagger` أو `info` مع `item` |
| إشارة إلى خارج الملف | اجمع كل الأجزاء في ملف واحد أولًا. تفعل ذلك أدوات مثل `redocly bundle` |
| يحصل `POST` على `422` | تنقص في طلبك الحقول المطلوبة في العقد |
| نوع الدخول خاطئ | احذف `servers.json` وشغّل `mock` مع `--kind jwt_refresh` |

## صفحات ذات صلة

- [عقود الـ API](../api-contracts.md)
- [البيانات والأدوار والبث](../test-server-data.md)
- التالي: [إنشاء ميزات من عقد](features-from-a-contract.md)

</div>
