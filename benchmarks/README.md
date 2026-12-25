# Benchmarks

What measures the current engine, what measures something else, and which folders only keep the results of an engine that is gone. The current figures are in [Performance and memory](../docs/performance.md), and nowhere else.

## Current engine

`report/measure.py` runs the first six of these and `Glide` and `Tl.OnDemand.Bench` below, and writes one receipt for each table of that page to `report/results`. `report/render.py` writes the receipts into the page and the README. `report/player.py` writes the receipt of the Unity fight on a PC or a phone from the log of its player, and the one of its tracks from the logs of all runs. Never type a figure there by hand: `tests/test_performance_page.py` fails when a page and its receipts differ, or when the receipts come from more than one engine. `fight-tracks` may come from another machine than the other .NET tables, because it only compares the fight with itself.

| Harness | Use it for |
| --- | --- |
| `Fight` | Whole fights the way an action game plays them, from 2 to 10,000 fighters, packed and per-slot, with tl's cost apart from game code and the reason each fighter leaves the packed path. In `tl.slnx` |
| `Memory` | Where every byte of an entity goes in those fights, checked against what the system says was allocated, and what recording, going back, returning and replaying cost next to a full snapshot: `dotnet run --project benchmarks/Memory -c Release -- bytes --shapes horde` or `-- rollback`. Linux only |
| `Memory/Loops` | The same for looping timelines: `-- bytes --shapes 10000x4`, and `-- rollback --shapes 10000x4 --edits 1` for 1% of the entities starting and stopping something on every step |
| `KindShape` | One step of looping timelines, pure or reading entity columns. Synthetic: nothing starts or ends. Also runs in `benchmark.yml` and in the ARM64 job of CI. In `tl.slnx` |
| `KindFeatures` | What each feature costs, against the per-slot rules or another build, with every written byte compared |
| `KindDuel` | Two revisions of `KindShape`, run in turn in one process so that both see the same noise: `python3 benchmarks/KindDuel/duel.py 3463954 HEAD`. `--help` lists the options. Use it to say whether a change made tl faster |
| `KindSystems` | Few and many kinds per system, game pulses and kind groups, with the NativeAOT twin `KindSystems.Aot`. Its README holds figures of the engine before |
| `ParamsFed` | What a clip field that takes its value per entity costs (#692), with hash-checked arms |

## Other parts of tl that still exist

- `Glide` measures lazy ticks on `TimelineWorld.Advance`, for tables without kinds.
- `ZeroHitRestore` restores a snapshot of one million entities without active hits, on two revisions.
- `LibraryAssembly` times `LibraryAssembler.Assemble` and its allocations, with byte-identical output checks.
- `Tl710.ZeroHitAb` is the hosted A/B for #710 in `tl710-zero-hit-ab.yml`. It measures zero-hit restore and save on two pinned revisions, not on this checkout, and builds only through `Tl710.ZeroHitAb/compare.py`.
- `tools/Tl.Bake.Bench` is a manual harness for the baker with the subcommands `corpus`, `parity`, `timing`, `batch` and `batchcorpus`. It stays in `tl.slnx` so that it keeps compiling.
- `extensions/Tl.OnDemand.Bench` measures the on-demand table next to a `PlaybackTable`.

## Before you trust a number

- A shared cloud machine is noisy: one binary took between 27 and 44 ms for the same step in different processes. Run two builds at the same time on a core each, or in turn in one process, and repeat.
- glibc keeps freed memory. `RssAnon` shows a release only after `malloc_trim(0)`; the harnesses call it on Linux.
- Warm up by calls, not by time: a lazy tick is so short that 512 of them still run unoptimized code.
- The project's own test machine, an AMD Ryzen 5 8500G, has two fast cores and four slower ones, although the system reports one speed for all. Unity's main thread and 5 workers fill them. A 6th to 11th worker only adds hyperthreads.
- Memory at one moment depends on what just happened: after every entity started something in one step, the lists stay as large as that step needed until they are released.

## What was tried and didn't help

Most of this was measured on engines that are gone. The reasons are in the hardware or the compiler, so they still hold.

- Fetching the next entity's memory ahead of time in software: 15% slower.
- Working on four entities at once through a struct on the stack: 44 ms against 28.
- Choosing by priority with `?:`: the compiler keeps the branch. Only a mask avoids it.
- Calling a rare function from inside the hot loop of lazy ticks: 15% slower, because the compiler lays the loop out differently. It is called after the loop now.
- Copying a decoded slot and reading it through a pointer to the copy: 2.7x slower. Read through the table's pointer and decode only the tick.

## Scripts

- `source_budget.py` enforces the source limits. `src` may hold 715,000 B; the script lists the other groups.
- `collect.py` collects the medians of BenchmarkDotNet JSON reports into one list.

## Historical harness projects

These measured code that is gone. Their folders keep the results. Nothing here says how fast tl is today.

| Folder | What it measured | Can it still run? |
| --- | --- | --- |
| `Systems` | The .NET consumer path of 4.0. Its `results/numbers.json` was the table in the README until December 2026 | At revision `7c90cde7` |
| `Kinds` | The hand-written prototype of the kind model | At revision `7c90cde7` |
| `SystemsCompare` | The first generated 4.0 systems, before and after their fast path | No |
| `LiveBatch` | The 3.x batch path | No |
| `ConsumerFusion` | Fused consumers of 0.5 | No |
| `ValuePooling` | A dropped design with a value pool per field, as a model that doesn't use `Tl.Core` | Yes, with the commands in its README |
| `ValueUniqueness` | The survey behind that design | No, its script was removed because it read samples that are gone |

`Systems21` and the harnesses removed before it (issues #207 and #541) have no folder any more. `git log` keeps their results.
