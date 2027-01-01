# Security

## Report a problem

Please do not write the details of a security problem in a public issue.

1. If the [Security tab](https://github.com/Mohammad657/flutter-dev-toolkit/security) of the repository has the button **Report a vulnerability**, use it. Only the maintainer can read the report.
2. If the button is not there, [open an issue](https://github.com/Mohammad657/flutter-dev-toolkit/issues/new/choose) that says only that you found a security problem, and in which tool. The maintainer can then give you a private way.

Helpful details for the private report: the version, the system, what an attacker could do, and the steps to see it. Never include real tokens, passwords or customer data.

This is a free project without a team on duty, so there is no promised time for an answer.

## Versions

Fixes go into the newest release. Older releases get none.

## What is not a problem

[Auth Test Servers](docs/auth-test-servers.md) are for testing only, and these things are on purpose:

- Passwords are not hashed, and accounts are in memory.
- The connection is `http`, and paths under `/_test/` need no sign-in.
- With `--lan`, every device in the network can connect.

A way to reach a test server from outside **without** `--lan`, or a secret that is visible in the monitor or in a file of `--requests`, is a problem. Please report it.

## What the project does for your safety

- Android packages and JDKs are used only when their official checksum fits.
- Tokens are read from variables, sent only to the address that you give, and never saved or shown.
- Licenses are accepted only by you.
- Every release has `SHA256SUMS.txt`, and its installers are built by GitHub Actions from this repository. They are [not digitally signed](docs/installation.md#check-your-download).

[Which connections the tools make](docs/architecture.md#connections-to-the-internet) is listed too.
