<div dir="rtl">

# المشروع المولَّد

ما يكتبه المولّد، ولماذا بُني هكذا. الكود كود Flutter عادي ليس فيه حزمة من هذه الأدوات. هو ملكك، وتستطيع تغييره كله.

<!-- demo: explorer -->

## المجلدات

```text
lib/
├── app/                  app, router, dependency injection
├── core/
│   ├── config/           flavors, if you chose them
│   ├── error/            failures, results, mapping of server errors
│   ├── network/          Dio client, auth interceptor, token refresher
│   ├── offline/          saved answers and waiting changes, if you chose them
│   ├── session/          who is signed in
│   ├── storage/          secure storage of the tokens
│   └── utils/            JSON readers, validators
└── features/
    ├── auth/
    │   ├── data/         data source, models, repository
    │   ├── domain/       entities, repository contract, use cases
    │   └── presentation/ state, pages, widgets
    └── home/
test/                     interceptor, response model, navigation
flutter_dev_toolkit.json  the choices, for features that are added later
```

في صفحة `home` سطر لكل صفحة لا تحتاج قيمة، وكل ميزة تضيفها تضع سطرها هناك.

احفظ `flutter_dev_toolkit.json` في Git. من دونه تُكتب الميزات اللاحقة لـ Cubit بمودلز عادية.

## الحزم

| دائمًا | من أجل | عند اختيارها فقط |
|---|---|---|
| `dio` | الطلبات | |
| `get_it` | حقن التبعيات | |
| `go_router` | الصفحات ومساراتها | |
| `flutter_secure_storage` | التوكنات | |
| `flutter_bloc` | الحالة | `flutter_riverpod` مكانها |
| | المودلز | `json_annotation`، `json_serializable`، `freezed`، `build_runner` |
| | العمل دون اتصال | `hive_ce`، `hive_ce_flutter` |
| | الدخول في المتصفح | `flutter_web_auth_2`، `crypto` |

تُضاف أحدث الإصدارات المتوافقة عند إنشاء المشروع.

<a id="a-request-through-the-layers"></a>

## الطلب عبر الطبقات

<!-- demo: layers -->

```mermaid
flowchart LR
    page([الصفحة]) --> state[Cubit, Bloc<br>أو Notifier]
    state --> use[حالة الاستخدام]
    use --> contract[عقد الـ<br>repository]
    contract --> repo[الـ repository]
    repo --> source[مصدر البيانات<br>والمودل]
    source --> dio[Dio مع<br>interceptor]
    dio --> api([API])
```

يعيد الطلب `Ok` أو `Err` فيه `Failure`، ولا يرمي استثناء. تُعرض نصوص السيرفر للأخطاء الأقل من 500. أما أخطاء 500 وما فوق فنصوصها تقنية، لذلك يرى المستخدم نصًا عامًا.

<a id="the-token-refresh"></a>

## تجديد التوكن

```mermaid
sequenceDiagram
    participant App
    participant Interceptor
    participant API
    App->>Interceptor: GET /products
    Interceptor->>API: GET /products with the old token
    API-->>Interceptor: 401
    Interceptor->>API: POST /auth/refresh
    API-->>Interceptor: 200 with a new token
    Interceptor->>API: GET /products again
    API-->>App: 200
```

- **تجديد واحد للجميع.** الطلبات التي تفشل معًا تنتظر التجديد نفسه، ثم يُعاد إرسال كل منها مرة واحدة.
- **قبل النهاية.** يُجدَّد توكن JWT قبل نهايته بعشر ثوانٍ، فلا ترى معظم الطلبات `401`.
- **الساعة الخاطئة لا تضر.** إذا بدا توكن جديد تمامًا منتهيًا، ينتظر التطبيق رد `401` من السيرفر.
- **يبقى المستخدم في حسابه** إذا فشلت الشبكة أثناء التجديد. تنتهي الجلسة فقط إذا رفض السيرفر التجديد بـ `400` أو `401` أو `403`.
- **التوكن لـ API الخاص بك فقط.** الطلب إلى عنوان كامل لسيرفر آخر يُرسل دونه.

### عدة طلبات معًا

