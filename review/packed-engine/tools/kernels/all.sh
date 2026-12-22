#!/bin/bash
# all.sh <tl tree> [name]: builds everything against the tree and reruns every check of review-kernels.md (about 6 minutes on 2 cores)
cd "$(dirname "$0")"; tree=$1; n=${2:-$(git -C $tree rev-parse --short HEAD)}
[ -f stress/libfence.so ] || gcc -shared -fPIC -O2 -o stress/libfence.so stress/fence.c -ldl -lpthread
[ -n "$NOBUILD" ] || CPU=2 ./build.sh $tree $n | grep -E " error |b/"
s(){ taskset -c 2 dotnet b/$n/e2e/KindSystems.dll "$@" 2>&1 | grep -v "^   at" | tail -2 | cut -c1-240; echo "   exit ${PIPESTATUS[0]}"; }
echo "K1 (must not die: exit 134 or 139 is the fault; exit 1 only says that some window record holds a stray index, which is harmless if no system reads that record)"; s look guard; echo "K2 (wrong 0)"; s rise; echo "K3 (wrong 0)"; s tight
echo "K4 (bytes every step)"; for c in "60000 1" "3600 200" "600 1000" "3600 100 10000"; do s cost $c; done
echo "K5 (encodings)"; taskset -c 2 dotnet b/$n/unit/Kinds.dll size 32 100 600 1000 | grep kinds
echo "K6 (exit 0 every time)"; for i in 1 2 3 4 5 6 7 8; do dotnet b/$n/e2e/KindSystems.dll race 80000 4 12 > /tmp/race.txt 2>&1; echo "   exit $?"; done
echo "K7 (same line twice)"; for i in 1 2 3; do taskset -c 2 dotnet b/$n/unit/Kinds.dll packs 21 60 | grep packed; done
echo "K8"; taskset -c 2 dotnet b/$n/unit/Kinds.dll cues | tail -1
echo "workers against one thread and per-slot rules"; dotnet b/$n/e2e/KindSystems.dll crew 5000 8 60 | tail -1
echo "kernels and packs in every instruction set"; CPU=2 ./isa.sh $n unit/Kinds.dll kernels 11 100 | tail -30 & CPU=3 ./isa.sh $n unit/Kinds.dll packs 300 80 > /tmp/packs-$n.txt; wait; cat /tmp/packs-$n.txt
echo "the authors' stress game between unreadable pages (B4 of review-behaviour.md shows here)"
t(){ c=$1; side=$2; from=$3; to=$4; shift 4; echo "== $* $side: $(env "$@" FENCE=$side LD_PRELOAD=$PWD/b/$n/stress/libfence.so timeout 280 taskset -c $c dotnet b/$n/stress/Tl.Systems.Tests.dll all $from $to 2>&1 | grep -v ^AVX | head -6 | cut -c1-300)"; }
(t 2 end 910 914 A=1; t 2 start 920 924 DOTNET_EnableHWIntrinsic=0) & (t 3 end 930 934 KERN_LIMIT=1; t 3 start 940 944 DOTNET_EnableAVX2=0) & wait
