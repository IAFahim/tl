# TL #996 — exact .NET-only restore handoff

This is a source-only handoff for the existing Linux operator, not an execution, merge, or Unity request. The integrated candidate is [45f82d1972cabe41931c8b32ddc4b2fe2cda725a](https://github.com/IAFahim/tl/commit/45f82d1972cabe41931c8b32ddc4b2fe2cda725a), accepted main [1e6db19a571599198099f224904c54fccf83987f](https://github.com/IAFahim/tl/commit/1e6db19a571599198099f224904c54fccf83987f). The exact integrated [Linux b2 native result](https://github.com/IAFahim/studio/issues/90#issuecomment-8271641927) is now recorded; **do not repeat that Unity run**. The [existing seven-case stock comparison request](https://github.com/IAFahim/studio/issues/193#issuecomment-8270889147), [rebound to merged main](https://github.com/IAFahim/studio/issues/193#issuecomment-8271164907), has no result yet in the inspected thread. If it has since been claimed or completed, keep that receipt and do not duplicate it.

Only the nonzero incompatible-pack-serial Restore changes in this A/B, not the earlier Leave or Run remainder changes. The stock semantic red and the measured cost operation are **different checks**. The measured diagnostic compares the extra correctness work; it intentionally distinguishes stale stock clock history from corrected history after an actual later edit. It cannot be used to credit stock correctness or whole-game equivalent speed.

## 1. Exact, isolated ordinary Linux build inputs

Use an existing authorized complete local repository containing those exact two commits. No branch update, push, forced runtime setting, new SDK install, or reusing previous built DLLs. Use new local directories outside the existing checkout. In the blocks below `repo`, `out`, and `patch` are absolute paths: the existing repo, a **new** output directory, and the exact adjacent [`restore-cost.patch`](restore-cost.patch) file. The patch is 10,504 bytes, SHA-256 `8c4de01d37c0af83d02031d5fdf0ebefe963489b55787fbd890b8b8df9830c0e`; it adds only the 9,980-byte C# fixture, Git blob `7e495dc7e42af511e79077e7083aff9163d1daa4`, SHA-256 `475e641338195cadcd6471cc517b1f06e1ed7f965dcd666cafa9b4b0a6ada552`.

```bash
set -euo pipefail
export GIT_OPTIONAL_LOCKS=0 GIT_NO_LAZY_FETCH=1
A=1e6db19a571599198099f224904c54fccf83987f
B=45f82d1972cabe41931c8b32ddc4b2fe2cda725a
test "$(git -C "$repo" rev-parse "$A^{tree}")" = 6b224eed620dded2bd18a6b97df5ea04b0508cf5
test "$(git -C "$repo" rev-parse "$B^{tree}")" = 1132360b0d6afbc4938fc00c89d5e2485b0f9130
test ! -e "$out"
mkdir -m 700 "$out"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER=1
export DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=1 MSBUILDDISABLENODEREUSE=1
export NUGET_PACKAGES="$out/packages" DOTNET_CLI_HOME="$out/dotnet-home"
export NUGET_HTTP_CACHE_PATH="$out/http-cache"
proj=tests/Tl.Systems.Tests/Tl.Systems.Tests.csproj

headroom() {
  awk '/^MemAvailable:/ { ok=($2>=5450000) } END { exit !ok }' /proc/meminfo
  df -Pk "$out" | awk 'NR==2 {ok=($4>=8388608)} END {exit !ok}'
  df -Pk "${TMPDIR:-/tmp}" | awk 'NR==2 {ok=($4>=1048576)} END {exit !ok}'
}
make_arm() {
  local arm="$1" ref="$2" tree="$3"
  headroom
  git clone -q --local --no-hardlinks --no-checkout --template= "$repo" "$out/$arm"
  git -C "$out/$arm" checkout -q --detach "$ref"
  test "$(git -C "$out/$arm" write-tree)" = "$tree"
}
build_arm() {
  local arm="$1"
  headroom
  (
    cd "$out/$arm"
    dotnet --info
    dotnet --list-runtimes
    dotnet restore "$proj" --disable-build-servers --disable-parallel -m:1 -nr:false
    dotnet build "$proj" -c Release --no-restore --disable-build-servers -m:1 -nr:false -p:TlChecked=false -p:UseSharedCompilation=false -v:normal
  ) >"$out/$arm-build.log" 2>&1
  for label in Warning Error; do
    test "$(grep -Ec "^[[:space:]]*0 ${label}[(]s[)][[:space:]]*$" "$out/$arm-build.log")" = 1
    test "$(grep -Ec "^[[:space:]]*[0-9]+ ${label}[(]s[)][[:space:]]*$" "$out/$arm-build.log")" = 1
  done
  git -C "$out/$arm" diff --quiet
  headroom
}
```

Keep the repository SDK selection (`global.json`, .NET10.0.401 latestPatch, no prerelease), actual installed runtime/SDK, and the same authorized normal NuGet source for all arms. If only offline restore is approved, use the operator's verified existing local feed configuration and exact package graph; do not silently fall back to network or modify shared caches. Record real Release compiler argv for Core/Gen/Tlb/Systems build, actual optimized `/optimize+`, RELEASE/NET10_0, no TL_CHECKED/DEBUG, current artifact hashes and resolved project/package records. No older compiled output. The minimum headroom checks do not replace existing owner/operator whole-session resource guard, physical quiet reservation, or additional discovered requirements. HOLD if unavailable.

## 2. Direct seven-case stock red — semantic evidence only

Only if still needed, ordinary authorized Linux (no reserved physical timing slot necessary). The unchanged seven tests are already public at [the exact B test file](https://github.com/IAFahim/tl/blob/45f82d1972cabe41931c8b32ddc4b2fe2cda725a/tests/Tl.Systems.Tests/Pack/ClockHistoryPackExitTests.cs). No new fixture code needed; use precisely that blob from B as a test-only overlay on A. Do not overlay the product or add the seed Fact or trace helper.

```bash
d=tests/Tl.Systems.Tests/Pack/ClockHistoryPackExitTests.cs
make_arm stock-red "$A" 6b224eed620dded2bd18a6b97df5ea04b0508cf5
git -C "$repo" show "$B:$d" >"$out/stock-red/$d"
test "$(git -C "$repo" hash-object "$out/stock-red/$d")" = 0aabbce6d24e1e1f122d2fcce3fb617ab673cac0
test "$(sha256sum "$out/stock-red/$d" | cut -d' ' -f1)" = 64f5f591a7a62288fa970fe90080d255eaed2b21375cd426afd253bf0155eb9d
git -C "$out/stock-red" add -- "$d"
test "$(git -C "$out/stock-red" write-tree)" = e2610498350bc0d1b2bcca7667f091d9daa137b0
build_arm stock-red
mkdir -m700 "$out/stock-red-results"
headroom
rc=0
(
  cd "$out/stock-red"
  dotnet test "$proj" -c Release --no-build --no-restore \
    --filter 'FullyQualifiedName=Tl.Systems.Tests.Edges.ClockHistoryPackExitTests.AViewEditAfterLeavingThePackDoesNotCountAnUncrossedLap' \
    --logger 'trx;LogFileName=clock-stock.trx' --logger 'console;verbosity=detailed' \
    --results-directory "$out/stock-red-results"
) >"$out/stock-red-results/console.log" 2>&1 || rc=$?
printf '%s\n' "$rc" >"$out/stock-red-results/exit.txt"
test "$rc" = 1
git -C "$out/stock-red" diff --quiet
test "$(git -C "$out/stock-red" write-tree)" = e2610498350bc0d1b2bcca7667f091d9daa137b0
headroom
```

The exit check alone is **not** evidence. Require actual TRX seven distinct discovered/executed theory rows, parameter set `(0,True),(1,False),(1,True),(2,False),(2,True),(3,False),(3,True)`, six pass, one failure, none skipped/aborted/unexecuted, actual matching TestMethod/codeBase/execution IDs and raw `TL995_CLOCK` receipts. Only valid failure is `(exit:3,poke:True)` at `TL995_UNCROSSED_LAP exit=3 poke=True`: both tick7/key17/Lift2, loose One0/Two1, packed One1/Two0. Genuine wrap (3,False) and other controls must pass. Compile error, different failure, zero tests, or missing raw markers means HOLD. Report the TRX SHA-256, test names and counts, source and binary hashes, and SDK/runtime versions. Keep paths and raw host data private. Existing B unfiltered current Systems 924/924 (accepted 916/916, +7 new rows and +1 seed) and native result are recorded separately; do not claim this unexecuted red until actual result exists. No need to rerun old 88dd3308.

## 3. Eight matched restore cost cells — separate quiet Linux reservation

Only after the current correctness gate and owner/operator approval for a genuinely exclusive same physical Linux host. No Unity/private-output changes, no time measurement on shared busy host, no delay loops, automatic retries, GC/affinity/tiering/governor changes or selection of fastest runs. The same fixture goes onto A/B; no optional sparse optimization in this comparison.

```bash
f=tests/Tl.Systems.Tests/Pack/ClockHistoryRestoreCost.cs
test "$(sha256sum "$patch" | cut -d' ' -f1)" = 8c4de01d37c0af83d02031d5fdf0ebefe963489b55787fbd890b8b8df9830c0e
make_arm stock "$A" 6b224eed620dded2bd18a6b97df5ea04b0508cf5
make_arm fixed "$B" 1132360b0d6afbc4938fc00c89d5e2485b0f9130
for arm in stock fixed; do
  git -C "$out/$arm" apply --check --index "$patch"
  git -C "$out/$arm" apply --index "$patch"
  test "$(git -C "$repo" hash-object "$out/$arm/$f")" = 7e495dc7e42af511e79077e7083aff9163d1daa4
  test "$(sha256sum "$out/$arm/$f" | cut -d' ' -f1)" = 475e641338195cadcd6471cc517b1f06e1ed7f965dcd666cafa9b4b0a6ada552
  expected=df6c92445b52e11cc89282b733bf428b3ef86fb2
  if [ "$arm" = fixed ]; then expected=7127d55b6ba1c4d2f92e6de9683779b240eecf6a; fi
  test "$(git -C "$out/$arm" write-tree)" = "$expected"
  build_arm "$arm"
done
```

Review both actual optimized, unchecked Release compiler records, same ordinary compiler/SDK/package/reference settings, actual product and Test/Tlb carrier identities after clean builds. Wait for exclusive authorized quiet physical slot; root/tester owns actual direct session/terminal custody (raw process PID/start, command, real clean exit and no remaining live testhost/worker before next launch). If process hangs or current available resources fail, preserve output and HOLD, do not bypass safety guard or auto-signal. Capture `uname -a`, `lscpu`, actual allowed CPU list, runtime version/settings, memory/disk and no unrelated jobs, before/after on the same host. Keep raw host identities, absolute paths, logs and TRX local. Share only sanitized aggregate results and hashes, never private details.

At least five independent process runs per arm are required by the matching rule. Use six alternating pairs (AB/BA repeated three times), *not one ABBA of only two processes each*. Each fresh process runs all eight identical cases serially in the same observed order; record actual theory order and process identities. Do not consider copied result files independent. This is separate from 31 warmed inner samples in each theory. The operator can define the following **one-process** command after actual approval. Run one arm only under the existing whole-session guard, verify its complete terminal custody, then proceed to the next arm in the order shown. No automatically repeating loop.

```bash
test "${TL996_RESTORE_COST_APPROVED:-0}" = 1
test ! -e "$out/restore-cost-results"
mkdir -m700 "$out/restore-cost-results"
run_one_cost() {
  local pair="$1" arm="$2" tag=stock dest
  test "${TL996_RESTORE_COST_APPROVED:-0}" = 1
  case "$pair" in 0|1|2|3|4|5) ;; *) return 1;; esac
  case "$arm" in stock) ;; fixed) tag=996;; *) return 1;; esac
  headroom
  dest="$out/restore-cost-results/pair-$pair-$arm"
  mkdir -m700 "$dest" # existing output is an error, never a retry
  (
    cd "$out/$arm"
    TL996_RESTORE_COST_APPROVED=1 TL996_RESTORE_COST_ARM="$tag" \
      dotnet test "$proj" -c Release --no-build --no-restore \
      --filter 'FullyQualifiedName=Tl.Systems.Tests.Edges.ClockHistoryRestoreCost.MeasureRestore' \
      --logger 'trx;LogFileName=restore-cost.trx' --logger 'console;verbosity=detailed' \
      --results-directory "$dest"
  ) >"$dest/console.log" 2>&1
  git -C "$out/$arm" diff --quiet
  headroom
}
# Invoke individually, with verified whole-session completion/custody before each next command:
# run_one_cost 0 stock ; then 0 fixed
# run_one_cost 1 fixed ; then 1 stock
# run_one_cost 2 stock ; then 2 fixed
# run_one_cost 3 fixed ; then 3 stock
# run_one_cost 4 stock ; then 4 fixed
# run_one_cost 5 fixed ; then 5 stock
```

Retain all 12 per-process TRX locally. Verify the eight identity joins in each: same/changed/missing/zero × capacity4096, active4096 or 64 (sparse one row at each word end). Every selected result passed and every `TL996_RESTORE_HEADER`, 3 LOADs, PROOF, 31 SAMPLEs indexed 0..30 and COMPLETE present in raw output. No build/test skip or lost marker credit. Check loaded Core/Test/Tlb SHA/path against fresh artifacts and immutable post-run hashes, same runtime/arch/frequency/actual CPU profile, exact callerAlloc0 for all measured warm samples. Match the library SHA-256 digest and image length in bytes (no raw snapshot identity claim), logical timed hash, retained playerBytes/packBytes and exact per-case proof counts across arms. Actual Dense/Running state must follow saved/current serial relation: same restores active packed+Running both; zero neither; changed/missing loose both, stock active Running versus B zero Running. The intentionally **untimed** two steps with edit at tick7 produce adverseWraps2/running active only on incompatible stock, while B and same/zero controls yield one lap/running zero; retain different adverseHash for incompatible stock, equality for controls. Do not equate immediate restored logical state with later correct game semantics.

Each process measures 31 warmed repeated Restore operations (a restore-to-same-input and validation happen outside timer) with one caller; compute each process median by its actual Stopwatch frequency, report all six process medians per arm and all paired ratios/cell plus median, raw hashes and allocation/native retention. These are whole Restore diagnostic times for this input, not scalar playback latency, whole engine speed, total process allocation/RSS, or Unity/Burst proof. No 2x or general speed claim. Actual slowdown/zero allocation failure/HOLD is reported, not waived. Current native/portable gates remain distinct. Return real untimed assembly/PMU receipts when available, or note unavailable without changing settings.
