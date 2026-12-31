# API contracts

`apicontract` reads the description of an API, makes a local backend from it, and finds out what is different in the real one. It is a terminal program in the [new package](https://github.com/Mohammad657/flutter-dev-toolkit/releases/latest).

It reads OpenAPI 3.0 and 3.1, Swagger 2 (JSON or YAML), Postman 2 collections, and the project files of [Auth Test Servers](auth-test-servers.md).

## From a contract to a backend

```powershell
apicontract show shop.yaml
apicontract mock shop.yaml --project servers.json
authserver --project servers.json
```

`mock` makes one endpoint for each request, with an answer for every status in the contract. Examples in the contract are used, and other values fit their type. A `POST` must have the required fields, or it gets a `422`. The kind of sign-in is chosen from the contract. `--kind jwt_refresh` sets it.

If you import again, endpoints that exist stay as you changed them. `--replace` takes the new ones and keeps your conditional answers.

## Convert

```powershell
apicontract convert shop.yaml --to postman --out shop.postman.json
apicontract convert servers.json --to openapi --out mock.json
```

The formats are `openapi` (3.0.3), `swagger` (2.0) and `postman` (2.1). An existing file is never overwritten. Tokens are not written, only the names of variables such as `{{token}}`.

## Compare with the real backend

```powershell
apicontract compare servers.json https://api.example.com/openapi.json
```

`✕` marks a difference that can break an app made for the first contract: a missing request or field, another type, a value that may now be `null`, or a field that is now required. `·` marks the others.

`check` sends requests to a backend that runs and compares the answers:

```powershell
$env:SHOP_TOKEN = "..."
apicontract check shop.yaml --url https://api.example.com --token-env SHOP_TOKEN
```

Only `GET` requests are sent. `--changes` also sends `POST`, `PUT`, `PATCH` and `DELETE`, which can change real data, so use it only with a test system. The token is read from a variable and is sent only to the address that you give.

| Exit code | Meaning |
|---|---|
| 0 | No difference that breaks an app |
| 1 | It could not be done |
| 2 | Wrong usage |
| 3 | Differences that can break an app |

## Limits

- OpenAPI has no word for a WebSocket. Mark such a `GET` with `x-websocket: true`. `text/event-stream` is read as Server-Sent Events. `check` does not try either of them.
- What is not understood is listed with `!`: references to other files, webhooks, callbacks, scripts of Postman, and content that is neither JSON nor a form.
- Of `oneOf` and `anyOf`, only the first choice is used.
- Limits such as `minLength` or `pattern` are not read or written.
- `check` can open the page of an item only when its list gives an `id`, or when the contract has an example.
