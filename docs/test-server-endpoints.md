# Your own endpoints

Add any path to a test server: what it takes, what it answers, how long it waits, and when it answers something else.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/servers-rules-dark.webp">
  <img src="images/servers-rules-light.webp" alt="An endpoint with two conditional answers">
</picture>

## Add an endpoint

In the window, open **My APIs** and choose **Add API**. The list is shared by all servers, and a change works at once, while the app runs.

| Setting | Notes |
|---|---|
| Method and path | `GET`, `POST`, `PUT`, `PATCH` or `DELETE`. Use `products/{id}` for a variable. `products/new` wins over it |
| Request | An example to check against. Missing fields and wrong types get a `422`. Empty accepts everything |
| Status | Each status keeps its own response, so you can switch back and forth |
| Response | Any JSON: an object, a list or nothing |
| Protected | Needs a valid sign-in |
| Delay | Up to 60 seconds, to see loading states |

In a file, the same endpoint is an entry of `Apis`:

```json title="server.json"
{
  "Port": 8001,
  "TokenSeconds": 60,
  "Apis": [
    {
      "Method": "GET",
      "Path": "products?page=1",
      "Responses": { "200": { "data": [{ "id": 1, "title": "Phone", "price": 10.5 }] } }
    },
    {
      "Method": "POST",
      "Path": "products",
      "Request": { "title": "Phone", "price": 10.5 },
      "Status": 201,
      "Responses": { "201": { "message": "Created", "data": { "id": 2, "title": "{{title}}" } } }
    }
  ]
}
```

```powershell
authserver jwt_refresh server.json
```

What follows `?` in the path is only for the documentation of the server. It does not have to be in the request.

## Return what the app sent

`{{name}}` is replaced with a value of the path, the query or the request body:

```json
{ "message": "Created", "data": { "id": "{{id}}", "title": "{{title}}" } }
```

A value inside another is written with dots, such as `{{user.name}}`.

Responses are fixed: a `POST` does not change what the next `GET` returns. For that, use [data that changes](test-server-data.md).

## Switch to an error

Change the status in the list from `200` to `500`, and the next request gets the error. A status of 400 or more is sent for every request, without checking the body first.

## Conditional answers

An endpoint can have `Rules`. The first rule that fits answers, and the request is not checked against the example:

```json
{
  "Method": "GET",
  "Path": "products",
  "Responses": { "200": { "data": [] } },
  "Rules": [
    { "When": ["query.page > 1", "header.X-Role = admin"], "Status": 200, "Response": { "page": "{{page}}" } },
    { "When": "header.X-Role missing", "Status": 403 }
  ]
}
```

All lines of `When` must be true. Each line has three parts:

| Part | Values |
|---|---|
| Where | `query.`, `header.`, `body.` or `path.`, then a name. `body.user.tags.0` reaches nested values |
| Comparison | `=`, `!=`, `>`, `<`, `contains`, `exists`, `missing` |
| Value | Text or a number. `exists` and `missing` have none |

Without `Response`, the saved answer for that status is sent. `DelaySeconds` works here too. In the window, rules are under **Conditional answers**.

## Your own scenarios

A scenario is a list of steps. A step waits for a request that fits `On`, and the next step comes after `Times` requests. Other requests are answered as always.

```json
{
  "TokenSeconds": 300,
  "Scenario": [
    { "On": "GET /products", "Do": "answer", "Status": 429, "Times": 2 },
    { "On": "api", "Do": "delay", "Seconds": 3 }
  ]
}
```

| `On` | Requests |
|---|---|
| `api` | Every path except the ones for signing in |
| `login`, `refresh` | Only these |
| `any` | All |
| `GET /products/{id}` | One route |

| `Do` | What happens |
|---|---|
| `expire` | The access tokens end |
| `revoke` | All tokens end, also the refresh tokens |
| `together` | `Times` requests wait for each other, then all of them get a `401`. From 2 to 20 |
| `answer` | Sends `Status`, with `Response` if there is one |
| `delay` | Waits `Seconds`, then answers as always |
| `timeout` | Waits `Seconds`, then closes without an answer |
| `disconnect` | Closes at once without an answer |

`Scenario` can also be the name of a [ready scenario](auth-test-servers.md#play-a-scenario). In the window, **Scenarios** has the ready ones and your steps, and starts them on a running server.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/servers-scenarios-dark.webp">
  <img src="images/servers-scenarios-light.webp" alt="Ready scenarios. One of them waits for its first step">
</picture>

## Import and export

**Import a contract** makes endpoints from an OpenAPI, Swagger or Postman file, and keeps the ones you have. **Export** writes all paths of the server as a contract. The command for both is [`apicontract`](api-contracts.md).

## Related

- [All keys of the files](server-options.md)
- [Write a mock backend by hand](tutorials/mock-backend.md)
