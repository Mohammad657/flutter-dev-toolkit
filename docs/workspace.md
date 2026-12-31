# Workspace

The whole way from an API contract to a tested app that talks to the real backend. One file, `workspace.json`, connects the parts. Every tool also works without it. It is the main window of the toolkit, and the terminal program `workspace`. On Linux and macOS the program is called `flutter-workspace`. On Windows the program is in `%LOCALAPPDATA%\Programs\FlutterDevToolkit`.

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

| Step | What happens |
|---|---|
| 1. Workspace | Makes the file in a folder |
| 2. Contract | Reads OpenAPI, Swagger or Postman, and copies it into the workspace |
| 3. Test server | Makes `servers.json` with data, routes and connections of the contract. It signs in as the contract says, when it understands that request |
| 4. App | Makes a Flutter app with a feature for each part of the contract. `dev` uses the test server and `prod` the real backend |
| 5. Project Doctor | Compares the project with the tools of this computer |
| 6. Tests | Runs `flutter analyze` and `flutter test`, starts the test server, and lets the app sign in and read every list |
| 7. Real backend | Sends only `GET` requests, and compares the answers with the contract. Then `switch` puts the address into the app |

`workspace status` shows where things stand, and `workspace start` runs the test server.

## When the contract changes

Replace the file, or choose it again with `workspace contract`. The status then names the requests that the app does not have. `workspace server` adds the new routes and keeps yours. `workspace features` shows every line that it would add to the app, and writes it with `--yes`.

## Switching to the real backend

`switch` refuses while there are differences that can break the app. It shows the change first, writes it with `--yes`, and `projectdoctor undo` takes it back. `--anyway` switches in spite of the differences.

Only answers to `GET` requests are compared. Requests that change data, uploads and open connections are listed as not tried. With `--contract`, the contract of the real backend is compared too, and that covers all of them.

The token is read from a variable, is sent only to the address that you give, and is not saved.

## Your own app

`workspace use-app <folder>` takes an app that you have. It must have the structure of the [generator](auth-generator.md). What is missing is listed, and nothing is changed.

## Files

`workspace.json` has no folders of your computer unless the app is outside of the workspace, and no tokens. You can keep it in Git with the contract, `servers.json` and the app. The results of the steps stay on your computer.
