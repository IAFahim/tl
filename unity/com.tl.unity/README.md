# Tl for Unity (`com.tl.unity`)

Build a timeline once with typed clips and markers. Drive a GameObject with a Playable Director, or bake the same Timeline asset into a SubScene and run ECS jobs with Burst.

**The full course, from first timeline to mastery, is the main README:** https://github.com/IAFahim/tl/tree/main/unity#readme

## Install

Newest Unity 7 editor, project from the **Universal 3D (URP)** template. Package Manager > **+** > **Install package from git URL**:

```
https://github.com/IAFahim/tl.git?path=/unity/com.tl.unity#main
```

## Lift a GameObject

For GameObject playback, import **Lift Cube** from Package Manager > Tl Unity Playback > Samples. Choose **Tl > Samples > Lift Cube**, open Timeline with the cube selected, scrub to one second and press Play. [Sample guide](Samples~/LiftCube/README.md)

For the ECS samples including Hello Tl, install Entities and Entities Graphics first. The Crowd demo also requires Universal RP (URP).

To build your own timeline manually, follow these steps.

1. In a normal scene add **Tl > Tl Director** and **Tl > Lift** to a cube. The director adds Unity’s Playable Director. Drag **Tl Lift** into the first entry of **Bindings** on **Tl Director**.
2. Choose **Assets > Create > Tl > Timeline**, assign the asset to the Playable Director and open the Timeline window. Wait for Unity to finish compiling the menu entries.
3. Add **GameObject > Lift** from the Timeline track menu. Place a clip at 0.5 seconds with duration 0.5 and Height 10. Add a second at 0.75 seconds with duration 0.5 and Height 100.
4. Scrub to tick 52 (52/60 seconds). The cube sits 55 units above its starting position. Scrub back before tick 30 to restore its position. Play from the Timeline window or press Play with **Play On Awake** enabled.

### Find the code of a clip

Select a clip in the Timeline window. The Inspector names the clip, the package it comes from and its **Script**. **Edit** opens that file at the line of the clip type. On a director with **Tl Director**, **Receiver** shows the component that applies the clip, with its own **Edit** button. Markers show the same rows without a receiver.

### Motion

