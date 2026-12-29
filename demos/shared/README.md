# Shared by the demos and the samples

Two small packages that the `.NET` demos and the Unity samples of `com.tl.unity` both play. They are test and teaching content. A game keeps its real stats and items in [sv](https://github.com/IAFahim/sv).

| Package | Clips and markers | Writes | In Unity | Used by |
|---|---|---|---|---|
| [Stats](Stats/Stats.cs) | Hit, Heal, Poison, Buff | `Health` and `Attack` | a **Tl > Stats** component on a GameObject or a baked actor | [stats demo](../stats), Stats and Scene Player samples |
| [Inventory](Inventory/Inventory.cs) | Give, Craft, and the Pickup marker | `Bag`, a count for each of 8 items | a **Tl > Bag** component on a GameObject or a baked actor | [inventory demo](../inventory), Inventory and Scene Player samples |

Hit, Heal and Poison add up. Give with a negative `Count` takes items.

## In Unity

Install `com.tl.unity` first, then the one a sample asks for. Package Manager > **+** > **Install package from git URL**:

```
https://github.com/IAFahim/tl.git?path=/demos/shared/Stats#main
https://github.com/IAFahim/tl.git?path=/demos/shared/Inventory#main
```

Both packages work in a GameObject project with `com.tl.unity` and Timeline. If the project also uses Entities, a baker takes the same starting values into a SubScene.

### Play Stats on a GameObject

1. Install Tl and `com.tl.pack.stats` from the first Git URL above. Add **Tl Director** to an empty GameObject and create a Timeline on its Playable Director.
2. Select the hero. Use **Add Component > Tl > Stats > Hit**. Unity adds **Tl Stats** to the same object. Leave its starting Health, Max Health and Attack at 100, 100 and 10. Add **Heal**, **Poison** and **Buff** from the same submenu for those tracks.
3. Add **Stats > Hit** in the Timeline, bind that track's header to the hero and add a Tl clip. Set **Amount** to 12. Scrubbing through its first tick changes the hero's health to 88. Bind the other Stats tracks to the same hero and add their clips.
4. In game code, keep a reference to `TlPacks.Stats.TlStatsAuthoring`. Read `CurrentHealth` and `CurrentAttack` after the Director evaluates. Use `MaxHealth` to draw a meter. Healing can go above that value and damage can take health below zero. The inspector keeps the starting numbers, which the Entities baker also uses.

Hit and Heal fire once on entry. Poison starts on entry and repeats every **Every** ticks while active. Zero or a negative interval turns it off. Buff adds its bonus on the first active tick and removes it on the last active tick. A one-tick buff adds and removes the same amount together. Overlapping clips on one track share a start and end. Put simultaneous bonuses on separate tracks if both should count.

Use one Director per receiver component. Two Directors can share the same hero when they drive different components. Assign another track target and call `TlDirector.Bind()` to release the old binding and replay the current time on the new target. Pausing holds the current values. Stop, disabling the Director and wrapping restore the authored starting values for the affected clips. Disabling a clip receiver removes its own contribution. Re-enable it and call `Bind()` to replay missed ticks. A backward seek restores the starting values and replays the pass to the requested tick.

The GameObject check runs all 600 ticks of the duel. The three hits, poison and heal use the demo's values. A literal +10 Buff starts at tick 100 and ends before tick 550, matching the uninterrupted bonus after the two Haste requests on the Entities host. At steps 200, 450 and 600 the readouts are 64/20, 53/20 and 72/10. The same 600 health, base attack and bonus triples give hash `12183504288633381751` in the portable and GameObject fixtures. Use the Entities sample for the live Haste refresh at ticks 100 and 250. Channel changes and game pulses need that host.

### Play Inventory on a GameObject

1. Install Tl and `com.tl.pack.inventory` from the second Git URL above. Create a Timeline with a **Tl Director**. On the backpack add **Tl > Inventory > Give**, **Craft** and **Pickup**. Each uses the same **Tl Bag** beside it. Enter the starting counts there.
2. Add an **Inventory > Give** track and drag the backpack onto the track's binding field. Set **Item** to **Wood** and **Count** to `5`. Scrubbing past the start of that clip adds five Wood once. A negative count takes items.
3. Bind an **Inventory > Craft** track to the backpack. Set its clip to take four Wood and produce two Planks. Check the first tick of that clip. Wood falls to one. On its last active tick Plank becomes two. A one-tick craft does both at once. Counts can go negative, so check availability in your own game before offering a craft.
4. Add a **PickupMarker** to the Craft track and set **Item** to **Gem** and **Count** to `1`. It goes to that track's target. For a marker in the top marker row, drag **Tl Pickup** into the Tl Director's binding list or call `director.Bind(pickup)`. Another object can receive just that marker. Keep at least one clip on an unmuted Tl track in the Timeline. Markers alone do not start a GameObject graph.
5. Read `TlPacks.Inventory.TlBagAuthoring.CurrentBag` for the live counts. A backward seek replays the pass from the beginning, including tick zero. Stop resets the director's contributions. To change targets midway, change the track binding and call `Bind()` again, including any receivers for the top marker row. The previous bag releases its items and the new one receives the pass up to the current tick.

Keep one director per binding. Disabling a receiver clears just its changes. The GameObject test follows the .NET and entity Loot Run through 450 forward steps, 450 steps back and 600 forward steps. To reach the state before tick zero it stops the director. The eight counts match on every step and give hash `4305616236187878948`. At the end Wood is 1, Stone 3, Plank 2, Potion 1, Sword 1, Coin 10, Key 0 and Gem 1. For a negative-speed world or durable ownership of game items use the entity playback and your own game state.

## In .NET

```xml
<ProjectReference Include="../tl/demos/shared/Stats.DotNet/Tl.Pack.Stats.csproj" />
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
dotnet build demos/shared/Stats.DotNet -c Release
dotnet run --project tools/Tl.Bake -- bake demos/stats/tl.project.json -o stats.tlib \
  --assembly demos/shared/Stats.DotNet/bin~/Release/net10.0/Tl.Pack.Stats.dll
```

## What is checked

`dotnet test tests/Tl.Packs.Tests -c Release` runs both on .NET. The tests in `Stats/Tl.Pack.Stats.Tests` and `Inventory/Tl.Pack.Inventory.Tests` run in Unity and compare the state hash with the one from .NET.
