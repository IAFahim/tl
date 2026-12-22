# Playback control

`Playback` remains eight unmanaged bytes. Control requests change a playback or an entity's channel; library replacement keeps the playback's current position.

When a live library is replaced, both hosts rebind playbacks on replaced timelines. The rule removes entries belonging to the old playback, clamps its tick to the replacement timeline, and preserves pause, direction and held state. An active playback keeps its tick for the replacement step and re-enters only the active spans, marked synthetic on that step. Clip-start, clip-end and marker pulses are not repeated. A playback that has not started yet still begins once. A stopping playback is removed.

Publishing, reloading or swapping a library clears `Next` return points and preserves instance keys on surviving playbacks on both hosts. Registering markers and changing parameter bindings preserve return points.

A span feeder sees `Synthetic` on the step its playback began mid-clip or re-entered after a replacement or a seek, and not on the later ticks of that clip: spans come from the library's load-time table, not from per-entity entries that carried the flag.

`PlaybackFlags.ReenterPending` is transient host state used for that replacement step. An `IKindRows` storage adapter must implement `Purge(int row, byte slot)` to remove all old entries for exactly that playback, without removing other playbacks or game pulses. Entry and playback pointers are borrowed only for the current row operation. Hosts finish all jobs using the old library before replacing it; the rule retains no pointers.

`PlaybackRules.Rebind` owns the position and flag rule, including timelines without kinds. Plain tables check the world and loaded library revision when applying requests or advancing. A switch validates all existing timeline IDs before rebinding any slots. An attached `KindStore` checks its world's library revision before its tick. Legacy consumers still execute their active body at the replacement position and suppress start, end and marker callbacks on that synthetic step. The following step resumes normal playback.

The public API approval includes the new flag, `KindRules.Rebind` and `IKindRows.Purge`. This is an unreleased source change; no package version, tag or NuGet release is created.

Unreleased: `KindStore.Pick` is gone with the dense path it served, and `PlaybackView.Origins` and `BlockOrigins` are always null. Generated code calls the hidden `KindStore.Pack*` members and `KindSimd` instead; recompile the systems of a game with the generator of the same version.

Earlier package notes are in the [package release history](package-release-history.md).

## Control verbs

One request vocabulary in Core (`RequestOp`), written by plain code (`PlaybackTable`, `Requests`) and by Burst jobs (`TlRequests` in com.tl.unity). Requests apply at the start of the step, before advance, in submission order per entity. The law is recorded on IAFahim/tl#577.

- `Seek(timeline, tick)` and `SeekChannel(channel, tick)` land without crossing: the tick is clamped (a looping timeline wraps), the playback's entries are purged, held is cleared, pause and direction are kept, and active spans re-enter synthetically on the next step with no clip-start, clip-end or marker pulse. Seeking a playback that has not begun only moves where it begins.
- `Reverse(timeline, on)` and `ReverseChannel(channel, on)` set the playback's direction. A held playback leaves its hold when the new direction faces away from the end it is parked at: it begins again at that tick. A world-wide rewind (`forward = false`) leaves held playbacks parked.
- `PauseChannel(channel)` and `ResumeChannel(channel)` pause or resume the channel's live playback. Channel 0 means no channel; channel verbs on it do nothing.
- A paused playback does not move with the step in either direction; it moves only by `Resume` or `Seek`.
- `Reset(entity)` (`PlaybackTable.Reset`, `Requests.Reset`, `RequestOp.Reset`) says "this row is a new entity": it zeroes the entity's slots, purges its kind rows, drops its queued game pulses and adds nothing to the closing list, so no end pulse of the old occupant reaches the column the new one now uses. `StopAll` keeps its meaning (interrupt, with end pulses). Order in one step: `Reset(row)`, write the new column value, `Start(row, timeline)`, `Tick`. Fixes #594.

## Speed

`SetSpeed(timeline, sixteenths)` and `SetChannelSpeed(channel, sixteenths)` set how many ticks a playback crosses per step: `n / 16` ticks (16 and 0 mean 1x; 4 is 0.25x, 64 is 4x, at most 255). The step crosses `(Phase + n) >> 4` ticks and keeps `Phase = (Phase + n) & 15`, so 1.5x crosses 1, 2, 1, 2 ticks. Seek clears `Phase`. A playback that crosses no tick in a step contributes nothing that step.

Over any number of steps, a playback at any speed applies exactly what 1x applies over the same crossed ticks, in order: spans, pulses (`[Pulse]` on clip start, clip end and markers), `Each`-mode kinds, handover to the next timeline, loops and holds, forward and backward. Mixed speeds on one entity meet in substep 0, where game pulses (`KindPulses.To`) also land. Scenes can set speed (`"op": "SetSpeed"`, `"speed": 2`, a multiple of 1/16; `docs/json-format.md`).

Kind effects and `[Pulse]` match 1x playback over the same crossed ticks. Tests: `KindSpeedTests`, `SpeedRunTests`, `TwoAssemblyRateTests` (rates 0.5x, 1.5x, 2x, 2.5x, 3x, 4x across a handover, a loop, a foreign feeder and a world rewind equal a 1x run bit for bit), and the Inventory scenes `inventory-fast` and `inventory-mixed`, whose hashes `tl run`, Unity and the IL2CPP and CoreCLR players agree on.

Event consumers (`OnClipStart`, `OnClipEnd`, `ExecuteActive` with `Events<T>`) walk the ticks the step just crossed, in order. The .NET host reads the kind store’s per-row crossings, each with its source slot and substep. So every clip start, end and active tick is raised once at any speed, also across a speed change, and in the same step as the kind pulse it feeds. A step that crosses no tick (below 1x) raises nothing. Without a `KindStore` (`ApplyRequests` and `Advance`), the run rebuilds a surviving playback's step from its tick and phase (`PlaybackRules.Crossed`, `PlaybackRules.Rewind`). A fast loop or handover can deliver only its final tick. A rated removal uses the retained crossings described under Save and restore. Tests: `EventSpeedTests` (.NET) and `ClipEventsAtEachSpeedRaiseWhatTheDotNetHostRaisesOnTheSameSteps` (Unity) pin the same per-step trace at 0.5x, 1x, 1.5x, 2x, 2.5x, 3x and 4x.

