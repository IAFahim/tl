#!/usr/bin/env bash
set -uo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
unity="${UNITY:-$(python3 -c "import sys; sys.path.insert(0, '$root/eng/unity'); import unity_editor as u; f = u.installed(); print(f[max(f, key=u.order)].as_posix() if f else '')")}"
[ -x "$unity" ] || { echo "no installed Unity editor; set UNITY" >&2; exit 1; }
out="$root/artifacts/waiting-pulses"
mkdir -p "$out"
platform=""
if [ "$(uname -s)" = Linux ]; then
  platform=$',\n    "com.unity.sdk.linux-x86_64": "1.1.1",\n    "com.unity.toolchain.linux-x86_64-linux": "1.1.1"'
fi
prepare() {
  local probe="$1" package="$2"
  if [ ! -f "$probe/ProjectSettings/ProjectVersion.txt" ]; then
    rm -rf "$probe"
    "$unity" -batchmode -nographics -quit -createProject "$probe" -logFile "$probe.create.log" || { echo "project creation failed: $probe" >&2; return 1; }
  fi
  cat > "$probe/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.tl.unity": "file:$package",
    "com.unity.burst": "1.8.25",
    "com.unity.collections": "6.7.0",
    "com.unity.entities": "6.7.0",
    "com.unity.test-framework": "1.6.0",
    "com.unity.test-framework.performance": "6.7.0"$platform
  },
  "testables": ["com.tl.unity"]
}
JSON
  "$unity" -batchmode -nographics -quit -projectPath "$probe" -logFile "$probe.import.log" || { grep -E 'error CS' "$probe.import.log" | sort -u | head -20 >&2; return 1; }
}
package() { if [ -d "$1/unity/com.tl.unity" ]; then echo "$1/unity/com.tl.unity"; else echo "$1/com.tl.unity"; fi; }
arms="head"
prepare "$out/probe-head" "$root/unity/com.tl.unity" || exit 1
if [ -n "${TL_WAITING_BASE:-}" ]; then
  base="$out/base-src"
  rm -rf "$base"; git -C "$root" worktree prune
  git -C "$root" worktree add --detach "$base" "$TL_WAITING_BASE" >/dev/null || exit 1
  if prepare "$out/probe-base" "$(package "$base")"; then arms="base head"; else echo "base $TL_WAITING_BASE did not compile; head only" >&2; fi
fi
runs="${TL_WAITING_RUNS:-5}"
bench="$out/bench.log"
rm -f "$bench"
for run in $(seq 1 "$runs"); do
  for arm in $arms; do
    echo "arm $arm run=$run" >> "$bench"
    "$unity" -batchmode -nographics -quit -projectPath "$out/probe-$arm" -executeMethod KindGame.WaitingPulseBench.RunBatch -waitLog "$bench" -logFile "$out/run-$arm-$run.log" || { echo "bench $arm run $run failed" >&2; tail -40 "$out/run-$arm-$run.log" >&2; exit 1; }
  done
done
cat "$bench"
