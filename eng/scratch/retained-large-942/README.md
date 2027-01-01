# TL #942: 992 retained, 32 replaced

The [32-row retained-route comparison and clean import](https://github.com/IAFahim/studio/issues/90#issuecomment-8275208604) passed on the exact pair below. This follow-up is only the **1,024-row, 992 retained, 32 replaced** shape, whose earlier measurements did not establish matched physical inputs. The small case is already complete; do not repeat it, the original six cases, or the old mixed selector. No new result is claimed by this packet.

## Exact product and diagnostic inputs

- Stock direct commit `60b75cd0a83d6e25302e01eef9f157c8e9bb1edd`, tree `fa1060b08a1fe662baf705f075be2fff4b422095`, resolver `67985c9b6cc96f0f3194c1d8e2ace41979c6666a`.
- Candidate direct commit `fcfa6a5c941b273eb5f61114e26e8760f12a8e3a`, tree `7a4939472f8ba3a59423b0b99a0225b3d3d806f7`, resolver `4312003bfec1781ad933b9742127ef7c90927470`. This published commit has parents stock and `b292d7adb3fb13a9c450816d0bf61fd94a021f0d`, with three changed paths relative to stock. Do not re-merge or use the older PR head as the candidate.
- Both products retain Motion gitlink `3c7293f7e308b0baf9f662c7bc88eb91774e7ee6` and tracked analyzers `61ef1a13ebc07ed659edc81fa02fb101b5ae0d3a` (Tl.Gen.Plain.dll) and `128eff84bbe053ecd603971cb94490c5d68e8459` (Tl.Gen.Unity.dll).
- The adjacent `tl942-large-retained.patch` is 51,475 bytes, SHA-256 `d686366811a68963e5d7157ef73106213cc99a385da6d69da121d83fc095b834`. It stages exactly four new diagnostic files, not product source changes.

| File under eng/unity/picked-route-cost | Bytes | Git blob | SHA-256 |
|---|---:|---|---|
| Bench.cs | 29,537 | 90d1f662a608eb3e6a838d06549516a6e9ddfb0e | ac3f15825e536f1adb15f205d046a604ddfd3e72b0243be0c50e19b82d093fcf |
| Tl.Unity.PickedRouteCost.asmdef | 277 | 322fc2374a65eabe6742c8d6fa62e0e52f164a82 | b59d2e6a123fa835189b91d460f3144c4825b8a361cd26c17f7d99c90f288301 |
| verify_mixed_receipt.py | 9,403 | 110e78049d7cc72c4ffacb6da17b0d73fdbe5e5e | 93f7a15e304af694a8287374cd5b3cb6e57f6f9e39d7e236859db82fd098fa2b |
| verify_large_retained_receipt.py | 10,419 | d3a6d06e1ef383c62de584799962ff8f91c96eb0 | ec075525fb6ff4fc9178e065c5c6e1c3b242e0348eed14970bad463b20a1e859 |

The preserved mixed validator is part of the exact overlay but is **not** a valid judge for this new large-only selector or direct candidate. Use only the large validator for the study.

The adjacent `tl942-large-study.patch` is 12,019 bytes, SHA-256 `544776cc92f32713a2fa194e59305f6cdc4fd446cf53b4b66833d30adfb9668a`. It materializes the independent R2 whole-study validator `study_aggregator.py` (11,637 bytes, Git `9cebf79ac62174358c3cfb5a1d6ae05232d15cba`, SHA-256 `a0aafc5c2aa331e1baad01ed95a4d54334052c27199151a3a302cbde66f667a7`) outside both product worktrees. It does not launch Unity or evaluate timing. It is deliberately not imported into Unity.

## Materialize the exact diagnostic overlays

Set canonical absolute `REPO` (clean full authorized checkout), `RUN` (fresh owned existing empty directory outside the repo), `PATCH` (adjacent product overlay) and `STUDY_PATCH` (adjacent study validator overlay). The two commits, submodule/dependency objects and operator-approved packages must already be available. No fetch, workflow, commit or push. If operator-approved product identities differ, HOLD for rebind.

```sh
(
  set -eu
  test "$(realpath "$REPO")" = "$REPO"
  test "$(realpath "$RUN")" = "$RUN"
  test "$(realpath "$PATCH")" = "$PATCH"
  test "$(realpath "$STUDY_PATCH")" = "$STUDY_PATCH"
  case "$RUN/" in "$REPO/"*) echo "Choose a fresh work root outside the repository" >&2; exit 1;; esac
  test -z "$(git -C "$REPO" status --porcelain=v1 --untracked-files=all)"
  test -z "$(find "$RUN" -mindepth 1 -maxdepth 1 -print -quit)"
  printf '%s  %s\n' 'd686366811a68963e5d7157ef73106213cc99a385da6d69da121d83fc095b834' "$PATCH" '544776cc92f32713a2fa194e59305f6cdc4fd446cf53b4b66833d30adfb9668a' "$STUDY_PATCH" | sha256sum -c -
  base=60b75cd0a83d6e25302e01eef9f157c8e9bb1edd
  head=fcfa6a5c941b273eb5f61114e26e8760f12a8e3a
  for commit in "$base" "$head"; do git -C "$REPO" cat-file -e "$commit^{commit}"; done
  test "$(git -C "$REPO" rev-parse "$base^{tree}")" = fa1060b08a1fe662baf705f075be2fff4b422095
  test "$(git -C "$REPO" rev-parse "$head^{tree}")" = 7a4939472f8ba3a59423b0b99a0225b3d3d806f7
  test "$(git -C "$REPO" rev-parse "$head^1")" = "$base"
  test "$(git -C "$REPO" rev-parse "$head^2")" = b292d7adb3fb13a9c450816d0bf61fd94a021f0d
  git -C "$REPO" worktree add --detach "$RUN/stock" "$base"
  git -C "$REPO" worktree add --detach "$RUN/candidate" "$head"
  for arm in stock candidate; do
    (
      cd "$RUN/$arm"
      case "$arm" in
        stock) commit=$base; tree=fa1060b08a1fe662baf705f075be2fff4b422095; staged=9fb09457f910b6582d231eedf49e58cf638f33f9; resolver=67985c9b6cc96f0f3194c1d8e2ace41979c6666a ;;
        candidate) commit=$head; tree=7a4939472f8ba3a59423b0b99a0225b3d3d806f7; staged=625ffb5d777fe0bdb903d66295a7826ef07463f4; resolver=4312003bfec1781ad933b9742127ef7c90927470 ;;
      esac
      test "$(git rev-parse HEAD)" = "$commit"
      test "$(git rev-parse HEAD^{tree})" = "$tree"
      test "$(git write-tree)" = "$tree"
      test -z "$(git status --porcelain=v1 --untracked-files=all)"
      test "$(git hash-object unity/com.tl.unity/Tl.Unity/Library/TlRequestResolveSystem.cs)" = "$resolver"
      test "$(git rev-parse HEAD:packs/Motion)" = 3c7293f7e308b0baf9f662c7bc88eb91774e7ee6
      test "$(git hash-object unity/com.tl.unity/Tl.Unity.Generate.Plain/Tl.Gen.Plain.dll)" = 61ef1a13ebc07ed659edc81fa02fb101b5ae0d3a
      test "$(git hash-object unity/com.tl.unity/Tl.Unity/Tl.Gen.Unity.dll)" = 128eff84bbe053ecd603971cb94490c5d68e8459
      test ! -e eng/unity/picked-route-cost
      test ! -L eng/unity/picked-route-cost
      git apply --check --index --whitespace=error-all "$PATCH"
      git apply --index "$PATCH"
      git diff --cached --check
      git diff --exit-code
      test "$(git write-tree)" = "$staged"
      test "$(git diff --cached --name-only)" = "$(printf '%s\n' eng/unity/picked-route-cost/Bench.cs eng/unity/picked-route-cost/Tl.Unity.PickedRouteCost.asmdef eng/unity/picked-route-cost/verify_large_retained_receipt.py eng/unity/picked-route-cost/verify_mixed_receipt.py)"
      test "$(git hash-object eng/unity/picked-route-cost/Bench.cs)" = 90d1f662a608eb3e6a838d06549516a6e9ddfb0e
      test "$(git hash-object eng/unity/picked-route-cost/Tl.Unity.PickedRouteCost.asmdef)" = 322fc2374a65eabe6742c8d6fa62e0e52f164a82
      test "$(git hash-object eng/unity/picked-route-cost/verify_large_retained_receipt.py)" = d3a6d06e1ef383c62de584799962ff8f91c96eb0
      test "$(git hash-object eng/unity/picked-route-cost/verify_mixed_receipt.py)" = 110e78049d7cc72c4ffacb6da17b0d73fdbe5e5e
      git status --porcelain=v1 --untracked-files=all > "$RUN/$arm-source-before.txt"
      git diff --cached --name-status
      git ls-tree -r "$tree" -- unity/com.tl.unity > "$RUN/$arm-package-source.txt"
    )
  done
  mkdir "$RUN/study-tools"
  (
    cd "$RUN/study-tools"
    test ! -e study_aggregator.py
    test ! -L study_aggregator.py
    if git rev-parse --is-inside-work-tree >/dev/null 2>&1; then
      echo "Study tools must be outside any Git worktree" >&2; exit 1
    fi
    git apply --check --whitespace=error-all "$STUDY_PATCH"
    git apply "$STUDY_PATCH"
    test "$(find . -mindepth 1 -maxdepth 1 -printf '%P\n')" = study_aggregator.py
    test -f study_aggregator.py
    test ! -L study_aggregator.py
    test "$(git hash-object study_aggregator.py)" = 9cebf79ac62174358c3cfb5a1d6ae05232d15cba
    printf '%s  %s\n' 'a0aafc5c2aa331e1baad01ed95a4d54334052c27199151a3a302cbde66f667a7' study_aggregator.py | sha256sum -c -
  )
)
```

On any failure retain evidence and stop. Do not commit staged diagnostic material.

Use the existing approved local package import method, exact product package subtrees (git archive of verified product tree if needed, never a mutable branch). Use two completely new projects with matching approved Linux x64 Unity 7000.0.0b2, Burst 2.0.0, Entities/Entities Graphics/Collections 7.0.0 and identical machine, worker, affinity and compiler settings. Prove actual resolved package manifests/lock, source closure, Motion gitlink if used, DLL sources, clean import and Burst logs; retain them locally. Check the destination is absent (including symlinks) and copy **only** Bench.cs and the asmdef from each corresponding staged tree into the new project Assets/RouteCost/Editor. Let Unity generate metadata. Do not copy either validator, change serialized assets, or add a test hook. Preserve the established diagnostic profile already encoded in Bench (Burst enabled, synchronous compilation policy and safety/debug/leak settings as in the prior matched measurement); do not change other Unity/host settings to obtain a passing receipt. Build/import before the measurement slot, and independently ensure no compilation is done during measured runs.

## Large-only matched measurement, only in an approved quiet slot

Perform exactly five complete pairs, order AB BA AB BA AB, stock=A, candidate=B. One fresh Editor process per arm (ten total), two independently prepared stable projects, one process at a time. Same approved physical quiet host, worker/affinity and package profile. No automatic retry, selected fastest sample, recalibration, or different selector. Each raw log and receipt file must be a fresh absent absolute canonical path; no symlinks or reuse. Capture actual commands, process start/end/exit and local raw files independently. Use templates below in correct pair order; reverse for 2 and 4. PAIR is 1..5, distinct log/receipt filenames each time.

```sh
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$STOCK_PROJECT" \
  -logFile "$STOCK_LOG" -executeMethod RouteCost.Bench.RunRetainedLargeOnly \
  -routeCostArm stock -routeCostRep "$PAIR" \
  -routeCostResolver 67985c9b6cc96f0f3194c1d8e2ace41979c6666a \
  -routeCostOut "$STOCK_RECEIPT"

"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$CANDIDATE_PROJECT" \
  -logFile "$CANDIDATE_LOG" -executeMethod RouteCost.Bench.RunRetainedLargeOnly \
  -routeCostArm cached -routeCostRep "$PAIR" \
  -routeCostResolver 4312003bfec1781ad933b9742127ef7c90927470 \
  -routeCostOut "$CANDIDATE_RECEIPT"
```

The exact isolated shape has 1,024 rows, 992 retained, 32 replaced, 12 warm rounds, 32 measured rounds, 1,024 measured starts and expected logical digest `1015A6FB451BB8A5`. Each arm receipt has precisely 2,087 lines: one ENV, two ASSEMBLY, one LARGE_SOURCE, 1,024 MAP_START, one TIME, 32 SAMPLE, one MIXED, 1,024 MAP, and a single LARGE_TIME_COMPLETE. Initial/final map within each arm must agree exactly; compare both arms' actual full physical maps. Independent key prediction and raw/logical digests are required. The original real route, stop/pending/apply, ownership, slots and per-round correctness checks remain; the caller-thread CLOCK_THREAD_CPUTIME_ID and wall Stopwatch measure the same Pick+CompleteAllTrackedJobs block. All managed-allocation samples on that caller thread must be zero. This is not a worker/process/native allocation, peak-memory, whole-frame, or native marker measurement; the selector returns prior to calibration.

After each actual pair with both exit codes zero, run from the verified product overlay:

```sh
python3 -I -B "$RUN/stock/eng/unity/picked-route-cost/verify_large_retained_receipt.py" \
  --stock-project "$STOCK_PROJECT" --stock-receipt "$STOCK_RECEIPT" \
  --candidate-project "$CANDIDATE_PROJECT" --candidate-receipt "$CANDIDATE_RECEIPT"
```

Exit 0 `PAIR_CONTENT_MATCHED` means exact content checks and matched maps. Exit 1 `HOLD_PHYSICAL_MAP_MISMATCH` means valid logical/per-arm raw result but not comparable matched cost. Exit 2 means invalid/incomplete. Preserve failures; never relabel a physical mismatch as a matched pair. If any prerequisite, source, package, or physical map changes, HOLD with original evidence, not a rerun.

## Whole-study manifest and final judge

Prepare a fresh, local, canonical absolute `MANIFEST` JSON file after actual process evidence is available (no old ten-run manifest). Schema exactly `{"schema":"tl942-large-study-v1","runs":[...]}`, exactly 10 runs in actual chronological order. Each object must contain exactly the fields below:

| Field | Actual value |
|---|---|
| rep | integer 1..5 |
| arm | stock or cached |
| project | canonical absolute project directory, stable within arm, distinct and nonnested across arms |
| receipt | canonical absolute fresh regular receipt file |
| receiptSHA256 | actual SHA-256 of receipt, lowercase 64 hex |
| log | canonical absolute fresh regular Editor log |
| logSHA256 | actual SHA-256 of log, lowercase 64 hex |
| exitCode | actual integer 0 |
| startedUtc | actual UTC ISO timestamp ending in Z |
| endedUtc | actual UTC ISO timestamp ending in Z |

Expected arm order is (1,stock), (1,cached), (2,cached), (2,stock), (3,stock), (3,cached), (4,cached), (4,stock), (5,stock), (5,cached). Every start precedes that run's end; no overlaps. No duplicated paths, raw hashes (including across log/receipt roles), physical file identities, or aliases to the manifest or validator. The judge binds these raw bytes, actual fixture copies and loaded DLL files, verifies chronology declarations, exact pair semantics and same reported environment and per-arm binaries across all ten runs. Actual host quietness, process order/exit, Burst execution and exact packages/source are independent operator evidence, not proven by a manifest.

```sh
printf '%s  %s\n' 'a0aafc5c2aa331e1baad01ed95a4d54334052c27199151a3a302cbde66f667a7' "$RUN/study-tools/study_aggregator.py" 'ec075525fb6ff4fc9178e065c5c6e1c3b242e0348eed14970bad463b20a1e859' "$RUN/stock/eng/unity/picked-route-cost/verify_large_retained_receipt.py" | sha256sum -c -
python3 -I -B "$RUN/study-tools/study_aggregator.py" --manifest "$MANIFEST" \
  --validator "$RUN/stock/eng/unity/picked-route-cost/verify_large_retained_receipt.py"
```

Exit 0 / `STUDY_CONTENT_MATCHED` with `matchedPairs=5` and `allFiveContentMatched=true` is required; exit 1/2 HOLD is not a cost pass. The judge always reports `creditedCostPairs=0` and `notCostQualification=true`; there is no automatic performance verdict. Keep all raw times. Only after independent operator checks, report the same prior median of five per-run sample medians divided by 32 as typical ns/start, and each run's full TIME total divided by 1,024 as total ns/start (convert wall ticks to ns using that receipt's frequency). Report CPU and wall separately, all five pair deltas and any slow/adverse pair, no timing acceptance threshold change. Do not infer speed or a native memory claim when there is no matched study.

Recheck both exact original commits, staged trees, patch SHA, product source, actual package/fixture/loaded DLL hashes, study helper hash, and compare git status to saved before files after all closes. Do not clean older evidence or modify any branch. Share only the needed numerical outputs, build/package identities, hashes, all five pair values and any HOLD; keep paths, machine identifiers and raw logs local. No execution without the authorized quiet licensed slot.
