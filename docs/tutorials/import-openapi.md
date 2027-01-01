# Import an OpenAPI file

Turn an OpenAPI file into a backend that you can sign in to, with lists that really change.

| | |
|---|---|
| **Goal** | A test server with every request of the contract |
| **You need** | [The toolkit](../installation.md), and a contract. This tutorial uses [`examples/shop-api.yaml`](../../examples/shop-api.yaml) |
| **Difficulty** | Easy |

## 1. Look at the contract

```powershell
apicontract show shop-api.yaml
```

```text
Shop 1.0.0   http://localhost:8001
Sign-in: bearer

  POST   /auth/login                              200   object
* GET    /products                                200   object
* POST   /products                                201   OneProduct
* GET    /products/{id}                           200   OneProduct
* PUT    /products/{id}                           200   OneProduct
* DELETE /products/{id}                           204
* GET    /orders                                  200   object
* POST   /orders                                  201   object
* POST   /products/{id}/photo                     200   object
* GET    /orders/{id}/invoice                     200
* GET    /order-events                            200   Order
* GET    /chat                                    200

12 requests. The sign * means that a sign-in is needed.
```

Lines that begin with `!` name parts that were not understood. Read them before you go on.

## 2. Make the server

```powershell
apicontract mock shop-api.yaml --project servers.json --data
```

```text
servers.json
  New: 6, replaced: 0, kept: 0

authserver --project "servers.json"
```

Twelve requests became six entries, because `--data` makes one list for all requests of `/products`, and one for `/orders`.

## 3. Start it

```powershell
authserver --project servers.json
```

This contract has no refresh, so the kind is `jwt` and the port is 8002.

## Check the result

In a second terminal:

```powershell
$body = '{"email":"user@example.com","password":"secret123"}'
$token = (Invoke-RestMethod http://localhost:8002/auth/login -Method Post -ContentType application/json -Body $body).token
$me = @{ Authorization = "Bearer $token" }
Invoke-RestMethod http://localhost:8002/products -Method Post -Headers $me -ContentType application/json -Body '{"title":"Lamp","price":19}'
(Invoke-RestMethod "http://localhost:8002/products?q=lamp" -Headers $me).total
```

The last line prints `1`: the product that you added is in the list. The page `http://localhost:8002/swagger` shows all requests.

## When the contract changes

Run the same `mock` command again. New requests are added, and the ones you changed stay. `--replace` takes the new ones.

## If something goes wrong

| You see | Do this |
|---|---|
| The format is not known | The file must have `openapi`, `swagger`, or `info` and `item` at the top |
| A reference outside of the file | Put all parts into one file first. Tools such as `redocly bundle` do that |
| A `POST` gets a `422` | The required fields of the contract are missing in your request |
| The wrong kind of sign-in | Delete `servers.json` and run `mock` with `--kind jwt_refresh` |

## Related

- [API contracts](../api-contracts.md)
- [Data, roles and live messages](../test-server-data.md)
- Next: [make features from a contract](features-from-a-contract.md)
