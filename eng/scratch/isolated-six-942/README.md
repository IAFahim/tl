# TL #942: frozen original six, one-shape-per-Editor functional control only

The [actual combined-selector pair](https://github.com/IAFahim/studio/issues/90#issuecomment-8276460377) was stopped after one VM pair. All six logical digests matched and dense32's maps matched. Five later shapes had a single physical slot mismatch already in MAP_START (stock19047 vs candidate1090): dense256 owner31, dense1024 owner111, sparse1 owner966, sparse2-adjacent actor28, sparse2-far actor498. Stock exit0; candidate terminal receipt but no actual captured exit. Preserve that pair's raw receipts (stock SHA256 a649b6afb0e76b22d5d644ff24f88ec17cd4dfb6ba92fc7851448cbca15b86cc; candidate SHA256 78047d722936874284b57ac57640061a4587ca17876e07f194196f6864c505dc) and logs. It earns zero timing credit.

This **separate untimed control** tests the proposed fresh-process isolation hypothesis. It does not prove a relationship between prior World disposal and entity allocation. Each of six public entry methods selects exactly one original shape, once per arm, in a fresh Editor process. There is no call to RunSixTimed, clock, Stopwatch, allocator calibration, managed allocation counter, timing sample, or performance threshold in the new fixture or reader. The same original initialization, Pick/Apply/StopInstance/Start sequences, 12 prewarm rounds, per-round route/pending/live invariants, complete physical start/end maps, raw digest and canonical logical oracle remain. Actual completed warm and checked-round counters are reported. The only process metadata added is identity (PID and entry), not time. Do not repeat the old timed path, separate mixed/small/large cost studies, or request timings from this VM.

Obtain independent permission for this exact functional control on the authorized licensed Linux x64 Editor machine. A VM is eligible for this content check only; no physical quiet-host claim. Preserve the existing machine reservation, lock, resources, same worker/affinity/package profile and owner restrictions; do not run multiple Editors concurrently. No workflow, publishing, push, package changes, or owner branch mutation.

## Exact frozen inputs

- Stock `60b75cd0a83d6e25302e01eef9f157c8e9bb1edd`, tree `fa1060b08a1fe662baf705f075be2fff4b422095`, resolver `67985c9b6cc96f0f3194c1d8e2ace41979c6666a`, package subtree `12a3865fa1bfb81db401142b8345e63b07dbdebd`.
- Candidate `fcfa6a5c941b273eb5f61114e26e8760f12a8e3a`, tree `7a4939472f8ba3a59423b0b99a0225b3d3d806f7`, resolver `4312003bfec1781ad933b9742127ef7c90927470`, package subtree `b945249d7a43d97a467c3ba97be58764f313ce17`. Parents stock then `b292d7adb3fb13a9c450816d0bf61fd94a021f0d`.
- Both retain Motion gitlink `3c7293f7e308b0baf9f662c7bc88eb91774e7ee6` and shipped analyzers `61ef1a13ebc07ed659edc81fa02fb101b5ae0d3a` and `128eff84bbe053ecd603971cb94490c5d68e8459`.
- Derived from [public frozen six guide/fixture 446a6bc9](https://github.com/IAFahim/tl/tree/446a6bc9f32621276b88ca41c7b9abb0dad4feb8/eng/scratch/original-six-942), old Bench a0a01952. The old timing leaves are not installed or edited. New adjacent `tl942-original-six-control.patch` 34296 bytes, SHA256 `6fbe21eda549058918949fcf78e8ba8e257a9e26c6cc85877588d571ae600e1b`, adds only these three diagnostic leaves:

| File under eng/unity/picked-route-six-control | Bytes | Git blob | SHA256 |
|---|---:|---|---|
| Bench.cs | 17875 | 8b3da93303ecffb0ab3d5a4556473f59b0dbfc89 | ea5fb7f3383cdd4517899831913a8b3fcc460152980b409887e8b348e51f1630 |
| Tl.Unity.PickedRouteCost.asmdef | 277 | 322fc2374a65eabe6742c8d6fa62e0e52f164a82 | b59d2e6a123fa835189b91d460f3144c4825b8a361cd26c17f7d99c90f288301 |
| verify_control.py | 14548 | 75e31c8dd33699b170bb3e3754af75e70fd469ef | 1f7f17d5aab53537e82a5a10229bb46d0e13d1047ef2f8b73a7bffcd6a6a9d2e |

## Materialize exact disposable source

Set canonical absolute `REPO`, `RUN` (new owned existing empty directory outside the repository) and `PATCH` (adjacent verified control patch). Use a clean full checkout with both exact commit objects and package objects already available. No fetch, branch, commit or push. Never apply this patch over the prior timed worktrees.

```bash
(
  set -euo pipefail
  export GIT_NO_LAZY_FETCH=1 GIT_TERMINAL_PROMPT=0 GIT_OPTIONAL_LOCKS=0
  test "$(realpath "$REPO")" = "$REPO"
  test "$(realpath "$RUN")" = "$RUN"
  test "$(realpath "$PATCH")" = "$PATCH"
  test -d "$RUN"
  test ! -L "$RUN"
  case "$RUN/" in "$REPO/"*) exit 1;; esac
  case "$REPO/" in "$RUN/"*) exit 1;; esac
  test -z "$(git -C "$REPO" status --porcelain=v1 --untracked-files=all)"
  test -z "$(find "$RUN" -mindepth 1 -maxdepth 1 -print -quit)"
  printf '%s  %s\n' '6fbe21eda549058918949fcf78e8ba8e257a9e26c6cc85877588d571ae600e1b' "$PATCH" | sha256sum -c -
  base=60b75cd0a83d6e25302e01eef9f157c8e9bb1edd
  head=fcfa6a5c941b273eb5f61114e26e8760f12a8e3a
  test "$(git -C "$REPO" rev-parse "$base^{tree}")" = fa1060b08a1fe662baf705f075be2fff4b422095
  test "$(git -C "$REPO" rev-parse "$head^{tree}")" = 7a4939472f8ba3a59423b0b99a0225b3d3d806f7
  test "$(git -C "$REPO" rev-parse "$head^1")" = "$base"
  test "$(git -C "$REPO" rev-parse "$head^2")" = b292d7adb3fb13a9c450816d0bf61fd94a021f0d
  for arm in stock cached; do
    test ! -e "$RUN/$arm"
    test ! -L "$RUN/$arm"
  done
  git -C "$REPO" worktree add --detach "$RUN/stock" "$base"
  git -C "$REPO" worktree add --detach "$RUN/cached" "$head"
  for arm in stock cached; do
    (
      cd "$RUN/$arm"
      case "$arm" in
        stock) commit=$base; tree=fa1060b08a1fe662baf705f075be2fff4b422095; staged=36ee26762765c9f28a1670c7b669e225f73dfca5; resolver=67985c9b6cc96f0f3194c1d8e2ace41979c6666a; package=12a3865fa1bfb81db401142b8345e63b07dbdebd ;;
        cached) commit=$head; tree=7a4939472f8ba3a59423b0b99a0225b3d3d806f7; staged=f02009bb0c0718e429be07c2da10d266d69bacd3; resolver=4312003bfec1781ad933b9742127ef7c90927470; package=b945249d7a43d97a467c3ba97be58764f313ce17 ;;
      esac
      test "$(git rev-parse HEAD)" = "$commit"
      test "$(git rev-parse 'HEAD^{tree}')" = "$tree"
      test "$(git write-tree)" = "$tree"
      test -z "$(git status --porcelain=v1 --untracked-files=all)"
      test "$(git rev-parse HEAD:unity/com.tl.unity)" = "$package"
      test "$(git hash-object unity/com.tl.unity/Tl.Unity/Library/TlRequestResolveSystem.cs)" = "$resolver"
      test "$(git rev-parse HEAD:packs/Motion)" = 3c7293f7e308b0baf9f662c7bc88eb91774e7ee6
      test "$(git hash-object unity/com.tl.unity/Tl.Unity.Generate.Plain/Tl.Gen.Plain.dll)" = 61ef1a13ebc07ed659edc81fa02fb101b5ae0d3a
      test "$(git hash-object unity/com.tl.unity/Tl.Unity/Tl.Gen.Unity.dll)" = 128eff84bbe053ecd603971cb94490c5d68e8459
      test ! -e eng/unity/picked-route-six-control
      test ! -L eng/unity/picked-route-six-control
      git apply --check --index --whitespace=error-all "$PATCH"
      git apply --index "$PATCH"
      git diff --cached --check
      git diff --exit-code
      test "$(git write-tree)" = "$staged"
      test "$(git diff --cached --name-only)" = "$(printf '%s\n' eng/unity/picked-route-six-control/Bench.cs eng/unity/picked-route-six-control/Tl.Unity.PickedRouteCost.asmdef eng/unity/picked-route-six-control/verify_control.py)"
      test "$(git hash-object eng/unity/picked-route-six-control/Bench.cs)" = 8b3da93303ecffb0ab3d5a4556473f59b0dbfc89
      test "$(git hash-object eng/unity/picked-route-six-control/Tl.Unity.PickedRouteCost.asmdef)" = 322fc2374a65eabe6742c8d6fa62e0e52f164a82
      test "$(git hash-object eng/unity/picked-route-six-control/verify_control.py)" = 75e31c8dd33699b170bb3e3754af75e70fd469ef
      git status --porcelain=v1 --untracked-files=all > "$RUN/$arm-source-before.txt"
      git ls-tree -r "$tree" -- unity/com.tl.unity > "$RUN/$arm-package-source.txt"
    )
  done
)
```

In two new isolated projects, use the same approved Linux x64 Unity 7000.0.0b2, Burst 2.0.0, actual resolved Entities/Entities Graphics/Collections 7.0.0 manifest/lock and fixture profile as the previous control. Import only each exact frozen package subtree (e.g. a local git archive of the verified commit, with the actual source inventory checked) and approved dependencies. Do not reuse the prior timed/small/large project Library, alter package files, use mutable ref, or import an old timed Bench. Verify actual package closure and shipped analyzers, clean import/build, actual compiler/Burst execution and loaded DLL identities (later receipt reader binds the live assembly paths/hashes, not source lineage by itself). Copy only the new Bench.cs and same asmdef from the matching staged source to absent `Assets/RouteCost/Editor` paths; let Unity create metadata. Keep verify_control.py outside Unity. Keep both new project source/fixture/lock and real built DLLs unchanged throughout the following control. Use the existing approved diagnostic synchronous Burst, safety off, job debugger off, leaks disabled settings as before; no new host flags, native calibration, resource or policy change. No parallel Editor import/run. Retain old adverse projects and logs unchanged.

## One authorized functional control, exactly 12 fresh Editor processes

Set canonical absolute executable `UNITY_EDITOR` (actual Editor binary, not a launcher script that exits before the real process) and two distinct canonical absolute new `STOCK_PROJECT` and `CANDIDATE_PROJECT`. Their actual source/lock/import receipts must have been approved independently. Retain the real owner lock throughout. Use the following block directly in Bash; its one predetermined sequence is not conditional on logical/physical map outcomes. Each child is started once, explicitly waited, and its exit recorded immediately. Do not rerun any entry. No elapsed-time or clock capture is used. On nonzero exit, interrupted wait, missing actual receipt or log, lost process ownership, or unexpected source/build change, stop and preserve partial evidence. A terminal receipt alone is not a process exit. If interrupted, do not release the owner's machine slot or start another Editor until the owned process is independently confirmed terminal; do not kill a foreign Editor. Run all 12 only if the prior processes genuinely complete successfully.

```bash
(
  set -euo pipefail
  test "$(realpath "$RUN")" = "$RUN"
  test "$(realpath "$UNITY_EDITOR")" = "$UNITY_EDITOR"
  test -x "$UNITY_EDITOR"
  test -f "$UNITY_EDITOR"
  test ! -L "$UNITY_EDITOR"
  for project in "$STOCK_PROJECT" "$CANDIDATE_PROJECT"; do
    test "$(realpath "$project")" = "$project"
    test -d "$project"
    test ! -L "$project"
    printf '%s  %s\n' 'ea5fb7f3383cdd4517899831913a8b3fcc460152980b409887e8b348e51f1630' "$project/Assets/RouteCost/Editor/Bench.cs" 'b59d2e6a123fa835189b91d460f3144c4825b8a361cd26c17f7d99c90f288301' "$project/Assets/RouteCost/Editor/Tl.Unity.PickedRouteCost.asmdef" | sha256sum -c -
    test -f "$project/Library/ScriptAssemblies/Tl.Unity.dll"
    test -f "$project/Library/ScriptAssemblies/Tl.Unity.PickedRouteCost.dll"
  done
  test "$STOCK_PROJECT" != "$CANDIDATE_PROJECT"
  case "$STOCK_PROJECT/" in "$CANDIDATE_PROJECT/"*) exit 1;; esac
  case "$CANDIDATE_PROJECT/" in "$STOCK_PROJECT/"*) exit 1;; esac
  RESULTS="$RUN/results"
  test ! -e "$RESULTS"
  test ! -L "$RESULTS"
  for project in "$STOCK_PROJECT" "$CANDIDATE_PROJECT"; do
    case "$RESULTS/" in "$project/"*) exit 1;; esac
    case "$project/" in "$RESULTS/"*) exit 1;; esac
  done
  mkdir "$RESULTS"

  one() {
    ordinal=$1 shape=$2 entry=$3 arm=$4
    case "$arm" in
      stock) project=$STOCK_PROJECT; resolver=67985c9b6cc96f0f3194c1d8e2ace41979c6666a ;;
      cached) project=$CANDIDATE_PROJECT; resolver=4312003bfec1781ad933b9742127ef7c90927470 ;;
      *) exit 1 ;;
    esac
    dir="$RESULTS/$(printf '%02d' "$ordinal")-$shape-$arm"
    test ! -e "$dir"
    test ! -L "$dir"
    mkdir "$dir"
    "$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$project" \
      -logFile "$dir/editor.log" -executeMethod "RouteCost.Bench.$entry" \
      -routeControlArm "$arm" -routeControlOrdinal "$ordinal" \
      -routeControlResolver "$resolver" -routeControlOut "$dir/receipt.txt" &
    pid=$!
    if wait "$pid"; then rc=0; else rc=$?; fi
    python3 -I -B - "$dir" "$ordinal" "$shape" "$entry" "$arm" "$project" "$pid" "$rc" <<'PY'
import hashlib, json, sys
from pathlib import Path
d, ordinal, shape, entry, arm, project, pid, rc = sys.argv[1:]
d = Path(d)
assert d.is_absolute() and d.resolve() == d and d.is_dir() and not d.is_symlink()
def hash_file(p):
    if not p.is_file() or p.is_symlink() or p.resolve() != p:
        return None
    h = hashlib.sha256()
    with p.open("rb") as f:
        for block in iter(lambda: f.read(65536), b""):
            h.update(block)
    return h.hexdigest()
r = dict(schema="tl942-one-shape-control-v1", ordinal=int(ordinal), shape=shape,
         entry=entry, arm=arm, project=project, pid=int(pid), exitCode=int(rc),
         logSHA256=hash_file(d/"editor.log"), receiptSHA256=hash_file(d/"receipt.txt"))
with (d/"run.json").open("x", encoding="utf-8") as f:
    json.dump(r, f, sort_keys=True)
    f.write("\n")
PY
    printf 'CONTROL_EXIT %s %s %s %s\n' "$ordinal" "$shape" "$arm" "$rc"
    test "$rc" = 0
    test -s "$dir/editor.log"
    test -s "$dir/receipt.txt"
    test "$(tail -n 1 "$dir/receipt.txt")" = SIX_CONTROL_COMPLETE
  }

  one 1 dense32 RunDense32 stock
  one 2 dense32 RunDense32 cached
  one 3 dense256 RunDense256 stock
  one 4 dense256 RunDense256 cached
  one 5 dense1024 RunDense1024 stock
  one 6 dense1024 RunDense1024 cached
  one 7 sparse1 RunSparse1 stock
  one 8 sparse1 RunSparse1 cached
  one 9 sparse2-adjacent RunSparse2Adjacent stock
  one 10 sparse2-adjacent RunSparse2Adjacent cached
  one 11 sparse2-far RunSparse2Far stock
  one 12 sparse2-far RunSparse2Far cached
)
```

Each receipt contains exactly one ENV with actual selected shape/method/ordinal/process PID, two loaded assembly identities, CONTROL_SOURCE, MAP_START (every row), one CONTROL summary with actual 12 warm and checked-round census, MAP (every same row), and one SIX_CONTROL_COMPLETE. No timers, samples, rates or allocation results. Each line count is 2*rows+6 (8,804 lines per arm, 17,608 in both). The six checked phases comprise 320 rounds and 53,408 selected starts per arm, plus 72 warm rounds and 15,804 warm selected starts (separate initial 4,384 starts). These counts are workload identity only:

| Shape | Rows | Changed | Checked rounds | Checked starts | Receipt lines | Expected logical digest |
|---|---:|---:|---:|---:|---:|---|
| dense32 | 32 | 32 | 128 | 4096 | 70 | 5E02F1ADE7C8D7A5 |
| dense256 | 256 | 256 | 64 | 16384 | 518 | EAE6A765D1B6C2E5 |
| dense1024 | 1024 | 1024 | 32 | 32768 | 2054 | D90C00D97B0A52C5 |
| sparse1 | 1024 | 1 | 32 | 32 | 2054 | 31B4BDDF8E2B5C65 |
| sparse2-adjacent | 1024 | 2 | 32 | 64 | 2054 | 385FC04A8F6A60E5 |
| sparse2-far | 1024 | 2 | 32 | 64 | 2054 | D90D87767D987265 |

After actual zero exits and all 12 receipts, recheck each staged source and inventory, package lock and actual loaded DLL/compiler/Burst evidence, no old timed asset or recompile drift, original fixture/status. Reader checks all 12 actual process record identities/exit0 and log/receipt hashes, distinct PIDs and file identities, exact ordered shape/arm, same profile and within-arm DLLs, separate arm product hashes, final rehash of all 36 raw files and both fixture/assembly pairs. It independently recomputes each key1 and raw/logical digest including full physical maps, full rows and versions even for sparse unselected rows. The files do not by themselves prove actual OS scheduling, licensing, loaded-source lineage or process creation; the operator's direct command/wait and project/source evidence remain mandatory. No hidden machine-specific path or private input.

```bash
(
  set -euo pipefail
  for arm in stock cached; do
    (
      cd "$RUN/$arm"
      test "$(git rev-parse HEAD)" = "$(case "$arm" in stock) printf '%s' 60b75cd0a83d6e25302e01eef9f157c8e9bb1edd;; cached) printf '%s' fcfa6a5c941b273eb5f61114e26e8760f12a8e3a;; esac)"
      test "$(git write-tree)" = "$(case "$arm" in stock) printf '%s' 36ee26762765c9f28a1670c7b669e225f73dfca5;; cached) printf '%s' f02009bb0c0718e429be07c2da10d266d69bacd3;; esac)"
      git diff --exit-code
      git status --porcelain=v1 --untracked-files=all > "$RUN/$arm-source-after.txt"
      cmp "$RUN/$arm-source-before.txt" "$RUN/$arm-source-after.txt"
    )
  done
  printf '%s  %s\n' '6fbe21eda549058918949fcf78e8ba8e257a9e26c6cc85877588d571ae600e1b' "$PATCH" '1f7f17d5aab53537e82a5a10229bb46d0e13d1047ef2f8b73a7bffcd6a6a9d2e' "$RUN/stock/eng/unity/picked-route-six-control/verify_control.py" '1f7f17d5aab53537e82a5a10229bb46d0e13d1047ef2f8b73a7bffcd6a6a9d2e' "$RUN/cached/eng/unity/picked-route-six-control/verify_control.py" | sha256sum -c -
  python3 -I -B "$RUN/stock/eng/unity/picked-route-six-control/verify_control.py" \
    --results "$RUN/results" --stock-project "$STOCK_PROJECT" --candidate-project "$CANDIDATE_PROJECT"
)
```

Exit0 / CONTROL_PHYSICAL_MAP_MATCHED means all 12 complete, all six logical and physical maps match; this supports only the fresh-process functional hypothesis on this exact machine/pair. Exit1 / HOLD_PHYSICAL_MAP_MISMATCH means both complete valid logical receipts but at least one full map differs; preserve actual rows and report mismatch, no rerun. Exit2 / HOLD_INVALID_OR_INCOMPLETE_CONTROL means missing, nonzero exit, stale or invalid proof. Any omitted owner/source/loader obligation also HOLD regardless of reader. Retain all evidence, no auto cleanup; leave the former mismatched timing pair exactly as recorded. Share only sanitized numerical/map difference and commit/product/fixture hashes, complete exit and receipt/log hashes; no machine-local paths, machine identifiers or raw logs. Every result has notCostQualification=true and creditedCostPairs=0. No cost, native memory, allocator, whole-frame or merge credit.
