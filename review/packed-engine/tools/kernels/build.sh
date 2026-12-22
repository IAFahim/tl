#!/bin/bash
# build.sh <tl tree> <name>: builds tl's engine, generator and baker in <tl tree>, then the three review programs against it, into b/<name>
set -e
here=$(cd "$(dirname "$0")" && pwd); tree=$(cd "$1" && pwd); name=$2; out=$here/b/$name; mkdir -p $out
o="-c Release -v q -nologo -clp:ErrorsOnly -nodeReuse:false -p:UseSharedCompilation=false -p:NuGetAudit=false -m:1"
run(){ taskset -c ${CPU:-2} dotnet build "$@" $o | sort -u | head -20; }
for p in src/Tl.Core src/Tl.Gen.CSharp tools/Tl.Gen.Tlb; do run $tree/$p; done
def=REVIEW; grep -q "void Return(long" $tree/src/Tl.Core/KindPack.cs && def="$def%3BRETURN"; grep -q "Marks(byte\* record" $tree/src/Tl.Core/PackKernels.cs && def="$def%3BSIGNED"
for p in unit e2e; do rm -rf $here/$p/obj; run $here/$p/$p.csproj -p:Tree=$tree -p:ReviewDefines=$def -o $out/$p; done
[ -d $tree/tests/Tl.Systems.Tests/Pack ] && { rm -rf $here/stress/{obj,bin} $here/stress/game/{obj,bin}; run $here/stress/stress.csproj -p:Tree=$tree -o $out/stress; cp $here/stress/libfence.so $out/stress/; }
ls -la $out/*/Tl.Core.dll
