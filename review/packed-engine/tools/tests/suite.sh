#!/bin/bash
# usage: suite.sh tree tag [extra]
cd /home/user/rv/$1 || exit 1
mkdir -p /tmp/tr-$2
for p in tests/Tl.Core.Tests tests/Tl.Gen.CSharp.Tests tests/Tl.Packs.Tests tests/Tl.Params.Tests tests/Tl.Systems.Tests tools/Tl.Analyzers.Tests tools/Tl.Tlb.Tests tools/Tl.Bake.Tests tests/Tl.Fuzz; do
  n=$(basename $p)
  timeout 1500 taskset -c ${CORES:-0,1} dotnet test $p/$n.csproj -c Release --no-build -p:NuGetAudit=false --logger "trx;LogFileName=/tmp/tr-$2/$n.trx" > /tmp/tr-$2/$n.log 2>&1
  echo "$n exit=$? $(grep -E '^(Passed!|Failed!)' /tmp/tr-$2/$n.log)"
done
echo done
