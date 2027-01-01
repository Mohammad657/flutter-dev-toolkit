<div dir="rtl">

# الانتقال إلى السيرفر الحقيقي

يعمل التطبيق مع السيرفر التجريبي. قارن السيرفر الحقيقي بالعقد، ثم بدّل، واحتفظ بطريق للرجوع.

| | |
|---|---|
| **الهدف** | يتصل التطبيق بالسيرفر الحقيقي بعد فحص |
| **تحتاج** | [مساحة عمل](../workspace.md) اكتملت خطواتها من 1 إلى 6، وعنوان السيرفر، وتوكنًا له |
| **الصعوبة** | متوسط |

سُجّلت المخرجات أدناه مع سيرفر تجريبي ثانٍ مكان السيرفر الحقيقي.

## 1. اعرف أين أنت

```powershell
workspace status
```

```text
shop
  ✓ 1. Workspace   C:\dev\shop
  ✓ 2. API contract   Shop   •   12 requests
  ✓ 3. Test server   jwt  http://localhost:8002
  ✓ 4. Flutter app   my_shop
  ✓ 5. Project Doctor   Nothing stops the build.
  ✓ 6. Tests   Analyze and tests passed, and the app understands its test server.
  > 7. Real backend   Compare it with the contract, then switch to it.
```

## 2. قارن

ضع توكن حساب اختبار في متغير. لا يُعرض ولا يُحفظ.

```powershell
$env:SHOP_TOKEN = "..."
workspace backend https://api.example.com --token-env SHOP_TOKEN
```

```text
-   GET /chat   A connection that stays open is not tried automatically
ok  GET /orders   200
      · 200.total: In the answer, but not in the contract
ok  GET /products   200
ok  GET /products/{id}   200
ok  GET /orders/{id}/invoice   200
-   POST /orders   Not sent, because it may change data
...
  ✓ 7. Real backend   Answers that fit the contract: 4, not tried: 8
```

| العلامة | المعنى |
|---|---|
| `ok` | الرد يطابق العقد |
| `✕` | فرق قد يكسر التطبيق |
| `·` | فرق لا يضر |
| `-` | لم يُجرَّب، مع السبب |

أُرسلت طلبات `GET` فقط. أعطِ عقد السيرفر أيضًا فتُقارن بقية الطلبات على الورق:

```powershell
workspace backend https://api.example.com --token-env SHOP_TOKEN --contract https://api.example.com/openapi.json
```

## 3. حل الفروق

لكل `✕` قرّر من المصيب. إذا كان السيرفر فصحّح العقد، ثم شغّل `workspace server` و`workspace features` و`workspace test` من جديد. وإذا كان العقد فأرِ السطر لفريق السيرفر.

## 4. بدّل

```powershell
workspace switch
```

```text
lib/core/config/environment.dart
  - 7:   prod('https://api.example.com/');
  + 7:   prod('https://api.your-shop.com/');
Nothing has changed. Add --yes to write it.
```

```powershell
workspace switch --yes
```

تبقى البيئة `dev` على السيرفر التجريبي. وتستخدم نسخة الـ release و`--flavor prod` السيرفر الحقيقي.

## تحقق من النتيجة

```powershell
cd my_shop
flutter run --flavor prod
```

سجّل الدخول بحساب اختبار في السيرفر الحقيقي. جرّب بيدك ما لم يُرسل: الإنشاء والتعديل والحذف والرفع والرسائل الحيّة.

## الرجوع

يطبع `switch --yes` أمر الرجوع:

```powershell
projectdoctor undo my_shop
```

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| `401: This status is not in the contract` في كل سطر | التوكن ناقص أو منتهٍ أو يخص نظامًا آخر |
| لا يطابق السيرفر العقد فلم يُبدَّل شيء | حل أسطر `✕` أولًا. يبدّل `--anyway` رغمها |
| لم يصل رد | هل العنوان صحيح مع مساره الأساسي مثل `/v1`؟ |
| يعمل التطبيق لكن العناصر الجديدة تفشل | لم يُقارن `POST`. استخدم `--contract`، أو جرّبه على نظام اختبار بـ `apicontract check --changes` |

## صفحات ذات صلة

- [السيرفر الحقيقي في مساحة العمل](../workspace.md#the-real-backend)
- [قارن بين عقدين](../api-contracts.md#compare-two-contracts)

</div>
