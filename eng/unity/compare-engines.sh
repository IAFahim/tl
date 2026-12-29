#!/usr/bin/env bash
set -uo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
base="${TL_COMPARE_BASE:?set TL_COMPARE_BASE to the commit to compare with}"
unity="${UNITY:-$(python3 -c "import sys; sys.path.insert(0, '$root/eng/unity'); import unity_editor as u; f = u.installed(); print(f[max(f, key=u.order)].as_posix() if f else '')")}"
[ -x "$unity" ] || { echo "no installed Unity editor; set UNITY" >&2; exit 1; }
out="$root/artifacts/compare-engines"
mkdir -p "$out"
platform=""
if [ "$(uname -s)" = Linux ]; then
  platform=$',\n    "com.unity.sdk.linux-x86_64": "1.1.1",\n    "com.unity.toolchain.linux-x86_64-linux": "1.1.1"'
fi
package_root() {
  local checkout="$1"
  if [ -d "$checkout/unity/com.tl.unity" ] && [ ! -d "$checkout/com.tl.unity" ]; then
    printf '%s\n' "$checkout/unity/com.tl.unity"
  elif [ -d "$checkout/com.tl.unity" ] && [ ! -d "$checkout/unity/com.tl.unity" ]; then
    printf '%s\n' "$checkout/com.tl.unity"
  else
    printf 'Expected exactly one com.tl.unity package in %s\n' "$checkout" >&2
    return 1
  fi
}
benchmark_folder() {
  local package="$1" legacy="$1/Tests/KindsPure" flat="$1/Tl.Unity.KindsPure" flat_bench="$1/Tl.Unity.KindsPure.Bench"
  local kinds benchmark source
  if [ -e "$legacy" ]; then
    if [ -e "$flat" ] || [ -e "$flat_bench" ]; then
      printf 'Ambiguous KindsPure layout in %s\n' "$package" >&2
      return 1
    fi
    kinds="$legacy"
    benchmark="$legacy/Bench"
  else
    kinds="$flat"
    benchmark="$flat_bench"
  fi
  for source in "$kinds/Tl.Unity.KindsPure.asmdef" "$benchmark/Tl.Unity.KindsPure.Bench.asmdef" \
    "$kinds/Game/PureGame.cs" "$kinds/Harness/PureWorld.cs" "$benchmark/PureShapeBench.cs"; do
    if [ ! -f "$source" ]; then
      printf 'Missing benchmark source or assembly definition: %s\n' "$source" >&2
      return 1
    fi
  done
  printf '%s\n' "$benchmark"
}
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
  "references": ["Tl.Unity.KindsPure.Bench", "Unity.Entities", "Unity.Collections", "UnityEngine.TestRunner", "UnityEditor.TestRunner"],
  "includePlatforms": ["Editor"],
  "overrideReferences": true,
  "precompiledReferences": ["nunit.framework.dll"],
  "autoReferenced": false,
  "defineConstraints": ["UNITY_INCLUDE_TESTS"]
}
JSON
  cat > "$probe/Assets/Compare/CompareRun.cs" <<'CS'
public class CompareRun
{
    [NUnit.Framework.Test, NUnit.Framework.Timeout(3600000)]
    public void Measure()
    {
        KindPure.PureShapeBench.RunBatch();
    }
}
CS
  "$unity" -batchmode -nographics -quit -projectPath "$probe" -logFile "$probe.import.log" || { grep -E 'error CS' "$probe.import.log" | sort -u | head -20 >&2; return 1; }
}
player() {
  local probe="$1" package="$2" benchmark="$3" game="$1/Assets/Game" embedded="$1/Packages/com.tl.unity"
  local kinds="$package/Tl.Unity.KindsPure"
  if [ "$benchmark" = "$package/Tests/KindsPure/Bench" ]; then
    kinds="$package/Tests/KindsPure"
  fi
  if [ ! -f "$probe/ProjectSettings/ProjectVersion.txt" ]; then
    rm -rf "$probe"
    "$unity" -batchmode -nographics -quit -createProject "$probe" -logFile "$probe.create.log" || { echo "project creation failed: $probe" >&2; return 1; }
  fi
  rm -rf "$embedded" "$probe/Player" "$game" "$probe/Assets/Editor"
  mkdir -p "$probe/Packages" "$game" "$probe/Assets/Editor"
  cp -r "$package" "$embedded" || return 1
  if [ "$kinds" = "$package/Tests/KindsPure" ]; then
    rm -rf "$embedded/Tests" "$embedded/Tests.meta" || return 1
  else
    python3 - "$embedded" <<'PY' || return 1
import json, pathlib, shutil, sys

pkg = pathlib.Path(sys.argv[1])
for asm in list(pkg.glob("*/*.asmdef")):
    data = json.loads(asm.read_text(encoding="utf-8-sig"))
    if "UNITY_INCLUDE_TESTS" in data.get("defineConstraints", []):
        shutil.rmtree(asm.parent, ignore_errors=True)
        meta = pkg / (asm.parent.name + ".meta")
        if meta.exists(): meta.unlink()
PY
  fi
  cat > "$probe/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.unity.burst": "1.8.25",
    "com.unity.collections": "6.7.0",
    "com.unity.entities": "6.7.0"$platform
  }
}
JSON
  rm -f "$probe/Packages/packages-lock.json"
  cp "$kinds/Game/PureGame.cs" "$kinds/Harness/PureWorld.cs" "$benchmark/PureShapeBench.cs" "$game/" || return 1
  echo "-define:TL_BENCH_PLAYER" > "$game/csc.rsp"
  cat > "$game/Tl.Unity.KindsPure.Bench.asmdef" <<'JSON'
{
  "name": "Tl.Unity.KindsPure.Bench",
  "references": ["Tl.Core", "Tl.Unity", "Tl.Unity.Bake", "Unity.Burst", "Unity.Collections", "Unity.Entities", "Unity.Mathematics"],
  "allowUnsafeCode": true,
  "autoReferenced": true
}
JSON
  cat > "$game/link.xml" <<'XML'