```mermaid
sequenceDiagram
    participant A as Request A
    participant B as Request B
    participant R as Token refresher
    participant API
    A->>API: GET /products
    B->>API: GET /orders
    API-->>A: 401
    API-->>B: 401
    A->>R: refresh, please
    B->>R: refresh, please
    R->>API: POST /auth/refresh, only once
    API-->>R: 200 with a new token
    R-->>A: new token
    R-->>B: new token
    A->>API: GET /products again
    B->>API: GET /orders again
```

جرّبه بـ [السيناريو `parallel`](tutorials/expired-tokens.md) في السيرفر التجريبي، فهو يعدّ مرات التجديد.

<!-- demo: token -->

## Flavors

مع `DevUrl` أو `StagingUrl` تصبح للتطبيق البيئات `dev` و`staging` و`prod`:

```powershell
flutter run --flavor dev                       # Android
flutter run --dart-define=FLAVOR=dev           # other systems
```

على Android لكل من `dev` و`staging` معرّف واسم خاص، فيمكن تثبيتهما بجانب التطبيق الحقيقي. لا تُنشأ iOS schemes. دون تحديد بيئة تستخدم نسخة الـ release البيئة `prod`، ويستخدم غيرها أول بيئة. الاسم الخاطئ خطأ صريح، وليس سيرفرًا آخر.

ويمكن إعطاء أي عنوان لتشغيل واحد، حتى من دون Flavors:

```powershell
flutter run --dart-define=API_BASE_URL=http://192.168.1.5:8001/
```

<a id="offline-use"></a>

## العمل دون اتصال

دون اتصال تعرض الصفحات آخر الردود، وتنتظر التغييرات على الجهاز، ثم تُرسل بترتيبها عند عودة الاتصال. يخبر شريط المستخدم بذلك، ويعرض التغيير الذي يرفضه السيرفر. أمور يجب معرفتها:

- لا تعرض القائمة عنصرًا جديدًا قبل أن يصل إلى السيرفر.
- لكل تغيير `Idempotency-Key`. السيرفر الذي لا يعرف هذا الـ header قد ينفذ التغيير مرتين إذا ضاع الرد.
- الملفات لا تُحفظ، فالرفع يحتاج اتصالًا.
- تُحذف الردود المحفوظة عند تسجيل الخروج.

> [!WARNING]
> الردود المحفوظة والتغييرات المنتظرة غير مشفّرة. لا تختر العمل دون اتصال لبيانات يجب ألا تُقرأ من جهاز ضائع.

## أين التوكنات

التوكنات في `flutter_secure_storage`: ‏Keychain على iOS، وتشفير بـ Keystore على Android. إذا تعذّرت قراءة التخزين، مثلًا بعد استعادة جهاز، يسجّل المستخدم الدخول من جديد ولا ينهار التطبيق.

## الاختبارات

| الاختبار | ما يتحقق منه |
|---|---|
| `test/core/network/dio_interceptor_test.dart` | تجديد واحد للطلبات المتزامنة، ونهاية الجلسة، وخطأ الشبكة، وأن سيرفرًا آخر لا يحصل على التوكن |
| `test/features/auth/auth_response_model_test.dart` | قراءة مثال الرد، ورد بلا توكن |
| `test/app/sign_up_navigation_test.dart` | الطريق إلى إنشاء حساب، إذا اخترته |
| `test/core/config/environment_test.dart` | لكل بيئة سيرفرها |
| `test/core/offline/offline_test.dart` | الردود المحفوظة، وترتيب التغييرات، وأن مستخدمًا آخر لا يرى شيئًا منها |
| `test/features/auth/browser_sign_in_test.dart` | ‏PKCE، وصفحة أُغلقت |

شغّلها بـ `flutter test`. لا تحتاج سيرفرًا.

<a id="unencrypted-addresses"></a>

## العناوين غير المشفّرة

مع عنوان `http://` يسمح المولّد بالاتصال غير المشفّر في إعدادات Android وiOS ويخبرك بذلك. يحتاجه السيرفر التجريبي. استخدم `https` واحذف هذه الأسطر قبل نشر التطبيق: `usesCleartextTraffic` في `AndroidManifest.xml` و`NSAppTransportSecurity` في `Info.plist`.

## مثال للقراءة

[`examples/shop_app`](../../examples/shop_app) تطبيق كامل صُنع بهذه الطريقة، فيه العمل دون اتصال وبيئتان ورفع وتنزيل ورسائل حيّة وسيرفره التجريبي.

</div>
