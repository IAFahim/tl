# Rewind open refusal (#994) — isolated native red/green

Frozen base: `1e6db19a571599198099f224904c54fccf83987f` (tree `6b224eed620dded2bd18a6b97df5ea04b0508cf5`).

This is a **proposed, unexecuted native regression**, not a release qualification. A world with 265 registered component types must still be refused by the existing 264-type limit. The defect is that an unsuccessful open leaves an installed rewind buffer and its resources behind. The proposed rollback releases the newly initialized buffer before scheduling rewind work, destroys only its internally created switch, or removes only newly installed request/handover components from a caller-owned switch. It does not change the capacity or picked-route behavior.

Two patches, from this MIT-licensed repository (see [LICENSE](../../../LICENSE)):
- `fixture.patch`: one shared test-only addition to the existing Editor assembly, `Tl.Unity.KindsPure.Tests`. Temporary generic ECS registrations are needed to exercise the real capacity boundary.
- `rollback.patch`: production-only change to `RewindRun.cs` and `TlRewind.cs`.

Do not apply the fixture to a normal branch/package installation or run it in the ordinary Editor project. A test filter does not unregister imported ECS types. Use two fresh detached worktrees, two fresh Unity-created projects, and separate Editor processes. No stress registration should enter a production package or ordinary test suite.

## Linux operator

Use an existing checkout containing the frozen base, a licensed newest Unity 7 Editor, and an exclusive, adequately resourced test slot. Set `REPO` to the local checkout, `PACKET` to the directory containing these two patches, and `UNITY` to the approved Editor executable. These commands do not publish or create branches.

```bash
set -euo pipefail
BASE=1e6db19a571599198099f224904c54fccf83987f
REPO="$(realpath "$REPO")"
PACKET="$(realpath "$PACKET")"
UNITY="$(realpath "$UNITY")"
test -x "$UNITY"
test "$(git -C "$REPO" rev-parse "$BASE^{tree}")" = 6b224eed620dded2bd18a6b97df5ea04b0508cf5
(cd "$PACKET" && sha256sum -c <<'SUM'
33b5bbea7ad9b1f8f60d3e253b9f8f9565bb4542fcf9805da00a0ae598a31ec6  fixture.patch
ac104359ce643f389d379c20bd01da6ba5e0a7ae231c699d4fc3f3e272687c55  rollback.patch
SUM
)
RUN="$(mktemp -d "${TMPDIR:-/tmp}/tl994-refusal.XXXXXXXX")"
RUN="$(realpath "$RUN")"

run_arm() {
  local arm="$1" repo="$RUN/$1/source" probe="$RUN/$1/project" out="$RUN/$1/results" tree rc=0 processes process_rc=0
  case "$arm" in
    stock) tree=5b0c5bafc076eb01aa2981e59e2452fd62b3d0e8 ;;
    fixed) tree=9c8e38ed91fbe21d2cadbaad154e59c42370cca5 ;;
    *) return 2 ;;
  esac
  mkdir "$RUN/$arm" "$out"
  git -C "$REPO" worktree add --detach "$repo" "$BASE"
  # Only the private worktree's index is changed.
  git -C "$repo" apply --check --index --whitespace=error-all "$PACKET/fixture.patch"
  git -C "$repo" apply --index --whitespace=error-all "$PACKET/fixture.patch"
  if [ "$arm" = fixed ]; then
    git -C "$repo" apply --check --index --whitespace=error-all "$PACKET/rollback.patch"
    git -C "$repo" apply --index --whitespace=error-all "$PACKET/rollback.patch"
  fi
  test "$(git -C "$repo" write-tree)" = "$tree"
  (cd "$repo" && bash tools/sync-unity.sh --check && python3 eng/unity/check-force-demo-sample.py)
  git -C "$repo" diff --exit-code
  git -C "$repo" status --short --untracked-files=all > "$out/source-status-before.txt"
  test ! -e "$probe"
  "$UNITY" -batchmode -nographics -quit -createProject "$probe" -logFile "$out/create.log"
  test -s "$probe/ProjectSettings/ProjectVersion.txt"
  cp "$probe/ProjectSettings/ProjectVersion.txt" "$out/"

  # Same non-packs Linux project recipe as eng/unity/test-com-tl-unity.sh.
  # Only the local package path is specific to this disposable arm.
  python3 - "$repo" "$probe" <<'PY'
import json, sys
from pathlib import Path
repo, probe = map(Path, sys.argv[1:])
deps = {
    "com.tl.unity": "file:" + (repo / "unity/com.tl.unity").as_posix(),
    "com.unity.burst": "1.8.25",
    "com.unity.collections": "6.7.0",
    "com.unity.entities": "6.7.0",
    "com.unity.entities.graphics": "7.0.0",
    "com.unity.test-framework": "1.6.0",
    "com.unity.test-framework.performance": "6.7.0",
    "com.unity.sdk.linux-x86_64": "1.1.1",
    "com.unity.toolchain.linux-x86_64-linux": "1.1.1",
}
(probe / "Packages/manifest.json").write_text(
    json.dumps({"dependencies": deps, "testables": ["com.tl.unity"]},
               indent=2) + "\n", encoding="utf-8")
PY

  # Use the ordinary focused Editor command (see eng/unity/compare-engines.sh).
  "$UNITY" -batchmode -nographics -projectPath "$probe" -runTests -testPlatform EditMode \
    -testFilter KindPure.RewindCapacity.RewindOpenRefusalTests.ARefusedOpenLeavesNoPartialBuffer \
    -testResults "$out/EditMode.xml" -logFile "$out/EditMode.log" || rc=$?
  printf '%s\n' "$rc" > "$out/exit.txt"
  processes="$(pgrep -af 'Unity')" || process_rc=$?
  test "$process_rc" -le 1
  while IFS= read -r line; do
    case "$line" in
      *"-projectPath $probe"*) echo "Editor still has the diagnostic project open; HOLD" >&2; return 1 ;;
    esac
  done <<< "$processes"
  git -C "$repo" diff --exit-code
  test "$(git -C "$repo" write-tree)" = "$tree"
  git -C "$repo" status --short --untracked-files=all > "$out/source-status.txt"
  cmp "$out/source-status-before.txt" "$out/source-status.txt"
  test -s "$out/EditMode.xml"
  test -s "$out/EditMode.log"
  test -s "$probe/Packages/packages-lock.json"
  cp "$probe/Packages/"{manifest.json,packages-lock.json} "$out/"
  (cd "$probe/Library/ScriptAssemblies" && sha256sum Tl.Unity.KindsPure.Tests.dll Tl.Unity.dll Tl.Core.dll) > "$out/script-assemblies.sha256"
  if grep -q 'error CS' "$out/EditMode.log" || grep -iqE 'error BC[0-9]+' "$out/EditMode.log"; then
    echo "Compiler or Burst error; retain logs, HOLD" >&2
    return 1
  fi
  if [ "$arm" = stock ]; then
    test "$rc" -ne 0
  else
    test "$rc" -eq 0
  fi
  printf 'Results: %s, Editor exit: %s; verify exact XML and markers below\n' "$out" "$rc"
}

run_arm stock
# Stop here and verify the exact expected stock failures below.
# Only after that and after the stock Editor has fully closed:
# run_arm fixed
```

