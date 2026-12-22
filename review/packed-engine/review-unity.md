# Raw findings: tl.unity `claude/project-thread-jxyhct` at 882681e against its main 06a87de

By the Unity reviewer (helper of the reviewing thread), 22 Dec, work in progress. Most serious first. Reproduced = seen to happen in the plain .NET stand-in (no Unity here); source = proven from the code.
Tools and test sources: `tools/unity/`. Times below are CPU time of one thread in the stand-in (JIT, not Burst): only ratios mean something.

## Confirmed

### U1. High. The first reversed playback in a running game stalls the main thread and makes megabytes of garbage (new; main does neither)
- Where: `Runtime/KindPacked.cs` (`WantsMixed`), `Runtime/KindTick.cs:717`, `Runtime/KindSystems.cs` OnUpdate (`TableEpoch++` then `KindDense.Refresh`), `Runtime/KindPackPlan.cs` (Draft) and `Core/KindPackBuild.cs` (managed `List`, `byte[]`, `int[]`). Since da13f72/eb24f0c.
- What: when any packed row first holds a playback with the Reverse flag, the whole table set is thrown away and built again on the main thread, in managed code, in the middle of play. The same build also runs on the second tick of every world and after every library swap or late kind registration.
- Measured: bench library (500 timelines of 30 to 60 ticks): the step after the first Reverse takes 26.5 ms and allocates 6.3 MB managed; main 4.1 ms and 0 B. 100 timelines of 3000 ticks: 94 ms and 72.7 MB; main 0.3 ms and 0 B. Second tick of a world with 1000 timelines of 600 ticks: 211 to 305 ms and 136 MB; main 0.1 to 4.7 ms and 0 B.
- Real Unity agrees for the second tick: CI log of 882681e, `second=` 3.2/3.8 -> 15.8/14.1 ms at 10k x 40, 0.9/1.0 -> 7.5/8.2 ms at 20k x 2. The benchmark's own "setup" number is `world+first`, so it leaves out the step this work moved to.
- So "0 B GC" holds only for warm steps with no reversed start, and "setup no worse" does not hold.
- Reproduce: `mine/bench.sh bnew shape=1 rows=2000 active=20 rev=1`, or `lines=100 ticks=3000 rows=1000 active=4 rev=1`; `bold` is main.
- Fix: take .NET's native, garbage-free builder (tl 1d94f70) and build the reversed half with the first build, or off the main thread.

### U2. Medium. Chunks with few entities cost up to 5.8 times the memory of main (new)
- Where: `Runtime/KindPacked.cs:278` (`Lanes` from `chunk.Capacity`), `Runtime/KindTick.cs:865` (`Window` of 32 records for the whole capacity).
- What: a row with 12 or more playbacks gets a look-ahead window sized for a full chunk, even when the chunk holds one entity (unique shared component, small sections, `MaximumChunkCapacity`).
- Measured, bench library (1 word, 4 slots, the smallest there is), 20 playbacks per entity: one entity per chunk 3,976 -> 23,202 B per entity outside the chunk; four per chunk 2,050 -> 6,394 B. A library with 8 words has windows up to 8 times larger. At 2 playbacks and one entity per chunk the step is also 1.2 to 1.5 times slower than main (2.2/2.3 -> 2.7/3.4 ms for 2,000 entities).
- Reproduce: `mine/bench.sh bnew shape=1 groups=1 rows=2000 active=2,20`.
- Fix: size lanes by the rows in the chunk (rounded to 16, regrown on order change) and gather instead of looking ahead below some 8 packed rows.

### U3. Medium. A few entities playing long timelines step slower than on main (new)
- Where: `Runtime/KindPacked.cs:241` and `KindPackKernels.Spread`: every step copies every tick of every timeline ever used, on one thread, however few entities play.
- Measured, 100 timelines of 3000 ticks, 8 playbacks each: 10 entities 11.1 -> 18.6 us, 30 entities 19.5 -> 28.0 us, 100 entities equal. 1000 timelines of 600 ticks, 4 playbacks, 10 entities: 6.8 -> 12.5 us. That library packs into one word; the copy grows with every word (up to 8). `Used` is never cleared, so a timeline played once is copied every step for the rest of the session.
- Reproduce: `mine/bench.sh bnew lines=100 ticks=3000 rows=10,30,100 active=8`.
- Fix: read straight from the spans while packed slots are fewer than the used cells, and forget timelines nobody holds.

