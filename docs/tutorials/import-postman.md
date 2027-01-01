# Import a Postman collection

Use a Postman collection as a contract: as a backend, and as an OpenAPI file for other tools.

| | |
|---|---|
| **Goal** | A test server and an OpenAPI file from a collection |
| **You need** | [The toolkit](../installation.md), and a collection. This tutorial uses [`examples/shop.postman.json`](../../examples/shop.postman.json) |
| **Difficulty** | Easy |

## 1. Export your collection

In Postman, open the menu of the collection, choose **Export** and the format **Collection v2.1**.

Save an example response for each request first. It is the only place where a collection says what an answer looks like. A request without one gives a warning:

```text
! Postman has no saved answer for this request: GET /products
```

> [!IMPORTANT]
> Look into the exported file before you share it. Postman can write real tokens and passwords into it.

## 2. Look at it

```powershell
apicontract show shop.postman.json
```

The list has the same twelve requests as the [OpenAPI file](import-openapi.md) that this collection was made from. The types have no names, because Postman has none.

## 3. Make the server

```powershell
apicontract mock shop.postman.json --project servers.json --data
authserver --project servers.json
```

Folders of the collection become the names of features later. Variables such as `{{baseUrl}}` are filled with the values in the collection.

## 4. Write an OpenAPI file

```powershell
apicontract convert shop.postman.json --to openapi --out shop-from-postman.json
```

An existing file is never overwritten.

## Check the result

Compare the collection with the original contract:

```powershell
apicontract compare shop-api.yaml shop.postman.json
```

```text
GET /products
  ✕ query.price_gte: number / string

Differences that can break an app: 1
```

This is what a collection cannot keep: the filter had no example, so its type is lost. Give it a value in Postman, such as `5`, and the difference is gone.

## If something goes wrong

| You see | Do this |
|---|---|
| Every value is text | The examples in Postman are empty. Save real responses |
| `Not supported: scripts` | Scripts are not read. Requests still work |
| A field with `{{id}}` is `null` | Give the variable a value in the collection |

## Related

- [API contracts](../api-contracts.md)
- [Write a mock backend by hand](mock-backend.md)
