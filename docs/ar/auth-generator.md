<div dir="rtl">

# Flutter Auth Generator

ينشئ مشروع Flutter بتسجيل دخول كامل من أمثلة الـ API الخاص بك، ويضيف إليه الميزات لاحقًا. تلصق طلبًا ورده، فيجد المولّد التوكنات وبيانات المستخدم وحقول النموذج، ويكتب مشروعًا يجتاز `flutter analyze` واختباراته.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/generator-sign-in-dark.webp">
  <img src="../images/ar/generator-sign-in-light.webp" alt="مثال لطلب تسجيل الدخول ورده في المولّد">
</picture>

له نافذة من ست صفحات، والأمر `authgen` بالمحرك نفسه.

## ما يقرؤه من أمثلتك

| في المثال | يصبح |
|---|---|
| كل حقل في طلب الدخول | حقلًا في الصفحة، بلوحة مفاتيح مناسبة وتحقق |
| `access_token` و`token` و`jwt` وما يشبهها، في أي عمق | توكن الدخول |
| `refresh_token` | تجديدًا تلقائيًا |
| `user` و`profile` و`account` وما يشبهها | ‏entity ومودل المستخدم |
| قيمة تبدأ بـ `=`، مثل `"device": "=mobile"` | قيمة ثابتة تُرسل ولا تظهر |

استخدم قيمًا وهمية، فالمهم هو الأسماء والأنواع. إذا كان الاسم غير مألوف فأخبر الأداة بمكان القيمة، مثل `data.my_token`: من صفحة **التوكن والجلسة** في النافذة، أو بالمفاتيح `AccessTokenPath` و`RefreshTokenPath` و`UserPath`.

<a id="kinds-of-sign-in"></a>

## أنواع تسجيل الدخول

| النوع | الإعدادات | مثال |
|---|---|---|
| ‏JWT مع تجديد أو دونه، والتوكن الدائم | `AuthType`: `bearer` | [`project.json`](../../examples/project.json) |
| ‏OAuth2 بكلمة مرور | `SignInForm` و`RefreshForm` | [`oauth2.json`](../../examples/sign-in/oauth2.json) |
| المتصفح: ‏OAuth2 أو OpenID Connect مع PKCE | `AuthorizePath` و`ClientId` | [`pkce.json`](../../examples/sign-in/pkce.json) |
| رمز عبر SMS أو البريد | `SendCodePath` و`SendCodeRequest` | [`otp.json`](../../examples/sign-in/otp.json) |
| ‏Session cookie | `AuthType`: `cookie` | [`session.json`](../../examples/sign-in/session.json) |
| ‏API key | `AuthType`: `api_key`، و`ApiKeyHeader` | [`api_key.json`](../../examples/sign-in/api_key.json) |
| ‏Basic Auth | `AuthType`: `basic` | [`basic.json`](../../examples/sign-in/basic.json) |

جُرّب كل نوع على ويندوز كتطبيق حقيقي يدخل إلى [Auth Test Servers](auth-test-servers.md). في النافذة تجد النوع في صفحة **التوكن والجلسة**.

بعض الأشياء لا تجتمع، وتخبرك الأداة بذلك قبل أن تكتب شيئًا:

- التجديد لتوكن Bearer فقط.
- لا تعمل الـ Session cookie على الويب، لأن المتصفح لا يعطيها للتطبيق.
- الدخول في المتصفح لـ Android وiOS، وليست فيه صفحة إنشاء حساب، فهي عند السيرفر.
- يحتاج Basic Auth حقلًا للمستخدم وحقلًا لكلمة المرور.

### الدخول في المتصفح

يكتب المستخدم كلمة المرور في صفحة السيرفر، ولا يراها التطبيق أبدًا. يصبح `SignInPath` عندها عنوان التوكنات، ولا حاجة إلى `SignInRequest`.

