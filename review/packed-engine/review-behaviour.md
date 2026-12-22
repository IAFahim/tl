# Behaviour differences, old engine against new (differential harness)

Compared: tl main 3463954 against the features branch at 7efbded3. One game source of my own is compiled against each tree; both play the same script in one process and every written column byte, event, slot, playing bit and counter is compared after every system run. Sources: `tools/diff/` (see its README).
Each item: commit, script, old value, new value, the line I believe is at fault. "Trial fix" means I tried it in a scratch copy and the difference went away; the owners decide the real fix.

## 1. Game pulses and `Idle` are lost for every packed entity when the library feeds no packable kind (7efbded3)
- `src/Tl.Core/KindStore.Pack.cs:80` `PackRecord` is 0 when the pack has no words and no float lanes (`KindPackBuild.cs:539`), although kinds are live and entities are packed. The generated `Packed_i` then returns at `if (__size == 0) return !__any;`, and `Kind_i` leaves the packed rows out, so nobody delivers what is waiting in the kind's rows and nobody calls `Idle`.
- Script (repro `faults/busy-11.json`): a library whose timelines feed only kinds of another system, 63 entities, one entity playing. `Start(56, t); pulses.To(56, 3); Tick; run the system`. Old: the pulse is applied (`Small` = 3). New: `Small` = 0, and the entry stays in the row (it comes out later, when the entity stops being packed).
- Effect in a game: `DamageKind.Pulses(kinds).To(entity, 5)` does nothing while the target plays any animation-only timeline, if no timeline in the library feeds a kind the pack can hold.
- Trial fix: never report a zero record while a kind is live (I used `Math.Max(64, Record)`); the difference is gone.

## 2. `Idle` is never called for a packed entity that has clip values bound to it (7efbded3)
- `src/Tl.Gen.CSharp/SystemEmitter.cs:933`, `EmitIdle`: `__kb &= ~__pk[__kw]` leaves out every packed row. `Packed_i` leaves out the bound rows (`__rows &= ~__ph->Words`), so a packed row with a parameter layout gets its `Idle` from nobody. The per-row walk above already has the right mask (`__pk & ~__ph->Words` when the kind is fed by params).
- Script: kind `BentLast` (last wins, has `Idle => b.Last--`), fed by a clip with bindable fields. `Start(0, t)` where t feeds other kinds only; `Tick`; `SetLayout(0, 2)`; run the system. Old: `Last` = -2 (Idle ran). New: -1 (Idle did not run). Also with t feeding the kind and its clip not active at the tick.
- Effect in a game: an `Idle` or `While<T>` column stays "on" for ever on every entity that has a parameter layout.
- Trial fix: same mask as the walk; the difference is gone.

## 3. A pulse is delivered again when a system runs twice in one tick and the playback is faster than 1x (7efbded3)
- `SystemEmitter.cs`, `EmitKind`, the loop over `side`: `if (__level != 0 || (__g1 >> __bit & 1) != 0)`. Level 0 is masked by `PulseRows` (consumed, limit, enabled at the tick), levels 1 and up are not, so pulses of the second and later ticks a playback crosses in the step are delivered on every run. Kinds hit: pulse kinds that are not packed themselves: custom `Combine`, `Each` with an Apply that is not a plain `+=`, grouped kinds.
- Script (`faults/rated-double-run.json`): 1-tick looping timeline, clip [0,1) with an End pulse into `total = total * 7 - next`. `Start; Tick; SetSpeed 40/16; Tick; Run; Run`. Old: the second `Run` adds nothing (-549). New: -7140, one pulse too many.
- The same unmasked read also ignores the kind being disabled at the tick, and a system that ran for the first n entities only.
- Trial fix: ask `PulseRows` for the entity when `__level != 0`; the difference is gone.

