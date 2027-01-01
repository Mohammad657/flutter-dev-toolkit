# Quick start

In about ten minutes you will start a backend, make an app that signs in to it, and watch the app renew its token. You need Flutter, Git and an Android emulator. If `flutter doctor` reports a problem with Android, [prepare Android](tutorials/set-up-flutter.md) first.

You do not need an API. The backend in this guide runs on your computer.

## 1. Start a backend

1. Open **Auth Test Servers**.
2. On the card **JWT + Refresh Token**, choose **Start**.
3. Set the token life to **30 seconds** and choose **Start server**.

The server runs on port 8001. Choose **Emulator link** to copy the address that the Android emulator needs: `http://10.0.2.2:8001`.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/servers-dark.webp">
  <img src="images/servers-light.webp" alt="A running server with a token life of 30 seconds, and its requests in the log">
</picture>

## 2. Create the app

1. Open **Flutter Auth Generator**.
2. On **Project**, enter a name such as `my_shop`, choose a folder, and paste the address you copied.
3. On **Sign in**, enter the path `auth/login` and paste this request:

   ```json
   { "email": "user@example.com", "password": "secret123" }
   ```

   and this response:

   ```json
   {
     "access_token": "eyJhbGciOi...",
     "refresh_token": "r1",
     "expires_in": 30,
     "user": { "id": 1, "name": "Test User", "email": "user@example.com" }
   }
   ```

4. On **Token and session**, enter the refresh path `auth/refresh`. The rest is found from the response above.
5. On **Review and create**, choose **Create project**.

The tool runs `flutter analyze` and the tests of the new project before it says that it is ready.

## 3. Watch the refresh

```powershell
cd my_shop
flutter run
```

Sign in with `user@example.com` and `secret123`. The card in the server window counts down to the end of the token. Send a request from the app after that, and the log shows the refresh:

![The token ends, the next request gets a 401, the refresh gives a new token and the request works](images/token-refresh.webp)

An app of the generator renews a JWT 10 seconds before its end, or after a `401`. To see the `401`, choose **Expire tokens** on the card.

## 4. Add a feature

1. In **Auth Test Servers**, open **My APIs**, choose **Add API**, enter `products` and keep the example response.
2. In **Flutter Auth Generator**, open **Add a feature or API**, choose the project folder, name the feature `products`, enter the path `products` and paste the same response.
3. Choose **Show the changes** to see every line, then **Add to the project**.

The start page of the app gets a row that opens the new page. To open it from somewhere else, use the line that the tool shows:

```dart
context.push(Routes.getProducts);
```

Now switch the endpoint to `500` in the server window, and see how the page shows the error and offers another try.

## Next

- Do you have an OpenAPI file or a Postman collection? The [Workspace](workspace.md) does all of this from it.
- [Test a refresh that fails](tutorials/failed-refresh.md), the case that apps get wrong most often
- [What is in the project](generated-project.md)
