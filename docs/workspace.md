# Workspace

The whole way from an API contract to a tested app that talks to the real backend. One file, `workspace.json`, connects the parts. Every tool also works without it.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/workspace-dark.webp">
  <img src="images/workspace-light.webp" alt="Four of seven steps are done, Project Doctor is next, and the log shows the requests of the test server">
</picture>

It is the main window of the toolkit, and the command `workspace`. On Linux and macOS the command is `flutter-workspace`.

## The seven steps

<!-- demo: route -->

| Step | Command | What happens |
|---|---|---|
| 1. Workspace | `workspace new shop` | Makes the file in a folder |
| 2. Contract | `workspace contract shop.yaml` | Reads OpenAPI, Swagger or Postman, and copies it into the workspace |
| 3. Test server | `workspace server` | Makes `servers.json` with the data, routes and connections of the contract |
| 4. App | `workspace app my_shop` | Makes a Flutter app with a feature for each part of the contract |
| 5. Project Doctor | `workspace doctor` | Compares the project with the tools of this computer |
| 6. Tests | `workspace test` | Analyzes and tests the app, then lets it sign in to the test server and read every list |
| 7. Real backend | `workspace backend <address>` and `workspace switch` | Compares the answers with the contract, then puts the address into the app |

`workspace status` shows where things stand. `workspace start` runs the test server until you press <kbd>Ctrl</kbd>+<kbd>C</kbd>.

```mermaid
flowchart LR
    contract[Contract] --> server[servers.json]
    contract --> app[App]
    server -->|dev| app
    app --> test{Tests pass?}
    test --> compare{Real backend<br>fits?}
    compare -->|yes| switch([prod address<br>in the app])
```

## The test server

The kind of sign-in is chosen from the contract: a contract with a refresh path gets `jwt_refresh`, one without it gets `jwt`. Choose another with `--kind`, and another port with `--port`. The server signs in with the paths and fields of the contract, as long as it understands them. If it does not, it says so and uses its own.

A list that has a way to add or open an item becomes [data that really changes](test-server-data.md).

## The app

The app has two [flavors](generated-project.md#flavors): `dev` uses the test server, and `prod` the real backend.

| Option | Values | Without it |
|---|---|---|
| `--state` | `cubit`, `bloc`, `riverpod` | `cubit` |
| `--models` | `plain`, `json_serializable`, `freezed` | `plain` |
| `--platforms` | `android`, `ios`, `web`, `windows`, separated by commas | `android` |
| `--language` | `ar`, `en` | The language of the messages |
| `--offline` | | No offline use |

`workspace use-app <folder>` takes an app that you have. It must have the structure of the [generator](generated-project.md). What is missing is listed, and nothing is changed.

## When the contract changes

1. Replace the file, or choose it again with `workspace contract`. The status then names how many requests the app does not have.
2. `workspace server` adds the new routes and keeps yours.
3. `workspace features` shows every line that it would add to the app. Add `--yes` to write it.

A request that was removed from the contract stays in the app. Remove it by hand.

## The real backend

```powershell
$env:SHOP_TOKEN = "..."
workspace backend https://api.example.com --token-env SHOP_TOKEN
workspace switch
```

Only `GET` requests are sent. Requests that change data, uploads and open connections are listed as not tried. With `--contract <file or address>`, the contract of the real backend is compared too, and that covers all of them.

`switch` refuses while there are differences that can break the app. It shows the change first and writes it with `--yes`. `projectdoctor undo` takes it back. `--anyway` switches in spite of the differences.

The token is read from a variable, is sent only to the address that you give, and is not saved.

## Files

```text
shop/
├── workspace.json     names of the files below, and the address of the real backend
├── shop-api.yaml      the contract
├── servers.json       the test server
└── my_shop/           the app, with test/backend_test.dart
```

`workspace.json` has no tokens, and no folders of your computer unless the app is outside of the workspace. Keep it in Git with the rest. The results of the steps stay on your computer, in the folder of the toolkit's settings.

Exit codes are `0` for done, `1` for failed, `2` for wrong usage and `3` when there are problems to look at.

## Related

- [Move to the real backend](tutorials/move-to-the-real-backend.md), step by step
- [API contracts](api-contracts.md), for reading, converting and comparing without a workspace
