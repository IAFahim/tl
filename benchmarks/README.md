# Benchmarks

What measures the current engine, what measures something else, and which folders only keep the results of an engine that is gone. The figures themselves are in [Performance](../docs/perf-progress.md).

## Current engine

These run timelines with kinds on the packed engine. Each folder has a README with its commands.

| Harness | Use it for |
| --- | --- |
| `KindShape` | One step of an owner-scale game, pure or reading entity columns. Also runs in `benchmark.yml` and in the ARM64 job of CI, and is the one in `tl.slnx` |
| `KindDuel` | Two revisions of `KindShape`, run in turn in one process so that both see the same noise: `python3 benchmarks/KindDuel/duel.py 3463954 HEAD`. `--help` lists the options. The test-machine figures in `docs/perf-progress.md` come from it |
| `KindFeatures` | What each feature costs, against the per-slot rules or another build, with every written byte compared. The per-feature table in `docs/perf-progress.md` comes from it |
| `KindSystems` | Few and many kinds per system, game pulses and kind groups, with the NativeAOT twin `KindSystems.Aot`. Its README holds figures of the engine before |
| `Memory` | Where every byte of an entity goes, checked against what the system says was allocated, and what recording, going back, returning and replaying cost next to a full snapshot: `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes 10000x4` or `-- rollback` |
| `ParamsFed` | What a clip field that takes its value per entity costs (#692), with hash-checked arms |

## Other parts of tl that still exist

- `Glide` measures lazy ticks on `TimelineWorld.Advance`, for tables without kinds. The results are in `docs/PERF-GLIDE.md`.
- `ZeroHitRestore` restores a snapshot of one million entities without active hits, on two revisions.
- `LibraryAssembly` times `LibraryAssembler.Assemble` and its allocations, with byte-identical output checks.
- `Tl710.ZeroHitAb` is the hosted A/B for #710 in `tl710-zero-hit-ab.yml`. It measures zero-hit restore and save on two pinned revisions, not on this checkout, and builds only through `Tl710.ZeroHitAb/compare.py`.
- `tools/Tl.Bake.Bench` is a manual harness for the baker with the subcommands `corpus`, `parity`, `timing`, `batch` and `batchcorpus`. It stays in `tl.slnx` so that it keeps compiling.
- `extensions/Tl.OnDemand.Bench` measures the on-demand table. See `docs/on-demand.md`.

## Scripts

- `source_budget.py` enforces the source limits. `src` may hold 715,000 B; the script lists the other groups.
- `collect.py` collects the medians of BenchmarkDotNet JSON reports into one list.

## Historical harness projects

These measured code that is gone. Their folders keep the results. Nothing here says how fast tl is today.

| Folder | What it measured | Can it still run? |
| --- | --- | --- |
| `Systems` | The .NET consumer path of 4.0. The generated table in the README comes from its `results/numbers.json` | At revision `7c90cde7` |
| `Kinds` | The hand-written prototype of the kind model | At revision `7c90cde7` |
| `SystemsCompare` | The first generated 4.0 systems, before and after their fast path | No |
| `LiveBatch` | The 3.x batch path | No |
| `ConsumerFusion` | Fused consumers of 0.5 | No |
| `ValuePooling` | A dropped design with a value pool per field, as a model that doesn't use `Tl.Core` | Yes, with the commands in its README |
| `ValueUniqueness` | The survey behind that design | No, its script was removed because it read samples that are gone |

`Systems21` and the harnesses removed before it (issues #207 and #541) have no folder any more. `git log` keeps their results.
