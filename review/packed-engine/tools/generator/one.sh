#!/bin/bash
# one.sh PART [n]: builds the part against both trees and compares every game of it on its own, without workers
cd /home/user/rv/gen; p=$1; n=${2:-n72}
for t in feat base; do ./build.sh $t $p 12 | grep -v Elapsed; done
ls out/feat/$p/Rv.dll out/base/$p/Rv.dll > /dev/null || exit 1
for g in $(grep -o 'new Game<Rv[^(]*("[A-Za-z0-9_]*' src/parts/P$p.cs | sed 's/.*"//'); do
  for t in base feat; do dotnet out/$t/$p/Rv.dll /tmp/y-$t.txt $g 0,1,2,3,4,5,6 -1 $n > /tmp/z-$t.txt; done
  cmp -s /tmp/y-base.txt /tmp/y-feat.txt && echo "$g same: $(tail -1 /tmp/z-feat.txt)" || echo "$g DIFFERENT: $(tail -1 /tmp/z-base.txt) / $(tail -1 /tmp/z-feat.txt)"
done
