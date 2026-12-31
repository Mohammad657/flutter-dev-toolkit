# Shop

A whole app that [Flutter Auth Generator](../../docs/auth-generator.md) made from [`shop-api.yaml`](../shop-api.yaml). Only the home page was written by hand. It works offline and has the flavors `dev` and `prod`.

Sign in, search and filter products, add, edit and delete them, send a photo, download an invoice, watch new orders, and chat.

## Run it

Build the programs once with `test-net.ps1`, then start the test server in one terminal:

```powershell
artifacts\bin\authserver\release\authserver.exe --project examples\shop_app\server.json
```

Start the app in another one, on an Android emulator:

```powershell
cd examples\shop_app
flutter run --flavor dev
```

Sign in with `user@example.com` and `secret123`. The emulator reaches your computer as `10.0.2.2`. A phone needs the address of your computer, and a server that was started with `--lan`:

```powershell
flutter run --flavor dev --dart-define=API_BASE_URL=http://192.168.1.5:8001/
```

## Tests

`flutter test` needs no server. The two tests in `test/journey` use the app like a person, against the real test server, and are skipped without its address:

```powershell
flutter test test/journey/shop_test.dart --dart-define=API_BASE_URL=http://127.0.0.1:8001/
flutter test test/journey/offline_test.dart --dart-define=API_BASE_URL=http://127.0.0.1:8001/
```

They run without a screen. This one signs in, adds a product and chats on an Android emulator, with the test server running:

```powershell
flutter test integration_test/app_test.dart -d emulator-5554 --flavor dev
```

It passed on an emulator with Android 37. The app has not been tried on a real phone.

## Make it again

```powershell
apicontract features examples/shop-api.yaml --app shop_app --out features.json
authgen feature-diff features.json
authgen feature features.json
```
