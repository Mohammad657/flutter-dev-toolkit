# Make features from a contract

Add pages, models, requests and tests for every request of a contract to an app, and see each line before it is written.

| | |
|---|---|
| **Goal** | Products and orders in the app, connected to each other |
| **You need** | The app of [generate an app](generate-an-app.md), committed to Git, and [`examples/shop-api.yaml`](../../examples/shop-api.yaml) |
| **Difficulty** | Medium |

## 1. Choose the requests

```powershell
apicontract features shop-api.yaml --app my_shop --out features.json --only products,orders
```

The output lists every request by feature. `+` will be added. `-` will not, with the reason, for example because the app has it already. The file `features.json` has everything that was found. You can change names and titles in it.

## 2. Look at the changes

```powershell
authgen feature-diff features.json
```

The output has the form of `git diff`. Nothing is written yet. A part of the router:

```diff
 abstract final class Routes {
   static const splash = '/splash';
   static const signIn = '/sign-in';
   static const home = '/';
+  static const getProducts = '/products/get-products';
+  static const createProduct = '/products/create-product';
```

`authgen feature-plan features.json` gives a summary in words.

## 3. Write them

```powershell
authgen feature features.json
```

The tool writes the files, adds packages if a request needs one, formats the code, and runs `flutter analyze` and the new tests:

```text
✓ flutter analyze has no issues
✓ The request test passed
```

It then prints the line that opens each new page.

## 4. Open a page

The home page has a row for each page that needs no value, such as the lists. To open a page from somewhere else, use its line:

```dart
context.push(Routes.getProducts);
```

The list opens the details, the details have buttons to edit and delete, and the list has one for a new product. These connections come from the paths in the contract.

## Check the result

Start the backend from [the same contract](import-openapi.md), and run the app with its address:

```powershell
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:8002/
```

> [!NOTE]
> The app of the earlier tutorial expects `access_token` and a refresh. The contract of the shop gives a server of the kind `jwt`, which has neither. Make the server with `--kind jwt_refresh` for this app, or let the [Workspace](../workspace.md) make a pair that fits.

## Take it back

```powershell
authgen feature-undo my_shop
```

Every file is as it was before. If you edited one of them, the tool names it and stops.

## If something goes wrong

| You see | Do this |
|---|---|
| The contract does not describe the answer as JSON | Add an example or a schema for the `200` of this request |
| A model exists with other fields | Two requests give the same name to different things. Set `ModelName` in `features.json` |
| The structure of the project is different | The app was made another way. See `authgen check my_shop` |

## Related

- [Add features to an app](../add-features.md)
- [Feature options](../generator-options.md#feature-options)
