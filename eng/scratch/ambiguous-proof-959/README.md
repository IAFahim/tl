# Issue #959: reproduce ambiguous proof dispatch on current .NET source

This is a disposable, test-only diagnostic for [#959](https://github.com/IAFahim/tl/issues/959), using the public source at commit [1e6db19a](https://github.com/IAFahim/tl/commit/1e6db19a571599198099f224904c54fccf83987f). The original issue already reports an actual older-package false green; the following current-source fail-clear comparison is **unexecuted**. The counts below are expected outcomes to verify, not new results. This packet is the current-source disposable comparison only; neither patch is a published fix.

Two distinct samples intentionally have the same displayed proof label. The first changes Glow from zero to three, and the second deliberately changes nothing. The ordinary sample and coverage check remain valid. The proposed fix keeps unique labels and rejects an ambiguous label before invoking either callback; it does not rename the two samples or assign either one separate proof credit.

## Inputs

Save the supplied plain unified diffs next to two disposable worktrees:

- `tl959-demo.patch` (16,113 bytes, SHA256 `f8a96371bba39c5b437b9da45f07048c4b55511d1312cf7abcbba45bab92af2e`): same exact test sources for both arms. Adds two independent SDK xUnit projects under `diagnostics/Tl959/OrderA` and `OrderB` plus shared Glow fixture, and five independent ordinary regression cases under the existing Testing tests.
- `tl959-failclear.patch` (2,314 bytes, SHA256 `47b77193b194bdd071f22e13a03ef0e7fe60dcbfcd95b29b63d31b16b5591830`): candidate only, exactly two changes in `GoesBack.cs` and its existing Unity source mirror. Both files should change from Git blob `8c8dfb86d76d3c9b3b0fdaac5466f7c06aa7b95e` to `e4905ebbd50c14fb0ae6ee2554a987c9be09f70a`.

The two console test projects use ordinary ProjectReference to the current Core, Rewind, Tlb and Testing projects and the current Gen.CSharp project as a netstandard2.0 analyzer, not an installed TL package or a developer-specific binary. Test SDK18.13.0, xUnit2.9.3, VSTest adapter4.0.2 match the public Testing project. Use Linux x64 and the repository's ordinary supported .NET SDK (global.json 10.0.401 latestPatch; 10.0.403/.NET10.0.14 gives the comparable runtime profile). Record `dotnet --info` and actual adapter/runtime banner. Use an idle machine with sufficient ordinary build/test resources. Both diagnostic projects explicitly enable unsafe blocks, as the TL generated systems contain unsafe code and direct analyzer project references do not import the package's build-transitive setting. Do not change warning settings, adapter, source generator, processor count or runtime options.

## Prepare the two worktrees

From a clean full checkout of the public repository, save the two supplied patch files in its parent directory under the exact names above. Ensure the destination worktree paths do not already exist. The following preparation is checked in a subshell: a failed digest, checkout, patch, tree or source check stops the block. Staging the two patches is intentional, solely in the detached disposable worktrees so the exact complete tree includes every new file. Do not commit or push either diagnostic worktree.

```sh
(
  set -eu
  test -z "$(git status --porcelain=v1 --untracked-files=all)"
  (
    cd ..
    printf '%s  %s\n' \
      'f8a96371bba39c5b437b9da45f07048c4b55511d1312cf7abcbba45bab92af2e' tl959-demo.patch \
      '47b77193b194bdd071f22e13a03ef0e7fe60dcbfcd95b29b63d31b16b5591830' tl959-failclear.patch | sha256sum -c -
  )
  git worktree add --detach ../tl959-stock 1e6db19a571599198099f224904c54fccf83987f
  git worktree add --detach ../tl959-fixed 1e6db19a571599198099f224904c54fccf83987f
  cd ../tl959-stock
  test "$(git rev-parse HEAD)" = 1e6db19a571599198099f224904c54fccf83987f
  test "$(git rev-parse HEAD^{tree})" = 6b224eed620dded2bd18a6b97df5ea04b0508cf5
  test -z "$(git status --porcelain=v1 --untracked-files=all)"
  git apply --check --index ../tl959-demo.patch
  git apply --index ../tl959-demo.patch
  git diff --cached --check
  git diff --exit-code
  test "$(git write-tree)" = 1f84456a68d33cc4e2e96eecb96669032b22b437
  git diff --cached --name-status
  git status --short --untracked-files=all
  dotnet --info
  cd ../tl959-fixed
  test "$(git rev-parse HEAD)" = 1e6db19a571599198099f224904c54fccf83987f
  test "$(git rev-parse HEAD^{tree})" = 6b224eed620dded2bd18a6b97df5ea04b0508cf5
  test -z "$(git status --porcelain=v1 --untracked-files=all)"
  git apply --check --index ../tl959-demo.patch
  git apply --index ../tl959-demo.patch
  git apply --check --index ../tl959-failclear.patch
  git apply --index ../tl959-failclear.patch
  git diff --cached --check
  git diff --exit-code
  test "$(git write-tree)" = 9ac339ef89d18c817140b79a673bd66c580a5ab0
  git diff --cached --name-status
  git status --short --untracked-files=all
  dotnet --info
)
```

The stock staged tree has eight added test files, and the candidate staged tree has those same eight additions plus exactly two modified mirror files. There must be no other unreviewed source paths, and no unstaged differences. The expected full trees include every tracked path and the unchanged Motion gitlink.

Both HEADs must be the named commit. Both have the same diagnostic inputs; only fixed has the two changed production files. Check the exact product and mirror identities in each:

```sh
git hash-object extensions/Tl.Testing/GoesBack.cs
git hash-object unity/com.tl.unity/Tl.Unity.Testing/Rules/GoesBack.cs
git hash-object extensions/Tl.Testing.Tests/AmbiguousProofNameTests.cs
```

The common independent test file must be `166fe21b7e311789af29a715872cc87405cd398b`. Both source mirrors must match each other.

## Build and run each arm

Use the **same** following commands from the root of each worktree. Build all three projects normally, one after another, using the repository's normal NuGet and project references. Require actual successful builds with no compiler warning/error; no copying DLLs across arms or using old bin/obj outputs. If any build/setup fails, keep the failure and stop that arm; it is not a successful negative test.

```sh
dotnet build extensions/Tl.Testing.Tests/Tl.Testing.Tests.csproj -c Release
dotnet build diagnostics/Tl959/OrderA/Tl959.OrderA.csproj -c Release
dotnet build diagnostics/Tl959/OrderB/Tl959.OrderB.csproj -c Release
```

Inspect the generated `Tl.EveryClipGoesBack.g.cs` under each diagnostic project's `obj/generated`: it must use xUnit MemberData whose cases call GoesBack.Cases and whose Forward_and_back method calls GoesBack.Prove. The genuine compiler-generated tests, not an imitation of dispatch, are the subject here.

Run the following tests separately. The diagnostic projects intentionally have red results. Record each actual exit immediately (do not mask nonzero exit as success); if a test fails for another reason or has missing/extra results, record that instead of treating it as the expected failure.

```sh
dotnet test extensions/Tl.Testing.Tests/Tl.Testing.Tests.csproj -c Release --no-build --no-restore --filter 'FullyQualifiedName~Tl.Testing.Tests.AmbiguousProofNameTests' --logger 'trx;LogFileName=dynamic.trx' --results-directory TestResults/tl959
printf 'exit=%s\n' "$?"
dotnet test diagnostics/Tl959/OrderA/Tl959.OrderA.csproj -c Release --no-build --no-restore --logger 'trx;LogFileName=order-a.trx' --results-directory TestResults/tl959
printf 'exit=%s\n' "$?"
dotnet test diagnostics/Tl959/OrderB/Tl959.OrderB.csproj -c Release --no-build --no-restore --logger 'trx;LogFileName=order-b.trx' --results-directory TestResults/tl959
printf 'exit=%s\n' "$?"
```

All three results files must be fresh in each worktree. Preserve the actual build output, test exit, TRX, generated source, package graph/actual SDK banner, and hashes of the local binaries. After the builds and runs, recheck `git diff --cached --check`, `git diff --exit-code`, `git status --short --untracked-files=all` and `git write-tree` in each worktree against the exact prepared tree, with only the expected ignored build/test outputs and no new source. Recheck the two patch SHA256 values from the parent directory. If any source or index identity has changed, do not attribute the results to this packet. Compare, for example, the Testing assembly copied into every test output against the freshly built Testing assembly in that same arm:

```sh
sha256sum extensions/Tl.Testing/bin/Release/net10.0/Tl.Testing.dll
sha256sum extensions/Tl.Testing.Tests/bin/Release/net10.0/Tl.Testing.dll
sha256sum diagnostics/Tl959/OrderA/bin/Release/net10.0/Tl.Testing.dll
sha256sum diagnostics/Tl959/OrderB/bin/Release/net10.0/Tl.Testing.dll
```

These four hashes must agree within an arm. The test DLLs and SDK source inputs should correspond to that arm; do not require identical DLL bytes built in different absolute roots. Check each TRX TestDefinition/codeBase/executor and result/entry identifiers against its fresh correct test image and actual adapter. No duplicate, skipped or unexecuted logical result counts should be accepted as a successful proof.

## Expected exact evidence

The independent regression filter should run five named rows:

| Case | Stock | Fail-clear |
|---|---|---|
| AmbiguousLabelCannotDispatchEitherNamespace(false) | red | pass |
| AmbiguousLabelCannotDispatchEitherNamespace(true) | red | pass |
| AmbiguousOverloadsCannotDispatchEitherMethod | red | pass |
| RecordedAndDirectionalLabelsRemainDistinct | pass | pass |
| TheSameUniqueLabelInSeparateAssembliesDispatchesLocally | pass | pass |

Stock 2/5 (exit1) with the three wrong-callback ApplicationException sentinel failures versus the expected InvalidOperationException. Candidate 5/5 (exit0). The positive controls exercise ordinary labels, recorded suffix, separate assemblies and overload identity, not merely list size.

The two Order assemblies each have four actual logical rows: one explicit `BothActualSamplesAreDiscoveredButNeitherGetsAmbiguousCredit` Fact plus the three concrete generated proof rows `every clip has a proof`, `GlowClip in ConsumerProofs.Shines`, `GlowClip in Samples.Replays` (the duplicate displayed identity). The reflection order determines the stock outcome, **not** the source filename or intended declaration order. Require an observed Good-first and an observed Bad-first assembly; if both are the same order, the full two-order discriminator is incomplete. Both original orders should be observed consistently in their corresponding fresh candidate runs.

| Observed reflection order/arm | Direct diagnostic | Coverage | Ordinary sample | Generated ambiguous label | Expected total |
|---|---|---|---|---|---|
| Stock Good-first | red | pass | pass | **false green** | 3 pass, 1 fail |
| Stock Bad-first | red | pass | pass | red (Glow never changed) | 2 pass, 2 fail |
| Candidate Good-first | pass | pass | pass | deliberately red (InvalidOperationException) | 3 pass, 1 fail |
| Candidate Bad-first | pass | pass | pass | deliberately red (InvalidOperationException) | 3 pass, 1 fail |

All four Order project runs have expected exit1. The two stock explicit diagnostic output rows `PROOF_REFLECTION` and `PROOF_AMBIGUITY` must establish actual discovered methods and direct callback counters: both valid direct Checks exercised; stock Good-first has error=none with Good invocation count increasing and Bad unchanged; stock Bad-first error=Tl.Testing.DoesNotGoBackException with Bad increasing and Good unchanged. Candidate must report error=System.InvalidOperationException, unchanged Good and Bad invocation counters after ambiguous dispatch, exactly one occurrence of the ambiguous label and intact ordinary/coverage labels. Candidate generated ambiguous row must fail with that exception from `GoesBack.Prove` (more than one matching element), not with an unrelated setup/assertion error. Stock Bad-first generated red must be the actual no-op error, not discovery or compile error. An unexplained missing or merged extra logical result is not a pass.

Expected complete arithmetic: 26 executions (13 per arm), 18 passes and eight deliberate reds across the six test processes. These are two explicit negative generated tests, not tests expected to become green. Do **not** place the intentionally colliding source classes in the ordinary production test assembly or merge the diagnostic projects. The independent five-case regression fixture can be considered separately; candidate full official Release/checked/Unity package/native Editor validation is still required. Native Unity execution is not established by this portable xUnit diagnostic.

Report the actual reflection order and result table with the exact source commit, compiler/runtime/adapter, red exception types and before/after counters; attach any necessary sanitized evidence only. If reality differs from the expected outcomes, describe the actual failure instead of adjusting the oracle.