The optional [Tl Motion Pack](https://github.com/IAFahim/tl.motion) moves, scales, spins and tints GameObjects and entities. It has its own repository and documentation.

### Bind your own data

Use the same `[TlClip]` unmanaged struct and `IBlend<T>` that the ECS host consumes. A project asmdef needs `Tl.Core`, `Tl.Unity`, `Tl.Unity.Tracks` and `Unity.Timeline`. The generator exposes fields on the Timeline clip. Each bound component receives a copy of the authored value. [TlLift.cs](Tl.Unity.Tracks/TlLift.cs) includes the clip and a complete binding.

```cs
using Tl.Unity;
using UnityEngine;

[ExecuteAlways]
public sealed class ScaleByLift : TlBinding<Lift>
{
    Vector3 original;
    bool sampled;

    protected override void Apply(in Lift value, int tick, int within, int length)
    {
        if (!sampled)
        {
            original = transform.localScale;
            sampled = true;
        }
        transform.localScale = original * (1 + value.Height / 100f);
    }

    public override void ResetState()
    {
        if (sampled)
            transform.localScale = original;
        sampled = false;
    }

    void OnDisable() => ResetState();
}
```

Use **Scale By Lift** in place of **Tl Lift** to scale the cube. Assign one receiver per clip or marker type. `Bind(params TlBinding[])` replaces the Inspector list at runtime and evaluates at the current position. Each director owns its playback cursor and captured state. Give each actor its own receivers.

### Pick a track's object while the game runs

A track acts on the object in its header, or on the director's own object when the header is empty. When the object is only known during play, such as an enemy, select the track and change **Acts On**. [IAFahim/tl.target](https://github.com/IAFahim/tl.target) adds **Target Route** there. To add your own choice, derive from `TlTrackPick`:

```csharp
[Serializable]
public sealed class NearestEnemy : TlTrackPick
{
    public override ulong Who => 1;

    public override GameObject Find(GameObject player) => EnemyList.NearestTo(player);
}
```

`Find` runs when a GameObject timeline starts, and for the preview in the Editor. In a SubScene, `Who` is baked into the `TlPickedActor` buffer of the entity that plays the timeline. Write a system in `TimelineSimulationGroup`, first in order and before `TlPickRequestSystem`, that fills in `Found` while that entity has requests. The track plays on that entity while the timeline plays. It ends when the timeline stops, starts again, or loses its channel to another timeline. When nobody is found, the track doesn't play. The found entity gets the components it needs the first time. **Visible** still needs an object in the header there.

Stop, pause, seek, reverse and speed reach only the part that the same player started. Two bosses that act on one hero leave each other's parts alone, and the hero's own timelines too. One thing is shared: the part starts on the timeline's channel, so it replaces what the hero plays on that channel, as any start does. Give a timeline that should leave the hero's attack alone its own channel, or none. A player can keep 256 parts at a time. One more ends its oldest part.

### Show an object during a clip

Choose **Object > Visible** in Timeline and drag a model or its parent into the track header. An unbound track controls the director's own hierarchy. Add **Tl Director** for GameObject playback. This block needs no receiver. For SubScenes use the Entities host with Entities Graphics. Keep the director and its target active.

The clip shows the original renderers from its first tick up to the end tick, exclusive. Gaps hide them. Overlaps on one actor show the union of the active clips. Check **Target Only** to control renderers on the bound object alone. For a blink, set a one-second loop and cover the first half with **Visible**. Scrubbing back to 0.25 seconds shows the model. Pausing holds the sampled state. Stopping or disabling the player restores rendering.

GameObject playback caches the target's renderers when binding and uses `Renderer.forceRenderingOff`. Call `Bind` again after changing the hierarchy. SubScene baking links mesh entities to their own actor, including additional render entities. Playback changes the enable bit on `MaterialMeshInfo`. Artist-disabled renderers stay disabled. Transforms, colliders, scripts and timelines continue to run.

In a SubScene, when the whole world [runs backward](../../docs/rewind.md#backward-play), the model shows and hides on exactly the ticks it did before. Tl remembers at least the last 768 changes of each object for that.

### Playback and events

`TlDirector.Play()`, `Pause()`, `Resume()`, `Seek(double seconds)` and `Stop()` use the attached Playable Director. `Play(TimelineAsset)` stops, switches assets and starts at time zero. `Tick` returns the last sampled tick or −1 after release. The graph mixer also responds to Unity Timeline scrubbing and direct evaluation. Set the Playable Director wrap mode to control the graph clock.

Inside the existing `TlBinding<T>.Apply` callback, convert local ticks to seconds with `within / (double)TickRate`. The delivering sequence supplies this protected property immediately before every clip and marker callback. Read it in Apply even if a different director previously used the same receiver.

Read `TlDirector.IsLiveForwardPlayback` inside a logical clip, marker or tick-end callback to gate an external one-shot effect. It is true for each logical tick crossed during continuous forward playback. It is false during initialization, seeks, loops' wrap frames, edit preview, manual evaluation and visual presentation sampling. Outside the logical callback it is false. Existing logical callbacks still run during reconstruction, so bindings can use them to restore state.

### Finish a logical tick on a GameObject

Existing bindings keep their current behavior. To step one simulation from several bindings, use `public override ITlTickEnd TickEnd => world;` on each participating `TlBinding<T>`. Return the same host object for the same world. Collect commands in `Apply` and advance the world in `EndTick`. Remove any extra stepping from clips, markers, Update or presentation sampling. This opt-in lives in `Tl.Unity.Tracks` in the `Tl.Unity` namespace.

| Member on `ITlTickEnd` | Host responsibility |
|---|---|
| `bool TryBeginTicks(TlDirector director, uint rate)` | Reserve the world and start with empty inputs before the first clip or marker. Refuse another owner by returning false. The director reports `BindingError` and releases only the hosts it acquired. |
| `void EndTick(TlDirector director, int tick, uint rate)` | Consume and clear this tick's inputs once after all logical clips and markers. The rate is ticks per second. Tick zero, gaps and each tick crossed by a forward seek all count. Repeating the same tick, a paused clock and fractional presentation samples add no steps. |
| `void ResetTicks(TlDirector director)` | Restore initial state and clear pending inputs after receiver resets and before replay from zero. A loop completes the old pass through its final tick first. A backward seek replays through the requested tick. |
| `void ReleaseTicks(TlDirector director)` | Discard pending work and relinquish ownership on stop, director disable, graph replacement or rebind. A replacement acquires the world again and replays from zero. |

Each sequence resolves its clip and marker receivers once and groups hosts by reference in first receiver order. A disabled or missing input submits nothing. A host with another active input still receives ticks. When all its inputs are inactive or its Behaviour is disabled, the host misses ticks but retains the reservation until release. Bind again after changing hosts, removing inputs or interrupting a stateful host. Destroyed Unity hosts receive no calls. Keep ownership on the host, check the delivering director, and make release safe during callbacks. A director stopped or disabled by a callback cancels the remaining deliveries for that sequence.

### Presentation clock

Add `[TlPresentation]` alongside `[TlClip]` on a visual clip struct. Implement `Tl.Unity.ITlPresentationSampler` on the assigned `TlBinding<T>`. Select the clip in Timeline and choose **Presentation Clock** in its Inspector or set `((TlClip)clip.asset).Clock = PresentationClock.Interpolated`. Only capable clip types expose this option. The zero value **Logical** keeps the original tick path. Older assets and JSON without a clock use Logical. Re-export opted-in timelines with matching tools before making a player build.

`SamplePresentation(in PresentationSample sample, ReadOnlySpan<byte> payload)` reads the original unblended value with `MemoryMarshal.Read<T>(payload)` during the call. Use `sample.Seconds` for a pose, `sample.Weight` for its contribution. Resolve each input by receiver, Track and Clip. Overlap supplies an independent clock per input and skips zero weights. Use the current evaluation's contributions only. Keep movement, root motion, gameplay and events in the existing logical callbacks. A missing sampler falls back to ordinary ticks.

* **Interpolated** follows fractional director time in the active tick window. Use it for smooth poses at the project rate.
* **Unity Scaled** and **Unity Unscaled** integrate the corresponding Unity frame delta times the signed playback speed. The latter ignores Unity timeScale while the director plays. A director pause freezes both. Timeline activation still controls the window. The sampler owns the animation's loop or hold when its local time reaches the end.
* Seek, manual evaluation, loop and rewind use the current director offset. Stop, graph release and rebind discard the clock. Restore a saved logical position by seeking before resuming. Clear presentation state in ResetState. A skipped evaluation on a disabled receiver invalidates its local clock. Its next visible sample uses the current offset. The director ignores nested Seek and mixer evaluation during a presentation callback. Schedule transport changes after evaluation.

For Entities, read the routed blob by ref from the receiver's timeline slot. Cache `root.ClockAt(trackIndex, clipStartTick, pairKey)` at activation for each authored input, including both sides of a blend. Include the routed asset, playback slot and generation, track, baked track/clip pair key and authored start in the identity. The two-argument lookup returns Logical at pair-qualified starts. Rebake pre-release timelines with shared starts from source. Read `root.TickRate` and keep a mutable `PresentationTime` per input. Call `Sample(clock, localTicks, rate, scaledDelta, unscaledDelta, rebase)` with fractional ticks and signed seconds, zero deltas when paused, rebase on discontinuities. Drop inactive inputs. The optional library bridge owns the presentation job and visible writes.

At the project tick rate (60 by default) the host rounds start and end times to the nearest tick, includes start and excludes end. A clip lasts at least one tick. The first clip wins an overlap unless the clip implements `IBlend<T>`. The callback gets the absolute tick, offset from the earliest currently playing clip start and length through the latest currently playing clip end. For clips [30,60) and [45,75), ticks 40, 50 and 65 report 10/30, 20/45 and 20/30 respectively. Start is `within == 0`. End is `within == length - 1`. Marker data uses the same typed bindings and a length of one tick. Repeated evaluation of the same tick emits nothing. A forward jump processes each crossed tick including markers. Rewind calls `ResetState()` and reconstructs state from zero through the requested tick. Keep preview effects reversible. Stop, graph destruction and host disable release captured state. Disabled targets skip clip and marker delivery. They still receive `ResetState()` on rewind, loop and release so a later pass starts clean. Editing Bindings in the Inspector resets the previous targets and replays to the graph clock on the next evaluation. Call `Bind` for immediate replacement or to refresh a changed mirror. A reported loop completes the previous pass through its final tick before restarting.

On Tl Director, Fixed Length cuts off playback before the end tick, including on a loop. A clip crossing the cut keeps its authored blend and length. Markers at or beyond the cut never fire.

ECS baking and export keep the full clip and marker range. At 60 Hz, a one-second cut loops Tl Director after tick 59. A clip ending at 1.5 seconds makes the ECS loop 90 ticks long, so markers at 59 and 61 both fire. The baker warns when the durations differ. For matching playback, extend Fixed Length to cover every clip end and one tick beyond the last marker, or move the content inside the cut. For GameObject loops, keep Tl Settings at **Stop** and set Playable Director to **Loop**. For ECS loops, select **Loop** in Tl Settings.

A `TlText` field delivers the key from `TlText.Of(text)`. The GameObject host has no baked string table. Map known keys in your receiver or use the ECS library for text lookup. Without Entities, the generator emits serialized clip and marker mirrors. Kind, state and `[TimelineSystem]` declarations need Entities to generate jobs and systems.

Missing bindings name the required type in `BindingError` and the Console. The ordinary host reads serialized values through `TlClipData.WriteClip`. Supply the GameObject behavior in the receiver. Entity component writes, baker services, generated kind jobs, entity parameters, cross-timeline starts and ECS channels require the Entities host. Build at least one active Tl track for the mixer and split long timelines before 65,535 ticks.

Open the track on its **Tl Director** to edit values for GameObject playback. The clip Inspector disables the parameter list and **Chain…** there. If a field already has a link, choose **Use baked value** for that field to remove the link and keep the typed value. This edits the shared Timeline asset. Undo restores the link. Open the same Timeline through an Entities director to edit its links.

Use an unmuted Tl Track containing a clip even for marker-driven playback. Without a mixer, check the Playable Director Inspector or `BindingError`. Keep Tl Settings at **Stop**, clear **Next**, set channel to zero and use literal field values. Choose Loop or Hold on the Playable Director. The host reports unsupported transitions, channels, parameter chains and assigned timeline references when binding. Use Entities for generated systems and kind jobs. The plain import generates clip and marker mirrors for typed receivers.

## ECS projects and upgrades

Keep `com.unity.entities` (6.7.0) and `com.unity.entities.graphics` (7.0.0) in the project manifest when updating an existing ECS project that inherited them through Tl. Unity enables the ECS host automatically when Entities is installed. Graphics supplies the Motion pack and Crowd demo. For a SubScene leave Tl Director off the object. Adding it opts that object into GameObject playback and skips its ECS bake and ECS preview. The demo installers keep the two dependencies explicit.

Then Package Manager > **Tl Unity Playback** > **Samples** > **Hello Tl** > **Import**, menu **Tl Hello > Build Scene**, press **Play**.

## Also in this package

### Preview several actors together

An Editor integration can subscribe to `Tl.Unity.Editor.TlPreview.ScenePreview` to evaluate several interacting actors when the designer scrubs one director. Check the director before doing any work. Return false for directors outside the integration so normal Tl preview still runs. A handled request supplies a `TlPreview.Result` at the requested fixed tick. Only write to the scene if `showOnObject` is true. The read-only `TlPreview.Evaluate` path uses the same registration.

Use `TlPreview.Bake` to bake the common hierarchy into an isolated Editor world. Set `includeEntityGuids` to resolve a source GameObject by its entity ID. `TlPreview.InstallSystems` installs the Tl groups and the requested integration systems in a separate simulation world. `TlPreview.Write` registers the original transform properties with Unity Animation Mode. Dispose cached worlds and blob stores on `PreviewEnded` and unsubscribe on assembly reload. The frame recorder keeps its own single-director behavior.

- [Glossary](Documentation~/GLOSSARY.md): the words Tl uses, in plain language.
- [Go back in time](https://github.com/IAFahim/tl/blob/main/docs/rewind.md): the rewind buffer, rollback and backward play, for .NET and Unity.
- [Prove that your clips go back](https://github.com/IAFahim/tl/blob/main/docs/going-back-tests.md): reference `Tl.Unity.Testing` in your EditMode tests, and tl adds a test that plays every clip forward and back.
- [Rewind and speed](Documentation~/REWIND-AND-SPEED.md): playback speed.
- [Frame recorder](Documentation~/FRAME-RECORDER.md): deterministic capture via **Tools > Tl > Record Frames** or `-executeMethod Tl.Unity.Editor.TlFrameRecorder.RecordFromCommandLine` (PNG pictures require a real graphics device; `-nographics` writes `ticks.csv` only).
- [CHANGELOG](CHANGELOG.md).
- Samples (Package Manager): Hello Tl, Many At Once, Force, Events, Crowd, Stats, Inventory, Demo hub, Motion (listed under Tl Motion Pack), and three player probes (Kinds IL2CPP, Bullets IL2CPP, Scene player) that need the package tests.

MIT. See [LICENSE.md](LICENSE.md).

### Storage and preview lifetime

The director captures the generated unmanaged values once for each graph or `Bind` call. Each window owns its exact-size byte buffer. A receiver reads a value copy through `MemoryMarshal.Read<T>`, which accepts unaligned input. Blending writes a separate local result. Keep each `in` value inside its callback. Sequences belong to one director on the Unity main thread. The fixed pointer into the single library descriptor is valid only for the call to the core playback rules inside evaluation. The descriptor has no external rows, the cursor starts at id 1, and the host rejects an asset whose duration exceeds the cursor width. Graph replacement and disable invalidate the generation before resetting receivers. Callbacks that stop or replace the director cancel the old evaluation.

The warmed host test measures allocations around native director evaluations separately from graph construction. `TlDirectorTests.WarmForwardAndBackwardDirectorSweeps` covers consecutive ticks and repeated backward reconstruction. A reverse seek costs the number of ticks from zero to the destination. Use one active **Tl Track** to drive clip and marker callbacks. The Director controls pause, wrap and end timing. Per-entity chains, channel arbitration, baked timeline references and **Play next** use the SubScene host.
