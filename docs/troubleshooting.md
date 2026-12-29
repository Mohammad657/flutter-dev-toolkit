# Troubleshooting

## Windows shows a SmartScreen warning

The installers are not digitally signed. Compare the checksum with `SHA256SUMS.txt` in the [release](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest):

```powershell
Get-FileHash .\FlutterAuthGen-Setup.exe -Algorithm SHA256
```

If it matches, the file is the one that GitHub Actions built from this repository. You can also [build it yourself](../CONTRIBUTING.md).

## The installer says a file is in use

Stop the running servers and close the tools, then try again.

## `Unsupported class file major version`

Gradle does not support the JDK that Flutter uses. In Android SDK Manager, open **JDK**, install Temurin 21 and choose **ربط بـ Flutter** (Connect to Flutter). See [which JDK to choose](android-sdk-manager.md#which-jdk).

## The app cannot reach the test server

- On the Android emulator, use `10.0.2.2` instead of `localhost`.
- On a real phone, turn on network access before you start the server, use the address in the log, and stay on the same Wi-Fi. Allow the app if Windows Firewall asks.
- Include the port, for example `http://10.0.2.2:8001/`.

## The token is refreshed before every request

The token life is shorter than the 10 seconds that the generated app keeps in reserve. Use 20 seconds or more.

## A request returns 422

The body does not match the example request of the endpoint. The response lists the fields. Clear the example to accept everything.

## Swagger or Scalar stays empty

These pages load their files from the internet. `/openapi.json` works offline.

## Something else

[Open an issue](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose) with the version, the steps and the error. Remove tokens, passwords and customer data first.
