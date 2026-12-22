# Benchmarks

Live projects, receipts, and retained evidence for the tl playback engine.

## Live projects

| Project | Gate | Receipt |
| --- | --- | --- |
| `KindShape` | `benchmark.yml` and ARM64 CI smoke | Owner-scale pure and entity-dependent kind workloads |
| `Tl710.ZeroHitAb` | `tl710-zero-hit-ab.yml` | Hosted read-only .NET A/B for #710; measures warm zero-hit restore and warmed save on pinned revisions. Logical playback hash parity and per-revision image sizes are checked; it is not a Studio or Unity gate. |

## Standalone probes (not in `tl.slnx`)

Each owns a README that carries its verdict and cites its receipt directories under `results/`.

- `KindSystems` — K2 gates K-A to K-F through the generated path against plan 1's kernel, with a NativeAOT twin `KindSystems.Aot` (`KindSystems/README.md`).
- `KindFeatures` — what each playback feature costs on the packed tables, against the per-slot rules or another build, with every written byte compared (`KindFeatures/README.md`).
- `KindDuel` — `KindShape` built from two revisions and run turn by turn in one process, so both arms see the same noise: `python3 benchmarks/KindDuel/duel.py --help`. The revision numbers in `docs/perf-progress.md` come from it.
- `ParamsFed` — what a chained clip field costs the kinds it feeds (#692 G1b, G2): rebaked against chained libraries with no, half and every entity bound, hash-checked arms (`ParamsFed/README.md`).
- `Glide` — lazy slot ticks A/B on the kind-free `TimelineWorld.Advance` path against eager stepping, oracle-checked and hash-equal arms (`Glide/README.md`, `docs/PERF-GLIDE.md`).
- `LibraryAssembly` — synchronous library assembly time and managed allocation, with byte-identical output checks (`LibraryAssembly/README.md`).
- `ZeroHitRestore` — 1M-entity snapshot restore without active hits, with timing, allocation and digest checks (`ZeroHitRestore/README.md`).
- `ConsumerFusion` — consumer fusion inlining verdict, JIT/NativeAOT proof, and measurements.
- `LiveBatch` — retired post-cutover (harness measured the removed 3.x batch path; receipts kept, see `LiveBatch/README.md`). P0 baseline for the roadmap 4.10 gates, raw runs under `LiveBatch/results/`.
- `Systems`, `Systems21`, `SystemsCompare`, and the original `Kinds` prototype are archived with their receipts. Use revision `7c90cde7` to reproduce the removed .NET consumer measurements.

## Decision receipts

- `ValuePooling/results/validated` — measured rejection of per-row value pools.
- `ValueUniqueness/results` — corpus uniqueness survey behind the pool design.

## Harness

- `source_budget.py` — enforced source budgets (`src` 563,000 B, `samples` 66,000 B).
- `tools/Tl.Bake.Bench` — manual baked-asset harness with `corpus`, `parity`, `timing`, `batch`, and `batchcorpus` subcommands (#300 3.4); kept in `tl.slnx` for the compile gate.

 `Algorithms`, `AotBench`, `ConsumerChecks`, `ConsumerGenerate`, `Dispatch`, `FusionChecks`, `FusionGenerate`, `FusionHour`, `Generate`, `GenerateHooks`, `KernelCompare`, `Native`, and `Review` targeted removed surfaces, stayed outside the solution, CI, and the core gate, and were removed under issue #207 after the tracked-file necessity audit. `Alpha`, `FusedAdvance`, `InternContention`, `LaneCeiling`, `LivePlan`, `PairHandles`, `TypedPlaybackProto`, and `ValuePoolFormat` targeted the superseded 3.x playback path and were retired under issue #541; their verdicts above become historical on commit, with full receipts in `git log`. `git log` retains every receipt.

