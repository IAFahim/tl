#!/bin/bash
# usage: build.sh <arm name> <tl tree> [extra msbuild props]
set -e
here=$(cd "$(dirname "$0")" && pwd)
export KindSet=${KindSet:-A}; arm=$1; root=$(cd "$2" && pwd); shift 2
mkdir -p $here/out/$arm
rm -rf $here/arms/$arm; mkdir -p $here/arms/$arm
cp $here/game/game.csproj $here/arms/$arm/game.csproj
sed -i "s#../contract/#$here/contract/#" $here/arms/$arm/game.csproj
cd $here/arms/$arm
dotnet build game.csproj -c Release -v q -nologo -m:2 -nodeReuse:false -p:UseSharedCompilation=false -p:TlRoot=$root -p:GameSource=$here/game/src -o $here/out/$arm "$@" 2>&1 | grep -v "^$" | sort -u | head -${LINES_MAX:-40}
ls -la $here/out/$arm/DiffGame.dll $here/out/$arm/Tl.Core.dll
