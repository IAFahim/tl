# Tl kinds in Unity (`com.tl.unity`)

How game-defined per-step work runs on the Unity host: the kind model, the step order, sizing, the Kind Report and presentation events.
Authoring (Timeline window, director, clips) is in [USING-ECS.md](USING-ECS.md) and [UNITY-TIMELINE.md](UNITY-TIMELINE.md).

## Kind model

A kind is a value type plus a `Combine` rule (or `Each`) plus an `Apply`
method. A clip feeds a kind through a `[Feeds]` method evaluated every step
while the clip is active; a `[Pulse]` method fires a one-step value at clip
start, clip end, or a marker. Game code sends one-step values through
`<Kind>Kind.Pulses(writer).To(entity, value)`. One step back undoes exactly what the last step played, tick zero included.

The test game (`Tests/Kinds/Game`) defines:

| Kind | Value | Combine | Apply target | Fed / pulsed by |
|---|---|---|---|---|
| Locomotion | `Speed` (`Value`, `Priority`) | highest priority wins | `Motion.X` | `Walk.Evaluate` (reads `WalkStat`, `Target`, `AnchorLookup`) |
| Lift | `float` | sum | `Motion.Y` | `Jump` fold + `Evaluate` (reads `JumpPower`) |
| Damage | `int` | sum | `Health` | `Hit` start pulse; game code via `DamageKind.Pulses(writer).To` |
| StatChange | `int` | each applied once | `Stamina` | `ChangeStat` start pulse, `Steps` marker pulse |

`Locomotion` shows overriding by priority (a faster high-priority entry
shadows the walk until its clip ends). `Lift` shows stacking (jump plus two
potion hops sum into one value per step). `Damage` shows game-code pulses
summed with timeline hit pulses into one `Health` write per step. `StatChange`
shows `Each` mode: every pulse applies exactly once, in a fixed merge order.
`Whistle` raises a `Cue` presentation event (see Presentation events).

A kind is named by its type name (`Damage`). New code writes `[TlKind]`; the test game keeps the older `[TimelineKind]` and
`[TimelineSystem]` spelling, which still works.

Explicit Unity systems can share an ECS component by declaring the same `[TlState]` type in their span columns. Each column's span type defines whether the system reads or writes the component.

## Precombined spans (`Associative = true`)

