#!/bin/bash
if [ $# -lt 1 ]; then echo "usage: bench.sh <tl.unity root> [-rows N,N] [-active N,N] [-warmup N] [-measure N] [-runs N] [-split] [-explicit] [-requestEvery N]"; exit 2; fi
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$1" 2>/dev/null && pwd)" || { echo "FAILED: no folder $1"; exit 1; }
shift
args=(-pureRuns 1)
while [ $# -gt 0 ]; do
  case "$1" in
    -rows) args+=(-pureRows "$2"); shift 2;;
    -active) args+=(-pureActive "$2"); shift 2;;
    -warmup) args+=(-pureWarmup "$2"); shift 2;;
    -measure) args+=(-pureMeasure "$2"); shift 2;;
    -runs) args=("${args[@]:2}" -pureRuns "$2"); shift 2;;
    -split) args+=(-pureSplit); shift;;
    -explicit) args+=(-pureExplicit); shift;;
    -requestEvery) args+=(-pureRequestEvery "$2"); shift 2;;
    *) args+=("$1"); shift;;
  esac
done
if [ -z "$STANDIN_LOCKED" ]; then mkdir -p "$here/out"; exec 9>"$here/out/$(echo "$root" | tr '/ ' '__').lock"; flock 9; export STANDIN_LOCKED=1; fi
"$here/build.sh" "$root" Tl.Unity.KindsPure.Bench || exit 1
out="$here/out/$(echo "$root" | tr '/ ' '__')"
mkdir -p "$out/project/Assets" "$out/project/Packages"
ln -sfn "$root/com.tl.unity" "$out/project/Packages/com.tl.unity"
export STANDIN_ROOT="$root" STANDIN_ASSETS="$out/project/Assets"
cd "$out/project"
exec dotnet "$here/bin/runner/standin-run.dll" call "$out" KindPure.PureShapeBench.RunBatch "${args[@]}" -pureLog "$out/PureShapeBench.log"
