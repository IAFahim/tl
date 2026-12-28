# Shared by the demos and the samples

Two small packages that the `.NET` demos and the Unity samples of `com.tl.unity` both play. They are test and teaching content. A game keeps its real stats and items in [sv](https://github.com/IAFahim/sv).

| Package | Clips and markers | Writes | In Unity | Used by |
|---|---|---|---|---|
| [Stats](Stats/Stats.cs) | Hit, Heal, Poison, Buff | `Health` and `Attack` | a **Tl > Stats** component with the starting values | [stats demo](../stats), Stats and Scene Player samples |
| [Inventory](Inventory/Inventory.cs) | Give, Craft, and the Pickup marker | `Bag`, a count for each of 8 items | a **Tl > Bag** component with the starting items | [inventory demo](../inventory), Inventory and Scene Player samples |

Hit, Heal and Poison add up. Give with a negative `Count` takes items.

## In Unity

Install `com.tl.unity` first, then the one a sample asks for. Package Manager > **+** > **Install package from git URL**:

```
https://github.com/IAFahim/tl.git?path=/demos/shared/Stats#main
https://github.com/IAFahim/tl.git?path=/demos/shared/Inventory#main
```

Their assemblies compile only while `com.tl.unity` is installed, and the Inspector components also need Entities.

## In .NET

```xml
<ProjectReference Include="../tl/demos/shared/Stats/Tl.Pack.Stats.csproj" />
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

This prints `72`. `stats.tlib` is the library of the [stats demo](../stats), baked from the clone:

```sh
dotnet build demos/shared/Stats -c Release
dotnet run --project tools/Tl.Bake -- bake demos/stats/tl.project.json -o stats.tlib \
  --assembly demos/shared/Stats/bin~/Release/net10.0/Tl.Pack.Stats.dll
```

## What is checked

`dotnet test tests/Tl.Packs.Tests -c Release` runs both on .NET. The tests in `Stats/Tests` and `Inventory/Tests` run in Unity and compare the state hash with the one from .NET.
