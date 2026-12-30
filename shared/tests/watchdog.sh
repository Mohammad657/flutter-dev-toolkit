#!/bin/sh
# watchdog.sh pid seconds: when the test script still runs after this time, writes what every program does and ends it.
sleep "$2"
kill -0 "$1" 2>/dev/null || exit 0
echo "FAIL  a test hangs. State T means stopped, S sleeping, R running, Z ended."
ps -axo pid,ppid,pgid,stat,etime,command | grep -E 'pwsh|dotnet|artifacts/bin|sh ' | grep -v grep | cut -c1-200
if command -v sample > /dev/null; then
  for p in "$1" $(pgrep -f 'artifacts/bin'); do echo "---- stack of $p"; sample "$p" 1 2>/dev/null | grep -E 'Thread_|^ +[+!:| ]*[0-9]+ ' | cut -c1-170 | head -90; done
fi
kill -9 "$1"
