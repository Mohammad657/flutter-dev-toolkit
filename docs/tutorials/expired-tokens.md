# Test an expired access token

See what the app does when its access token ends, alone and with several requests at once.

| | |
|---|---|
| **Goal** | Proof that the app refreshes once and repeats every request |
| **You need** | An app that is [connected to a test server](connect-a-test-server.md) |
| **Difficulty** | Medium |

## 1. A token that ends in time

Save this as `server.json`:

```json title="server.json"
{ "Port": 8001, "TokenSeconds": 30 }
```

```powershell
authserver jwt_refresh server.json
```

Sign in with the app and wait. An app of the generator refreshes a JWT 10 seconds before its end, with the next request:

```text
POST /auth/refresh -> 200
GET /me -> 200
```

There is no `401`, and the user notices nothing.

## 2. A token that ends too early

Real servers also end tokens before their time. The scenario `token_expires` does this with the next request:

```powershell
authserver jwt_refresh --scenario token_expires
```

Sign in, then do anything in the app that sends a request:

```text
Scenario: expire  GET /me  (the scenario has ended)
GET /me -> 401  Token expired
POST /auth/refresh -> 200
GET /me -> 200
```

In the window, **Expire tokens** on the card does the same at any time.

## 3. Several requests at once

This is the case that goes wrong most often: three pages load together, all get a `401`, and each one refreshes. The second refresh uses an old refresh token, and the user is signed out.

```powershell
authserver jwt_refresh --scenario parallel
```

The server holds three requests until all of them are there, then answers all with `401`. Open a page of your app that sends three requests, or send them from a test with `Future.wait`.

A good app gives this:

```text
Scenario: together  GET /me  (the scenario has ended)
GET /me -> 401  Token expired
GET /orders -> 401  Token expired
GET /products -> 401  Token expired
Scenario: one refresh arrived.
POST /auth/refresh -> 200
```

An app without a shared refresh gives this:

```text
Scenario: more than one refresh arrived. Number: 2. The app must share one refresh.
POST /auth/refresh -> 401  Refresh token was already used
```

## Check the result

Generated apps have this case as a test that needs no server:

```powershell
flutter test test/core/network/dio_interceptor_test.dart
```

It has a test with the name `parallel 401 responses cause one refresh`.

## If something goes wrong

| You see | Do this |
|---|---|
| A refresh before every request | The token life is below 20 seconds. Use 30 or more |
| `Scenario: not enough parallel requests arrived within 10 seconds.` | The app sent fewer than three requests together |
| The scenario does nothing | It waits for a request that is not for signing in. Open a page that loads data |

## Related

- [The token refresh of a generated app](../generated-project.md#the-token-refresh)
- Next: [test a refresh that fails](failed-refresh.md)
