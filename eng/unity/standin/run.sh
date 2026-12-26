#!/bin/bash
if [ $# -lt 1 ]; then echo "usage: run.sh <tl.unity root> [test name filter or /regex/] [--all] [-v] [--list]"; exit 2; fi
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$1" 2>/dev/null && pwd)" || { echo "FAILED: no folder $1"; exit 1; }
shift
pure="Tl.Unity.KindsPure.Tests"
every="$pure,Tl.Unity.Kinds.Tests,Tl.Unity.Tests,Tl.Unity.Library.Tests?,Tl.Unity.Params.Tests?,Tl.Unity.CombineLaw.Tests,Tl.Unity.Generated.Tests,Tl.Unity.Direct.Tests,Tl.Unity.PushTests,Tl.Unity.ParityTests,Tl.Unity.PackedRows.Tests,Tl.Unity.ForceContract?"
targets="${STANDIN_TARGETS:-$pure}"
rest=()
for arg in "$@"; do if [ "$arg" = "--all" ]; then targets="$every"; else rest+=("$arg"); fi; done
if [ -z "$STANDIN_LOCKED" ]; then mkdir -p "$here/out"; exec 9>"$here/out/$(echo "$root" | tr '/ ' '__').lock"; flock 9; export STANDIN_LOCKED=1; fi
"$here/build.sh" "$root" "$targets"
built=$?
out="$here/out/$(echo "$root" | tr '/ ' '__')"
names="${targets//\?/}"
if [ $built -ne 0 ]; then
  have=""
  for name in ${names//,/ }; do [ -f "$out/$name.dll" ] && have="$have,$name"; done
  [ -z "$have" ] && exit 1
  names="${have#,}"
  echo "running only what compiled: $names"
fi
mkdir -p "$out/project/Assets" "$out/project/Packages"
ln -sfn "$root/com.tl.unity" "$out/project/Packages/com.tl.unity"
export STANDIN_ROOT="$root" STANDIN_ASSETS="$out/project/Assets"
cd "$out/project"
dotnet "$here/bin/runner/standin-run.dll" lead "$out" "$names" "${rest[@]}"
ran=$?
[ $built -ne 0 ] && { echo "FAILED: some assemblies did not compile"; exit 1; }
exit $ran
