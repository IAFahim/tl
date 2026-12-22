# Shared playbacks: results

**It wins.** With random starts and no repeated entities, the prototype is 7x to 14x faster than today's tl on one core, with bit-identical output, and uses 5x to 78x less memory. At 50k entities x 100 playbacks it runs at 0.36 ns per active playback (tl: 5.1 ns). It passes 100x only when whole entities repeat, as they do in KindShape: 168x there.

Code: `prototypes/shared-playbacks` on branch `claude/project-thread-jtm9id` of iafahim/tl. Main and `src` are untouched. Raw lines: `results.txt` in that folder.

## The design

1. **A playback is one 2-byte number.** The number names (timeline, start phase) and never changes while the playback loops. It is 4 bytes when a library has more than about 65,000 timeline ticks.
2. **The clock moves the group, not the playback.** One small table maps each number to its row in the baked value table. A tick writes one entry per timeline (500 writes), where today's kind tick scans every slot.
3. **Look ahead.** The next 16 rows of a baked table are the playback's next 16 ticks. One pass over an entity adds up 16 ticks at once with plain SIMD loads, in slot order, so float sums keep the same bits. Each tick does 1/16 of the entities. A start or stop redoes only that entity's row.
4. **Four or fewer playbacks per entity:** each distinct moment is copied once per tick to a small table, and entities gather from it. Nothing is stored per entity except the 2-byte numbers.
5. **Ends cost nothing.** Rows after a one-shot's end hold "nothing", and the slot is cleared the next time its entity is visited. A stop is a one-shot that ends next step.
6. **Optional:** entities with the same set of numbers share one row of totals.

## Method

Intel Xeon (Emerald Rapids) 2.1 GHz cloud VM, .NET 10.0.16 runtime, `taskset` to one core unless stated. KindShape's 500 timelines x 16 tracks (30 to 60 ticks), pure domain. Both engines run in one process, in alternating rounds of 16 steps, on their own columns. Values are median ms per step over 32 to 96 steps after 64 or 96 warmup steps. Random-start cells at 10k x 40, 50k x 100, 1M x 2 and 1M x 4 are the median of 3 processes; every other cell is 1 process. The VM is noisy: repeats of the same cell differ by up to 40 percent. Unity and Burst are unmeasured.

## Speed, random starts (the honest case)

| Entities x active | tl ms | shared ms | gain | tl ns/active | shared ns/active |
| --- | ---: | ---: | ---: | ---: | ---: |
| 10k x 40 | 2.14 | 0.213 | 10.0x | 5.3 | 0.53 |
| 50k x 100 | 25.7 | 1.80 | 14.3x | 5.1 | 0.36 |
| 1M x 1 | 13.5 | 1.93 | 7.0x | 13.5 | 1.93 |
| 1M x 2 | 21.9 | 2.20 | 9.9x | 10.9 | 1.10 |
| 1M x 4 | 42.6 | 3.85 | 11.1x | 10.7 | 0.96 |

At 1M x 4 about half of the time left is reading and writing the 24 bytes of components per entity: with almost nothing left to sum (1,500 distinct entities, merged) a step still takes 1.7 ms.

## Speed, KindShape's own starts (every 1,500th entity repeats)

| Entities x active | tl ms | shared ms | gain | shared, repeated entities merged ms | gain |
| --- | ---: | ---: | ---: | ---: | ---: |
| 10k x 40 | 2.00 | 0.197 | 10.1x | 0.060 | 34x |
| 50k x 100 | 24.1 | 1.63 | 14.8x | 0.144 | 168x |
| 1M x 2 | 11.3 | 2.31 | 4.9x | not run | |
| 1M x 4 | 18.0 | 3.41 | 5.3x | 2.14 | 8.4x |

Today's tl is about twice as slow at 1M entities on random starts as on KindShape's repeating ones (42.6 against 18.0 ms at 1M x 4), so KindShape flatters it. A likely cause is branch prediction on the repeating pattern; that is inferred, not measured.

## How the gain falls as entities become less alike (50k x 100, merging on)

