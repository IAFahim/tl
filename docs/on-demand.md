# On-demand values

`OnDemandTable` works out a value when something reads it. A tick only moves the clock and handles the entities you changed, so its cost doesn't depend on how many entities play. Rewinding a few ticks costs only the entities that changed in them.

It is an optional package, `extensions/Tl.OnDemand`. Code that doesn't use it runs exactly as before.

```csharp
using Tl;

[OnDemand]
public partial struct Fighter
{
    public Health Health;
    public Force Force;
}

using var world = new TimelineWorld(library);
using var table = new OnDemandTable<Fighter>(world, entityCapacity: 100_000, rewindTicks: 8);

table.Write(hero, new Health { Value = 100 });
table[hero].Start(Timelines.poison);
table.Tick();

var health = table.Read<Health>(hero);
table.Rewind(table.Now - 3);
```

`Fighter` lists the components your kinds change, plus the ones their `Apply` reads. The kinds, tracks and markers are the ones you already have, the packs' included.

## When not to use it

Don't use it when you read most values on most ticks. A read costs more than the same entity costs in the [every-tick engine](playback-control.md), because a read finds its place in each playing timeline while a tick only takes the next step. The table below shows where that turns. Keep these on a `PlaybackTable`:

- Poses, tints and anything else you draw every frame for most entities.
- Kinds whose `Apply` clamps, compares or multiplies the value it changes.
- Games that need `Events<T>`, `OnClipStart`, `OnClipEnd` or parameters.

It pays when most entities are off screen, out of range or waiting: health bars of selected units, damage over time on a large server, economy and cooldown timers, and rollback netcode.

One game can use both. Give each its own entities or its own timelines.

## The calls

| Call | What it does |
|---|---|
| `new OnDemandTable<T>(world, entityCapacity, slotsPerEntity = 4, rewindTicks = 0)` | Makes the table. An entity can play more than `slotsPerEntity` timelines, up to 256; the extra ones take memory of their own. |
| `table[entity].Start(...)` | Every verb in [Playback control](playback-control.md). They apply at the next `Tick`, in the order you sent them. |
| `table.Tick()` | Moves one tick forward. |
| `table.Now` | Ticks done so far. |
| `table.Read<T>(entity)` | The component's value after the last tick. |
| `table.Read<T>(entities, values)` | The same for many entities, faster than one by one. |
| `table.Read<T>(entity, ahead)` | The value `ahead` ticks from now if nothing else is sent. |
| `table.Write(entity, value)` | Sets a component now. Kinds carry on from it. |
| `table.Rewind(tick)` | Back to how everything stood right after that tick, and forgets requests not yet applied. Send the corrected requests and tick again. |
| `table.IsPlaying(entity, timeline)`, `CountOf`, `Slots` | What an entity plays now. |
| `table.DroppedStarts`, `table.NativeBytes` | Starts refused because an entity already plays 256 timelines, and the memory held. |

Different threads can read at the same time. `Tick`, `Write`, `Rewind` and sending requests need the table to themselves.

A replaced library is picked up at the next `Tick`, like on a `PlaybackTable`. It also forgets the ticks you could rewind to.

## Which kinds work

The table tries each kind's own `Combine`, `Apply` and `Idle` on values from the loaded library when you make it, and picks the way to read it:

- **It replaces the value.** The last tick that touched it decides. `Set<T>`, `While<T>`, positions, tints and forces.
- **It adds to the value.** Damage, healing, bonuses, items, `Sum<T>`.
- **The strongest one adds.** `Combine` keeps one of its two values, like the highest priority, and `Apply` adds it. With one such timeline on an entity a read costs the same as above. With more, a read looks through the ticks since that entity's last read, 64 at a time.

A kind that does something else is refused when you make the table, by name, with what to do instead. Two kinds that depend on each other's values are refused together.

That check is a trial on 600 random cases, not a proof. A branch that only a rare value reaches, like `if (gold.Value == 123456)`, can slip through. Leave such a kind on a `PlaybackTable`.

Problems the compiler can see are build errors:

| Code | Problem |
|---|---|
| `TLGEN201` | The struct isn't a top-level partial struct of component fields. |
| `TLGEN202` | A kind needs a component the struct doesn't list, is in a `Group`, or isn't public. |
| `TLGEN203` | A component has a field that can't be checked from the struct's project, like a private one. |
| `TLGEN204` | A track's `[Feeds]` or `[Pulse]` method reads a component of the entity, or isn't public. |
| `TLGEN205` | No kind changes any of the listed components. |

## What differs from the every-tick engine

- Whole numbers are identical. Fractions differ by less than one rounding per tick that passed, because the every-tick engine rounds on each tick and this one rounds once.
- `Tick` only goes forward. Use `Rewind`, or `Reverse` on a timeline.
- `Events<T>` consumers don't run, and parameters keep their authored defaults.
- Kinds of different packs run in the order of their `Order`, then their name. That only matters when they change the same component.

## Set it up

```xml
<ItemGroup>
  <ProjectReference Include="extensions/Tl.OnDemand/Tl.OnDemand.csproj" />
  <ProjectReference Include="extensions/Tl.OnDemand.Gen/Tl.OnDemand.Gen.csproj" ReferenceOutputAssembly="false" OutputItemType="Analyzer" />
</ItemGroup>
```

That is for a game that builds tl from source. `dotnet pack extensions/Tl.OnDemand -c Release` makes a package with both parts, for a game that installs `Tl.CSharp`. Its version must match exactly.

It targets `net10.0` and `netstandard2.1`, uses no reflection and allocates nothing once warm. It doesn't run in Burst yet.

## What it costs

NUMBERS

## How it is checked

`extensions/Tl.OnDemand.Tests` runs random libraries and random commands on this table and on the every-tick engine, and compares every component and every playback on every tick: starts, stops, seeks, reverse, speeds, pauses, channels, keys, chains, loops, holds, markers, resets, writes, library swaps, rewinds and reads ahead. `TL_ONDEMAND_SEEDS=100 dotnet test extensions/Tl.OnDemand.Tests -c Release` runs more of them. `python3 extensions/Tl.OnDemand.Tests/plant_bugs.py` plants 27 bugs one at a time and checks that the tests notice each one.
