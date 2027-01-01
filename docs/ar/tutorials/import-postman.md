<div dir="rtl">

# استيراد مجموعة Postman

استخدم مجموعة Postman كعقد: سيرفرًا، وملف OpenAPI لأدوات أخرى.

| | |
|---|---|
| **الهدف** | سيرفر تجريبي وملف OpenAPI من مجموعة |
| **تحتاج** | [الأدوات](../installation.md) ومجموعة. يستخدم هذا الدرس [`examples/shop.postman.json`](../../../examples/shop.postman.json) |
| **الصعوبة** | سهل |

## 1. صدّر مجموعتك

افتح قائمة المجموعة في Postman واختر **Export** ثم الصيغة **Collection v2.1**.

احفظ أولًا مثالًا لرد كل طلب، فهو المكان الوحيد الذي تقول فيه المجموعة كيف يبدو الرد. الطلب الذي ليس له مثال يعطي تنبيهًا:

```text
! Postman has no saved answer for this request: GET /products
```

> [!IMPORTANT]
> انظر داخل الملف المصدَّر قبل مشاركته. قد يكتب Postman فيه توكنات وكلمات مرور حقيقية.

## 2. انظر إليها

```powershell
apicontract show shop.postman.json
```

في القائمة الطلبات الاثنا عشر نفسها التي في [ملف OpenAPI](import-openapi.md) الذي صُنعت منه هذه المجموعة. ليست للأنواع أسماء، لأن Postman لا يعرفها.

## 3. أنشئ السيرفر

```powershell
apicontract mock shop.postman.json --project servers.json --data
authserver --project servers.json
```

تصبح مجلدات المجموعة أسماء الميزات لاحقًا. وتُملأ المتغيرات مثل `{{baseUrl}}` بالقيم الموجودة في المجموعة.

## 4. اكتب ملف OpenAPI

```powershell
apicontract convert shop.postman.json --to openapi --out shop-from-postman.json
```

لا يُكتب أبدًا فوق ملف موجود.

## تحقق من النتيجة

قارن المجموعة بالعقد الأصلي:

```powershell
apicontract compare shop-api.yaml shop.postman.json
```

```text
GET /products
  ✕ query.price_gte: number / string

Differences that can break an app: 1
```

هذا ما لا تستطيع المجموعة حفظه: لم يكن لحقل التصفية مثال فضاع نوعه. أعطه قيمة في Postman، مثل `5`، فيختفي الفرق.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| كل قيمة نص | الأمثلة في Postman فارغة. احفظ ردودًا حقيقية |
| `Not supported: scripts` | لا تُقرأ السكربتات، وتعمل الطلبات رغم ذلك |
| حقل فيه `{{id}}` قيمته `null` | أعطِ المتغير قيمة في المجموعة |

## صفحات ذات صلة

- [عقود الـ API](../api-contracts.md)
- [كتابة سيرفر تجريبي يدويًا](mock-backend.md)

</div>
