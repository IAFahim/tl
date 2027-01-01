# TL #942: 8 retained, 24 replaced

This comparison targets the [previous 13.8% slowdown](https://github.com/IAFahim/studio/issues/90#issuecomment-8273774853). Do not use the old PR head or rerun other shapes here. Use two completely new project directories, not old projects with caches removed.

## Product inputs

- Stock direct commit 60b75cd0a83d6e25302e01eef9f157c8e9bb1edd, tree fa1060b08a1fe662baf705f075be2fff4b422095, resolver 67985c9b6cc96f0f3194c1d8e2ace41979c6666a.
- Candidate direct commit fcfa6a5c941b273eb5f61114e26e8760f12a8e3a, tree 7a4939472f8ba3a59423b0b99a0225b3d3d806f7, resolver 4312003bfec1781ad933b9742127ef7c90927470. Actual GitHub commit verified two parents 60b75cd0a83d6e25302e01eef9f157c8e9bb1edd and b292d7adb3fb13a9c450816d0bf61fd94a021f0d, actual three path delta against current main. This is the published newer source itself, not a projected re-merge of b292 on main. The previous b292 projection is not the candidate. Both products retain exact Motion submodule 3c7293f7e308b0baf9f662c7bc88eb91774e7ee6 and tracked analyzers 61ef1a13ebc07ed659edc81fa02fb101b5ae0d3a (Tl.Gen.Plain.dll) and 128eff84bbe053ecd603971cb94490c5d68e8459 (Tl.Gen.Unity.dll).
- Use the adjacent `tl942-small-retained.patch`, SHA-256 `185ab530b78511e8aac9403e5677c6df268a0c7f793b953ac003d46c81a684b3`. The staged files are diagnostic inputs only. Do not commit them to the product.
  - `eng/unity/picked-route-cost/Bench.cs`: 26394 B, Git 53b14dac0baa4ae980af461a1dbad6b0da16b3e3, SHA-256 bd658a08ed825f4324594f89940e65302b610d800ba79f0aa46458f8ab19e602.
  - `eng/unity/picked-route-cost/Tl.Unity.PickedRouteCost.asmdef`: 277 B, Git 322fc2374a65eabe6742c8d6fa62e0e52f164a82, SHA-256 b59d2e6a123fa835189b91d460f3144c4825b8a361cd26c17f7d99c90f288301.
  - `eng/unity/picked-route-cost/verify_mixed_receipt.py`: 9347 B, Git f6e91b945dfbc6c84061fb5869566fb063634361, SHA-256 3974c98caed561a0daf7b2dee88606133396b2992b31f0786320cf8c96c016b5.

## Procedure

Use canonical absolute `REPO` (clean full authorized checkout), `RUN` (fresh owned existing empty directory outside repo) and `PATCH` (canonical absolute supplied file) set by operator. No fetch, workflow, commit or push. Both exact commits and previously approved dependency objects must already exist. If live owner-approved comparison or head differs, stop for rebind. Prepare distinct detached worktrees, candidate at the direct fcfa commit. Do not restore b292 leaves onto a current base.

```sh
(
  set -eu
  test "$(realpath "$REPO")" = "$REPO"
  test "$(realpath "$RUN")" = "$RUN"
  test "$(realpath "$PATCH")" = "$PATCH"
  case "$RUN/" in "$REPO/"*) echo "Pick a work root outside the repository" >&2; exit 1;; esac
  test -z "$(git -C "$REPO" status --porcelain=v1 --untracked-files=all)"
  test -z "$(find "$RUN" -mindepth 1 -maxdepth 1 -print -quit)"
  printf '%s  %s\n' '185ab530b78511e8aac9403e5677c6df268a0c7f793b953ac003d46c81a684b3' "$PATCH" | sha256sum -c -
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
        stock) commit=$base; tree=fa1060b08a1fe662baf705f075be2fff4b422095; staged=0c02543ddec268a0d3726fc5ec89bd6a2e6ccc63; resolver=67985c9b6cc96f0f3194c1d8e2ace41979c6666a ;;
        candidate) commit=$head; tree=7a4939472f8ba3a59423b0b99a0225b3d3d806f7; staged=573f8deb3b6962733ac6f7b84700399644be0cb6; resolver=4312003bfec1781ad933b9742127ef7c90927470 ;;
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
      test "$(git diff --cached --name-only)" = "$(printf '%s\n' eng/unity/picked-route-cost/Bench.cs eng/unity/picked-route-cost/Tl.Unity.PickedRouteCost.asmdef eng/unity/picked-route-cost/verify_mixed_receipt.py)"
      test "$(git hash-object eng/unity/picked-route-cost/Bench.cs)" = 53b14dac0baa4ae980af461a1dbad6b0da16b3e3
      test "$(git hash-object eng/unity/picked-route-cost/Tl.Unity.PickedRouteCost.asmdef)" = 322fc2374a65eabe6742c8d6fa62e0e52f164a82
      test "$(git hash-object eng/unity/picked-route-cost/verify_mixed_receipt.py)" = f6e91b945dfbc6c84061fb5869566fb063634361
      git status --porcelain=v1 --untracked-files=all > "$RUN/$arm-source-before.txt"
      git diff --cached --name-status
      git ls-tree -r "$tree" -- unity/com.tl.unity > "$RUN/$arm-package-source.txt"
    )
  done
)
```

On any guard failure retain evidence and stop. Use the operator's existing approved local package import method, materialize the exact product's package subtree from its product tree if needed (git archive of verified tree, not the mutable working branch). Use two independently fresh projects, one per product, both same approved Unity 7000.0.0b2, existing Burst2.0.0, Entities/Entities Graphics/Collections7.0.0 graph and matching system/compiler settings. Confirm actual resolved package manifests/lock and source closure, Motion gitlink if used, actual DLL sources and full Editor import logs. Check the destination is absent (including any symlink), then copy only the exact Bench.cs and asmdef into each corresponding project's new Assets/RouteCost/Editor; verify absent targets and let Unity generate metadata. Do not import validator or hand-edit serialized project/assets. Do not change safety, GC, worker settings, leak detection or any existing checks to make a receipt pass. Actual loaded DLL paths and raw files are independently required; marker strings alone do not prove source.

## Small-only matched measurement, only in approved quiet slot

Perform five complete pairs, predeclared AB BA AB BA AB order, stock=A, candidate=B. Fresh Editor process per arm (ten total), two separately prepared stable projects, one process at a time, same previously approved host/worker/affinity/quiet and package profile, no recompilation during timed runs. No automatic retry, best-sample selection, warmup/timing change, or old six/large selector. Each raw log and receipt path must be fresh absent absolute canonical files. Record actual command/start/terminal, exit0, loaded source/assembly identity, exact package graph, quiet evidence and normal actual b2/Burst execution. If any prerequisite or physical map changes, keep raw data and HOLD. The commands below are templates, not a fixed order. Reverse the order for pairs 2 and 4. Use PAIR=1..5 and distinct files for every process.

```sh
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$STOCK_PROJECT" \
  -logFile "$STOCK_LOG" -executeMethod RouteCost.Bench.RunSmallRetainedTimed \
  -routeCostArm stock -routeCostRep "$PAIR" \
  -routeCostResolver 67985c9b6cc96f0f3194c1d8e2ace41979c6666a \
  -routeCostOut "$STOCK_RECEIPT"

"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$CANDIDATE_PROJECT" \
  -logFile "$CANDIDATE_LOG" -executeMethod RouteCost.Bench.RunSmallRetainedTimed \
  -routeCostArm cached -routeCostRep "$PAIR" \
  -routeCostResolver 4312003bfec1781ad933b9742127ef7c90927470 \
  -routeCostOut "$CANDIDATE_RECEIPT"
```

One shape only: 32 rows, 8 retained, 24 replaced, 12 warm rounds, 128 measured rounds, 3,072 starts. Exact expected logical digest 7C7AE0E00386D025. Per arm exactly one ENV, two ASSEMBLY, one MIXED_SOURCE, one TIME, 128 SAMPLE, one MIXED, 32 MAP and a unique terminal MIXED_TIME_COMPLETE (167 lines). Original actual live route, stop/pending/apply, ownership, key/slot/timeline and observed per-round checks retained. Caller thread CPU CLOCK_THREAD_CPUTIME_ID and wall Stopwatch unchanged, same measured region Pick+CompleteAllTrackedJobs. All caller-thread managed allocation samples must be zero; no native allocation count/bytes, retained/peak, workers/whole-process allocation or whole-frame claim. The selector still returns before native marker calibration exactly as prior mixed selector. No calibration or profiler added to timed path.

After each pair's actual successful Editor exits, run from the corresponding verified source using canonical paths:

```sh
python3 "$RUN/stock/eng/unity/picked-route-cost/verify_mixed_receipt.py" \
  --stock-project "$STOCK_PROJECT" --stock-receipt "$STOCK_RECEIPT" \
  --candidate-project "$CANDIDATE_PROJECT" --candidate-receipt "$CANDIDATE_RECEIPT"
```

Exit0 PAIR_CONTENT_MATCHED: exact one-shape receipt, source/fixture/loaded local hashes, independent raw/logical prediction and all physical maps matched. Exit1 HOLD_PHYSICAL_MAP_MISMATCH: valid logical/raw-per-arm but no matched cost. Exit2 invalid/incomplete. No automatic cost qualification from any status. Require all five pairs actual and matched; same actual product/bench DLL hashes within each arm, same reported environment across all ten, separately prove exact project packages, actual process/quiet profile and no recompile. Preserve all raw rows, especially slower pairs; use prior typical median of five per-run sample medians divided by24, total each run's full TIME row per start, wall separately from CPU. Report per-pair deltas, no timing threshold change. Keep physical and logical evidence separate. Do not claim native memory or release qualification. After final close recheck exact source commits, staged trees, patch SHA, package source/fixture/loaded DLL, compare git status to saved before files; no modifications should have occurred. If no authorized quiet licensed slot, no execution.


## Evidence for the full comparison

Keep a single ordered record of all ten starts and exits, with the pair number, side, distinct raw receipt and log locations and SHA-256 values. Keep paths and machine identifiers local. For the public report share the build and package versions, hashes, all five pair deltas, numerical results and any failures, not private paths. A per-pair parser pass alone does not verify the order, environment or complete study. Report the result as resolver time, not as proof of a particular internal path, whole-frame cost or native memory use.