## Derived kinds

`Sum<T>`, `Set<T>` and `While<T>` name a kind whose value type is the column type `T`, so the clip value, the column and the kind need no mirror struct. Use them in `[Feeds]` or `[Pulse]`: `[Pulse(typeof(Sum<Teleported>), On = ClipEvent.Start)] static Teleported Jump(in TlFrame<TeleportClip> frame) => ...`.

| Marker | Accepts | Combine | Apply | Idle |
|---|---|---|---|---|
| `Sum<T>` | spans and pulses | field-wise `+` | `column += total` field-wise | none |
| `Set<T>` | spans and pulses | last entry wins | `column = total` | none |
| `While<T>` | spans | `\|` for bool and integers, `max` for floats | `column = total` | `column = default` |

The generator writes an internal `[TimelineKind]` struct `Tl.Derived.<Template>_<Namespace>_<Type>` for each `(template, T)` it meets, and the library names that kind the same way, so a derived kind and a hand-written Combine/Apply/Idle kind are interchangeable and leave identical column bytes (`DerivedDifferentialTests`: 600 ticks, rewind and every request verb). Against an `Each`-mode kind the result differs only by float addition order when two pulses meet on one row in one tick. Errors: `TLGEN110` (a `Sum<T>` field that is not numeric, or a value type that is not an unmanaged struct), `TLGEN111` (a `While<T>` field that cannot be combined), `TLGEN112` (a `Set<T>` or `While<T>` column that has another writer). The kind and its feeders must be in one assembly.

## Unconnected fields

`TLGEN113` is a warning for a `[TlClip]` field that no track of the clip reads (`frame.Clip.<Field>` never appears; a clip passed whole to a helper counts as read). `TLGEN114` warns for a `[TlState]` field whose name appears nowhere else in the assembly. `TLGEN117` warns for a kind's `Apply` or `Idle` column whose type is not a `[TlState]` struct (a declared system's context type is fine), because Unity runs no system for that kind; a later version makes it an error. All three are ordinary warnings: silence them with `NoWarn` or `#pragma`.

## Finding a timeline by name

