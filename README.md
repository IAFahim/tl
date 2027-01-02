# tl

**tl** compiles designer-authored timelines into deterministic execution — data first, an authoring step that bakes it, a game system that plays it. tl contains no game behaviour:

| Who | Does | Writes code |
|---|---|---|
| Designer | Builds timelines: places clips on tracks, sets values, loop, next, channel | Never |
| Toolbox programmer | Writes each clip type once: payload struct + consumer code | Once per clip type, never per timeline |
| Gameplay programmer | Decides when an entity starts a timeline; declares systems listing which entity data clip code may touch | A little |
| Tl | Bakes timelines, stores each once, plays them on many entities, calls clip code at the right ticks | n/a |

A timeline never lives on an entity. All timelines live once in the shared library the bootstrap loads. What an entity stores is a short list of **playbacks**, each with a timeline, tick and control state. Jump id 2 vs slide id 5 just means "manifest index 2 vs 5".

[![ci](https://github.com/IAFahim/tl/actions/workflows/ci.yml/badge.svg)](https://github.com/IAFahim/tl/actions/workflows/ci.yml)

## Install for Unity

For [GameObject playback](https://github.com/IAFahim/tl/blob/main/unity/com.tl.unity/README.md#lift-a-gameobject) install the package alone using the newest Unity 7, a **Universal 3D** (URP) project, Package Manager > **+** > **Install package from git URL** >
`https://github.com/IAFahim/tl.git?path=/unity/com.tl.unity#main`. For the ECS demos add Entities and Entities Graphics in Package Manager. Guide:
[USING-ECS](https://github.com/IAFahim/tl/blob/main/unity/docs/USING-ECS.md).

One pasted line does all of it from a terminal: it creates a URP project on the newest Unity 7 editor (installs one with the Unity CLI if
none), adds the package, imports the samples (Hello Tl, Many At Once, the Force, Events, Crowd, Motion, Stats and Inventory demos and the
Demo hub), builds their scenes and a **Tl Demos** hub scene, runs every demo's PlayMode test and prints one line per demo with actual and
expected numbers (Force x 4.0333 and back to 0, Events 15 cues, 15 reaction requests and 15 sparks at three authored heights, Crowd ns/entity at 10k and 100k with 0 B), then
leaves Tl Demos open. `TL_DEMOS=force,events` picks demos, `--no-tests` (PowerShell: `$env:TL_NO_TESTS='1'`) skips the test run. Needs
git; this repository is public, so no sign-in is needed. Safe to rerun on the same project.

```powershell
$env:TL_PROJECT='C:\path\MyGame'; irm https://raw.githubusercontent.com/IAFahim/tl/main/install/unity.ps1 | iex
```

```sh
curl -sSL https://raw.githubusercontent.com/IAFahim/tl/main/install/unity.sh | bash -s -- <project-path>
```

Verified on Linux (bash) and Windows 11 (PowerShell): a fresh project in a folder with spaces, every demo test, then a rerun without tests.

## Install

```sh
dotnet add package Tl.CSharp
dotnet tool install --global Tl.Bake     # the tl bake command
```

[What a version promises](https://github.com/IAFahim/tl/blob/main/docs/versions.md) says what stays the same within 5.x. Then follow [Get started](#get-started), and [Use tl in a .NET game](https://github.com/IAFahim/tl/blob/main/docs/using-dotnet.md) for the everyday tasks: your own clips, the game loop, damage, saving, going back in time and changing timelines while the game runs. Optional packages: [`Tl.OnDemand`](https://github.com/IAFahim/tl/blob/main/docs/on-demand.md), [`Tl.Rewind`](https://github.com/IAFahim/tl/blob/main/docs/rewind.md) and the tool [`Tl.Params`](https://github.com/IAFahim/tl/blob/main/tools/Tl.Params/pack-readme.md), which gives clip values per entity.

## Get started

The [Hello Tl example](https://github.com/IAFahim/tl/tree/main/demos/hello) takes one authored timeline from JSON to playback. A track's `[Pulse]` method computes a value when its clip starts or ends. A kind's `Apply` uses that value to update the entity. `Teleport.cs`:

```cs
using Tl;

namespace HelloTl
{
    [TlClip("Hello/Teleport")]
    public struct TeleportClip
    {
        public float Distance;
        public bool ComeBack;
    }

    public struct TeleportTrack : ITlTrack<TeleportClip>
    {
        [Pulse(typeof(TeleportKind), On = ClipEvent.Start)]
        public static float JumpAtClipStart(in TlFrame<TeleportClip> frame)
            => frame.Direction * frame.Clip.Distance;

        [Pulse(typeof(TeleportKind), On = ClipEvent.End)]
        public static float ReturnAtClipEnd(in TlFrame<TeleportClip> frame)
            => frame.Clip.ComeBack ? -frame.Direction * frame.Clip.Distance : 0f;
    }

    [TlKind(Accepts = KindEntries.Pulses, Mode = KindMode.Each)]
    public struct TeleportKind
    {
        public static void Apply(in float jumpDistance, ref Teleported player)
            => player.Offset += jumpDistance;
    }

    [TlState]
    public partial struct Teleported
    {
        public float Offset;
    }
}
```

The host attaches a `KindStore` to its `PlaybackTable`, calls `world.Tick(players)`, and runs the generated system, which is named after the assembly (`Tl.Generated.TlAuto_HelloTl` for a project called `HelloTl`). A column the system is not given is the store's own, one per type, as a Unity component is one per entity; `kinds.Column<T>()` reads and writes it, and a host can still pass its own span. `Program.cs`:

```cs
using HelloTl;
using Tl;

using var world = new TimelineWorld(File.ReadAllBytes("game.tlib"));
using var players = new PlaybackTable(entityCapacity: 1);
using var kinds = new KindStore(world, players);
var state = kinds.Column<Teleported>();
players.Start(0, 1);
var last = 0f;
for (var frame = 0; frame < 150; frame++)
{
    world.Tick(players);
    new Tl.Generated.TlAuto_HelloTl().Run(world, players);
    if (state[0].Offset != last)
    {
        Console.WriteLine($"{frame,4}  {state[0].Offset}");
        last = state[0].Offset;
    }
}
```

From an empty folder, make the project and the timeline, then put the two files above in the `HelloTl` folder (replace its `Program.cs`):

```sh
dotnet new console -n HelloTl
cd HelloTl
dotnet add package Tl.CSharp
mkdir timelines
curl -sSLo timelines/teleport.json https://raw.githubusercontent.com/IAFahim/tl/main/demos/hello/timelines/teleport.json
echo '{ "schema": 1, "tickRate": 60, "channels": [], "timelines": ["teleport.json"] }' > timelines/tl.project.json
```

Build, bake the library with the `tl` command, run:

```sh
dotnet build -c Release -o bin/game
tl library timelines --assembly bin/game/HelloTl.dll --out game.tlib --ids Timelines.g.cs --namespace HelloTl
dotnet run -c Release
```

```
  30  5
  90  13
 119  5
```

## Run the full thing

`samples/Runner` is the whole pipeline with the code inline — data, bake, systems, output. Its `GameLogic.cs` declares the toolbox (payloads, tracks and clips, consumers, the `Movement` and `Signals` systems); the console host loads `game.tlib` and steps three entities through it.

**1 · the data** — `samples/Runner/timelines/`, authored by a designer, naming the game's own C# types. `run.json` loops locomotion under the whole game; `jump.json` hands back to `run` through `next`; `slide.json` opens an `InputWindow` that requests `barrel_explode` on a second channel when the player presses Attack mid-slide; `potion_hop.json` stacks channel-free on top of anything:

```json
{"name":"slide","duration":24,"next":"run","channel":"locomotion","tracks":[
{"name":"hands","namespace":"Game","type":"InputTrack","clips":[
{"name":"window","namespace":"Game","type":"InputWindowClip","start":6,"end":14,"data":{"Button":"Attack","OnPress":"barrel_explode"}}]}]}
```

**2 · the bake** — `timelines/tl.project.json` to one canonical `game.tlib`, deterministic on every machine:

```sh
cd samples/Runner
tl library timelines --assembly bin/Release/net10.0/Runner.dll --out game.tlib --ids Timelines.g.cs --namespace Runner
```

**3 · the systems** — `samples/Runner/GameLogic.cs`. `Jump` feeds lift from the clip and live jump power. `Lift.Apply` writes vertical motion. `ChangeStat` sends a pulse when a clip starts. The host reads input-trigger results and queues a request for the next step.

Run it:

```sh
cd samples/Runner
dotnet build -c Release
tl library timelines --assembly bin/Release/net10.0/Runner.dll --out game.tlib --ids Timelines.g.cs --namespace Runner
dotnet build -c Release
dotnet run -c Release --no-build
dotnet run -c Release --no-build -- --verify
```

You see the hero run, jump exactly back to the takeoff height, and hand over to `run`; the slider's mid-slide button press detonates the barrel on the action channel; `--verify` proves `Jump_lands_exactly_where_it_took_off`, exact rewind within the rising clip, and a stable state hash across two 600-step runs. Six steps back undo exactly six steps, one-shots and tick zero included.

No game behaviour lives in tl. The jump-arc math is `Jump.Evaluate` (toolbox, once per clip type); pressing Attack to detonate is the host setting one `InputState` cell (gameplay, your ECS); sliding into a barrel needs no slide-specific code — the designer arranged an `InputWindow` clip plus a `Cue`/`Stomp` pair the toolbox already provided.

## Data

Each timeline file is the whole input format — authored by a designer, naming the game's own C# types:

- windows are half-open `[start, end)`; execution order is authored clip order
- `data` fields map onto struct fields by name (`Scale` → `ArcTrack.Scale`); an omitted `data` on a track or clip bakes the type's default state
- an optional `name` on the timeline, each track, and each clip labels the asset for tools and reports
- two clips overlapping on one track blend through the type's `IBlend` with the authored factor (0 on the first tick of the overlap, 1 on its last, 0.5 for a one-tick overlap). A track type of the long form must implement `IBlend` for its clip, overlap or not, or the bake fails. A short-form `ITlTrack<TClip>` track (`TlNoSettings<TClip>`) blends through the clip's own `IBlend<TClip>` when the clip implements it and otherwise keeps the first clip
- `loop: true` wraps at `duration`; finite timelines without `next` disappear at the end; `hold: true` keeps the last tick with `Ended` instead
- `next` names the timeline that takes over the same slot and channel at tick 0 when this one ends; it is incompatible with `loop: true`
- `channel` names an exclusive lane per entity with replacement semantics; a timeline with no channel stacks with everything
- `markers` are unmanaged structs resolved at marker ticks in either direction
- enum fields take member names case-sensitively (`"Voice": "Boom"`); `TimelineId` fields take timeline names resolved against the manifest (`"OnPress": "barrel_explode"`, unknown names fail the bake)
- `TlText` fields take strings (`"Line": "Hello, world"`, `""` is none). The bake keeps each string once in the timeline, the library looks them up by key at load, and code reads one with `world.Text(clip.Line)` (or `LibraryViewReader.Text(view, clip.Line)` for UTF-8 bytes); decode writes the strings back. The key is a 64-bit hash of the string, `TlText.Of("Hello, world")`, so two libraries agree without a manifest
- unknown keys are rejected; a timeline may mix track and clip types freely; steps resolve per stage, with per-step frame tables built at load
- rebake after every edit of a clip, track or marker struct. The bake stores the names, types and order of the fields, and a system compares them with its own when it first runs on a library. After an edit without a bake it throws `The fields of 'Game.HitClip' changed since the library was baked; bake it again with tl.` A kind value of another size or a changed set of feeder methods throws too. New or renumbered enum members and moved `[FieldOffset]`s are not noticed. A library baked by an older tl has no field names in it, so there only a change of size is noticed

One `tl.project.json` per library: `tickRate` feeds the Unity exporter (seconds to ticks; the runtime counts ticks only), `channels` order sets channel numbers (1-up, 0 = none; unknown channel fails the bake), `timelines` lists the timeline files. The manifest is the timeline names sorted ordinally; `TimelineId` is the dense id in load order (manifest order, id = index + 1, 0 = none) with `Timelines.<PascalCase>` compile-time constants.

## Authoring

`tl library` compiles the data to canonical `game.tlib` bytes — deterministic (same input, same bytes, every machine and culture), content-deduped (each identical timeline stored once), digested end to end:

```sh
tl library <dir> [--assembly Game.dll] --out game.tlib --ids Timelines.g.cs [--namespace Game] [--diagnostics json]
```

1. Bakes every timeline as today (TLB v6 with the JSON v2 fields), resolving types via `--assembly`/discovery/`--auto`, then resolves name fields in a second pass against the manifest.
2. Writes `game.tlib`: header, manifest (names/ids/channels), each timeline's TLB bytes (content-digest dedup), digest over everything. Documented in [docs/library-layout.md](https://github.com/IAFahim/tl/blob/main/docs/library-layout.md) in the style of [docs/tlb1-layout.md](https://github.com/IAFahim/tl/blob/main/docs/tlb1-layout.md) (offsets, widths, alignment, endianness scope, rejection contract, fixtures).
3. Writes `Timelines.g.cs` (`PascalCase`, collision fails bake, `const` so Burst reads them) plus `LibraryDigest`, and `Kinds.g.cs` with each kind's capacity beside it when the timelines feed a kind.

`tl bake tl.project.json -o game.tlib` is the same pack, but it writes `Timelines.g.cs` and `Kinds.g.cs` only with `--emit-sources <dir>`; `tl decode game.tlib -o decoded/ --assembly Game.dll` writes canonical timeline JSON and `tl.project.json`. For one `.tlb`, `-o` names a JSON file instead of a directory. `--assembly` is required; repeat it as needed to resolve authored types. Each decoded timeline must rebake byte-identically or decoding fails. The library does not retain all project settings; decode prints reminders for kind settings and params when their sections are present. The three JSON documents (timeline, `tl.project.json`, scene), the decode guarantees and the migration notes are in [docs/json-format.md](https://github.com/IAFahim/tl/blob/main/docs/json-format.md).

`new TimelineWorld(ReadOnlySpan<byte> library)` is the one cold step per library: it validates (rejection contract) + digest, turns TLB structures into native frame tables and a tick-ordered index of clip and marker events. A `KindStore` builds the tables used by the generated kind systems. It publishes a `LibraryView`: an unmanaged versioned pointer struct documented in [docs/library-view-abi.md](https://github.com/IAFahim/tl/blob/main/docs/library-view-abi.md) with readers for tools.

`tl --json --assembly bin/Release/net10.0/Runner.dll` lists every authorable pair in the given assemblies. It is the authoritative answer to "what can this JSON name?". The first of its pairs:

```json
{
  "schemaVersion": 1,
  "assemblies": ["Runner"],
  "pairs": [
    {
      "track": { "namespace": "Game", "name": "ArcTrack", "assembly": "Runner", "size": 4, "fields": [{ "name": "Scale", "type": "float" }] },
      "clip": { "namespace": "Game", "name": "ArcClip", "assembly": "Runner", "size": 4, "fields": [{ "name": "Velocity", "type": "float" }] },
      "blendable": true,
      "unmanaged": true,
      "trackPairings": ["Game.ArcClip"],
      "consumers": [{ "name": "Game.Jump", "assembly": "Runner", "outputs": [] }]
    }
  ]
}
```

## System

A kind declares the values it accepts and how its system applies them. `[Feeds]` supplies a value while a clip is active. `[Pulse]` supplies a value at a clip boundary or marker. Kind systems borrow columns from the game and run in game order after `Tick`. Each `Tick` applies requests and advances the playbacks once. The game owns the columns, I/O, and downstream systems.

Event-only clip hooks can raise typed `Events<T>` from the frame. The host drains each writer in entity, slot, and raise order. A kind-free host can advance playback with `TimelineWorld.Advance`.

### Migrate legacy .NET consumers

Replace column-writing `ExecuteActive` with a span `[Feeds]` method and the kind's `Apply`. Use `[Pulse]` with `ClipEvent.Start`, `End`, or `Marker` for gameplay effects at those boundaries. A `Fold` can still supply inputs to a feeder. Keep frame-only clip hooks with `ref Events<T>` writers for notifications.

`RunFused`, `SystemDispatch`, and `SystemStep` were removed. Attach a `KindStore`, drive the step through `Tick`, and call the generated system's `Run`. Regenerate exported C# and rebake the library so it includes the kind catalog.

## Control, events and pulses on both hosts

Kinds (`[TlKind]`, `[Feeds]`, `[Pulse]`, `[TlState]`) and event-only methods (`OnClipStart`/`OnClipEnd` taking only the frame and `ref Events<T>`) run the same on .NET and in Unity ([com.tl.unity](https://github.com/IAFahim/tl/blob/main/unity/README.md)). The kind step on .NET is `world.Tick(players)`, then the generated `Tl.Generated.TlAuto_<Assembly>` system's `Run`; Unity runs the same order in `TlSimulationGroup`. Every control verb takes the entity, then the timeline or channel, then the rest:

| Verb | .NET (`PlaybackTable`) | Unity (`DynamicBuffer<TimelineRequest>`, `TlRequests`) |
|---|---|---|
| Start by id, at a tick | `players.Start(entity, timeline, at)` | `requests.Start(timeline, at)` |
| Start by name | `players.Start(entity, world.Find("healing_hand"))` | `requests.Start(library.Find("healing_hand"))` |
| Stop, StopChannel, StopAll | `players.Stop(entity, timeline)`, `StopChannel(entity, channel)`, `StopAll(entity)` | `requests.Stop(timeline)`, `StopChannel(channel)`, `StopAll()` |
| Pause, Resume | `players.Pause(entity, timeline)`, `Resume(entity, timeline)` | `requests.Pause(timeline)`, `Resume(timeline)` |
| Seek, Reverse | `players.Seek(entity, timeline, tick)`, `Reverse(entity, timeline, on)` | `requests.Seek(timeline, tick)`, `Reverse(timeline, on)` |
| Channel verbs | `players.PauseChannel(entity, channel)`, `ResumeChannel`, `SeekChannel`, `ReverseChannel` | `requests.PauseChannel(channel)`, `ResumeChannel`, `SeekChannel`, `ReverseChannel` |
| SetSpeed, SetChannelSpeed | `players.SetSpeed(entity, timeline, sixteenths)`, `SetChannelSpeed(entity, channel, sixteenths)` | `requests.SetSpeed(timeline, sixteenths)`, `SetChannelSpeed(channel, sixteenths)` |
| Reset (row reused by a new entity) | `players.Reset(entity)` | `requests.Reset()` |
| Another entity | `players.Start(target, timeline)` | `lookup[target].Start(timeline)` (`BufferLookup<TimelineRequest>`) |
| One entity's events this step | `drained.Of(entity)` after `var drained = events.Drain()` | `DynamicBuffer<TimelineEvent<T>>` on the entity |
| Game pulse | `damage.To(entity, 5)` after `var damage = DamageKind.Pulses(kinds)`, taken once | `DamageKind.Pulses(writer).To(entity, 5)` per job |
| A start the entity cannot hold | dropped, `players.DroppedStarts` | dropped, `TimelineKindTick.DroppedStarts` |

Any code can send any verb to any entity: a healer's cast event starts "healing_hand" on its target, and the target's kinds apply it. Requests apply at the next tick's request phase in the order sent per entity, so a request written after a step's tick (by code that read that step's events) lands on the following step. Events of one entity come in playback-slot order, then raise order. Checked builds (`Debug`, `-p:TlChecked=true`; Unity scripting define `TL_CHECKED`) throw on a start the entity cannot hold. What still differs between the hosts, and why, is in [playback-control: Host differences](https://github.com/IAFahim/tl/blob/main/docs/playback-control.md#host-differences).

## Values on demand

`OnDemandTable` is an optional package, `Tl.OnDemand`, for games that read only a few values each tick, or roll back often. A value is worked out when something reads it, so a tick costs almost nothing. [On-demand values](https://github.com/IAFahim/tl/blob/main/docs/on-demand.md) has the calls, the kinds it accepts, what it costs and when not to use it.

## Go back in time

`RewindBuffer` is an optional package, `Tl.Rewind`, that remembers the last 1,000 ticks, or as many as you ask for. One call goes back to any of them and everything tl changed is as it was, one-shot hits and finished timelines included. Step through the past one tick at a time, return to the present, or play on from there, for example to put in a shot that arrived 40 ticks late. It stores only what changed, and a game without one pays nothing. [Go back in time](https://github.com/IAFahim/tl/blob/main/docs/rewind.md) has the calls, what it costs and what it doesn't cover.

## Prove that your clips go back

A clip that forgets to undo itself looks fine until a player rewinds. When a test project references tl's test library, tl adds a test that plays every clip forward and back and compares the whole game after every tick. It fails when a clip leaves something behind, and when a clip has no sample. [Prove that your clips go back](https://github.com/IAFahim/tl/blob/main/docs/going-back-tests.md) shows how to write a sample, for .NET and Unity.

## Generated reports

The compiler writes the generated systems to disk when you ask for them:

```sh
dotnet build -c Release --no-incremental -p:EmitCompilerGeneratedFiles=true -p:CompilerGeneratedFilesOutputPath=obj/generated
```

The output is content-stable. Tests compare it with checked-in snapshots for the KindDomain, IdleDomain, KindSystems, Runner and D10 sources.

### Presentation sampling

A clip type marked `[TlPresentation]` may set `TypedClip.Clock`. JSON stores the optional clip property `"clock": "Interpolated"` beside start and end. Logical is the default. UnityScaled and UnityUnscaled accept caller-supplied deltas. Gameplay and markers always use the logical clock. A headless host can ignore this data. See [binding and controls](https://github.com/IAFahim/tl/blob/main/unity/com.tl.unity/README.md#presentation-clock).

Opt-in TLBs append sorted presentation labels after ordinary names in the metadata tail. The signed key is −4 minus four times the authored track minus the clock byte. Shared starts also subtract 1024 times the one-based index in the sorted pair table. The second word stores the unsigned clip start. Removing metadata discards the choice. The hot section and default export keep their existing format. Use `PresentationTime.ClockAt(bytes, track, start, pairKey)` with the baked track/clip pair key or read the decoded clip. The three-argument form resolves unique starts and returns Logical for qualified rows. Rebake pre-release assets with shared starts from source because their old labels lacked the pair. Legacy 60 Hz timelines and unshared starts retain their bytes. Unity's blob lookup borrows the immutable byte array for one call through a ref to the live blob on its owning thread or a job with a read dependency. The byte view supports unaligned reads, aliases no writes and never escapes. Finish all readers before replacing or disposing the blob. Cache the returned enum alongside the binding until the asset or window changes.

## Numbers

One step of a fight in .NET. Attacks, combos, hits, hit stop, life steal and other buffs, damage over time, animation, root motion, footsteps and sounds all run on timelines. At 60 steps a second a step has 16.7 ms for the whole game. The second time is the one to plan with: the program sleeps between two steps, as a game does.

<!-- measured: readme. Written by benchmarks/report/render.py, don't edit -->
| Fight | Fighters | tl in one step | The same at 60 steps a second | tl's memory for them | Memory to go back 1,000 steps |
| --- | ---: | ---: | ---: | ---: | ---: |
| `duel`: one against one | 2 | 0.002 ms | 0.039 ms | 12 KB | 674 KB |
| `pack`: a hero against a pack | 24 | 0.007 ms | 0.063 ms | 22 KB | 1.5 MB |
| `arena`: five brawls of heroes and minions | 120 | 0.043 ms | 0.162 ms | 47 KB | 5.8 MB |
| `horde`: ten hordes with two heroes each | 500 | 0.167 ms | 0.369 ms | 192 KB | 19 MB |
| `raid`: ten against ten with many buffs, a hundred times | 2,000 | 1.18 ms | 1.65 ms | 4.1 MB | 82 MB |
| `battle`: five against five, a thousand times | 10,000 | 3.37 ms | 3.30 ms | 2.9 MB | 287 MB |

4-core cloud VM, Intel Xeon at 2.1 GHz, one core, .NET 10.0.16, engines `60f8fdd8` and `caeed11d`, 2026-12-24.
<!-- /measured -->

The memory leaves out the tables that all fighters share, which are made once per library. [Performance and memory](https://github.com/IAFahim/tl/blob/main/docs/performance.md) has the rest: how a playing timeline is stored, where every byte goes, what going back in time costs in .NET and Unity, what makes a step slower, and how to measure it on your machine. It also has the same fight in Unity on a PC and an Android phone.

## Migrating 3.x → 5.0

5.0.0 has one playback path and no compatibility shims. There is no 4.0.0: its previews became 5.0.0. Rename or remove directly; rebake every asset (`next`, `hold`, `channel`, and marker data have no 3.x spelling).

| 3.x | 5.0 |
|---|---|
| `TimelineAsset.Load/Of/Dispose`, `ushort` index, `TimelineComponent` | `new TimelineWorld(library)`, `Timelines` consts or `Find`, `Reload` |
| `Timeline<TTrack,TClip>.Apply` overloads, `ApplyChunk`, generic `Apply<TIndex,...>`, row-list and shared-clock overloads | `system.Run(world, players)` |
| `Timeline.Advance`, `Timeline<TTrack,TClip>.Advance` overloads | `world.Advance(players)` |
| `ColumnSet` caller-assembled columns | `[TimelineSystem]` struct fields |
| `Prepare`/`Play`/`Release`/`BankState` | removed (systems own the plan) |
| `IBake<T>`, `Timeline.Bake`/`BakeRef` | removed; host code plus systems cover it |
| `Timeline.SealConsumers` | removed |
| `PairRuntime` function-pointer registration | removed; a generated system joins its kinds by name when it first runs |
| `Frame<,>` ref struct holding refs | `Frame<,>` readonly struct holding values |
| `FrameFlags : byte` | `FrameFlags : ushort` + `Synthetic`/`Interrupted` |
| `TTrack : IBlend<TClip>` required | every track implements `IBlend<TClip>` (blend runs only where clips overlap) |
| `ITimelineLane<T>`, `Timeline<T>` lane facade | removed (kernels internal) |
| `Timeline.Query`, `FrameQuery`, `TickFrame` | removed (`tl --inspect` prints a baked timeline; runtime code reads `LibraryView`) |
| `TimelineState`/`TimelineMovement`, `SlotView`/`LaneSegment` | removed; tools read `LibraryView` |
| `TrySample`/`SampleClip`/`View` | removed |

Behaviour change to name (D10): a fold-fed consumer with several active tracks of one pair now runs once per active step with its own track's values (matching frame consumers and authored track order). 3.x ran the composed value once per row. If a timeline overlaps two tracks of one pair feeding one composed consumer, re-tune by ear and re-record the receipt.

Contributing: [AGENTS.md](https://github.com/IAFahim/tl/blob/main/AGENTS.md) · Security: [SECURITY.md](https://github.com/IAFahim/tl/blob/main/SECURITY.md) · License: [MIT](https://github.com/IAFahim/tl/blob/main/LICENSE)
