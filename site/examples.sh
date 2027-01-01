#!/bin/sh
# Uses the files of the guides with the real programs. Usage: sh site/examples.sh <folder with the programs>
# The folder is the installed toolkit, or artifacts/bin after test-net.ps1. Needs curl, and the ports 8001 and 8007.
set -e
from=$(cd "$1" && pwd); here=$(cd "$(dirname "$0")/.." && pwd); work=$(mktemp -d); server=; trap 'cd /; [ -z "$server" ] || { kill $server; wait $server; } 2> /dev/null || :; rm -rf "$work"' EXIT
export FDT_LANG=en; bad=0
run() { p=$1; shift; for f in "$from/$p.exe" "$from/$p" "$from/$p/release/$p.exe" "$from/$p/release/$p"; do [ -f "$f" ] && { "$f" "$@"; return; }; done; echo "$p is not in $from"; exit 1; }
ok() { if [ "$2" = "$3" ]; then echo "ok    $1"; else echo "FAIL  $1: $2, not $3"; bad=1; fi; }
code() { set +e; "$@" > "$work/out.txt" 2>&1; echo $?; set -e; }
cd "$work"
# Git Bash gives Windows programs a path such as C:/...
real=$(cd "$here" && (pwd -W 2> /dev/null || pwd))

ok 'the project of the tutorial' "$(code run authgen analyze "$real/examples/project.json")" 0
ok 'its code' "$(code run authgen preview "$real/examples/project.json")" 0
ok 'the feature of the guide has the keys of the program' "$(run authgen feature-plan "$real/examples/feature.json" 2>&1 | grep -c 'Unknown')" 0
for f in "$here"/examples/sign-in/*.json; do ok "$(basename "$f")" "$(code run authgen analyze "$real/examples/sign-in/$(basename "$f")")" 0; done
ok 'OpenAPI' "$(run apicontract show "$real/examples/shop-api.yaml" | grep -c '/products')" 6
ok 'Postman' "$(run apicontract show "$real/examples/shop.postman.json" | grep -c '/products')" 6
ok 'a server from a contract' "$(code run apicontract mock "$real/examples/shop-api.yaml" --project servers.json --data)" 0
ok 'the difference in the tutorial' "$(code run apicontract compare "$real/examples/shop-api.yaml" "$real/examples/shop.postman.json")" 3
ok 'a wrong command' "$(code run flutterenv oops)" 2

ask() { curl -s -o answer.json -w '%{http_code}' -H "Authorization: Bearer $token" "$@"; }
login() { curl -s --retry 20 --retry-delay 1 --retry-connrefused -H 'Content-Type: application/json' -d "{\"email\":\"$1\",\"password\":\"secret123\"}" "http://localhost:8001/auth/login" | sed 's/.*"access_token":"\([^"]*\).*/\1/'; }
start() { for f in "$from/authserver.exe" "$from/authserver" "$from/authserver/release/authserver.exe" "$from/authserver/release/authserver"; do [ -f "$f" ] && { "$f" "$@" > server.log 2>&1 & server=$!; break; }; done; }
start --project "$real/examples/mock-backend.json"; token=$(login user@example.com)
ok 'notes' "$(ask http://localhost:8001/notes)" 200
ok 'a new note' "$(ask -H 'Content-Type: application/json' -d '{"text":"Third note"}' http://localhost:8001/notes)" 201
ok 'a note without text' "$(ask -H 'Content-Type: application/json' -d '{}' http://localhost:8001/notes)" 422
ok 'an expired coupon' "$(ask http://localhost:8001/coupons/EXPIRED)" 422
ok 'reports for a member' "$(ask http://localhost:8001/reports)" 403
token=$(login admin@example.com); ok 'reports for an administrator' "$(ask http://localhost:8001/reports)" 200
kill $server; sleep 1; server=
start jwt_refresh --scenario refresh_fails; token=$(login user@example.com)
ok 'the token ends' "$(ask http://localhost:8001/me)" 401
exit $bad
