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
  local probe="$1" package="$2" game="$1/Assets/Game"
  if [ ! -f "$probe/ProjectSettings/ProjectVersion.txt" ]; then
    rm -rf "$probe"
    "$unity" -batchmode -nographics -quit -createProject "$probe" -logFile "$probe.create.log" || { echo "project creation failed: $probe" >&2; return 1; }
  fi
  rm -rf "$probe/Packages/com.tl.unity" "$probe/Player" "$game" "$probe/Assets/Editor"
  mkdir -p "$probe/Packages" "$game" "$probe/Assets/Editor"
  cp -r "$package" "$probe/Packages/com.tl.unity" && rm -rf "$probe/Packages/com.tl.unity/Tests" "$probe/Packages/com.tl.unity/Tests.meta" || return 1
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
  cp "$package/Tests/KindsPure/Game/PureGame.cs" "$package/Tests/KindsPure/Harness/PureWorld.cs" "$package/Tests/KindsPure/Bench/PureShapeBench.cs" "$game/" || return 1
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
for arm in base head; do
  from="$root"
  if [ "$arm" = base ]; then
    from="$out/base-src"
    rm -rf "$from"; git -C "$root" worktree prune
    git -C "$root" worktree add --detach "$from" "$base" >/dev/null || exit 1
    cp "$root/com.tl.unity/Tests/KindsPure/Bench/PureShapeBench.cs" "$from/com.tl.unity/Tests/KindsPure/Bench/" || exit 1
  fi
  if [ "$player" = 1 ] && [ "${TL_COMPARE_REUSE:-0}" = 1 ] && [ -x "$out/player-$arm/Player/Pure.x86_64" ]; then echo "reuse: $arm"; elif [ "$player" = 1 ]; then player "$out/player-$arm" "$from/com.tl.unity" || exit 1; else prepare "$out/probe-$arm" "$from/com.tl.unity" || exit 1; fi
  echo "ready: $arm after $SECONDS s"
done
bench="$out/bench.log"
lscpu | grep -iE 'model name|cache'
free -g | head -2
command -v perf; cat /proc/sys/kernel/perf_event_paranoid
shape="-pureRows ${TL_COMPARE_ROWS:-1000,10000} -pureActive ${TL_COMPARE_ACTIVE:-4,14,40,100} -pureWarmup 80 -pureMeasure 128 -pureRuns 3"
play() {
  local arm="$1" trial="$2" run="$3" n="$4" mode="$5" flag="$5"
  [ "$mode" = cell ] && flag=""
  echo "TlCompare: arm=$arm$trial run=$run workers=$n mode=$mode" > "$bench"
  timeout 600 "$out/player-$arm/Player/Pure.x86_64" -batchmode -nographics -job-worker-count "$n" $flag -pureLibrary "$out/player-$arm/pure.tlib" -pureLog "$bench" $shape -pureTrial "${trial:-0}" -logFile "$out/play-$arm$trial-$run-$n$mode.log" \
    || { echo "player $arm$trial run $run workers $n failed" >&2; tail -60 "$out/play-$arm$trial-$run-$n$mode.log" >&2; exit 1; }
  cat "$bench"
}
cat /sys/kernel/mm/transparent_hugepage/enabled /sys/kernel/mm/transparent_hugepage/defrag
one() {
  local arm="$1" trial="$2" rows="$3" active="$4" flag="$5" name="$6"
  echo "TlCompare: arm=$arm$trial$name run=1 workers=1 mode=x" > "$bench"
  "$out/player-$arm/Player/Pure.x86_64" -batchmode -nographics -job-worker-count 1 $flag -pureLibrary "$out/player-$arm/pure.tlib" -pureLog "$bench" -pureRows "$rows" -pureActive "$active" -pureWarmup 80 -pureMeasure 256 -pureRuns 1 -pureTrial "${trial:-0}" -logFile "$out/one.log" &
  local pid=$!
  if [ -n "${7:-}" ]; then sleep 2; grep -E "Rss|AnonHuge" "/proc/$pid/smaps_rollup"; fi
  wait $pid || { tail -40 "$out/one.log"; exit 1; }
  cat "$bench"
}
for run in $(seq 1 "${TL_COMPARE_RUNS:-2}"); do
  for flag in "" -pureSplit; do
    for order in alone up down; do
      case $order in alone) shapes="14";; up) shapes="14,40,100";; down) shapes="100,40,14";; esac
      for rows in 10000 50000; do
        one base "" $rows $shapes "$flag" "$order"
        for trial in $TL_COMPARE_TRIALS; do one head "$trial" $rows $shapes "$flag" "$order"; done
      done
    done
  done
done
one base "" 50000 14 "" huge show
one head 0 50000 14 "" huge show
