# Changelog

## 1.2.1 (2027-01-02)

- The test build of Project Doctor works for apps with flavors. Until now it said that they failed, also when the build was good
- Arabic text with English names, paths and numbers inside is shown in the right order in every window, and no first letter is cut
- The start page of a generated app has a row for each page that needs no value
- A real backend that does not answer, or that asks for a sign-in, is no longer called a difference from the contract
- Project Doctor names one version for each problem, the same that its fix writes, and the main button is the way that solves more
- What is left for you after a fix is what the new versions need. It could ask for a JDK that nobody needs after the fix
- Flutter Auth Generator and Auth Test Servers no longer share the note about the last project
- Messages for a wrong pairing code, for no connected device and for broken JSON
- The installer removes a dead shortcut of an old Android SDK Manager

## 1.2.0 (2027-01-01)

- One installer with all the tools for each system: `.exe` for Windows, `.deb` for Linux and `.pkg` for macOS. It takes the place of the two older installers and of the archives, and settings stay
- The new windows are now the main ones: Workspace, Flutter Auth Generator, Auth Test Servers, Flutter Environment Manager and Project Doctor
- Project Doctor asks where to fix a problem: in the environment, with other tools for this project only, or in the files of the project. It finds and downloads a Flutter version that accepts the project
- A button that opens a terminal with the tools of the project, on Windows
- `projectdoctor fix --environment` does the same in the terminal
- On Linux and macOS, the terminal program `workspace` is called `flutter-workspace`

## 1.1.0 (2026-12-31)

With Flutter Auth Generator 1.6.0, Auth Test Servers 1.6.0 and Android SDK Manager 1.1.0.

- English windows, messages, command line output and installers, next to the Arabic ones
- A language button in every window. The three tools share the choice
- Without a choice, the tools follow the language of Windows: Arabic on an Arabic Windows, otherwise English. Until now they were always in Arabic
- `FDT_LANG=en` or `FDT_LANG=ar` sets the language of one command
- `authserver --requests file.jsonl` saves every request with its answer, headers and time. Tokens, passwords, codes and cookies are hidden
- Conditional answers for your endpoints, by query, header, body or path
- `authserver --scenario` plays cases that apps often get wrong: an expired token, a refresh that fails, parallel requests, a timeout, a lost connection
- `authserver --project servers.json` starts all servers of one project from one file
- Data that really changes, with search, filters, order and pages, and users with roles and permissions. The .NET 10 program can keep it in an SQLite file
- WebSocket and Server-Sent Events: messages at set times, changes of the data, chat, and a message to everybody from outside
- Authorization Code with PKCE and OpenID Connect on the `oauth2` server, with a sign-in page and a signed ID token
- `authgen` adds several requests as one addition, connects their pages, and shows every changed line first with `feature-diff`
- Lists that load more while scrolling, with search and filters. Pages to edit and delete an item. Upload and download of files with progress
- Lists that use a cursor in place of page numbers, in the apps and in the test servers
- Apps that sign in with a code, a session cookie, an API key, Basic Auth, OAuth2 with a password, or a browser with PKCE
- Apps with Bloc or Riverpod in place of Cubit, and with models from Freezed or JSON Serializable
- Apps that work offline, flavors for dev, staging and prod, and pages with Server-Sent Events and WebSockets
- `examples/shop_app`, a whole app that the generator made, with its test server
- `authgen check` tells whether features can be added to a project that was made another way, and `authgen templates` writes the templates so that you can change them
- `authgen feature-undo` takes an addition back, also after the tool was closed

In the new packages for Windows, Linux and macOS, not in the installers:

- The engines, `authgen` and `authserver` also build on .NET 10, from the same source files. Their output is the same as before
- `androidsdk`, a new terminal program for the Android SDK: status, list, install, update, uninstall, licenses and JDK
- `apicontract`, a new terminal program that reads OpenAPI, Swagger and Postman. It makes endpoints for Auth Test Servers, converts between the formats, and compares a contract with a real backend. See `docs/api-contracts.md`
- `projectdoctor`, a new terminal program that compares a Flutter project with the tools on the computer: Flutter, Dart, Gradle, Android Gradle Plugin, Kotlin, JDK and the Android SDK. The check changes nothing. `fix` updates versions in the project files after showing them, `undo` goes back, and a profile gives one project its own Flutter, JDK or Android SDK. See `docs/project-doctor.md`
- A window for Project Doctor, made with Avalonia, in English and Arabic, light and dark
- The windows of Auth Test Servers, Flutter Auth Generator and Android SDK Manager, made again with Avalonia so that they can run on every system. They use the same settings. The windows in the installers are still the old ones
- `test-net.ps1` builds and tests them. GitHub runs it on Windows, Linux and macOS
- `package.ps1` makes one archive with every program and window, and with its own .NET. GitHub builds and tries it on Windows, Linux and macOS with Apple silicon. It has not been tried on a real Mac
- `workspace`, a new terminal program, and a window with seven steps: contract, test server, app, doctor, tests and the real backend. The switch to the real backend is refused while its answers do not fit the contract. See `docs/workspace.md`
- `flutterenv`, a new terminal program, and four pages in the new window of Android SDK Manager: Flutter versions beside each other, phones with and without a cable, Logcat, emulators, disk space, and moving to another computer. See `docs/environment-manager.md`
- `apicontract features` makes the features of an app from a contract. The new window of the generator chooses the requests and shows the changes
- A page with all requests in the new window of Auth Test Servers, with search, details and saving
- `apicontract mock --data` makes data from a contract. The new window has a page for data, live connections and roles
- Pages for scenarios, conditional answers and project files in the same window
- A `Dockerfile` for Auth Test Servers.

## 1.0.0 (2026-12-30)

First public release, with Flutter Auth Generator 1.5.1, Auth Test Servers 1.5.1 and Android SDK Manager 1.0.2.

- Create Flutter projects with complete authentication, and add features to them
- Run local servers for eight kinds of authentication, with your own endpoints and token life
- Install the Android SDK and JDKs, including Zip64 archives that .NET Framework refuses
