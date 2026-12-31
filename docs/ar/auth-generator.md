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

## طرق الدخول

| الطريقة | الإعدادات | مثال |
|---|---|---|
| JWT مع تحديث أو بدونه، والتوكن الدائم | `AuthType`: `bearer` | [`project.json`](../../examples/project.json) |
| OAuth2 بكلمة مرور | `SignInForm` و`RefreshForm` | [`oauth2.json`](../../examples/sign-in/oauth2.json) |
| متصفح: OAuth2 أو OpenID Connect مع PKCE | `AuthorizePath` و`ClientId` | [`pkce.json`](../../examples/sign-in/pkce.json) |
| رمز برسالة SMS أو بريد | `SendCodePath` و`SendCodeRequest` | [`otp.json`](../../examples/sign-in/otp.json) |
| Session Cookie | `AuthType`: `cookie` | [`session.json`](../../examples/sign-in/session.json) |
| API Key | `AuthType`: `api_key`، و`ApiKeyHeader` | [`api_key.json`](../../examples/sign-in/api_key.json) |
| Basic Auth | `AuthType`: `basic` | [`basic.json`](../../examples/sign-in/basic.json) |

جُرّبت كل طريقة كتطبيق حقيقي يدخل إلى [Auth Test Servers](auth-test-servers.md). لا تعمل الـ Cookies مع الويب، لأن المتصفح لا يعطيها للتطبيق. في النافذة الجديدة تجد الطريقة في صفحة التوكن.

**مع المتصفح** يكتب المستخدم كلمة المرور في صفحة السيرفر، ولا يراها التطبيق. يكون `SignInPath` عندها عنوان التوكن. سجّل عنوان العودة في السيرفر: يُصنع من اسم التطبيق، مثل `com.example.my-app://signin`، أو تكتبه في `RedirectUri`. يعمل مع Android وiOS فقط، ولم يُجرَّب iOS. لا يقرأ التطبيق الـ ID token، فاعرض بيانات المستخدم بطلب خاص بك، مثل `userinfo`. بعد الخروج قد يبقى المتصفح يعرف المستخدم.

## بنية التطبيق

البنية دائمًا Clean Architecture. يمكنك اختيار هذه الأجزاء، والميزات التي تضيفها لاحقًا تتبع الاختيار نفسه:

| المفتاح | القيم | |
|---|---|---|
| `State` | `cubit` أو `bloc` أو `riverpod` | كيف تحصل الصفحات على حالتها |
| `Models` | `plain` أو `json_serializable` أو `freezed` | مودلز الميزات. النوعان الأخيران يشغّلان `build_runner`. تبقى مودلز الدخول عادية |
| `Offline` | `true` أو `false` | انظر أدناه |
| `DevUrl` و`StagingUrl` | رابط | ينشئ الـ Flavors، ويصبح `BaseUrl` رابط `prod` |

يُحفظ الاختيار في الملف `flutter_dev_toolkit.json` داخل المشروع. احتفظ به في Git.

**العمل بلا اتصال.** تعرض الصفحات آخر الردود، وتنتظر التغييرات على الجهاز، ثم تُرسل بترتيبها عند عودة الاتصال. يظهر شريط يخبر المستخدم بذلك، ويعرض التغيير الذي يرفضه السيرفر. انتبه إلى ما يلي:

- لا تعرض القائمة العنصر الجديد قبل أن يصل إلى السيرفر.
- لكل تغيير `Idempotency-Key`. السيرفر الذي لا يعرف هذا الـ Header قد ينفذ التغيير مرتين إذا ضاع الرد.
- لا تُحفظ الملفات، فالرفع يحتاج اتصالًا.
- تُحذف الردود المحفوظة عند تسجيل الخروج. هي والتغييرات المنتظرة غير مشفّرة.

**الـ Flavors.** على Android ينشئ `flutter run --flavor dev` تطبيقًا يُثبَّت بجانب التطبيق الحقيقي. على الأنظمة الأخرى استخدم `flutter run --dart-define=FLAVOR=dev`. لا تُنشأ iOS schemes. بدون تحديد، تستخدم نسخة release بيئة `prod` ويستخدم غيرها البيئة الأولى.

**الإعدادات المحفوظة.** تحفظ النافذة الجديدة كل الصفحات باسم واحد للمشروع التالي. الملفات في مجلد إعداداتك وفيها أمثلتك، فاستخدم قيمًا وهمية.

**قوالبك الخاصة.** يكتب `authgen templates my-templates` القوالب في مجلد. عدّل بعضها واحذف الباقي، ثم أضف `--templates my-templates` إلى أي أمر، أو اختر المجلد في النافذة.

## إضافة ميزة أو API

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/add-feature-dark.png">
  <img src="../images/ar/add-feature-light.png" alt="إضافة ميزة">
</picture>

تعمل على المشاريع التي أنشأها المولّد. اختر ميزة جديدة أو موجودة، ثم اكتب نوع الطلب والمسار ومثال الرد.

