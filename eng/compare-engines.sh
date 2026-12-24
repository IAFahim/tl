#!/usr/bin/env bash
set -uo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
base="${TL_COMPARE_BASE:?set TL_COMPARE_BASE to the commit to compare with}"
unity="${UNITY:-$(python3 -c "import sys; sys.path.insert(0, '$root/eng'); import unity_editor as u; f = u.installed(); print(f[max(f, key=u.order)].as_posix() if f else '')")}"
[ -x "$unity" ] || { echo "no installed Unity editor; set UNITY" >&2; exit 1; }
out="$root/artifacts/compare-engines"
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
  mkdir -p "$probe/Assets/Compare"
  cat > "$probe/Assets/Compare/Compare.asmdef" <<'JSON'
{
  "name": "Compare",
  "allowUnsafeCode": true,
  "references": ["Tl.Unity.KindsPure.Bench", "Unity.Burst", "Unity.Collections", "Unity.Mathematics", "UnityEngine.TestRunner", "UnityEditor.TestRunner"],
  "includePlatforms": ["Editor"],
  "overrideReferences": true,
  "precompiledReferences": ["nunit.framework.dll"],
  "autoReferenced": false,
  "defineConstraints": ["UNITY_INCLUDE_TESTS"]
}
JSON
  cat > "$probe/Assets/Compare/CompareRun.cs" <<'CS'
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

[BurstCompile(CompileSynchronously = true)]
public struct VectorProbe : IJob
{
    public NativeArray<int> Out;

    public void Execute()
    {
        Out[0] = Vector128.IsHardwareAccelerated ? 1 : 0;
        Out[1] = Vector256.IsHardwareAccelerated ? 1 : 0;
        Out[2] = Avx2.IsSupported ? 1 : 0;
        Out[3] = Unity.Burst.Intrinsics.X86.Avx2.IsAvx2Supported ? 1 : 0;
    }
}

public class CompareRun
{
    [NUnit.Framework.Test, NUnit.Framework.Timeout(3600000)]
    public void Measure()
    {
        using (var found = new NativeArray<int>(4, Allocator.TempJob))
        {
            new VectorProbe { Out = found }.Schedule().Complete();
            UnityEngine.Debug.Log($"TlVectors: Vector128={found[0]} Vector256={found[1]} Avx2={found[2]} BurstAvx2={found[3]}");
        }
        KernelProbe.Run();
        KindPure.PureShapeBench.RunBatch();
    }
}
CS
  cp "$root/eng/kernel-probe.cs" "$probe/Assets/Compare/KernelProbe.cs"
  "$unity" -batchmode -nographics -quit -projectPath "$probe" -logFile "$probe.import.log" || { grep -E 'error CS' "$probe.import.log" | sort -u | head -20 >&2; return 1; }
}
rm -rf "$out/base-src"; git -C "$root" worktree prune
git -C "$root" worktree add --detach "$out/base-src" "$base" >/dev/null && git -C "$out/base-src" submodule update --init --recursive >/dev/null || exit 1
prepare "$out/probe-base" "$out/base-src/com.tl.unity" || exit 1
prepare "$out/probe-head" "$root/com.tl.unity" || exit 1
bench="$out/bench.log"
rm -f "$bench"
for run in $(seq 1 "${TL_COMPARE_RUNS:-2}"); do
  for n in ${TL_COMPARE_WORKERS:-1 8}; do
    for arm in base head; do
      for mode in ${TL_COMPARE_MODES:-cell -pureSplit}; do
        [ "$mode" = cell ] && mode=""
        echo "TlCompare: arm=$arm run=$run workers=$n mode=${mode:-cell}" >> "$bench"
        "$unity" -batchmode -nographics -projectPath "$out/probe-$arm" -job-worker-count "$n" -runTests -testPlatform EditMode -testFilter CompareRun.Measure -testResults "$out/run-$arm-$run-$n$mode.xml" $mode \
          -pureLog "$bench" -pureRows "${TL_COMPARE_ROWS:-100,1000,10000}" -pureActive "${TL_COMPARE_ACTIVE:-4,40,100}" -pureWarmup 80 -pureMeasure 128 -pureRuns 3 \
          -logFile "$out/run-$arm-$run-$n$mode.log" || { echo "bench $arm run $run workers $n failed" >&2; grep -m1 -A20 '<failure>' "$out/run-$arm-$run-$n$mode.xml" >&2; grep -E 'error CS|Exception' "$out/run-$arm-$run-$n$mode.log" | sort -u | head -10 >&2; tail -40 "$out/run-$arm-$run-$n$mode.log" >&2; exit 1; }
        grep -m2 -E "^(TlVectors|TlKernels)" "$out/run-$arm-$run-$n$mode.log" >> "$bench"
        [ "$run$mode" = 1 ] && sed -n '/TlPureShape: env/,/TlPureShape: cell/p' "$out/run-$arm-$run-$n$mode.log" | grep -vE '^(KindPure|System|UnityE|UnityEngine|NUnit|\(Filename|$)|^ *at ' | cut -c1-240 | head -30 | sed 's/^/TlLog: /' >> "$bench"
      done
    done
  done
done
cat "$bench"
