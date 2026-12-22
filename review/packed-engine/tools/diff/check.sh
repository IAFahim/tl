#!/bin/bash
# check.sh <tl tree of the new engine> [seconds per soak, default 170] [tl tree of the old engine]
# builds both, replays every saved fault, soaks plain and guarded, runs the probes; one PASS or FAIL line each. Uses cores 2 and 3 (CORES_A, CORES_B)
here=$(cd "$(dirname "$0")" && pwd); cd $here
new=$(cd "$1" && pwd); s=${2:-170}; old=${3:-/home/user/rv/diff-base}; a=${CORES_A:-2}; b=${CORES_B:-3}; log=${LOG:-/tmp/check}; mkdir -p $log
say() { if [ $1 -eq 0 ] && [[ "$2" != *"played 0 scripts"* ]]; then echo "PASS $2"; else echo "FAIL $2 (see $3)"; bad=1; fi; }
bad=0
[ -f guard/guard.so ] || gcc -shared -fPIC -O2 -o guard/guard.so guard/guard.c -ldl
./driver.sh > $log/driver.txt
[ -f out/base/DiffGame.dll ] || ./build.sh base $old > $log/base.txt
[ -f out/baseB/DiffGame.dll ] || KindSet=B ./build.sh baseB $old > $log/baseB.txt
rm -f out/check/DiffGame.dll out/checkB/DiffGame.dll
./build.sh check $new > $log/build.txt; KindSet=B ./build.sh checkB $new > $log/buildB.txt
[ -f out/check/DiffGame.dll ] && [ -f out/checkB/DiffGame.dll ]; say $? "build $(git -C $new log -1 --format=%h)" $log/build.txt
for f in faults/*.json faults/more/*.json; do
  n=$(basename $f .json)
  CORES=$a timeout 120 ./guard.sh --arms base,check --replay $here/$f > $log/fault-$n.txt 2>&1; say $? "saved fault $n" $log/fault-$n.txt
done
few=calm,skips,images,reloads,rates,flips,many,quiet
(CORES=$a timeout $((s+60)) ./run.sh --arms base,check --seconds $s --seeds ${SEEDS:-40000000}-99999999 --shrink 15 > $log/plain.txt 2>&1; echo $? > $log/plain.exit) &
# the guarded soak runs in pieces of 60 s, each its own process: guard pages are never given back, and their page tables fill the memory
guarded() { local bad=0 at=$((${SEEDS:-40000000}+5000000)); : > $log/guard.txt
  for ((i = 0; i * 60 < s; i++)); do CORES=$b timeout 150 ./guard.sh --arms base,check --seconds 60 --seeds $((at + i * 100000))-$((at + i * 100000 + 99999)) --profiles $few --shrink 0 > $log/guard-$i.txt 2>&1 || bad=1; cat $log/guard-$i.txt >> $log/guard.txt; done
  [ "$(grep -c '^played' $log/guard.txt)" -eq $i ] && [ $bad -eq 0 ]; }
(guarded; echo $? > $log/guard.exit) & wait
say $(cat $log/plain.exit) "soak plain: $(grep '^played' $log/plain.txt)" $log/plain.txt
say $(cat $log/guard.exit) "soak guarded: $(grep '^played' $log/guard.txt | awk '{n+=$2} END{print "played " n " scripts"}'), $(grep -c '=== FAULT' $log/guard.txt) faults" $log/guard.txt
(CORES=$a timeout $((s+60)) ./run.sh --arms baseB,checkB --seconds $((s/2)) --seeds ${SEEDS:-40000000}-99999999 --shrink 15 > $log/plainB.txt 2>&1; echo $? > $log/plainB.exit) &
(CORES=$b DOTNET_EnableAVX2=0 timeout $((s+60)) ./run.sh --arms base,check --seconds $((s/2)) --seeds $((${SEEDS:-40000000}+7000000))-99999999 --shrink 15 > $log/avx.txt 2>&1; echo $? > $log/avx.exit) & wait
say $(cat $log/plainB.exit) "soak second kind set: $(grep '^played' $log/plainB.txt)" $log/plainB.txt
say $(cat $log/avx.exit) "soak without AVX2: $(grep '^played' $log/avx.txt)" $log/avx.txt
(CORES=$a DOTNET_EnableHWIntrinsic=0 timeout $((s+60)) ./run.sh --arms base,check --seconds $((s/3)) --seeds $((${SEEDS:-40000000}+8000000))-99999999 --shrink 15 > $log/scalar.txt 2>&1; echo $? > $log/scalar.exit) &
(CORES=$b timeout 200 ./run.sh --arms base,check --probe between > $log/between.txt 2>&1; echo $? > $log/between.exit; CORES=$b timeout 200 ./guard.sh --arms base,check --probe leaks:$here/guard/guard.so > $log/leaks.txt 2>&1; echo $? > $log/leaks.exit) & wait
say $(cat $log/scalar.exit) "soak without intrinsics: $(grep '^played' $log/scalar.txt)" $log/scalar.txt
say $(cat $log/between.exit) "restore between tick and systems" $log/between.txt
say $(cat $log/leaks.exit) "no native block left after dispose" $log/leaks.txt
if [ -n "$LONG" ]; then
  (CORES=$a timeout 900 ./run.sh --arms base,check --probe long > $log/long.txt 2>&1; echo $? > $log/long.exit) &
  (CORES=$b timeout 900 ./run.sh --arms base,check --seconds 240 --profiles wrap,vast --seeds 100-9999 > $log/wrap.txt 2>&1; echo $? > $log/wrap.exit) & wait
  say $(cat $log/long.exit) "timelines of 65,533 to 65,535 ticks" $log/long.txt; say $(cat $log/wrap.exit) "clock past 65,536" $log/wrap.txt
fi
exit $bad
