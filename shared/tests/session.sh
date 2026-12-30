#!/bin/sh
# Only for the search on macOS: one round of CoreTests in a session of its own. Usage: session.sh <name> <folder>
log="$2/$1.log"; echo "start $$" > "$log"
perl shared/tests/signals.pl "$log" & s=$!
(for i in $(seq 1 40); do gh api rate_limit > /dev/null 2>&1; done) & g=$!
artifacts/bin/CoreTests/release/CoreTests "$2/$1" 2>&1 | while IFS= read -r line; do echo "$(date +%H:%M:%S) $line"; done >> "$log"
kill $s $g 2> /dev/null; echo "end" >> "$log"
