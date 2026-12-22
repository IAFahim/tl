# Review: kernels, packed layout and its builder

Commits reviewed: tl 7efbded, then the core head e95891e and the newest features commit fa53cba, against 3463954. Most serious first; added to as things are confirmed.
Repro sources and how to run them: `tools/kernels/`.

## K1. Crash (critical): the vector table lookup reads up to 3.6 MB past the value table

- **Still there on e95891e and fa53cba** (same programs, same numbers).

- **Where:** `src/Tl.Core/PackKernels.cs:425-436` (`Look(lane, table, size, to)`), called from `KindPack.Lane` (`KindPack.cs:269`) by the generated vector loop (`SystemEmitter.cs:417`). The bad index comes from `KindStore.Pack.cs:557-569`.
- **What goes wrong:** when a chunk's window is rebuilt (`whole`), `KindStore.Look` fills the `stackalloc` rows of the packed entities only, then `TurnAll` copies all 64 rows into the window. The module has `SkipLocalsInit`, so an entity that is not packed gets whatever was on the stack. For Max, Min, Or and Pick kinds that 16-bit value is an index, and the vector path looks up all 64 lanes without a row mask: it reads `table + index * size`, index up to 65,535 and size up to 64 bytes. (`Window` is also allocated without clearing, `KindStore.Pack.cs:530`, so records written with `Turn` have the same problem.)
- **When:** at least 12 playbacks per packed entity, more than 7 packed and not all 64 entities of a chunk packed, and a Max/Min/Or/Pick kind whose `Apply` is vectorizable (`stats.Top = total`). Every instruction set, also `EnableAVX2=0`.
- **Seen:** unmodified engine and generator, 64 entities, 40 of them with 14 playbacks, a Pick kind with a 56-byte value. The indices in the window point 3,669,964 bytes into a 7,168-byte table on every run. If the caller's stack was used before the tick (an ordinary method that fills a `stackalloc`), the process dies with an access violation in `PackKernels.Look` in 15 of 36 runs. With the table placed in front of unreadable pages it dies every time.
- **Reproduce:** `Systems.dll look dirty` (natural, repeat a few times), `look guard` (always), `look clean` (prints the distance).
- **Fix:** clear the 16 KB of rows for entities outside `rows` in `Look` (or zero their field 3 in `TurnAll`), and clear `Window` when it is allocated.

## K2. Wrong totals (high): float sums are treated as exact because the joined value is, not its parts

- **Still there on e95891e and fa53cba** (same programs, same numbers).

- **Where:** `src/Tl.Core/KindPackBuild.cs:221-232` (`Whole` is asked about the joined value; `many` and `spans[kind].Mixed` are only looked at when it says no).
- **What goes wrong:** for a kind that adds floats in slot order (`[TimelineKind]` with `total += next`, no `Combine =`), a tick where one timeline has two or more clips of that kind is stored as one joined value. If that joined value happens to be a multiple of 1/2^n, the field is packed as an exact integer although the parts are not, so the order of additions is lost. The per-slot rules, and today's engine, add the parts one by one.
- **Seen:** timeline A holds two clips, 100000000 and -100000000 (joined 0); timeline B holds 1.5. Entity plays B then A: per-slot rules give 0, packed gives 1.5. With 0.3, -0.2 and 0.4 (joined 0.5) next to 1.5: per-slot 1.9999999, packed 2. The result depends on whether the entity happens to be packed, so it can change between machines that packed differently. Pulses with several values on one tick have the same gap (`many`).
- **Reproduce:** `Systems.dll rise`; builder level: `Kinds.dll packs 1 30 fades`.
- **Fix:** `if (many || !l.Pulses && spans[kind].Mixed)` must refuse the integer form too, unless every single value passes `Whole` with the same shift and the partial sums stay under 2^24.

## K3. Memory of the caller overwritten (high): vector load/store of a field that is not 4-byte aligned in its struct

- **Still there on e95891e and fa53cba** (same programs, same numbers).

- **Where:** `src/Tl.Core/PackKernels.cs:465-497` (`KindSimd.Load`/`Store` use `at / 4`, and for 8-byte rows only `at == 0`), emitted by `SystemEmitter.cs:425-429`; `LaneBody.cs:67-90` never looks at `StructLayout`.
- **What goes wrong:** for a column struct with `Pack = 1` or `2` (or `FieldOffset`) whose int/uint/float field sits at an offset that is not a multiple of 4, the loop reads and writes the wrong four bytes: the field gets a wrong value and its neighbours are overwritten.
- **Seen:** `[StructLayout(Sequential, Pack = 1)] struct Tight { byte Before; int Sum; byte A, B, C; }` with `tight.Sum += total` (total 1), after two steps: per-slot rules `00 02000000 000000`, packed `00 01000001 000000`; with AVX2 off `01 01000000 000000`. All 64 entities, every step.
- **Reproduce:** `Systems.dll tight`; kernel level: `Kinds.dll simd`.
- **Fix:** in the generated guard also require `__p{r} % 4 == 0` for every column field (next to the existing `sizeof(...) % 4 == 0`).

