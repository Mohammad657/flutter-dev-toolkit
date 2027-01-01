# API contracts

Reads the description of an API, makes a local backend or the features of an app from it, and finds out what is different in the real one. It is the command `apicontract`, and a part of the windows of the [servers](auth-test-servers.md), the [generator](add-features.md) and the [workspace](workspace.md).

```mermaid
flowchart LR
    files[OpenAPI, Swagger,<br>Postman] --> read[Reader]
    servers[servers.json] --> read
    read --> mock[mock] --> backend([Test server])
    read --> features[features] --> app([Flutter features])
    read --> convert[convert] --> other([Another format])
    read --> compare[compare, check] --> report([Differences])
```

## What it reads

| Format | Versions |
|---|---|
| OpenAPI | 3.0 and 3.1, as JSON or YAML |
| Swagger | 2, as JSON or YAML |
| Postman | Collections 2.0 and 2.1 |
| Auth Test Servers | [Project files](server-options.md#a-project-file) |

```powershell
apicontract show examples/shop-api.yaml
```

```text
Shop 1.0.0   http://localhost:8001
Sign-in: bearer

  POST   /auth/login                              200   object
* GET    /products                                200   object
* POST   /products                                201   OneProduct
* GET    /products/{id}                           200   OneProduct
...
12 requests. The sign * means that a sign-in is needed.
```

Parts that are not understood are listed with `!`. They are never left out in silence.

## From a contract to a backend

```powershell
apicontract mock shop.yaml --project servers.json --data
authserver --project servers.json
```

`mock` makes one endpoint for each request, with an answer for every status in the contract. Examples in the contract are used, and other values fit their type. A `POST` must have the required fields, or it gets a `422`.

| Option | Meaning |
|---|---|
| `--data` | Lists become [data that really changes](test-server-data.md) |
| `--kind jwt_refresh` | Sets the kind of sign-in. Without it, it is chosen from the contract |
| `--replace` | Takes the new endpoints in place of yours, and keeps your conditional answers |

If you import again, endpoints that exist stay as you changed them.

## From a contract to an app

```powershell
apicontract features shop.yaml --app my_shop --out features.json
authgen feature features.json
```

The app must come from the generator, or have the same structure. See [add features](add-features.md#many-requests-from-a-contract).

## Convert

```powershell
apicontract convert shop.yaml --to postman --out shop.postman.json
apicontract convert servers.json --to openapi --out mock.json
```

The formats are `openapi` (3.0.3), `swagger` (2.0) and `postman` (2.1). An existing file is never overwritten. Tokens are not written, only the names of variables such as `{{token}}`.

> [!NOTE]
> A Postman collection has examples and no types. Names of shared types are lost on the way there, and a filter without an example becomes text.

## Compare two contracts

```powershell
apicontract compare servers.json https://api.example.com/openapi.json
```

`✕` marks a difference that can break an app made for the first contract: a missing request or field, another type, a value that may now be `null`, or a field that is now required. `·` marks the others.

## Compare with a running backend

```powershell
$env:SHOP_TOKEN = "..."
apicontract check shop.yaml --url https://api.example.com --token-env SHOP_TOKEN
```

This sends requests and compares the answers. Only `GET` is sent.

| Option | Meaning |
|---|---|
| `--token-env NAME` | The variable with a Bearer token |
| `--api-key-env X-API-Key=NAME` | A header, and the variable with its value |
| `--changes` | Also sends `POST`, `PUT`, `PATCH` and `DELETE` |

> [!WARNING]
> `--changes` can change real data. Use it only with a test system.

The token is sent only to the address that you give. Redirects are not followed, because they could take it to another server.

| Exit code | Meaning |
|---|---|
| 0 | No difference that breaks an app |
| 1 | It could not be done, or the backend did not answer |
| 2 | Wrong usage |
| 3 | Differences that can break an app, or the backend asks for a sign-in |

## Limits

- OpenAPI has no word for a WebSocket. Mark such a `GET` with `x-websocket: true`. `text/event-stream` is read as Server-Sent Events. `check` does not try either of them.
- References to other files, webhooks, callbacks, scripts of Postman, and content that is neither JSON nor a form are not read.
- Of `oneOf` and `anyOf`, only the first choice is used.
- Limits such as `minLength` or `pattern` are not read or written.
- `check` can open the page of an item only when its list gives an `id`, or when the contract has an example. It does not upload files.

## Related

- [Import an OpenAPI file](tutorials/import-openapi.md) and [a Postman collection](tutorials/import-postman.md), step by step
- [All commands of `apicontract`](cli.md#apicontract)
