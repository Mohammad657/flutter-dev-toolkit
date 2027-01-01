# Generate an app with sign-in

Make a Flutter project with sign-in, token refresh and tests from one JSON file.

| | |
|---|---|
| **Goal** | A project that passes `flutter analyze` and its tests |
| **You need** | [The toolkit](../installation.md), Flutter and Git |
| **Difficulty** | Easy |

## 1. Describe your API

Save this as `project.json`. It is [`examples/project.json`](../../examples/project.json) with an English app:

```json title="project.json"
{
  "ProjectName": "my_shop",
  "OutputDir": ".",
  "Platforms": "android,ios",
  "Language": "en",
  "BaseUrl": "http://10.0.2.2:8001/",
  "SignInPath": "auth/login",
  "SignInRequest": "{\"email\":\"user@example.com\",\"password\":\"secret123\"}",
  "SignInResponse": "{\"access_token\":\"a\",\"refresh_token\":\"r\",\"expires_in\":300,\"user\":{\"id\":1,\"name\":\"Test User\",\"email\":\"user@example.com\"}}",
  "RefreshPath": "auth/refresh",
  "RefreshRequest": "{\"refresh_token\":\"r\"}",
  "RefreshResponse": "{\"access_token\":\"a\",\"refresh_token\":\"r\",\"expires_in\":300}",
  "LogoutPath": "auth/logout"
}
```

The examples are JSON inside a text, so each `"` in them needs a `\`. The [window](../auth-generator.md) takes plain JSON.

## 2. See what the tool understood

```powershell
authgen analyze project.json
```

```text
Token: access_token, not a JWT in the example
Refresh token: refresh_token
User details: user
Sign-in fields: email, password
Session: the token is refreshed automatically
```

If a line is wrong, correct it now, for example with `"AccessTokenPath": "data.token"`.

## 3. Create the project

```powershell
authgen create project.json
```

The end of the output, shortened:

```text
> flutter create --empty --org com.example --platforms android,ios my_shop
> flutter pub add dio flutter_secure_storage flutter_bloc get_it go_router
Note: the base URL uses http without encryption, so it was allowed in the Android and iOS settings. Use https before you publish.
> dart format lib test
> flutter analyze
No issues found!
> flutter test
✓ flutter analyze has no issues
✓ The tests passed
```

## Check the result

```powershell
cd my_shop
flutter test
```

Look at `lib/core/network/token_refresher.dart` and `lib/features/auth`. [The generated project](../generated-project.md) explains the folders.

## Change the structure

Add any of these lines and create the project again in an empty folder:

```json
{
  "State": "riverpod",
  "Models": "freezed",
  "Offline": true,
  "DevUrl": "http://10.0.2.2:8001/",
  "StagingUrl": "https://staging.example.com/"
}
```

With `DevUrl`, set `BaseUrl` to the real backend. Each environment needs an address of its own.

## If something goes wrong

| You see | Do this |
|---|---|
| The JSON is not valid | A `\` or a comma is missing. The message says in which key |
| The folder exists and is not empty | The tool never writes over a project. Choose another `ProjectName` or folder |
| Flutter was not found | Add `"FlutterPath": "C:\\src\\flutter\\bin\\flutter.bat"` |
| The response has a refresh token, but there is no path | Add `RefreshPath`, or `"TokenMode": "permanent"` |

## Related

- [All options](../generator-options.md)
- [Files for the other kinds of sign-in](../../examples/sign-in)
- Next: [connect the app to a test server](connect-a-test-server.md)
