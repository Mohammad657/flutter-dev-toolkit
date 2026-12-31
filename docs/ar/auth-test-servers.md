<div dir="rtl">

# Auth Test Servers

سيرفرات محلية لتجربة تسجيل الدخول والتوكنات ومعالجة الأخطاء.

![توكن ينتهي ثم يتجدد](../images/ar/token-refresh.gif)

## أنواع الـ Auth

| النوع | المنفذ | ما يرسله التطبيق | التجديد |
|---|---|---|---|
| `jwt_refresh` | 8001 | `Authorization: Bearer` | نعم، ويتغيّر توكن التجديد كل مرة |
| `jwt` | 8002 | `Authorization: Bearer` | لا |
| `permanent` | 8003 | `Authorization: Bearer` | لا يحتاج، فالتوكن لا ينتهي |
| `oauth2` | 8004 | `Authorization: Bearer` بعد طلب form-urlencoded | نعم |
| `otp` | 8005 | `Authorization: Bearer` بعد رمز يصل إلى الهاتف | نعم |
| `session` | 8006 | Cookie للجلسة | لا |
| `api_key` | 8007 | `X-API-Key` | لا |
| `basic` | 8008 | `Authorization: Basic` | لا |

يمكنك قبل التشغيل تغيير المنفذ والمسارات واسم الـ header وشكل الطلب والرد.

**لتسجيل الدخول** استخدم القيم المكتوبة في مثال الطلب، وهي `user@example.com` و`secret123` ما لم تغيّرها. ويمكن للتطبيق إنشاء حسابات جديدة. في OTP لا تُرسل رسالة، بل يظهر الرمز في السجل.

## المسارات الجاهزة

| المسار | وظيفته |
|---|---|
| `POST /auth/login` | تسجيل الدخول |
| `POST /auth/register` | إنشاء حساب |
| `POST /auth/refresh` | توكنات جديدة |
| `POST /auth/logout` | إنهاء الجلسة |
| `GET /me` | بيانات المستخدم |
| أي مسار آخر | محمي، ويرجع `200` إذا كان الدخول صحيحًا |

مسارات `oauth2` و`otp` مختلفة. يعرض السجل المسارات عند تشغيل السيرفر.

## التحكم بالتوكن

- **قبل التشغيل:** حدّد مدة الـ access token بالثواني أو الدقائق أو الساعات.
- **أثناء التشغيل:** غيّرها من البطاقة واضغط **تطبيق**. تسري على التوكنات الجديدة، أما التوكن المرسل فيبقى على وقته.
- **إنهاء فوري:** زر **إنهاء صلاحية التوكنات** ينهي كل الـ access tokens. الطلب التالي يرجع `401`، ويبقى توكن التجديد صالحًا.
- **إنهاء الجلسات:** زر **إلغاء الجلسات** ينهي توكنات التجديد أيضًا، فيحتاج المستخدم إلى تسجيل الدخول من جديد.

> [!TIP]
> التطبيقات التي ينشئها Flutter Auth Generator تجدّد قبل الانتهاء بـ 10 ثوانٍ. استخدم 20 ثانية أو أكثر، وإلا سيجدّد التطبيق قبل كل طلب.

## أنشئ الـ APIs الخاصة بك

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/api-editor-dark.png">
  <img src="../images/ar/api-editor-light.png" alt="تعديل API">
</picture>

افتح **الـ APIs الخاصة بي**. القائمة مشتركة بين كل السيرفرات، وأي تغيير يسري فورًا.

| الإعداد | ملاحظات |
|---|---|
| النوع والمسار | `GET` أو `POST` أو `PUT` أو `PATCH` أو `DELETE`. للمتغيّر اكتب `products/{id}` |
| الطلب | مثال يُفحص الطلب على أساسه. الحقل الناقص أو النوع الخاطئ يرجع `422`. إذا تركته فارغًا يُقبل كل شيء |
| الحالة | لكل حالة ردها المحفوظ، فتنتقل بينها متى شئت |
| الرد | أي JSON: كائن أو قائمة أو لا شيء |
| محمي | يحتاج إلى تسجيل دخول صحيح |
| التأخير | حتى 60 ثانية، لتجربة شاشة التحميل |

