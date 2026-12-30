<div dir="rtl">

# Flutter Auth Generator

ينشئ مشروع Flutter بتسجيل دخول كامل من أمثلة الـ API، ثم يضيف إليه الميزات لاحقًا.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/auth-generator-dark.png">
  <img src="../images/ar/auth-generator-light.png" alt="صفحة تسجيل الدخول في المولّد">
</picture>

## ما يقرأه من أمثلتك

| في المثال | يصبح |
|---|---|
| كل حقل في طلب تسجيل الدخول | حقلًا في الصفحة، بلوحة مفاتيح وتحقق مناسبين |
| `access_token` أو `token` أو `jwt` وما يشبهها، في أي مستوى | الـ access token |
| `refresh_token` | تجديدًا تلقائيًا |
| `user` أو `profile` أو `account` وما يشبهها | بيانات المستخدم |
| قيمة تبدأ بـ `=` مثل `"device": "=mobile"` | قيمة ثابتة تُرسل ولا تظهر في الصفحة |

استخدم قيمًا وهمية، فالمهم أسماء الحقول وأنواعها.

## ما يكتبه

```text
lib/
├── app/                  app, router, dependency injection
├── core/
│   ├── error/            failures, results, server errors
│   ├── network/          Dio client, interceptor, refresher
│   ├── session/          who is signed in
│   ├── storage/          secure storage of the tokens
│   └── utils/            JSON readers, validators
└── features/
    ├── auth/
    │   ├── data/         data source, models, repository
    │   ├── domain/       entities, contract, use cases
    │   └── presentation/ cubits, pages, widgets
    └── home/
test/                     interceptor, response, navigation
```

الحزم المستخدمة: `dio` و`flutter_bloc` و`get_it` و`go_router` و`flutter_secure_storage`. تُضاف أحدث الإصدارات المتوافقة عند إنشاء المشروع.

## كيف يعمل تجديد التوكن

```mermaid
sequenceDiagram
    participant App
    participant Interceptor
    participant API
    App->>Interceptor: GET /products
    Interceptor->>API: GET /products with the old token
    API-->>Interceptor: 401
    Interceptor->>API: POST /auth/refresh
    API-->>Interceptor: new tokens
    Interceptor->>API: GET /products with the new token
    API-->>App: 200
```

- الطلبات التي تفشل معًا تشترك في تجديد واحد.
- يُجدَّد توكن الـ JWT قبل انتهائه بـ 10 ثوانٍ، فلا ترى أغلب الطلبات رد `401`.
- يخرج المستخدم فقط إذا رفض السيرفر التجديد، لا عند انقطاع الشبكة.
- لا يُرسل التوكن إلى أي سيرفر آخر.

## إضافة ميزة أو API

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/add-feature-dark.png">
  <img src="../images/ar/add-feature-light.png" alt="إضافة ميزة">
</picture>

تعمل على المشاريع التي أنشأها المولّد. اختر ميزة جديدة أو موجودة، ثم اكتب نوع الطلب والمسار ومثال الرد.

- المسار `products/{id}` يعطي الطلب مدخلًا اسمه `id`.
- المسار `products?page=1` يعطيه مدخلًا اختياريًا اسمه `page` وقيمته الافتراضية `1`.
- يمكن إرسال الطلب بصيغة JSON أو form-urlencoded أو multipart.

تكتب الأداة كل الطبقات مع الصفحة والاختبار وتربطها، ثم تشغّل الفحوصات. زر **تراجع عن الإضافة** يعيد كل ملف كما كان.

## سطر الأوامر

البرنامج `authgen.exe` موجود في `%LOCALAPPDATA%\Programs\FlutterAuthGen`.

| الأمر | النتيجة |
|---|---|
| `authgen analyze config.json` | يعرض ما فهمته الأداة |
| `authgen preview config.json` | يعرض المشروع دون إنشائه |
| `authgen create config.json` | ينشئ المشروع |
| `authgen feature-plan config.json` | يعرض ما ستضيفه الميزة |
| `authgen feature config.json` | يضيف الميزة |

رمز الخروج `0` يعني النجاح.

### خيارات المشروع

انظر [`examples/project.json`](../../examples/project.json). أمثلة الطلبات والردود تُكتب نصوص JSON.

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `ProjectName`, `OutputDir` | | الاسم والمجلد |
| `Org` | `com.example` | اسم الجهة في معرّف التطبيق |
| `Platforms` | `android,ios` | من `android` و`ios` و`web` و`windows` |
| `Language` | `ar` | لغة التطبيق: `ar` أو `en` |
| `BaseUrl` | | عنوان الـ API |
| `SignInPath`, `SignInRequest`, `SignInResponse` | | تسجيل الدخول |
| `SignInForm`, `SignUpForm` | `false` | الإرسال بصيغة form-urlencoded |
| `SignUpEnabled` | `false` | يفعّل `SignUpPath` و`SignUpRequest` و`SignUpResponse` |
| `TokenMode` | `auto` | `auto` أو `refresh` أو `permanent` |
| `RefreshPath`, `RefreshRequest`, `RefreshResponse` | | تجديد التوكن |
| `LogoutPath` | | طلب الخروج، اختياري |
| `AccessTokenPath`, `RefreshTokenPath`, `UserPath` | تلقائي | مسار مثل `data.token` إذا أخطأ الاكتشاف |
| `FlutterPath` | تلقائي | مجلد Flutter |

### خيارات الميزة

انظر [`examples/feature.json`](../../examples/feature.json).

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `ProjectDir`, `Feature` | | مجلد المشروع واسم الميزة |
| `NewFeature` | `true` | القيمة `false` تضيف إلى ميزة موجودة |
| `Method`, `Path` | `GET` | الطلب |
| `Request`, `BodyType` | `json` | مثال الطلب، وصيغته `json` أو `multipart` أو `urlencoded` |
| `Response` | | مثال الرد |
| `Page`, `PageTitle` | `true` | إنشاء صفحة |
| `DataPath` | تلقائي | مكان البيانات، مثل `data.items` |
| `ActionName`, `ModelName` | مقترح | أسماء من اختيارك |

## الحدود

- أسلوب واحد فقط: Clean Architecture مع Cubit.
- لا تُضاف الميزات إلى مشاريع أُنشئت بطريقة أخرى.

</div>
