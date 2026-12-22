#!/bin/bash
# soak2.sh <arms> <seconds> <seed base> [driver options]: plain run on core 2, guarded run on core 3
here=$(cd "$(dirname "$0")" && pwd); cd $here
arms=$1; s=$2; b=$3; shift 3
(CORES=2 ./run.sh --arms $arms --seconds $s --seeds $b-$((b+99999)) --shrink 12 --log /tmp/seed1 "$@" > /tmp/s1.txt 2>&1 & CORES=3 ./guard.sh --arms $arms --seconds $s --seeds $((b+500000))-$((b+599999)) --shrink 12 --log /tmp/seed2 "$@" > /tmp/s2.txt 2>&1; wait)
for f in /tmp/s1.txt /tmp/s2.txt; do cut -c1-${WIDE:-300} $f | grep -v "^ *Start\|^    \|^  timeline" | head -${LINES_MAX:-60}; echo; done
