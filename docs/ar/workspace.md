<div dir="rtl">

# مساحة العمل

الطريق كله من عقد الـ API إلى تطبيق مُختبَر يعمل مع الـ Backend الحقيقي. يربط ملف واحد اسمه `workspace.json` كل الأجزاء، وتعمل كل أداة بدونه أيضًا. هي النافذة الرئيسية للأدوات، وبرنامج الطرفية `workspace`. اسم البرنامج على Linux وmacOS هو `flutter-workspace`. تجده على ويندوز في `%LOCALAPPDATA%\Programs\FlutterDevToolkit`.

```powershell
workspace new shop
cd shop
workspace contract ..\shop-api.yaml
workspace server
workspace app my_shop --state riverpod
workspace doctor
workspace test
workspace backend https://api.example.com --token-env SHOP_TOKEN
workspace switch
```

| الخطوة | ما يحدث |
|---|---|
| 1. مساحة العمل | تنشئ الملف في مجلد |
| 2. العقد | تقرأ OpenAPI أو Swagger أو Postman وتنسخه إلى مساحة العمل |
| 3. سيرفر تجريبي | تنشئ `servers.json` ببيانات العقد ومساراته واتصالاته. يسجّل الدخول كما يصف العقد إذا فهم الطلب |
| 4. التطبيق | تنشئ تطبيق Flutter فيه ميزة لكل جزء من العقد. تستخدم `dev` السيرفر التجريبي و`prod` الـ Backend الحقيقي |
| 5. Project Doctor | تقارن المشروع بأدوات هذا الجهاز |
| 6. الاختبار | تشغّل `flutter analyze` و`flutter test`، ثم السيرفر التجريبي، فيدخل التطبيق ويقرأ كل القوائم |
| 7. الـ Backend الحقيقي | ترسل طلبات `GET` فقط وتقارن الردود مع العقد. ثم يكتب `switch` العنوان في التطبيق |

يعرض `workspace status` أين وصلت، ويشغّل `workspace start` السيرفر التجريبي.

## عندما يتغير العقد

استبدل الملف، أو اختره من جديد بـ `workspace contract`. تذكر الحالة عندها الطلبات غير الموجودة في التطبيق. يضيف `workspace server` المسارات الجديدة ويُبقي مساراتك. يعرض `workspace features` كل سطر سيضيفه إلى التطبيق، ويكتبه مع `--yes`.

## التبديل إلى الـ Backend الحقيقي

يرفض `switch` التبديل ما دامت هناك فروق قد تكسر التطبيق. يعرض التغيير أولًا ويكتبه مع `--yes`، ويتراجع عنه `projectdoctor undo`. يبدّل `--anyway` رغم الفروق.

تُقارن ردود طلبات `GET` فقط. الطلبات التي تغيّر البيانات ورفع الملفات والاتصالات المفتوحة تظهر على أنها لم تُجرَّب. مع `--contract` يُقارن عقد الـ Backend الحقيقي أيضًا، وهذا يشملها كلها.

يُقرأ التوكن من متغير، ويُرسل إلى العنوان الذي تكتبه فقط، ولا يُحفظ.

## تطبيقك الخاص

يستخدم `workspace use-app <folder>` تطبيقًا موجودًا عندك. يجب أن تكون له بنية [المولّد](auth-generator.md). يُعرض الناقص ولا يتغير شيء.

## الملفات

ليس في `workspace.json` مجلدات من جهازك إلا إذا كان التطبيق خارج مساحة العمل، وليس فيه توكنات. يمكنك حفظه في Git مع العقد و`servers.json` والتطبيق. تبقى نتائج الخطوات على جهازك.

</div>