`world.Find("name")` binary-searches the sorted manifest of the loaded library and returns the timeline id, or 0 when no timeline has that (ordinal) name. A start of id 0 is a no-op on both hosts: nothing plays and nothing is counted (#666). Generated `Timelines` id constants stay available and are now optional: a project that calls `Find` compiles without them and without a library file on disk.

## One verb list on both hosts

Every verb takes the entity first, then the timeline (or channel), then the rest. On .NET the entity is a row of the `PlaybackTable`; in Unity it is the entity whose `DynamicBuffer<TimelineRequest>` you write (`TlRequests` in com.tl.unity). Both write the same `RequestOp` and run the same `PlaybackRules`.

| Verb | .NET | Unity |
|---|---|---|
| Start by id, at a tick | `players.Start(entity, timeline, at)` | `requests.Start(timeline, at)` |
| Start by name | `players.Start(entity, world.Find("healing_hand"))` | `requests.Start(library.Find("healing_hand"))` |
| Stop | `players.Stop(entity, timeline)` | `requests.Stop(timeline)` |
| StopChannel | `players.StopChannel(entity, channel)` | `requests.StopChannel(channel)` |
| StopAll | `players.StopAll(entity)` | `requests.StopAll()` |
| Pause, Resume | `players.Pause(entity, timeline)`, `Resume` | `requests.Pause(timeline)`, `Resume` |
| Seek | `players.Seek(entity, timeline, tick)` | `requests.Seek(timeline, tick)` |
| Reverse | `players.Reverse(entity, timeline, on)` | `requests.Reverse(timeline, on)` |
| PauseChannel, ResumeChannel, SeekChannel, ReverseChannel | `players.PauseChannel(entity, channel)`, ... | `requests.PauseChannel(channel)`, ... |
| SetSpeed | `players.SetSpeed(entity, timeline, sixteenths)` | `requests.SetSpeed(timeline, sixteenths)` |
| SetChannelSpeed | `players.SetChannelSpeed(entity, channel, sixteenths)` | `requests.SetChannelSpeed(channel, sixteenths)` |
| Reset | `players.Reset(entity)` | `requests.Reset()` |

- `timeline` is the library id: a `Timelines.<Name>` constant, `world.Find(name)` on .NET, `TlLibrary.Find(name)` in Unity (main thread, the timeline's own name, also for timelines streamed in later). Unity also takes a `TlTimeline` asset a designer dragged into a clip or component. Unity numbers timelines in the order they stream in, so `Timelines.g.cs` constants match only a library loaded with `TlLibrary.FromBytes`; `Find` or a `TlTimeline` works in both cases.
- A `Requests` system field (`ref Requests` in a legacy consumer) is the .NET-only form; it is bound to the consumer's own entity, and `For(entity, slot)` retargets it.

Channel zero can hold several instances of the same timeline, including instances at the same tick. Stop, Seek, Pause, Resume, Reverse and SetSpeed by timeline id visit every live match in slot order. Nonzero channels retain their exclusive replacement rule.

Grant owners can pass a nonzero `uint instanceKey` with `players.Start(entity, timeline, at, instanceKey)` or `Requests.Start(timeline, at, instanceKey)`. The key is unique among live slots on that entity and follows the slot across `Next`. Use `StopInstance` to stop one grant by key even after the timeline id changes. Read a slot’s key with `players.InstanceKeyOf(entity, slot)`. Zero is the default unkeyed value. Starting another live instance with the same nonzero key is ignored unless it replaces that same instance on its channel.

## Starting a timeline on another entity

Any code may send any verb to any entity in the same step: the healer's cast event starts "healing_hand" on its target, and the target's kinds apply it. A request applies at the next request phase, which is the start of the next tick, in the order sent per entity. A request written after a step's tick (for example by code that reads that step's events) applies on the following step; a request written before the tick applies in that tick.

```csharp
world.Tick(players);
new Tl.Generated.TlAuto_Game { C0_Health = health, E0_Cast = casts.Writer }.Run(world, players);
var drained = casts.Drain();
for (var caster = 0; caster < players.EntityCapacity; caster++)
    foreach (var cast in drained.Of(caster))
        players.Start(aim[caster], (ushort)cast.Value.Spell);
```

In Unity the same reader is a job in `TlSimulationGroup` with `OrderLast = true` that reads `DynamicBuffer<TimelineEvent<Cast>>` and writes the target's buffer through a `BufferLookup<TimelineRequest>`. Schedule it single-threaded (`Schedule`, not `ScheduleParallel`), or record into an `EntityCommandBuffer` that plays back before the next tick: two casters may aim at one target. Tests: `CrossEntityControlTests` (.NET), `KindHashTests.AWhistleOnOneRowStartsAStompOnTheRowItAimsAtWhichHitsTwoTicksLater` and the `CrossPinned` hash that the ECS host and the plain .NET host in com.tl.unity share.

## Events: one order on both hosts

Each step, every entity's events of one type form one run: ordered by playback slot, then by the order the methods raised them in that step.

- .NET: `events.Drain()` returns all runs sorted by entity; `drained.Of(entity)` (`EventRecords.Of`) returns one entity's run without allocating.
- Unity: the entity's `DynamicBuffer<TimelineEvent<T>>` holds that run, cleared and refilled every tick. Read it in `TlSimulationGroup` (`OrderLast = true`); a reader at frame rate misses ticks when a frame runs more than one.
- `Slot`, `Value` and the position in the run are the same on both hosts. `EventRecord.Entity` is the row on .NET and unused in Unity, and `Sequence` counts across the whole drain on .NET but restarts per entity in Unity, so compare runs by entity, slot, value and position.

## Game pulses

Each kind that accepts pulses gets a generated `<Kind>Kind` class on both hosts, in the kind's namespace (`TlUnityGenerated` for the global namespace):

| | .NET | Unity |
|---|---|---|
| Sender | `var damage = DamageKind.Pulses(kinds);` | `DamageKind.Pulses(writer)` from `TimelineKindTick.BeginPulses(n)` |
| Send | `damage.To(entity, 5)` before `world.Tick` | `.To(entity, 5)` before the tick |
| To an entity without the kind | counted in `KindStore.DroppedPulses` | counted in `TimelineKindTick.DroppedPulses` |

On .NET take the sender once per `KindStore` and keep it: `Pulses` allocates a small handle. The string form `kinds.Pulses<T>("Ns.Kind")` stays for tools. On .NET a kind nested in a type and a derived kind (`Sum<T>`, `Set<T>`) get no class (send with `kinds.Pulses<T>("Tl.Derived.Sum_Ns_T")`), and Unity writes none for a grouped kind (groups do not run there).

## A start the entity cannot hold

When an entity's kind set misses a kind the timeline (or its `next` chain) feeds, both hosts drop the start, count it (`PlaybackTable.DroppedStarts`, `TimelineKindTick.DroppedStarts`) and leave the entity as it was: a playback on the same channel keeps playing. Checked builds throw instead: on .NET (`Debug`, or `-p:TlChecked=true`) `Tick` and `ApplyRequests` throw an `ArgumentException` before any request of that batch applies; in Unity, with the scripting define `TL_CHECKED`, `TlCheckedStartsSystem` (in `TlSimulationGroup`, last) throws an `InvalidOperationException` at the end of the step that dropped it, which Unity logs as an exception.

## Rewinding a handover

A slot keeps at most four motion records. A forward `Next` handover records the predecessor and its terminal tick. When the successor loops, its completed wraps share one count. Rewind unwinds those wraps before returning to the predecessor. When a fifth record arrives, it replaces the oldest. Rewinding beyond the retained history parks the playback at tick zero. Seek, reset and a successful start clear the slot’s history and pending pulses.

A pulse delivered at tick zero stays applied when playback exits tick zero backward. Coupled snapshot restore is the way to recover earlier gameplay state. Backward exit itself calls neither the feeder nor `Apply` for that pulse.

The loader derives `LibraryView.NoNext` once from the baked timelines. Kind-free playback uses this flag to bypass motion history on unkeyed slots in libraries without handovers. The native hosts leave instance-key storage untouched on unkeyed starts.

## Save and restore

`PlaybackTable.Save(image)` copies the table's playback state into a `PlaybackImage`, and `Restore(image)` puts it back, so a rollback host can replay the same steps. The image holds every slot and spill block, the playing bits, the queued and drained requests, the closing list, the counters, the instance keys, the four-record histories and wrap counts. With a `KindStore` attached it also stores the current crossings, kind entries, queued pulses and pulse hits. Gameplay columns, including your own `Span<T>` fields and store-owned `kinds.Column<T>()` spans (`[TlState]` data), are not in the image: save and restore them beside it.

A pending fast hit saves its firing-time value bytes. The destination keeps its own precomputed tables for later firings. A restored hit can be consumed immediately or carried into the next tick. It is dropped if its kind is disabled at delivery. Restore within the same library publication preserves return points, including when the destination uses a fresh kind store. Republishing the library starts a new epoch even for identical bytes. A save publishes the image length only after writing the entire image. Restore validates the image and reserves native storage before applying state.

The .NET image uses the first header word for version and entity capacity. The current format widens the unsigned 32-bit complement of the entity count to 64 bits. Restore rejects earlier formats before reserving storage. An eight-byte pending-kind mask marks the kinds with saved hits. Each marked kind stores its hit count and evaluator part. Each hit stores its entity, slot, firing timeline, tick, direction and evaluated values. An empty hit mask requires no allocation once the image is warm.

The image owns its bytes. The destination copies pending hits into a separate, 64-byte-aligned block. Dispatch borrows the capture for the kind's current owner part, even if a foreign feeder joined first after reload. It uses hit-local cell indices and finishes its worker ranges before the coordinator clears or compacts the hits. The next restore may replace or overwrite those bytes.

On reload, the .NET store carries evaluated pulses by kind name and entity from both fast hit queues and kind rows. The values and firing batches survive even if the next library changes what it would evaluate at that crossing. A carried row entry keeps its firing timeline and slot, so seeking that playback clears it as it would without the reload. Generated feeders, foreign ones included, skip it, so its captured value is delivered unchanged. For absent kinds, changed value widths or kinds that become spans-only, `DroppedPulses` counts every carried value and queued pulse. Admitted game pulses already merged into a kind row also survive reload, even if the row is disabled. If the destination kind is incompatible, each of those pulses counts toward `DroppedPulses`. Unevaluated clip-start and clip-end pulses survive only if every intervening reload completes and publishes a byte-identical archive. An incompatible or incomplete publication invalidates that carry. Unevaluated marker pulses and invalidated clip pulses are dropped without a count ([tl#714](https://github.com/IAFahim/tl/issues/714)). The current kind's enablement governs delivery, and each hit is consumed once.

Deferred pulses preserve their original dispatch batches, including separate crossings in a rated step. Each kind applies those batches in firing order before consuming the current step. Custom hosts should recompile against the updated `KindRules.Close` signature and pass the signed world step to capture interruption direction. The Unity snapshot writer emits format 5.

On .NET, pass the same `forward` value to `ApplyRequests(players, forward)` and the subsequent step when draining requests separately. Recompile callers against the two-parameter signature. `forward` defaults to `true`.

```csharp
using var image = new PlaybackImage();
players.Save(image);
var saved = (Health[])health.Clone();
// ... steps ...
players.Restore(image);
saved.CopyTo(health, 0);
```

The image is native memory that grows to fit on the first save and is reused after that, so a warm save or restore allocates no managed memory. Keep one image per frame you may return to and dispose them. Restore rejects an empty image or a mismatch in capacity, inline slot count, world, loaded library revision, or per-entity kind reach. It checks compatibility before settling any rows or copying state. Save settles lazy and dense rows without changing their playback values.

On the kind-free .NET path, `Advance` retains the frames crossed by a rated slot on its removal step. The table owns the retained copies in its native closing list until the next advance or disposal. Generated systems dispatch them with the source slot and ordinary frame flags. A negative slot in that list encodes a retained crossing as the bitwise complement of the source slot. Nonnegative slots identify interruptions.

A sampled row borrows a separate native crossing buffer owned by its kind store. It grows to fit up to 4,096 crossings (256 slots × 16 substeps), uses a 16-bit count and preserves the source slot even if the live slot has cleared. The .NET host retains the 8-byte records through dispatch or image capture, reuses a live row’s buffer on the next tick, and returns it to a bounded pool on reset. Adapters reserve it through `IKindRows.ReserveCrossings`. Pulse provenance in side storage supplies the firing tick, direction and substep even after the source slot has cleared. An entry’s `Owner` still routes the feeder. The in-memory entry header is 8 bytes. An ungrouped value starts at byte 8, and a grouped value starts at byte 12 after the kind index and padding. Baked library bytes and their inline capacity hints use the same layout as before.

The playback table stores sparse keys and fixed motion history by entity and slot. `PlaybackFlags.HasSideState` marks slots with either record, and each host supplies the records to the shared rules. Stage synchronization completes before tick mutates side storage, and generated workers borrow the completed entries and crossings until they join. Dense slots use their normal transition records for stateless wraps. Handover and reverse transitions that need motion state enter the shared rules. The .NET dense path can publish precombined pulses at loop wraps. Precombined hits retain their source slot so a seek can purge deferred pulses from that playback. Before a return, the host validates the history generation and the predecessor’s timeline and tick. Kind hosts also check that the row still has the required kinds. Playback images save the side storage with the fixed-width slots. The native backing allocations are 64-byte aligned.

## Host differences

Only what still differs, and why:

| | .NET | Unity | Why |
|---|---|---|---|
| Entity | row index | `Entity` and its buffers | ECS storage |
| Timeline handle | id | id, or a `TlTimeline` asset | designers drag assets |
| Timeline ids | name order of the baked library | stream order (`FromBytes` keeps the library's) | Unity assembles the library as SubScenes load |
| Request storage | one queue per `PlaybackTable` | one buffer per entity | ECS storage; writes to another entity's buffer need a single-threaded job or an ECB |
| Pulse sender | taken once per `KindStore` | taken per job | the .NET sender holds a managed handle |
| Generated sender for a derived kind (`Sum<T>`, `Set<T>`) | none; `kinds.Pulses<T>("Tl.Derived.<Name>")` | `Tl.Derived.<Name>Kind.Pulses(writer)` | src budget |
| A pulse to a row outside the table | throws | n/a (an `Entity` without the kind is counted) | |
| Event record fields | `Entity` = row, `Sequence` across the drain | `Entity` unused, `Sequence` per entity | per-entity buffers |
| Columns | any unmanaged struct; a kind column that is not a `[TlState]` struct warns `TLGEN117`, and a later version requires it | a partial top-level `[TlState]` struct or an `IComponentData`; a kind that writes anything else fits no system | ECS components |
| A declared `[TimelineSystem]` with events and no kinds of its own | its event methods run | not run (the generated job calls an empty `RunStep`); warns `TLUNITY9109`. Consumers outside `[TimelineSystem]` run in the generated system | open in #665 |
| `TLGEN107` (context taken by `ref`) | warning; the system runs sequentially | not reported | ECS schedules the job |
| `FoldsPulses` | game pulses fold | accepted, not folded; warns `TLUNITY9108` | open: Unity has no folding sender yet |
| A marker with no data, or a clip whose bake throws | the bake throws | skipped with a warning, so the rest of the timeline still bakes | by design: the Editor keeps baking the scene |
| Kind groups | run | skipped (TLUNITY9104) | |
| Starts of timelines not baked onto the object | n/a | dropped with a warning (Also Plays) | per-object kind archetypes, #655 |
| A start of an id past the library | the step throws an `ArgumentException` before any request applies | dropped and counted in `TimelineKindTick.DroppedStarts`; `TL_CHECKED` throws at the end of the step | a job cannot throw |
| Checked builds | `Debug` or `TlChecked=true` | scripting define `TL_CHECKED` | |
| Save and restore | `PlaybackTable.Save`/`Restore` with a `PlaybackImage` | n/a | ECS worlds snapshot themselves |
| Pending pulses when the owner runs a disabled kind row | Authored pulses are discarded; admitted game pulses wait for re-enable | Authored pulses are discarded; admitted game pulses wait for re-enable | Pulse-only and mixed kinds; distinct from reload |
| Pulses waiting in kind rows across a library reload | evaluated authored and admitted game pulses kept; unevaluated clip pulses kept across completed byte-identical reloads; other unevaluated pulses dropped without a count | kept | open in tl#714 |

## Migration: save and restore (#681)

Ships in `4.0.0-preview.2`. The public API approval lists every change.

- New `PlaybackImage` and `PlaybackTable.Save(PlaybackImage)` / `Restore(PlaybackImage)` (see Save and restore). Nothing else changes. A host that rebuilt a rewind by `Reset`, `Start` and writing ticks back can drop that code: it lost kind table entries and pulses, which a restore keeps.
- The src budget rises from 520,000 B to 525,100 B for this API.

## Migration: `ExecuteBatch` removed (#659)

Ships in `4.0.0-preview.2`. The public API approval lists every change.

- The `ExecuteBatch(in Frame, ReadOnlySpan<BatchItem<R>>, Span<T>...)` consumer form and `Tl.BatchItem<R>` are removed. Unity never ran it (TLUNITY9105). A consumer that still declares `ExecuteBatch` fails with TLGEN95. Move the loop body into `ExecuteActive(in Frame, in R fold, ref T column)`, which runs once per playback per step with the same fold value and the entity's own column element, or feed a kind. A consumer whose only methods are `Fold` and `ExecuteActive` is read as a timeline job (TLGEN65 rules), not a system consumer; keep its `OnClipStart`/`OnClipEnd` (an empty one is enough) or a `Requests`/`Events` parameter to stay in the system.
- The source budget pays for #655's precombined spans with this deletion (src stayed under 520,000 B).

## Migration: one control, event and pulse API (#656)

Ships in `4.0.0-preview.2`. The public API approval lists every change.

- A start an entity cannot hold no longer throws in Release builds: it is dropped and counted in the new `PlaybackTable.DroppedStarts`. Checked builds still throw. Code that caught the `ArgumentException` reads the counter instead.
- `PlaybackRules.Start` checks the entity's kinds before it replaces a channel's playback, so a dropped start leaves that playback running (both hosts).
- New `EventRecords.Of(drained, entity)`: one entity's events from `Events<T>.Drain()`.
- `RequestQueue.Sort(items, count)`, which allocated its own scratch, is removed; pass the scratch: `RequestQueue.Sort(items, count, scratch)` (the source budget pays for this change).
- The generator writes `<Kind>Kind.Pulses(KindStore)` for every kind that accepts pulses (`TlSystems<id>.Pulses.g.cs`). A type of yours named `<Kind>Kind` in the kind's namespace now collides (CS0101); rename it.
- com.tl.unity (IAFahim/tl.unity): `TlRequests` takes a `ushort` id for every timeline verb and gains `Reset()`; `TlLibrary.Find(name)`; `TlCheckedStartsSystem` (created only with `TL_CHECKED`); `TimelineJobs.ScheduleAdvance` takes the step direction and `TimelineAdvanceJob` has `Backward`, so kind-free playbacks follow a world rewind.

## Migration: spans from the load-time table (#652)

Ships in `4.0.0-preview.2`. The public API approval lists every change.

- Regenerate systems with `Tl.Gen.CSharp`. Generated kind loops read `KindStore.Score` and call `KindRules.Due(entry, substep, run, count)` and `KindRules.Depth(copies, samples)`.
- `IKindRows` adapters: remove `RemoveSpan`, `Sample` and `Unsample`, and implement `Sampled(row, samples)`. It records how many rated copies the step wrote after the row's slots (0 when none); a kind loop walks those copies by substep.
- Removed with the span entries: `KindTable.RemoveSpan`, `Sample`, `Unsample`, `KindEntryFlags.Sample`, `KindRules.Reenter`, `IsSampled`, `SampleDepth` and `KindRules.Marker`. To count live spans, take `cell = score.CellOf(timeline, tick, kind)`; when `cell >= 0`, read `score.Start[cell + 1] - score.Start[cell]` (a cell of -1 means the timeline does not feed that kind).
- `KindTable.RemovePulses` is gone: every entry a kind row holds is a pulse (timeline pulses, game pulses and a foreign feeder's span values), and an owner clears every row it visited once it has applied it (a grouped kind drops only its own members' entries). A host that appends its own entries with `KindTable.Append` must expect them to be consumed by the owner's next run.
- A foreign feeder must run before its owner in every step. The first step rejects the opposite order (`KindStore.Join`); a host that reorders its systems later gets values one step late.
- A host that does not use `KindStore` builds its own table with `KindScore.Build(in tables, ref steps)`, where `steps` implements `IKindSteps.StepOf(timeline, window, tick)`, and calls `Free` when the library is replaced. `tables` must come from a validated kind section (`Build` throws when a feeder's kind is outside its timeline's kind mask), and the score borrows that section's timeline rows, so the library bytes must outlive it.
- Behaviour: last-wins kinds combine rated copies first (by source slot, then crossing), then the other slots in slot order, each in authored pair order, and a span feeder sees `Synthetic` only on the step its playback began mid-clip or re-entered (see above).

## Precombined spans (#655)

A kind opts in with `Associative = true` on `[TimelineKind]` or `[TlKind]`. That declares its `Combine` associative, so the values of one playback may be joined before they meet the others. The generator then precombines the kind in its system when all of these hold:

- every `[Feeds]` method of the kind in that system takes only the frame (`Frame<,>` or `TlFrame<>`) and its own fold results;
- none of them, nor the `Fold` whose results they take, reads `Synthetic` or `Interrupted`. Reading `frame.Flags`, calling `frame.Has` with anything but a constant without those bits, or passing the frame on counts as a read;
- the kind is not `Mode = KindMode.Each`, and the system does not feed it from another assembly.

A kind without the opt-in keeps its promise: its values are added one by one in slot order, bit for bit. tl does read its code: when `Combine`, `Apply` and the span feeders are pure and `Combine` is a plain sum, maximum, minimum, or, or last value, the packed tables hold its values too, joined only where the joined sum is exact and listed one by one where it is not (`PackEdgeTests`, `InferredKindTests`). `Associative = false` keeps a kind off the tables.

A precombined kind reads one value per playback slot and step: `Combine` over the cell's spans for that (timeline, tick, direction), in pair order, plus a presence bit. `Apply`, pulses, game pulses, rated copies and a foreign feeder's values work as before. Per-entity inputs belong in `Apply`, which runs once per entity: `Lift.Apply(in float lift, in JumpPower power, ref Motion motion)`. At most 10 precombined span kinds in a system share one table (`TLGEN115` reports any 11th+ `Associative` kind): a row per (timeline, tick) holds a 32-bit head with three bits per kind (listed, forward, backward) and each kind's two values. When at least two of them are contiguous in the system's kind order, have no `Idle`, take no context in `Apply` or any of their feeders, and every entity reaches them, the generated `Fused` method walks each entity's playbacks once for all of them, then runs each kind's pulses and `Apply` in kind order; otherwise each kind walks the shared table alone.

- The values are built on the first run after a library loads, by generated code through `KindStore.SpanValues(kind, part, ref fill)`, and are freed with the library. `KindStore.SpanValueBytes(kind)` reports the kind's share of the table bytes (the owner, the kind at `Shift` 0, also carries the head, padding and row index); it is 0 while the kind is not precombined. A host without `KindStore` owns the memory: `KindBuild.Of(in score, timelines, views, row, byFeeder, ref fill)` lays out every kind the generated `IKindFill` adds into `views` (indexed by kind) and fills the per-timeline row bases into `row` (one `int` per timeline); the host allocates `Rows * Stride` zeroed bytes and calls `Fill(data, ref fill)`. `byFeeder` picks whether routes are indexed by the span's feeder (com.tl.unity's `KindIndex.Routes`) or by its ordinal (the .NET join). com.tl.unity does this in `KindIndex.SpanValues` with `UnsafeUtility` memory, so it runs under Burst.
- With one playback per entity the result is bit for bit the per-span walk, floats included. With several playbacks, `Combine` regroups by slot, so float sums can differ in the last bits; integer and pick kinds stay exact (`PrecombineTests`). Members of one `Group` route independently: one can be precombined while another keeps the per-span walk, and they still share one entry table.
- Memory and concurrency of the table:
  - **Lifetime:** built once per library, owned by the `KindStore` (.NET) or the `KindIndex` (Unity), and freed with it (`Release`, reload, `KindIndex.Dispose`); nothing else keeps a pointer past the step that reads it.
  - **Aliasing:** read-only after it is published. No step writes it. The kinds of a system share `Row` and `Data`, each at its own `Front`, `Back` and `Shift`; only the owner frees them.
  - **Alignment:** blocks are 64-byte aligned on .NET (64-byte on Unity's `UnsafeUtility` too). Each kind aligns its offset to `min(64, alignof(T))` (`alignof(T)` measured as `sizeof({ byte; T }) - sizeof(T)`), with `Stride` rounded up to `max(4, max align)`. `alignof(T)` divides both the offset and `sizeof(T)`, so `Front`, `Back` and `Stride` keep every value naturally aligned up to the block alignment (`Int128`, `UInt128` and `Vector128<T>` are 16-aligned on 64-bit .NET, `Vector256<T>` 32 on x64; a `bool` kind has `Front` 4, `Back` 5, `Stride` 8, a three-`float` kind `Front` 4, `Back` 16, `Stride` 28, an `Int128` kind `Front` 16, `Back` 32, `Stride` 48; `KindValuesLayoutTests`).
  - **Publication:** on .NET every worker's range calls `KindStore.SpanValues` before its row loop; the first caller builds the table under the join lock and publishes it with a volatile write of `Data` after every other field, and the others either see `Data` through a volatile read or wait on the lock and then see it. In Unity the generated `Schedule` builds it on the main thread before it schedules the job that reads it.
- **Precombined pulses & fast-path tables (#662):** a non-grouped kind with `Accepts = KindEntries.Pulses`, no `Idle`, and only pure `On = ClipEvent.Start` or `ClipEvent.End` `[Pulse]` feeders (no extra columns/context, no `Synthetic`/`Interrupted` reads) automatically builds a CSR `KindPulseValues` table (`Start`, `Data`, `Stride = sizeof(T)`, `Cells`, `Bytes`) on first use when every entity reaches the kind and no foreign assembly feeds it (`KindStore.PulseValueBytes(kind)` reports 0 otherwise).
  - **Delivery (#706).** Pair `KindStore.DispatchPulseValues<T, TEval>(kind, part, ref eval)` with `PulseHitsOf(kind)`. If dispatch returns a table, each hit's `Cell` selects the values from `Start[Cell]` up to `Start[Cell + 1]` in `Data`. This applies to live, restored and reloaded hits. Recompile custom consumers that paired hits with `PulseValues` and call `DispatchPulseValues` for delivery. Use `PulseValues<T, TEval>(kind, part, ref eval)` to access or prepare the store's immutable evaluator table. It returns null while that kind has captured hits pending. Rebuilding or disposing the store releases the evaluator table.
  - **Lifetime, Alignment & Aliasing:** `KindPulseValues` (`Start`, `Data`) is read-only after volatile publication under `_joinGate` and freed by `KindStore.Release`/`Dispose`. `KindPulseBuffer` (`Items`, `Count`) is sorted by `Entity`, populated sequentially on `TickPass` for fast in-bounds/loop pulses (`KindStore.PulseHitsOf(kind)`), and cleared sequentially after all parallel chunks finish via `KindStore.ClearPulseHits(kind, limit)` so sibling worker chunks never alias a mutating `Count` (`LowerBound(entity)` is read-only inside chunks). Multi-tick accumulation without an intervening `Run` or short-span `Run` (`__n < EntityCapacity`) flushes unconsumed hits back into `KindTable` via `FlushPulseHits` before advancing the next `TickPass`, writing their pre-evaluated firing-tick values in chronological order (un-precombined deferred entries also retain their firing tick). Each entry has a four-byte firing cell in its row allocation. The entry stride and baked inline capacity describe the header and value. Only deferred entries need separate batch records. A fast authored hit whose kind is disabled at delivery is dropped. For pulse-only and mixed kinds, the .NET owner also drops authored pulses when it visits the disabled row. Re-enabling does not replay entries dropped at delivery. An admitted game pulse already in the row remains pending while it is disabled. `KindStore.HasSamples` returns whether any entity has rated sub-steps in the current tick. **Alignment:** `KindPulseValues.Start`, `KindPulseValues.Data`, and `KindPulseBuffer.Items` are 64-byte aligned (`KindStore.Zeroed` / `NativeMemory.AlignedAlloc(..., 64)`), and `Data` elements use natural `sizeof(T)` stride.
  - **Public `KindTables` fast-path tables & `IKindPulseSink`:** external hosts calling `KindRules.TickEntity<TRows, TPulse>(in t, slots, count, ref rows, row, stepDir, ref pulse)` may populate the read-only per-library lookup arrays on `KindTables`: `SpanMeta[timelineCount]` (`Duration & 0x3FFF_FFFFu` for `0 < Duration <= 65536`, bit `31` = loop flag, `0` falls through to slow rules), `PulseBase[timelineCount]` (`-1` when a timeline has no pulse events, else base offset into `PulseBits`), `PulseBits[pulseTicks]` (bit 0 forward, bit 1 backward), `PulseMasks[pulseTicks * 2]` indexed by `((PulseBase[tl] + tick) << 1) + dir`, and `FastPulseMask`. If any of `SpanMeta`, `PulseBase`, `PulseBits`, or `PulseMasks` is null, `TickEntity` falls back safely to the slow rules. When `pulse.Active` is true, fast pulses invoke `pulse.Push(in t, kind, row, cell, slot, provenance)` and revert on rated/handover promotion within the entity via `pulse.Rewind(in t, kind, row)` before replaying only the successfully pushed crossings into `IKindRows`. **Ordering precondition:** external hosts must pass `pulse.Active == false` (or `FastPulseMask == 0`) on any entity that already holds pre-existing or `KindRules.Close` (`Interrupted`) entries in its buffer so fast pulse hits cannot overtake earlier buffered entries at `Run`.
- **Packed playbacks:** on the .NET host, an entity whose playbacks can all be written as cells is *packed* (`PlaybackTable.IsDense`). A tick does not touch its slots. The first step after a build or a reload is not packed, because the systems have not named their kinds yet.
  - **Shared clock.** Every timeline in use has one phase, `Now`, that moves with the world clock. A packed slot is one *cell*: the timeline's first cell plus the slot's phase against `Now`, so a cell never changes while time passes. Cells are `ushort`, or `int` when the library has more than 65,536 of them. A slot's `Tick` is worked out from its cell by `Settle`; `Find` settles its entity.
  - **Views.** `PlaybackTable.View` settles every packed entity and delivers what the last step still owes. From then on that table keeps its slots real: each tick writes them back, and before the next one compares them with their cells, so a view or a pointer kept across ticks reads live values and an edit made after the step's systems have run is played. That costs a pass over every playback per tick; `SystemPlaying` followed by `SystemView` reads the same values without it, and does not take edits.
  - **Words.** `KindPackBuild` encodes what each playback adds at each tick, for all kinds with a declared or inferred `Combine`, into 16-bit words: up to three sums and one top field (a maximum, a set of bits, or a priority rank with the value's id below it) share a word, so one instruction adds 16 or 32 of them. Fractions that are not multiples of 2^-15 use float columns, added in slot order. Minimums and picks decode through a small table, or from the bits of the word when the value is a small whole number.
  - **Lists.** A kind the words cannot hold exactly gets one bit there, next to the bits of other such kinds, and its values are listed per timeline and tick (`KindLists`). The generated code of that kind walks the listed values of the entities whose bit is set, in slot order. A clip that reads the entity's columns is listed as a ready frame (`KindCue`). Clip events have one bit per event system, timeline and tick.
  - **Two ways to total.** Each 64 entities are a chunk with their cells in columns. A chunk with fewer than 12 playbacks per entity on average is *gathered* each step: the words of the step are laid out once per tick in cell order (`Frame`) and looked up. A fuller chunk looks ahead: every 32 steps, staggered by chunk, it adds its playbacks' next 32 words in one pass, and a step reads the finished record. The first system of a step that gathers a chunk keeps the lanes later systems asked for in the step before.
  - **Due.** A chunk holds one `ushort` per entity: the clock of its next event that is more than time passing (a start, a stop, an end, a wrap with side state, a held or chained playback). `Tick` compares 64 of them at once. An entity that matches, or that got a control, is stepped in place by the exact rules (`Adopt`) and its cells are written again. When the result cannot be written as cells, the entity takes the per-slot path for that step. Playbacks at other speeds are stepped this way every tick; the extra ticks they cross in one step are further levels of cells.
  - **Speeds.** A playback at another speed than 1x crosses zero, one or more ticks per step. Each crossed tick is one level: the first is in the chunk's cells, deeper ones in a second block (`PackChunk.Below`), and each level is its own `Apply`, as on the exact rules. Its entity is adopted again every step.
  - **Clip events.** An event system registers the clip pairs it listens to; one bit per timeline and tick says whether anything happens there, so only playbacks with an event are visited. Clips that read entity columns are called from a frame laid out at load (`KindCue`).
  - **Saved tables.** `Save` settles the slots and also writes the chunks' cells. `Restore` puts the cells back when the tables are still the ones they were made with; otherwise the entities are packed again on the next tick.
  - **Bound params.** An entity with a param layout stays packed; only the kinds its params feed are read per playback, and a run of fused kinds ends there so that kinds still apply in order.
  - **Pulses.** Pulses of packed kinds are read from the words or lists. When a step ends with some undelivered (a system did not run), `Owe` turns them into the pulse hits or queued entries that the exact rules would have left, in the same order, before the next tick, a save, a reload, an edit or a `View`. Read a step's pulses with `PulseHitsOf`; `Table(kind)` holds only queued entries.
  - **Generated code.** `Packed_n` covers a run of neighbouring kinds of one system. Per chunk it reads the totals and calls `Apply` for the rows that have one. An `Apply` made only of `+ - * /`, `Max`/`Min`, constants and assignments to 4-byte fields is also emitted as `Vector256` code, used when eight or more rows of a full chunk contribute.
  - **Lifetime, alignment, aliasing, concurrency:** chunks, windows and tables are 64-byte-aligned native blocks owned by `KindStore`, freed on reload and `Dispose`. Workers own disjoint chunk ranges in the tick and in systems; a step that changes shared rows (side state, crossings) takes the join lock. The packed bits are the only per-entity state in `PlaybackTable`; a control calls `Touch` before it edits a slot. Row storage of a chunk whose entities are all packed is freed within 32 steps and comes back on the next append. A warm tick allocates nothing.
- **Declared Combine (#663):** a kind may state its `Combine` as a monoid: `[TimelineKind(Combine = KindCombine.Sum)]` (also `Max`, `Min`, `Or`, and `Pick` with `Priority = nameof(Value.Field)`; the same properties exist on `[TlKind]`). A declared Combine implies `Associative`; a `Combine` that tl only recognises from its code does not. The kind's own `Combine` stays the reference.
  - **What each one takes:** `Sum` takes a primitive number or a struct of public writable numeric fields (each field is summed). `Max` and `Min` take integer fields, and `Or` takes integer or `bool` fields. `Pick` names an integer field of at most 32 bits in a struct of public writable primitive fields; it means `if (next.Priority >= total.Priority) total = next` after the first present value, so the last slot wins ties. `TLGEN116` rejects anything else, and also a declared Combine with `Mode = KindMode.Each` or a `Group`.
  - **Identity rows:** absent rows of a precombined table hold the monoid's identity: `-0f`/`-0d` for float sums (`-0 + x == x` bit for bit, `+0` included), 0 for integer sums and `Or`, the type's minimum for `Max` and maximum for `Min`. The per-span walk of an entity that is not packed accumulates `Sum`, `Max`, `Min` and `Or` without a presence branch.
  - **Law check:** the generated span evaluator checks every value it produces while the table is built: the declared monoid against the kind's `Combine` for the identity and the value, for the value with itself, and for the previous value and this one; `Combine` of two spans in one cell is checked too. A mismatch throws `InvalidOperationException` (`Tl: kind '...' declares Combine = Sum, but ....Combine gives a different result on values from the library`) from the first system run after the library loads. That is the only point where the library's real values exist, and the run already throws there when a library and the compiled game disagree (`KindStore.Join`). No warm step throws.
  - **Exactness:** packed and explicit worlds match bit for bit after every step. `DenseOracleTests` runs float sums with `-0f` and `+0f` clips, integer sums, `Max`/`Min` with `int.MinValue` and `int.MaxValue`, `Or` with 0, equal-priority picks with different values and a struct sum, with 16-bit and 32-bit cells and with kinds left outside the words; `PackStressTests` runs random scripts of every control. Both run with AVX-512, AVX2, 128-bit and no vectors. Hashes pinned before #663 are unchanged.
  - **Spill coverage (#705).** The .NET KindsPure Mixed control trace packs 5,130 of 5,760 row-steps. Spilled runs pack like inline ones.
