#!/bin/bash
# probe.sh <bnew|bold> leak|peak|worlds|long|raw [name=value...]
tree=$1; shift
root=/home/user/rv/unity-tools
out="$root/standin/out/$(echo "$root/$tree" | tr '/ ' '__')"
mkdir -p $out/project/Assets $out/project/Packages
export STANDIN_ROOT="$root/$tree" STANDIN_ASSETS="$out/project/Assets"
cd $out/project
exec dotnet $root/standin/bin/runner/standin-run.dll call "$out" KindPure.RvProbe.Run "$@"
