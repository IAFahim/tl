# Unity on the owner's test machine (reviewer's own run, 22 Dec 09:07 to 09:31Z)

Run 51016345286 of "pure bench": tl.unity e2b441c (= b1872aa of the Unity branch with only my shapes) against its main 06a87de. Ryzen 5 8500G, Unity 7000.0.0b2, Burst, 11 workers, old and new alternating, 3 rounds (random starts 2), median step. State hash equal in every cell of every round, 0 B garbage, 0 Burst errors.

| Rows x active | Old ms | New ms | Faster | Random starts | 1% of rows restarted a step | Chunk + buffer memory a row |
|---|---:|---:|---:|---:|---:|---:|
| 10k x 40 | 0.608 | 0.080 | 7.6x | 7.5x | 5.1x | -24% |
| 10k x 150 | 1.98 | 0.111 | 17.9x | | 10x | -46% |
| 50k x 100 | 6.38 | 0.218 | 29x | 31x | 10.5x | -34% |
| 1M x 1 | 6.16 | 1.92 | 3.2x | | 1.26x | -3% |
| 1M x 2 | 7.01 | 2.04 | 3.4x | 3.6x | 1.34x | -4% |
| 1M x 4 | 9.71 | 2.19 | 4.4x | 4.7x | 1.65x | -8% |
| 1k x 4 | 0.056 | 0.064 | **0.88x** | | 0.96x | -27% |
| 100 x 2 | 0.041 | 0.035 | 1.2x | | 1.3x | -28% |

World and first step cost the same, the second step less (2.6 to 1.9 ms at 10k x 40, 24 to 17 at 50k x 100). The first playback that turns backward costs one longer step at a million rows: 7 to 10 ms before, 13 to 20 ms now.

The authors' own 5 rounds on 179c0bf (run 51020833064), read by me from its log: 7.5x, 29x, 3.4x, 4.5x at 10k x 40, 50k x 100, 1M x 2, 1M x 4; without workers 25x, 44x, 3.8x, 4.9x. They agree with mine within 3 percent. One small shape loses its gate there: 20k x 2 with 11 workers 1.3x.

Only systems scheduled through `TimelineJobs.Fused` get this. The default generated Unity systems keep today's path and today's speed.

# The same numbers on 572da881, the core branch's newest commit (reviewer, 22 Dec 11:51 to 11:56Z)

Same harness and cloud machine, nothing else running, old main 3463954 and new alternating. State hash equal in every cell, 0 B garbage.

| Rows x active | Cores | Old ms | New ms | Faster (pairs) |
|---|---|---:|---:|---:|
| 10k x 40 | 1 | 1.08 | 0.128 | 8.5x |
| 50k x 100 | 1 | 10.6 | 0.845 | 12.8x |
| 1M x 1 | 1 | 6.89 | 4.04 | **1.76x** |
| 1M x 2 | 1 | 8.50 | 4.05 | 2.05x |
| 1M x 4 | 1 | 14.2 | 4.93 | 2.9x |
| 10k x 40, library of 1,000 timelines, random starts | 1 | 7.53 | 0.152 | 50x |
| 10k x 150, library of 1,000 timelines | 1 | 20.4 | 0.248 | 81x |
| 1M x 1 | 4 | 2.15 | 1.33 | **1.72x** |
| 1M x 2 | 4 | 3.05 | 1.56 | 2.02x |
| 10k x 40 | 4 | 0.462 | 0.124 | 3.7x |
| 1 x 1 / 100 x 4 | 1 | 0.0013 / 0.0053 | 0.0021 / 0.0060 | 0.62x / 0.90x |
| 100 x 4 / 1,000 x 4 on 200 one-minute timelines | 1 | 0.0118 / 0.097 | 0.0063 / 0.028 | 1.9x / 3.8x |

Second step: small worlds 0.6 to 0.7 ms before, 5.5 to 5.8 now; 200 one-minute timelines 0.14 to 0.5 ms before, 51 to 80 now (125 at 13716ff0, 326 at 0375f752).
Memory, native bytes a row after 300 steps: 10k x 40 3,545 to 3,608 (+1.8%), 1M x 1 189 to 107, 1M x 4 552 to 137, 100 x 4 on one-minute timelines 1.71 to 1.82 MB (+6%).

# The same numbers on 13716ff0, the newest commit (reviewer, 22 Dec 08:50 to 09:05Z)

