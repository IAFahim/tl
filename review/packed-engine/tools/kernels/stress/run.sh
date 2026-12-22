#!/bin/bash
# usage: run.sh <profiles|all> <from> <to>; fenced run of the packed stress game, block ends and block starts against unreadable pages, every instruction set
cd "$(dirname "$0")"; B=$PWD/bin/Release/net10.0; cp -u libfence.so $B/
for v in "A=1" "DOTNET_EnableAVX512=0" "DOTNET_EnableAVX2=0" "DOTNET_EnableHWIntrinsic=0"; do
  for side in end start; do
    echo "== $v fence at $side"
    env $v FENCE=$side LD_PRELOAD=$B/libfence.so taskset -c ${CPU:-2} dotnet $B/Tl.Systems.Tests.dll "$@" 2>&1 | head -30
  done
done
