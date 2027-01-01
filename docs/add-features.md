# Add features to an app

The generator writes a feature from one example, or a whole set of them from an API contract. It works on projects that it created, and on others with the same structure.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/generator-contract-dark.webp">
  <img src="images/generator-contract-light.webp" alt="Requests of a contract, chosen for an app">
</picture>

## One request

Open **Add a feature or API** and choose the project. Choose a new or an existing feature, then enter the method, the path and an example response.

| Path | Meaning |
|---|---|
| `products/{id}` | The call has an `id` parameter |
| `products?page=1` | An optional `page` with the default `1` |
| `products?cursor=` | Loads more with the next cursor of the answer, such as `meta.next_cursor`. `starting_after` and similar names use the ID of the last item |

Request bodies can be JSON, form-urlencoded or multipart. In a multipart request, the value `"@file"` is a file that the user chooses.

The tool writes the entity, model, data source, repository, use case, state, page and a test, and connects them in the router and the injection. It then formats, analyzes and tests the new code.

In the terminal, with [`examples/feature.json`](../examples/feature.json):

```powershell
authgen feature-plan feature.json    # what would be added
authgen feature-diff feature.json    # every changed line, like git diff
authgen feature feature.json         # writes and checks it
```

<!-- demo: model -->

## How types are found

| In the example | In Dart |
|---|---|
| `1`, `10.5`, `true`, `"text"` | `int`, `double`, `bool`, `String` |
| `1` in one item and `10.5` in another | `double` |
| `"2026-01-15"` or `"2026-01-15T10:30:00Z"` | `DateTime` |
| An object | A class of its own, named after its parent: `ProductCategory` |
| A list of objects | `List<OrderLine>`. All items are read, so a field that only one of them has is found |
| `null` in every item | `String?`, and the summary says so |

Every field can be `null`, and the readers accept a number that was sent as text. A field that is missing does not crash the app.

The data is looked for in `data`, `items`, `results` and similar names. If the tool chose another place, set **Data path** (`DataPath`) to `data.items`, or to `.` for the whole response.

## Kinds of pages

| Request | Page |
|---|---|
| `GET` of a list | A list with loading, error and another try |
| `GET` of a list with `page`, `limit`, `q`, `sort` or a cursor | Loads more while scrolling, with a search field and a sheet of filters |
| `GET` of one item | A page of details |
| `POST`, `PUT`, `PATCH` | A form with validation |
| `DELETE` | A button that asks first |
| `GET` with `Live`: `sse` or `websocket` | Messages that arrive by themselves. The app connects again with the same session |
| `GET` with `Download` | Saves a file, with its progress |

Live messages and downloads do not work in a browser.

## Many requests from a contract

Choose **From an API contract** and open an OpenAPI, Swagger or Postman file. Requests that the app has already, and those for signing in, are not offered. Requests that belong together are connected:

| In the contract | In the app |
|---|---|
| `GET /products` and `GET /products/{id}` | The list opens an item |
| `POST /products` | A button for a new item. The list loads again after it |
| `PUT` or `PATCH /products/{id}` | An edit button. The form starts with the values of the item |
| `DELETE /products/{id}` | A delete button that asks first |
| A `multipart` body with a `binary` field | A button that chooses a file, and the progress of the upload |
| An answer that is a PDF, an image or another file | A page that saves the file |
| An answer that is `text/event-stream`, or `x-websocket: true` | A page with live messages |

The same in the terminal, with [`examples/shop-api.yaml`](../examples/shop-api.yaml):

```powershell
apicontract features examples/shop-api.yaml --app my_shop --out features.json
authgen feature-diff features.json
authgen feature features.json
```

`--only products,orders` takes only these features.

## See it before it is written

**Show the changes** lists every file with its new and removed lines. Nothing is on the disk before you choose **Add to the project**. A file that changed in the meantime stops the addition.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/generator-diff-dark.webp">
  <img src="images/generator-diff-light.webp" alt="New lines of the router, before they are written">
</picture>

## Take it back

**Undo the addition** restores every file, also after the tool was closed. The last 30 additions of a project are kept. A file that you edited since then stops the undo. In the terminal, `--force` also throws away your edits in those files:

```powershell
authgen feature-undo my_shop
```

## A project that was made another way

```powershell
authgen check my_old_app
```

This lists what the added code needs, and whether the project has it: the packages, `lib/app/router.dart` with a `Routes` class, `lib/app/injection.dart` with `getIt`, `lib/core/error/result.dart` with `Ok` and `Err`, and others. The exit code is `0` when all of it is there. If something is missing, nothing is written.

## Related

- [All options of a feature](generator-options.md#feature-options)
- [Make features from a contract](tutorials/features-from-a-contract.md), step by step
