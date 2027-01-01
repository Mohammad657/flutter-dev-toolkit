# Tutorials

Complete tasks, with every command and what it prints. The output was recorded with version 1.2.0 on Windows. On Linux and macOS, write `flutter-workspace` in place of `workspace`, and `/` in place of `\`.

On Windows, make the commands known to the terminal first:

```powershell
$env:Path += ";$env:LOCALAPPDATA\Programs\FlutterDevToolkit"
$env:FDT_LANG = 'en'
```

## Start here

<!-- cards -->
| Tutorial | You will have | Difficulty |
|---|---|---|
| [Set up a computer for Flutter](set-up-flutter.md) | A JDK, the Android packages and a clean `flutter doctor` | Easy |
| [Generate an app with sign-in](generate-an-app.md) | A tested Flutter project | Easy |
| [Connect the app to a test server](connect-a-test-server.md) | The app, signed in to a backend on your computer | Easy |

## Test the hard cases

<!-- cards -->
| Tutorial | You will have | Difficulty |
|---|---|---|
| [Test an expired access token](expired-tokens.md) | Proof that one refresh serves all requests | Medium |
| [Test a refresh that fails](failed-refresh.md) | Proof that the user is signed out only when it is right | Medium |
| [Write a mock backend by hand](mock-backend.md) | Data, rules, roles and slow answers in one file | Medium |

## Work from a contract

<!-- cards -->
| Tutorial | You will have | Difficulty |
|---|---|---|
| [Import an OpenAPI file](import-openapi.md) | A backend from a contract | Easy |
| [Import a Postman collection](import-postman.md) | The same from Postman, and an OpenAPI file | Easy |
| [Make features from a contract](features-from-a-contract.md) | Pages, models and tests for every request | Medium |
| [Move to the real backend](move-to-the-real-backend.md) | An app that points at production, after a check | Medium |

## Keep it working

<!-- cards -->
| Tutorial | You will have | Difficulty |
|---|---|---|
| [Diagnose a project](diagnose-a-project.md) | The reason why a project does not build, and a fix | Easy |
| [Automate with the command line](automate-with-the-cli.md) | One script that checks everything | Advanced |