**لإرجاع ما أرسله التطبيق** اكتب اسم القيمة بين قوسين مزدوجين. تُؤخذ من المسار أو الـ query أو الطلب:

```json
{ "message": "Created", "data": { "id": "{{id}}", "title": "{{title}}" } }
```

الحالة 400 وما فوقها تُرسل لكل طلب دون فحصه. والردود ثابتة، فطلب `POST` لا يغيّر ما يرجعه `GET`.

## صِل تطبيقك

| التطبيق يعمل على | العنوان |
|---|---|
| ويندوز أو الويب | `http://localhost:8001/` |
| محاكي Android | `http://10.0.2.2:8001/` |
| هاتف حقيقي | فعّل **السماح لأجهزة الشبكة بالاتصال**، ثم استخدم العنوان الظاهر في السجل |

في كل سيرفر أيضًا `/swagger` و`/scalar` و`/openapi.json`. تحمّل الصفحتان ملفاتهما من cdn.jsdelivr.net، وتبقى طلباتك على جهازك.

## سطر الأوامر

```powershell
authserver                            # list the kinds
authserver jwt_refresh server.json    # Ctrl+C stops it
```

### حفظ كل الطلبات

```powershell
authserver jwt_refresh server.json --requests requests.jsonl
```

كل سطر في الملف كائن JSON فيه الطلب والرد والـ Headers والحالة والمدة بالميلي ثانية. إذا كان الملف موجودًا تُضاف إليه أسطر جديدة. تُستبدل التوكنات وكلمات المرور والرموز والـ Cookies بـ `••••••` قبل الكتابة، ولا يُحفظ محتوى ليس JSON أو نموذجًا. تبقى البيانات الأخرى، مثل البريد، مقروءة.

انظر [`examples/server.json`](../../examples/server.json). أهم المفاتيح:

| المفتاح | المعنى |
|---|---|
| `Port`, `Lan` | المنفذ، والسماح للأجهزة الأخرى بالاتصال |
| `TokenSeconds` | مدة الـ access token |
| `Request`, `Response` | شكل تسجيل الدخول، بصيغة JSON |
| `LoginPath`, `RegisterPath`, `RefreshPath`, `LogoutPath`, `ProfilePath` | المسارات |
| `Apis` | الـ APIs الخاصة بك: `Method` و`Path` و`Protected` و`Request` و`Status` و`Responses` و`DelaySeconds` |

### الردود الشرطية

يمكن أن يكون للـ API قواعد في `Rules`. أول قاعدة مناسبة هي التي ترد، ولا يُقارن الطلب عندها بالمثال:

```json
{
  "Method": "GET", "Path": "products",
  "Responses": { "200": { "data": [] } },
  "Rules": [
    { "When": ["query.page > 1", "header.X-Role = admin"], "Status": 200, "Response": { "page": "{{page}}" } },
    { "When": "header.X-Role missing", "Status": 403 }
  ]
}
```

يجب أن تتحقق كل أسطر `When`. يبدأ كل سطر بـ `query.` أو `header.` أو `body.` أو `path.`، ثم الاسم (مثل `body.user.tags.0` للقيم المتداخلة)، ثم `=` أو `!=` أو `>` أو `<` أو `contains` أو `exists` أو `missing`. إذا لم تكتب `Response` يُرسل الرد المحفوظ لتلك الحالة. ويعمل `DelaySeconds` هنا أيضًا.

### السيناريوهات

```powershell
authserver jwt_refresh --scenario refresh_fails
```