سجّل عنوان العودة في السيرفر. يُصنع من اسم التطبيق، مثل `com.example.my-app://signin`، أو يكون ما تكتبه في `RedirectUri`. يُرفض عنوان `https`، لأنه يحتاج ملفات على موقعك.

لا يقرأ التطبيق الـ ID token، فاعرض بيانات المستخدم بطلب من عندك مثل `userinfo`. بعد تسجيل الخروج قد يبقى المتصفح متذكرًا للمستخدم. لم يُجرَّب iOS.

## بنية التطبيق

المعمارية دائمًا Clean Architecture. هذه الأجزاء تختارها أنت، وتتبعها الميزات التي تضيفها لاحقًا:

| المفتاح | القيم | المعنى |
|---|---|---|
| `State` | `cubit`، `bloc`، `riverpod` | كيف تحصل الصفحات على حالتها |
| `Models` | `plain`، `json_serializable`، `freezed` | مودلز الميزات. النوعان الآخران يشغّلان `build_runner`. مودلز الدخول تبقى عادية |
| `Offline` | `true`، `false` | [العمل دون اتصال](generated-project.md#offline-use) |
| `DevUrl`، `StagingUrl` | عنوان | ‏[Flavors](generated-project.md#flavors). يصبح `BaseUrl` عنوان `prod` |

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../images/ar/generator-structure-dark.webp">
  <img src="../images/ar/generator-structure-light.webp" alt="اختيار Riverpod وFreezed والعمل دون اتصال وثلاث بيئات">
</picture>

## أنشئ مشروعًا

في النافذة مرّ على الصفحات ثم اضغط **إنشاء المشروع** في **المراجعة والإنشاء**. يكتب **معاينة الكود فقط** المجلدين `lib` و`test` دون Flutter، لتقرأ الكود أولًا.

في الطرفية:

```powershell
authgen analyze project.json     # what the tool understood
authgen preview project.json     # the code, without running Flutter
authgen create project.json      # the whole project, analyzed and tested
```

نتيجة `analyze` لـ [ملف المثال](../../examples/project.json):

```text
Token: access_token, not a JWT in the example
Refresh token: refresh_token
User details: user
Sign-in fields: email, password
Session: the token is refreshed automatically
```

يشغّل `create` الأمر `flutter create`، ويضيف أحدث الحزم المتوافقة، ويكتب الكود، ثم يشغّل `flutter analyze` و`flutter test`. رمز الخروج `0` فقط إذا نجح الاثنان. لا يكتب أبدًا في مجلد ليس فارغًا.

## الإعدادات المحفوظة وقوالبك الخاصة

**الإعدادات المحفوظة.** تحفظ النافذة كل الصفحات باسم تختاره للمشروع التالي. الملفات في مجلد إعداداتك وفيها أمثلتك، فاستخدم قيمًا وهمية.

**قوالبك الخاصة.** اكتب القوالب إلى مجلد، وعدّل بعضها، واحذف الباقي. ما حذفته يأتي من البرنامج:

```powershell
authgen templates my-templates
authgen create project.json --templates my-templates
```

ويمكن اختيار المجلد في النافذة أيضًا. إذا كان في قالب خطأ ذُكر اسمه.

## الحدود

- معمارية واحدة: ‏Clean Architecture مع `dio` و`get_it` و`go_router`.
- لا يكتب GetX ولا Provider.
- تُضاف الميزات إلى مشروع أُنشئ بطريقة أخرى فقط إذا كانت له [البنية نفسها](add-features.md#a-project-that-was-made-another-way).
- التطبيقات لـ Android وiOS والويب وويندوز. لا يمكن اختيار `macos` أو `linux`.

## صفحات ذات صلة

- [المشروع المولَّد](generated-project.md): المجلدات والتجديد والـ Flavors والعمل دون اتصال والاختبارات
- [إضافة ميزات إلى التطبيق](add-features.md)
- [كل الخيارات](generator-options.md)
- [إنشاء تطبيق بتسجيل دخول](tutorials/generate-an-app.md) خطوة بخطوة

</div>
