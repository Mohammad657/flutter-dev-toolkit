# Generator options

The keys of the files that `authgen` reads. The window writes the same values. A key that you leave out has its default. Examples of requests and responses are JSON inside a text.

## Project options

For `authgen analyze`, `preview` and `create`. See [`examples/project.json`](../examples/project.json).

| Key | Default | Meaning |
|---|---|---|
| `ProjectName` | | Name of the project: small letters, digits and `_` |
| `OutputDir` | | An existing folder. The project becomes a new folder in it |
| `Org` | `com.example` | Organization for the app ID |
| `FlutterPath` | detected | The program `flutter`, or `flutter.bat` on Windows |
| `Platforms` | `android,ios` | Any of `android`, `ios`, `web`, `windows` |
| `Language` | `ar` | Language of the app: `ar` or `en` |
| `BaseUrl` | | Address of the API, with `http://` or `https://` |
| `DevUrl` | | Backend of the flavor `dev` |
| `StagingUrl` | | Backend of the flavor `staging` |
| `State` | `cubit` | `cubit`, `bloc` or `riverpod` |
| `Models` | `plain` | `plain`, `json_serializable` or `freezed` |
| `Offline` | `false` | Shows the last answers and keeps changes without a connection |

### Sign-in

| Key | Default | Meaning |
|---|---|---|
| `SignInPath` | | Path of the sign-in. With a browser, the path of the tokens |
| `SignInRequest` | | Example request |
| `SignInResponse` | | Example response |
| `SignInForm` | `false` | Sends form-urlencoded in place of JSON |
| `AuthType` | `bearer` | How requests show who sends them: `bearer`, `api_key`, `cookie` or `basic` |
| `ApiKeyHeader` | `X-API-Key` | Header of the key, for `api_key` |
| `LogoutPath` | | Request at sign-out. Empty: only the app forgets the session |
| `AccessTokenPath` | detected | Place of the token in the response, such as `data.token` |
| `RefreshTokenPath` | detected | Place of the refresh token |
| `UserPath` | detected | Place of the user |

### New accounts

| Key | Default | Meaning |
|---|---|---|
| `SignUpEnabled` | `false` | Adds a page for new accounts |
| `SignUpPath` | | Path of the request |
| `SignUpRequest` | | Example request |
| `SignUpResponse` | | Example response. With a token, the user is signed in at once |
| `SignUpForm` | `false` | Sends form-urlencoded in place of JSON |

### Refresh

| Key | Default | Meaning |
|---|---|---|
| `TokenMode` | `auto` | `auto` refreshes when there is a `RefreshPath`. `refresh` requires one, `permanent` never refreshes |
| `RefreshPath` | | Path of the refresh |
| `RefreshRequest` | | Example request. Empty: the refresh token under its name in the sign-in. `{}`: the token goes in `Authorization` |
| `RefreshResponse` | | Example response. Empty: like the sign-in |
| `RefreshForm` | `false` | Sends form-urlencoded in place of JSON |

### A code before signing in

| Key | Default | Meaning |
|---|---|---|
| `SendCodePath` | | Path of the request that sends a code |
| `SendCodeRequest` | | Example request. Its fields must also be in `SignInRequest` |

### Sign-in with a browser

| Key | Default | Meaning |
|---|---|---|
| `AuthorizePath` | | Path or address of the sign-in page |
| `ClientId` | | ID of the app at the server |
| `Scope` | `openid profile email offline_access` | What the app asks for |
| `RedirectUri` | made from the app ID | Address to come back to, such as `com.example.my-app://signin` |

## Feature options

For `authgen feature-plan`, `feature-diff` and `feature`. The file has one object, or a list of them that are added together. See [`examples/feature.json`](../examples/feature.json).

| Key | Default | Meaning |
|---|---|---|
| `ProjectDir` | | Folder of the project |
| `FlutterPath` | detected | The program `flutter` |
| `Feature` | | Name of the feature, such as `products` |
| `NewFeature` | `true` | `false` adds to an existing feature |
| `Method` | `GET` | `GET`, `POST`, `PUT`, `PATCH` or `DELETE` |
| `Path` | | Such as `products/{id}` or `products?page=1` |
| `Request` | | Example body |
| `BodyType` | `json` | `json`, `multipart` or `urlencoded` |
| `Response` | | Example response |
| `Page` | `true` | Creates a page |
| `PageTitle` | proposed | Title of the page |
| `ActionName` | proposed | Name of the function, such as `getProducts` |
| `ModelName` | proposed | Name of the model, such as `Product` |
| `DataPath` | detected | Where the data is, such as `data.items`. `.` is the whole response |
| `Optional` | | List of request fields that may stay empty |
| `Choices` | | Values of a filter, such as `{ "sort": ["price", "-price"] }` |
| `Download` | `false` | The answer of a `GET` is a file |
| `Live` | | `sse` or `websocket` for a connection that stays open. `Response` is then one message |

## Related

- [Commands of `authgen`](cli.md#authgen)
- [Flutter Auth Generator](auth-generator.md)
