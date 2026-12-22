#!/usr/bin/env bash
set -uo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
unity="${UNITY:-$(python3 "$root/eng/unity_editor.py" editor)}"
[ -x "$unity" ] || { echo "no Unity editor at $unity; set UNITY" >&2; exit 1; }
version="$(basename "$(dirname "$(dirname "$unity")")")"
probe="${TL_PACK_PROBE:-${XDG_CACHE_HOME:-$HOME/.cache}/tl-unity-pack-probe-$version}"
out="$root/artifacts/pack-probe"
mkdir -p "$out"
uname -sr; nproc; lscpu | grep -E 'Model name|^CPU\(s\)|Thread|Core|Socket|L1d|L2|L3|MHz|Virtual'; free -g | head -2; uptime
if pgrep -af 'Unity' | grep -F -- "-projectPath $probe"; then echo "an Editor already has $probe open" >&2; exit 1; fi
if [ ! -f "$probe/ProjectSettings/ProjectVersion.txt" ]; then
  rm -rf "$probe"
  "$unity" -batchmode -nographics -quit -createProject "$probe" -logFile "$out/create.log" || { tail -30 "$out/create.log" >&2; exit 1; }
fi
cat > "$probe/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.tl.unity": "file:$root/com.tl.unity",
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
mkdir -p "$probe/Assets/PackProbe"
find "$probe/Assets/PackProbe" -maxdepth 1 -type f ! -name '*.meta' -delete
cp "$root"/eng/pack-probe/*.cs "$root"/eng/pack-probe/*.asmdef "$probe/Assets/PackProbe/"
"$unity" -batchmode -nographics -quit -projectPath "$probe" -logFile "$out/import.log"
code=$?
errors="$(grep -cE 'error CS' "$out/import.log" || true)"
if [ "$code" -ne 0 ] || [ "$errors" -ne 0 ]; then grep -E 'error CS|rror:' "$out/import.log" | sort -u | head -40 >&2; [ "$errors" -ne 0 ] || tail -30 "$out/import.log" >&2; exit 1; fi
bench="$out/probe.log"; rm -f "$bench"
"$unity" -batchmode -nographics -quit -projectPath "$probe" -executeMethod PackProbe.Bench.Run -probeLog "$bench" "$@" -logFile "$out/run.log"
code=$?
cat "$bench" 2>/dev/null
grep -E 'error BC[0-9]+|error CS' "$out/run.log" | sort -u | head -20 >&2
if [ "$code" -ne 0 ]; then grep -nE 'Exception|rror' "$out/run.log" | head -20 >&2; tail -40 "$out/run.log" >&2; fi
exit "$code"
