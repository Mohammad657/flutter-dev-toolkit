# Command line

Seven programs, one for each part of the toolkit. They use the same engines as the windows, so both give the same result.

| Program | For |
|---|---|
| [`workspace`](#workspace) | From a contract to a tested app |
| [`authgen`](#authgen) | Apps with sign-in, and features |
| [`authserver`](#authserver) | Test servers |
| [`apicontract`](#apicontract) | Reading, converting and comparing contracts |
| [`projectdoctor`](#projectdoctor) | Checking and fixing a project |
| [`flutterenv`](#flutterenv) | Flutter versions, devices and disk space |
| [`androidsdk`](#androidsdk) | Android packages and JDKs |

On Windows the programs are in `%LOCALAPPDATA%\Programs\FlutterDevToolkit`, which is [not in the `PATH`](installation.md#windows). On Linux and macOS they are in the `PATH`, and `workspace` is called `flutter-workspace`.

<!-- demo: builder -->

## Rules for all of them

**Nothing is written or deleted by surprise.** Commands that change a project, delete something or switch an address show it first and need `--yes`. The exceptions do what their name says: `create`, `feature`, `mock`, `install`.

**Exit codes:**

| Code | Meaning |
|---|---|
| 0 | Done |
| 1 | It could not be done. The reason is in the error output |
| 2 | Wrong usage |
| 3 | Done, and there is something to look at: a missing tool, a difference, a license |

`authgen` and `authserver` use only `0`, `1` and `2`. `projectdoctor run` gives the exit code of the program that it started.

**Language:** messages follow the choice in the windows, or the language of the system. `FDT_LANG=en` or `FDT_LANG=ar` sets it for one command. Scripts should set it, and read exit codes or JSON and not the text.

**Secrets:** tokens are read from variables, such as `--token-env SHOP_TOKEN`, so they are not in the history of the terminal. They are never shown.

## `workspace`

Run it in the folder of a workspace, or name the folder with `--in`. See the [guide](workspace.md).

| Command | Result |
|---|---|
| `workspace new <folder> [--name <name>]` | Makes `workspace.json` in the folder |
| `workspace contract <file>` | Copies a contract into the workspace |
| `workspace server [--kind <kind>] [--port <port>]` | Makes the test server, or adds what is new in the contract |
| `workspace app <name>` | Makes the app with every feature of the contract. Options: `--state`, `--models`, `--offline`, `--platforms`, `--language` |
| `workspace use-app <folder>` | Takes an app that you have |
| `workspace features [--yes]` | Adds what is new in the contract to the app |
| `workspace doctor [--offline]` | Compares the app with this computer |
| `workspace test` | Analyzes, tests, and runs the app against its test server |
| `workspace backend <address>` | Compares the real backend with the contract. Options: `--token-env`, `--contract` |
| `workspace switch [--yes] [--anyway]` | Puts the address of the real backend into the app |
| `workspace status` | Where things stand |
| `workspace start` | Runs the test server |

`--flutter <path>` chooses the Flutter to use.

<details>
<summary>The whole help text</summary>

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

See the [guide](auth-generator.md) and the [keys of the files](generator-options.md).

| Command | Result |
|---|---|
| `authgen analyze project.json` | Shows what the tool understood |
| `authgen preview project.json` | Writes only `lib` and `test`, without Flutter |
| `authgen create project.json` | Creates the project, analyzes and tests it |
| `authgen feature-plan feature.json` | Shows what a feature would add |
| `authgen feature-diff feature.json` | Shows every changed line, in the form of `git diff` |
| `authgen feature feature.json` | Adds the feature, or a list of them, and checks it |
| `authgen feature-undo <project> [--force]` | Takes the last addition back. `--force` also throws away your edits in those files |
| `authgen check <project>` | Whether features can be added to a project that was made another way |
| `authgen templates <folder>` | Writes the templates to a new folder |

`--templates <folder>` uses your own templates with any of the commands that write code.

<details>
<summary>The whole help text</summary>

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

See the [guide](auth-test-servers.md) and the [keys of the files](server-options.md). A server runs until you press <kbd>Ctrl</kbd>+<kbd>C</kbd>.

| Command | Result |
|---|---|
| `authserver` | Lists the kinds and options. The exit code is `2`, because nothing was started |
| `authserver <kind>` | Starts a server with the usual settings |
| `authserver <kind> server.json` | Starts a server with your settings |
| `authserver --project servers.json` | Starts every server of a project file |

| Option | Meaning |
|---|---|
| `--requests <file>` | Adds every request and its answer to the file, one JSON object in each line |
| `--scenario <name>` | Plays a [ready scenario](auth-test-servers.md#play-a-scenario) |
| `--reset` | Starts with the first items again, also when they are kept in a file |
| `--lan` | Other devices can connect |

<details>
<summary>The whole help text</summary>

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

See the [guide](api-contracts.md).

| Command | Result |
|---|---|
| `apicontract show <contract>` | Lists the requests, and what was not understood |
| `apicontract convert <contract> --to <format> --out <file>` | Writes it as `openapi`, `swagger` or `postman` |
| `apicontract mock <contract> --project <servers.json>` | Makes endpoints for the test servers. Options: `--kind`, `--data`, `--replace` |
| `apicontract features <contract> --app <project> --out <file>` | Makes the list for `authgen feature`. Option: `--only` |
| `apicontract compare <contract> <real contract>` | What an app for the first one would miss in the second one |
| `apicontract check <contract> --url <address>` | Compares the answers of a running backend. Options: `--token-env`, `--api-key-env`, `--changes` |

<details>
<summary>The whole help text</summary>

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

See the [guide](project-doctor.md). Its help is `projectdoctor --help`, because a word without dashes is a folder.

| Command | Result |
|---|---|
| `projectdoctor <project>` | Compares it with this computer. Options: `--problems`, `--json`, `--flutter`, `--offline` |
| `projectdoctor fix <project> [--yes]` | New versions in the files of the project |
| `projectdoctor fix <project> --environment [--yes]` | Other tools for this project only |
| `projectdoctor undo <project> [--force]` | Puts the files back |
| `projectdoctor profile <project>` | Shows or sets the tools of a project. Options: `--flutter`, `--jdk`, `--sdk`, `--clear` |
| `projectdoctor run <project> -- <program>` | Starts a program with the tools of the project |

<details>
<summary>The whole help text</summary>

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

See the [guide](environment-manager.md).

| Command | Result |
|---|---|
| `flutterenv versions [--available]` | The Flutter versions here, or the official ones |
| `flutterenv install <version>` | Downloads one beside the others |
| `flutterenv use <version> --project <folder> [--yes]` | Chooses it for a project in `.fvmrc` |
| `flutterenv remove <version> [--yes]` | Deletes one from the folder of FVM |
| `flutterenv devices`, `nearby` | Connected phones, and phones in the network that wait |
| `flutterenv pair`, `connect`, `disconnect`, `unplug` | Phones without a cable |
| `flutterenv logs` | Logcat. Options: `--device`, `--app`, `--level`, `--find` |
| `flutterenv emulators` | The emulators, and which ones run |
| `flutterenv start <name> [--cold] [--test]`, `stop <name>` | Starts or stops one |
| `flutterenv create <name> --image <package> [--model <model>]` | Makes one |
| `flutterenv delete <name> [--yes]` | Deletes one with its apps and data |
| `flutterenv check` | What building for this system needs |
| `flutterenv space [--project <folder>]` | What can be deleted, with its size |
| `flutterenv clean <id> [--yes]` | Shows folders, and deletes them |
| `flutterenv export <file>`, `import <file>` | Moves versions, packages and emulators to another computer |

<details>
<summary>The whole help text</summary>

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

See the [guide](android-sdk-manager.md).

| Command | Result |
|---|---|
| `androidsdk status` | The SDK, its packages, what Flutter needs, and the JDKs |
| `androidsdk list [text]` | Packages in the official repository. Options: `--installed`, `--updates` |
| `androidsdk install <package>` | Installs one or more, and asks about licenses |
| `androidsdk update` | Installs every update |
| `androidsdk uninstall <package>` | Removes one or more |
| `androidsdk licenses` | The licenses, and whether you accepted them |
| `androidsdk accept <license> [--yes]` | Shows a license and saves your answer |
| `androidsdk jdk <17\|21\|25>` | Downloads Temurin |

`--sdk <folder>` chooses another SDK, and `--previews` shows packages that are not stable.

<details>
<summary>The whole help text</summary>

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

## Related

- [CI, Docker and coding agents](automation.md)
- [Automate with the command line](tutorials/automate-with-the-cli.md), a whole script
