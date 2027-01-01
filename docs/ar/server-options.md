<div dir="rtl">

# خيارات السيرفرات

مفاتيح الملفات التي يقرؤها `authserver`. يمكن كتابة الطلبات والردود كـ JSON، أو كـ JSON داخل نص. المفتاح الذي تتركه يأخذ قيمته الافتراضية، والمفتاح غير المعروف خطأ.

## سيرفر واحد

للأمر `authserver <kind> server.json`، ولكل عنصر في `Servers` داخل ملف المشروع، وفيه `Kind` أيضًا. راجع [`examples/server.json`](../../examples/server.json).

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `Kind` | | واحد من [الأنواع الثمانية](auth-test-servers.md#kinds-of-sign-in). في ملف المشروع فقط |
| `Port` | من 8001 إلى 8008 | لكل نوع منفذه |
| `Lan` | `false` | تستطيع الأجهزة الأخرى الاتصال |
| `TokenSeconds` | `300` | عمر توكن الدخول. في `jwt` هو 3600 |
| `Request` | بريد وكلمة مرور | مثال طلب الدخول، وقيمه هي حساب التجربة |
| `Response` | توكنات ومستخدم | شكل الرد. يضع السيرفر فيه التوكنات والمستخدم |
| `LoginPath` | `auth/login` | الدخول. ‏`oauth/token` في `oauth2`، و`auth/verify-code` في `otp` |
| `RegisterPath` | `auth/register` | الحسابات الجديدة. فارغ يوقفها |
| `RegisterResponse` | مثل `Response` | إذا لم يكن فيه توكن سجّل المستخدم الدخول بعدها |
| `RefreshPath` | `auth/refresh` | التجديد. ‏`oauth/token` في `oauth2` |
| `RefreshResponse` | مثل `Response` | إذا لم يكن فيه توكن تجديد بقي القديم صالحًا |
| `LogoutPath` | `auth/logout` | تسجيل الخروج |
| `ProfilePath` | `me` | المستخدم الحالي |
| `SendCodePath` | `auth/send-code` | يرسل الرمز، في `otp` |
| `ApiKeyHeader` | `X-API-Key` | اسم الـ header للمفتاح، في `api_key` |
| `Apis` | | [طلباتك](#an-endpoint) |
| `Scenario` | | اسم سيناريو جاهز، أو [خطوات](#a-step-of-a-scenario) |
| `Collections` | | [بيانات تتغير](#data) |
| `DataFile` | | ملف SQLite للبيانات. فارغ: في الذاكرة |
| `Live` | | ‏[WebSocket وServer-Sent Events](#a-live-connection) |
| `Users` | | حسابات أخرى: `Login` و`Password` و`Roles` و`Values` |
| `Roles` | | اسم الدور وصلاحياته |
| `DefaultRoles` | | أدوار حساب التجربة والحسابات الجديدة |
| `OpenId` | `true` | الدخول في المتصفح على `oauth2` |
| `ClientId` | | العميل الوحيد الذي يقبله `oauth2`. فارغ: الجميع |
| `RedirectUris` | | عناوين العودة الوحيدة. فارغ: هذا الجهاز والمحاكي وschemes التطبيقات |

<a id="a-project-file"></a>

## ملف مشروع

للأمر `authserver --project servers.json`. كل ما بجانب `Servers` يخص كل السيرفرات في الملف. راجع [`examples/servers-project.json`](../../examples/servers-project.json).

| المفتاح | المعنى |
|---|---|
| `Version` | `1` |
| `Servers` | قائمة السيرفرات، واحد من كل نوع على الأكثر |
| `Apis`، `Collections`، `Live`، `Users`، `Roles`، `DefaultRoles` | كما سبق، لكل السيرفرات |
| `DataFile` | من مجلد هذا الملف إذا لم يكن مسارًا كاملًا |

<a id="an-endpoint"></a>

## طلب خاص

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `Method` | `GET` | `GET` أو `POST` أو `PUT` أو `PATCH` أو `DELETE` |
| `Path` | | مثل `products/{id}` |
| `Protected` | `true` | يحتاج دخولًا صحيحًا |
| `Permission` | | ما يحتاجه الدور، مثل `reports:read` |
| `Request` | | مثال المحتوى للمقارنة. فارغ: يقبل كل شيء |
| `Status` | `200` | حالة الرد، من 200 إلى 599 |
| `Responses` | | محتوى لكل حالة |
| `DelaySeconds` | `0` | الانتظار قبل الرد، حتى 60 |
| `Rules` | | ردود شرطية: `When` و`Status` و`Response` و`DelaySeconds` |

<a id="data"></a>

## البيانات

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `Path` | | مثل `products` أو `shops/items` |
| `IdField` | `id` | الحقل الذي فيه المعرّف |
| `Protected` | `true` | يحتاج دخولًا صحيحًا |
| `Wrap` | `data` | اسم القائمة في الرد. فارغ: القائمة وحدها |
| `WrapItem` | `data` | الاسم حول العنصر الواحد |
| `Cursor` | | اسم المؤشر في العنوان، مثل `cursor` |
| `Next` | | مكان المؤشر التالي في الرد |
| `Seed` | | العناصر الأولى |
| `Request` | | مثال لعنصر جديد، وحقوله مطلوبة |

<a id="a-live-connection"></a>

## اتصال مفتوح

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `Path` | | مثل `events` |
| `Protected` | `true` | يحتاج دخولًا صحيحًا |
| `Messages` | | قائمة فيها `After` و`Event` و`Data` |
| `Repeat` | `false` | يعيد الرسائل من البداية |
| `Chat` | `false` | رسائل عميل واحد تصل إلى الجميع |
| `Changes` | | أسماء بيانات تفصلها فواصل، أو `*` |

<a id="a-step-of-a-scenario"></a>

## خطوة في سيناريو

| المفتاح | الافتراضي | المعنى |
|---|---|---|
| `On` | `api` | `api` أو `login` أو `refresh` أو `any` أو مسار |
| `Do` | `answer` | `expire`، `revoke`، `together`، `answer`، `delay`، `timeout`، `disconnect` |
| `Times` | `1` | لكم طلب، حتى 1000 |
| `Status` | `503` | مع `answer` |
| `Response` | | مع `answer` |
| `Seconds` | `2` | مع `delay` و`timeout`، حتى 300 |

## صفحات ذات صلة

- [أوامر `authserver`](cli.md#authserver)
- [طلباتك الخاصة](test-server-endpoints.md) و[البيانات](test-server-data.md) مع أمثلة

</div>
