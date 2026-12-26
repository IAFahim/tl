# On-demand values

`OnDemandTable` works out a value when something reads it. A tick only moves the clock and handles the entities you changed, so its cost doesn't depend on how many entities play. Rewinding a few ticks costs only the entities that changed in them.

It is an optional package, [`Tl.OnDemand`](#set-it-up). Code that doesn't use it runs exactly as before. `Health` and `Force` below come from the [packs](https://github.com/IAFahim/tl/tree/main/packs), which you copy into your game; your own `[TlState]` structs work the same.

```csharp
using Tl;
using Tl.Pack.Force;
using Tl.Pack.Stats;

[OnDemand]
public partial struct Fighter
{
    public Health Health;
    public Force Force;
}
```

```csharp
using var world = new TimelineWorld(library);
using var table = new OnDemandTable<Fighter>(world, entityCapacity: 100_000, rewindTicks: 8);

table.Write(hero, new Health { Value = 100 });
table[hero].Start(Timelines.Poison);
for (var i = 0; i < 5; i++) table.Tick();

var health = table.Read<Health>(hero);
table.Rewind(table.Now - 3);
```

`Fighter` lists the components your kinds change, plus the ones their `Apply` reads. The kinds, tracks and markers are the ones you already have, the packs' included.

## When not to use it

Start with a `PlaybackTable`. Its tick is fast enough that this table saves time only when you read very few values and change very few entities on each tick: [the numbers](#what-it-costs) show where that turns. A read costs more than the same entity costs in the [every-tick engine](https://github.com/IAFahim/tl/blob/main/docs/playback-control.md), because a read finds its place in each playing timeline while a tick only takes the next step. Keep these on a `PlaybackTable`:

- Poses, tints and anything else you draw every frame for most entities.
- Kinds whose `Apply` clamps, compares or multiplies the value it changes, like health that stops at a maximum. They don't build here.
- Games where more than one or two entities in a thousand start, stop or change a timeline on each tick, unless they also go back in time.
- Games that need `Events<T>`, `OnClipStart`, `OnClipEnd` or parameters.

It pays for rollback netcode, which goes back and plays the same ticks again, and when nearly every entity is waiting and nobody looks at it: economy and cooldown timers, and damage over time on a large server where you read a few units. It also takes less memory.

One game can use both. Give each its own entities or its own timelines.

## The calls

| Call | What it does |
|---|---|
| `new OnDemandTable<T>(world, entityCapacity, slotsPerEntity = 4, rewindTicks = 0, keepHandovers = false)` | Makes the table. An entity can play more than `slotsPerEntity` timelines, up to 256; the extra ones take memory of their own. `keepHandovers` remembers `Next` handovers, up to [four motion records](https://github.com/IAFahim/tl/blob/main/docs/rewind.md#going-back-through-a-handover), so that a reversed timeline can go back through them. Earlier previews always did: pass `true` if your game relies on it. Without it the timeline stops at its own first tick, or goes on looping if it loops, like on a [`PlaybackTable`](https://github.com/IAFahim/tl/blob/main/docs/playback-control.md). `Rewind` doesn't need it. |
| `table[entity].Start(...)` | Every verb in [Playback control](https://github.com/IAFahim/tl/blob/main/docs/playback-control.md). They apply at the next `Tick`, in the order you sent them. |
| `table.Tick()` | Moves one tick forward. |
| `table.Now` | Ticks done so far. |
| `table.Read<T>(entity)` | The component's value after the last tick. `Read<Fighter>` gives the whole struct. |
| `table.Read<T>(entities, values)` | The same for many entities, faster than one by one. |
| `table.Reader<T>()` | A small struct that reads one component: `reader[entity]` gives what `Read<T>(entity)` gives. It holds pointers and nothing managed, so a [job](#in-a-job) can carry it. Take a new one after every `Tick`, `Write`, `Rewind` or `Dispose`: an old one may point at freed memory. |
| `table.Read<T>(entity, ahead)` | The value `ahead` ticks from now if nothing else is sent. It leaves out requests that no `Tick` has applied yet. |
| `table.Write(entity, value)` | Sets a component now. Kinds carry on from it. |
| `table.Rewind(tick)` | Back to how everything stood right after that tick. It undoes every `Write` and request since, so send them again, corrected, and tick on. It reaches back `rewindTicks` ticks, 0 unless you ask for more. |
| `table.IsPlaying(entity, timeline)`, `CountOf`, `Slots` | What an entity plays now. |
| `table.DroppedStarts`, `table.NativeBytes` | Starts refused because an entity already plays 256 timelines, and the memory held. |

Different threads can read at the same time (reading `ahead` from several at once can allocate). `Tick`, `Write`, `Rewind` and sending requests need the table to themselves. Reading never changes a later value, so two machines that read at different times stay equal.

If a track's code throws during a `Tick`, that tick didn't happen: every value and playback stays as it was, and the requests sent for it are dropped.

A table counts up to 2,147,483,647 ticks, more than a year at 60 a second. The `Tick` after that throws.

A replaced library is picked up at the next `Tick`, like on a `PlaybackTable`. That tick is then the earliest one you can go back to: `Rewind` to a tick before it throws. A table throws `ObjectDisposedException` after `Dispose`.

## Which kinds work

A value can be worked out later only if the code behind it doesn't depend on the tick before. The build checks that in the source of every kind that changes a listed component. It follows `Apply`, `Idle`, `Combine`, the `[Feeds]` and `[Pulse]` methods, `Blend` and what they call, and picks the way to read:

- **It replaces the value.** The last tick that touched it decides. `Set<T>`, `While<T>`, positions, tints and forces.
- **It adds a share of the total.** Damage, healing, bonuses, items, `Sum<T>`: `Combine` adds the numbers up, and `Apply` adds that total, or the total times a number. The number can come from another listed component when both have the same type. Fractions that add up to more than about 16 million along one timeline are added tick by tick, so a read costs more the longer nobody read.
- **It adds something else worked out from the total.** The strongest boost, a capped total, `if (total > 4) ore.Hits++`, or a total in a smaller number type than the component. With one such timeline on an entity a read costs the same as above. With more, a read looks through the ticks since that entity's last read.

Setting a flag beside any of these works, like `pose.Has |= 1`. So do local variables, `if`, `switch`, early returns and your own helper methods. Whatever the check can't follow is a build error at that line, never a wrong value: a component changed inside a loop, a component handed to a generic or virtual method, a changing static field, a call into code whose source isn't in the project, a method that changes the shared state it is called on, like the next number of a shared random generator.

This is what it looks like:

```text
error TLGEN206: Kind 'Game.Heal' can't be read on demand: it looks at 'health.Value', a value that it
changes itself, so every tick depends on the one before. Change that, or play the timelines that feed it on a
PlaybackTable.
```

The check needs the source, so declare the `[OnDemand]` struct in the project that declares the kinds. Any project can then use it. The kinds in tl's own packs are known and work from everywhere. A `static readonly` table is taken as fixed.

A project built later can add kinds that this check never saw. A library that feeds such a kind is refused when it loads, because its changes would be missed. If the kind changes none of these components, name it: `[OnDemand("Client.Sparkle")]`.

| Code | Problem |
|---|---|
| `TLGEN201` | The struct isn't a top-level partial struct of 1 to 63 component fields. |
| `TLGEN202` | A kind needs a component the struct doesn't list, is in a `Group`, or isn't public. |
| `TLGEN203` | A kind adds to a field that can't be reached from the struct's project, like a private one. |
| `TLGEN204` | A track's `[Feeds]` or `[Pulse]` method depends on more than time, or isn't public. |
| `TLGEN205` | No kind changes any of the listed components, or more than 64 do. |
| `TLGEN206` | A kind can't be worked out later, or two kinds of the struct depend on each other. |

A kind that divides by its total, or throws for some other reason while the table works out a library's values, stops the load with its name, the timeline and the tick.

## What differs from the every-tick engine

- Whole numbers are identical. Fractions differ, and the gap grows with time: the every-tick engine rounds after every addition and this one rounds once. A `float` that gains 0.1 on each of 216,000 ticks, an hour at 60 a second, ends at 21553.2 on a `PlaybackTable` and at 21600 here. Don't mix the two engines where two machines have to agree on a fraction. In the tests a `float` stays within one rounding of its largest value for each tick that passed, and a `double` within two. Adding numbers far larger than the value itself can widen that, and so can a `double` field fed by a `float` total. Dividing by a component that is zero gives infinity or NaN, but not always the same one.
- `Tick` only goes forward. Use `Rewind`, or `Reverse` on a timeline.
- `Events<T>` consumers don't run, parameters keep their authored defaults, and there is no `Pulses<T>(kind).To(entity, value)` for values your game sends itself. Use `Write` for those.
- An `Apply` that throws can do so from a `Read`, because that's where it runs. An overflow in `checked` code can wrap instead of throwing.
- Kinds of different packs run in the order of their `Order`, then their name. That only matters when they change the same component.

## In a job

`table.Read<T>(entity)` needs the table, which a Burst job can't hold. Take a reader for the component you need, give it to the job, and finish the job before you change the table:

```csharp
[BurstCompile(FloatMode = FloatMode.Strict)]
unsafe struct ReadHealth : IJobParallelFor
{
    [NativeDisableUnsafePtrRestriction] public OnDemandReader<Fighter, Health> Reader;
    [ReadOnly] public NativeArray<int> Visible;
    [WriteOnly] public NativeArray<Health> Values;

    public void Execute(int i) => Values[i] = Reader[Visible[i]];
}

table.Tick();
new ReadHealth { Reader = table.Reader<Health>(), Visible = visible, Values = values }.Schedule(visible.Length, 64).Complete();
```

Any number of jobs may hold readers of one table, also for the same entities. With `FloatMode.Strict` the values are the same bits as in .NET, as long as your kinds only add, subtract, multiply, divide and take square roots. `MathF.Sin` or `MathF.Pow` in a kind can round differently in Burst.

## Set it up

```sh
dotnet add package Tl.CSharp
dotnet add package Tl.OnDemand
```

The package is on NuGet from `5.0.0` on. Give it and `Tl.CSharp` the same version, and update them together. When they differ, NuGet warns (NU1608) or fails (NU1107), and such a game can break while it runs. With a `Tl.CSharp` from before `5.0.0` the build fails in generated code.

A game that builds tl from source references the projects instead:

```xml
<ItemGroup>
  <ProjectReference Include="extensions/Tl.OnDemand/Tl.OnDemand.csproj" />
  <ProjectReference Include="extensions/Tl.OnDemand.Gen/Tl.OnDemand.Gen.csproj" ReferenceOutputAssembly="false" OutputItemType="Analyzer" />
</ItemGroup>
<PropertyGroup>
  <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
</PropertyGroup>
```

It targets `net10.0` and `netstandard2.1`, uses no reflection and allocates nothing once warm. `com.tl.unity` doesn't contain it yet: [`eng/unity/ondemand`](https://github.com/IAFahim/tl/blob/main/eng/unity/ondemand/README.md) puts its sources into a Unity project and reads values in Burst jobs.

## What it costs

[Performance and memory](https://github.com/IAFahim/tl/blob/main/docs/performance.md#values-on-demand) has the figures of both tables side by side, for 10,000 to 1,000,000 entities. In short:

- A tick on which nothing changes costs nanoseconds, however many entities play.
- Reading costs more than stepping, so the table stops paying early. The last two rows of the figures say from which share of the entities on. A sum of whole numbers, like `Health`, is the cheap case. A kind where the timeline with the highest priority sets a speed that is added up, like `Motion`, is the slowest one to read.
- Starting and stopping something costs more than on a `PlaybackTable` too.
- Going back is where it wins. `Rewind` costs only the entities that changed in the ticks it goes back over, before you read anything. Reading every value afterwards can turn that around in a large world.
- In Unity, one Burst job reads 1.6 to 2.6 times as fast as the same C# without Burst. Reading every entity in jobs on 12 threads is 4 to 6 times as fast again. The [table](https://github.com/IAFahim/tl/blob/main/eng/unity/ondemand/README.md#results) has the numbers.
- A read that goes over hundreds of timelines chained with `Next` in one go is slow: 0.2 ms for 900 of them, 2 ms for 3,000. A chain that comes back to its start costs up to five times that, however many laps went by.
- Going back further costs memory only for the entities that changed, and far less than one `PlaybackTable.Save` image for each tick.

`dotnet run -c Release --project extensions/Tl.OnDemand.Bench -- --rows 10000 --active 40` measures it on your machine; `--arm rewind --rewind 1000` measures going back a long way.

## How it is checked

`extensions/Tl.OnDemand.Tests` runs random libraries and random commands on this table and on the every-tick engine, and compares every component and every playback on every tick: starts, stops, seeks, reverse, speeds, pauses, channels, keys, chains, loops, holds, markers, resets, writes, library swaps, rewinds, reads ahead and gaps of thousands of ticks. Other runs go back up to 1,000 ticks, in jumps and one tick at a time, and must match a table that never went back, bit for bit. `TL_ONDEMAND_SEEDS=100 dotnet test extensions/Tl.OnDemand.Tests -c Release` runs more of them. `python3 extensions/Tl.OnDemand.Tests/plant_bugs.py` plants 82 bugs one at a time and checks that the tests notice each one. `ProofCases.txt` holds more than 400 small kinds, most of them written to trick the build check: each is either refused or matches the every-tick engine.
