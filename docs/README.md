# Overview

Flutter Dev Toolkit takes a Flutter app from an API contract to its real backend. It writes the app, runs a local backend that fails when you tell it to, prepares Android, and checks whether a project fits your computer.

New here? Follow the [quick start](quick-start.md). It takes one app from an empty folder to a refreshed token.

## Choose by what you want to do

<!-- cards -->
| I want to | Use | Command |
|---|---|---|
| Go from an OpenAPI or Postman file to a tested app | [Workspace](workspace.md) | `workspace` |
| Make a Flutter app with sign-in, or add features to one | [Flutter Auth Generator](auth-generator.md) | `authgen` |
| Test sign-in, expired tokens and errors without a backend | [Auth Test Servers](auth-test-servers.md) | `authserver` |
| Install a JDK and the Android SDK | [Android SDK and JDK](android-sdk-manager.md) | `androidsdk` |
| Keep several Flutter versions, use phones and emulators, free disk space | [Flutter Environment Manager](environment-manager.md) | `flutterenv` |
| Find out why a project does not build here | [Project Doctor](project-doctor.md) | `projectdoctor` |
| Turn a contract into a backend, or compare it with the real one | [API contracts](api-contracts.md) | `apicontract` |

The first six have a window. API contracts are part of the windows of the servers, the generator and the workspace, and have a command of their own.

## How the parts fit together

```mermaid
flowchart LR
    contract([API contract]) --> mock[Test server]
    contract --> app[Flutter app]
    mock --> test[App tests]
    app --> test
    env[Flutter, JDK,<br>Android SDK] --> doctor[Project Doctor]
    app --> doctor
    test --> real([Real backend])
```

Each part works without the others. The [Workspace](workspace.md) connects them with one file.

## Where to go next

- [Installation](installation.md) and [which system can do what](platforms.md)
- [Tutorials](tutorials/README.md): complete tasks with commands and their output
- [Command line](cli.md): every program, option and exit code
- [Architecture](architecture.md): how the toolkit and the generated apps are built
- [Troubleshooting](troubleshooting.md) and [questions](faq.md)

The windows and messages are in English and Arabic. They follow the language of the system, and the language button in any window changes it for all of them.
