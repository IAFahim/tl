# Demo H: a crowd of 625 (no engine)

`dance.json` (120 ticks, loops) is the Unity Crowd demo's dance on the Motion pack: two hops (`Move`, ticks 0-30 and 60-90), one spin
(`Spin`, 30-60) and a red-to-yellow glow (`Tint`, the whole loop). `crowd.scene.json` puts 625 dancers on a 25 x 25 grid; each starts
the dance at its own tick, `(x * 7 + z * 11) % 120`, so the field ripples. At step 300 the whole world runs backward for 120 steps, then
forward again. `make_crowd.py` writes `dance.json`, `tl.project.json` and the scene.

## Run it

```sh
dotnet build packs/Motion.DotNet -c Release
dotnet run --project tools/Tl.Bake -- run demos/crowd/crowd.scene.json --steps 600 --checkpoints 150 \
  --assembly packs/Motion.DotNet/bin~/Release/net10.0/Tl.Pack.Motion.dll
```

The Motion pack now writes each absolute clip's target on its last tick. Existing dance files use the same keys. To keep a pulse smooth, split it into two clips with opposite endpoints and a rising ease on each. A single triangular ease can jump back to the target on the final tick. Use the new checkpoints below when comparing updated clients and servers.

| Step | Running hash |
|---|---|
| 150 | 5757853526201358503 |
| 300 | 3102900473566384015 |
| 450 | 13734267214361596210 |
| 600 | 16020710923590891551 |

## What this shows, and what it does not

Every dancer is one playback; the hash covers all 625 playbacks and their `Pose` and `Tint` after every step, so one wrong dancer anywhere
changes it. The same JSON gives the same hashes in Unity (Burst jobs), where `packs/Motion/Tl.Pack.Motion.Tests/MotionSceneTests.cs` runs it against
`crowd.tlib`, the library `tl bake demos/crowd/tl.project.json` writes (a test keeps the two equal).

Motion sets values (a position, a yaw) instead of adding to them, so a rewind cannot restore a value from before a clip: after the
backward run the crowd does not return to the hashes of the same ticks going forward. That is how the pack is written, not a Tl
limit: the [rewind buffer](../../docs/rewind.md) brings back such values too. The Inventory test rewinds its scripted sequence to an
empty bag. The scene keeps the rewind so both hosts are checked on the backward path too.

For speed (ns per entity at 10,000 and 100,000 dancers) see the Unity Crowd demo.

## A second host in 55 lines

`Server/Program.cs` is a game-server style host: it uses only `Tl.Core`, the pack and `crowd.tlib`. No Unity, no JSON, no CLI, no
`Tl.Gen.Tlb`. It places the 625 dancers, starts each at its tick, steps the world and prints the same hash as `tl run`:

```sh
dotnet run --project demos/crowd/Server -c Release -- demos/crowd/crowd.tlib
```

```
crowd server steps=600 dancers=625 hash=16020710923590891551
```

`SceneRunTests.AServerThatUsesOnlyCoreTheLibraryAndThePackGivesTheCrowdHash` keeps it equal.
