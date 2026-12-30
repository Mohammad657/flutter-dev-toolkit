#!/bin/sh
# Only for the search on macOS. Runs in a session of its own, so it still answers when every program of the job is stopped.
# Usage: watch.sh <log file> <check id>
send() { { echo '```'; tail -14 "$1"; echo; ps -axo pid=,ppid=,pgid=,stat=,comm= | grep -E 'Runner|bash|dotnet|kill|ping|sleep|CoreTests' | grep -v grep | cut -c1-110 | tail -30; echo; echo "stopped:"; ps -axo pid=,pgid=,stat=,comm= | awk '$3 ~ /T/' | cut -c1-100 | head; vm_stat | grep free; echo '```'; } > "$1.out"; jq -Rs '{output:{title:"live",summary:.}}' < "$1.out" | gh api -X PATCH "repos/$GITHUB_REPOSITORY/check-runs/$2" --input - > /dev/null; }
for i in $(seq 1 45); do send "$1" "$2"; sleep 2; done
