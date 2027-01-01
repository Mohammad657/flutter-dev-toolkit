# Test a refresh that fails

A refresh can fail in two ways, and they need opposite reactions. If the server refuses it, the session is over. If only the network is gone, the user must stay signed in.

| | |
|---|---|
| **Goal** | Proof that the app can tell both cases apart |
| **You need** | An app that is [connected to a test server](connect-a-test-server.md) |
| **Difficulty** | Medium |

## 1. The server refuses

```powershell
authserver jwt_refresh --scenario refresh_fails
```

Sign in, then do something that sends a request:

```text
Scenario: expire  GET /me
GET /me -> 401  Token expired
Scenario: revoke  POST /auth/refresh  (the scenario has ended)
POST /auth/refresh -> 401  Invalid refresh token
```

**The app must** go to the sign-in page, once. Sign in again: the scenario has ended, and everything works.

Look for these mistakes: the page stays and shows an error for ever, the app asks for a refresh again and again, or the old data is still visible.

## 2. The network breaks

Stop the server, and start it with the other scenario:

```powershell
authserver jwt_refresh --scenario refresh_offline
```

Sign in, and send a request:

```text
Scenario: expire  GET /me
GET /me -> 401  Token expired
Scenario: disconnect  POST /auth/refresh  (the scenario has ended)
POST /auth/refresh -> the connection was closed without an answer
```

**The app must** show an error and keep the user signed in. Try again in the app: this time the refresh works.

## 3. Both in one test

Your own scenario can play both, one after the other:

```json title="server.json"
{
  "Port": 8001,
  "Scenario": [
    { "On": "api", "Do": "expire" },
    { "On": "refresh", "Do": "disconnect" },
    { "On": "api", "Do": "expire", "Times": 1 },
    { "On": "refresh", "Do": "revoke" }
  ]
}
```

```powershell
authserver jwt_refresh server.json
```

## Check the result

Generated apps have both cases as tests:

```powershell
flutter test test/core/network/dio_interceptor_test.dart
```

Look for `a rejected refresh ends the session` and `a network error during refresh keeps the session`.

## If something goes wrong

| You see | Do this |
|---|---|
| The user is signed out in part 2 | The app ends the session on every error. End it only for `400`, `401` and `403` |
| The scenario needs a token that ends | You started a kind without a refresh. Use `jwt_refresh`, `oauth2` or `otp` |
| Nothing happens in the app | It has no request on this page. Pull to refresh, or open a list |

## Related

- [Your own scenarios](../test-server-endpoints.md#your-own-scenarios)
- [The token refresh of a generated app](../generated-project.md#the-token-refresh)
