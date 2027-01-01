# Go back in time

`RewindBuffer` remembers the last ticks of a game and puts any of them back with one call. Everything tl changed is as it was at that tick: every playback, every value your kinds changed, one-shot hits, timelines that already ended and the ones they were handed over from. Then look around, step back and forth one tick at a time, return to the present, or play on from there.

This is the whole guide, for .NET and for [Unity](#in-unity). In .NET the buffer is an optional package, `Tl.Rewind`. A game that doesn't make a buffer pays nothing for it and needs no extra memory. Two rules changed for every game, with or without a buffer: N steps [back](#backward-play) now undo exactly the last N steps, one-shots included, and a timeline remembers which one it was handed over from only when you set `players.KeepHandovers`.

## Two ways to go back

- **The buffer** puts old values back. It needs no code in your kinds, works for every kind of value, and goes back 1,000 ticks as easily as 40.
- **[Backward play](#backward-play)** runs the timelines backward. It needs no memory and has no limit, and your `Apply` decides what undoing means. It suits effects that add. Use it when going back is part of the game.

## In .NET

The package is on NuGet from `5.0.0` on. Give it and `Tl.CSharp` the same version, and update them together. When they differ, NuGet warns (NU1608) or fails (NU1107), and such a game can break while it runs.

```sh
dotnet add package Tl.CSharp
dotnet add package Tl.Rewind
```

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

### The calls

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

### Replacing the library or the params while looking

Publishing a changed library or another `ParamTable` doesn't move the world. You keep seeing the tick you were looking at, and `Looking` stays `true`.

- `Return` brings the present back, exactly. Another `ParamTable` of the same size gets the present's values.
- `Resume` plays on from the tick you see. After a new library or a table of another size the buffer starts again there.
- `GoTo` to another past tick returns `false` after a new library, or a table of another size.

`Return` can't bring the present back in two cases. It then throws an `InvalidOperationException`, changes nothing, and `Resume` still works:

1. The game ticked with the new library, or got another `KindStore`, before you called `Return`.
2. The new `ParamTable` has another size.

Unity takes the library another way, see [the table](#where-unity-differs-from-net).

Dispose the buffer and the `PlaybackTable` in any order.

### A shot that arrives late

In a multiplayer game a shot can arrive 40 ticks after it was fired. Keep each tick's input, put the shot where it belongs, and play those ticks again:

```csharp
inputs[shot.Tick].Add(shot);
var tick = shot.Tick;
buffer.Again(shot.Tick, () => Step(inputs[tick++]));
```

`Step` applies the input, ticks the game and calls `Record`. The game ends exactly where it would be if the shot had arrived in time, bit for bit. Tests play thousands of late inputs, up to 41 ticks late, and compare every value with a game where each one was on time. For that your own code has to be repeatable: the same input gives the same result.

## In Unity

Add one component and the world remembers its last ticks. There is nothing to call after a tick:

```csharp
var entity = entityManager.CreateEntity(typeof(TlRewind), typeof(TlRewindRequest));
entityManager.SetComponentData(entity, new TlRewind { Ticks = 1000 });
```

A world without the component runs no rewind system and uses no memory for it. Remove the component to switch it off again.

Go back with a request, from any system or job. It takes effect at the start of the next fixed step:

```csharp
requests.Add(TlRewindRequest.GoTo(buffer.Now - 500));
requests.Add(TlRewindRequest.Back());
requests.Add(TlRewindRequest.Return());
requests.Add(TlRewindRequest.Rewind(buffer.Now - 40));
```

`TlRewindBuffer` is on the same entity. It has `Now`, `Latest`, `Oldest`, `Looking` and `NativeBytes`, and the same calls for the main thread, which take the `EntityManager` first and take effect at once: `buffer.GoTo(entityManager, buffer.Now - 40)`. One old value: `buffer.TryRead<Health>(entity, tick, out var health)`. Your own systems keep running while the world looks at the past, so skip the ones that move the game:

```csharp
if (SystemAPI.TryGetSingleton<TlRewindBuffer>(out var buffer) && buffer.Looking) return;
```

**Motion.** When the Motion presentation pack is installed and the buffer tracks `Pose`, it also records `LocalTransform` and `SpinOnTopOfRest` on tracked entities. This keeps the displayed position and the Step anchor together across a rewind. It records the lists Motion keeps for backward play too. An explicit `Keep<LocalTransform>()` also includes entities that only have a transform.

**Picked actors.** A timeline that starts a child on another actor remembers which child it started. The rewind buffer records those routes by default, even when the owner has no playback of its own. After a rewind, stopping the owner stops its child without stopping an unrelated play on the same actor. `Leave<TlPickedRun>()` opts out. Changing the recorded types starts a new history; it cannot recover routes missing from an earlier recording.

**Your own components.** Name the ones your systems change, once: `buffer.Keep<LocalTransform>().Keep<Ammo>();`. Buffers, tags and components that you switch on and off work too. `Leave<T>` takes a type out. A component that was added or removed since goes back with the rest.

**Characters that died.** Destroy with `TlDestroy`, on the `EntityManager` or a command buffer, in place of `DestroyEntity`. The entity and its `LinkedEntityGroup` disappear at once with the `EntityManager`, and at the end of the fixed step with a command buffer. They come back as the same `Entity` when you go to a tick where they were alive. They are destroyed for good when the buffer no longer holds such a tick. `buffer.Missing` counts entities that something destroyed another way.

**A shot that arrives late.** Put it in that tick's input, and play those ticks again:

```csharp
var tick = shot.Tick;
buffer.Again(entityManager, shot.Tick, () => Step(inputs[(int)tick++]));
```

`Step` applies that tick's input and updates your fixed-step systems and `TlRewindRecordSystem`. tl doesn't need Netcode for Entities. If you use it, its snapshots bring back the ghost components, and `buffer.Rewind` brings back tl's.

### Where Unity differs from .NET

| | .NET | Unity |
|---|---|---|
| Recording | you call `Record()` after each tick | a system does it after each fixed step |
| Going back | takes effect at once | a request waits for the next fixed step, a call on the main thread does not |
| Entities | rows of a table, always there | made and destroyed: use `TlDestroy`. An entity that is born again when you play ticks again is a new `Entity`, so don't keep the old one in your input |
| Events while you look back | not raised | `TimelineEvent<T>` buffers are empty |
| Publishing a library while you look back | you stay in the past until `Return` or `Resume` | the world returns to the exact present first, then takes the library |
| Not covered | managed objects | managed components, shared components and `DestroyEntity` |

## Backward play

In .NET, `players.Reverse(entity, timeline, true)` turns one playback around and `world.Tick(players, forward: false)` the whole world. In Unity, use `requests.Reverse(timeline, true)`, or `Forward = false` on the `TimelineStep` singleton. The **Tl Panel** (`GameObject > Tl > Panel`) has both: **Reverse** for one timeline and **World: rewinding** for all.

N steps back undo exactly the last N steps. When a playback or the whole world turns around, the first step in the new direction plays the tick the playback stands on once more, the other way, and stays on it. From the next step on it moves again and plays the tick it lands on.

After seven steps forward, six steps back leave only what the first tick did, and a seventh leaves nothing. One-shots count like everything else, tick zero included: clip starts and ends, markers and pulses run again with `frame.Direction` at -1. Turning forward again is the mirror image, so N steps back and N forward leave the world as if it had never turned.

- **Other speeds:** the step that turns plays as many ticks as the last step did, which can be none, one or several. If you also change the speed, the undo is exact when the speeds are played back in the opposite order. Where 1x meets a slower speed it can be off by part of a tick.
- **A `While<T>` value,** and one that is set by your own kind with `[TlKind(Sets = true)]`, depends only on which ticks are done. After seven steps forward and one back it is what it was after six. On that step the clip's method gets the tick before the one that was undone, so `frame.Tick` is the tick whose value shows, and `frame.Direction` is -1. A playback that starts at its end and plays backward undoes its last tick first, so it begins with the value of the tick before that. [A few cases](#where-while-is-not-exact) are not exact.
- **Other values that are set on each tick,** with `Set<T>` or your own kind without `Sets`, such as a pose, hold still for one step at the turn. While going back, `Tick` is one higher than it was that many steps ago.
- **The world clock** stands still on the step where the world turns.
- **A seek, a start or a stop** in between forgives that tick: it is not undone.
- **A slow playback that turns before its first tick has played** doesn't undo that tick, because it never happened. It moves away from it.
- **What can't be counted back:** the steps a finished playback waited at its end, and a playback that was removed.

### At the start of a timeline

- **The whole world runs backward.** After as many steps back as the playback has played, all it did is undone and it stands on its first tick. Forward again plays it from there. One tick further back it did not exist yet, so it is removed. Start it again as you did the first time, or use the buffer.
- **One playback runs backward (`Reverse`).** Time still runs on, so it waits at tick 0 (a looping one wraps) and plays on when you turn it forward.

### Which values come back

The buffer brings back every value it keeps. Backward play brings back what your kind can undo:

| Your change | Comes back? |
|---|---|
| Clip or marker pulse, multiplied by `frame.Direction` | yes |
| Sum added on every tick, multiplied by `frame.Direction` | yes. Whole numbers exactly, fractions can leave a rounding error in the last digits |
| Sum added on every tick without `frame.Direction` | no, it keeps adding |
| Pulse sent by game code | no, it applies once |
| `position += force * deltaTime` in your own system | close, not exact |
| Clamp, min or max in `Apply` | no. Keep the raw sum and clamp when you draw |
| Value set with `While<T>`, or with a kind that has `Sets = true` and an `Idle` | yes, exactly, except in [a few cases](#where-while-is-not-exact) |
| Value set with `Set<T>` or another kind of your own, such as a pose | follows the clip one step late, and forgets what was there before it, unless your library remembers it. In Unity the Motion pack does, see [Going back](https://github.com/IAFahim/tl.motion#going-back) |

### Where `While` is not exact

This is for `While<T>` and for kinds with `Sets = true`. In these cases going back shows another value than going forward did:

- **The first lap of a loop, when the game doesn't remember handovers.** Going backward at tick zero then shows the loop's last tick even when the loop has just started. With a [rewind buffer or `KeepHandovers`](#going-back-through-a-handover) it is exact: the value there is the default.
- **Two playbacks of one entity that don't play the same number of ticks in each step,** such as 0.5x next to 1x, or 1x next to 2x. The value shows only the playbacks that took part in the last tick of the step. So when both set the same value, it can change while both clips are on, forward too, and going back it changes on other steps. It is exact when both have the same whole-number speed, such as 1x, or the same speed and started on the same step. One playback alone goes back exactly at any speed that stays the same, until it has ended and is removed.
- **A method that reads other values of the entity.** The result is exact when those values change earlier in the same step, for example through a kind with a lower `Order`. A value that changes later in the step isn't undone yet when the method reads it.

The mixed-speed behavior is tracked in [issue 908](https://github.com/IAFahim/tl/issues/908).

### Going back through a handover

A playback that runs backward past the start of a `Next` timeline returns to the timeline before it only when the table remembers handovers. To enable history in .NET, set `PlaybackTable.KeepHandovers = true` or pass `keepHandovers: true` when creating an `OnDemandTable`. In Unity, put a `TlKeepHandovers` component on an entity. A rewind buffer enables history for its `PlaybackTable` or Unity world. With history off, the successor's tick zero follows the same rules as a fresh start. See [At the start of a timeline](#at-the-start-of-a-timeline).

With it, a slot keeps at most four motion records. A forward `Next` handover records the predecessor and its terminal tick. When the successor loops, its completed wraps share one count. Rewind unwinds those wraps before returning to the predecessor. When a fifth record arrives, it replaces the oldest. Rewinding beyond the retained history parks the playback at tick zero. Seek, reset and a successful start clear the slot’s history and pending pulses.

When you go backward at tick zero of a non-looping successor, `While<T>` samples the last tick of the predecessor kept in that slot's history. In Unity the entity must still have the entry buffers and active components the predecessor requires. An instance key identifies a playback for requests. When going backward across a fresh start or an unavailable predecessor ends the last contribution, the running `While<T>` kind writes the default value.

The same history counts the laps of a loop that sets a value on its last tick. Going backward at its tick zero, `While<T>` shows that last tick while laps remain, and then the predecessor's value or the default. A loop that goes backward past its own start counts laps below zero, so going forward again is exact too. A seek starts the count again, and so does turning history on after the loop started or publishing a changed library. No other loop is counted.

A counted loop costs nothing with history off. With it on, .NET keeps 160 to 320 bytes for it from its first lap on, and a rewind buffer about as much again. A lap stores nothing in the .NET buffer, because it follows from the clock. When all of 50,000 entities played such a loop of 60 ticks, going forward and going back 8 ticks to play them again took as long as without the count, within 2%. A tick played backward took 0.33 ms instead of 0.11 ms, because .NET takes a lap off one entity at a time there. Unity counts every lap that way, in both directions. A game without such loops replayed 40 ticks about 3% slower than before laps were counted.

## What the buffer doesn't cover

- Values that tl doesn't change and you don't name with `Keep`. Take a snapshot of those yourself.
- Events. `Events<T>` are not raised again when you look at the past. They are when you play on from there.
- `Record` has to come after a whole tick. The buffer can't go back to the middle of one.
- Publishing a changed library starts the buffer again: it holds nothing from before that.
- A new `ParamTable` with another size starts it again too. The values in the table do go back.
- Managed objects. Kept arrays hold unmanaged values.

## What the buffer costs

A tick stores the old value of what changed in it, in pieces of 4 bytes, and nothing else. A component where one `float` changed costs that `float` and a few bytes that say where it was. In Unity the pieces are larger in a component over 256 bytes, such as 8 bytes in one of 300. The same goes for the items of a `DynamicBuffer`, and a list that grows costs a few bytes for its old length. Now and then a tick stores a whole component or list, so that a long jump doesn't have to read every tick in between. A playback that simply runs on stores nothing at all: its place follows from the clock. Entities that stand still cost no memory. A game where every entity moves on every tick stores every position on every tick, so choose `rewindTicks` for what you need, set `maxBytes`, or leave out what you can work out again.

Without a buffer nothing is stored and a tick costs what it did. [Performance and memory](https://github.com/IAFahim/tl/blob/main/docs/performance.md#what-going-back-in-time-costs) has the figures for whole fights and for looping tests, in .NET and Unity: recording a tick, going back, returning, playing again, and the memory of all of it next to full snapshots.

## How it is tested

`extensions/Tl.Rewind.Tests` plays random games with random commands and compares every component and every playback, bit for bit, with a game that never went back: jumps, single steps back and forward, wrong turns that are taken back, late inputs, library changes and byte limits, up to 2,000 ticks back. `TL_REWIND_SECONDS=600 dotnet test extensions/Tl.Rewind.Tests -c Release` plays more of them. `python3 extensions/Tl.Rewind.Tests/plant_bugs.py` plants 90 bugs one at a time and checks that the tests notice each one. Three of them change no result, and the script says why.