13716ff0 = the core's review commit cb78270b plus b5c7f355 and 3f9575e4. Same harness, same machine, old and new alternating. My other checks ran on the other two cores, so single figures move by up to 15%. State hash equal in every cell, 0 B managed garbage in every warm step.

| Rows x active | Cores | Old ms | New ms | Faster | At 0375f752 |
|---|---|---:|---:|---:|---:|
| 10k x 40 | 1 | 0.97 | 0.133 | 7.3x | 8.0x |
| 50k x 100 | 1 | 13.5 | 0.90 | 15x | 13.5x |
| 1M x 1 | 1 | 6.42 | 3.55 | **1.8x** | 1.6x |
| 1M x 2 | 1 | 10.5 | 5.34 | 2.0x (2.3x in pairs) | 2.04x |
| 1M x 4 | 1 | 16.5 | 5.99 | 2.75x | 2.7x |
| 10k x 40 | 4 | 0.65 | 0.143 | 4.5x | 3.8x |
| 50k x 100 | 4 | 5.98 | 0.617 | 9.7x | 9.7x |
| 1M x 1 | 4 | 2.61 | 1.54 | **1.7x** | 1.7x |
| 1M x 2 | 4 | 3.42 | 1.70 | 2.0x | 2.07x |
| 1M x 4 | 4 | 5.97 | 2.10 | 2.8x | 3.0x |

What was slower than today's engine at 0375f752:

| Shape, one core | Old ms | New ms | Now | Was |
|---|---:|---:|---:|---:|
| P1, `View` read once: 100k x 4 / 10k x 40 | 3.79 / 1.74 | 0.82 / 0.21 | 4.6x / 8.3x faster | 2.3x / 5x slower |
| `View` read again on every step, 100k x 4 | 3.73 | 6.73 | **1.8x slower** | 1.9x slower (`Find` has no such cost) |
| P2, 200 one-minute timelines: 1,000 / 100 / 10 entities x 4 | 0.249 / 0.0092 / 0.0022 | 0.054 / 0.0040 / 0.0017 | 4.6x / 2.3x / 1.3x faster | 2.7x / 21x / 33x slower |
| P3, KindShape's library: 1 x 1 / 10 x 2 | 0.0013 / 0.0018 | 0.0021 / 0.0026 | **1.6x / 1.4x slower** (under a microsecond a step) | 2.2x / 2.5x slower |
| 100 x 4 / 1,000 x 1 / 1,000 x 4 | 0.0059 / 0.0130 / 0.0493 | 0.0065 / 0.0126 / 0.0396 | 0.91x / 1.03x / 1.24x | 3.6x slower / 2.1x slower / 0.91x |

Small gains: 10% of entities restarted per step 1.25x (10k x 40) and 1.0x (100k x 4), 1% per step 2.4x, one-shots with 2.5% restarted 1.3x, clips that read the entity 1.75x, speeds and reverse 5.6x, loops of 1 to 8 ticks 3.3x.

The hitch in the second step (the tables are built there, inside `Tick`): KindShape's library 0.5 to 0.8 ms before, 7 to 9 ms now in small worlds; 200 one-minute timelines 0.06 ms before, 125 ms now (326 at 0375f752).

Memory, native bytes a row after 300 steps, old to new: 10k x 40 3,545 to 3,601 (+1.6%), 50k x 100 2,081 to 1,895 (-9%), 1M x 1 189 to 108, 1M x 2 309 to 117, 1M x 4 552 to 138, 100k x 4 with churn 1,018 to 856, 1,000 x 4 29,592 to 28,635, 100 x 4 on 200 one-minute timelines 1.71 to 1.87 MB (+9%).

# My own speed, setup and memory numbers (reviewer, 22 Dec 07:40 to 07:55Z)

Old = tl main 3463954. New = core branch 0375f752. My own harness (`tools/bench/`): one game source compiled against each tree, both loaded into one process, bursts of steps old, new, new, old; median step after 200 warm steps; the machine did nothing else. 4-core cloud VM, Xeon 2.3 GHz with AVX-512, .NET 10.0.116's runtime. State hash equal in every cell, 0 B managed garbage in every warm step, old and new. The game is KindShape's own domain (declared Sum and Pick, pulses) as it stands on main.

## The shapes of the gate