## 4. Reads in front of a buffer when a sped-up one-shot ends (7efbded3): crash on Windows' allocator, silent luck on Linux
- `src/Tl.Core/KindAdopt.cs`, `Seats`, the loop over `copies`: `Seat(copy.Timeline, ...)` with `copy.Timeline == 0`. `KindRules.TickRatedFrom` records a copy after every sub-step, also after the one that removed the slot (`*s = default`), so a playback faster than 1x that reaches its end leaves a copy with timeline 0. `Seat` then reads `Duration[-1]`, and when that is not 0 also `CalmAt[-1]` and `Edges[...]` at a garbage place. `Deepen` (`CellOf(copy.Timeline - 1, ...)`) and `Crossed` (`PulseCell(at.Timeline - 1, ...)`) take the same copies without a check.
- glibc keeps the upper half of the chunk size there, which is 0, so Linux takes the "cannot pack" exit by luck. Windows' aligned allocator keeps the original pointer there, so the value is not 0 and the reads go on.
- Seen: with every native block of tl between unreadable pages (`guard.sh`) the process dies in `KindPack.EdgeOf` from `Seat`, `Seats`, `Adopt`. Repro `faults/crash-calm-10.json`; a check put into a scratch copy says `seat timeline 0 tick 0 flags None rated True`.
- Fix: skip copies with timeline 0 in `Seats`, `Deepen` and `Crossed`.

`faults/crash-skips-1000000.json` under `guard.sh` is K1 of review-kernels.md, reached with ordinary random play.

## 5. Medium. A tick's pulses are lost when the first parameter layout is set between the tick and the system (e95891e, also 7efbded3)
- An entity is packed and a pulse fires in this tick; its kind belongs to a clip with bindable fields. The game then calls `SetLayout` for that entity (the first one in the world, so `Params.Bound` was 0 at the tick) and runs the system. The packed walk leaves the entity out because it is bound now (`__rows &= ~__ph->Words`), and the explicit walk has nothing for it, because at the tick the pulse stayed in the packed totals. `BuildPack` notices `_packBound != Bound` only in the next tick.
- Script (`faults/layout-after-tick.json`): 1 entity, one 1-tick timeline with a start pulse of 8. `Start; Tick; SetLayout(0, 2)` (a layout that does not even bind the pulse's field); run. Old: `Ring` = 8. New: 0, and it never comes later. Also `faults/more/busy-5000004.json`, `faults/more/flips-5000009.json`.
- Fix idea: hand owed pulses over (`Owe`) when a system starts and `_packBound != Bound`, on the serial side, before the workers start.

## 6. Not new, today's engine has it too: with workers, kinds of one entity run out of order and race when the store was made with a reach mask
- `KindStore(world, players, names, reach)` gives a kind fewer rows than there are entities. The generated worker range (`__firstWord`, `__endWord`) then means entity words for one kind and row words for the next, so two workers can handle the same entity at once, for different kinds that write the same component.
- Seen on main 3463954 alone: the same script played twice by the old engine gives different values in 4 of 40 runs (`faults/old-engine/reloads-1500004.json`, 200 entities, 4 workers, `Bent.Last` 2245 or 5588). Without workers it is always 5588.
- So it is no reason to hold the merge, but it deserves its own issue. The harness leaves workers out where a reach mask is used (`DIFF_KNOWN=1` puts them back).

## 7. Low. A pulse that waits because its system was skipped takes the bound value if the first layout is set in between (e95891e)
- Old: a pulse that fired before `SetLayout` keeps the clip's own value. New: `Owe` runs in the next tick and asks `Bounds(entity)` then (`KindAdopt.cs`, `Crossed`: `cold = samples != 0 || Bounds(entity)`), so the pulse becomes an entry that is evaluated with the layout set after it fired.
- Script (`faults/layout-pending-pulse.json`): 1 entity, looping timeline with a start pulse of -3 at tick 29. The pulse fires, the system does not run, `SetLayout(0, 3)`, `Tick`, run. Old: `Ring` = -3. New: 0. Only for the first layout in the world; later ones are the same as before.
- Fix idea: the same hand-over as for 5, done when the first layout is set or before the bound state is read.
