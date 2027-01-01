# Connect the app to a test server

Let a generated app sign in to a backend that runs on your computer.

| | |
|---|---|
| **Goal** | The app on an emulator, signed in, with every request in the terminal |
| **You need** | The app of [the last tutorial](generate-an-app.md), and an Android emulator |
| **Difficulty** | Easy |

## 1. Start the server

```powershell
authserver jwt_refresh
```

```text
http://localhost:8001/
  http://localhost:8001/swagger  Swagger
  http://localhost:8001/scalar  Scalar
  POST /auth/login  Sign in
  POST /auth/register  Create account
  POST /auth/refresh  Refresh the token
  POST /auth/logout  Sign out
  GET /me  User details (protected)
  Any other path is protected and answers with 200 if the sign-in is valid. How it is sent: Authorization: Bearer <access_token>
```

Leave this terminal open.

## 2. Try it without the app

In a second terminal:

```powershell
$body = '{"email":"user@example.com","password":"secret123"}'
$answer = Invoke-RestMethod http://localhost:8001/auth/login -Method Post -ContentType application/json -Body $body
Invoke-RestMethod http://localhost:8001/me -Headers @{ Authorization = "Bearer $($answer.access_token)" }
```

```text
id name      email
-- ----      -----
 1 Test User user@example.com
```

## 3. Run the app

```powershell
cd my_shop
flutter run
```

Sign in with `user@example.com` and `secret123`.

| App runs on | Address of the server |
|---|---|
| Android emulator | `http://10.0.2.2:8001/`, as in `project.json` |
| Windows or a browser on this computer | `http://localhost:8001/` |
| A real phone | `http://<address of your computer>:8001/`, and start the server with `--lan` |

You do not have to make the app again for another address:

```powershell
flutter run --dart-define=API_BASE_URL=http://localhost:8001/
```

## Check the result

The first terminal shows the sign-in:

```text
New token, expires at 01:24:05
POST /auth/login -> 200
```

Close the app and open it again. It is still signed in, because the tokens are in the secure storage.

## If something goes wrong

| You see | Do this |
|---|---|
| Could not connect | The emulator needs `10.0.2.2` and not `localhost`. Is the server still running? |
| Wrong sign-in details | Use the values of the example request. A new account works too, until the server stops |
| The port is in use | Start with a file that has `{ "Port": 8011 }`, and use this port in the app |
| The phone does not reach the computer | Same Wi-Fi? Allow the program when Windows Firewall asks |

## Related

- [Auth Test Servers](../auth-test-servers.md)
- Next: [test an expired access token](expired-tokens.md)
