<div dir="rtl">

# الأتمتة من سطر الأوامر

سكربت واحد يجيب عن ثلاثة أسئلة قبل الدمج. هل يناسب التطبيق هذا الجهاز؟ هل ما زال يفهم سيرفره؟ هل تغيّر العقد؟

| | |
|---|---|
| **الهدف** | فحص ينتهي بـ `0` أو `1`، لك ولـ CI |
| **تحتاج** | [مساحة عمل](../workspace.md) فيها تطبيق، وFlutter، وPowerShell على أي نظام |
| **الصعوبة** | متقدم |

## 1. أنشئ مساحة عمل

إذا لم تكن لديك فهذا يصنع واحدة من المثال:

```powershell
workspace new shop
cd shop
workspace contract ..\shop-api.yaml
workspace server
workspace app my_shop --language en
cd ..
```

## 2. السكربت

هو في [`examples/check-app.ps1`](../../../examples/check-app.ps1). هذا جوهره:

```powershell
$env:FDT_LANG = 'en'; $failed = @()

function Step([string]$name, [scriptblock]$run) {
    "== $name"; & $run | ForEach-Object { "   $_" }
    if ($LASTEXITCODE) { "   exit code $LASTEXITCODE"; $script:failed += $name }
}

Step 'Tools of this computer' { workspace doctor --offline --in $Workspace }
Step 'App and test server' { workspace test --in $Workspace }
if ($failed) { "Failed: $($failed -join ', ')"; exit 1 }
```

تعمل كل خطوة حتى لو فشلت التي قبلها، فيعرض تشغيل واحد كل المشاكل. يُحسب الرمز `3` فشلًا هنا، لأنه يعني وجود ما يحتاج نظرة.

## 3. شغّله

```powershell
.\check-app.ps1 -Workspace shop
```

```text
== Tools of this computer
   ...
     ✓ 5. Project Doctor   Nothing stops the build.
== App and test server
   > flutter analyze
   No issues found!
   > flutter test
   > flutter test test/backend_test.dart --dart-define=API_BASE_URL=http://127.0.0.1:8002/
   [server] POST /auth/login -> 200
   [server] GET /orders -> 200
   [server] GET /products -> 200
   ...
Everything fits.
```

## 4. راقب عقد السيرفر

أعطِ السكربت العقد الذي ينشره السيرفر الحقيقي:

```powershell
.\check-app.ps1 -Workspace shop -RealContract https://api.example.com/openapi.json
```

الفرق الذي قد يكسر التطبيق يُفشل الفحص:

```text
== Real contract
   GET /products
     ✕ query.price_gte: number / string

   Differences that can break an app: 1
   exit code 3
Failed: Real contract
```

## تحقق من النتيجة

```powershell
$LASTEXITCODE
```

القيمة `0` إذا كان كل شيء مناسبًا، و`1` في غير ذلك. اكسر شيئًا عمدًا، مثل نوع حقل في `shop-api.yaml`، وشاهد السكربت يفشل.

## في CI

يحتاج السكربت Flutter والأدوات. على Linux ثبّت ملف `.deb` من إصدار وشغّله بـ `pwsh`. وفي [‏CI وDocker ووكلاء البرمجة](../automation.md) طريقة بالحاوية.

> [!CAUTION]
> لا تضع `--yes` أو `--changes` أو `accept` في سكربت يشغّله غيرك دون قراءته. فهي تكتب، وترسل بيانات تغيّر أشياء، وتوافق على ترخيص.

## إذا حدثت مشكلة

| ترى | افعل هذا |
|---|---|
| تشغيل السكربتات معطل | `powershell -ExecutionPolicy Bypass -File check-app.ps1 -Workspace shop` |
| المنفذ مستخدم | ما زال سيرفر مساحة العمل هذه يعمل. أوقفه |
| المشكلة على هذا الجهاز وحده | يقول `projectdoctor shop/my_shop --problems` أي أداة لا تناسب |

## صفحات ذات صلة

- [رموز الخروج والقواعد الأخرى](../cli.md#rules-for-all-of-them)
- [‏CI وDocker ووكلاء البرمجة](../automation.md)

</div>
