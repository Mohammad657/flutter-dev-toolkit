# Write a mock backend by hand

There is no contract yet, and the app cannot wait. Write a backend with data, a rule, a slow answer and roles in one file.

| | |
|---|---|
| **Goal** | A backend for an app of notes, in one file that you can keep in Git |
| **You need** | [The toolkit](../installation.md) |
| **Difficulty** | Medium |

## 1. The server and its data

The whole file is [`examples/mock-backend.json`](../../examples/mock-backend.json). It begins with one server and one list:

```json title="mock-backend.json"
{
  "Version": 1,
  "Servers": [{ "Kind": "jwt_refresh", "Port": 8001, "TokenSeconds": 60 }],
  "Collections": [
    {
      "Path": "notes",
      "Request": { "text": "Buy milk" },
      "Seed": [
        { "id": 1, "text": "First note", "done": false },
        { "id": 2, "text": "Second note", "done": true }
      ]
    }
  ]
}
```

`Request` is an example of a new note, so `text` is required.

## 2. A path with a rule

Paths that are no list go into `Apis`. This coupon works, unless its code is `EXPIRED`:

```json
{
  "Method": "GET",
  "Path": "coupons/{code}",
  "Responses": { "200": { "code": "{{code}}", "discount": 10 } },
  "Rules": [
    { "When": "path.code = EXPIRED", "Status": 422, "Response": { "message": "The coupon {{code}} has expired" } }
  ]
}
```

## 3. A slow page for administrators

```json
{
  "Method": "GET",
  "Path": "reports",
  "Permission": "reports:read",
  "DelaySeconds": 2,
  "Responses": { "200": { "total": 12 } }
}
```

Roles say who has the permission. They are beside `Servers`:

```json
{
  "Roles": { "admin": ["*"], "member": ["notes:*"] },
  "DefaultRoles": ["member"],
  "Users": [
    { "Login": "admin@example.com", "Password": "secret123", "Roles": ["admin"], "Values": { "name": "Adam" } }
  ]
}
```

## 4. Start it

```powershell
authserver --project mock-backend.json
```

## Check the result

```powershell
function SignIn($email) { (Invoke-RestMethod http://localhost:8001/auth/login -Method Post -ContentType application/json -Body "{`"email`":`"$email`",`"password`":`"secret123`"}").access_token }
$me = @{ Authorization = "Bearer $(SignIn user@example.com)" }
Invoke-RestMethod http://localhost:8001/notes -Method Post -Headers $me -ContentType application/json -Body '{"text":"Third note"}'
Invoke-RestMethod "http://localhost:8001/notes?done=true" -Headers $me
```

These are the answers, with the status in front:

| Request | Answer |
|---|---|
| `GET /notes` | `200`, two notes and `"total":2` |
| `POST /notes` with `{"text":"Third note"}` | `201`, with `"id":3` |
| `POST /notes` with `{}` | `422`, `"text":["This field is required"]` |
| `GET /notes?done=true` | `200`, one note |
| `GET /coupons/SPRING` | `200`, `{"code":"SPRING","discount":10}` |
| `GET /coupons/EXPIRED` | `422`, `The coupon EXPIRED has expired` |
| `GET /reports` as `user@example.com` | `403`, `Missing permission: reports:read` |
| `GET /reports` as `admin@example.com` | `200` after two seconds |

## Next steps

- `"DataFile": "notes.db"` keeps the notes after a restart.
- `"Live": [{ "Path": "events", "Changes": "notes" }]` sends every change to the app.
- `apicontract convert mock-backend.json --to openapi --out notes-api.json` makes a first contract for the backend team.

## If something goes wrong

| You see | Do this |
|---|---|
| Unknown key in the project file | A name is misspelled. Upper and lower case count |
| `405 Use GET or POST` | `PUT`, `PATCH` and `DELETE` need an ID, such as `/notes/1` |
| Changes are gone after a restart | That is normal without `DataFile` |

## Related

- [Your own endpoints](../test-server-endpoints.md) and [data](../test-server-data.md)
- [All keys](../server-options.md)
