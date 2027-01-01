# Troubleshooting

Look for the message or the thing that you see. Each answer starts with what to do.

## Installing

### Windows shows a SmartScreen warning

The installers are not digitally signed. Compare the checksum with `SHA256SUMS.txt` in the [release](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest):

```powershell
Get-FileHash .\FlutterDevToolkit-Setup.exe -Algorithm SHA256
```

If it matches, the file is the one that GitHub Actions built from this repository. Choose **More info**, then **Run anyway**. You can also [build it yourself](../CONTRIBUTING.md).

### macOS refuses to open the package

It is not signed, for the same reason. Check the checksum, then install it in the terminal, or allow it under **Privacy & Security** in the settings. This was not tried on a real Mac by the maintainer.

### The installer says a file is in use

Stop the running servers and close the windows of the toolkit, then try again.

### A command is not found

On Windows the programs are not in the `PATH`. [Add the folder](installation.md#windows), or write the whole path. On Linux and macOS, `workspace` is called `flutter-workspace`.

## Making apps

### Flutter was not found

Install Flutter, or tell the tool where it is: on the page **Project** in the window, with `FlutterPath` in the file, or with `--flutter` in `workspace`. A new terminal is needed after a change to the `PATH`.

### No token was found in the sign-in response

Its name is unusual. Set the place yourself, such as `data.my_token`, on **Token and session** or with `AccessTokenPath`.

### The sign-in response has a refresh token

The tool then needs the path of the refresh. Enter it, or choose **Permanent token** when the app should not refresh.

### `flutter analyze` or a test fails in a new project

The project is there, and the log says what failed. The generator uses the newest packages that fit your Flutter, and one of them may have changed. Please [report it](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose) with the log.

### The undo refuses

You edited one of the files after the addition. Undo your own edit, or use `authgen feature-undo <project> --force`, which throws your edits in those files away.

## Test servers

### The app cannot reach the test server

- On the Android emulator, use `10.0.2.2` in place of `localhost`.
- On a real phone, turn on network access before you start the server, use the address of your computer, and stay on the same Wi-Fi. Allow the app if Windows Firewall asks.
- Include the port, for example `http://10.0.2.2:8001/`.
- An app that you did not make with the generator must [allow unencrypted connections](generated-project.md#unencrypted-addresses).

### The port is in use

Another program or another test server has it. Choose another `Port`, and change the address in the app too.

### The token is refreshed before every request

The token life is shorter than the 10 seconds that the generated app keeps in reserve. Use 20 seconds or more.

### A request returns 422

The body does not match the example request of the endpoint. The response lists the fields. Clear the example to accept everything.

### A request returns 401 although I signed in

The server was started again, so old tokens are worthless. Sign in again. If it happens after some seconds, the token life is short, or a scenario is running.

### Swagger or Scalar stays empty

These pages load their files from the internet. `/openapi.json` works offline.

## Android and Gradle

### `Unsupported class file major version`

Gradle does not support the JDK that Flutter uses. Install Temurin 21 on the page **JDK** and choose **Use with Flutter**. See [which JDK to choose](android-sdk-manager.md#which-jdk), or let [Project Doctor](project-doctor.md) find it.

### A license is not accepted

Read and accept it on the page **Licenses**, or with `androidsdk accept android-sdk-license`.

### The build fails although Project Doctor finds nothing

The check compares versions only. Look at the plugins and at the first error in the output of Gradle. **Ask Flutter too**, or `--flutter`, runs the checks of Flutter itself.

### The editor uses another Flutter or JDK

A profile is not known to editors. Start the build with `projectdoctor run <project> -- flutter run`.

### A phone is `unauthorized`

Accept the USB debugging message on its screen. If none appears, unplug it, turn USB debugging off and on, and connect it again.

## Contracts

### Requests are missing after an import

Lines with `!` say what was not understood. Usual reasons are a reference to another file, a body that is neither JSON nor a form, and an answer without a description.

### `switch` refuses to change the backend

The last comparison found differences that can break the app, or there was none yet. Run `workspace backend` again and look at the lines with `✕`. `401` on every line means that the token is missing.

## Something else

[Open an issue](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose) with the version, the steps and the error. Remove tokens, passwords and customer data first.
