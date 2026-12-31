<div dir="rtl">

# Flutter Environment Manager

إصدارات Flutter، والهواتف والمحاكيات، ومساحة القرص، والانتقال إلى جهاز آخر. هو نسخة أولية: برنامج الطرفية `flutterenv`، وأربع صفحات في النافذة الجديدة لـ [Android SDK Manager](android-sdk-manager.md). كلاهما في [الحزمة الجديدة](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest)، وليس في المثبّتات.

## إصدارات Flutter

```powershell
flutterenv versions --available
flutterenv install 3.35.0
flutterenv use 3.35.0 --project my_shop
```

الإصدارات في مجلد [FVM](https://fvm.app)، فيمكن استخدام البرنامجين معًا، ولا تحتاج FVM نفسه. يعرض `use` التغيير في `.fvmrc` ويكتبه مع `--yes`، ويتراجع عنه `projectdoctor undo`. يبقى Flutter الأساسي وإعداداته كما هي.

يستطيع Profile في [Project Doctor](project-doctor.md) أن يعطي المشروع إصداره دون تغيير أي ملف.

## الهواتف والمحاكيات

```powershell
flutterenv devices
flutterenv logs --app com.example.my_shop --level W
flutterenv emulators
flutterenv start My_Phone
```

لوصل هاتف بلا سلك افتح فيه **Developer options** ثم **Wireless debugging** ثم **Pair device with pairing code** (من Android 11):

```powershell
flutterenv pair 192.168.1.20:40001
flutterenv connect 192.168.1.20:37123
```

للعنوانين منفذان مختلفان. يُطلب الرمز بعد تشغيل الأمر، فلا يبقى في سجل الطرفية. يجعل `flutterenv unplug <device>` الهاتف الموصول بسلك يعمل بدونه.

يشغّل `start --test` المحاكي بلا نافذة ولا يحفظ ما يحدث فيه، وهذا يناسب الاختبارات التلقائية.

## مساحة القرص

```powershell
flutterenv space --project my_shop
flutterenv clean gradle-cache:9.5.0
```

يعرض `space` ما يحفظه Gradle وPub وAndroid وFlutter، والأكبر أولًا، ولا يحذف شيئًا. يعرض `clean` كل مجلد مع حجمه وما فيه، ولا يحذفه إلا مع `--yes`. لا يمكن التراجع عن الحذف.

ما يحتاجه مشروع معروف أو محاكٍ أو Flutter المثبت يظهر في القائمة ولا يمكن حذفه. يصبح المشروع معروفًا إذا أضفته بـ `--project` أو كان له Profile. يُفحص كل شيء مرة أخرى قبل الحذف.

## ما يحتاجه البناء

يبحث `flutterenv check` عن Xcode والمحاكيات وCocoaPods على macOS، وعن Clang وCMake وNinja وGTK على Linux، وعن Visual Studio وWindows SDK وDeveloper Mode على Windows. يذكر كيف تحصل على الناقص ولا يثبّت شيئًا.

## جهاز آخر

```powershell
flutterenv export flutter-environment.json
flutterenv import flutter-environment.json
```

في الملف أرقام الإصدارات وأسماء الحزم والمحاكيات. ليس فيه مجلدات ولا أسماء مشاريع ولا موافقات على التراخيص. يعرض `import` الناقص مع أوامره. في النافذة زر يثبّت حزم Android الناقصة ويسأل عن كل ترخيص.

## ما جُرّب

جُرّب على ويندوز مع تنزيل حقيقي لـ Flutter ومحاكٍ حقيقي. أجزاء macOS وLinux اختُبرت بإجابات مسجلة لبرامجها فقط، ووصل الهاتف بلا سلك لم يُجرَّب مع هاتف حقيقي.

</div>