| Distinct entities | shared ms | against tl's 25.7 ms |
| ---: | ---: | ---: |
| 100 | 0.145 | 178x |
| 1,500 (KindShape) | 0.144 | 168x (tl 24.1) |
| 10,000 | 0.41 | 63x |
| 25,000 | 0.86 | 30x |
| 50,000 (all different) | 2.19 | 12x |

At 1M x 4 merging gives 1.7 ms with 1,500 distinct entities, 3.6 with 100,000 and 14.8 when all differ, against 3.85 without it. It is worth it only with many playbacks per entity and real duplicates. Merging everything from scratch takes 15 to 80 ms.

## Steady starts and stops

| Shape | Change per step | tl ms | shared ms | gain |
| --- | --- | ---: | ---: | ---: |
| 50k x 100 | 0.1% of playbacks replaced | 92.6 | 7.66 | 12.1x |
| 50k x 100 | 1% replaced | 241 | 28.1 | 8.6x |
| 50k x 100 | all one-shots, 2.2% start and 2.2% end | 263 | 49.3 | 5.3x |
| 1M x 2 | 0.1% replaced | 44.3 | 3.82 | 11.6x |
| 1M x 2 | 1% replaced | 106 | 9.47 | 11.2x |
| 1M x 2 | all one-shots, 2.2% start and 2.2% end | 103 | 17.2 | 6.0x |

Requests are inside the timing on both sides. Tables have 128 slots per entity (50k) or 4 (1M). A start on a full row is skipped on both sides; tl would have spilled.

## Other cases

| Case | tl ms | shared ms | gain |
| --- | ---: | ---: | ---: |
| Timelines 10x longer (300 to 600 ticks), 50k x 100 | 134 | 3.12 | 43x |
| Timelines 10x longer, 1M x 2 | 60.8 | 13.3 | 4.6x |
| AVX2 only, 10k x 40 | 2.12 | 0.226 | 9.4x |
| AVX2 only, 50k x 100 | 26.2 | 2.26 | 11.6x |
| AVX2 only, 1M x 2 | 24.1 | 3.66 | 6.6x |
| 4 workers, 10k x 40 | 1.72 | 0.116 | 14.8x |
| 4 workers, 50k x 100 | 11.5 | 0.645 | 17.8x |
| 4 workers, 1M x 2 | 9.42 | 0.889 | 10.6x |
| 4 workers, 1M x 4 | 15.9 | 1.27 | 12.5x |

The long-timeline gain at 50k x 100 is partly a cliff in today's tl: its fast path switches off above 65,536 rows. The 4-worker tl numbers use the one-line fix below; without it tl took 28 ms at 50k x 100.

## Memory

| Entities x active | tl bytes/playback (resident) | shared bytes/playback (all its native memory) | less |
| --- | ---: | ---: | ---: |
| 10k x 40 | 105 | 6.8 | 15x |
| 50k x 100 | 20.6 | 3.9 | 5.2x |
| 1M x 2 | 168 | 2.15 | 78x |
| 1M x 4 | 149 | 2.08 | 72x |

Shared tables: 0.79 MB (tl: 1.4 MB of span values plus 3.8 MB of score). Resident memory is measured from the process after the start burst, without component columns; the prototype's figure is counted from its allocations. Both engines allocate 0 B in warm steps. Setup with every playback started: 0.7 against 6.1 s at 50k x 100, 0.4 against 5.6 s at 1M x 4. The prototype also bakes its shared table once per library, 0.5 to 0.6 s here and not included, because it gets the values by running today's engine on every (timeline, tick).

## Output check

112 runs against today's engine are bit-identical on every component of every entity after every step (80 steps each): fractional values where summing order shows, priority ties with different speeds, 1 to 100 playbacks, random and repeating starts, 0.3 to 30 percent churn, one-shots, merged entities, 3 workers, 4-byte ids and AVX2. Every timed cell also ended with equal hashes. Five seeded faults were all caught.

One known difference, not hit in any run: if everything an entity sums is exactly -0.0, the prototype treats it as "nothing contributed". That shows only when the multiplier is NaN or infinite, or the column itself holds -0.0.

## Source size