| السيناريو | ما يحدث | ما يجب أن يفعله التطبيق |
|---|---|---|
| `token_expires` | يرجع الطلب التالي `401` | يجدّد التوكن ويعيد الطلب |
| `refresh_fails` | ينتهي التوكن ويُرفض التجديد | يعود إلى تسجيل الدخول |
| `parallel` | ترجع ثلاثة طلبات `401` معًا | يرسل تجديدًا واحدًا فقط، والسجل يعدّها |
| `timeout` | ينتظر الطلب دقيقة ولا يصله رد | يعرض خطأ ويبقى قابلًا للاستخدام |
| `disconnect` | يُغلق اتصالان دون رد | يعرض خطأ ويسمح بالمحاولة مجددًا |
| `flaky` | `503` مرتين ثم رد بطيء | يعود إلى العمل |
| `refresh_offline` | ينقطع الاتصال أثناء التجديد | يُبقي المستخدم داخل حسابه |

اكتب سيناريو خاصًا بك كقائمة في المفتاح `Scenario`. تنتظر الخطوة طلبًا يناسب `On`، وتأتي التالية بعد عدد `Times` من الطلبات:

```json
"Scenario": [
  { "On": "GET /products", "Do": "answer", "Status": 429, "Times": 2 },
  { "On": "api", "Do": "delay", "Seconds": 3 }
]
```

قيمة `On` هي `api` (كل المسارات عدا مسارات الدخول) أو `login` أو `refresh` أو `any` أو مسار. وقيمة `Do` هي `expire` أو `revoke` أو `together` أو `answer` أو `delay` أو `timeout` أو `disconnect`.

### ملف واحد لكل مشروع

```powershell
authserver --project servers.json
```

في الملف `Servers`، ولكل سيرفر `Kind` والمفاتيح السابقة، و`Apis` مشتركة بينها. انظر [`examples/servers-project.json`](../../examples/servers-project.json). يمكنك حفظه في Git مع التطبيق. فيه حساب التجربة، فاستخدم كلمات مرور وهمية فقط.

### بيانات تتغير فعلًا

```json
"DataFile": "shop.db",
"Collections": [
  { "Path": "products", "Request": { "title": "x", "price": 1.5 }, "Seed": [{ "id": 1, "title": "Pen", "price": 2.5 }] }
]
```

تعمل `GET` و`POST` و`PUT` و`PATCH` و`DELETE` على `/products` و`/products/{id}`: ما يضيفه `POST` يظهر في `GET` التالي. المفتاح `Request` مثال حقوله مطلوبة.

| في العنوان | المعنى |
|---|---|
| `?title=Pen` و`?id=1,5` | قيمة الحقل هي هذه، أو إحدى هذه |
| `?price_gte=5` و`_lte` و`_gt` و`_lt` و`_ne` و`_like` | مقارنة |
| `?q=blue pen` | العناصر التي فيها كل هذه الكلمات |
| `?sort=-price,title` | الترتيب، والعلامة `-` من الأعلى إلى الأدنى |
| `?page=2&limit=10` | صفحة واحدة. في الرد `total` و`pages` |

رد القائمة هو `{ "data": [...], "total": 3 }`. يحدد `Wrap` اسم القائمة و`WrapItem` اسم العنصر الواحد. إذا كان النص فارغًا يرجع المحتوى وحده، ويكون العدد في الـ Header المسمى `X-Total-Count`.

يعطي `"Cursor": "cursor", "Next": "meta.next_cursor"` الـ cursor بدل أرقام الصفحات. الـ cursor هو معرّف آخر عنصر، ويكون `null` بعد الجزء الأخير.

مع `DataFile` تبقى العناصر في ملف SQLite بعد إعادة التشغيل، ويحتاج هذا برنامج [الحزمة الجديدة](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest). يعيد `POST /_test/reset` أو `authserver --reset` العناصر الأولى. مساراتك الخاصة لها الأولوية على البيانات في المسار نفسه، فتستطيع تجربة الأخطاء.

ينشئ `apicontract mock shop.yaml --project servers.json --data` هذا كله من عقد.

### المستخدمون والأدوار

```json
"Roles": { "admin": ["*"], "editor": ["products:*"], "viewer": ["products:read"] },
"DefaultRoles": ["viewer"],
"Users": [{ "Login": "admin@example.com", "Password": "secret123", "Roles": ["admin"], "Values": { "name": "Adam" } }]
```