## K4. Cost (high): every step rewrites a table as long as every timeline that was ever played

- **Still there on e95891e and fa53cba** (same programs, same numbers).

- **Where:** `src/Tl.Core/KindPack.cs:218-230` (`Spread`), driven by `Used`, which is set in `Use` (`:178-186`) and never cleared until the pack is rebuilt.
- **What goes wrong:** each step writes `duration * (4 + 2 * Words + 4 * Floats)` bytes for every timeline and direction in use, no matter how many entities play it. So the step costs the length of the library that has been touched, not the number of playbacks, and a timeline that finished an hour ago is still rewritten every step.
- **Seen (counts, two small kinds, 1 word):** one entity on one 60,000-tick timeline: 360,000 bytes a step. 200 entities on 200 timelines of 3,600 ticks (a minute at 60 Hz): 4,320,000 bytes a step. 1,000 entities on 1,000 timelines of 600 ticks: 3,600,000 bytes a step. With all 8 words in use the middle case is 14,400,000. In all three shapes the packed step was slower than today's engine and than its own per-slot rules.
- **Reproduce:** `Systems.dll cost 60000 1`, `cost 3600 200`, `cost 600 1000` (prints the bytes; `KERN_TIMES=1` prints times for your own use).
- **Break-even (e95891e, fa53cba):** bytes written per step = (sum of the lengths of all timelines and directions ever played) x (4 + 2 x words + 4 x float lanes), the same amount is read. A calm playback on the per-slot rules rewrites 8 bytes. So in bytes the rewrite pays from (4 + 2W + 4F) / 8 playbacks per rewritten tick: 0.75 for one word, 2.5 for eight words. Judged by which path steps faster on this machine (100 timelines of 3,600 ticks, one word, two kinds; no times quoted), the packed step loses to the per-slot rules at 0.003 playbacks per rewritten tick and wins from about 0.01 to 0.03. A rule like "spread a timeline and direction only while it holds more than duration / 32 playbacks, read the others straight from `Spans`" keeps every shape on the right side. Checked shapes: 1 on 60,000 ticks is 0.00002, 200 on 720,000 is 0.0003, 1,000 on 600,000 is 0.0017, all losing; KindShape 10k x 40 is above 10.
- **Fix:** only spread a timeline when enough playbacks use it (count seats per timeline and direction, drop at 0), and leave sparse ones to `Spans[Where]` computed per playback; or keep `Where`/`Frame` for windowed chunks out of the per-step path.

## K5. Cost (medium): the pack build re-encodes every kind once per kind that does not fit, inside `Tick`

- **Where:** `src/Tl.Core/KindPackBuild.cs:66-96` (`Build`): when `Place` needs more than 8 words, one kind is moved to the lists, everything is dropped and every kind is encoded again over every tick of the library.
- **What goes wrong:** the work is (kinds that do not fit) x (all kinds) x (all ticks x 2). It runs on the game thread in the step after a system, listener or list registered, and again at the first reverse in a world.
- **Seen (counts, Max kinds with up to 1,000 distinct values):** 8 kinds: 1 round. 16 kinds: 9 rounds. 32 kinds: 25 rounds. 48 kinds: 73 rounds. Each round walks the whole library for every kind; at 100 timelines of 600 ticks this already is a hitch of several frames.
- **Reproduce:** `Kinds.dll size 32 100 600 1000`.
- **Fix:** keep each kind's plans between rounds and only re-plan the kind that moved, or work out from the plans' widths how many kinds must move and move them together.

## K6. Crash (critical): workers read the table of sped-up playbacks while another worker moves it