The engine is 847 lines (`Moments`, `SharedTable`, `PureKernel`, `Memory`), 31 KB. `PureKernel` (283 lines) stands for what the generator would emit; today it emits about 2,040 lines for these two systems. The parts it would replace directly are `KindStore.Dense.cs` (430 lines) and the fused loops in `SystemEmitter.cs`. The rest of `KindStore` (1,437 lines) stays until the features below move over, so less code overall is likely but not shown.

## tl features

**Works now:** looping and one-shot timelines, start at any tick, stop by timeline, is-playing, slot order, `Sum` and `Pick` kinds, integer pulse kinds on clip start, `Apply` with per-entity stats, workers, zero warm allocation.

**Could support, not built:**
- Seek: a new number. Channels: a small table from number to channel.
- Pause: a reserved number plus a side record that keeps the tick.
- Chained timelines: put the next timeline's first rows after the end, switch the number on the next visit.
- Hold: repeat the last row.
- Reverse and rewind: mirrored rows, as tl has today. A direction change costs one full pass.
- Speed: one extra group of numbers per speed in use, or today's exact stepping run once per distinct state.
- `Max`, `Min` and `Or` kinds, end and marker pulses: more baked columns.
- Pulses sent by game code: add them to the entity's totals before `Apply`.
- Snapshots: the numbers and the clock. Totals can be rebuilt.
- More slots than the row holds: tl's spill blocks.
- Pulse values above 255, more than 255 distinct speeds, priorities above 126: a wider row, slower.

**Cannot benefit:** kinds whose clips read the entity itself (KindShape's default `entity` domain). Their value differs per entity, so there is nothing to share. They keep today's path. Pulse kinds whose `Apply` depends on the order of single pulses also need today's hit list.

## Unity ECS and Burst (unmeasured)

- Up to 4 playbacks: an 8-byte component of numbers and one `IJobChunk` that gathers from the shared table. It fits chunks as they are.
- More: a fixed buffer of numbers in the chunk, with the 192 bytes of look-ahead totals per entity in a native array beside it, because they would crowd a 16 KB chunk. An entity that changes chunk needs one row redone.
- Burst stops at AVX2, so the AVX2 rows above are the closer guide. The look-ahead pass needs no gather, which should suit ARM.
- Grouping entities by timeline and start with a shared component is not worth it: perfectly sorted entities at 1M x 1 were only 10 to 15 percent faster, and every start would move an entity.

## Dead ends

- Sorting or chunking entities by moment: 10 to 15 percent at best.
- Merging whole entities at 1 to 4 playbacks: slower than the plain path unless almost all repeat.
- One interleaved value table in place of two: same speed.
- Look-ahead at 1 to 4 playbacks: 1.5x to 3.5x slower than gathering, and 192 bytes per entity.

## A bug found in today's tl

With workers, each generated system asks for `players.SystemPlaying` before it splits the work, and that call walks every slot on one thread. At 50k x 100 with 4 workers a KindShape step takes 20.5 ms; using `players.Kinds.Playing` instead gives 8.6 to 11.7 ms with the same hash. Patch: `tl-worker-split-fix.patch` in this folder. Only KindShape was run on it, not the test suites.

## Recommendation

Build it into tl as the path for kinds whose clips do not read the entity, in this order:
1. The 2-byte numbers and the moving group table, with gathering for up to 4 playbacks. Simplest part, biggest memory cut, fits Unity best.
2. The 16-tick look-ahead for more than 4.
3. Pause, speed, reverse, channels and chains, each checked against today's engine as here.
4. Merge repeated entities only if a real game shows many, as an opt-in.

Then delete the dense path it replaces. The gate in AGENTS.md (2x in Unity and on .NET) is met on .NET for the features listed as working and still open in Unity.

## Reproduce

```sh
dotnet build prototypes/shared-playbacks -c Release -p:NuGetAudit=false
prototypes/shared-playbacks/check.sh
TIMES=1 prototypes/shared-playbacks/bench.sh --cells 50000x100 --runs 2 --measure 48 --warmup 96
```

Options: `--starts Random|KindShape|UnitTypes|Pool|Sorted`, `--pool N`, `--share`, `--churn 0.01`, `--once`, `--rough`, `--stretch 10`, `--slots N`, `--workers N`, `--arms tl,shared`. SDK 10.0.116 from Ubuntu needs a local `global.json` override.
