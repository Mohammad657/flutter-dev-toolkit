#!/bin/sh
# Runs a command in a session of its own and shows its output. On the macOS computers of GitHub, the whole test in the session of the
# runner ended with a lost computer and no log, five times out of five. In a session of its own it runs to the end.
# Usage: apart.sh <minutes> <command> [arguments]
limit=$1; shift; log=$(mktemp); code=$(mktemp)
perl -e 'use POSIX; exit if fork; setsid(); open STDIN, "<", "/dev/null"; open STDOUT, ">", $ARGV[0]; open STDERR, ">&STDOUT"; my ($log, $code, @run) = @ARGV; my $r = system(@run); open(my $f, ">", $code); print $f ($r == -1 ? 127 : $r & 127 ? 128 : $r >> 8), "\n"; close $f;' "$log" "$code" "$@"
tail -f "$log" & tail=$!
seconds=$((limit * 60)); while [ ! -s "$code" ] && [ "$seconds" -gt 0 ]; do sleep 2; seconds=$((seconds - 2)); done
sleep 1; kill "$tail"
if [ ! -s "$code" ]; then echo "FAIL  not finished after $limit minutes"; exit 1; fi
exit "$(cat "$code")"