Retain the before/after source-status comparison, editor version, create and test logs, original XML, exit code, actual package manifest/lock, and the actual three script assembly SHA256 identities. After stock, inspect all three exact XML result rows and the capacity/error markers below; proceed to fixed only after the intended stock red is confirmed and the process is fully terminal. The shell checks exit polarity and compile/Burst diagnostics, not the manual per-case oracle. Compare the package graphs, allowing only the distinct private local source path. Fail on any compile/import/Burst errors, missing or additional tests, skips, unexpected exception/failure locus, unexpected source changes, wrong package graph, or nonterminal Editor. Do not retry or reinterpret a different failure as the intended one. The normal whole-suite script's sentinel checker is not suitable for this intentionally filtered diagnostic and remains unchanged.

## Expected observations

Exactly three cases of `KindPure.RewindCapacity.RewindOpenRefusalTests.ARefusedOpenLeavesNoPartialBuffer(0|1|2)`. All must catch the exact original capacity exception: "The rewind buffer keeps at most 264 component types, and this world has 265. Leave some out with Leave." Both arms print `TL994_OPEN_REFUSAL` with `types=265` and these fields:

| Entry | Stock: buffers / switches / handovers / requestBuffers | Fixed |
|---|---|---|
| 0 — public Create | 1 / 1 / 2 / 1 | 0 / 0 / 1 / 0 |
| 1 — shared Open, caller switch without preexisting components | 1 / 1 / 2 / 1 | 0 / 1 / 1 / 0 |
| 2 — shared Open, caller switch with preexisting components | 1 / 1 / 2 / 1 | 0 / 1 / 2 / 1 |

Stock: **0/3 passed**, nonzero Editor exit; each failure is the named assertion "A refused open must not install a rewind buffer." Fixed: **3/3 passed**, exit 0; all `TL994_OPEN_REFUSAL_COMPLETE` markers report `noOrphan=True otherPreserved=True reopened=True`. The test verifies independent prior rewind history and same-world smaller-schema retry, not a measured native-byte leak total. Entries 1/2 isolate the same internal Open used by the authored-switch system before it consumes pending requests.

The production-only patched tree is `fa1060b08a1fe662baf705f075be2fff4b422095`. If this focused test qualifies, run all required ordinary package, portable, mirror and cross-host gates on a separate production-only checkout with the untouched original test file and a fresh normal test project. Do not carry the fixture or its TypeManager registrations into that run. No result from this packet is sufficient to declare a release.
