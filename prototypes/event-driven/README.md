# Only touch what changes: results

**It wins on every shape measured, but not by enough to be tl's main engine.** On short, busy timelines (KindShape, random starts) it is 1.5x to 5.5x faster than today's tl on one core. With clips ten times longer it is 5x to 22x faster. Results are bit-identical, and it uses 2.4x to 8.6x less memory. The best like-for-like cell is 84x, with timelines of 30 to 60 seconds; 100x is not reached.

The two look-ahead designs (`shared-playbacks.md`, `time-as-math.md`) beat it by 2x to 5x on short timelines. This one beats them when timelines are long and the library is large.

Code: `prototypes/event-driven` on branch `claude/project-thread-k2sn1r` of iafahim/tl. Main and `src` are untouched. Raw lines: `event-driven-raw.txt` here.

## The design

1. **Each entity keeps its totals.** The summed lift, the winning speed and who won it stay in memory between ticks (14.4 bytes per entity).
2. **One schedule per timeline, shared by everybody playing it.** Playbacks of the same timeline at the same phase sit in one list. A clip edge at tick x reaches exactly one list per tick: phase `x - clock`. Nothing is queued, scanned or rewritten per playback.
3. **An edge is one constant.** Every member of the list gets the same change, so the work is "add this number to these entities".
4. **Priority picks** keep the winner. A start compares with it. Only when the winner itself ends is that entity's row looked at again, from the last slot back, stopping at the first clip of the library's top priority.
5. **Pause, seek, reverse, stop, end and chain** move a playback between lists and add or remove its current value. Rewinding the world runs the same lists with the mirrored schedule.
6. **The last step** adds the held totals to position in one packed AVX2 loop.

## Method

Intel Xeon 2.3 GHz cloud VM, 4 cores, .NET 10 (SDK 10.0.116), one core with `taskset` unless stated. Both engines run in one process on the same library, in alternating rounds of 16 steps, 5 rounds. The headline table is the median of 3 processes; other cells are 1 process. The VM is noisy: ranges of 20 to 40 percent between runs are normal. Unity and Burst are unmeasured.

## Speed, random starts

"Changes" is how many value changes and pulses each playback has per tick.

| Shape | Entities x active | Changes | tl ms | edge ms | gain | tl ns/active | edge ns/active |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| KindShape, 30 to 60 ticks | 10k x 40 | 0.58 | 1.67 | 0.468 | 3.6x | 4.2 | 1.17 |
| | 50k x 100 | 0.58 | 23.2 | 4.21 | 5.5x | 4.6 | 0.84 |
| | 1M x 2 | 0.58 | 18.0 | 12.0 | 1.5x | 9.0 | 6.0 |
| | 1M x 4 | 0.58 | 33.4 | 17.2 | 1.9x | 8.4 | 4.3 |
| Same clips, 300 to 600 ticks, 50 timelines | 10k x 40 | 0.068 | 1.11 | 0.080 | 14x | 2.8 | 0.20 |
| | 50k x 100 | 0.068 | 16.1 | 0.733 | 22x | 3.2 | 0.15 |
| | 1M x 2 | 0.068 | 19.7 | 3.92 | 5.0x | 9.8 | 2.0 |
| | 1M x 4 | 0.068 | 31.0 | 5.00 | 6.2x | 7.7 | 1.25 |
| Fewer tracks (5), 240 to 480 ticks | 10k x 40 | 0.035 | 1.10 | 0.079 | 14x | 2.7 | 0.20 |
| | 50k x 100 | 0.035 | 22.1 | 0.768 | 29x | 4.4 | 0.15 |
| | 1M x 2 | 0.035 | 22.2 | 2.91 | 7.6x | 11.1 | 1.45 |
| | 1M x 4 | 0.035 | 44.8 | 4.11 | 11x | 11.2 | 1.03 |

With KindShape's own repeating starts (1 process): 4.1x, 5.4x, 1.1x and 1.1x for the first four rows. That pattern makes today's tl about twice as fast at 1M entities, so it flatters tl.

At 1M entities, 1.3 to 3.8 ms of each step is the last loop reading and writing 32 bytes per entity. No design that updates every position every tick gets under it.

## Gain against how often clips change (50k x 100)

