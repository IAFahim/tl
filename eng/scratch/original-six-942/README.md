# TL #942: original six route-cost shapes, frozen source pair

This source-only packet compares the original six route-cost shapes on the frozen stock commit 60b75cd0 and candidate fcfa6a5c. Both predate the separate #1000 integration on main. Do not substitute a newer checkout. The [current small retained-route study and clean Unity imports](https://github.com/IAFahim/studio/issues/90#issuecomment-8275208604) are already complete. Do not repeat the small retained8/replace24 case, the separate large retained992/replace32 case, or the old mixed selector. The earlier [original-six report](https://github.com/IAFahim/studio/issues/90#issuecomment-8272796017) was on older 1e6/b292, stopped after four pairs and did not establish identical physical hash inputs for dense256/1024. Preserve those actual results, and the historical unavailable native marker, without reclassifying them. This packet supplies no new measured result.

Do not start a new Editor, reserve a machine, claim a benchmark, alter a workflow or replace an existing reservation on the strength of this guide. The [large-only study has finished](https://github.com/IAFahim/studio/issues/90#issuecomment-8276185295). Obtain independent authorization for this exact pair on a genuinely quiet licensed physical Linux host. This is separate frozen-pair qualification, not a repeat of old results.

## Exact inputs

- Stock direct commit `60b75cd0a83d6e25302e01eef9f157c8e9bb1edd`, tree `fa1060b08a1fe662baf705f075be2fff4b422095`, resolver `67985c9b6cc96f0f3194c1d8e2ace41979c6666a`.
- Candidate direct commit `fcfa6a5c941b273eb5f61114e26e8760f12a8e3a`, tree `7a4939472f8ba3a59423b0b99a0225b3d3d806f7`, resolver `4312003bfec1781ad933b9742127ef7c90927470`. Actual parents stock then `b292d7adb3fb13a9c450816d0bf61fd94a021f0d`. Three changed paths relative stock; only one native product source file. Do not re-merge or substitute the old PR head.
- Actual stock/candidate both retain Motion gitlink `3c7293f7e308b0baf9f662c7bc88eb91774e7ee6` and tracked analyzers `61ef1a13ebc07ed659edc81fa02fb101b5ae0d3a` (Tl.Gen.Plain.dll) and `128eff84bbe053ecd603971cb94490c5d68e8459` (Tl.Gen.Unity.dll).
- This is derived from the [original timed benchmark](https://github.com/IAFahim/tl/blob/b664b60eda0d3a449c8fa0518efb4d5d37c281e9/eng/unity/picked-route-cost/Bench.cs) at b664b60e (Git 0b91c3e7) and the [previous stock-only identity oracle](https://github.com/IAFahim/tl/blob/2e4146e6a9ad5455a512c6f6bf95b4dd02adf6ed/eng/unity/picked-route-capability/receipt.py). The exact 473-byte timed-region body SHA256 `43ef6679fd14c258bae22e8b894b51a4b6c9b4a76b802effe0c1e6da19833bb2` is unchanged. Initial creation, ordinary stop/apply/start sequence, selection and 12 warm rounds are preserved. Extra actual per-round semantic and physical-input checks are outside timers and may alter inter-round cache state. Only compare fresh current matching arms; do not compare absolute old times to this new instrumented surrounding workload.
- Current fcfa changes the reservation/capture route. The asking query structurally includes owners with relevant buffers but also has a changed-version filter on TimelineRequest. Dense all-owner writes and sparse one/two-owner writes can produce different eligible native chunks. Do not infer the private capture/index branch from owner count or empty-buffer presence; the actual route checks and reported timing are for the public path, not branch instrumentation.
- Adjacent `tl942-original-six-timed.patch` (32,931 bytes, SHA256 `3f34fe1d04183dc1e8e5d390914b591b1b91d3501b8ea45fb6781e94e5d92a57`) adds precisely these three files in a new diagnostic directory, no product changes:

| File under eng/unity/picked-route-six-timed | Bytes | Git blob | SHA256 |
|---|---:|---|---|
| Bench.cs | 18,746 | a0a019520fcc1376816801bca1e7003ab1426cc7 | dfe2b623815d4df5633de0782f0b06ca4e2020ffeae8e17c84e737d803597099 |
| Tl.Unity.PickedRouteCost.asmdef | 277 | 322fc2374a65eabe6742c8d6fa62e0e52f164a82 | b59d2e6a123fa835189b91d460f3144c4825b8a361cd26c17f7d99c90f288301 |
| verify_six_receipt.py | 12,349 | 33f01cf8c74c49ba466c2bf49f368f02a524b6d1 | aa0ffce358f7e375549047f7378ba377e9e5bbd3e7972462bbfee278d024ea5e |

Adjacent `tl942-six-study.patch` (12,741 bytes, SHA256 `900275462fed3270a23e0ff1bdbbee5367e08bd5ee58e7f9e031c713928f4645`) materializes the read-only ten-run `study_aggregator.py` (12,351 bytes, Git `e0425c0e967768d4477cd9e8c81828c22fe845ba`, SHA256 `c62ac6b25d7fd1867ff06e550b6157ab8962e385f8246a203587df513cd97941`) outside both product worktrees. It is the same whole-study custody protocol adapted only to the exact six-shape pair reader and strict per-pair flags. It launches nothing and grants no cost qualification. Never import either validator as an Editor asset.

## Materialize exact diagnostic source

Set canonical absolute `REPO` (clean, full authorized checkout with both commit objects and all dependency objects already available), `RUN` (new owned existing empty directory outside the repository), `PATCH` and `STUDY_PATCH` (adjacent verified files). No fetch, branch, commit or push. No old small/large or current worktree affected. If exact sources or approved profile differ, HOLD for rebind.

```sh
(
  set -eu
  export GIT_NO_LAZY_FETCH=1 GIT_TERMINAL_PROMPT=0 GIT_OPTIONAL_LOCKS=0
  test "$(realpath "$REPO")" = "$REPO"
  test "$(realpath "$RUN")" = "$RUN"
  test "$(realpath "$PATCH")" = "$PATCH"
  test "$(realpath "$STUDY_PATCH")" = "$STUDY_PATCH"
  test -d "$RUN"
  case "$RUN/" in "$REPO/"*) exit 1;; esac
  test -z "$(git -C "$REPO" status --porcelain=v1 --untracked-files=all)"
  test -z "$(find "$RUN" -mindepth 1 -maxdepth 1 -print -quit)"
  printf '%s  %s\n' '3f34fe1d04183dc1e8e5d390914b591b1b91d3501b8ea45fb6781e94e5d92a57' "$PATCH" '900275462fed3270a23e0ff1bdbbee5367e08bd5ee58e7f9e031c713928f4645' "$STUDY_PATCH" | sha256sum -c -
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
        stock) commit=$base; tree=fa1060b08a1fe662baf705f075be2fff4b422095; staged=ee886314e08defb0d46e120596618dcff840ae4e; resolver=67985c9b6cc96f0f3194c1d8e2ace41979c6666a ;;
        candidate) commit=$head; tree=7a4939472f8ba3a59423b0b99a0225b3d3d806f7; staged=c1e5949355039dc206ad40ed3aa86a60fe5f9094; resolver=4312003bfec1781ad933b9742127ef7c90927470 ;;
      esac
      test "$(git rev-parse HEAD)" = "$commit"
      test "$(git rev-parse HEAD^{tree})" = "$tree"
      test "$(git write-tree)" = "$tree"
      test -z "$(git status --porcelain=v1 --untracked-files=all)"
      test "$(git hash-object unity/com.tl.unity/Tl.Unity/Library/TlRequestResolveSystem.cs)" = "$resolver"
      test "$(git rev-parse HEAD:packs/Motion)" = 3c7293f7e308b0baf9f662c7bc88eb91774e7ee6
      test "$(git hash-object unity/com.tl.unity/Tl.Unity.Generate.Plain/Tl.Gen.Plain.dll)" = 61ef1a13ebc07ed659edc81fa02fb101b5ae0d3a
      test "$(git hash-object unity/com.tl.unity/Tl.Unity/Tl.Gen.Unity.dll)" = 128eff84bbe053ecd603971cb94490c5d68e8459
      test ! -e eng/unity/picked-route-six-timed
      test ! -L eng/unity/picked-route-six-timed
      git apply --check --index --whitespace=error-all "$PATCH"
      git apply --index "$PATCH"
      git diff --cached --check
      git diff --exit-code
      test "$(git write-tree)" = "$staged"
      test "$(git diff --cached --name-only)" = "$(printf '%s\n' eng/unity/picked-route-six-timed/Bench.cs eng/unity/picked-route-six-timed/Tl.Unity.PickedRouteCost.asmdef eng/unity/picked-route-six-timed/verify_six_receipt.py)"
      test "$(git hash-object eng/unity/picked-route-six-timed/Bench.cs)" = a0a019520fcc1376816801bca1e7003ab1426cc7
      test "$(git hash-object eng/unity/picked-route-six-timed/Tl.Unity.PickedRouteCost.asmdef)" = 322fc2374a65eabe6742c8d6fa62e0e52f164a82
      test "$(git hash-object eng/unity/picked-route-six-timed/verify_six_receipt.py)" = 33f01cf8c74c49ba466c2bf49f368f02a524b6d1
      git status --porcelain=v1 --untracked-files=all > "$RUN/$arm-source-before.txt"
      git ls-tree -r "$tree" -- unity/com.tl.unity > "$RUN/$arm-package-source.txt"
    )
  done
  mkdir "$RUN/study-tools"
  (
    cd "$RUN/study-tools"
    test ! -e study_aggregator.py
    test ! -L study_aggregator.py
    if git rev-parse --is-inside-work-tree >/dev/null 2>&1; then exit 1; fi
    git apply --check --whitespace=error-all "$STUDY_PATCH"
    git apply "$STUDY_PATCH"
    test "$(find . -mindepth 1 -maxdepth 1 -printf '%P\n')" = study_aggregator.py
    test -f study_aggregator.py
    test ! -L study_aggregator.py
    test "$(git hash-object study_aggregator.py)" = e0425c0e967768d4477cd9e8c81828c22fe845ba
    printf '%s  %s\n' 'c62ac6b25d7fd1867ff06e550b6157ab8962e385f8246a203587df513cd97941' study_aggregator.py | sha256sum -c -
  )
)
```

On failure preserve evidence and stop. Do not commit staged diagnostic material.

Use approved local package import with exact product package subtrees (a local git archive of the verified product commit tree if needed), not mutable branches. Prepare two completely new projects for this six-only study: no prior small or large assets, Library or receipts. Use matching authorized Linux x64 Unity 7000.0.0b2, Burst 2.0.0, Entities/Entities Graphics/Collections 7.0.0, actual resolved manifest/lock, tracked package source closure, Motion pin if used, actual compiler and DLL identity. Require clean import and actual Burst execution evidence. Correct source labels alone do not prove the loaded product. Copy only exact Bench.cs and unchanged asmdef from the corresponding staged tree to absent Assets/RouteCost/Editor files in each project, after checking destination paths are absent including symlinks; let Unity create metadata. Keep both validators outside Unity. No product/package edits, manually serialized assets, stale binaries or new host settings. Preserve the prior approved diagnostic Burst synchronous policy (safety off, job debugger off, leak detection disabled), existing host locks, resource limits, worker/affinity and compiler profile. Perform import/build before the separate authorized measurement slot and prove no recompilation during measured runs.

## Six-only matched measurement, if authorized after larger study

Exactly five pairs, order AB BA AB BA AB (stock=A, candidate=B), one fresh Editor process per arm, ten total; same approved quiet physical host, worker/affinity/package profile, no overlap. Fresh absent canonical absolute log and receipt paths, no symlinks or reuse. Capture actual start/end, exit, commands and raw logs independently. No loops or retries to seek favorable samples. These are command templates only for one authorized process at a time, reverse arm order for pairs 2 and 4, PAIR=1..5.

```sh
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$STOCK_PROJECT" \
  -logFile "$STOCK_LOG" -executeMethod RouteCost.Bench.RunSixTimed \
  -routeCostArm stock -routeCostRep "$PAIR" \
  -routeCostResolver 67985c9b6cc96f0f3194c1d8e2ace41979c6666a \
  -routeCostOut "$STOCK_RECEIPT"

"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$CANDIDATE_PROJECT" \
  -logFile "$CANDIDATE_LOG" -executeMethod RouteCost.Bench.RunSixTimed \
  -routeCostArm cached -routeCostRep "$PAIR" \
  -routeCostResolver 4312003bfec1781ad933b9742127ef7c90927470 \
  -routeCostOut "$CANDIDATE_RECEIPT"
```

| Shape | Rows | Changed | Rounds | Starts | Expected logical digest |
|---|---:|---:|---:|---:|---|
| dense32 | 32 | 32 | 128 | 4,096 | 5E02F1ADE7C8D7A5 |
| dense256 | 256 | 256 | 64 | 16,384 | EAE6A765D1B6C2E5 |
| dense1024 | 1,024 | 1,024 | 32 | 32,768 | D90C00D97B0A52C5 |
| sparse1 | 1,024 | 1 | 32 | 32 | 31B4BDDF8E2B5C65 |
| sparse2-adjacent | 1,024 | 2 | 32 | 64 | 385FC04A8F6A60E5 |
| sparse2-far | 1,024 | 2 | 32 | 64 | D90D87767D987265 |

Each receipt exactly 9,105 lines: ENV, two real ASSEMBLY identities, SIX_SOURCE, six TIME, 320 SAMPLE, six SIX, 4,384 MAP_START and 4,384 MAP actual physical rows, one SIX_TIME_COMPLETE. Actual initial/final owner and actor identities, pick binding, route/pending/stop/live-side and logical proof are checked. The pair reader recomputes the raw digest and each expected logical digest independently using actual maps. Require exact physical map equality in every shape, signed-64 positive CPU/wall samples and sums, zero managed bytes per caller-thread timed sample (not workers/process or native allocation). Timed interval is caller-thread CLOCK_THREAD_CPUTIME_ID and wall Stopwatch around existing Pick plus CompleteAllTrackedJobs. This separate selector does not run allocation calibration or measure native allocation count, bytes, retained pool memory, peak memory, GPU or whole-frame cost. Never credit the earlier failed calibration.

After each actual pair with both complete zero exits, from verified source:

```sh
python3 -I -B "$RUN/stock/eng/unity/picked-route-six-timed/verify_six_receipt.py" \
  --stock-project "$STOCK_PROJECT" --stock-receipt "$STOCK_RECEIPT" \
  --candidate-project "$CANDIDATE_PROJECT" --candidate-receipt "$CANDIDATE_RECEIPT"
```

Exit 0 / PAIR_CONTENT_MATCHED means content and actual physical input maps matched, not timing approval. Exit 1 / HOLD_PHYSICAL_MAP_MISMATCH means physical inputs differ despite valid logical/per-arm proofs; exit 2 invalid/incomplete. Do not relabel a mismatched map, rerun, or select favorable results. Hold original evidence and stop if any source, host, package, binary, receipt or map condition fails. Each pair also reports strictPairNoRegression and the four exact per-shape metric tuples (CPU and wall, doubled median and total), irrespective of decision. An adverse timing result alone in a valid content-matched pair is not an invalid run: preserve it and continue the predetermined remaining pairs in order on the still-qualified host. Never shorten, extend, or repeat the study because of the timing values. No threshold or tolerance change.

## Complete five-pair custody and decision

Prepare a fresh canonical absolute local MANIFEST JSON after actual process evidence, with exactly schema and runs: `{"schema":"tl942-six-study-v1","runs":[...]}`. Exactly 10 run objects in actual chronological order:
(1,stock), (1,cached), (2,cached), (2,stock), (3,stock), (3,cached), (4,cached), (4,stock), (5,stock), (5,cached).

| Field | Actual value |
|---|---|
| rep | integer 1..5 |
| arm | stock or cached |
| project | canonical absolute stable project directory, distinct and nonnested across arms |
| receipt | canonical absolute fresh regular receipt file |
| receiptSHA256 | actual lowercase 64-hex SHA256 of receipt |
| log | canonical absolute fresh regular Editor log |
| logSHA256 | actual lowercase 64-hex SHA256 of log |
| exitCode | actual integer 0 |
| startedUtc | actual UTC ISO timestamp ending Z |
| endedUtc | actual UTC ISO timestamp ending Z |

Every start precedes that run's end; no overlaps. No duplicated paths, raw content hashes (including across logs and receipts), physical file identities or aliases to manifest/validator. The whole-study judge checks exact manifest and source-bound pair reader, immutable receipt/log bytes, actual fixture and loaded DLL hashes, stable reported environment and per-arm binary identities across all ten runs, all six exact pair cases and five pairs. Timestamps, processes, genuine quiet host, actual exit, packages and Burst are still independent operator evidence, not proven OS history by this file-bound judge. Raw logs stay local.

```sh
printf '%s  %s\n' 'c62ac6b25d7fd1867ff06e550b6157ab8962e385f8246a203587df513cd97941' "$RUN/study-tools/study_aggregator.py" 'aa0ffce358f7e375549047f7378ba377e9e5bbd3e7972462bbfee278d024ea5e' "$RUN/stock/eng/unity/picked-route-six-timed/verify_six_receipt.py" | sha256sum -c -
python3 -I -B "$RUN/study-tools/study_aggregator.py" --manifest "$MANIFEST" \
  --validator "$RUN/stock/eng/unity/picked-route-six-timed/verify_six_receipt.py"
```

Require exit 0 / STUDY_CONTENT_MATCHED, matchedPairs=5, allFiveContentMatched=true. This means content matched, not automatic cost acceptance; creditedCostPairs=0 and notCostQualification=true are always retained. To report **strict no regression**, require allFiveStrictPairNoRegression=true and independently verified host/source/actual process evidence. This means every one of the six shapes has candidate <= stock on all four matched metrics for each of five pairs; across-five medians consequently cannot regress. If any shape or pair is adverse, preserve and report it, HOLD for owner review; no averaging favorable dense and sparse shapes, no arbitrary threshold, reroll, outlier exclusion, or waiver. The underlying strict flags are descriptive evidence, not an automatic merge decision. Exit 1/2 or missing proof remains HOLD.

Report CPU typical ns/start from each run's cpuMedian2 / 2 / changed and total cpuTotal / starts; wall typical wallMedian2 / 2 / changed and total wallTotal / starts, converting ticks to ns with that actual matched frequency. For each shape report all five pairs, all per-arm process medians, total rates and across-five medians separately for CPU and wall. Keep all actual values, including any slow pair. No comparison of old unmatched inputs or historical absolute times to this new workload. No qualified cost, allocator, native memory, whole-frame or merge claim if the corresponding evidence is missing.

After final normal closes recheck both exact source/staged trees, both patch SHAs, all actual package/fixture/loaded DLL identities and validator hashes, compare both source status records, retain all existing evidence. Do not clean another worktree, change branches or repeat old work. Share only sanitized numerical findings, exact commit/build/package identities, raw receipt/log hashes and HOLD as applicable; do not publish machine-local paths, machine identifiers, raw logs/raw receipts or validator output containing local details.
