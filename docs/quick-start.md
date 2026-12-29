# Quick start

You will create an app, connect it to a local backend, and see it refresh its token. You need Flutter, Git and an Android emulator. If `flutter doctor` reports a problem with Android, run [Android SDK Manager](android-sdk-manager.md) first.

## 1. Start a backend

1. Open **Auth Test Servers**.
2. On the **JWT + Refresh Token** card, choose **تشغيل** (Start).
3. Set the token life to **30 ثانية** (30 seconds) and choose **تشغيل السيرفر** (Start server).

The server runs on port 8001. Choose **رابط المحاكي** (Emulator link) to copy the address that the Android emulator needs: `http://10.0.2.2:8001/`.

## 2. Create the app

1. Open **Flutter Auth Generator**.
2. On **المشروع** (Project), enter a name such as `my_shop`, a folder, and the address you copied.
3. On **تسجيل الدخول** (Sign-in), enter the path `auth/login` and paste:

   Request
   ```json
   { "email": "user@example.com", "password": "secret123" }
   ```
   Response
   ```json
   {
     "access_token": "eyJhbGciOi...",
     "refresh_token": "r1",
     "expires_in": 30,
     "user": { "id": 1, "name": "Test User", "email": "user@example.com" }
   }
   ```
4. On **التوكن والجلسة** (Token and session), enter the refresh path `auth/refresh`, with the request `{ "refresh_token": "r1" }` and a response with the two tokens.
5. On **المراجعة والإنشاء** (Review and create), create the project.

The tool runs `flutter analyze` and the tests before it finishes.

## 3. Watch the refresh

```powershell
cd my_shop
flutter run
```

Sign in with `user@example.com` and `secret123`. The card counts down to the end of the token. The app refreshes 10 seconds before the end, or after a `401`, when it sends its next request.

## 4. Add a feature

1. In **Auth Test Servers**, open **الـ APIs الخاصة بي** (My APIs), choose **إضافة API** (Add API), enter `products` and keep the example response.
2. In **Flutter Auth Generator**, open **إضافة ميزة أو API** (Add a feature or API), choose the project folder, name the feature `products`, enter the path `products` and paste the same response.
3. Add it. The tool shows the line that opens the new page:

   ```dart
   context.push(Routes.getProducts);
   ```

Next: switch the endpoint to `500` in the server window and see how the page shows the error.
