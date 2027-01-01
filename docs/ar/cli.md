<div dir="rtl">

# سطر الأوامر

سبعة برامج، واحد لكل جزء. تستخدم محركات النوافذ نفسها، فالنتيجة واحدة في الاثنين.

| البرنامج | من أجل |
|---|---|
| [`workspace`](#workspace) | من العقد إلى تطبيق مجرَّب |
| [`authgen`](#authgen) | تطبيقات بتسجيل دخول، وميزات |
| [`authserver`](#authserver) | السيرفرات التجريبية |
| [`apicontract`](#apicontract) | قراءة العقود وتحويلها ومقارنتها |
| [`projectdoctor`](#projectdoctor) | فحص مشروع وإصلاحه |
| [`flutterenv`](#flutterenv) | إصدارات Flutter والأجهزة ومساحة القرص |
| [`androidsdk`](#androidsdk) | حزم Android وإصدارات JDK |

على ويندوز البرامج في `%LOCALAPPDATA%\Programs\FlutterDevToolkit`، وهو [ليس في `PATH`](installation.md#windows). على Linux وmacOS هي في `PATH`، واسم `workspace` هو `flutter-workspace`.

<!-- demo: builder -->

<a id="rules-for-all-of-them"></a>

## قواعد مشتركة

**لا يُكتب شيء ولا يُحذف فجأة.** الأوامر التي تغيّر مشروعًا أو تحذف أو تبدّل عنوانًا تعرض ذلك أولًا وتحتاج `--yes`. الاستثناءات تفعل ما يقوله اسمها: `create` و`feature` و`mock` و`install`.

**رموز الخروج:**

| الرمز | المعنى |
|---|---|
| 0 | تم |
| 1 | تعذّر التنفيذ. السبب في مخرجات الأخطاء |
| 2 | استخدام خاطئ |
| 3 | تم، ويوجد ما يحتاج نظرة: أداة ناقصة أو فرق أو ترخيص |

يستخدم `authgen` و`authserver` الرموز `0` و`1` و`2` فقط. ويعيد `projectdoctor run` رمز خروج البرنامج الذي شغّله.

**اللغة:** تتبع الرسائل الاختيار في النوافذ أو لغة النظام. يحددها `FDT_LANG=en` أو `FDT_LANG=ar` لأمر واحد. يحسن بالسكربتات أن تضبطها، وأن تقرأ رموز الخروج أو JSON لا النص.

**الأسرار:** تُقرأ التوكنات من متغيرات، مثل `--token-env SHOP_TOKEN`، فلا تبقى في سجل الطرفية، ولا تُعرض أبدًا.

## `workspace`

شغّله في مجلد مساحة العمل، أو اذكر المجلد بـ `--in`. راجع [الدليل](workspace.md).

| الأمر | النتيجة |
|---|---|
| `workspace new <folder> [--name <name>]` | ينشئ `workspace.json` في المجلد |
| `workspace contract <file>` | ينسخ عقدًا إلى مساحة العمل |
| `workspace server [--kind <kind>] [--port <port>]` | ينشئ السيرفر التجريبي، أو يضيف الجديد في العقد |
| `workspace app <name>` | ينشئ التطبيق بكل ميزات العقد. الخيارات: `--state` و`--models` و`--offline` و`--platforms` و`--language` |
| `workspace use-app <folder>` | يأخذ تطبيقًا لديك |
| `workspace features [--yes]` | يضيف الجديد في العقد إلى التطبيق |
| `workspace doctor [--offline]` | يقارن التطبيق بهذا الجهاز |
| `workspace test` | يحلل ويختبر ويشغّل التطبيق مع سيرفره التجريبي |
| `workspace backend <address>` | يقارن السيرفر الحقيقي بالعقد. الخيارات: `--token-env` و`--contract` |
| `workspace switch [--yes] [--anyway]` | يضع عنوان السيرفر الحقيقي في التطبيق |
| `workspace status` | أين وصلت |
| `workspace start` | يشغّل السيرفر التجريبي |

يختار `--flutter <path>` نسخة Flutter المستخدمة.

<details>
<summary>نص المساعدة كاملًا</summary>

<!-- help: workspace -->
```text
workspace - from an API contract to a tested Flutter app

  workspace new <folder> [--name <name>]     1. makes workspace.json
  workspace contract <file>                  2. OpenAPI, Swagger or Postman
  workspace server [--kind <kind>] [--port <port>]
                                             3. a test server with data from the contract
  workspace app <name> [--state <cubit|bloc|riverpod>] [--models <plain|json_serializable|freezed>]
                [--offline] [--platforms <android,ios>] [--language <ar|en>]
                                             4. a Flutter app with every feature of the contract
  workspace use-app <folder>                 4. or an app that you have, when its structure fits
  workspace features [--yes]                    adds what is new in the contract. Without --yes only shows it
  workspace doctor [--offline]               5. does the project fit this computer?
  workspace test                             6. analyze, tests, and the app against its test server
  workspace backend <address> [--token-env <name>] [--contract <file or address>]
                                             7. compares the real backend with the contract. Sends only GET
  workspace switch [--yes] [--anyway]        7. puts its address into the app. Without --yes only shows the change

  workspace status                           where things stand
  workspace start                            runs the test server until you press Ctrl+C

Options: --in <folder>   the workspace, when it is not this folder     --flutter <path>
FDT_LANG=ar or en chooses the language of the messages. Exit codes: 0 done, 1 failed, 2 wrong usage, 3 there are problems to look at.
```
<!-- /help -->

</details>

## `authgen`

راجع [الدليل](auth-generator.md) و[مفاتيح الملفات](generator-options.md).

| الأمر | النتيجة |
|---|---|
| `authgen analyze project.json` | يعرض ما فهمته الأداة |
| `authgen preview project.json` | يكتب `lib` و`test` فقط، دون Flutter |
| `authgen create project.json` | ينشئ المشروع ويحلله ويختبره |
| `authgen feature-plan feature.json` | يعرض ما ستضيفه الميزة |
| `authgen feature-diff feature.json` | يعرض كل سطر يتغير، بشكل `git diff` |
| `authgen feature feature.json` | يضيف الميزة أو قائمة منها ويفحصها |
| `authgen feature-undo <project> [--force]` | يتراجع عن آخر إضافة. يتخلص `--force` من تعديلاتك في هذه الملفات أيضًا |
| `authgen check <project>` | هل يمكن إضافة ميزات إلى مشروع أُنشئ بطريقة أخرى |
| `authgen templates <folder>` | يكتب القوالب إلى مجلد جديد |

يستخدم `--templates <folder>` قوالبك مع أي أمر يكتب كودًا.

<details>
<summary>نص المساعدة كاملًا</summary>

<!-- help: authgen -->
```text
Usage: authgen <analyze|preview|create|feature-plan|feature-diff|feature> config.json
       authgen feature-undo <project folder> [--force]
       authgen check <project folder>      what an app of another kind needs, so that features can be added
       authgen templates <new folder>      writes the templates, to change them and use them with --templates <folder>
The config of the feature commands is one request, or a list of requests that are added together.
```
<!-- /help -->

</details>

## `authserver`

راجع [الدليل](auth-test-servers.md) و[مفاتيح الملفات](server-options.md). يعمل السيرفر حتى تضغط <kbd>Ctrl</kbd>+<kbd>C</kbd>.

| الأمر | النتيجة |
|---|---|
| `authserver` | يعرض الأنواع والخيارات. رمز الخروج `2` لأن شيئًا لم يعمل |
| `authserver <kind>` | يشغّل سيرفرًا بالإعدادات المعتادة |
| `authserver <kind> server.json` | يشغّل سيرفرًا بإعداداتك |
| `authserver --project servers.json` | يشغّل كل سيرفرات ملف المشروع |

| الخيار | المعنى |
|---|---|
| `--requests <file>` | يضيف كل طلب ورده إلى الملف، كائن JSON في كل سطر |
| `--scenario <name>` | يلعب [سيناريو جاهزًا](auth-test-servers.md#play-a-scenario) |
| `--reset` | يبدأ بالعناصر الأولى من جديد، حتى إذا كانت محفوظة في ملف |
| `--lan` | تستطيع الأجهزة الأخرى الاتصال |

<details>
<summary>نص المساعدة كاملًا</summary>

<!-- help: authserver -->
```text
Usage: authserver <kind> [config.json] [options]   (Ctrl+C stops it)
       authserver --project servers.json [options]   starts every server of a project file

Options:
  --requests <file>    adds every request and its answer to the file, one JSON object in each line, with tokens and passwords hidden
  --scenario <name>    token_expires, refresh_fails, parallel, timeout, disconnect, flaky, refresh_offline
  --reset              starts with the first items again, also when they are kept in a file
  --lan                other devices can connect too. Only for your own network, or inside a container

Kinds:
  jwt_refresh  port 8001  JWT + Refresh Token
  jwt          port 8002  JWT without refresh
  permanent    port 8003  Permanent token
  oauth2       port 8004  OAuth2 Password
  otp          port 8005  Phone code (OTP)
  session      port 8006  Session Cookie
  api_key      port 8007  API Key
  basic        port 8008  Basic Auth
```
<!-- /help -->

</details>

## `apicontract`

راجع [الدليل](api-contracts.md).

| الأمر | النتيجة |
|---|---|
| `apicontract show <contract>` | يعرض الطلبات وما لم يُفهم |
| `apicontract convert <contract> --to <format> --out <file>` | يكتبه بصيغة `openapi` أو `swagger` أو `postman` |
| `apicontract mock <contract> --project <servers.json>` | يصنع طلبات للسيرفرات التجريبية. الخيارات: `--kind` و`--data` و`--replace` |
| `apicontract features <contract> --app <project> --out <file>` | يصنع القائمة لـ `authgen feature`. الخيار: `--only` |
| `apicontract compare <contract> <real contract>` | ما سيفتقده تطبيق العقد الأول في الثاني |
| `apicontract check <contract> --url <address>` | يقارن ردود سيرفر يعمل. الخيارات: `--token-env` و`--api-key-env` و`--changes` |

<details>
<summary>نص المساعدة كاملًا</summary>

<!-- help: apicontract -->
```text
apicontract - reads the description of an API and compares it with the real one

  apicontract show <contract>                              the requests in it, and what was not understood
  apicontract convert <contract> --to <format> --out <file>
                                                           format: openapi, swagger or postman
  apicontract mock <contract> --project <servers.json> [--kind <kind>] [--data] [--replace]
                                                           makes the routes for "authserver --project". Routes that exist stay, unless --replace is given.
                                                           --data: lists that POST, PUT, PATCH and DELETE really change
  apicontract features <contract> --app <flutter project> --out <file> [--only <feature,...>]
                                                           makes the list for "authgen feature": models, requests and pages for an app of the generator
  apicontract compare <contract> <real contract>           what an app made for the first one would miss in the second one
  apicontract check <contract> --url <address> [--token-env <name>] [--api-key-env <header>=<name>] [--changes]
                                                           sends requests to a backend and compares the answers. Only GET, unless --changes is given

A contract is OpenAPI 3, Swagger 2 (JSON or YAML), a Postman 2 collection, or a project file of authserver. compare also takes an https address.
Tokens are read from variables, so that they are not in the history of the terminal. They are never shown.
Exit codes: 0 done and equal, 1 failed, 2 wrong usage, 3 differences that can break an app.
```
<!-- /help -->

</details>

## `projectdoctor`

راجع [الدليل](project-doctor.md). مساعدته هي `projectdoctor --help`، لأن الكلمة دون شرطات تعني مجلدًا.

| الأمر | النتيجة |
|---|---|
| `projectdoctor <project>` | يقارنه بهذا الجهاز. الخيارات: `--problems` و`--json` و`--flutter` و`--offline` |
| `projectdoctor fix <project> [--yes]` | إصدارات جديدة في ملفات المشروع |
| `projectdoctor fix <project> --environment [--yes]` | أدوات أخرى لهذا المشروع وحده |
| `projectdoctor undo <project> [--force]` | يعيد الملفات كما كانت |
| `projectdoctor profile <project>` | يعرض أدوات المشروع أو يحددها. الخيارات: `--flutter` و`--jdk` و`--sdk` و`--clear` |
| `projectdoctor run <project> -- <program>` | يشغّل برنامجًا بأدوات المشروع |

<details>
<summary>نص المساعدة كاملًا</summary>

<!-- help: projectdoctor -->
```text
Usage: projectdoctor <project folder> [options]

Compares the versions that a Flutter project needs with this computer. It reads files only and changes nothing.
A folder that is called like a command below needs "./" in front.

  --json       the result for scripts and AI tools
  --problems   shows only what needs attention
  --offline    does not load the list of Flutter releases
  --flutter    also runs "flutter doctor -v" and "flutter analyze --suggestions", the second one on a
               temporary copy of the Gradle files. This takes some seconds

Other commands:
  projectdoctor fix <project folder>       shows new versions for the project files, asks, and saves a copy
                                           before it writes. --yes: no question.
                                           --environment: other tools for this project, and its files stay
  projectdoctor undo <project folder>      puts the files back. --force: also over your later edits
  projectdoctor profile <project folder>   shows the tools of this project. --flutter, --jdk and --sdk <folder>
                                           choose others for this project only, --clear removes the choice
  projectdoctor run <project folder> -- <program> [arguments]
                                           starts a program with the tools of this project

FDT_LANG=ar or en chooses the language of the messages.
Exit codes: 0 nothing incompatible or missing, 1 the check failed, 2 wrong usage, 3 something is incompatible or missing.
```
<!-- /help -->

</details>

## `flutterenv`

راجع [الدليل](environment-manager.md).

| الأمر | النتيجة |
|---|---|
| `flutterenv versions [--available]` | إصدارات Flutter هنا، أو الرسمية |
| `flutterenv install <version>` | ينزّل إصدارًا بجانب غيره |
| `flutterenv use <version> --project <folder> [--yes]` | يختاره لمشروع في `.fvmrc` |
| `flutterenv remove <version> [--yes]` | يحذف إصدارًا من مجلد FVM |
| `flutterenv devices`، `nearby` | الهواتف الموصولة، والهواتف التي تنتظر في الشبكة |
| `flutterenv pair`، `connect`، `disconnect`، `unplug` | الهواتف بلا سلك |
| `flutterenv logs` | ‏Logcat. الخيارات: `--device` و`--app` و`--level` و`--find` |
| `flutterenv emulators` | المحاكيات، وأيها يعمل |
| `flutterenv start <name> [--cold] [--test]`، `stop <name>` | يشغّل محاكيًا أو يوقفه |
| `flutterenv create <name> --image <package> [--model <model>]` | ينشئ محاكيًا |
| `flutterenv delete <name> [--yes]` | يحذفه مع تطبيقاته وبياناته |
| `flutterenv check` | ما يحتاجه البناء لهذا النظام |
| `flutterenv space [--project <folder>]` | ما يمكن حذفه مع حجمه |
| `flutterenv clean <id> [--yes]` | يعرض المجلدات ويحذفها |
| `flutterenv export <file>`، `import <file>` | ينقل الإصدارات والحزم والمحاكيات إلى جهاز آخر |

<details>
<summary>نص المساعدة كاملًا</summary>

<!-- help: flutterenv -->
```text
flutterenv - the Flutter versions, devices and disk space of this computer

  flutterenv versions [--available]          the Flutter versions here, or the official ones
  flutterenv install <version>               downloads one beside the others, for example 3.35.0
  flutterenv use <version> --project <folder> [--yes]
                                             shows the change of .fvmrc, and writes it with --yes
  flutterenv remove <version> [--yes]        deletes one from the folder of FVM

  flutterenv devices                         phones and emulators that adb sees
  flutterenv nearby                          phones in this network that wait for a connection
  flutterenv pair <address:port>             asks for the code that the phone shows (Android 11 and later)
  flutterenv connect <address:port>    flutterenv disconnect <device>
  flutterenv unplug <device>                 goes on without the cable
  flutterenv logs [--device <device>] [--app <package>] [--level <V|D|I|W|E|F>] [--find <text>]

  flutterenv emulators
  flutterenv start <name> [--cold] [--test]     flutterenv stop <name>
                                             --test: without a window, and nothing in it is kept
  flutterenv create <name> --image <package> [--model <model>]
  flutterenv delete <name> [--yes]           with its apps and data

  flutterenv check                           what apps for this system need: Xcode, Visual Studio, GTK and others
  flutterenv space [--project <folder>]...   what can be deleted, with its size. Deletes nothing
  flutterenv clean <id>... [--project <folder>]... [--yes]
                                             shows the folders, and deletes them with --yes

  flutterenv export <file>                   versions, packages and emulators, without folders and names of projects
  flutterenv import <file>                   what is missing here, with the commands for it. Installs nothing

Options: --sdk <folder>
FDT_LANG=ar or en chooses the language of the messages. Exit codes: 0 done, 1 failed, 2 wrong usage, 3 something is missing.
```
<!-- /help -->

</details>

## `androidsdk`

راجع [الدليل](android-sdk-manager.md).

| الأمر | النتيجة |
|---|---|
| `androidsdk status` | الـ SDK وحزمه وما يحتاجه Flutter وإصدارات JDK |
| `androidsdk list [text]` | حزم المستودع الرسمي. الخيارات: `--installed` و`--updates` |
| `androidsdk install <package>` | يثبّت حزمة أو أكثر ويسأل عن التراخيص |
| `androidsdk update` | يثبّت كل التحديثات |
| `androidsdk uninstall <package>` | يزيل حزمة أو أكثر |
| `androidsdk licenses` | التراخيص، وهل وافقت عليها |
| `androidsdk accept <license> [--yes]` | يعرض ترخيصًا ويحفظ جوابك |
| `androidsdk jdk <17\|21\|25>` | ينزّل Temurin |

يختار `--sdk <folder>` مجلد SDK آخر، ويعرض `--previews` الحزم غير المستقرة.

<details>
<summary>نص المساعدة كاملًا</summary>

<!-- help: androidsdk -->
```text
Usage: androidsdk <command> [options]

  status                    the SDK, the installed packages, Flutter and its needs, and the JDKs
  list [text]               packages in the official repository. --installed or --updates shows fewer
  install <package>...      for example: androidsdk install "platforms;android-36" platform-tools
  update                    installs every available update
  uninstall <package>...
  licenses                  the licenses and whether you accepted them
  accept <license>          shows the text, asks, and saves your answer. --yes: no question
  jdk <17|21|25>            downloads Temurin into the folder of this tool

Options: --sdk <folder>   --previews
FDT_LANG=ar or en chooses the language of the messages. Exit codes: 0 done, 1 failed, 2 wrong usage, 3 a license is needed.
```
<!-- /help -->

</details>

## صفحات ذات صلة

- [‏CI وDocker ووكلاء البرمجة](automation.md)
- [الأتمتة من سطر الأوامر](tutorials/automate-with-the-cli.md)، سكربت كامل

</div>
