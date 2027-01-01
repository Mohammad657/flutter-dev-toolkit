<div dir="rtl">

# إنشاء ميزات من عقد

أضف إلى تطبيق صفحات ومودلز وطلبات واختبارات لكل طلب في عقد، وشاهد كل سطر قبل كتابته.

| | |
|---|---|
| **الهدف** | المنتجات والطلبات في التطبيق، مربوطة ببعضها |
| **تحتاج** | تطبيق [إنشاء تطبيق](generate-an-app.md) محفوظًا في Git، و[`examples/shop-api.yaml`](../../../examples/shop-api.yaml) |
| **الصعوبة** | متوسط |

## 1. اختر الطلبات

```powershell
apicontract features shop-api.yaml --app my_shop --out features.json --only products,orders
```

تعرض المخرجات كل طلب حسب الميزة. تعني `+` أنه سيُضاف. وتعني `-` أنه لن يُضاف مع ذكر السبب، مثل وجوده في التطبيق. في الملف `features.json` كل ما وُجد، وتستطيع تغيير الأسماء والعناوين فيه.

## 2. انظر إلى التغييرات

```powershell
authgen feature-diff features.json
```

المخرجات بشكل `git diff`. لم يُكتب شيء بعد. جزء من الـ router:

```diff
 abstract final class Routes {
   static const splash = '/splash';
   static const signIn = '/sign-in';
   static const home = '/';
+  static const getProducts = '/products/get-products';
+  static const createProduct = '/products/create-product';
```

يعطي `authgen feature-plan features.json` ملخصًا بالكلمات.

## 3. اكتبها

```powershell
authgen feature features.json
```

تكتب الأداة الملفات، وتضيف الحزم إذا احتاجها طلب، وتنسّق الكود، ثم تشغّل `flutter analyze` والاختبارات الجديدة:

```text
✓ flutter analyze has no issues
✓ The request test passed
```

ثم تطبع السطر الذي يفتح كل صفحة جديدة.

## 4. افتح صفحة

في الصفحة الرئيسية سطر لكل صفحة لا تحتاج قيمة، مثل القوائم. ولفتح صفحة من مكان آخر استخدم سطرها:

```dart
context.push(Routes.getProducts);
```

تفتح القائمة التفاصيل، وفي التفاصيل زرّا التعديل والحذف، وفي القائمة زر لمنتج جديد. تأتي هذه الروابط من المسارات في العقد.

## تحقق من النتيجة

شغّل السيرفر من [العقد نفسه](import-openapi.md)، وشغّل التطبيق بعنوانه:

```powershell
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:8002/
```

> [!NOTE]
> يتوقع تطبيق الدرس السابق `access_token` وتجديدًا. أما عقد المتجر فيعطي سيرفرًا من النوع `jwt` ليس فيه أي منهما. أنشئ السيرفر مع `--kind jwt_refresh` لهذا التطبيق، أو دع [مساحة العمل](../workspace.md) تصنع زوجًا متوافقًا.

## التراجع

```powershell
authgen feature-undo my_shop
```

يعود كل ملف كما كان. إذا عدّلت أحدها ذكرته الأداة وتوقفت.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| لا يصف العقد الرد كـ JSON | أضف مثالًا أو schema للحالة `200` في هذا الطلب |
| يوجد مودل بحقول أخرى | يعطي طلبان الاسم نفسه لشيئين مختلفين. حدّد `ModelName` في `features.json` |
| بنية المشروع مختلفة | أُنشئ التطبيق بطريقة أخرى. راجع `authgen check my_shop` |

## صفحات ذات صلة

- [إضافة ميزات إلى التطبيق](../add-features.md)
- [خيارات الميزة](../generator-options.md#feature-options)

</div>