<linker><assembly fullname="Tl.Unity" preserve="all"/><assembly fullname="Tl.Unity.KindsPure.Bench" preserve="all"/></linker>
XML
  cat > "$game/PureRun.cs" <<'CS'
namespace KindPure
{
    static class PureRun
    {
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (UnityEngine.Application.isEditor) return;
            var code = 0;
            try { PureShapeBench.RunBatch(); }
            catch (System.Exception e) { UnityEngine.Debug.LogException(e); code = 1; }
            UnityEngine.Application.Quit(code);
        }
    }
}
CS
  cat > "$probe/Assets/Editor/BuildPure.cs" <<'CS'
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildPure
{
    public static void Build()
    {
        System.IO.File.WriteAllBytes("pure.tlib", KindPure.PureShapeBench.Library(KindPure.PureShapeBench.LiveTracks));
        EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), "Assets/Pure.unity");
        var windows = Application.platform == RuntimePlatform.WindowsEditor;
        var target = windows ? BuildTarget.StandaloneWindows64 : BuildTarget.StandaloneLinux64;
        var variations = System.IO.Path.Combine(BuildPipeline.GetPlaybackEngineDirectory(target, BuildOptions.None), "Variations");
        foreach (var one in System.IO.Directory.GetDirectories(variations)) Debug.Log("PURE variation " + System.IO.Path.GetFileName(one));
        if (System.IO.Directory.GetDirectories(variations, "*nondevelopment_il2cpp").Length != 0)
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Standalone, Il2CppCompilerConfiguration.Release);
        }
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Pure.unity" }, locationPathName = "Player/Pure" + (windows ? ".exe" : ".x86_64"), target = target });
        Debug.Log("PURE BUILD " + report.summary.result + " backend=" + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone));
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
CS
  timeout 1200 "$unity" -batchmode -nographics -quit -projectPath "$probe" -executeMethod BuildPure.Build -logFile "$probe.build.log" \
    || { grep -E 'error CS|error:|Exception|PURE|Error building|BuildFailed' "$probe.build.log" | sort -u | head -40 >&2; tail -60 "$probe.build.log" >&2; return 1; }
  grep -h '^PURE' "$probe.build.log" | sort -u
}
player="${TL_COMPARE_PLAYER:-0}"
head_package="$(package_root "$root")" || exit 1
head_benchmark="$(benchmark_folder "$head_package")" || exit 1
for arm in base head; do
  package="$head_package"
  benchmark="$head_benchmark"
  if [ "$arm" = base ]; then
    from="$out/base-src"
    rm -rf "$from"; git -C "$root" worktree prune
    git -C "$root" worktree add --detach "$from" "$base" >/dev/null || exit 1
    package="$(package_root "$from")" || exit 1
    benchmark="$(benchmark_folder "$package")" || exit 1
    cp "$head_benchmark/PureShapeBench.cs" "$benchmark/" || exit 1
  fi
  if [ "$player" = 1 ]; then
    player "$out/player-$arm" "$package" "$benchmark" || exit 1
  else
    prepare "$out/probe-$arm" "$package" || exit 1
  fi
  echo "ready: $arm after $SECONDS s"
done
bench="$out/bench.log"
for run in $(seq 1 "${TL_COMPARE_RUNS:-2}"); do
  for n in ${TL_COMPARE_WORKERS:-1 8}; do
    for arm in base head; do
      for mode in ${TL_COMPARE_MODES:-cell -pureSplit}; do
        echo "TlCompare: arm=$arm run=$run workers=$n mode=$mode" > "$bench"
        flag="$mode"; [ "$mode" = cell ] && flag=""
        active="${TL_COMPARE_ACTIVE:-4,14,40,100}"
        [ $((run % 2)) = 1 ] || active="$(echo "$active" | tr , '\n' | tac | paste -sd,)"
        shape="-pureRows ${TL_COMPARE_ROWS:-1000,10000} -pureActive $active -pureWarmup 80 -pureMeasure 128 -pureRuns 3"
        if [ "$player" = 1 ]; then
          timeout 600 "$out/player-$arm/Player/Pure.x86_64" -batchmode -nographics -job-worker-count "$n" $flag -pureLibrary "$out/player-$arm/pure.tlib" -pureLog "$bench" $shape -logFile "$out/play-$arm-$run-$n$mode.log" \
            || { echo "player $arm run $run workers $n failed" >&2; tail -60 "$out/play-$arm-$run-$n$mode.log" >&2; exit 1; }
          cat "$bench"
          continue
        fi
        "$unity" -batchmode -nographics -projectPath "$out/probe-$arm" -job-worker-count "$n" -runTests -testPlatform EditMode -testFilter CompareRun.Measure -testResults "$out/run-$arm-$run-$n$mode.xml" $flag \
          -pureLog "$bench" $shape \
          -logFile "$out/run-$arm-$run-$n$mode.log" || { echo "bench $arm run $run workers $n failed" >&2; grep -m1 -A20 '<failure>' "$out/run-$arm-$run-$n$mode.xml" >&2; grep -E 'error CS|Exception' "$out/run-$arm-$run-$n$mode.log" | sort -u | head -10 >&2; tail -40 "$out/run-$arm-$run-$n$mode.log" >&2; exit 1; }
        cat "$bench"
      done
    done
  done
done
