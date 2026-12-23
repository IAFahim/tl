# Performance work in progress (branch claude/project-thread-tuyrnt)

Resumable notes for the next session. Measurements are on a 4-core cloud VM (Intel Xeon, Emerald Rapids, 2.1 GHz, AVX-512, no PMU counters), .NET 10.0.115 from Ubuntu (Microsoft's SDK download host is blocked there; `global.json` is overridden locally and never committed).

## Baseline, main d87d199, KindShape `--domain pure`, one core (`taskset -c 1`), 5 runs

| Cell | ms per step | ns per active | hash |
| --- | ---: | ---: | --- |
| 10k x 40 | 3.18 | 7.95 | 9752CB7E647D8CFB |
| 50k x 100 | 27.1 | 5.42 | D0A3C452A2732780 |
| 1M x 2 | 10.7 | 5.35 | AD61E245D6C37375 |
| 1M x 4 | 18.9 | 4.73 | 57EC4E7C35FF011D |

The VM is noisy: the same 50k x 100 binary ranges 27-44 ms across processes. Compare arms ABAB and many runs.

## Profile (perf cpu-clock, DOTNET_PerfMapEnabled=1, DOTNET_EnableWriteXorExecute=0)

- 50k x 100: generated `Movement.FusedDense` about 60% of a step, `KindStore.Exact` about 30% (stride 100 > 64 disables the batched due map, so every entity goes through `Exact`).
- 1M x 4: generated `Movement.FusedSmall` about 58%, `KindStore.DenseRange` about 24%.

## Test shapes

- KindShape: 500 timelines x 16 tracks, 22 clips (6 blend tracks with 2 clips), 30-60 ticks looping, `--live 8`. Realistic, but short timelines keep the 1.44 MB span table in L2.
- Glide: 1000 identical timelines, one track, one clip covering the whole timeline, no kinds. Best case for lazy ticks; not a clip-evaluation benchmark.

## Landed on this branch

1. Branch-free Pick (commit 9aaba8f). Declared `KindCombine.Pick` kinds in the generated `FusedDense` loop keep a running row offset and priority and select with an arithmetic mask (`KindStore.Pick`); the value is read once after the slot loop. The JIT does not if-convert the ternary form, so the mask form is required. `FusedSmall` keeps the branchy form (the mask form was 25% slower at 1M x 2). `DenseOracleTests` fails when the tie rule is mutated. Superseded in #744: `KindStore.Pick` now gathers 8 slots' heads and priorities per AVX2 step and keeps a per-lane (priority, slot) maximum, the later slot winning ties, then reduces once; movement 1.56x at 50k x 100 on one core.

   ABAB, one core, `--domain pure --runs 3 --measure 24`, hashes unchanged:

   | Cell | before ms | after ms |
   | --- | ---: | ---: |
   | 10k x 40 | 3.15 | 2.02 |
   | 50k x 100 | 32.5 | 26.1 |
   | 1M x 2 | 11.0 | 11.3 |
   | 1M x 4 | 19.4 | 19.5 |

2. Kind tick on TlWorkers (commit 5bbc69e). `TimelineWorld.Tick(players, forward, workers)` splits the dense kind pass into word chunks; each chunk pushes pulse hits into its own buffers, entities that need the general `Tick` path are deferred to a per-chunk list and ticked serially afterwards (steady state defers about one per entity per run), then lane hits merge into the kind buffers by entity so consumers still see sorted hits. `--workers N` in KindShape passes the same workers to the tick and the systems. One core is unchanged.

   ABAB, `taskset -c 0-3`, hashes unchanged:

   | Cell | 4 workers, serial tick ms | 4 workers, parallel tick ms | vs main one core |
   | --- | ---: | ---: | ---: |
   | 10k x 40 | 1.22 | 0.82 | 3.9x |
   | 50k x 100 | 12.5 | 7.5 | 3.6x |
   | 1M x 4 | 9.6 | 7.1 | 2.7x |
   | 1M x 2 | 5.3 | 3.9 | 2.7x |

   Systems scale 3.41x on 4 workers; the kind tick alone about 2.5x (serial deferred ticks, merge and request apply remain).

3. Start-burst memory (commit de6f5d1). Request queue, pulse-hit buffers and spilled kind rows are released once steps are far lighter than the burst. Live memory after the burst (RssAnon after `malloc_trim`): 50k x 100 5491 -> 2229 B/row (2.46x less), 10k x 40 5116 -> 3334, 1M x 4 617 -> 572. Speed within noise.

4. Clock pack (commit 1a61732). `packs/Clock` adds `FixedSteps(hz, maxStepsPerAdvance)`: exact integer remainder, capped catch-up with a `Dropped` count, `Alpha` for interpolation. No Tl.Core change.

5. Lazy-tick fallback. A lazy (horizon) table measures how many slots it steps per tick after 8 settling ticks; above one slot in 16 per tick (tables of 64+ slots) it steps eagerly for 32 ticks, doubling to 4,096 on repeated failed probes. `benchmarks/Glide` (Tl.Bake.Bench), 20,000 x 100, capacity 4, limit 255, netstandard2.1 asset, one core, median ms, hashes and oracle unchanged:

   | Duration | eager (limit 0) | lazy before | lazy after |
   | ---: | ---: | ---: | ---: |
   | 1 | 9.9 | 41.8-43.8 | 9.7-10.8 |
   | 4 | 6.3 | 12.8-14.3 | 7.3-8.0 |
   | 8 | 6.3 | 8.0-8.2 | 5.9-6.2 |
   | 16 | | 5.8 | 5.7 |
   | 120 | 7.2 | 2.85-3.15 | 2.83-2.97 |
   | 600 | | 0.68-0.93 | 0.71-0.97 (noise) |

   Calling `Judge` from inside `AdvanceLazy` cost 15 percent at duration 120 through JIT code layout; it is called from `Advance` after the lazy pass instead, and `Land` counts the stepped slots. The budget room came from primary constructors on 12 plain structs (same public API; `PlaybackView` keeps its internal constructor, `Frame` keeps its attribute).

6. netstandard2.1 lazy compare. `LazyTicks.Scan` uses `Vector<ushort>` when `Vector.IsHardwareAccelerated` on the netstandard2.1 asset (the .NET 10 asset keeps `Vector128`). Glide, 20,000 x 100, netstandard2.1 asset on .NET 10, one core, hashes unchanged: duration 120 3.0 -> 1.08 ms, duration 600 0.69 -> 0.37 ms. Core tests pass with `-p:TlCoreTfm=netstandard2.1`, and fail when the vector hit test is mutated. Unity's Mono may not accelerate `Vector<T>`; it then takes the scalar loop as before.

7. Lazy tables under generated systems (commits 95cd78e, 764d3da). Generated event loops used `players.View`, `players.Playing` and `world.View`, each an escape, so a table driven by a generated system stepped eagerly for good. They now read `SystemView`, `SystemPlaying` and `PlaybackView.TickOf` and keep the table lazy. A first version returned a decoded copy per slot and read through a pointer to it; that ran the system loop 2.7x slower even on an eager table (Glide, 1,152 ticks: 6.5 s against 2.1 s). Reading through the table pointer and decoding only the tick in a register brought it to 2.3 s. Glide `system` mode, 20,000 x 100, capacity 4, limit 255, one core, ABAB, median ms, hashes equal, 0 B retained:

   | Duration | base (escapes, eager) | head (lazy) |
   | ---: | ---: | ---: |
   | 120 | 26.3, 26.8 | 21.9, 23.7 |
   | 3000 | 31.5, 31.0 | 21.3, 23.6 |

   `advance` mode is unchanged (1.20-1.34 against 1.20-1.25 ms at 120, 0.09-0.13 ms at 3000).

## Per-worker scaling (KindShape, `taskset -c 0-(W-1)`, `--workers W`, ms per step, three runs)

| Cell | W=1 | W=2 | W=3 | W=4 | W=4 speedup |
| --- | --- | --- | --- | --- | ---: |
| 50k x 100 | 24.0-24.3 | 12.6-13.0 | 8.9-9.5 | 7.1-7.8 | 3.4x |
| 1M x 4 | 18.7-20.6 | 9.8-10.6 | 7.4-7.7 | 5.9-6.2 | 3.2x |
| 10k x 40 | 2.0-2.05 | 1.22-1.41 | 0.90-1.16 | 0.87-0.95 | 2.3x |

Large cells add 83-94 percent per worker. 10k x 40 is a 2 ms step where fork and join of the tick plus each system dominate.

## Rollback ring and exact backward time

Landed on main as `PlaybackImage` (#681): `PlaybackTable.Save(image)` and `Restore(image)` copy the mutable playback state (slots with their stale run tails, counts, spill and playing bits, blocks and free heads, clocks, queues, the closing list and the kind tables, pulse queues and hits). A rollback ring keeps earlier images with the corresponding gameplay columns. A pulse delivered at tick zero stays applied when playback exits tick zero backward. Coupled snapshot restore is the way to recover earlier gameplay state. `DenseOracleTests.RestoringAfterDivergentFramesRejoinsTheWorldThatNeverLeft` (this branch) runs 1 to 6 divergent frames on one arm, restores, and checks byte equality with an arm that never left, at 48 x 3, 256 x 5 (spilled) and 40 x 24; it catches dropped free heads, slow pulse masks and pulse hits that the older restore test missed.

## Packed engine

A playback that only advances is two bytes against a shared clock, so one instruction updates many of them; the systems read their values from tables built per library. Entities that can't be written that way take the per-slot path. The layout is described in [Playback control](playback-control.md), under packed playbacks. Every figure here is copied from an issue, against main 3463954 unless a line says otherwise, and holds for the commit named with it, not for later ones. State was equal in both builds in these runs. The reviewer's own tables are in `review/packed-engine/review-numbers.md` on branch `claude/project-thread-jonxh2`.

### .NET

| Entities x playbacks | 572da881, cloud Xeon, 1 worker (#752) | fc196805, test machine (#748) |
| --- | ---: | ---: |
| 10k x 40 | 8.5x | 12x with 1 worker, 2.4x with 11 |
| 50k x 100 | 12.8x | 16x with 1 worker, 12x with 11 |
| 1M x 1 | **1.7x** | **1.1x** |
| 1M x 2 | 2.05x | **1.3x to 1.7x** |
| 1M x 4 | 2.9x | 1.9x to 2.2x |

#748 gives no worker count per figure for the 1M rows. 1M x 1 and 1M x 2 miss the 2x gate on .NET. About half of main's step there reads and writes the game's own components (#753).

### Unity with Burst

Project test machine, 11 workers, 3 rounds, tl.unity e2b441c (the packed branch plus bench shapes) against its main 06a87de (#752, commit from `review-numbers.md`). Only systems scheduled through `TimelineJobs.Fused` get this.

| 10k x 40 | 10k x 150 | 50k x 100 | 1M x 1 | 1M x 2 | 1M x 4 |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 7.6x | 18x | 29x | 3.2x | 3.4x | 4.4x |

### Memory

Bytes per entity at fc196805, .NET, test machine (#748); the issue gives no worker count.

| | 10k x 40 | 50k x 100 | 1M x 1 | 1M x 2 | 1M x 4 |
| --- | ---: | ---: | ---: | ---: | ---: |
| main | 3698 | 2315 | 235 | 390 | 687 |
| packed | 3751 | 2154 | 160 | 172 | 199 |

### Per feature

Measured at d0272d76 against main 3463954 on a cloud VM, one worker, both builds at the same time on a core each: `benchmarks/KindFeatures`, `--quick --solo --time 1 --rounds 8`, three pairs with the cores swapped. Speed is the median pair, with the lowest and highest in brackets. Bytes are resident memory per playback, from main to the packed engine, the mean of two processes. Warm steps allocated 0 B in both, except where the library is replaced and for 88 B on main in the 8-frame restore.

| Feature | Speed, 20k x 4 | Speed, 10k x 40 | Bytes, 20k x 4 | Bytes, 10k x 40 |
| --- | ---: | ---: | ---: | ---: |
| Plain loops | 7.0x (6.4 to 11) | 28x (13 to 28) | 519 to 353 | 89 to 84 |
| Random timelines and starts | 8.9x (7.5 to 10) | 27x (24 to 30) | 503 to 353 | 104 to 87 |
| Ends, started again by the game | 5.7x (3.7 to 8.5) | 2.8x (2.4 to 3.5) | 574 to 527 | 112 to 100 |
| Chains | 3.7x (2.7 to 5.8) | 1.6x (1.5 to 1.8) | 749 to 619 | 308 to 294 |
| Holds | 8.2x (5.4 to 10) | **0.98x (0.70 to 1.5)** | 1077 to 821 | 207 to 186 |
| Channels | 7.7x (4.6 to 8.8) | 1.6x (1.4 to 2.2) | 497 to 481 | 98 to 93 |
| A key on every playback | 1.2x (0.98 to 1.9) | **0.87x (0.76 to 0.88)** | 738 to 721 | 251 to 251 |
| 1% started and stopped each step | 2.6x (2.1 to 4.9) | 2.3x (2.0 to 3.6) | 547 to 534 | 99 to 90 |
| Pause (10%) | 11x (9.8 to 17) | 8.9x (8.4 to 9.0) | 550 to 467 | 98 to 99 |
| Seek (10%) | 6.8x (6.7 to 8.1) | 5.0x (4.9 to 5.1) | 535 to 437 | 102 to 97 |
| Reverse (10%) | 17x (14 to 18) | 54x (52 to 66) | 484 to 362 | 83 to 92 |
| Speed 0.5x (10%) | 6.7x (3.5 to 7.4) | 2.6x (2.6 to 3.0) | 495 to 371 | 105 to 93 |
| Speed 1.5x (10%) | 2.7x (2.7 to 3.1) | 2.9x (2.8 to 3.0) | 512 to 422 | 120 to 127 |
| Speed 2x (10%) | 2.3x (1.9 to 3.6) | 3.1x (2.9 to 3.3) | 502 to 486 | 134 to 147 |
| Speeds 0.25x to 4x (10%) | 3.4x (3.1 to 4.7) | 2.8x (2.7 to 3.2) | 501 to 471 | 131 to 133 |
| World backwards 16 of 64 steps | 6.7x (6.6 to 10) | 14x (11 to 15) | 516 to 355 | 89 to 84 |
| World 5 steps forward, 3 back | 4.1x (4.0 to 6.5) | 8.7x (8.5 to 9.1) | 518 to 354 | 93 to 84 |
| Clip start and end events (10%) | 20x (19 to 43) | 28x (23 to 30) | 547 to 361 | 90 to 92 |
| Active events (10%) | 8.9x (8.1 to 15) | 5.7x (5.0 to 6.3) | 525 to 361 | 92 to 93 |
| Markers (10%) | 7.7x (4.2 to 13) | 30x (21 to 30) | 498 to 366 | 88 to 94 |
| Game pulses (1%) | 12x (4.0 to 12) | 30x (27 to 33) | 519 to 364 | 90 to 84 |
| Kinds disabled (10%) | 5.8x (5.0 to 15) | 34x (31 to 35) | 518 to 353 | 93 to 84 |
| Clip values per entity (1%) | 2.0x (1.7 to 3.4) | 6.0x (4.8 to 9.4) | 489 to 441 | 86 to 108 |
| Clips that read the entity | 1.3x (0.95 to 1.3) | 1.5x (1.5 to 1.6) | 458 to 479 | 81 to 108 |
| One more Sum kind | 9.0x (8.0 to 9.3) | 36x (30 to 65) | 562 to 399 | 96 to 98 |
| One more Max kind | 9.1x (5.2 to 9.1) | 38x (31 to 65) | 561 to 397 | 96 to 99 |
| One more Min kind | 7.8x (6.0 to 8.3) | 29x (20 to 63) | 560 to 397 | 96 to 99 |
| One more Or kind | 8.3x (7.9 to 8.8) | 54x (37 to 59) | 560 to 396 | 96 to 98 |
| One more Pick kind | 7.5x (5.2 to 9.8) | 39x (38 to 62) | 570 to 402 | 97 to 99 |
| Sum of wide values | 5.8x (4.4 to 6.5) | 28x (25 to 41) | 561 to 399 | 96 to 106 |
| Pulses with signed values | 6.4x (5.8 to 8.7) | 24x (19 to 42) | 595 to 387 | 169 to 97 |
| Float sum in steps of 0.1 | 6.0x (3.8 to 9.4) | 27x (17 to 40) | 559 to 402 | 99 to 103 |
| 8-byte sum | 2.1x (1.3 to 3.4) | 1.9x (1.7 to 2.1) | 569 to 410 | 99 to 101 |
| Each pulse kind | 4.3x (4.1 to 6.7) | 2.2x (1.9 to 2.4) | 592 to 390 | 171 to 98 |
| Kind with spans and pulses | 13x (13 to 30) | 25x (15 to 28) | 545 to 403 | 163 to 100 |
| Custom Combine | 8.0x (4.6 to 9.7) | 3.3x (2.8 to 3.9) | 548 to 441 | 94 to 113 |
| Kind with Idle | 25x (16 to 30) | 43x (42 to 43) | 515 to 397 | 88 to 99 |
| One kind that reads the entity | 4.1x (3.2 to 4.4) | 1.1x (0.94 to 2.3) | 516 to 403 | 88 to 100 |
| Grouped kind | 4.0x (2.4 to 5.1) | 3.6x (3.3 to 6.0) | 519 to 398 | 89 to 99 |
| Apply with context | 8.4x (5.0 to 8.6) | 19x (19 to 19) | 561 to 396 | 96 to 98 |
| Restore 1 frame a step | 2.8x (1.9 to 3.0) | 1.3x (1.2 to 2.1) | 579 to 431 | 140 to 143 |
| Restore 8 frames a step | 1.9x (1.5 to 3.3) | 2.9x (one run) | 770 to 614 | 263 to 266 |
| Library replaced every 64 steps | 1.2x (1.01 to 1.4) | 1.9x (1.8 to 2.4) | 571 to 509 | 121 to 121 |
| Loops of 300 to 599 ticks, 500 timelines | 10x (5.3 to 13) | 30x (25 to 45) | 1828 to 1770 | 351 to 366 |
| The same with 100 timelines | 10x (6.1 to 12) | 28x (23 to 38) | 302 to 203 | 45 to 54 |
| 1% of everything together | 3.1x (2.5 to 3.2) | 2.1x (1.7 to 2.7) | 508 to 441 | 121 to 132 |

`rollback-8` at 10k x 40 needs a long warm-up. In the quick runs it still measures the step in which all 400,000 playbacks start, so the figure here is one `--time 15` run: 74.8 to 25.8 ms.

A `Save` on every step costs more than before, because the packed ticks are written into the slots first: 666 to 1,311 us at 10k x 40, while the tick went from 1,040 to 99 us (#760). Tick and save together still got faster. A game that only needs to go back should use the rewind buffer (#756) when it lands.

### Slower or bigger than main

- Tiny worlds: 1 x 1 0.62x and 100 x 4 0.9x on .NET (572da881, cloud Xeon, 1 worker); 1,000 x 4 0.88x in Unity (tl.unity e2b441c, test machine, 11 workers) (#752).
- Reading `players.View` on every step: 0.55x on .NET (13716ff0, cloud Xeon, 1 worker). `Find` has no such cost (#752, commit from `review-numbers.md`).
- A key on every playback with 40 on each entity: 0.87x. Holds at 10k x 40 are about even. Both at d0272d76, see the table above.
- A `Save` on every step: about 2x the time of main's (#760).
- Bytes per playback in the rows above where the second number is higher, most of all clips that read the entity and custom Combine at 10k x 40.
- Setup: one later step builds the tables, 5 ms in small worlds and 51 to 80 ms with 200 one-minute timelines (572da881, .NET, cloud Xeon, 1 worker) (#752). The first step takes up to 15% longer on one core (#748, which names no commit for it). Unity's setup is no worse, but its first reversed playback at 1M entities costs one step of 13 to 20 ms (#752).
- Memory on .NET, cloud Xeon, 572da881: 10k x 40 +1.8%, 100 entities on one-minute timelines +6% (#752).

## Tried and rejected (exact but slower)

- Four-entity interleave through a stackalloc struct: 44 vs 28 ms.
- Software prefetch of the next entity's origins: +15%.
- Ternary select for Pick: JIT keeps the branch.
- `WordSlots` 16384 (batched due map for rows up to 256 slots): +11% at 10k x 100 only, neutral elsewhere; not landed yet.

## Local build notes

- SDK 10.0.115 drops the second `ProjectReference` to Tl.Gen.CSharp in `tests/Tl.Systems.Tests` (same Include, analyzer form), so the test project does not compile. Locally the analyzer Include is spelled `..\..\src\Tl.Gen.CSharp\..\Tl.Gen.CSharp\Tl.Gen.CSharp.csproj` and the file is marked skip-worktree. CI's newer SDK is unaffected.
- `src` budget: 715,000 B since the packed engine (#747), approved by the owner on 2026-12-23. It was 563,000 B since #695. The owner gave the budget for the weave params work on 2026-12-03 ("full access and full budget"): 562,000 for the per-entity fused-run exit, then 563,000 for the checked-build check that `Words` matches `Layouts`. Before that 560,000 B (was 525,100 on main after #681). Vex allowed the 560,000 raise; the open issues PR #680 uses the same number so the two merge cleanly.
- glibc keeps freed arenas resident, so RSS only reflects frees after `malloc_trim(0)`; KindShape calls it on Linux.

## Unity tick job (tl.unity#56)

Measured on the self-hosted Unity runner (Unity 7000.0.0a21, Ryzen 5 8500G) with `OwnerScaleBench` at 20,000 rows x 200 playbacks; full tables are in tl.unity `docs/PERF-UNITY-LIMITS.md` section 11.

- The tick itself scales about 80 to 90 % per added worker up to 5 workers and flattens past that. The serial pulse phases were not the bottleneck: the kind jobs were 97 % of the frame.
- Why it flattens: the runner has 6 physical cores and 12 threads (SMT pairs 0/6 to 5/11). One pinned thread per CPU on a Python spin loop takes 1.33-1.54 s on cores 0 and 4 and 1.93-2.18 s on cores 1, 2, 3 and 5, so 2 cores are full Zen4 and 4 are Zen4c, about 1.4x slower; lscpu reports the same 5.08 GHz maximum for all of them. Six pinned threads on six cores finish in 1.93 s; from 7 threads on, two share a core and the slowest takes 2.1-3.1 s. Unity's main thread plus 5 workers fill the 6 cores, so a 6th to 11th worker only adds SMT siblings. This is the hardware, not tl.
- Sweep of 1 to 11 workers, head 0514525 (tl.unity main), lazy d=120, one run, total ms: 12.8, 10.8, 11.8, 8.7, 11.2, 5.2, 5.8, 5.4, 5.3, 4.8 (workers 1, 2, 3, 4, 5, 6, 7, 8, 9, 11). Hashes equal, 0 B. One run on this runner varies up to 3x, so only the trend is supported: about 2.7x at 11 workers.
- The kind jobs walked every playback slot for every kind, even kinds with no spans, and ran the event walk for timelines with no consumer pair. tl.unity#56 adds `KindIndex.SpanKinds` and a per-timeline pair filter (`KindIndex.PairBloom`) so generated jobs skip only slots the old walk already ignored.
- Base 5a15151 against head, 1 worker, median of 4 samples per arm, kind ms: eager d=120 19.9 -> 13.8, lazy d=120 17.9 -> 14.6, eager d=3000 32.4 -> 32.5, lazy d=3000 31.1 -> 29.6. Hashes are equal in every cell, allocation 0 B, EditMode and PlayMode pass.
- Samples of one build vary up to 3x between runs on this runner, so only the duration 120 gain (about 30 % eager, 18 % lazy) is supported. What is left is the Locomotion feeder, evaluated for every live span every frame.

## Next

See the thread checklist; update this file at each pushed checkpoint.