### U4. Medium. The speed-up reaches only hand-written `TimelineJobs.Fused` systems (same limit as main's dense path; matters for the claim)
- Where: `Tools~/Tl.Gen.Unity/TlGenUnityGenerator.cs:276-294,318` (`!isAuto && Fusable`), `UnityFusedEmitter.cs:16-34,161` (the only caller of `KindDense.Register`).
- What: no row packs unless the game writes its own system around `TimelineJobs.Fused`. The generated `TlKindSystem<...>` (the default for `[TlKind]`), every sample and the walkthrough in KINDS.md use the other jobs, so they gain nothing. One system in the assembly with events, a context, a group, `Idle`, a derived kind, a live feeder or `Accepts` > 1 removes `Fused` for all of them, without a warning.
- .NET at 7efbded packs through those features.

### U5. Low. Busy pulse lists are freed and grown again every 32 ticks (new in 4ae54e0)
- Where: `Runtime/KindIndex.cs:44-60` (`_peak` is set only in `Clear`) against the generated pulse job's `lane->Count = kept` (`UnityKindJobEmitter.cs`, EmitPulseJob).
- Reproduce: the authors' own test `BusyPulseListsKeepTheirRoom` (review.patch 6) fails on 882681e (step 63: capacity 2048 -> 0) and passes on main.
- Fix: theirs is ready (`Keep(kept)`), not merged.

### U6. Low to medium. "Results are bit for bit the same" is not true in these cases (all eight also fail on main, so no regression; fixes wait in the authors' `review.patch`, none is on the branch)
Each one is a test from that patch, run by me on 882681e and on main; both fail.
1. `TimelineClock` or a horizon added to a packed row: it goes on from the wrong tick (`PackedRowsThatGainAClock...`, step 9: motion 19,9 against 22,10).
2. `TimelinePlaying` switched off between the tick and the kinds: the packed row still gets its spans (`RowsPausedBetweenTheTickAndTheKinds...`).
3. A row that changes chunk and stops playing in the same step drifts one tick per step (`PackedRowsThatMoveAndPause...`).
4. Glide rows keep a stale horizon through `Disabled` plus a library swap or rewind.
5. A sped-up row paused by the game keeps its crossings one step too long.
6. The step direction set between the tick and the kinds.
7. Entities made after a snapshot jump to another tick when it is restored (11 expected, 5 found).
8. Params given to a packed row between the tick and the kinds.

## The benchmark behind "2.3x to 30x faster, 4 to 32% less memory" (CI run 50978376862, 882681e, base aa8899a)

Ryzen 5 8500G, Unity with Burst, safety off. Median of 64 steps after 72 warm steps; each cell is two processes per arm, base/head then head/base, both values shown. `mem` is Unity's allocator per entity after 200 steps, `second` is the second step of a world. The same hash in both arms in every cell; 0 B main-thread garbage in the 64 measured steps.