A kind that declares `Associative = true` on `[TimelineKind]`/`[TlKind]`, or names its rule (`Combine = KindCombine.Sum`, `Max`, `Min`, `Or` or `Pick`), reads one precombined value per playback slot instead of evaluating every live span, when every `[Feeds]` method of the kind in that system takes only the frame and its own fold results and none reads `Synthetic` or `Interrupted` (the same rules as tl, IAFahim/tl#655; `TLGEN115` is an info diagnostic naming why an opted-in kind keeps the per-span walk). Move per-entity inputs into `Apply`.

- The generated `TimelineJobs.<System>.Schedule` builds each precombined table on the main thread the first time it runs after a library is published (`KindIndex.SpanValues`, `UnsafeUtility` memory, so it runs under Burst); `KindIndex.Dispose` frees it with the library. When a system owns multiple consecutive precombined kinds with no `Group`, `Idle`, or context bindings, they fuse into one shared table (`KindValues`) and walk each entity's playbacks once per step with word-level `Active` mask updates (up to 10 kinds per table).
- `PrecombinedPulses` kinds (`Accepts = KindEntries.Pulses` with no `Group` and no `Idle`, fed only by clip start and end pulses that read the frame and folds) also build a precombined pulse table (`KindIndex.PulseValues`) once per library and route unpaused 1x stepping pulses into per-thread hit lanes (`KindPulseLane`). When no structural change occurs (`EntityManager.GetComponentOrderVersion<Playback>()`), `PulseJob` applies them in parallel straight to the chunk and `FinishJob` spills hits for enabled rows with missing columns back to `<Kind>Entry` buffers, allowing chunks with no active rows to skip `<Kind>Entry` buffers. A buffered game pulse stays active while its entity is disabled and is read on its first eligible consumer update. Both `Precombined` and `PrecombinedPulses` kinds default to `[InternalBufferCapacity(0)]` when not pinned by `Inline` in the kind attribute or a `KindCapacity` constant, which fits more entities in a chunk, while `KindIndex.WorkerCache` caches per-thread archetype metadata inside `KindTickJob`.
- `Tests/KindsPure` runs tl's `benchmarks/KindShape` pure domain: `PureHashTests` checks that both opted-in kinds read precombined tables and that the state hash equals the .NET host's for the same library and script. `KindPure.PureShapeBench.RunBatch` (`-pureRows`, `-pureActive`, `-pureRuns`, `-pureLog`) times it; `-define:TL_BASELINE` in a `csc.rsp` next to `Tl.Unity.KindsPure.asmdef` drops the opt-in for the per-span arm.
- On the exact path a kind that accepts only pulses does not walk playback slots. On a packed row it walks them at most on a tick where one of its pulses fires.

## Step order

Each step runs `TimelineKindTickSystem` first, then the kind loops inside each
system (`Movement` runs Locomotion, Lift, StatChange; `Vitals` runs Damage):

1. `Tick`: apply start/stop requests, advance playback ticks, append pulse
   entries (clip start, clip end, marker, synthetic and interrupted pulses),
   merge queued game pulses in a deterministic order, handle
   end/next/hold/finish, write each row's rated copy count
   (`TimelinePlaying.Copies`), maintain the `Active`/`Enabled` row state.
2. Kind loops: one loop per kind per chunk. A row's live spans are not stored
   on the row: the loop walks its playback slots (a rated playback's
   per-crossing copies by substep) and evaluates the spans that
   `KindIndex.Score` lists for each slot's (timeline, tick), then the pulses and
   ready values in that kind's entry buffer. A kind's `Active` bit means "lists
   spans or holds entries"; rows are visited when `Active` or playing and
   `Enabled`. Rows whose kind row is disabled contribute nothing but keep their
   entries.
3. `Apply`: each kind writes its owner's data (`Motion`, `Health`, `Stamina`).

Every Tl system on the step path (`TimelineRequestSystem`,
`TimelineAdvanceSystem`, `TimelineKindTickSystem`, `TimelineEventSystem`) is a
Burst `ISystem`. Everything a step needs is in unmanaged singletons:
`TimelineLibrary` (`View`, the `KindIndex` in `Kinds`, and `Generation`, which
changes on a hot reload) and `TimelineStep` (`Forward`, the step direction;
set it with `SystemAPI.SetSingleton`). Your kind systems run after the Tick,
also as Burst `ISystem`s:

```csharp
[BurstCompile]
[UpdateInGroup(typeof(TimelineSimulationGroup))]
[UpdateAfter(typeof(TimelineKindTickSystem))]
public partial struct VitalsSystem : ISystem
{
    TimelineJobs.Vitals _jobs;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<TimelineLibrary>();
        state.RequireForUpdate<TimelineStep>();
        _jobs = TimelineJobs.Vitals.Create(ref state);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var library = SystemAPI.GetSingleton<TimelineLibrary>();
        var step = SystemAPI.GetSingleton<TimelineStep>();
        state.Dependency = _jobs.Schedule(ref state, library.View, library.Kinds, step.Forward, state.Dependency);
    }
}
```

`Tests/Kinds/Harness/KindWorld.cs` has the full `Movement` and `Vitals` pair.

When the library has kinds, the kind Tick steps every entity that has
`Playback`, `TimelineRequest` and `TimelinePlaying`, and
`TimelineRequestSystem` and `TimelineAdvanceSystem` do nothing. They step a
library without kinds. The director
baker adds `TimelinePlaying` (disabled); the Tick enables it when it applies a
request. With `[TlKind]` you do not write these systems: the generator writes
one Burst `TlKindSystem<...>` per assembly for every kind whose `Apply` writes
your own `IComponentData`.

Send game pulses before the step; they merge during that step's Tick. Take
the `TimelineKindTick` singleton (`SystemAPI.GetSingleton<TimelineKindTick>()`,
it lives on the Tick system's entity), call `BeginPulses(n)`, write with
`DamageKind.Pulses(sender.Writer).To(target, value)` (from Burst code or a
job; pass the job's handle to `AddPulseWriter`). Pulses to an entity without
the kind are counted in `DroppedPulses` and dropped. Starts that can't run are
dropped and counted in `DroppedStarts`: an id the library does not have, a
timeline that feeds a kind no system runs, or an entity that already plays 256
timelines. Both counters are on `TimelineKindTick`; reading either completes
the Tick's last jobs first, so read them on the main thread.
A dropped start changes nothing on the entity: a playback on the same channel
keeps playing. The plain .NET host does the same (`DamageKind.Pulses(kinds)`
is generated there too; `PlaybackTable.DroppedStarts` counts dropped starts).
With the scripting define `TL_CHECKED`, `TlCheckedStartsSystem` throws at the
end of a step that dropped a start (Unity logs the exception), as checked .NET
builds throw. `DroppedPulses` above zero usually means the object has not played
a timeline that feeds the kind: let one of its timelines reach the kind, or add
the kind's entry buffer in an `ITlBaker`.

## Sizing

- Kind sets: the director baker adds a kind's entry buffer (and the components its `Apply` writes) only when a timeline of the object
  reaches it, so objects that play different timelines land in different archetypes with nothing unused. When code starts a timeline
  that needs other kinds, `TlKindReachSystem` adds them to the entity before the tick.
- The default inline capacity divides 128 bytes by the entry size before adding firing coordinates to ungrouped kinds. `[TlKind(Inline = n)]` sets the capacity explicitly. Additional entries move to the heap. The Kind Report shows the inline bytes each entity pays. A smaller inline capacity
  that still holds the usual entry count makes rows smaller and chunks fuller: 4 instead of 10 for a kind with at most 4 entries cut a
  4M-row tick by 14 % and 370 MB (measured at `aeb87e90`, when spans were still entries).
- Game pulses: `[TlKind(GamePulses = n)]` is written into the library and sizes the .NET host's rows. In Unity only `Inline` sizes the
  buffer, and a pulse that does not fit moves the entries to the heap.
- Requests: `TimelineRequest` keeps no inline capacity; a queued request lives on the heap until the tick drains the queue and trims
  it, so a row pays 16 B of chunk instead of 128 B. At 1M rows this took a chunk from 51 to 80 rows and every kind job with it.
- None of this is generated into a file and editing a timeline never recompiles.

## Horizon glide

The kind tick skips per-row rule work between kind edges. Each row keeps one byte, `TimelineHorizon.Steps`: how many coming ticks
are proven ordinary (the tick moves by one, no kind event bit fires, no request is pending). While it is above zero the tick job only
moves the tick; at zero it runs the full rules and computes the next horizon from the library's kind calm tables (`KindIndex.Calm`,
built once per library bind). Results are byte-identical to the full rules on every tick. A packed row (below) does not use its horizon.

- On by default: baked directors (`TlDirectorBaker`) and rows spawned by `TlSceneRun` get `TimelineHorizon` in the same archetype.
- Entities you create in code glide only when `TimelineHorizon` is in the same type set as `Playback`, `TimelineRequest` and
  `TimelinePlaying`; without it the row takes the full rules every tick (still correct).
- Limit: `TimelineGlide { Limit }` sits on the `TimelineKindTickSystem` system entity, default 255. `Limit = 0` turns glide off for the
  world: `EntityManager.SetComponentData(world.GetExistingSystem<TimelineKindTickSystem>(), new TimelineGlide { Limit = 0 })`.
- Invalidation: a chunk's horizons are cleared when its `Playback` buffer changed since the system's last update
  (`ArchetypeChunk.DidChange`), and for the whole world on a library rebind, a step-direction change or a limit change. Requests
  through `TimelineRequest`/`TlRequests` and any RW access to `Playback` (`GetBuffer<Playback>`, an RW `BufferTypeHandle`, `RefRW`)
  bump the change version, so they are safe.
- Caveat: writing `Playback` bytes through a raw pointer kept from an earlier frame does not bump the change version; such a writer
  must take RW access in the frame it writes, or set the row's `TimelineHorizon.Steps` to 0.
- Memory: +1 B per row in the chunk, plus the calm tables: one forward and one backward byte per library timeline tick (6 MB for
  1000 timelines x 3000 ticks) and one start index per timeline, built at bind and freed with the library.
- `TimelineKindTick.ManagedRuns` and `KindCounter.ManagedRuns` count managed (non-Burst) executions of the tick job; 0 in a warm
  Burst world.
- Measured at `71239582`, before spans left the entry buffers (IAFahim/tl#652) and before packed rows (Unity 7000.0.0a16, Burst, 11 workers, safety checks off, `OwnerScaleBench`: 1,000 looping kind timelines with one clip each, median of 256 steps), whole timeline frame (tick plus generated kind jobs) in ms, eager against lazy: 10,000 x 40 rows x playbacks 0.52 -> 0.34 (duration 120), 0.42 -> 0.22 (600), 0.44 -> 0.17 (3000); 20,000 x 100 2.37 -> 1.57, 2.17 -> 0.90, 2.31 -> 0.70; 20,000 x 200 4.68 -> 2.46, 4.35 -> 1.69, 4.48 -> 1.28. The tick job alone: 20,000 x 200 2.63 -> 1.33, 2.49 -> 0.66, 2.78 -> 0.25. At duration 120 most of what remains is the kind events themselves (span begins and ends, pulses) and the generated jobs' per-entry work (step lookup, clip data, the user's feeder), which both paths must do.
  At `aeb87e90`: 4M rows x 4 timelines 38.2 -> 31.4 ms per tick (tick job 14.0 -> 9.9 ms, kind jobs 24.9 -> 22.0 ms with `StepInWindow`), 10k rows x
  150 timelines 2.87 -> 1.94 ms. The tick job stayed near 10 ms at 4M because it still read and wrote every row's `Playback`.

## Lazy rows

A row with `TimelineHorizon`, `TimelineClock` and a `PlaybackDue` buffer in its archetype is stepped lazily: the kind tick only touches the slots that change this tick. Opt in per entity; rows without the two extra types are unchanged.

- Each ordinary slot (a timeline, Rate 0, no flag but Reverse) stores `tick - clock` (`tick + clock` when Reverse is set), where `clock` is the row's `TimelineClock.Value`. The tick job moves the clock by the world direction every tick, so a calm slot's bytes never change. The stored bytes do not depend on the world direction, so reversing time needs no re-encoding. Every other slot stores its real tick.
- `PlaybackDue` holds, per slot, the tick on which it must really be stepped: the next kind event or timeline boundary from `KindIndex.Calm`, every tick for a slot that is not ordinary, never for a paused or ended one. `TimelineHorizon.Steps` is the number of ticks until the row's next due slot; a row with nothing due only moves its clock. A due row finds its due slots with a SIMD scan of `PlaybackDue` (AVX2 or SSE2, scalar elsewhere) and steps them with `KindRules.TickSlot` in slot order, so pulse entries are appended in the same order as the full rules. A row with a rated slot runs the full rules for the whole row.
- Span reads: a generated kind or feed job reads each slot's real tick with `TimelineTicks.Real(slot, clock)` and looks its live spans up in `KindIndex.Score`. No per-entry copy of the slot is kept (the earlier `KindEntryCache`, `KindIndex.TickStamp` and `WindowSteps` were removed with IAFahim/tl#652, when spans left the entry buffers), so a decoded `Playback` write by any system is seen by the next kind job. A rated row keeps its per-crossing copies in its own `PlaybackCrossing` buffer (`TimelinePlaying.Copies` counts them).
- Reading a tick: `TimelineTicks.Real(in playback, clock)` (or the pointer overload) returns the real tick for any slot; generated kind and feed jobs, `TlPanel` and the library swap do this already. Code that reads `Playback.Tick` of a lazy row directly sees the stored value.
- Writing: change playbacks through `TimelineRequest`/`TlRequests`. A system that writes `Playback` of a lazy row itself must decode with `TimelineTicks.Decode` and encode again with `TimelineTicks.Encode` using the row clock; the write marks the chunk changed, which makes every slot of the chunk due on the next tick.
- `TimelineGlide { Limit = 0 }` or removing `TimelineHorizon` turns a row eager again: the tick job decodes its slots and sets its clock to 0, which makes the stored and real ticks equal.
- Memory: 2 B per slot (`PlaybackDue`, 4 inline in the chunk) and 2 B per row.
- Measured at `4169cdaf`, before spans left the entry buffers (IAFahim/tl#652) (Unity 7000.0.0a16, Burst, 11 workers, safety checks off, `OwnerScaleBench`: 1,000 looping kind timelines with one clip each, median of 128 steps), tick job in ms, eager against lazy: 10,000 x 40 rows x playbacks 0.31 -> 0.16 (duration 120), 0.27 -> 0.06 (600), 0.27 -> 0.04 (3000); 20,000 x 100 1.28 -> 0.94, 1.17 -> 0.35, 1.27 -> 0.13; 20,000 x 200 2.46 -> 1.71, 2.42 -> 0.72, 2.60 -> 0.26. The whole timeline frame (tick plus generated kind jobs) gained 1.1x to 2.4x: the generated kind jobs were unchanged, and at duration 120 most of the tick's remaining time is the kind events themselves (span begins and ends, pulses), which both paths must do.

## Packed rows

There are two ways to turn it on. The kind tick then packs every row it can, and the generated jobs read a whole chunk with a few vector
loads instead of walking each row's playbacks.

- **Kinds without a system of your own:** write `[assembly: Tl.Unity.TlPackedRows]` in the assembly that holds them. The system Tl
  generates then schedules the packed jobs. Nothing else changes.
- **Your own `[TimelineSystem]` structs:** schedule one generated `TimelineJobs.Fused` job set per library.

It is not on by itself, because packing changes what a raw `Playback.Tick` holds: read ticks with `TimelineTicks.Read`. Without the
attribute, the generated `TlKindSystem` and a system's own `TimelineJobs.<System>` jobs keep the exact path.

Your own system looks like `VitalsSystem` above, with a `TimelineJobs.Fused` field in place of the one job set: `_jobs.Create(ref state)` in
`OnCreate`, the same `_jobs.Schedule(...)` call in `OnUpdate`. It replaces the systems that schedule the assembly's own job sets.
`KindPure.PureFusedSystem` in `Tests/KindsPure/Harness/PureWorld.cs` is the tested one.

- **What a row stores.** A packed row's playbacks hold their phase against one world clock per timeline, so a calm row's bytes never
  change and the tick skips its chunk. Slot 0's `Phase` byte marks the row.
- **Where values come from.** The values of every `Precombined` kind at every tick of every timeline are encoded as bit fields in 16-bit
  words. A job builds these tables after the first step, and again after a library swap or the first reversed playback. Rows take the
  exact path until the tables are ready, so no step waits for them. The values of several playbacks combine with plain integer adds, and a lookup turns the sum back into
  the kind's value. Rows with many playbacks read 32 ticks ahead into a window per chunk; rows with few gather from a two-byte cell per playback.
  A handful of rows on long timelines read the tables in place instead, so the step costs what plays, not what the library holds.
- **Which rows pack.** All live playbacks run at 1x, nothing is sampled more than once a step, no slow pulse entries are pending, and
  the row is an eager or glide row. Every kind that takes spans from its timelines must be in a `Fused` job set, and each timeline must be
  shorter than 65,535 ticks. Rows with `TimelineClock` use the lazy path. Rows with their own parameter values (`TimelineParamRow`) stay on
  the exact path when the library connects a parameter to a kind. A kind whose values do not fit the words is read per playback as before;
  the rest of the row still packs.
- **What unpacks a row.** An end that does not loop, a slow pulse, a request, a world direction change, a library change, or a write to
  its `Playback` buffer. The row takes that step with the full rules and packs again on the next one.
- **Skipped consumers.** A kind system that did not run gets the pulses it missed on its next run. If every kind system skips a step, the
  next tick hands out that step's pulses first. They come before newer entries already in the buffer.
- **Reading and writing.** Read slots with `TimelineTicks.Read`, which decodes packed and lazy playbacks. Change playbacks through
  `TimelineRequest` or `TlRequests`.
- **When there is no `Fused`.** It holds the kinds of the assembly's `[TimelineSystem]` structs, and all of these systems have to join. One that
  can't is enough for the generator to make no `TimelineJobs.Fused`: a system with a context, event methods, more than 10 span kinds or
  another namespace than the first, or a kind with `Idle`, a group, both spans and pulses, spans without `Associative` or a named `Combine`,
  values that depend on the entity, or a kind made by tl (`Sum<T>` and the like). Code that names `TimelineJobs.Fused` then gets warning
  `TLUNITY9110`, which says which system and why. The same rules and the same warning hold for the system Tl generates when the assembly
  has `TlPackedRows`; it then keeps the exact path. The attribute does nothing in an assembly whose `[TimelineSystem]` structs run its kinds.
- Measured at `179c0bf` against `06a87de` (Unity 7000.0.0b2, Burst, Ryzen 5 8500G, safety checks off, `PureShapeBench`: 500 looping timelines with 8 live tracks, median of 64 steps over 5 rounds), whole step in ms,
  before against packed, 11 workers: 10,000 x 40 0.603 -> 0.080, 50,000 x 100 6.30 -> 0.22, 1,000,000 x 2 6.96 -> 2.05, 1,000,000 x 4 9.83 -> 2.21, 20,000 x 4 0.225 -> 0.093. Main
  thread only: 2.92 -> 0.12, 34.5 -> 0.78, 39.9 -> 10.6, 56.7 -> 11.5, 0.93 -> 0.17. At a million rows most of what remains is reading and writing the game's own components.
  With no worker threads (`JobsUtility.JobWorkerCount` 0) the tables are built inside the second step and the first reversed one, 1 to 11 and 3 to 43 ms longer, once.
- `KindPure.DenseOracleTests` compares packed and explicit worlds through controls, rewinds, library swaps, wide rows, skipped schedules
  and moved, copied and disabled entities, and checks the control digests against the .NET host.

## Kind Report

`Tools > Tl > Kind Report` logs what the kinds cost in the entities that
exist. To use it:

1. Open a scene whose SubScene has a Playable Director with Tl tracks, or enter Play mode.
2. Run the menu item.
3. Read the Console. There is one block per world that has entities with
   kinds. A block that has warnings is logged as a warning.

Each row is one archetype that carries at least one kind:

```
<kinds>: <entities> entities in <chunks> chunks of <chunk capacity>, <n> kinds, <bytes> B kind storage per entity
```

`<kinds>` are the kind names joined with `+`. Kind storage is the size the
kind entry buffers take in the chunk, per entity. Compare `entities` with
`chunks` times `chunk capacity`: many mostly empty chunks mean too many
archetypes.

Three warnings:

- More than 32 kinds on one archetype. Give the entity fewer kinds, or split
  the entity.
- More than 1024 B of kind storage per entity. Lower `[TlKind(Inline = n)]`,
  or give rare kinds `Inline = 1` (Unity reads `Inline = 0` as not set).
- Fewer than 16 entities per chunk. Per-entity storage is large; fix it as
  for the 1024 B warning.

With no entities that carry kinds, the menu logs: no world has entities with
kinds.

The report logic is in the runtime assembly, so game code can call it:
`KindReport.Capture(entityManager, KindRegistry.Discover())` returns the
rows, `KindReport.Warnings(rows)` the warning strings, and
`KindReport.Text(worldName, rows)` the text above. The limits are
`KindReport.MaxKinds`, `MaxKindBytes` and `MinChunkCapacity`.

## Presentation events (`Events<T>`)

A consumer that raises presentation events declares `OnClipStart`,
`OnClipEnd` or `ExecuteActive` with a Frame and `ref Events<T>` parameters
only, and its system declares an `Events<T>` field (the test game's
`Whistle` and `Movement.Cues`):

```csharp
public struct Whistle : ITrack<CueTrack, CueClip>
{
    public static void OnClipStart(in Frame<CueTrack, CueClip> f, ref Events<Cue> cues)
    {
        if (f.Direction > 0)
            cues.Raise(new Cue { Voice = f.Clip.Voice });
    }
}
```

On Unity the generated kind job of that system dispatches these methods in
Burst, with the same firing rules as the .NET host (`OnClipStart` on the
clip's first tick, `OnClipEnd` on its last tick and when the timeline is
stopped inside the clip, `ExecuteActive` on every tick inside it). Each
owner entity gets a `DynamicBuffer<TimelineEvent<T>>` (`Tl.Unity`); the
director baker adds one for every event type the game declares. Every
step clears the buffer and refills it with the events that entity raised in
that step, ordered by playback slot, then by raise order: the same run the
.NET host's `drained.Of(entity)` returns after `Events<T>.Drain()`.
`TimelineEvent<T>.Record` holds `Slot`, `Sequence` and `Value`;
`Record.Entity` is not used on Unity, and `Sequence` restarts for every entity
and step (on .NET it counts across the whole drain), so compare events by
slot, value and position. Read the buffer in `TlSimulationGroup` with
`OrderLast = true`: it is refilled every tick, so a reader at frame rate misses
ticks. A reader that starts timelines on other entities writes their
`TimelineRequest` buffers; those requests apply on the next tick (README 8.4).

The job writes the events straight into the owner's buffer: `Events<T>` is
built over the buffer's memory (`Events<T>(header, items, capacity)`), and a
step that raises more events than the buffer holds grows the buffer and runs
that entity's dispatch again, so no event is lost and the result is the same.
The system's dispatch only runs for chunks that carry the buffer.

The test `EventScriptRaisesTheSameCuesAsThePlainHost` plays a 600-step
script that starts and stops `whistle` among the other timelines and hashes
every entity's cues per step: `11390137040212972464`, equal to the plain C#
host (the .NET `Tl.Core` host) running the same script on the plain sample.
That script exercises `OnClipStart`. `ClipEventsAtEachSpeedRaiseWhatTheDotNetHostRaisesOnTheSameSteps`
in `Tests/Timeline/TlTimelineTests.cs` covers `OnClipEnd` and `ExecuteActive` at several speeds.

Unity snapshots now write format 8. Readers still accept released formats 4 to 7. Format 8 stores packed rows with their real ticks, and portable return-point side records. Old readers cannot restore a format 8 snapshot; update snapshot producers and consumers together.

A restore puts back what an entity had when the snapshot was taken, also when it got a `TimelineClock` or a `TimelineHorizon` since: its playbacks return to the captured ticks. An entity that was made after the snapshot, or moved in from another world after it, is not in the snapshot. It keeps its tick, and a pulse that still waits for its kinds is still delivered. Every entity in the snapshot has to exist when you restore, or the restore returns `false` and changes nothing.
