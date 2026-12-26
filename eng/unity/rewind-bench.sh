#!/usr/bin/env bash
set -uo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
unity="${UNITY:-$(python3 "$root/eng/unity/unity_editor.py" editor)}"
[ -x "$unity" ] || { echo "no Unity editor at $unity; set UNITY" >&2; exit 1; }
version="$(basename "$(dirname "$(dirname "$unity")")")"
probe="${XDG_CACHE_HOME:-$HOME/.cache}/tl-unity-rewind-bench-$version"
out="$root/artifacts/rewind-bench"
mkdir -p "$out"
lscpu | grep -E 'Model name|^CPU\(s\)|L3'; free -g | head -2; uptime
if pgrep -af 'Unity' | grep -F -- "-projectPath $probe"; then echo "an Editor already has $probe open" >&2; exit 1; fi
if [ ! -f "$probe/ProjectSettings/ProjectVersion.txt" ]; then
  mkdir -p "$(dirname "$probe")"
  "$unity" -batchmode -nographics -quit -createProject "$probe" -logFile "$out/create.log" || { tail -30 "$out/create.log" >&2; exit 1; }
fi
cat > "$probe/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.tl.unity": "file:$root/unity/com.tl.unity",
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
mkdir -p "$probe/Assets/RewindBench"
cp "$root"/eng/unity/rewind-bench/*.cs "$root"/eng/unity/rewind-bench/*.asmdef "$probe/Assets/RewindBench/"
"$unity" -batchmode -nographics -quit -projectPath "$probe" -logFile "$out/import.log"
code=$?
if [ "$code" -ne 0 ] || grep -qE 'error CS' "$out/import.log"; then grep -E 'error CS|rror:' "$out/import.log" | sort -u | head -40 >&2; tail -20 "$out/import.log" >&2; exit 1; fi
bench="$out/bench.log"; rm -f "$bench"
"$unity" -batchmode -nographics -quit -projectPath "$probe" -executeMethod RewindBench.Bench.Run -rewindLog "$bench" ${TL_REWIND_SHAPES:+-rewindShapes "$TL_REWIND_SHAPES"} ${TL_REWIND_WORKERS:+-rewindWorkers "$TL_REWIND_WORKERS"} -logFile "$out/run.log" || { grep -nE 'Exception|rror' "$out/run.log" | head -20 >&2; tail -40 "$out/run.log" >&2; exit 1; }
if grep -E 'error BC[0-9]+' "$out/run.log" | sort -u | head -20 | grep . >&2; then exit 1; fi
cat "$bench"