| Shape, workers | step ms old -> new | times | mem B old -> new | world+first ms | second ms |
| --- | --- | ---: | --- | --- | --- |
| 10k x 40, 11 | 0.686/0.753 -> 0.087/0.102 | 7.6 | 2084 -> 1568 (-25%) | 430 -> 369 | 3.2/3.8 -> **15.8/14.1** |
| 10k x 40, main thread | 2.734/2.957 -> 0.115/0.113 | 25 | 2025 -> 1558 (-23%) | 289 -> 275 | 11.1/11.5 -> **18.3/20.2** |
| 50k x 100, 11 | 6.465/7.188 -> 0.191/0.216 | 34 | 2333 -> 1571 (-33%) | 926 -> 884 | 23.4/27.8 -> 29.5/28.4 |
| 50k x 100, main | 34.7/32.1 -> 0.712/0.798 | 44 | 2521 -> 1570 (-38%) | 1845 -> 1818 | 122.6 -> 106.3 |
| 1M x 2, 11 | 7.115/7.685 -> 2.033/2.436 | 3.3 | 325 -> 312 (-4%) | 2995 -> 2966 | 19.6/19.7 -> **38.5/53.3** |
| 1M x 2, main | 40.5/41.2 -> 11.5/12.7 | 3.4 | 326 -> 311 (-5%) | 3774 -> 3755 | 112.9 -> **129.8** |
| 1M x 4, 11 | 10.02/10.74 -> 2.283/2.427 | 4.4 | 343 -> 316 (-8%) | 3191 -> 3152 | 27.7/28.6 -> **39.4/42.3** |
| 1M x 4, main | 58.9/58.6 -> 12.2/12.1 | 4.8 | 332 -> 316 (-5%) | 4336 -> 4326 | 155.3 -> **174.9** |
| 20k x 2, 11 | 0.173/0.168 -> 0.095/0.098 | **1.8** | 757 -> 635 (-16%) | 171 -> 170 | 0.9/1.0 -> **7.5/8.2** |
| 20k x 2, main | 0.599/0.622 -> 0.165/0.167 | 3.7 | 765 -> 625 (-18%) | 176 -> 170 | 2.1/2.4 -> **8.9/9.7** |
| 20k x 4, 11 | 0.226/0.250 -> 0.094/0.097 | 2.5 | 771 -> 660 (-14%) | 159 -> 157 | 1.0/1.1 -> **8.1/8.3** |

- The lowest case is 1.8x (20k x 2 with 11 workers), so "2.3x to 30x" is not the range of this run; at AGENTS.md's own shapes it is 3.3x and up.
- Fair: same package tests drive both arms, same library, same starts, same workers, alternating processes, hash checked. Only 2 rounds, not "the median of at least 5 runs".
- Best case only: every timeline loops, nothing starts, stops, ends, reverses or changes speed after the first step, so all rows stay packed for all measured steps; starts are the benchmark's formula, no random ones. `second` (when the new tables are built) is printed but not in the claim.
- `rssPerRow` of the process is higher in the new arm at 50k x 100 with workers (2,549 -> 11,711 B) and 1M x 2 (312 -> 642 B). See U7.

## Second round, 22 Dec 07:30Z (same commit, 882681e is still the head)

