# Go back in time

`RewindBuffer` remembers the last ticks of a game and puts any of them back with one call. Everything tl changed is as it was at that tick: every playback, every value your kinds changed, one-shot hits, timelines that already ended and the ones they were handed over from. Then look around, step back and forth one tick at a time, return to the present, or play on from there.

It is an optional package, on NuGet from `4.0.0-preview.4` on. Give it and `Tl.CSharp` the same version:

```sh
dotnet add package Tl.CSharp --prerelease
dotnet add package Tl.Rewind --prerelease
```

A game that doesn't make a buffer pays nothing for it and needs no extra memory. Two rules changed for every game, with or without a buffer: N steps [back](https://github.com/IAFahim/tl/blob/main/docs/playback-control.md#turning-around) now undo exactly the last N steps, one-shots included, and a timeline remembers which one it was handed over from only when you set `players.KeepHandovers`.

```csharp
using Tl;

using var buffer = new RewindBuffer(players, rewindTicks: 1000).Keep(positions);

world.Tick(players);
new CombatSystem { Healths = healths }.Run(world, players);
buffer.Record();
```

Call `Record()` once after each whole tick. Make the buffer after the `KindStore`. It finds the columns that `kinds.Column<T>()` made by itself. Name your own arrays with `Keep`: the ones you pass to systems, and anything else that should go back with the game.

```csharp
buffer.GoTo(buffer.Now - 40);
buffer.Back();
buffer.Forward(5);
buffer.Return();

buffer.Rewind(buffer.Now - 500);
```

`GoTo` shows an earlier tick and keeps the present, so `Return` brings it back. `Rewind` goes there and plays on from there: the ticks after it are gone.

## The calls

| Call | What it does |
|---|---|
| `new RewindBuffer(players, rewindTicks, maxBytes = 0)` | Makes the buffer and starts it at tick 0. It keeps `rewindTicks` ticks. With `maxBytes`, it drops the oldest ticks sooner to stay within that much memory. |
| `Keep(array)`, `Keep(pointer, count)` | Also remembers your own data. |
| `Leave<T>()` | Leaves one type out, for example one you only draw. |
| `Record()` | Closes a tick. What you change after it belongs to the next tick, also when you look back before you record again. |
| `GoTo(tick)` | Shows that tick. Returns `false` when the buffer doesn't hold it. |
| `Back(ticks = 1)`, `Forward(ticks = 1)` | Steps through the past. |
| `Return()` | Shows the present again, exactly: also what you changed or played while looking is put back. After a reload, see [below](#replacing-the-library-or-the-params-while-looking). |
| `Resume()` | Plays on from the tick you look at, and forgets the ones after it. What you changed while looking stays. |
| `Rewind(tick)` | `GoTo` and `Resume`. |
| `Again(tick, step)` | Goes back and calls `step` until the game is where it was. `Repeating` is `true` meanwhile, so sounds and effects can stay quiet. |
| `Read<T>(entity, tick)` | Reads one old value without going back. |
| `Now`, `Latest`, `Oldest`, `Looking`, `NativeBytes` | Where you are, what it holds and what it takes. |

`Record` throws while you look at the past. Call `Return` or `Resume` first.

## Replacing the library or the params while looking

Publishing a changed library or another `ParamTable` doesn't move the world. You keep seeing the tick you were looking at, and `Looking` stays `true`.

- `Return` brings the present back, exactly. Another `ParamTable` of the same size gets the present's values.
- `Resume` plays on from the tick you see. After a new library or a table of another size the buffer starts again there.
- `GoTo` to another past tick returns `false` after a new library, or a table of another size.

`Return` can't bring the present back in two cases. It then throws an `InvalidOperationException`, changes nothing, and `Resume` still works:

1. The game ticked with the new library, or got another `KindStore`, before you called `Return`.
2. The new `ParamTable` has another size.

Unity differs for the library. There, publishing one while you look at the past returns to the exact present first, `Looking` becomes `false`, and the history starts again at the next recorded tick. If params of another size came with it, the game goes on from the tick it showed. Params alone follow the same rules in both.

Dispose the buffer and the `PlaybackTable` in any order.

## A shot that arrives late

In a multiplayer game a shot can arrive 40 ticks after it was fired. Keep each tick's input, put the shot where it belongs, and play those ticks again:

```csharp
inputs[shot.Tick].Add(shot);
var tick = shot.Tick;
buffer.Again(shot.Tick, () => Step(inputs[tick++]));
```

`Step` applies the input, ticks the game and calls `Record`. The game ends exactly where it would be if the shot had arrived in time, bit for bit. Tests play thousands of late inputs, up to 41 ticks late, and compare every value with a game where each one was on time. For that your own code has to be repeatable: the same input gives the same result.

## Two ways to go back

- **The buffer** puts old values back. It needs no code in your kinds, works for every kind of value, and goes back 1,000 ticks as easily as 40.
- **[Backward play](https://github.com/IAFahim/tl/blob/main/docs/playback-control.md#turning-around)** runs the timelines backward: `Reverse` for one playback, `world.Tick(players, forward: false)` for all of them. It needs no memory and has no limit, and your `Apply` decides what undoing means. It suits effects that add. Use it when going back is part of the game.

## What it doesn't cover

- Values that tl doesn't change and you don't name with `Keep`. Take a snapshot of those yourself.
- Events. `Events<T>` are not raised again when you look at the past. They are when you play on from there.
- `Record` has to come after a whole tick. The buffer can't go back to the middle of one.
- Publishing a changed library starts the buffer again: it holds nothing from before that.
- A new `ParamTable` with another size starts it again too. The values in the table do go back.
- Managed objects. Kept arrays hold unmanaged values.

## What it costs

Measured on one core of a cloud machine, with 4 playbacks per entity, before the last merge of the engine. Measure again before you quote them.

| | 10,000 entities | 100,000 entities |
|---|---:|---:|
| Record one tick | 0.10 to 0.15 ms | 0.63 ms |
| Go back 40 ticks | 0.25 ms | 2.3 ms |
| Go back 1,000 ticks | 1.9 ms | 16.7 ms |
| Return to now | 0.8 ms | 3.5 ms |
| Go back 40 ticks and play them again | 5.0 ms | 50 ms |
| Memory | 104 MB for 2,000 ticks | 243 MB for 1,000 ticks |

Without a buffer there was no cost to measure.

## Where the memory goes

A tick stores the old value of what changed in it, and nothing else. A playback that simply runs on stores nothing at all: its place follows from the clock. Entities that stand still cost no memory. A game where every entity moves on every tick stores every position on every tick, so choose `rewindTicks` for what you need, set `maxBytes`, or leave out what you can work out again.

## How it is tested

`extensions/Tl.Rewind.Tests` plays random games with random commands and compares every component and every playback, bit for bit, with a game that never went back: jumps, single steps back and forward, wrong turns that are taken back, late inputs, library changes and byte limits, up to 2,000 ticks back. `TL_REWIND_SECONDS=600 dotnet test extensions/Tl.Rewind.Tests -c Release` plays more of them. `python3 extensions/Tl.Rewind.Tests/plant_bugs.py` plants 65 bugs one at a time and checks that the tests notice each one. Three of them change no result, and the script says why.

In Unity, add the `TlRewind` component instead. See [Rewind and speed](https://github.com/IAFahim/tl.unity/blob/main/com.tl.unity/Documentation~/REWIND-AND-SPEED.md) in com.tl.unity.
