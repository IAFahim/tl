#!/bin/bash
here=/home/user/rv/unity-tools/fuzz
tree=$1; shift
out="/home/user/rv/unity-tools/standin/out/$(echo "/home/user/rv/unity-tools/$tree" | tr '/ ' '__')"
mkdir -p $out/project/Assets $out/project/Packages
export STANDIN_ROOT="/home/user/rv/unity-tools/$tree" STANDIN_ASSETS="$out/project/Assets"
cd $out/project
exec dotnet /home/user/rv/unity-tools/standin/bin/runner/standin-run.dll call "$out" KindPure.RvBench.Run "$@"
