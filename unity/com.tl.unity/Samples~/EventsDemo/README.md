# Events demo (G): typed cues drive presentation

Install Entities and Entities Graphics before importing this ECS sample.

A red knight plays a staged combo on a loop. Each Strike clip makes the knight lunge and raises a typed `Strike` cue exactly when the
clip starts. A game job requests the dummy's own **Hurt** reaction timeline (it squashes) and spawns a spark at the height specified by
that cue. Top left: `Cues 7   Hurt requests 7   Sparks 7`.

The practical reason to use a cue is that the designer can retime a reaction or align its effect with the animation without changing
game code. This sample stages a visual reaction; it does not detect hits, resolve damage or modify health. In a full game, gameplay and
its stat system own those decisions and can request TL playback for the accepted result.

## First 10 minutes

1. Package Manager > **Tl Unity Playback** > **Samples** > **Events demo** > **Import**. **Events Demo** opens
   (`Tl > Samples > Build Events Demo` rebuilds it). Press **Play**: three cues every 2 s, a spark and a squash on each.
2. Tick **Events Demo Objects**, select **Knight**, `Window > Sequencing > Timeline`: **Combo** has one **Strike** track with three
   clips. Select **Dummy**: **Hurt** has one **Squash** track.
3. Select a Strike clip and change **Amount** (spark height above the target, in tenths of a metre, clamped to 0–20). Replay to see
   the effect at the new height.
4. Stop Play, add a fourth Strike clip to Combo (right-click the track > **Add Tl Clip**), press Play: one more spark per loop.
5. Read `Scripts/StrikeSystem.cs` (one Burst job consumes the cues and requests the effects).

## Pause, speed and rewind

The **Tl Panel** (Game view) has **Pause**, **Reverse**, **Speed** 0.25x to 4x and **World: rewinding**. Cues are raised only while time
runs forward (`if (frame.Direction > 0)` in `Strike.cs`), so rewinding adds no new cues. It does not take back previously counted
reactions or spawned sparks: these are external presentation effects rather than reversible timeline values.

## What the designer builds

| Asset / object | Content |
|---|---|
| `Combo.playable` | Strike track (`Arena/Strike` in the **+** menu), clips at ticks 20, 50, 80 (10 ticks each): Amount 5, 11, 17 respectively (spark heights 0.5, 1.1, 1.7 m); Reach 0.6. Fixed Length 2 s, When it ends **Loop**. |
| `Hurt.playable` | Squash track (`Arena/Squash`), one 0.3 s clip: Amount 0.35, Shape a bump. When it ends **Stop**. |
| Knight (SubScene) | Playable Director on Combo, Play On Awake. **Arena Attacker**: drag the Dummy into **Target**, `Spark.prefab` into **Spark**, `Hurt.playable` into **Hurt**. |
| Dummy (SubScene) | Playable Director on Hurt, Play On Awake **off** (so Hurt bakes onto it, waiting to be started). **Arena Dummy** enables the squash transform. |
| `Spark.prefab` | A small glowing sphere with **Arena Spark** (Life 0.4 s). |

## What the coder writes

| File | Lines that matter |
|---|---|
| `Strike.cs` | `StrikeClip` (Amount, Reach). `StrikeTrack` feeds the `ArenaLunge` kind (the knight's forward step) and, in `OnClipStart(in TlFrame<StrikeClip>, ref Events<Strike>)`, raises one typed cue with the authored spark height when the clip starts (forward only). Tl adds a `TimelineEvent<Strike>` buffer to the knight by itself. |
| `Dummy.cs` | `SquashTrack` feeds `ArenaSquash` for the Hurt reaction timeline. |
| `StrikeSystem.cs` | Runs last in `TlSimulationGroup`, after Tl applied the tick's kinds. Its job reads the knight's `TimelineEvent<Strike>` buffer and, per cue: `requests.Start(attacker.Hurt)` on the dummy's request buffer and an ECB `Instantiate` of the spark at the authored height relative to the dummy; then clears the buffer. |
| `ArenaAttackerAuthoring.cs` | Bakes `Attacker { Target, Spark, Hurt }`. `TlBaking.GetTimeline(this, authoring.Hurt)` turns the dragged timeline into a `TlTimeline`. |
| `ArenaDummyAuthoring.cs` | Requests a nonuniform dynamic transform so the squash presentation job can write `PostTransformMatrix`. |
| `ArenaPresentation.cs` | Burst jobs: lunge to position, squash to scale, spark fade and destroy. |
| `EventsOverlay.cs` | Reads `Score` for presentation diagnostics. |

The event path: clip start -> `OnClipStart` raises `Strike` into `Events<Strike>` -> Tl writes one record per cue, in order, into the
knight's `TimelineEvent<Strike>` buffer -> the job reads it during `TlSimulationGroup`, after Tl's systems. Tl refills the buffer every
tick, so each cue is seen once. The reaction request and spawned effect are handled by their normal systems.
What not to do: no `SystemBase`, no managed callbacks or `UnityEvent`s, no searching objects by name; drag references into the
authoring components instead.

## Headless acceptance

`Tests/EventsDemoTests.cs` (PlayMode, default world, the built scene) runs 600 Tl steps (10 s) and expects
`TL-DEMO events strikes=15 hurt=15 sparks=15 heightMask=7 ...`. It fails unless there are exactly 15 cues (5 loops x 3), 15 Hurt
requests and 15 sparks, actual reaction playback, all three authored heights observed on real spark entities, no mismatched cue/effect
counts or unexpected effect heights, and no warning or error logged.

Not covered: the same cues compared with the .NET host.
