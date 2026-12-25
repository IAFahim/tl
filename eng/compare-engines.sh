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
        var all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly;
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-pureJobs") >= 0)
            foreach (var method in typeof(Unity.Entities.ArchetypeChunk).GetMethods(all))
                UnityEngine.Debug.Log("TlApi: " + (method.IsPublic ? "public " : "hidden ") + method);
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
  "$unity" -batchmode -nographics -quit -projectPath "$probe" -executeMethod BuildPure.Build -logFile "$probe.build.log" \
    || { grep -E 'error CS|error:|Exception|PURE|Error building|BuildFailed' "$probe.build.log" | sort -u | head -40 >&2; tail -60 "$probe.build.log" >&2; return 1; }
  grep -h '^PURE' "$probe.build.log" | sort -u
}
arms="${TL_COMPARE_ARMS:-base head}"
player="${TL_COMPARE_PLAYER:-0}"
for arm in $arms; do
  from="$root"
  if [ "$arm" != head ]; then
    from="$out/$arm-src"
    commit=HEAD; [ "$arm" = base ] && commit="$base"
    rm -rf "$from"; git -C "$root" worktree prune
    git -C "$root" worktree add --detach "$from" "$commit" >/dev/null && git -C "$from" submodule update --init --recursive >/dev/null || exit 1
    [ "$arm" = base ] || git -C "$from" apply --binary "$root/eng/variants/$arm.patch" || exit 1
    cp "$root/com.tl.unity/Tests/KindsPure/Bench/PureShapeBench.cs" "$from/com.tl.unity/Tests/KindsPure/Bench/" || exit 1
  fi
  if [ "$player" = 1 ]; then player "$out/player-$arm" "$from/com.tl.unity" || exit 1; else prepare "$out/probe-$arm" "$from/com.tl.unity" || exit 1; fi
  echo "ready: $arm"
done
bench="$out/bench.log"
for run in $(seq 1 "${TL_COMPARE_RUNS:-2}"); do
  for n in ${TL_COMPARE_WORKERS:-1 8}; do
    for arm in $arms; do
      for mode in ${TL_COMPARE_MODES:-cell -pureSplit}; do
        echo "TlCompare: arm=$arm run=$run workers=$n mode=$mode" > "$bench"
        flag="$mode"; [ "$mode" = cell ] && flag=""
        shape="-pureRows ${TL_COMPARE_ROWS:-1000,10000} -pureActive ${TL_COMPARE_ACTIVE:-4,14,40,100} -pureWarmup 80 -pureMeasure 128 -pureRuns 3"
        if [ "$player" = 1 ]; then
          "$out/player-$arm/Player/Pure.x86_64" -batchmode -nographics -job-worker-count "$n" $flag -pureLibrary "$out/player-$arm/pure.tlib" -pureLog "$bench" $shape -logFile "$out/play-$arm-$run-$n$mode.log" \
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
grep -hs '^TlApi:' "$out"/run-*.log | sort -u
