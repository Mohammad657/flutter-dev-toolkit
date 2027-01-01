# Questions and answers

## About the toolkit

### Does it cost anything, or need an account?

No. It is open source under the [MIT license](../LICENSE). There is no account and no telemetry.

### Does it send my data anywhere?

No. Your examples, tokens and projects stay on your computer. [Which connections are made](architecture.md#connections-to-the-internet), and when, is listed. The saved settings of the generator contain your examples, so use invented values in them.

### Who owns the generated code?

You do. It is ordinary Flutter code without a package of this toolkit, and you can use it in any app.

### Is it from Google or the Flutter team?

No. It is an independent project. Flutter and Android are trademarks of Google LLC.

## Generated apps

### Can I use Riverpod, Bloc or GetX?

Cubit, Bloc and Riverpod, yes. GetX and Provider are not written. The test servers work with any app, because they are ordinary HTTP servers.

### Can I add features to a project that I have?

Yes, if it has the same structure as the projects of the generator. `authgen check <project>` lists what is there and what is missing. Nothing is written otherwise.

### Does it need the toolkit later?

No. Nothing in the app depends on it. Keep `flutter_dev_toolkit.json` if you want to add features later.

### Which Flutter version do I need?

The generator uses the Flutter you have, and adds the newest packages that fit it. It was tried with Flutter 3.50.4. Other versions can work, and the checks at the end tell you whether the project is fine.

### Does iOS work?

The code and settings for iOS are written. A build for iOS was not tried, because that needs a Mac.

## Test servers

### Can I put a test server on the internet?

No. Passwords are not hashed, and every path under `/_test/` is open. Use it on your computer, in your own network, or in CI.

### Can other people in my team use the same server file?

Yes. Keep `servers.json` in Git. Everybody runs it on their own computer.

### Is there a Docker image?

There is a `Dockerfile`, and no published image. [Build it yourself](automation.md#docker).

## Environment

### Do I still need Android Studio?

Not for building. The toolkit installs the JDK, the Android packages and emulators. Android Studio is still a good editor, and both can use the same SDK folder.

### Does it work together with FVM?

Yes. Both use the same folder for Flutter versions, and `.fvmrc` in a project. FVM is not needed.

### Why does Android Studio not use the tools I chose for a project?

A [profile](project-doctor.md#other-tools-for-one-project) works only for programs that you start with `projectdoctor run`, or from the terminal of the window. An editor starts its builds itself.

## Something is missing here

[Ask or suggest it](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose), in English or Arabic.
