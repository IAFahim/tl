#!/bin/bash
# soak.sh <arms> <seconds> <seed base> [profiles]: two processes side by side, one core each, faults to /tmp
here=$(cd "$(dirname "$0")" && pwd); cd $here
arms=$1; s=$2; b=$3; shift 3
(CORES=0 ./run.sh --arms $arms --seconds $s --seeds $b-$((b+99999)) --shrink 10 --log /tmp/seed1 "$@" > /tmp/s1.txt 2>&1 & CORES=1 ./run.sh --arms $arms --seconds $s --seeds $((b+500000))-$((b+599999)) --shrink 10 --log /tmp/seed2 "$@" > /tmp/s2.txt 2>&1; wait)
for f in /tmp/s1.txt /tmp/s2.txt; do cut -c1-${WIDE:-420} $f | grep -v "^Start" | head -${LINES_MAX:-90}; echo; done
