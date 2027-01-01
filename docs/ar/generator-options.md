<div dir="rtl">

# خيارات المولّد

مفاتيح الملفات التي يقرؤها `authgen`. تكتب النافذة القيم نفسها. المفتاح الذي تتركه يأخذ قيمته الافتراضية. أمثلة الطلبات والردود هي JSON داخل نص.

## خيارات المشروع

للأوامر `authgen analyze` و`preview` و`create`. راجع [`examples/project.json`](../../examples/project.json).

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `ProjectName` | | اسم المشروع: أحرف إنجليزية صغيرة وأرقام و`_` |
| `OutputDir` | | مجلد موجود، ويصبح المشروع مجلدًا جديدًا فيه |
| `Org` | `com.example` | المؤسسة في معرّف التطبيق |
| `FlutterPath` | يُكتشف | البرنامج `flutter`، أو `flutter.bat` على ويندوز |
| `Platforms` | `android,ios` | أي من `android` و`ios` و`web` و`windows` |
| `Language` | `ar` | لغة التطبيق: `ar` أو `en` |
| `BaseUrl` | | عنوان الـ API، ويبدأ بـ `http://` أو `https://` |
| `DevUrl` | | سيرفر البيئة `dev` |
| `StagingUrl` | | سيرفر البيئة `staging` |
| `State` | `cubit` | `cubit` أو `bloc` أو `riverpod` |
| `Models` | `plain` | `plain` أو `json_serializable` أو `freezed` |
| `Offline` | `false` | يعرض آخر الردود ويحفظ التغييرات دون اتصال |

### تسجيل الدخول

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `SignInPath` | | مسار الدخول. مع المتصفح هو مسار التوكنات |
| `SignInRequest` | | مثال الطلب |
| `SignInResponse` | | مثال الرد |
| `SignInForm` | `false` | يرسل form-urlencoded بدل JSON |
| `AuthType` | `bearer` | كيف تعرّف الطلبات عن صاحبها: `bearer` أو `api_key` أو `cookie` أو `basic` |
| `ApiKeyHeader` | `X-API-Key` | اسم الـ header للمفتاح، مع `api_key` |
| `LogoutPath` | | طلب تسجيل الخروج. فارغ: ينسى التطبيق الجلسة فقط |
| `AccessTokenPath` | يُكتشف | مكان التوكن في الرد، مثل `data.token` |
| `RefreshTokenPath` | يُكتشف | مكان توكن التجديد |
| `UserPath` | يُكتشف | مكان المستخدم |

### الحسابات الجديدة

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `SignUpEnabled` | `false` | يضيف صفحة إنشاء حساب |
| `SignUpPath` | | مسار الطلب |
| `SignUpRequest` | | مثال الطلب |
| `SignUpResponse` | | مثال الرد. إذا كان فيه توكن دخل المستخدم مباشرة |
| `SignUpForm` | `false` | يرسل form-urlencoded بدل JSON |

### التجديد

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `TokenMode` | `auto` | `auto` يجدّد إذا وُجد `RefreshPath`. ‏`refresh` يشترط وجوده، و`permanent` لا يجدّد أبدًا |
| `RefreshPath` | | مسار التجديد |
| `RefreshRequest` | | مثال الطلب. فارغ: توكن التجديد باسمه في رد الدخول. `{}`: يُرسل التوكن في `Authorization` |
| `RefreshResponse` | | مثال الرد. فارغ: مثل رد الدخول |
| `RefreshForm` | `false` | يرسل form-urlencoded بدل JSON |

### رمز قبل الدخول

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `SendCodePath` | | مسار الطلب الذي يرسل الرمز |
| `SendCodeRequest` | | مثال الطلب. يجب أن تكون حقوله في `SignInRequest` أيضًا |

### الدخول في المتصفح

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `AuthorizePath` | | مسار صفحة الدخول أو عنوانها |
| `ClientId` | | معرّف التطبيق عند السيرفر |
| `Scope` | `openid profile email offline_access` | ما يطلبه التطبيق |
| `RedirectUri` | من معرّف التطبيق | عنوان العودة، مثل `com.example.my-app://signin` |

<a id="feature-options"></a>

## خيارات الميزة

للأوامر `authgen feature-plan` و`feature-diff` و`feature`. في الملف كائن واحد، أو قائمة كائنات تُضاف معًا. راجع [`examples/feature.json`](../../examples/feature.json).

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `ProjectDir` | | مجلد المشروع |
| `FlutterPath` | يُكتشف | البرنامج `flutter` |
| `Feature` | | اسم الميزة، مثل `products` |
| `NewFeature` | `true` | `false` يضيف إلى ميزة موجودة |
| `Method` | `GET` | `GET` أو `POST` أو `PUT` أو `PATCH` أو `DELETE` |
| `Path` | | مثل `products/{id}` أو `products?page=1` |
| `Request` | | مثال المحتوى |
| `BodyType` | `json` | `json` أو `multipart` أو `urlencoded` |
| `Response` | | مثال الرد |
| `Page` | `true` | ينشئ صفحة |
| `PageTitle` | يُقترح | عنوان الصفحة |
| `ActionName` | يُقترح | اسم الدالة، مثل `getProducts` |
| `ModelName` | يُقترح | اسم المودل، مثل `Product` |
| `DataPath` | يُكتشف | مكان البيانات، مثل `data.items`. القيمة `.` هي الرد كله |
| `Optional` | | قائمة حقول الطلب التي يمكن تركها فارغة |
| `Choices` | | قيم التصفية، مثل `{ "sort": ["price", "-price"] }` |
| `Download` | `false` | رد الـ `GET` ملف |
| `Live` | | `sse` أو `websocket` لاتصال يبقى مفتوحًا. يكون `Response` عندها رسالة واحدة |

## صفحات ذات صلة

- [أوامر `authgen`](cli.md#authgen)
- [Flutter Auth Generator](auth-generator.md)

</div>