| Changes per playback per tick | tl ms | edge ms | gain |
| --- | ---: | ---: | ---: |
| 1.13 (every lift clip changes value every tick, like an eased curve) | 19.5 | 7.34 | 2.7x |
| 0.58 (KindShape) | 23.2 | 4.21 | 5.5x |
| 0.22 (3x longer) | 19.6 | 2.69 | 7.3x |
| 0.068 (10x longer) | 16.1 | 0.733 | 22x |
| 0.012 (60x longer) | 13.3 | 0.158 | 84x |

At 1M x 4 the same rows give 1.3x, 1.9x, 3.1x, 6.2x and 16x. It never lost to today's tl with random starts. The closest cells are 1M x 2 and 1M x 4 with KindShape's own starts, which are level within noise.

**How quiet are real timelines?** In the repo's demos (duel, haste, loot_run, dance, double-jump, teleport, the film) clips start or end on 0.3 to 3.7 percent of ticks. The Runner samples are short, at 5 to 20 percent. KindShape is about 47 percent. But the Motion, Force and Influence packs ease their values, so while such a clip plays, every tick is a change: those land on the 1.13 row.

## Against the other two designs, same shapes (each on its own VM)

| Shape | Entities x active | edge ms | shared playbacks ms | time as math, ahead ms |
| --- | --- | ---: | ---: | ---: |
| 30 to 60 ticks | 10k x 40 | 0.468 | **0.213** | **0.142** |
| | 50k x 100 | 4.21 | **1.80** | **1.59** |
| | 1M x 2 | 12.0 | **2.20** | 3.38 |
| | 1M x 4 | 17.2 | **3.85** | 4.55 |
| 300 to 600 ticks, 500 timelines | 10k x 40 | 0.28 | | **0.212** |
| | 50k x 100 | **1.19** | 3.12 | |
| | 1M x 2 | **4.03** | 13.3 | |
| 1500 to 3000 ticks, 500 timelines | 10k x 40 | **0.17** | | 0.390 |
| | 1M x 4 | **2.06** | | 7.06 |

Their cost follows playbacks and table size, not quietness. So with a small library of long timelines I expect them to stay close to their short-timeline numbers, which at 1M entities would still beat this design. That is inferred, not measured.

## The two findings about today's tl

- **Fast path cliff.** `KindScore.RowSpace` switches the dense path off when all durations add up to more than 32,767 ticks. 70 timelines of 300 to 600 ticks: 17.9 ms. 76 of them: 98 ms (50k x 100). At 500 of them tl takes 94 to 162 ms at 1M x 4, and this design 6.0. Those 25x to 96x gains are mostly the cliff, so they are not in the table above.
- **Workers.** The generated `Run(..., workers)` reads `players.SystemPlaying`, which rewrites every playback on one core each step (since aec26a9). At 50k x 100 with 4 workers tl takes 29.6 ms, slower than one core. With a one-line fix: 9.5 ms. `tl-worker-split-fix.patch` here has the same fix, found by a sibling.

## Four cores (tl with the worker fix)

| Shape | Entities x active | tl ms | edge ms | gain |
| --- | --- | ---: | ---: | ---: |
| KindShape | 50k x 100 | 9.48 | 2.10 | 4.5x |
| 300 to 600 ticks | 50k x 100 | 4.94 | 0.575 | 8.6x |
| KindShape | 1M x 4 | 15.6 | 4.05 | 3.8x |
| 300 to 600 ticks | 1M x 4 | 9.87 | 1.36 | 7.3x |

Blocks of entities share nothing, so they run in parallel. Starts, stops and ends stay on one core.

## Slowest steps

- Spread phases: the 99th percentile is 1.1x to 2x the typical step.
- Every playback on the same timeline, started on the same tick (5M playbacks): typical step 0.02 ms, a step with an edge up to 26 ms (99th percentile), one at 107 ms. Today's typical step there is 12.6 ms. Staggered starts or 50 different timelines remove the spike (typical 0.59, slowest 4.6 ms).

## Starts and stops while running

| Shape | Replaced per step | tl ms | edge ms | gain |
| --- | --- | ---: | ---: | ---: |
| KindShape, 50k x 100 | 5,000 (0.1%) | 71.8 | 14.2 | 5.1x |
| 10x longer, 50k x 100 | 5,000 (0.1%) | 62.9 | 17.3 | 3.6x |
| 10x longer, 1M x 4 | 4,000 (0.1%) | 75.6 | 9.2 | 8.2x |

A stop plus a start costs 1 to 3 microseconds here. This is its weak side: with quiet timelines, requests dominate the step.

## Memory

