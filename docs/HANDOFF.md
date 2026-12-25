# Handoff (2026-12-23)

Everything needed to continue is on GitHub. Only the Unity CI needs a particular machine: the self-hosted runner in [CI-RUNNER.md](CI-RUNNER.md).

## Where things are

| What | Where |
|---|---|
| Unity package, samples, the main README (the full course) | `IAFahim/tl.unity` `main` |
| Core library, generators, packs, CLI, plain .NET demos | `IAFahim/tl` `main` |
| Field notes for agents (verified Unity facts, owner rules) | `IAFahim/unity-cli-skill` `main` |
| The tl commit this package is built from | submodule `external/tl-kinds`; `com.tl.unity/Core`, `com.tl.unity/Editor/Bake/Tlb` and the two generator DLLs are made from it |
| Design papers, and what became of each | [design/README.md](design/README.md) |
| Hello Tl, Unity | `com.tl.unity/Samples~/HelloTl` |
| Hello Tl, plain .NET | `tl/demos/hello` |
| Crowd demo with a 55-line second host | `tl/demos/crowd` (+ `Server`) |
| Release demo and tutorial films as Tl timelines | `tl/demos/film` (its README says how to render them; the narration needs `HEYGEN_API_KEY` only when a text changes) |
| Old work kept as branches (never merged) | tl: `chore/backup-dispatch-benchmark`, `feat/150-handle-interning`, `feat/155-ushort-value-pools`; tl.unity: `chore/backup-verbs-old` |

Install for users: Package Manager > Install package from git URL `https://github.com/IAFahim/tl.unity.git?path=/com.tl.unity#main`, newest Unity 7 (CI installs and tests the newest one, on every push and once a week; 7000.0.0b2 on 23 December 2026), **Universal 3D (URP)** project. The installers in `tl/install` (`unity.ps1`, `unity.sh`) build a whole project, import every demo and run each demo's test (7 `ok` lines, `PlayMode tests: passed 10`).

## State of the work

