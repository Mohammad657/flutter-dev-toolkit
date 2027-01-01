# Move to the real backend

The app works with the test server. Compare the real backend with the contract, then switch, and keep a way back.

| | |
|---|---|
| **Goal** | The app points at the real backend, after a check |
| **You need** | A [workspace](../workspace.md) whose steps 1 to 6 are done, the address of the backend and a token for it |
| **Difficulty** | Medium |

The output below was recorded with a second test server in place of a real backend.

## 1. See where you are

```powershell
workspace status
```

```text
shop
  ✓ 1. Workspace   C:\dev\shop
  ✓ 2. API contract   Shop   •   12 requests
  ✓ 3. Test server   jwt  http://localhost:8002
  ✓ 4. Flutter app   my_shop
  ✓ 5. Project Doctor   Nothing stops the build.
  ✓ 6. Tests   Analyze and tests passed, and the app understands its test server.
  > 7. Real backend   Compare it with the contract, then switch to it.
```

## 2. Compare

Put a token of a test account into a variable. It is not shown and not saved.

```powershell
$env:SHOP_TOKEN = "..."
workspace backend https://api.example.com --token-env SHOP_TOKEN
```

```text
-   GET /chat   A connection that stays open is not tried automatically
ok  GET /orders   200
      · 200.total: In the answer, but not in the contract
ok  GET /products   200
ok  GET /products/{id}   200
ok  GET /orders/{id}/invoice   200
-   POST /orders   Not sent, because it may change data
...
  ✓ 7. Real backend   Answers that fit the contract: 4, not tried: 8
```

| Sign | Meaning |
|---|---|
| `ok` | The answer fits the contract |
| `✕` | A difference that can break the app |
| `·` | A difference that does no harm |
| `-` | Not tried, with the reason |

Only `GET` was sent. Give the contract of the backend too, and the other requests are compared on paper:

```powershell
workspace backend https://api.example.com --token-env SHOP_TOKEN --contract https://api.example.com/openapi.json
```

## 3. Solve the differences

For each `✕`, decide who is right. If the backend is right, correct the contract, then run `workspace server`, `workspace features` and `workspace test` again. If the contract is right, show the line to the backend team.

## 4. Switch

```powershell
workspace switch
```

```text
lib/core/config/environment.dart
  - 7:   prod('https://api.example.com/');
  + 7:   prod('https://api.your-shop.com/');
Nothing has changed. Add --yes to write it.
```

```powershell
workspace switch --yes
```

The flavor `dev` still uses the test server. A release and `--flavor prod` use the real backend.

## Check the result

```powershell
cd my_shop
flutter run --flavor prod
```

Sign in with a test account of the real backend. Try by hand what was not sent: create, change, delete, uploads and live messages.

## Go back

`switch --yes` prints the command for it:

```powershell
projectdoctor undo my_shop
```

## If something goes wrong

| You see | Do this |
|---|---|
| `401: This status is not in the contract` on every line | The token is missing, has ended, or belongs to another system |
| The backend does not fit the contract, so nothing was switched | Solve the lines with `✕` first. `--anyway` switches in spite of them |
| No answer arrived | Is the address right, with its base path such as `/v1`? |
| The app works, but new items fail | `POST` was not compared. Use `--contract`, or try it on a test system with `apicontract check --changes` |

## Related

- [The real backend in the Workspace](../workspace.md#the-real-backend)
- [Compare contracts](../api-contracts.md#compare-two-contracts)
