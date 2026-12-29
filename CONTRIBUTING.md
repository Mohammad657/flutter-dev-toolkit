# Contributing

Issues and pull requests are welcome, in English or Arabic.

1. Run `build.ps1`, then `test.ps1`. If you changed a window, run `test.ps1 -Gui` too.
2. Add a test for a bug you fix or behavior you add.
3. Explain in the pull request what changes for the user.

Good to know:

- The code must compile with the C# 5 compiler of .NET Framework: no `$""`, `?.` or `nameof`.
- PowerShell files that contain Arabic need UTF-8 with BOM, because Windows PowerShell 5.1 reads them.
- In Arabic text, put `\u200E` before and after code such as `products/{id}`, or it is shown in the wrong order.
- Flutter templates are in `flutter_auth_gen/templates` and `flutter_auth_gen/feature_templates`. Check a change by generating a project and running `flutter analyze` and `flutter test` in it.
- Never accept an Android license in code. The user must read and accept it.

Do not put real tokens, passwords or customer data in issues or examples.

To publish a version, update `Version` in the `setup.txt` files and the text in `RELEASE.md`, then push a tag such as `v1.1.0`. GitHub Actions builds, tests and publishes the installers.
