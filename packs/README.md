# Packs

Ready-made clips with the tracks, kinds and columns that play them. Each pack is one C# file, the same on plain .NET and in Unity.

| Pack | Clips and markers | Writes | In Unity, `com.tl.unity` adds |
|---|---|---|---|
| [Motion](https://github.com/IAFahim/tl.motion/blob/main/Motion.cs) | Move, Step, Scale, Spin, Tint | `Pose` (position, scale, yaw) and `Tint` | a system that shows `Pose` and `Tint` on the object |
| [Stats](Stats/Stats.cs) | Hit, Heal, Poison, Buff | `Health` and `Attack` | a **Tl > Stats** component with the starting values |
| [Inventory](Inventory/Inventory.cs) | Give, Craft, and the Pickup marker | `Bag`, a count for each of 8 items | a **Tl > Bag** component with the starting items |
| [Force](Force/Force.cs) | Force | `Force`, the push of this tick | a system that moves the object by the push |
| [Influence](Influence/Influence.cs) | Aura, Mark | `Emission` | nothing: your own system reads `Emission` |
| [Clock](Clock/Clock.cs) | none | nothing | nothing: Unity's fixed step already counts the ticks |

Clock is not about clips. `FixedSteps` turns elapsed time into a number of ticks, with a cap per frame, for a .NET loop or a server that has no fixed step.

When two Move clips play at once, the one with the higher `Priority` wins. Step, Force, Aura, Hit, Heal and Poison add up. Give with a negative `Count` takes items.

## In Unity

Install the host first, then the packs you want. Package Manager > **+** > **Install package from git URL**:

```
https://github.com/IAFahim/tl.git?path=/unity/com.tl.unity#main
https://github.com/IAFahim/tl.git?path=/packs/Stats#main
```

The other packs have the same address with their own folder name, except Motion, which has its own repository: `https://github.com/IAFahim/tl.motion.git#main`. Their clips are then in the Timeline window's **+** menu. The Motion, Stats and Inventory demos are samples of `com.tl.unity`.

**The host rule.** Every pack except Clock needs `Tl.Core` and `Tl.Unity`, which come with `com.tl.unity`. So their `.asmdef` files compile only while `com.tl.unity` is installed: Unity then sets the define `TL_PACK_UNITY`, and the assemblies ask for it. Without the host a pack's types do not exist. If a pack seems to be missing, look for `com.tl.unity` in the Package Manager. Clock compiles alone. `tests/test_pack_assemblies.py` checks this for every pack.

## In .NET

The packs are not on NuGet. Clone this repository with `--recurse-submodules` (`packs/Motion` is [IAFahim/tl.motion](https://github.com/IAFahim/tl.motion)) and reference the project; it brings `Tl.Core` with it. Motion's project is `packs/Motion.DotNet/Tl.Pack.Motion.csproj`:

```xml
<ProjectReference Include="../tl/packs/Stats/Tl.Pack.Stats.csproj" />
```

The generated system of a pack is named after its assembly, here `TlAuto_Tl_Pack_Stats`:

```csharp
using Tl;
using Tl.Pack.Stats;

using var world = new TimelineWorld(File.ReadAllBytes("stats.tlib"));
using var players = new PlaybackTable(1);
using var kinds = new KindStore(world, players);

kinds.Column<Health>()[0] = new Health { Value = 100, Max = 100 };
players.Start(0, world.Find("duel"));

for (var step = 0; step < 600; step++)
{
    world.Tick(players, true);
    new Tl.Generated.TlAuto_Tl_Pack_Stats().Run(world, players, true);
}
Console.WriteLine(kinds.Column<Health>()[0].Value);
```

This prints `72`. `stats.tlib` is the library of the [stats demo](../demos/stats), baked from the clone:

```sh
dotnet build packs/Stats -c Release
dotnet run --project tools/Tl.Bake -- bake demos/stats/tl.project.json -o stats.tlib \
  --assembly packs/Stats/bin~/Release/net10.0/Tl.Pack.Stats.dll
```

To see a pack play without writing code, run the [stats](../demos/stats), [inventory](../demos/inventory) or [crowd](../demos/crowd) demo.

## What is checked

`dotnet test tests/Tl.Packs.Tests -c Release` runs every pack on .NET. The tests in `packs/<Pack>/Tests` run in Unity and compare the state hash with the one from .NET; Clock's compare its step counts.
