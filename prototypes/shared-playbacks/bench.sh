#!/bin/sh
set -e
dll="$(dirname "$0")/bin/Release/net10.0/SharedPlaybacks.dll"
out="${OUT:-$(dirname "$0")/results.txt}"
cpus="${CPUS:-1}"
times="${TIMES:-3}"
i=0
while [ "$i" -lt "$times" ]; do
  taskset -c "$cpus" dotnet "$dll" "$@" | sed "s/^/$NOTE/" | tee -a "$out" | sed -E 's/(p10|p90|max|alloc|bakeMs|rowsPerStep)=[^ ]* ?//g' | cut -c1-260
  i=$((i + 1))
done
