# CI, Docker and coding agents

The commands work without a window, without questions and with [exit codes](cli.md#rules-for-all-of-them) that a script can use.

## In a script

- Set `FDT_LANG=en`, so that messages do not depend on the computer.
- A command that needs an answer does not wait for one: it changes nothing, or ends with `3` and says what to do.
- Read exit codes, or `projectdoctor --json`. Texts can change with a version.

```powershell
$env:FDT_LANG = 'en'
projectdoctor my_shop --offline --json | Out-File doctor.json -Encoding utf8
if ($LASTEXITCODE -eq 3) { Write-Error 'The project does not fit this computer'; exit 1 }
```

The JSON has `result`, the tools that were found, and `items`. Each item has `id`, `status`, `current`, `required`, `reasons`, `fixes`, `commands` and `source`. `id` and `status` do not depend on the language.

## Docker

The test servers have a `Dockerfile` in the root of the repository. No image is published, so build it yourself:

```bash
git clone https://github.com/Mohammad657/flutter-dev-toolkit.git
cd flutter-dev-toolkit
docker build -t auth-test-servers .
docker run --rm -p 127.0.0.1:8001:8001 auth-test-servers jwt_refresh
```

With a project file of your own:

```bash
docker run --rm -p 127.0.0.1:8001:8001 -v "$PWD/servers.json:/servers.json:ro" auth-test-servers --project /servers.json
```

The program does not run as root. Inside the container the server listens on every address, so write `127.0.0.1:` in `-p` to keep it on your computer.

## GitHub Actions

This job starts the server and lets a Flutter test use it. The first three steps are the ones that this repository runs for its own image:

```yaml title=".github/workflows/app.yml"
jobs:
  app:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v7
        with: { repository: Mohammad657/flutter-dev-toolkit, ref: v1.2.1, path: toolkit }
      - run: docker build -t auth-test-servers toolkit
      - run: docker run -d -p 127.0.0.1:8001:8001 auth-test-servers jwt_refresh
      - uses: actions/checkout@v7
        with: { path: app }
      - uses: subosito/flutter-action@v2
      - run: flutter test test/backend_test.dart --dart-define=API_BASE_URL=http://127.0.0.1:8001/
        working-directory: app
```

`test/backend_test.dart` is made by `workspace test`. It signs in through the app and reads every list. Without `API_BASE_URL` it is skipped. In a project without it, use any test that reads the address.

> [!NOTE]
> The last three steps are an example for your app. They were not run on GitHub for this documentation.

## Compare the contract with every change

```yaml
      - run: apicontract compare shop-api.yaml https://api.example.com/openapi.json
```

The step fails when the real contract has a difference that can break the app, because the exit code is then `3`.

## Coding agents

An agent such as Claude Code, Copilot or Codex can use the same commands. These habits help it:

| Do | Why |
|---|---|
| Let it run `authgen feature-diff` before `authgen feature` | It sees every line before writing, and so do you |
| Give it `examples/*.json` and [the options](generator-options.md) | The keys are checked, and a mistake gives a clear message |
| Use `projectdoctor --json --problems` | It gets reasons, fixes and commands, not only an error of Gradle |
| Start `authserver --requests requests.jsonl` | It can read what the app really sent. Tokens are hidden |
| Keep `--yes`, `--force`, `--changes` and `accept` for yourself | These delete, overwrite, change data or accept a license |

Put the commands that your project uses into its `AGENTS.md` or `CLAUDE.md`:

```text
Backend for tests: authserver --project servers.json (port 8001, user@example.com / secret123)
New API calls: write feature.json, run authgen feature-diff, then authgen feature. Do not write models by hand.
Before a build error is investigated: projectdoctor . --json --problems
```

## Related

- [Automate with the command line](tutorials/automate-with-the-cli.md)
- [Command line](cli.md)
