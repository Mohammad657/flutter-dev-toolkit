<div dir="rtl">

# CI وDocker ووكلاء البرمجة

تعمل الأوامر دون نافذة ودون أسئلة، مع [رموز خروج](cli.md#rules-for-all-of-them) يستطيع السكربت استخدامها.

## في سكربت

- اضبط `FDT_LANG=en` حتى لا تعتمد الرسائل على الجهاز.
- الأمر الذي يحتاج جوابًا لا ينتظره: لا يغيّر شيئًا، أو ينتهي بالرمز `3` ويقول ما العمل.
- اقرأ رموز الخروج أو `projectdoctor --json`. قد تتغير النصوص بين الإصدارات.

```powershell
$env:FDT_LANG = 'en'
projectdoctor my_shop --offline --json | Out-File doctor.json -Encoding utf8
if ($LASTEXITCODE -eq 3) { Write-Error 'The project does not fit this computer'; exit 1 }
```

في الـ JSON ‏`result` والأدوات التي وُجدت و`items`. لكل عنصر `id` و`status` و`current` و`required` و`reasons` و`fixes` و`commands` و`source`. لا يعتمد `id` و`status` على اللغة.

## Docker

للسيرفرات التجريبية `Dockerfile` في جذر المستودع. لا توجد image منشورة، فابنها بنفسك:

```bash
git clone https://github.com/Mohammad657/flutter-dev-toolkit.git
cd flutter-dev-toolkit
docker build -t auth-test-servers .
docker run --rm -p 127.0.0.1:8001:8001 auth-test-servers jwt_refresh
```

مع ملف مشروع من عندك:

```bash
docker run --rm -p 127.0.0.1:8001:8001 -v "$PWD/servers.json:/servers.json:ro" auth-test-servers --project /servers.json
```

لا يعمل البرنامج كـ root. يستمع السيرفر داخل الحاوية على كل العناوين، فاكتب `127.0.0.1:` في `-p` ليبقى على جهازك.

## GitHub Actions

تشغّل هذه المهمة السيرفر وتدع اختبار Flutter يستخدمه. الخطوات الثلاث الأولى هي التي يشغّلها هذا المستودع لصورته:

```yaml title=".github/workflows/app.yml"
jobs:
  app:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v7
        with: { repository: Mohammad657/flutter-dev-toolkit, ref: v1.2.1, path: toolkit }
      - run: docker build -t auth-test-servers toolkit
      - run: docker run -d -p 127.0.0.1:8001:8001 auth-test-servers jwt_refresh
      - uses: actions/checkout@v7
        with: { path: app }
      - uses: subosito/flutter-action@v2
      - run: flutter test test/backend_test.dart --dart-define=API_BASE_URL=http://127.0.0.1:8001/
        working-directory: app
```

ينشئ `workspace test` الملف `test/backend_test.dart`. يسجّل الدخول من خلال التطبيق ويقرأ كل قائمة، ويُتخطى دون `API_BASE_URL`. في مشروع ليس فيه، استخدم أي اختبار يقرأ العنوان.

> [!NOTE]
> الخطوات الثلاث الأخيرة مثال لتطبيقك، ولم تُشغَّل على GitHub لهذا التوثيق.

## قارن العقد مع كل تغيير

```yaml
      - run: apicontract compare shop-api.yaml https://api.example.com/openapi.json
```

تفشل الخطوة إذا كان في العقد الحقيقي فرق قد يكسر التطبيق، لأن رمز الخروج عندها `3`.

## وكلاء البرمجة

يستطيع وكيل مثل Claude Code أو Copilot أو Codex استخدام الأوامر نفسها. تساعده هذه العادات:

| افعل | لماذا |
|---|---|
| دعه يشغّل `authgen feature-diff` قبل `authgen feature` | يرى كل سطر قبل الكتابة، وتراه أنت أيضًا |
| أعطه `examples/*.json` و[الخيارات](generator-options.md) | تُفحص المفاتيح، والخطأ يعطي رسالة واضحة |
| استخدم `projectdoctor --json --problems` | يحصل على الأسباب والحلول والأوامر، لا على خطأ Gradle فقط |
| شغّل `authserver --requests requests.jsonl` | يستطيع قراءة ما أرسله التطبيق فعلًا. التوكنات مخفية |
| احتفظ لنفسك بـ `--yes` و`--force` و`--changes` و`accept` | هذه تحذف أو تكتب فوق ملفات أو تغيّر بيانات أو توافق على ترخيص |

ضع الأوامر التي يستخدمها مشروعك في `AGENTS.md` أو `CLAUDE.md`:

```text
Backend for tests: authserver --project servers.json (port 8001, user@example.com / secret123)
New API calls: write feature.json, run authgen feature-diff, then authgen feature. Do not write models by hand.
Before a build error is investigated: projectdoctor . --json --problems
```

## صفحات ذات صلة

- [الأتمتة من سطر الأوامر](tutorials/automate-with-the-cli.md)
- [سطر الأوامر](cli.md)

</div>
