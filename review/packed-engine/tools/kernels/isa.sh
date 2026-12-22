#!/bin/bash
# isa.sh <name> <program and arguments>: runs one program of b/<name> with every instruction set, one after another
here=$(cd "$(dirname "$0")" && pwd); n=$1; shift; p=$1; shift
export MALLOC_PERTURB_=165
for v in "A=1" "DOTNET_EnableAVX512=0" "DOTNET_EnableAVX2=0" "DOTNET_EnableHWIntrinsic=0"; do
  echo "== $v"; env $v taskset -c ${CPU:-2} dotnet $here/b/$n/$p "$@" 2>&1 | grep -vE "bad 0$" | cut -c1-400 | head -${MOST:-14}
done
