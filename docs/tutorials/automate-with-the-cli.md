# Automate with the command line

One script that answers three questions before a merge. Does the app fit this computer? Does it still understand its backend? Did the contract change?

| | |
|---|---|
| **Goal** | A check that ends with `0` or `1`, for you and for CI |
| **You need** | A [workspace](../workspace.md) with an app, Flutter, and PowerShell on any system |
| **Difficulty** | Advanced |

## 1. Make a workspace

If you have none, this makes one from the example:

```powershell
workspace new shop
cd shop
workspace contract ..\shop-api.yaml
workspace server
workspace app my_shop --language en
cd ..
```

## 2. The script

It is in [`examples/check-app.ps1`](../../examples/check-app.ps1). This is its core:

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

Every step runs, also when an earlier one failed, so one run shows all problems. `3` counts as a failure here, because it means that there is something to look at.

## 3. Run it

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

## 4. Watch the contract of the backend

Give the script the contract that the real backend publishes:

```powershell
.\check-app.ps1 -Workspace shop -RealContract https://api.example.com/openapi.json
```

A difference that can break the app fails the check:

```text
== Real contract
   GET /products
     ✕ query.price_gte: number / string

   Differences that can break an app: 1
   exit code 3
Failed: Real contract
```

## Check the result

```powershell
$LASTEXITCODE
```

It is `0` when everything fits and `1` otherwise. Break something on purpose, such as the type of a field in `shop-api.yaml`, and see the script fail.

## In CI

The script needs Flutter and the toolkit. On Linux, install the `.deb` of a release and run it with `pwsh`. [CI, Docker and coding agents](../automation.md) has a way with a container.

> [!CAUTION]
> Do not put `--yes`, `--changes` or `accept` into a script that others run without reading. They write, send data that changes things, and accept a license.

## If something goes wrong

| You see | Do this |
|---|---|
| Running scripts is disabled | `powershell -ExecutionPolicy Bypass -File check-app.ps1 -Workspace shop` |
| The port is in use | A test server of this workspace is still running. Stop it |
| Only this computer has the problem | `projectdoctor shop/my_shop --problems` says which tool does not fit |

## Related

- [Exit codes and other rules](../cli.md#rules-for-all-of-them)
- [CI, Docker and coding agents](../automation.md)
