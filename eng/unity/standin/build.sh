#!/bin/bash
if [ $# -lt 1 ]; then echo "usage: build.sh <tl.unity root> [assembly,assembly...] [--warn] [--define=A,B] [--generator=<other root>]"; exit 2; fi
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$1" 2>/dev/null && pwd)" || { echo "FAILED: no folder $1"; exit 1; }
shift
targets="${STANDIN_TARGETS:-Tl.Unity.KindsPure.Tests}"
if [ $# -gt 0 ] && [[ "$1" != --* ]]; then targets="$1"; shift; fi
out="$here/out/$(echo "$root" | tr '/ ' '__')"
mkdir -p "$here/out"
if [ -z "$STANDIN_LOCKED" ]; then mkdir -p "$here/out"; exec 9>"$here/out/$(echo "$root" | tr '/ ' '__').lock"; flock 9; export STANDIN_LOCKED=1; fi
rm -f "$out/project/Packages/com.tl.unity"
exec dotnet "$here/bin/driver/standin-build.dll" "$root" "$out" "$here/bin/UnityStandIn.dll" "$targets" --skip=Tl.Unity/Panel "$@"
