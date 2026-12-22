#!/usr/bin/env bash
set -uo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
unity="${UNITY:-$(python3 "$root/eng/unity_editor.py" editor)}"
[ -x "$unity" ] || { echo "no Unity editor at $unity; set UNITY" >&2; exit 1; }
version="$(basename "$(dirname "$(dirname "$unity")")")"
cache="${XDG_CACHE_HOME:-$HOME/.cache}/tl-unity-pure-bench-$version"
out="$root/artifacts/pure-bench"
base="${TL_BENCH_BASE:-origin/main}"
rounds="${TL_BENCH_ROUNDS:-3}"
mkdir -p "$out" "$cache"
lscpu | grep -E 'Model name|^CPU\(s\)|L3'; uptime
source_of() {
  local arm="$1" ref="$2" tree="$cache/$1-src"
  [ "$arm" = head ] && { printf '%s' "$root/com.tl.unity"; return; }
  rm -rf "$tree"; mkdir -p "$tree"
  git -C "$root" archive "$ref" com.tl.unity | tar -x -C "$tree" || return 1
  printf '%s' "$tree/com.tl.unity"
}
prepare() {
  local arm="$1" package="$2" probe="$cache/$1"
  if pgrep -af 'Unity' | grep -F -- "-projectPath $probe"; then echo "an Editor already has $probe open" >&2; return 1; fi
  if [ ! -f "$probe/ProjectSettings/ProjectVersion.txt" ]; then
    rm -rf "$probe"
    "$unity" -batchmode -nographics -quit -createProject "$probe" -logFile "$out/create-$arm.log" || { tail -30 "$out/create-$arm.log" >&2; return 1; }
  fi
  cat > "$probe/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.tl.unity": "file:$package",
    "com.unity.burst": "1.8.25",
    "com.unity.collections": "6.7.0",
    "com.unity.entities": "6.7.0",
    "com.unity.test-framework": "1.6.0",
    "com.unity.test-framework.performance": "6.7.0",
    "com.unity.sdk.linux-x86_64": "1.1.1",
    "com.unity.toolchain.linux-x86_64-linux": "1.1.1"
  },
  "testables": ["com.tl.unity"]
}
JSON
  mkdir -p "$probe/Assets/PureBench"
  cp "$root"/eng/pure-bench/*.cs "$root"/eng/pure-bench/*.asmdef "$probe/Assets/PureBench/"
  "$unity" -batchmode -nographics -quit -projectPath "$probe" -logFile "$out/import-$arm.log"
  local code=$?
  if [ "$code" -ne 0 ] || grep -qE 'error CS' "$out/import-$arm.log"; then grep -E 'error CS|rror:' "$out/import-$arm.log" | sort -u | head -40 >&2; tail -20 "$out/import-$arm.log" >&2; return 1; fi
}
bench="$out/bench.log"; rm -f "$bench"
package="$(source_of base "$base")" && prepare base "$package" || exit 1
prepare head "$root/com.tl.unity" || exit 1
for round in $(seq 1 "$rounds"); do
  arms="base head"; [ $((round % 2)) = 0 ] && arms="head base"
  for arm in $arms; do
    "$unity" -batchmode -nographics -quit -projectPath "$cache/$arm" -executeMethod PureBench.Bench.Run -pureLog "$bench" -pureArm "$arm" ${TL_BENCH_SHAPES:+-pureShapes "$TL_BENCH_SHAPES"} "$@" -logFile "$out/run-$arm-$round.log" || { grep -nE 'Exception|rror' "$out/run-$arm-$round.log" | head -20 >&2; tail -40 "$out/run-$arm-$round.log" >&2; exit 1; }
    if grep -E 'error BC[0-9]+' "$out/run-$arm-$round.log" | sort -u | head -20 | grep . >&2; then exit 1; fi
  done
done
cat "$bench"