| Entities x active | tl, resident bytes per entity | edge | less |
| --- | ---: | ---: | ---: |
| 50k x 100 | 2,047 | 847 | 2.4x |
| 1M x 2 | 357 | 54 | 6.6x |
| 1M x 4 | 620 | 72 | 8.6x |

Both include the entity's own 24 bytes of components. The prototype holds 8.4 to 9.5 bytes per playback (4 for the slot, 4 to 5.5 for the list) plus 14.4 per entity. At 10k x 40 its share is too small to read from the process (about 390 bytes per entity counted, tl 4,074 resident). Shared tables: 0.86 MB for KindShape (tl: 5.2 MB), 3.4 MB at 1500 to 3000 ticks, because they grow with clips rather than ticks. List heads add 8 bytes per timeline tick per block. Two-byte slot and member ids would take about 4 bytes more off each playback; not built. Warm steps allocate 0 B.

Setup with every playback started: 1.7 against 6.0 s at 50k x 100, 0.5 against 5.0 s at 1M x 4.

## Output check

384 random runs of 1,500 steps against today's engine, comparing every slot, motion, health and stamina of every entity after every step: looping, one-shot, held, chained and channel timelines, 3 and 24 slots, one and three threads, with starts, stops, pauses, resumes, seeks, reversals and world rewinds. All equal. Every timed cell with whole-number values also ended bit-identical. Seven of eight seeded faults were caught; the eighth only sends a tie through the slower refold and gives the same result.

**Sums that are later subtracted.** At bake the library's values are checked:

- If every possible sum fits a float exactly, sums stay float and match tl's bits (KindShape).
- Otherwise the running sum is a double, which holds it exactly, and is rounded once when used. tl rounds after every addition, so bits differ: 34,277 of 50,000 entities after about 150 steps with values like 0.374, by at most 5.2e-7 of the value. 48 of the 384 runs use this mode and compare the summed column by size of difference only: after 1,500 steps the largest was 0.1 percent, in runs where rewinding makes the motion cancel out.
- If even a double can't hold them, or tl's exact bits are required, the entity is summed again at each edge. That is exact but slow: 39 to 56 ms at 50k x 100.

## A timing wheel per playback, for comparison

Also built (`Wheel.cs`): each playback queues its own next edge. It is 2.3x to 5x slower than the shared schedule and 25 ms on KindShape at 50k x 100, about the same as today's tl. The earlier judgement that a timing wheel gains little there was right. The shared schedule is what changes the answer.

## Source size

Engine 1,221 lines, 48 KB: 667 schedule, 372 held values (what the generator would emit), 182 table compile. What it could replace directly is about 690 lines, 35 KB: `KindStore.Dense.cs`, `LazyTicks.cs`, `GlideKernel.cs`, `Horizon.cs` and the fused loops in `SystemEmitter.cs`. So it is **not** less code today.

## tl features

- **Works now:** loop, one-shot, hold, chain, channels, start at any tick, stop, pause, resume, seek, reverse one playback, rewind the world, blends, Sum and Pick kinds, start pulses, workers.
- **Could support:** speeds (whole multiples become extra lists; fractions need that entity stepped each tick), more playbacks than the fixed slots per entity, end pulses and markers, Max, Min and Or (like Pick), reversing a chained playback back into the previous timeline, save and restore (copy the arrays), per-entity kind switches.
- **Can't hold a value for:** clips whose result depends on the entity's own data. They must run every tick, as today.
- **Changes meaning:** several pulses on one entity in one tick apply in list order, not slot order. That is fine for adding numbers, not for order-sensitive code.

## Unity ECS and Burst (unmeasured)

The held values and lists are plain native arrays indexed by a stable row id, and each block of 64k entities is one `IJobParallelFor` item. The edge loops are scalar stores, so Burst's lack of scatter costs nothing extra; the last loop is AVX2 or NEON. Writing into ECS components needs one more pass per chunk that reads the held totals. Entities moving between chunks don't disturb the lists.

## Recommendation

**Don't build this as tl's main engine.** Take shared playbacks or look-ahead as the base, because owner-scale crowds on short timelines gain far more there.

Keep this for one job: libraries with many long, quiet timelines, where it is 2.3x to 3.4x faster than both in every cell measured except 10k x 40 at 300 to 600 ticks. The bake knows each timeline's edge count, so it can choose per timeline. Adding held totals to a look-ahead sum is safe only when the bake shows the sums are exact.

Before either: fix the 32,767-tick cliff and the worker split in today's tl. Both are small and help now.
