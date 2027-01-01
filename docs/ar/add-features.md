<div dir="rtl">

# إضافة ميزات إلى التطبيق

يكتب المولّد ميزة من مثال واحد، أو مجموعة كاملة من عقد API. يعمل على المشاريع التي أنشأها، وعلى غيرها إذا كانت لها البنية نفسها.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/generator-contract-dark.webp">
  <img src="../images/ar/generator-contract-light.webp" alt="طلبات عقد اختيرت لتطبيق">
</picture>

## طلب واحد

افتح **إضافة ميزة أو API** واختر المشروع. اختر ميزة جديدة أو موجودة، ثم اكتب نوع الطلب والمسار ومثالًا للرد.

| المسار | المعنى |
|---|---|
| `products/{id}` | للطلب مدخل اسمه `id` |
| `products?page=1` | مدخل اختياري `page` قيمته الأولى `1` |
| `products?cursor=` | يحمّل المزيد بالـ cursor التالي في الرد، مثل `meta.next_cursor`. أما `starting_after` وما يشبهه فيستخدم معرّف آخر عنصر |

يمكن أن يكون محتوى الطلب JSON أو form-urlencoded أو multipart. في طلب multipart تعني القيمة `"@file"` ملفًا يختاره المستخدم.

تكتب الأداة الـ entity والمودل ومصدر البيانات والـ repository وحالة الاستخدام والحالة والصفحة واختبارًا، وتربطها في الـ router والحقن. ثم تنسّق الكود الجديد وتحلله وتختبره.

في الطرفية، مع [`examples/feature.json`](../../examples/feature.json):

```powershell
authgen feature-plan feature.json    # what would be added
authgen feature-diff feature.json    # every changed line, like git diff
authgen feature feature.json         # writes and checks it
```

<!-- demo: model -->

<a id="how-types-are-found"></a>

## كيف تُعرف الأنواع

| في المثال | في Dart |
|---|---|
| `1`، `10.5`، `true`، `"text"` | `int`، `double`، `bool`، `String` |
| `1` في عنصر و`10.5` في آخر | `double` |
| `"2026-01-15"` أو `"2026-01-15T10:30:00Z"` | `DateTime` |
| كائن | صنف خاص يحمل اسم أبيه: `ProductCategory` |
| قائمة كائنات | `List<OrderLine>`. تُقرأ كل العناصر، فيُعرف الحقل الموجود في واحد منها فقط |
| `null` في كل العناصر | `String?`، ويذكر الملخص ذلك |

كل حقل قد يكون `null`، وتقبل القارئات رقمًا أُرسل كنص. الحقل الناقص لا يُسقط التطبيق.

تبحث الأداة عن البيانات في `data` و`items` و`results` وما يشبهها. إذا اختارت مكانًا آخر فاكتب في **مكان البيانات** (‏`DataPath`) القيمة `data.items`، أو `.` للرد كله.

## أنواع الصفحات

| الطلب | الصفحة |
|---|---|
| `GET` لقائمة | قائمة مع تحميل وخطأ ومحاولة جديدة |
| `GET` لقائمة فيها `page` أو `limit` أو `q` أو `sort` أو cursor | تحمّل المزيد أثناء التمرير، مع حقل بحث ولوحة تصفية |
| `GET` لعنصر | صفحة تفاصيل |
| `POST`، `PUT`، `PATCH` | نموذج مع تحقق |
| `DELETE` | زر يسأل أولًا |
| `GET` مع `Live`: ‏`sse` أو `websocket` | رسائل تصل وحدها، ويعيد التطبيق الاتصال بالجلسة نفسها |
| `GET` مع `Download` | حفظ ملف مع نسبة التقدم |

لا تعمل الرسائل الحيّة ولا التنزيلات في المتصفح.

<a id="many-requests-from-a-contract"></a>

## طلبات كثيرة من عقد

اختر **من عقد API** وافتح ملف OpenAPI أو Swagger أو Postman. الطلبات الموجودة في التطبيق وطلبات تسجيل الدخول لا تُعرض للإضافة. وتُربط الطلبات التي تخص بعضها:

| في العقد | في التطبيق |
|---|---|
| `GET /products` و`GET /products/{id}` | تفتح القائمة العنصر |
| `POST /products` | زر لعنصر جديد، ثم تُحمَّل القائمة من جديد |
| `PUT` أو `PATCH /products/{id}` | زر تعديل، ويبدأ النموذج بقيم العنصر |
| `DELETE /products/{id}` | زر حذف يسأل أولًا |
| محتوى `multipart` فيه حقل `binary` | زر يختار ملفًا، ونسبة تقدم الرفع |
| رد من نوع PDF أو صورة أو ملف آخر | صفحة تحفظ الملف |
| رد `text/event-stream` أو `x-websocket: true` | صفحة رسائل حيّة |

الشيء نفسه في الطرفية، مع [`examples/shop-api.yaml`](../../examples/shop-api.yaml):

```powershell
apicontract features examples/shop-api.yaml --app my_shop --out features.json
authgen feature-diff features.json
authgen feature features.json
```

يأخذ `--only products,orders` هاتين الميزتين فقط.

## شاهده قبل كتابته

يعرض **عرض التغييرات** كل ملف بأسطره الجديدة والمحذوفة. لا يُكتب شيء على القرص قبل أن تضغط **إضافة إلى المشروع**. إذا تغيّر ملف في هذه الأثناء توقفت الإضافة.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/generator-diff-dark.webp">
  <img src="../images/ar/generator-diff-light.webp" alt="أسطر جديدة في الـ router قبل كتابتها">
</picture>

## التراجع

يعيد **تراجع عن الإضافة** كل ملف كما كان، حتى بعد إغلاق الأداة. تُحفظ آخر 30 إضافة لكل مشروع. إذا عدّلت أحد الملفات بعدها توقف التراجع. في الطرفية يتخلص `--force` من تعديلاتك في هذه الملفات أيضًا:

```powershell
authgen feature-undo my_shop
```

<a id="a-project-that-was-made-another-way"></a>

## مشروع أُنشئ بطريقة أخرى

```powershell
authgen check my_old_app
```

يعرض هذا ما يحتاجه الكود المضاف، وهل هو في المشروع: الحزم، و`lib/app/router.dart` وفيه الصنف `Routes`، و`lib/app/injection.dart` وفيه `getIt`، و`lib/core/error/result.dart` وفيه `Ok` و`Err`، وغيرها. رمز الخروج `0` إذا وُجد كل ذلك. إذا نقص شيء فلا يُكتب شيء.

## صفحات ذات صلة

- [كل خيارات الميزة](generator-options.md#feature-options)
- [إنشاء ميزات من عقد](tutorials/features-from-a-contract.md) خطوة بخطوة

</div>
