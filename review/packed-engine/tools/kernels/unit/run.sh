#!/bin/bash
# usage: run.sh <mode> <seed> <rounds> [only]; runs every instruction-set variant one after another
cd "$(dirname "$0")"
dll=bin/Release/net10.0/Kinds.dll
export MALLOC_PERTURB_=165
one(){ name=$1; shift; echo "== $name"; env "${@}" ; }
go(){ name=$1; shift; echo "== $name"; env $V taskset -c ${CPU:-2} dotnet $dll "$@" | grep -vE "bad 0$" | cut -c1-600; }
V="A=1" go default "$@"
V="DOTNET_EnableAVX512F=0" go "EnableAVX512F=0 (no effect on .NET 10)" "$@"
V="DOTNET_EnableAVX512=0" go "EnableAVX512=0" "$@"
V="DOTNET_EnableAVX2=0" go "EnableAVX2=0" "$@"
V="DOTNET_EnableHWIntrinsic=0" go "EnableHWIntrinsic=0" "$@"
