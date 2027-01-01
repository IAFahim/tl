# TL #942: two additional nonzero-retained routing configurations

This disposable diagnostic extends the exact public [b664b60e benchmark](https://github.com/IAFahim/tl/blob/b664b60eda0d3a449c8fa0518efb4d5d37c281e9/eng/unity/picked-route-cost/Bench.cs) for [TL #942](https://github.com/IAFahim/tl/pull/942). It adds only two new configurations and a read-only receipt validator, not a product change. The source and expected oracles have been reviewed; this extension is **unexecuted**. Do not rerun the original six shapes. Do not start a new Editor, reserve a machine, change a workflow, or replace an existing reservation on the strength of this document. The owner must independently authorize a quiet licensed Linux Unity 7000.0.0b2 slot and the exact product/package sources first.

## Exact inputs

- Save the supplied `tl942-mixed.patch` (24,050 bytes, SHA-256 `32d2d14b5be68fcacbfca8f52e6612c4b5e8bcbfdd9742e618d7b0574cb04a39`) next to a clean full public TL checkout. It modifies only `eng/unity/picked-route-cost/Bench.cs` and adds `eng/unity/picked-route-cost/verify_mixed_receipt.py`. The asmdef is unchanged. No workflow, product, package, submodule pin, allocator setting or original test changed.
- Stock: main `1e6db19a571599198099f224904c54fccf83987f`, tree `6b224eed620dded2bd18a6b97df5ea04b0508cf5`, resolver blob `67985c9b6cc96f0f3194c1d8e2ace41979c6666a`.
- Candidate: same current main plus the exact three existing public #942 leaves from `b292d7adb3fb13a9c450816d0bf61fd94a021f0d`, resulting product tree `5112238a4e382309c368ed9caf7a2fa22cb73344`, resolver blob `0ad0e5580dd709778b6c55182db6dd8d53625035`. The StandIn math compatibility and existing test leaf remain part of the exact product projection; the native runtime delta is one resolver file.
- Existing source-only benchmark reference `b664b60eda0d3a449c8fa0518efb4d5d37c281e9`: Bench.cs Git `0b91c3e74bb1680fde39880156723b25313635e3`, asmdef Git `322fc2374a65eabe6742c8d6fa62e0e52f164a82`. Import only those exact two files, never that commit's workflows or operator scripts.
- Patched Bench.cs Git `876a6c8688389b83033681ddbffff852bdb9b75a`, SHA-256 `6172fdcc765b8f3f418537e575469c0896325c840031499627893d914cf0700d`. Added validator Git `110e78049d7cc72c4ffacb6da17b0d73fdbe5e5e`, SHA-256 `93f7a15e304af694a8287374cd5b3cb6e57f6f9e39d7e236859db82fd098fa2b`.

All three named commit objects must already be available in the full authorized checkout. If the accepted main or intended public #942 head has moved, obtain a new exact rebind; do not silently repin. Keep the existing Motion gitlink. The following creates only fresh detached local worktrees and stages a reversible fixture; never commit, push or dispatch these diagnostics.

## Reversible source preparation

From the clean checkout with both destination paths absent. The exact candidate product tree must pass before introducing the fixture. Staging is solely for complete tree verification, including added files.

```sh
(
  set -eu
  base=1e6db19a571599198099f224904c54fccf83987f
  head=b292d7adb3fb13a9c450816d0bf61fd94a021f0d
  bench=b664b60eda0d3a449c8fa0518efb4d5d37c281e9
  test -z "$(git status --porcelain=v1 --untracked-files=all)"
  for ref in "$base" "$head" "$bench"; do git cat-file -e "$ref^{commit}"; done
  (
    cd ..
    printf '%s  %s\n' '32d2d14b5be68fcacbfca8f52e6612c4b5e8bcbfdd9742e618d7b0574cb04a39' tl942-mixed.patch | sha256sum -c -
  )
  for dest in ../tl942-mixed-stock ../tl942-mixed-candidate; do
    test ! -e "$dest"
    test ! -L "$dest"
  done
  git worktree add --detach ../tl942-mixed-stock "$base"
  git worktree add --detach ../tl942-mixed-candidate "$base"
  for arm in stock candidate; do
    (
      cd "../tl942-mixed-$arm"
      test "$(git rev-parse HEAD)" = "$base"
      test "$(git rev-parse HEAD^{tree})" = 6b224eed620dded2bd18a6b97df5ea04b0508cf5
      test -z "$(git status --porcelain=v1 --untracked-files=all)"
      if test "$arm" = candidate; then
        git restore --source="$head" --staged --worktree -- \
          eng/unity/standin/src/Unity/Mathematics.cs \
          unity/com.tl.unity/Tl.Unity.Tests/KindFreeStepTests.cs \
          unity/com.tl.unity/Tl.Unity/Library/TlRequestResolveSystem.cs
        test "$(git write-tree)" = 5112238a4e382309c368ed9caf7a2fa22cb73344
      else
        test "$(git write-tree)" = 6b224eed620dded2bd18a6b97df5ea04b0508cf5
      fi
      git restore --source="$bench" --staged --worktree -- \
        eng/unity/picked-route-cost/Bench.cs \
        eng/unity/picked-route-cost/Tl.Unity.PickedRouteCost.asmdef
      test "$(git hash-object eng/unity/picked-route-cost/Bench.cs)" = 0b91c3e74bb1680fde39880156723b25313635e3
      test "$(git hash-object eng/unity/picked-route-cost/Tl.Unity.PickedRouteCost.asmdef)" = 322fc2374a65eabe6742c8d6fa62e0e52f164a82
      git apply --check --index ../tl942-mixed.patch
      git apply --index ../tl942-mixed.patch
      git diff --cached --check
      git diff --exit-code
      if test "$arm" = stock; then
        test "$(git write-tree)" = da31564048fdeba8c38410c36e9164a505342fc0
      else
        test "$(git write-tree)" = 8e5c9ee935374a63496d72b1f6ee3c042cdccaaa
      fi
      test "$(git hash-object eng/unity/picked-route-cost/Bench.cs)" = 876a6c8688389b83033681ddbffff852bdb9b75a
      test "$(git hash-object eng/unity/picked-route-cost/verify_mixed_receipt.py)" = 110e78049d7cc72c4ffacb6da17b0d73fdbe5e5e
      git diff --cached --name-status
      git status --short --untracked-files=all
    )
  done
)
```

A prepared stock tree has exactly the three fixture leaves added. Candidate has those same three leaves plus the three named existing PR changes. Neither modifies the original checkout. If the diagnostic is no longer needed, in its own still-clean staged disposable worktree, `git apply --reverse --check --index ../tl942-mixed.patch` then `git apply --reverse --index ../tl942-mixed.patch` restores the old Bench and removes only the new validator. The pre-patch fixture trees are stock `62c56defa9b0546d161d8dc8771496abec16f4f6` and candidate `7985fbf9ee76cfc95bc75b8bbd7d3d1231b6e26a`. Do not touch another owner's worktree.

## Future licensed Linux operator, only after authorization

Use separately imported, otherwise matched approved Editor projects whose TL package sources physically resolve to the two exact product trees above. The existing operator's actual Unity package/version graph, Motion gitlink, compiler/runtime, loaded source and assembly receipts remain required. Materialize the verified staged `unity/com.tl.unity` subtree into a fresh isolated package input if needed (a local `git archive` of the verified index tree suffices), rather than editing the owner's checkout. Both exact trees retain the tracked shipping analyzers `Tl.Unity.Generate.Plain/Tl.Gen.Plain.dll` Git `61ef1a13ebc07ed659edc81fa02fb101b5ae0d3a` and `Tl.Unity/Tl.Gen.Unity.dll` Git `128eff84bbe053ecd603971cb94490c5d68e8459`; there is no hidden developer-specific compiler rebuild. Record the actual b2 resolved package lock and local package source inventory. Do not invent new package settings, use stale binaries, disable existing checks, or hand-edit Unity-serialized files. The source marker printed by the benchmark is not evidence of the actual loaded package; keep the real package manifests, lock graph, Editor import logs and product source identities. Verify the prepared source trees and patch digest again after the run.

Only the two ordinary C# fixture files belong in each fresh project's existing `Assets/RouteCost/Editor` folder: exact patched Bench.cs and exact unchanged Tl.Unity.PickedRouteCost.asmdef. Use the corresponding stock or candidate worktree as the copy source, check that target paths do not yet exist, and let Unity create metadata. The validator stays beside the source fixture; do not install it as an Editor asset. Use absolute canonical project/output paths and fresh raw files.

The new selector is `RouteCost.Bench.RunMixedTimed`, not `RouteCost.Bench.Run`. Use the already approved Linux Editor invocation with that selector and the following exact arguments for the selected arm. These commands are examples for a later authorized operator, not a request to execute now. Choose a fresh absent log and receipt path for each process, record the exact command and actual exit, and do not reuse a previous result. Run one arm at a time in the owner's predeclared order, not both commands simultaneously. No concurrent Editors, no automatic loop or retry to find convenient inputs.

```sh
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$STOCK_PROJECT" \
  -logFile "$STOCK_LOG" -executeMethod RouteCost.Bench.RunMixedTimed \
  -routeCostArm stock -routeCostRep "$PAIR" \
  -routeCostResolver 67985c9b6cc96f0f3194c1d8e2ace41979c6666a \
  -routeCostOut "$STOCK_RECEIPT"

"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$CANDIDATE_PROJECT" \
  -logFile "$CANDIDATE_LOG" -executeMethod RouteCost.Bench.RunMixedTimed \
  -routeCostArm cached -routeCostRep "$PAIR" \
  -routeCostResolver 0ad0e5580dd709778b6c55182db6dd8d53625035 \
  -routeCostOut "$CANDIDATE_RECEIPT"
```

For a later actual matched cost study use the same approved physical host and runtime/worker/affinity/quiet conditions, with predeclared balanced AB/BA order and five complete pairs (PAIR=1..5), one fresh Editor per arm. Do not stop early after seeing favorable numbers. Both exits must be 0 and each log must prove normal actual Editor execution, actual Burst, expected package and loaded assemblies. Require stable actual product and bench DLL SHA-256 within each arm across all five pairs; the validator reports those hashes. Different absolute project roots may produce different bench DLL bytes, so do not require cross-arm bench binary equality or infer it from common source. No result from the original six shapes is repeated or reclassified. A map mismatch is a real comparison hold, not a reason to select/retry samples. The validator checks content and actual post-run local assembly/fixture bytes, not independent operating-system process history, quiet-host authority, package graph or physical memory.

## Exact output and scope

Only these two configurations are new. Each uses the same ordinary stop/apply and start/pick cycle with 12 warm rounds. Selected rows are distinct owners and actors; all retained owners remain on their own nonzero preferred route. No deliberate collisions, separate mixed or production fixture changes.

| Shape | Retained | Replaced | Rounds | Starts | Expected logical digest |
|---|---:|---:|---:|---:|---|
| retained8-replace24 | 8 | 24 | 128 | 3072 | 7C7AE0E00386D025 |
| retained992-replace32 | 992 | 32 | 32 | 1024 | 1015A6FB451BB8A5 |

Each run emits exactly 2 TIME, 160 SAMPLE, 2 MIXED, 1,056 MAP rows, one source marker and two actual assembly-identities, then the only terminal `MIXED_TIME_COMPLETE`. The code verifies actual owner and actor, run count, pick/clip, owner key and derived actor key, exact pending start and stop behavior, actual unique live side membership and every observed round. The existing nonzero-retained and sufficient-start conditions make promotion eligible; the public output does not assert private branch execution. The physical digest depends on physical Entity index/version and their derived keys; actual source captures all map rows. The logical digest is separate and matched to an independent schedule. The validator recomputes the physical digest from every actual map row and every exact key/round, rejects missing/extra rows, invalid or duplicate identities, wrong key1, wrong shape, wrong raw/logical result, nonzero caller allocation, wrong totals, wrong assembly/fixture files and wrong source marker. Do not discard physical fields or overwrite an adverse receipt.

After both actual successful independent Editor runs, invoke the read-only validator from either exact prepared source worktree using the canonical local paths:

```sh
python3 eng/unity/picked-route-cost/verify_mixed_receipt.py \
  --stock-project "$STOCK_PROJECT" --stock-receipt "$STOCK_RECEIPT" \
  --candidate-project "$CANDIDATE_PROJECT" --candidate-receipt "$CANDIDATE_RECEIPT"
```

Exit 0 (`PAIR_CONTENT_MATCHED`) only means exact reported profiles, both actual local loaded assembly/fixture files, independently predicted raw/logical values, and complete physical maps matched. Exit 1 (`HOLD_PHYSICAL_MAP_MISMATCH`) means the reported logical results and independent raw prediction passed but the physical inputs differ. Exit 2 means an invalid or incomplete receipt. Neither status is automatic performance qualification. Preserve the raw results and the actual loader/process/package evidence; publish only a sanitized report, not machine-local paths, personal environment, or raw logs.

Timed interval is main-thread `Pick` plus `CompleteAllTrackedJobs`. CPU is caller-thread `CLOCK_THREAD_CPUTIME_ID`; wall is elapsed Stopwatch ticks. `GC.GetAllocatedBytesForCurrentThread` measures **caller-thread managed bytes only** and must remain zero per sample, not whole-process managed allocation or worker allocation. The additional exact checks are outside the timed interval. This selector exits before native marker calibration, so there is no native allocation count, native bytes, retained memory or peak-memory measurement. No claim of whole-turn throughput, native memory, Windows, Unity GPU or release readiness is warranted.