- **Packed engine:** merged in both repositories (tl#752, #107 and pull request #108). Every generated job runs on it. `DenseEnabled = false` on a job set keeps its kinds on the exact path, which the tests use to compare. [KINDS.md](KINDS.md) has the rules.
- **Going back in time:** merged in both repositories (tl#763). The guide for both is [rewind.md](https://github.com/IAFahim/tl/blob/main/docs/rewind.md) in tl. `eng/rewind-bench.sh` measures the buffer in Unity.
- **One engine for .NET and Unity:** tl#759. The packed tables, the vector loops and every rule about which row is packed when are tl's `KindBlocks`, `KindPack` and `PackKernels`, compiled from `com.tl.unity/Core`. Here `KindPacked.cs` and `KindTick.cs` give that engine the rows of a chunk in blocks of 64. The generated packed read and the pulse order still exist on both sides; the issue lists the steps left.
- **Values on demand (`Tl.OnDemand`):** in tl `main`. Burst jobs read the same values as .NET through `OnDemandTable.Reader`; [`eng/ondemand`](../eng/ondemand/README.md) checks and measures it in a player. The package does not contain it yet (tl#755).

## How to check that main is healthy

- **tl:** `dotnet build tl.slnx -c Release -m:1 -p:NuGetAudit=false`, `dotnet test tl.slnx -c Release --no-build -p:NuGetAudit=false`, `python3 benchmarks/source_budget.py`; `.github/workflows/ci.yml` lists the Python suites. CI at `701227f9`: Bake 873, Systems 595, Core 324, OnDemand 180, Packs 91, Fuzz 76, Gen.CSharp 64, Params 21, Tlb 17, Analyzers 11, all passed, budget exit 0.
- **tl.unity:** `bash eng/test-com-tl-unity.sh` and `TL_UNITY_PACKS=1 bash eng/test-com-tl-unity.sh EditMode`. CI at `8087f33c` on Unity 7000.0.0b2: EditMode 425 of 426 passed and 1 skipped, PlayMode 250 of 250, EditMode with packs 448 of 449 and 1 skipped, 0 `error CS`, 0 `error BC`. The script first checks the copies of tl: `eng/sync-tl-core.sh --check`, `eng/sync-tl-bake.sh --check`, `eng/build-generators.sh --check`, `eng/check-two-assembly.sh`, `eng/sync-parity.sh --check` and `python3 eng/check-force-demo-sample.py` (six `same`). Without Unity, `dotnet test tests/Tl.Gen.Plain.Tests -c Release` passes 44.
- **Bench:** the `KindGame.KindBench.RunBatch` editor method (`-kindsBench <file>`), two runs, nothing else running. Compare with a run of the commit before yours on the same machine. The current figures are in tl, in [performance.md](https://github.com/IAFahim/tl/blob/main/docs/performance.md): `benchmarks/report/unity.py` there turns a bench log into its tables.

## Pinned numbers (must not move without a decision)

- State hashes: `15725445039105234513`, `11390137040212972464`, `17113213892149364975`, bullets `3081412629212866412`.
- Packs: Force `16993713455929553462`, Influence `11919029966980232776`, Stats `12183504288633381751`, Inventory `5645869165897381019`, Motion `14881653450773647005`.
- Scenes: inventory `3685127046838425096` (1500 steps), inventory-fast `12868531973391114407` (300), inventory-mixed `3868938547492460125` (700), stats `17066186686448159530` (600), crowd `17890254663916712984` (600), hello `13966574682605917409` (150).
- tl's tests hold every pin except `11390137040212972464`, which this package's kind and plain host tests hold. The **Scene player** sample carries the inventory and stats scenes, the **Bullets** and **Kinds** player samples their own hashes.

## Decisions taken

- World rewind does **not** park at the start (changing it would move pinned hashes).
- tl.unity is public and MIT; the packs and tl are MIT.
- tl's source budget: 715,000 bytes for `src`, 347,000 for the shipped tools. At `701227f9` they use 707,022 and 346,559, so new CLI code needs a budget decision. Only the owner raises a budget.
- `[TlState]` keeps its name. A `[TlColumn]` rename was tried and reverted because the JSON key `"states"` and `TlStateHash` would still say "state". All naming is to be decided in **one** naming review.
- Tags, releases, NuGet publishing and visibility changes are the owner's.
- The tick rate is 60 per second and fixed.

## Open items

- **Naming review** (see the main README, chapter 13, for the list of inconsistencies).
- Kind `Order` across groups and assemblies is untested on the Unity host. So is a span feeder from another assembly at another speed; a pulse feeder is covered by `DeferredPulseResultsMatchImmediateDispatchAndDotNet`.
- Bug 3 of #24 (load context not unloaded) was never reproduced. The Inspector now unsubscribes before a reload.
- Clicks in the real Timeline window ([FORCE-DEMO-CHECK.md](FORCE-DEMO-CHECK.md)) and `unity.sh` on macOS need a person. `installer.yml` runs `unity.sh` on Linux every week.
- The packs' Unity assemblies are skipped in a project without `com.tl.unity` (tl#738, `tests/test_pack_assemblies.py` in tl). No Unity project without the host has been opened to confirm it.

## Things that cost hours (details in `unity-cli-skill`)

- One Unity process at a time per machine; take a lock directory with `&&`.
- `git -C external/tl-kinds checkout <sha>` of a just-pushed commit needs a `fetch` first, or it fails quietly.
- A rename is done only when every place using the word changes together; decide the full list first.
- Code shown to people reads top to bottom, names carry the story, one complete tested file (owner rule 14 in the skill).
- Unity Recorder 5.1.7 compiled on 7000.0.0a16 but stalled the DOTS world in batch mode, so `Tools > Tl > Record Frames` saves the frames itself.