- المسار `products/{id}` يعطي الطلب مدخلًا اسمه `id`.
- المسار `products?page=1` يعطيه مدخلًا اختياريًا اسمه `page` وقيمته الافتراضية `1`.
- المسار `products?cursor=` يحمّل المزيد بالـ cursor التالي من الرد، مثل `meta.next_cursor`. أما `starting_after` وما يشبهه فيستخدم معرّف آخر عنصر.
- يمكن إرسال الطلب بصيغة JSON أو form-urlencoded أو multipart.

تكتب الأداة كل الطبقات مع الصفحة والاختبار وتربطها، ثم تشغّل الفحوصات. زر **تراجع عن الإضافة** يعيد كل ملف كما كان، حتى بعد إغلاق الأداة. إذا عدّلت ملفًا منها بعد الإضافة يتوقف التراجع ويذكره.

يعرض زر **عرض التغييرات** كل ملف مع الأسطر الجديدة والمحذوفة قبل كتابة أي شيء.

القائمة التي لها مدخلات مثل `page` أو `limit` أو `q` أو `sort` تصبح صفحة تحمّل المزيد أثناء التمرير، مع حقل بحث ونافذة تصفية. والقائمة بدونها تبقى بسيطة.

يمكن أن يكون `GET` اتصالًا مفتوحًا أيضًا: Server-Sent Events أو WebSocket (المفتاح `Live` بقيمة `sse` أو `websocket`). تعرض الصفحة الرسائل الجديدة، ويعيد التطبيق الاتصال وحده بالجلسة نفسها. لا يعمل هذا في المتصفح.

## إضافة عدة طلبات من عقد

اختر **من عقد API** وافتح ملف OpenAPI أو Swagger أو Postman. اختر الطلبات، وراجع التغييرات، ثم أضفها معًا. لا تُعرض للاختيار الطلبات الموجودة في التطبيق ولا طلبات الدخول.

تُربط الطلبات التي تخص الشيء نفسه:

| في العقد | في التطبيق |
|---|---|
| `GET /products` و`GET /products/{id}` | القائمة تفتح العنصر |
| `POST /products` | زر لعنصر جديد، وتتحدث القائمة بعده |
| `PUT` أو `PATCH /products/{id}` | زر تعديل، ويبدأ النموذج بقيم العنصر |
| `DELETE /products/{id}` | زر حذف يسأل أولًا |
| طلب `multipart` فيه حقل `binary` | زر لاختيار ملف، مع نسبة تقدم الرفع |
| رد من نوع PDF أو صورة أو ملف آخر | صفحة تحفظ الملف، مع نسبة التقدم |
| رد من نوع `text/event-stream`، أو `x-websocket: true` | صفحة رسائل حيّة |

[`examples/shop_app`](../../examples/shop_app) تطبيق كامل أُنشئ بهذه الطريقة.

الشيء نفسه من الطرفية، مع [`examples/shop-api.yaml`](../../examples/shop-api.yaml):

```powershell
apicontract features examples/shop-api.yaml --app my_shop --out features.json
authgen feature-diff features.json
authgen feature features.json
authgen feature-undo my_shop
```

تعمل العقود في النافذة الجديدة وفي `apicontract`. كلاهما في [الحزمة الجديدة](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest)، وليس في المثبّتات. لا يعمل التنزيل في المتصفح.

## سطر الأوامر

البرنامج `authgen.exe` موجود في `%LOCALAPPDATA%\Programs\FlutterAuthGen`.

| الأمر | النتيجة |
|---|---|
| `authgen analyze config.json` | يعرض ما فهمته الأداة |
| `authgen preview config.json` | يعرض المشروع دون إنشائه |
| `authgen create config.json` | ينشئ المشروع |
| `authgen feature-plan config.json` | يعرض ما ستضيفه الميزة |
| `authgen feature-diff config.json` | يعرض كل سطر متغير بصيغة `git diff` |
| `authgen feature config.json` | يضيف الميزة، أو قائمة JSON من الميزات |
| `authgen feature-undo <project> [--force]` | يتراجع عن آخر إضافة. الخيار `--force` يحذف تعديلاتك في تلك الملفات أيضًا |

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
| `AuthType`, `ApiKeyHeader` | `bearer`, `X-API-Key` | كيف تبيّن الطلبات من يرسلها |
| `AuthorizePath`, `ClientId`, `Scope`, `RedirectUri` | | الدخول في المتصفح مع PKCE |
| `SendCodePath`, `SendCodeRequest` | | الطلب الذي يرسل رمزًا قبل الدخول |
| `RefreshForm` | `false` | إرسال التحديث بصيغة form-urlencoded |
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
| `Optional` | | حقول الطلب التي يمكن أن تبقى فارغة |
| `Choices` | | قيم التصفية، مثل `{ "sort": ["price", "-price"] }` |
| `Download` | `false` | الرد ملف |
| `Live` | | `sse` أو `websocket` |

في طلب `multipart` تعني القيمة `"@file"` ملفًا يختاره المستخدم.

## الحدود

- بنية واحدة: Clean Architecture.
- تُضاف الميزات إلى مشروع أُنشئ بطريقة أخرى فقط إذا كانت له البنية نفسها. يعرض `authgen check <project>` الموجود والناقص، ولا يُكتب شيء في غير ذلك.

</div>
