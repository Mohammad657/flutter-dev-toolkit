# Data, roles and live messages

Lists that requests really change, users who may do different things, and connections that stay open.

## Data that really changes

```json title="servers.json"
{
  "Version": 1,
  "Servers": [{ "Kind": "jwt_refresh" }],
  "DataFile": "shop.db",
  "Collections": [
    {
      "Path": "products",
      "Request": { "title": "x", "price": 1.5 },
      "Seed": [{ "id": 1, "title": "Pen", "price": 2.5 }]
    }
  ]
}
```

```powershell
authserver --project servers.json
```

`GET`, `POST`, `PUT`, `PATCH` and `DELETE` work on `/products` and `/products/{id}`: what `POST` adds is in the next `GET`. `Request` is an example whose fields are required.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/servers-data-dark.webp">
  <img src="images/servers-data-light.webp" alt="The path, the first items and the required fields of a list">
</picture>

### Search, filter and order

| In the address | Meaning |
|---|---|
| `?title=Pen`, `?id=1,5` | The field has this value, or one of these |
| `?price_gte=5`, `_lte`, `_gt`, `_lt`, `_ne`, `_like` | Compare |
| `?q=blue pen` | Items with all these words |
| `?sort=-price,title` | Order, `-` from high to low |
| `?page=2&limit=10` | One page. The answer has `total` and `pages` |

A page has 20 items without `limit`, and at most 1000.

### The shape of the answer

A list answer is `{ "data": [...], "total": 3 }`. `Wrap` sets the name of the list and `WrapItem` the one for a single item. With an empty text there is nothing around it, and the number is in the header `X-Total-Count`.

`"Cursor": "cursor", "Next": "meta.next_cursor"` gives a cursor in place of page numbers. The cursor is the ID of the last item, and `null` after the last part.

### Keep the data

With `DataFile`, the items stay in an SQLite file after a restart. Without it, they are gone when the server stops. `POST /_test/reset` or `authserver --reset` brings back the first items.

Your own [endpoints](test-server-endpoints.md) win over data on the same path, so you can still try an error.

`apicontract mock shop.yaml --project servers.json --data` makes all of this from a contract.

## Users and roles

```json
{
  "Roles": { "admin": ["*"], "editor": ["products:*"], "viewer": ["products:read"] },
  "DefaultRoles": ["viewer"],
  "Users": [
    { "Login": "admin@example.com", "Password": "secret123", "Roles": ["admin"], "Values": { "name": "Adam" } }
  ]
}
```

These keys go into the same file. Data needs `products:read`, `products:create`, `products:update` or `products:delete`. An endpoint of yours can name a `Permission`. Without it the answer is `403`.

The example account and new accounts get `DefaultRoles`. The roles are in `GET /me` and in the token. Without `Roles`, everybody who signed in may do everything.

## WebSocket and Server-Sent Events

```json
{
  "Live": [
    { "Path": "events", "Changes": "products", "Messages": [{ "After": 1, "Event": "hello", "Data": { "text": "Hi" } }] },
    { "Path": "chat", "Chat": true }
  ]
}
```

The same path works both ways: `ws://localhost:8001/events` is a WebSocket, and a normal `GET` is Server-Sent Events. The token goes in `Authorization`, or in `?access_token=` where a browser cannot send a header. `"Protected": false` turns it off.

| Key | Meaning |
|---|---|
| `Messages` | What each new client gets. `After` is the wait in seconds. `"Repeat": true` starts again after the last one |
| `Changes` | Lists from `Collections`. Each change is sent as `products.created`, `products.updated` or `products.deleted` |
| `Chat` | What one WebSocket client writes goes to all of them |

### Send a message, or break the connection

```bash
curl -X POST http://localhost:8001/_test/push -H "Content-Type: application/json" \
  -d '{"path":"events","event":"order","data":{"id":7}}'
curl -X POST http://localhost:8001/_test/close
```

`push` sends a message to everybody now. `close` breaks every connection, to see whether the app connects again. With Server-Sent Events, a client that comes back with `Last-Event-ID` gets the pushed messages it missed.

A WebSocket gets `{ "event": ..., "data": ... }`, or only the data when there is no event name. Messages are text, up to 1 MB.

> [!NOTE]
> The paths under `/_test/` need no sign-in. They exist only when the server has data or live connections.

## Related

- [All keys of the files](server-options.md)
- [`examples/servers-project.json`](../examples/servers-project.json) has data, a live connection and rules together
