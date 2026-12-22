#!/bin/bash
# all.sh PART... : builds and runs each part against both trees, then compares
cd /home/user/rv/gen
for p in "$@"; do
  for t in feat base; do
    ./build.sh $t $p 12 > log/build-$t-$p.txt
    [ -f out/$t/$p/Rv.dll ] && nice timeout 600 dotnet out/$t/$p/Rv.dll log/$t-$p.txt > log/$t-$p.out 2>&1 || echo "$t $p failed: $(grep -m2 error log/build-$t-$p.txt) $(tail -2 log/$t-$p.out 2>/dev/null)"
  done
  python3 cmp.py $p
done
