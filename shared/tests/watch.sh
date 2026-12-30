#!/bin/sh
# Runs beside the tests on macOS in CI. A computer that has no memory left stops answering, and then its log is lost. So this ends a program before that and says which one.
# Usage: watch.sh <log file> <limit in MB>
while :; do
  { date +%H:%M:%S; vm_stat | grep -E 'free|compressor' | tr -s ' ' | tr '\n' ' '; echo; ps -axo rss=,pcpu=,pid=,comm= | sort -rn | head -6; netstat -an | awk '/tcp/ {n[$6]++} END {for (s in n) printf "%s=%d ", s, n[s]; print ""}'; } >> "$1"
  ps -axo rss=,pid=,comm= | grep 'artifacts/bin' | while read -r rss pid name; do
    if [ "$rss" -gt $(($2 * 1024)) ]; then echo "ENDED $name, it used $((rss / 1024)) MB" >> "$1"; kill -9 "$pid"; fi
  done
  sleep 2
done
