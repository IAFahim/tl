# TL #929: isolate the corrected Motion declaration on the pinned runtime

## Why this is new (and why it is not a release or pin fix)

Motion [#14](https://github.com/IAFahim/tl.motion/pull/14) was merged on 31 Dec 06:35 as `4eaecab7c16b040cba269f3a6472efdb6d2db8b0`, from `ae5659a4e4790505458c19761ef4ede547bae43e`. The known actual b2 report [8246399848](https://github.com/IAFahim/studio/issues/90#issuecomment-8246399848) passed all 111 native GoesBack cases (TL38, Motion73) on prior combined TL tree `efbf45c88a2a0fa2d4b0e3e3fa11cbade3d5cb12` with the newer Motion #14 tree; the later [8249142291](https://github.com/IAFahim/studio/issues/90#issuecomment-8249142291) completed that same candidate unsplit with Burst on, EditMode 1516 passes/4 expected skips and PlayMode 363 passes. The early split/exit-134 explanation was superseded, intermittent abort still unexplained. That actual green does not isolate the old Motion runtime: original pinned Motion tree and accepted #14 differ in **three leaves**, the declaration, `Tl.Pack.Motion/Motion.cs` and `Tl.Pack.Motion.Tests/MotionPackTests.cs`. The later exact old-pin [8270173521](https://github.com/IAFahim/studio/issues/90#issuecomment-8270173521) on TL integration5fa (41d base) is still the real red: all-packs Edit1551/1556, four ordinary skips, sole MoveClip/Tint false proof; Play363 green. Do not repeat it unchanged.

[Coordination 8270202134](https://github.com/IAFahim/studio/issues/193#issuecomment-8270202134) explicitly asks the Motion owner for the test-only backport and gives expected tree b94a9516. The current [portable 88/88](https://github.com/IAFahim/tl/actions/runs/53112735020/job/164470078712) exact composition is frozen main56f + prior5fa + #1000, candidate tree a2653f2b; its IDs were independently verified fresh. Neither the earlier native green nor the current portable green proves the exact old runtime with corrected declaration. This is a distinct one-shot source diagnostic to make that isolation explicit. It never requires a Motion owner-branch change or replacing the tracked TL gitlink. The owner still decides whether to publish/accept an actual backport commit or approve another compatible revision. No release, merge, automatic qualification, native dispatch or performance test proposed here.

## Pinned physical inputs

* TL public helper commit `9c0c3f9f26ccaa9f48880d996d377c79dfd50b40`, helper tree `ae6aaf9cf50668310f8c0c327cacaed160365234`, sole parent `56f248173c3744e9ddf5d6cc2a1c22f2b7ddc3ef`; public previous integration `5fa95f9d8f9dad959ed5e356ad219cc9b5fcc47d`. Exact public helper source function materialize reconstructs 12 overlay leaves including #1000's two unique-match edits in both GoesBack copies, full tree `a2653f2b714abf114db5fe65fa21e8d4ed908b79` (2366 leaves, including one gitlink). Ordinary native wrapper at 56f `eng/unity/test-com-tl-unity.sh` blob9cae6042, mirror sync6c2397bd, menu probee3d9d716, results checkerbc98bdbaf. No modifications to these scripts, analyzers, tests or package versions.
* Actual tracked Motion gitlink remains `3c7293f7e308b0baf9f662c7bc88eb91774e7ee6`, original tree `ab2c81beb9bee85bf65b64e2f78955505a7fec24`, 97 regular0644 files /326,977 bytes, no other gitlinks/symlinks. The **plain disposable directory** installed by the test has the same 96 other file bytes, with exactly one corrected 5301-byte file:
  `Tl.Unity.Pack.Motion.GoesBack.Tests/MotionClipsGoBack.cs` original Git `68a7b4dfcaed04bbb6755b5d86c091d4218ae786` /5315 bytes, accepted corrected Git `6231ae409585a8ecd3ade8f51f2724221bfb4993` / SHA256 `d02ea7b0587436cc9877b11a6ea99f1f8b14981d86cf64b75de2e533731f7ce4`. Unique literal `[GoesBack(typeof(MoveClip), typeof(Pose), typeof(Tint), typeof(LocalTransform))]` → `[GoesBack(typeof(MoveClip), typeof(Pose), typeof(LocalTransform))]`. All authored timeline and independent Tint proofs are unchanged. Whole physical overlay tree `b94a95166a0dcbc4a551d6815ed7544a3f5d3127`, 97 files /326,963 bytes. b94 is a **tree**, not a public commit. Do not change the gitlink to that tree or to newer Motion, do not edit an original Motion checkout, do not claim a clean as-pinned release.
* Licensed Linux x64 Unity `7000.0.0b2` revision `60b2a45256de`, normal Burst on, no other running Editor or reserved timing workload. Preserve ordinary package resolution and menu readiness; this is functional, not a clock/cost test.

## Optional minimal source preparation / existing functional entry point

No new CI, test runner, native fixture, workload, package edits, feature toggles or prior artifact transport. The separate source-only preparation/check helper (adjacent `scratch-source.py`, expected SHA256 `2c46e7f5cb2de6f3e82c5cac2a4f91ff047a753bcac8e3212384cf052a0650a3`) imports only the authenticated existing public helper's materialize function, not its portable main. It reconstructs full TL into a fresh disposable TL clone, retains detached base index/gitlink, verifies every physical Git-tracked source byte/mode, and copies both the original Motion package and the one replacement into the empty package path as non-Git files. It reads the Motion Git object store only; no Motion checkout/commit/index/write-tree. No managed or Editor launch within it. Nothing is written to any previous checkout. It also requires a canonical same-user mode-0700 scratch root, private clone Git/object directory and exact clone/prior top-levels and shared prior worktree common directory inside that root, separate bare Motion object storage, exact initial scratch child census (only the three stores, checked helper and optional empty new source-before receipt), detached exact commits, empty Motion package before/after the disposable TL checkout, no redirected Git environment or pre-existing source-proof/probe/reports, and no submodule checkout recursion or symlinked new overlay path. Keep the before and after receipts. This guide itself is not a test result.

Only after separate authorization and host reservation, the operator can use these commands with a newly created scratch directory, no shared clones or projects. Set SOURCE_HELPER to the supplied exact source-only preparation/check helper and UNITY to the separately verified licensed b2 executable. Do not reuse any earlier path, initialize/update submodules, modify package pins, or execute scripts from comments. All local scratch is retained if a step fails or a run is interrupted.
```bash
set -euo pipefail
umask 077
for name in GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_COMMON_DIR GIT_OBJECT_DIRECTORY \
    GIT_ALTERNATE_OBJECT_DIRECTORIES GIT_NAMESPACE GIT_PREFIX GIT_CONFIG_COUNT \
    GIT_CONFIG_PARAMETERS GIT_CONFIG_SYSTEM GIT_CONFIG_GLOBAL GIT_CONFIG; do
    if printenv "$name" >/dev/null; then
        printf 'HOLD: ambient Git redirect %s\n' "$name" >&2
        exit 2
    fi
done
test -f "$SOURCE_HELPER"
test ! -L "$SOURCE_HELPER"
printf '%s  %s\n' 2c46e7f5cb2de6f3e82c5cac2a4f91ff047a753bcac8e3212384cf052a0650a3 "$SOURCE_HELPER" | sha256sum -c -
test -x "$UNITY"
S="$(mktemp -d)"
S="$(realpath -e -- "$S")"
test -d "$S"
test ! -L "$S"
test "$(realpath -e -- "$S")" = "$S"
test "$(stat -c %u -- "$S")" = "$(id -u)"
test "$(stat -c %a -- "$S")" = 700
children="$(find "$S" -mindepth 1 -maxdepth 1 -print -quit)"
test -z "$children"
trap 'printf "Scratch retained: %s\n" "$S" >&2' EXIT
trap 'printf "HOLD: interrupted; retain %s and verify own Editor/process exit before further work\n" "$S" >&2; exit 130' INT
trap 'printf "HOLD: terminated; retain %s and verify own Editor/process exit before further work\n" "$S" >&2; exit 143' TERM
export GIT_OPTIONAL_LOCKS=0 GIT_NO_LAZY_FETCH=1
for p in "$S/tl" "$S/prior" "$S/motion-objects" "$S/scratch-source.py"; do
    test ! -e "$p"
    test ! -L "$p"
done
git -c core.hooksPath=/dev/null -c submodule.recurse=false clone --no-checkout --no-recurse-submodules https://github.com/IAFahim/tl.git "$S/tl"
git -C "$S/tl" -c core.hooksPath=/dev/null -c submodule.recurse=false checkout --detach --no-recurse-submodules 9c0c3f9f26ccaa9f48880d996d377c79dfd50b40
git -C "$S/tl" -c core.hooksPath=/dev/null -c submodule.recurse=false worktree add --detach "$S/prior" 5fa95f9d8f9dad959ed5e356ad219cc9b5fcc47d
git -c core.hooksPath=/dev/null clone --bare --no-tags https://github.com/IAFahim/tl.motion.git "$S/motion-objects"
test ! -e "$S/scratch-source.py"
test ! -L "$S/scratch-source.py"
cp -- "$SOURCE_HELPER" "$S/scratch-source.py"
printf '%s  %s\n' 2c46e7f5cb2de6f3e82c5cac2a4f91ff047a753bcac8e3212384cf052a0650a3 "$S/scratch-source.py" | sha256sum -c -
for p in "$S/source-before.json" "$S/source-after.json" "$S/wrapper.log" "$S/exit.txt"; do
    test ! -e "$p"
    test ! -L "$p"
done
python3 -I -B "$S/scratch-source.py" prepare "$S" | tee "$S/source-before.json"
# These must be four independent guards, not a short-circuited && list.
test ! -e "$S/probe"
test ! -L "$S/probe"
test ! -e "$S/reports"
test ! -L "$S/reports"
test ! -e "$S/wrapper.log"
test ! -L "$S/wrapper.log"
set +e
(cd "$S/tl" && TL_UNITY_PACKS=1 TL_UNITY_PROBE="$S/probe" TL_UNITY_REPORTS="$S/reports" UNITY="$UNITY" bash eng/unity/test-com-tl-unity.sh) 2>&1 | tee "$S/wrapper.log"
codes=("${PIPESTATUS[@]}")
set -e
test ! -e "$S/exit.txt"
test ! -L "$S/exit.txt"
printf 'wrapper=%s tee=%s\n' "${codes[0]}" "${codes[1]}" | tee "$S/exit.txt"
test ! -e "$S/source-after.json"
test ! -L "$S/source-after.json"
python3 -I -B "$S/scratch-source.py" verify "$S" | tee "$S/source-after.json"
cmp "$S/source-before.json" "$S/source-after.json"
test "${codes[0]}" = 0
test "${codes[1]}" = 0
```
Fresh paths mean the ordinary wrapper's cleanup operations affect only this project. Do not invoke `git submodule update` or reinitialize after preparation; the actual manifest uses `file:<scratch>/tl/packs/Motion` and testables include `com.tl.pack.motion`. Source verify compares every 2365 ordinary TL leaf and all 97 Motion package leaves, not merely parent Git status (which alone cannot attest a plain uninitialized submodule directory). Unexpected .meta/generation or source drift is HOLD, not cleaned away. The scratch path is new, canonical, same-user, private and initially empty. The source helper makes only the expected detached checkout and source overlay inside that new private TL clone. It performs no cleanup/deletion of existing user source or projects; the ordinary wrapper's guarded project creation may remove only its still-absent exclusive new probe path. The INT/TERM/EXIT traps preserve everything; they never kill or clean unknown processes. This is a separate authorized host operation: after any interruption, record HOLD, have the operator confirm actual owned Editor/helpers have ended using the host's existing ownership controls, and do not re-enter the script, reuse the partial project or launch another task until then. No claim that a signal trap can prove detached Editor termination. Git objects and public commits only; no previous private artifacts or local history are required.

## Minimum actual receipt and acceptance

One fresh project normal all-packs EditMode + PlayMode, no reruns of as-pinned red, no standalone old proof or redundant portable run. If any host admission, script exit, import, source tree, test count or named row fails, preserve and HOLD, no retry or suppress. Keep actual Editor version/revision, OS, Burst on (no forced disabled assemblies), fresh source-tree before/after JSON, unchanged gitlink and explicit b94 actual installed package, actual local manifest and package lock/dependency identities, menu Generate and RequireReady log success, wrapper log/exit, raw EditMode/PlayMode XML and editor logs SHA256, actual assembly/per-suite row counts/outcomes, candidate test/source assembly identity and no new C#/Burst warnings/errors. Logs/XML/raw manifest can remain with authorized operator; public receipt can report exact hashes/counts and actual named failures rather than private hardware/paths. Explicitly verify `Tl.Unity.Pack.Motion.GoesBack.Tests` real assembly coverage and the generated `MoveClip in MotionClipsGoBack.EveryMotionAtOnce` **passes**, separate `MoveClip in MotionClipsGoBack.MoveOnce`, `TintClip in MotionClipsGoBack.TintOnce` pass, and `TintTheShownColors` if actual existing URP define is present (no new dependency solely to manufacture it). Every required ordinary native fixture incl TL GoesBack and all-packs official checker must pass; retain existing known platform skips by actual names, no new skips/no assertion relaxation. Earlier actual Motion73/73 and 30 generated cases are useful comparison census, not assumed exact entire latest suite total. Zero failures and corresponding all-packs PlayMode outcomes required for this native diagnostic. Any exit134 remains genuine failure.

Even green is explicitly **frozen-a265 + physical b94 diagnostic only**. It does not make the published TL pin valid, assert newer Motion runtime behavior, merge #929, update Studio, qualify Windows/graphics/device, or authorize an owner backport. The known as-pinned red remains until a real compatible accepted revision/pin and its actual full native/ordinary gates are qualified.