| Rows x active | Cores | Old ms | New ms | Faster | Random starts |
|---|---|---:|---:|---:|---:|
| 10k x 40 | 1 | 1.02 | 0.128 | 8.0x | 8.0x |
| 50k x 100 | 1 | 12.8 | 0.94 | 13.5x | 14.5x |
| 10k x 150 | 1 | 18.7 | 0.23 | 83x (main leaves its dense path here) | |
| 1M x 1 | 1 | 5.92 | 3.71 | **1.6x** | |
| 1M x 2 | 1 | 10.0 | 4.91 | 2.04x | 2.9x |
| 1M x 4 | 1 | 15.3 | 5.61 | 2.7x | 6.2x |
| 10k x 40 | 4 | 0.377 | 0.100 | 3.8x | |
| 50k x 100 | 4 | 4.54 | 0.470 | 9.7x | |
| 1M x 1 | 4 | 2.14 | 1.27 | **1.7x** | |
| 1M x 2 | 4 | 3.13 | 1.51 | 2.07x | |
| 1M x 4 | 4 | 5.02 | 1.67 | 3.0x | |

AGENTS.md asks for 2x at "millions of entities with 1 to 4 active timelines": 1 active misses it on .NET, 2 active only just makes it.

## Where the new engine is slower than today's

| Shape, one core | Old | New | |
|---|---:|---:|---|
| **P1.** `players.View` read once (step 10), then never again: 10k x 40 | 1.08 ms | 5.52 ms | **5x slower for the rest of the run** |
| the same, 100k x 4 | 2.82 ms | 6.58 ms | 2.3x slower |
| the same, 1M x 2 | 8.5 ms | 24.1 ms | 2.8x slower |
| **P2.** 100 entities x 4 on 200 timelines of 3,000 to 4,000 ticks (about a minute) | 0.008 ms | 0.165 ms | **21x slower** (this is K4) |
| 10 entities, same library | 0.0007 ms | 0.023 ms | 33x slower |
| 1,000 entities, same library | 0.096 ms | 0.255 ms | 2.7x slower |
| **P3.** 100 entities x 4, KindShape's own 500 short timelines | 0.0053 ms | 0.0189 ms | 3.6x slower |
| 1,000 x 1, 10 x 2, 1 x 1, same library | 13 / 1.7 / 1.3 us | 27 / 4.3 / 2.9 us | 2.1x to 2.5x slower |

P1 is new in 0375f752 (the fix for T3): reading `View` once makes every later tick write back and compare every slot. A debug panel or one save-game check costs the whole gain, for ever, without a word. `Find` does not have this cost.

## Where the gain mostly goes away

| Shape, one core | Old ms | New ms | Faster |
|---|---:|---:|---:|
| 10k x 40, 1% of entities stop and start each step | 8.35 | 3.43 | 2.4x |
| 10k x 40, 10% each step | 36.3 | 29.8 | 1.2x |
| 100k x 4, 1% each step | 15.3 | 6.86 | 2.2x |
| 100k x 4, 10% each step | 47.9 | 43.5 | 1.1x |
| 100k x 4 one-shots that end, 2.5% started again each step | 20.9 | 16.2 | 1.3x |
| clips that read the entity, 10k x 40 / 100k x 4 | 122 / 103 | 88 / 72 | 1.4x |
| speeds on 10% or all entities, reverse on 20%, 100k x 4 | 2.9 | 0.5 | 5.8x to 6x, holds |
| 1- to 8-tick loops, 1,000 x 4 | 0.080 | 0.033 | 2.4x |

## Setup and hitches

World, table and starts take the same time, and so does the first step. The tables of the new engine are built in the **second step**, inside `Tick`:
- KindShape's library (500 timelines of 30 to 60 ticks): second step 0.6 to 8 ms (small worlds), 1M x 2 with everything 67 to 77 ms.
- 200 timelines of 3,000 to 4,000 ticks: second step **0.06 to 326 ms** (100 entities), 0.3 to 181 ms (1,000 entities). World + first + second step together: 405 to 611 ms.
So "setup no worse" holds for KindShape and not for libraries with long timelines.

## Memory (native bytes per row after 300 steps, own process per arm)

| Shape | Old | New |
|---|---:|---:|
| 10k x 40 | 3,545 | 3,582 (+1%) |
| 50k x 100 | 2,081 | 1,902 (-9%) |
| 1M x 1 | 189 | 108 (-43%) |
| 1M x 2 | 309 | 118 (-62%) |
| 1M x 4 | 552 | 138 (-75%) |
| 100k x 4, 1% churn | 1,018 | 856 (-16%) |
| 1,000 x 4 | 29,592 | 28,846 (-3%) |
| 100 x 4 on 200 long timelines | 1.71 MB | 1.82 MB (+6%) |

Peak process memory is the same or a little lower. So memory holds, apart from +1% and +6%.