### U7. High. Reads outside the packed tables when a playing row gets `TimelineClock` (new; main only gives a wrong value)
- Where: `Runtime/KindTick.cs`, `KindTickJob.Execute` (a chunk with `TimelineClock` and `PlaybackDue` goes the lazy way without settling a row that still carries the packed marker), then `Runtime/KindPacked.cs` `Begin` + `KindPackKernels.Straight` (`Starts`), which trust the marker and the phase.
- What: the lazy path encodes the row clock into `Tick`, so the marked slot 182 (duration 1) holds tick 65,535. `StartOf` turns that into row 71,841 of a table with 12,672 rows, and the kernel reads 117 KB past it. In Burst nothing checks this: the value is garbage or the editor/player dies. It is case 1 of U6, but with a worse end than on main.
- Seen: `AccessViolationException` in `KindPackKernels.Straight` in the stand-in while shrinking fuzz seed 2046; with a bounds check in a scratch copy: `row 0 n 1 spanCells 12672 start 71841 slots 182:65535:0:128:0/1`.
- Reproduce: one entity, `Start` a looping timeline, one step, add `TimelineClock`/`PlaybackDue`/`TimelineHorizon` between the tick and the kinds, one more step (`tools/unity/scene-2046.txt`, `go.sh dbgu replay`).
- Fix: settle marked rows before the lazy path (the authors' `review.patch` does), and make `Begin` leave out a marked row whose phase is not below its timeline's duration.

### U8. Low. Every world leaks 2 small persistent blocks (88 bytes; new)
- `mine/probe.sh bnew leak`: live blocks 2, 4, 6 ... after each made, stepped and disposed world; main stays at 0.

### U9. Low. CHANGELOG.md still says `NUMBERS` where the figures should be, and KINDS.md says the tables are built "when the library loads"
- They are built on the second tick, and again at the first reversed playback (U1).

### Open question: process memory
- `rssPerRow` in the CI log grows more in the new arm: 50k x 100 with workers 2,549/2,540 -> 11,711/12,378 B, 1M x 2 with workers 312/331 -> 642/632 B, 1M x 4 with workers 59/40 -> 398/400 B. Unity's own live count is lower in the new arm, and in the stand-in the live peak is lower too (50 -> 86%: 7,553 against 8,748 B at 2k x 100), so nothing is held; the allocator keeps freed memory. Exact-size playback buffers and the pulse lists that are freed every 32 ticks (U5) are the likely source, not proven. The claim "4 to 32% less memory" is true for live bytes, not for what the process takes.

### Do the .NET findings exist in Unity too?
| .NET | Unity 882681e |
| --- | --- |
| K1 lookup with garbage indices | no: `Pick` masks the lanes with the hit rows |
| K2 joined float exactness | no: only kinds that opt in are joined, as on main; it arrives with .NET's inferred `Combine` |
| K3 Pack = 1 columns | no: `Apply` runs in plain loops |
| K4 tables rewritten every step | yes, U3 |
| B1 pulses with an empty pack | no: the pulse goes through the entry path |
| B2 `Idle` with bound values | no: a system with `Idle` never runs packed |
| B3 double run above 1x, B4 copies with timeline 0 | no: rows with a speed are not packed |

### Refuted
- One pass for systems that share no written data (9a04ad7): the grouping sees reads, writes and wrapper columns, each system still checks its own columns, enabled bits and rows, and the order of pulses after spans keeps every shared column apart. No difference found.
- Block pool: blocks are taken with atomic counters, named by chunk and pool id, and dropped on order or version changes; two worlds have different pool ids.
- 70,000 steps forward and 70,000 backward (past the 65,536 wrap): packed equals explicit, 70 of 70 rows packed.
- Entities moved or copied to a world whose clock differs jump to another tick (225@0 against 225@41, 7 steps apart). Main does exactly the same, so this is old; it should be in KINDS.md.
- Raw `Playback.Tick` of a packed row is not the tick (29 29 29 ...); on main it was not either (0 0 0 ...), and KINDS.md says to use `TimelineTicks.Read`.
- Chunk capacity: Entities stops at 128, and lanes are rounded up to 16.

### Leftover fuzz differences
- With every known case switched off, 10 of 198 random scenes still differ between packed and explicit on 882681e (70 of 198 on main). I shrank seven of them (seeds 2046, 2054, 2141, 2146, 2172, 2192, 2194): each also differs on main and each is right with the authors' `review.patch`. So that patch belongs in the merge. With it and all cases on, 8 of 574 scenes still differ (for example seed 5355, step 111, row 13: tick 0 against 4); nobody has explained those.

### Shapes the CI benchmark leaves out (stand-in, CPU time of one noisy core, only the direction counts)
| Shape | main -> new |
| --- | --- |
| 2,000 entities, 1/20 get a new start every step, looping, 1 / 4 / 20 playbacks | 2.0-3.2x / 1.7-2.9x / 3.0-4.6x faster |
| 2,000 entities, one-shots of 60 ticks, 1/15 restart every step | 2.3-2.7x faster |
| 200 entities x 1 / x 4 | 1.2-1.3x / 1.8-2.2x faster |
| 20 entities x 1 / x 4 | 1.2-1.8x / 1.1-1.4x **slower** (about 10 to 25 us a step) |
| one entity per chunk (U2), long timelines (U3) | 1.2-1.5x **slower** |

Covered at AGENTS.md's shapes: 1M x 2 and 1M x 4, 10k x 40 and 50k x 100, with 11 workers and on the main thread. Not covered: 1M x 1, 150 active, a library of 1,000 timelines, random starts, 5 runs.

### What Unity does not have on the packed engine, against .NET e95891e
All of it falls back to today's per-slot code, which is correct but not faster:
- the whole job set of an assembly is dropped when one of its systems has clip events, a context, a group, `Idle`, a derived kind, a clip that reads the entity, `Accepts` above 1, or a kind without `Precombined`/`PrecombinedPulses` (`UnityFusedEmitter.cs:16-34`), with no warning (AGENTS.md asks for one);
- plain `Combine` bodies are not recognised; a kind must opt in;
- rows with a speed other than 1x, `TimelineClock` rows, rows with bound params;
- a start, stop, end, chain, hold, pause, seek or request takes the whole row out for that step (.NET steps it in place);
- the first reverse rebuilds the tables in managed code (U1).
So "every feature runs on the new engine" is true for .NET only.

## Recheck at 227b2c1 (22 Dec 08:10Z, the head after the fixes; work in progress)

Rebuilt in the stand-in; every repro of the first two rounds run again. The pure tests pass there, 201 of 201.

| Finding | Status at 227b2c1 | Evidence |
| --- | --- | --- |
| U1 first reverse rebuilds everything | **open** | step after the first reverse 39.6 ms and 6.3 MB (500 short timelines), 164 ms and 72.7 MB (100 of 3,000 ticks); main 8 ms / 0.4 ms and 0 B. Second step of a world: 5,991 KB and 68,040 KB of garbage. Nothing in KindPackPlan.cs or Core changed |
| U2 windows for nearly empty chunks | **open** | 23,202 B per entity against 3,976 on main, same as before |
| U3 long timelines, few entities | **open** | 10 / 30 / 100 entities still slower than main (24 / 33 / 66 us -> 145 / 205 / 232 us on a busy machine) |
| U4 only hand-written `Fused` systems | **open** | the generator's condition is unchanged |
| U5 busy pulse lists | **fixed** (c35a1dd) | `KindPulseLane.Keep`; `BusyPulseListsKeepTheirRoom` passes |
| U6 the eight cases | **fixed** (3a965e4 and the commits before it) | each has a test in DenseOracleTests or ParamsTests and passes; the seven scenes I had shrunk (2046, 2054, 2141, 2146, 2172, 2192, 2194) are now right |
| U7 reads past the tables with `TimelineClock` | see below | the scene is right, with a bounds check in `Straight` and with every native block between unreadable pages |
| U8 2 blocks leaked per world | **open** | 88, 176, 264 ... bytes after each world |
| U9 CHANGELOG placeholder, KINDS.md "when the library loads" | **open** | CHANGELOG.md:17 still ends in `NUMBERS`; KINDS.md:183 |

**U7, more:** the three cases of the second round are now taken care of in KindTick.cs (`Encode`, `Unpack`): the row leaves its block before the exact step. Scene 2046 is right with the bounds check and with guard pages.

**Random runs at 227b2c1** (packed against exact, one core): 1,264 new scenes, 255,965 steps, 16.9 million row steps (6.49 million packed), 1,181 restores, with the authors' known case classes switched off: 0 differences, 0 B of garbage. One known class switched on at a time (45 to 70 scenes each): 3 scenes differ on the branch (1 with `Prefab`, seed 900020; 2 with `shippend`, which also differ on main), against 9 to 24 scenes per class on main. The branch is far closer to the exact path than main.

### New findings

**U10. Low to medium. A packed row that becomes a `Prefab` between tick and kinds loses its pulse** (new; main is right). Scene 5069, step 11, row 103: stamina 0xFFFFFF01 packed, 0xFFFFFF06 exact and on main. Seed 900020 with `tag2mid` on is the same class. `Prefab` on a live playing row is rare.

**U11. Low to medium. Restoring a snapshot when entities were made or moved to another world since gives a packed row one pulse or one tick too many** (new; main is right). Scene 5189: `Load` between tick and kinds, health 800F4241 against 800F4240. Scene 5235: worlds exchanged entities, then `Load`: row 15 one tick ahead (0x226 against 0x225). Scene 5555: a row with `TimelineClock` moved, then `Load`: tick 0 packed, 13 exact, in a 13-tick loop (which one is right is not clear). Scene 5355 still differs, on main too.

**U12. Old, also on main, a crash. An entity with `TimelineClock` copied to another world whose clock runs backward reads outside the tables** on its next step (`KindRules.ApplyEventsFiltered` through `KindTickJob.TickLazy`). Scene c700187 (3 steps, one row). Not a regression.

The scenes are in tools/unity/scene-*.txt. The numbering below replaces this one.

## Recheck at 01a5186 (22 Dec 08:42Z, the newest head; afcd28d and 4283865 came in while the round above ran)

Rebuilt in the stand-in with the pin's generator; 204 of 204 pure tests pass.

| Finding | Status at 01a5186 | Evidence |
| --- | --- | --- |
| U1 | **fixed with worker threads, partly without** (afcd28d) | garbage 6.3 / 72.7 / 68 MB -> 0 to 4 KB. The build is a job and rows take the exact path meanwhile; CI with 11 workers: second step 3.4 -> 2.2 ms (10k x 40), 0.9 -> 0.4 (20k x 2). Without workers (WebGL) it still runs in one step: stand-in 25 + 33 ms and 78 ms after the first reverse, CI with 0 workers 2.0 -> 6.4 ms (20k x 2), 10.9 -> 14.0 (10k x 40) |
| U2 | **fixed** (4283865) | one entity per chunk, 20 playbacks: 23,070 -> 3,253 B per entity, main 3,976. With 2 playbacks the step is still 1.2 times main's (3.6 -> 4.3 ms for 2,000 such entities) |
| U3 | **fixed** (4283865) | 10 / 30 / 100 / 1,000 entities: main 24 / 32 / 64 / 617 us, now 27 / 34 / 66 / 517 us (was 142 / 205 / 237) |
| U4 | **partly**: still only `TimelineJobs.Fused`, now said in KINDS.md and with warning TLUNITY9110 when one system keeps the set away | read |
| U5, U6, U7 | **fixed** | the seven U6 scenes and scene 2046 right, no read past the tables with the bounds check |
| U8 | **fixed** | 0 bytes, 0 blocks left after each of 6 worlds |
| U9 | **partly** | KINDS.md is right now; CHANGELOG.md:17 still ends in `NUMBERS` |

### New findings at 01a5186 (final numbering; every scene is in tools/unity/)

**U10. Medium. A packed row loses that tick's pulse when it becomes `Disabled` or `Prefab` between the tick and the kinds.** One entity, 3 steps (scene-disabled-1700641): health 0xF423E packed, 0xF423D exact; main has it too. scene-disabled-1500030 and 5069 (`Prefab`) are right on main, wrong here.

**U11. Medium. Restoring a snapshot loses or adds one tick or pulse for a row that gained or lost `TimelineClock` since the snapshot was taken.** One entity, 4 steps: snapshot, add the clock, step, restore. scene-clock-load-1600435 is also wrong on main; scene-clock-load-1200012 (restore between the tick and the kinds) only here. Same for entities made or moved between worlds since: 5189, 5235 (right on main).

**U12. High when it happens, old. Rows with `TimelineClock` can end up with a tick past the timeline's end; the exact path then reads outside its tables** (`TickLazy` or `TickSlotCore` -> `ApplyEventsFiltered`): wrong pulses or a crash. Two ways in: taking `TimelineClock` off by hand leaves the stored `tick - clock` as if it were the real tick (scene-clock-removed-1300001: tick 12 of an 11-tick loop, both arms, crash on the next backward step; KINDS.md only says how to leave through `TimelineGlide` or `TimelineHorizon`), and copying such an entity to another world (scene-clock-copied-700187, crashes on main too). 01a5186 leaves impossible ticks alone for packed rows, not in the lazy or exact path.

**U13. High, in between, fixed.** afcd28d did not compile with Burst (BC1007 in Core/KindScore.cs, 46 errors) and its EditMode run crashed; its benchmark ran all the same with that error in the log. Fixed in 4283865, and the benchmark now stops on a Burst error.

### Random runs

- 227b2c1: 1,264 scenes, 16.9 million row steps, 1,181 restores: 0 differences, 0 B garbage.
- 01a5186, with bounds checks, normal scenes: 1,394 scenes, 19.9 million row steps (7.4 million packed), 1,487 restores, 150 s: 0 reads past the packed tables, 4 differences, all U10 with `Disabled`, all also on main.
- 01a5186, with bounds checks and many component changes (clock, horizon, params, `Disabled`, worlds): 695 scenes, 15.6 million row steps, 100 s: 0 reads past the packed tables, 16 differences (the 8 I shrunk are U11 and U12). All 16 seeds differ on main as well, and main crashes in the same run.

### CI

- com.tl.unity run 51010120283, 01a5186: success. EditMode 357 of 358 and 380 of 381 (1 skipped each), PlayMode 250 of 250, 0 failed, 0 Burst errors.
- Newest finished benchmark: run 51005229939, afcd28d (the commit with the Burst error above, base still aa8899a, 2 rounds, 11 workers, 0 B in warm steps):

| Shape | ms old -> new | Ratio | Memory per row | Second step ms |
| --- | --- | --- | --- | --- |
| 10k x 40 | 0.673 -> 0.085 | 7.9x | -24% | 3.4 -> 2.2 |
| 50k x 100 | 6.31 -> 0.204 | 31x | -34% | 30 -> 17 |
| 1M x 2 | 6.98 -> 2.08 | 3.3x | -4% | 18 -> 21 |
| 1M x 4 | 9.73 -> 2.17 | 4.5x | -8% | 26 -> 21 |
| 20k x 2 | 0.155 -> 0.100 | 1.5x | -16% | 0.9 -> 0.4 |
| 20k x 4 | 0.229 -> 0.098 | 2.3x | -15% | 1.0 -> 0.6 |

- The run for 01a5186 (51010120260) measures against main 06a87de and times the first reversed start; it was still going at 08:42Z. Still not measured: 1M x 1, random starts, starts and stops during play.

### Pin

external/tl-kinds = e791b409: one commit on top of 7579d487. 7579d487 is on the core branch claude/project-thread-j9i7md; e791b409 (the Burst fix in KindScore.cs) is on tl's claude/project-thread-jxyhct and claude/tl-rewind-buffer-d09kbm, not on the core branch. The core branch must take it, or the next move of the pin brings the Burst error back. tl.unity main is merged in.

### 68c382a (pushed 08:42Z, checked at once)

206 of 206 pure tests. **U10 is fixed** (c0e8bf5): 1700641, 1500030 and 5069 are right. **U11 and U12 are still open**: every scene above gives the same wrong result or crash. The seven U6 scenes and 2046 stay right. 785 normal scenes, 11.6 million row steps, 771 restores: 0 differences. Its CI and benchmark were queued; the benchmark for 01a5186 was cancelled, so afcd28d's table is the newest. CHANGELOG.md:17 still ends in `NUMBERS`.
The pin is now tl e8752bb8, a merge on tl's claude/project-thread-jxyhct, not on the core branch: it adds e791b409 (the Burst fix), which the core branch must take.

## Recheck at d1f2ea2 (reviewer, 22 Dec 09:22Z)

In the stand-in, same tools. **U12 is fixed:** scene-clock-copied-700187 no longer crashes and scene-clock-removed-1300001 is right, both equal to the exact path. U6, U7 and U10 scenes stay right. Random scenes: 248 seeds, 4.0 million row steps (1.55 million packed), 189 restores, 0 differences, 0 B garbage.

**U11 stays, and I agree with the Unity thread's reading for the small scene:** in scene-clock-load-1200012 the snapshot holds tick 0; after `Load` the packed row has 0 and the exact row 1. So the packed row is right there and main is the one that is off. It needs a restore of a snapshot taken before the row got its `TimelineClock`, or before it was made or moved. Worth a line in KINDS.md: a rollback game whose clients pack at different moments could differ in exactly this case.
