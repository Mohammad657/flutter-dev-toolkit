<div dir="rtl">

# مساحة العمل

الطريق كله من عقد الـ API إلى تطبيق مجرَّب يتصل بالسيرفر الحقيقي. يربط ملف واحد اسمه `workspace.json` بين الأجزاء، وتعمل كل أداة دونه أيضًا.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/workspace-dark.webp">
  <img src="../images/ar/workspace-light.webp" alt="اكتملت أربع خطوات من سبع، والتالية Project Doctor، ويعرض السجل طلبات السيرفر">
</picture>

هي النافذة الرئيسية، والأمر `workspace`. على Linux وmacOS اسم الأمر `flutter-workspace`.

## الخطوات السبع

<!-- demo: route -->

| الخطوة | الأمر | ما يحدث |
|---|---|---|
| 1. مساحة العمل | `workspace new shop` | ينشئ الملف في مجلد |
| 2. العقد | `workspace contract shop.yaml` | يقرأ OpenAPI أو Swagger أو Postman وينسخه إلى مساحة العمل |
| 3. السيرفر التجريبي | `workspace server` | ينشئ `servers.json` ببيانات العقد ومساراته واتصالاته |
| 4. التطبيق | `workspace app my_shop` | ينشئ تطبيق Flutter فيه ميزة لكل جزء من العقد |
| 5. ‏Project Doctor | `workspace doctor` | يقارن المشروع بأدوات هذا الجهاز |
| 6. الاختبارات | `workspace test` | يحلل التطبيق ويختبره، ثم يدعه يدخل إلى السيرفر التجريبي ويقرأ كل قائمة |
| 7. السيرفر الحقيقي | `workspace backend <address>` ثم `workspace switch` | يقارن الردود بالعقد، ثم يضع العنوان في التطبيق |

يعرض `workspace status` أين وصلت، ويشغّل `workspace start` السيرفر التجريبي حتى تضغط <kbd>Ctrl</kbd>+<kbd>C</kbd>.

```mermaid
flowchart LR
    contract[العقد] --> server[servers.json]
    contract --> app[التطبيق]
    server -->|dev| app
    app --> test{نجحت<br>الاختبارات؟}
    test --> compare{السيرفر الحقيقي<br>مطابق؟}
    compare -->|نعم| switch([عنوان prod<br>في التطبيق])
```

## السيرفر التجريبي

يُختار نوع الدخول من العقد: العقد الذي فيه مسار تجديد يحصل على `jwt_refresh`، والذي ليس فيه يحصل على `jwt`. اختر نوعًا آخر بـ `--kind` ومنفذًا آخر بـ `--port`. يسجّل السيرفر الدخول بمسارات العقد وحقوله ما دام يفهمها، وإلا أخبرك بذلك واستخدم مساراته.

القائمة التي يمكن الإضافة إليها أو فتح عنصر منها تصبح [بيانات تتغير فعلًا](test-server-data.md).

## التطبيق

في التطبيق بيئتان ([Flavors](generated-project.md#flavors)): تستخدم `dev` السيرفر التجريبي، و`prod` السيرفر الحقيقي.

| الخيار | القيم | دونه |
|---|---|---|
| `--state` | `cubit`، `bloc`، `riverpod` | `cubit` |
| `--models` | `plain`، `json_serializable`، `freezed` | `plain` |
| `--platforms` | `android`، `ios`، `web`، `windows`، تفصلها فواصل | `android` |
| `--language` | `ar`، `en` | لغة الرسائل |
| `--offline` | | بلا عمل دون اتصال |

يأخذ `workspace use-app <folder>` تطبيقًا لديك. يجب أن تكون له [بنية المولّد](generated-project.md). يُعرض الناقص ولا يتغير شيء.

## عندما يتغير العقد

1. استبدل الملف، أو اختره من جديد بـ `workspace contract`. تذكر الحالة بعدها عدد الطلبات التي ليست في التطبيق.
2. يضيف `workspace server` المسارات الجديدة ويبقي مساراتك.
3. يعرض `workspace features` كل سطر سيضيفه إلى التطبيق، ويكتبه مع `--yes`.

الطلب الذي حُذف من العقد يبقى في التطبيق، فاحذفه بنفسك.

<a id="the-real-backend"></a>

## السيرفر الحقيقي

```powershell
$env:SHOP_TOKEN = "..."
workspace backend https://api.example.com --token-env SHOP_TOKEN
workspace switch
```

تُرسل طلبات `GET` فقط. أما الطلبات التي تغيّر البيانات ورفع الملفات والاتصالات المفتوحة فتُعرض على أنها لم تُجرَّب. مع `--contract <file or address>` يُقارن عقد السيرفر الحقيقي أيضًا، وهذا يغطيها كلها.

يرفض `switch` التبديل ما دامت هناك فروق قد تكسر التطبيق. يعرض التغيير أولًا، ويكتبه مع `--yes`، ويعيده `projectdoctor undo`. يبدّل `--anyway` رغم الفروق.

يُقرأ التوكن من متغير، ولا يُرسل إلا إلى العنوان الذي تكتبه، ولا يُحفظ.

## الملفات

```text
shop/
├── workspace.json     names of the files below, and the address of the real backend
├── shop-api.yaml      the contract
├── servers.json       the test server
└── my_shop/           the app, with test/backend_test.dart
```

ليس في `workspace.json` توكنات، ولا مجلدات جهازك إلا إذا كان التطبيق خارج مساحة العمل. احفظه في Git مع البقية. تبقى نتائج الخطوات على جهازك في مجلد إعدادات الأدوات.

رموز الخروج: `0` تم، و`1` فشل، و`2` استخدام خاطئ، و`3` توجد مشاكل تحتاج نظرة.

## صفحات ذات صلة

- [الانتقال إلى السيرفر الحقيقي](tutorials/move-to-the-real-backend.md) خطوة بخطوة
- [عقود الـ API](api-contracts.md)، للقراءة والتحويل والمقارنة دون مساحة عمل

</div>