- **Where:** `src/Tl.Core/KindAdopt.cs` `Seats` (`SamplesOf(entity)`, `CrossingsOf(entity)`), `Adopt` (the `Depth(CrossingsOf(...))` line) and `Deepen`, called from `Repack` on worker threads. They read `_crossings` (a `SparseRows`) without the lock. `Quiet.ReserveCrossings` and `Sampled` write it under the lock and, when it is full, allocate a bigger one and free the old one (`SparseRows.GetOrAdd`). So the lock protects writers from each other, not the readers.
- **What goes wrong:** a worker that adopts any entity while another worker's entity gets its first speed other than 1x can read freed memory. It is new: in today's engine the tick rules for sped-up playbacks run on one thread.
- **Seen:** 80,000 entities, 4 workers; one half gets a speed of 2.5x on the same step, the other half is seeked every step. The process dies in `KindStore.Seats` in 4 of 11 runs (e95891e); fa53cba has the same lines. The same script on one thread never fails.
- **Reproduce:** `Systems.dll race 80000 4 12`, a few times.
- **Fix:** read through the lock while `_shared` is set, or count the rated entities before the workers start and grow the table once, on the main thread.

## K7. Which kind falls back to lists is decided by leftover stack memory (medium, new in fa53cba)

- **Where:** `src/Tl.Core/KindPackBuild.cs` `Heaviest`: `var cost = stackalloc int[64];` is only ever added to. The module has `SkipLocalsInit`, so it starts as whatever was on the stack.
- **What goes wrong:** when a library needs more than 8 words, the kind that moves to the slower lists is not "the one that costs most" but a random one, and another one on the next run. Together with K2 the values can then differ from run to run too, because a float kind adds up differently packed and listed.
- **Seen:** the same 60 libraries, seed 21, three runs: 265, 253 and 267 kinds packed, 110, 122 and 108 listed. e95891e gives 260 and 115 every time.
- **Reproduce:** `Kinds.dll packs 21 60` a few times, look at the "kinds packed" line.
- **Fix:** `new Span<int>(cost, 64).Clear();`

## K8. More than 256 clips of one kind on one tick lose their entity-bound values without a word (low)

- **Where:** `src/Tl.Core/KindPackBuild.cs` `Cue` ignores the `false` that `List(kind, 2)` returns at `KindLists.cs` `if (count == 256) return false;`. The half-filled list stays in the pack, so every timeline and tick after that point looks as if it had no clip.
- **Seen (builder level):** 3 timelines, one tick with 257 clips of a kind whose clips have bindable fields: 19 of 24 ticks with clips come back empty; with 256 none.
- **Reproduce:** `Kinds.dll cues`.
- **Fix:** return the result of `List`, so the kind is left to the per-slot rules.

## K9. Small leak when a game's clip code throws while its value lists are built (low)

- **Where:** `src/Tl.Core/KindScore.cs`, the second `KindPulseValues.Build` (the one over `KindScore`), called by `KindStore.List`, which catches everything. The first `Build` frees its blocks before it rethrows, this one has no `try`, so `Start` (4 x (2 x cells + 1) bytes) is lost once per kind and per store, again after every reload.
- Proven from the source, not measured. Swallowing the exception itself is harmless: the kind just stays on the per-slot rules, and a clip that throws only for a tick that never plays must not stop the game.
- **Fix:** the same `try/catch` as in the first `Build`.

## What was covered (e95891e and fa53cba)

- Kernels against plain loops with guard pages on both sides, and 1,900 states of random packs (1 to 256 slots, up to 24 kinds, all field types, extreme values, 65,534-tick timelines, 4-byte cells, both world directions, reversed playbacks, clocks near both ends of `long`): no difference in any of the four instruction-set runs, apart from K3.
- 65,535-tick timelines and longer never enter the pack; the due clock cannot wrap past 65,535.
- The authors' stress game with every native block against unreadable pages: on a scratch copy with B4 (review-behaviour.md), K1 and K7 fixed, 236 scripts, narrow and wide cells, all instruction sets, both sides: no bad access, no difference, no leaked or twice-freed block. Without the B4 fix it dies within a few scripts on both commits.
- 5,000 entities, random requests, 8 and 3 workers against one thread and against the per-slot rules: equal.
- ARM64 (read, not run): `Vector128` accelerated, `Vector256` not, so it runs the branches of the `EnableAVX2=0` run: `Ahead`, `Gather`, `Marks`, `Equal`, `Line`, `Look` as two 128-bit halves, `Ramp`, `TurnAll`, `Sum` as plain loops. No BMI2, `Pext` or `Pdep` anywhere. The generated `KindSimd` loops have no hardware check, so ARM runs them as emulated 256-bit vectors: right values, speed unknown.
- netstandard2.1 compiles the plain loops, the same maths as the scalar run.
- Not checked: a real ARM machine, Windows' allocator, running out of memory, two systems of one world on two threads at once.
- Rerun everything: `tools/kernels/all.sh <tl tree>` (4 to 6 minutes).