تحتاج البيانات إلى `products:read` أو `products:create` أو `products:update` أو `products:delete`. ويمكن لمسارك الخاص أن يطلب `Permission`. بدونها يكون الرد `403`. يأخذ حساب المثال والحسابات الجديدة `DefaultRoles`. تظهر الأدوار في `GET /me` وفي التوكن. إذا لم تكتب `Roles` فكل من سجّل الدخول يستطيع كل شيء.

### رسائل بدون طلب: WebSocket وServer-Sent Events

```json
"Live": [
  { "Path": "events", "Changes": "products", "Messages": [{ "After": 1, "Event": "hello", "Data": { "text": "Hi" } }] },
  { "Path": "chat", "Chat": true }
]
```

يعمل المسار نفسه بالطريقتين: `ws://localhost:8001/events` اتصال WebSocket، وطلب `GET` العادي هو Server-Sent Events. يوضع التوكن في `Authorization`، أو في `?access_token=` لأن المتصفح لا يستطيع إرسال Header هنا. يلغي `"Protected": false` الحماية.

| المفتاح | المعنى |
|---|---|
| `Messages` | ما يصل إلى كل متصل جديد. `After` هو الانتظار بالثواني. يعيدها `"Repeat": true` من البداية بعد آخر رسالة |
| `Changes` | قوائم من `Collections`. يُرسل كل تغيير باسم `products.created` أو `products.updated` أو `products.deleted` |
| `Chat` | ما يكتبه متصل WebSocket يصل إلى الجميع |

يرسل `POST /_test/push` مع `{ "path": "events", "event": "order", "data": { "id": 7 } }` رسالة إلى الجميع الآن. ويقطع `POST /_test/close` كل الاتصالات، لترى هل يتصل التطبيق من جديد. في Server-Sent Events يستلم من يعود مع `Last-Event-ID` الرسائل المرسلة التي فاتته. يستلم WebSocket الشكل `{ "event": ..., "data": ... }`، أو البيانات وحدها إذا لم يكن للحدث اسم. الرسائل نصية، وحجمها حتى 1 MB.

### Authorization Code مع PKCE، وOpenID Connect

في `oauth2` هذه المسارات بجانب الدخول بكلمة المرور. جُرّبت بمكتبتين من ‎.NET، ولم تُجرّب بعد مع حزمة Flutter:

| المسار | |
|---|---|
| `/.well-known/openid-configuration` | عناوين كل شيء. أعطِ التطبيق `http://localhost:8004` كـ issuer |
| `/authorize` | صفحة دخول في المتصفح. PKCE بطريقة `S256` مطلوب |
| `/oauth/token` | يبدّل الرمز بالتوكنات، مع `id_token` موقّع إذا كان في الـ scope كلمة `openid` |
| `/userinfo` و`/.well-known/jwks.json` | بيانات المستخدم، ومفتاح التوقيع |

يعمل الرمز مرة واحدة ولمدة 60 ثانية. يستطيع التطبيق أن يرجع إلى `localhost` أو `10.0.2.2` أو عنوان خاص به مثل `com.example.app:/callback`. يسمح `RedirectUris` بالعناوين المكتوبة فيه فقط، ويسمح `ClientId` بعميل واحد، ويلغي `"OpenId": false` كل هذا. الاتصال هنا `http`، فاسمح في التطبيق بالاتصال غير الآمن أثناء التجربة.

### Docker وCI

```powershell
docker build -t auth-test-servers .
docker run --rm -p 127.0.0.1:8001:8001 auth-test-servers jwt_refresh
```

يستمع السيرفر داخل الحاوية إلى كل العناوين، فاكتب `127.0.0.1:` في `-p` ليبقى على جهازك.

> [!WARNING]
> للتجربة فقط. تبقى الحسابات في الذاكرة حتى يتوقف السيرفر، وكلمات المرور غير مشفّرة. لا تضع هذه السيرفرات على الإنترنت.

</div>
