#!/usr/bin/env bash
set -euo pipefail
usage() { echo "usage: play.sh <scene.json> --game <folder>... [--library <game.tlib>] [--steps <n>] [--unity-only]" >&2; exit 2; }
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../../.." && pwd)"
scene="" library="" steps=600 only=0
games=()
while [ $# -gt 0 ]; do
  case "$1" in
    --game | --library | --steps) [ $# -ge 2 ] || usage ;;&
    --game) games+=("$(cd "$2" && pwd)"); shift 2 ;;
    --library) library="$(realpath "$2")"; shift 2 ;;
    --steps) steps="$2"; shift 2 ;;
    --unity-only) only=1; shift ;;
    -*) usage ;;
    *) [ -z "$scene" ] || usage; scene="$(realpath "$1")"; shift ;;
  esac
done
[ -n "$scene" ] && [ ${#games[@]} -gt 0 ] || usage
standin="$root/eng/unity/standin"
[ -f "$standin/bin/runner/standin-run.dll" ] || bash "$standin/src/publish.sh"
work="$root/artifacts/play"
rm -rf "$work"
mkdir -p "$work/project/Assets" "$work/project/Packages" "$work/net"
tl() { dotnet run --project "$root/tools/Tl.Bake" -c Release -p:NuGetAudit=false -- "$@"; }

dotnet run --project "$here/Net" -c Release -p:NuGetAudit=false -- "$work/net" "${games[@]}" || { [ "$only" = 1 ] && [ -n "$library" ]; } || exit 1
assemblies=()
for file in "$work"/net/*.dll; do [ ! -f "$file" ] || assemblies+=(--assembly "$file"); done
if [ -z "$library" ]; then
  library="$work/game.tlib"
  project="$(dirname "$scene")/$(grep -o '"project" *: *"[^"]*"' "$scene" | head -1 | sed 's/.*"\(.*\)"$/\1/')"
  tl bake "$project" -o "$library" "${assemblies[@]}" > "$work/bake.txt" || { cat "$work/bake.txt" >&2; exit 1; }
fi

STANDIN_EXTRA="$here/Unity" bash "$standin/build.sh" "$root/unity" TlPlay "${games[@]/#/--game=}" > "$work/build.txt" || { grep -E "error|FAILED" "$work/build.txt" >&2; exit 1; }
grep "^note: .* without what needs Unity" "$work/build.txt" || true
built="$standin/out/$(echo "$root/unity" | tr '/ ' '__')"
ln -s "$root/unity/com.tl.unity" "$work/project/Packages/com.tl.unity"
names="$(sed -n 's/^built .* s: //p' "$work/build.txt" | tr -d ' ' | tr ',' '\n' | grep -v -x -E 'Tl\.Core|Tl\.Unity|Tl\.Unity\.Bake|TlPlay' || true)"
(cd "$work/project" && STANDIN_ROOT="$root/unity" STANDIN_ASSETS="$work/project/Assets" dotnet "$standin/bin/runner/standin-run.dll" call "$built" Play.Main "$scene" "$library" "$steps" "$work/unity.txt" $names) | tee "$work/said.txt"
if grep -q "^\[Exception\]" "$work/said.txt"; then echo "FAILED: the game threw" >&2; exit 1; fi
echo "Unity's systems: $(tail -1 "$work/unity.txt")"
[ "$only" = 0 ] || exit 0

tl run "$scene" --steps "$steps" --checkpoints 1 --library "$library" "${assemblies[@]}" > "$work/net.txt"
echo ".NET:            $(tail -1 "$work/net.txt")"
if cmp -s "$work/unity.txt" "$work/net.txt"; then echo "the same after every step"; exit 0; fi
echo "FAILED: different from $(diff "$work/unity.txt" "$work/net.txt" | sed -n 's/^< \(step [0-9]*\) .*/\1/p' | head -1) on"
echo "The .NET host runs no ISystem or SystemBase of the game."
exit 1
