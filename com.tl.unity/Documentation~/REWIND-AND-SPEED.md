# Rewind and speed: what comes back, and what does not

There are two ways to go back in time. **Backward play** runs your timelines backward and needs no memory. The **[rewind buffer](#the-rewind-buffer)** remembers the last ticks and puts any of them back, whatever your code does with the values.

Three controls for backward play and speed, all in the **Tl Panel** (`GameObject > Tl > Panel`) and in code (`TlRequests`):

- **Reverse** one timeline: that timeline runs backward, the others do not.
- **World rewind** (`World: rewinding`): the whole world runs backward, one tick per step.
- **Speed** per timeline or per channel, 0.25x to 4x (and up to 15.9x in code).

Tl runs the timeline backward for you. Whether *your game state* comes back depends on how you change it. This page is the rule, with what was measured.

## 1. Turning around undoes the tick you turn on

When a playback or the whole world turns around, the first step in the new direction plays the tick it stands on once more, the other way, and stays there. Every step after that moves and plays the tick it lands on. So one step back undoes exactly what the last step played, tick zero included: its clip starts and ends, markers and per-tick values run once more with `frame.Direction` at -1.

Go seven steps up and six back, and your sums and one-shots are what they were after one step. Turning forward again plays the same ticks again.

While going back, the playback's `Tick` reads one higher than it did that many steps ago. A value that is set each tick, such as a pose, therefore holds still for one step when you turn. Steps that a finished playback waited at its end can't be counted back. The [rewind buffer](#the-rewind-buffer) is exact for those too.

A game pulse sent through `KindPulses` applies once. A pulse whose kind is disabled at delivery is dropped. Re-enabling the kind does not replay it.

What happens at the start depends on what you turned:

- **The whole world runs backward:** after as many steps back as the playback has played, everything it did is undone and it stands on its first tick. Going forward again plays it from there. One tick further back is before its start, so the playback is removed: it did not exist yet. Start it again as you did the first time, or use the rewind buffer.
- **Only one timeline runs backward (`Reverse`):** time still runs on, so the playback waits at tick 0 (a looping one wraps) and plays on when you turn it forward.

A slow timeline (0.25x) that turns around before it has played its first tick has nothing to undo, so it undoes nothing.

## 2. A value summed every tick goes back only if you sign it

A track that feeds a kind every tick (`[Feeds]`) is called with a `frame.Direction`: `+1` going forward, `-1` going backward. If your kind **adds** the value, multiply it by `frame.Direction` and rewind subtracts it again:

```csharp
[Feeds(typeof(PushKind))]
public static float3 Evaluate(in TlFrame<PushClip> frame)
    => frame.Clip.Direction * frame.Clip.Strength * frame.Clip.Falloff.Evaluate(frame.Progress) * frame.Direction;
```

Without `* frame.Direction` the value has the same sign both ways, so a rewind keeps adding. The Force demo track has that one factor; without it the cube kept walking forward when you pressed Reverse.

The running sum walks back step by step and is zero again at the start. Adding and subtracting fractions can leave a rounding error in the last digits; whole numbers come back exactly.

## 3. Things you integrate yourself do not come back exactly

`position += force * deltaTime` in your own system runs once per frame, and frame times differ, so going back does not retrace the same steps. The Force cube comes back close, not exact. Use a crossed-tick pulse for fixed effects, and the rewind buffer when you need the exact values back.

## 4. Clamping loses the amount needed to reverse a change

`Health = min(Health + heal, 100)` cannot be undone: after the clamp you no longer know how much was lost. Keep the raw sum in state and clamp when you draw (the Stats pack does this).

## 5. Values that are *set* follow the clip, not history

The Motion pack sets a position, scale, yaw or colour from the clip. Rewind plays each animation backward while the clip is active. It cannot restore the value from before the clip, because setting forgot it (measured: a 625-dancer crowd does not return to its earlier hashes after a rewind). Fine for animation, wrong for a bag.

## Speed

Speed is stored in sixteenths: 16 is 1x, 32 is 2x, 8 is half. A step crosses `(phase + n) / 16` ticks (1.5x crosses 1, 2, 1, 2).

- **Kinds and pulses match 1x:** A playback at any speed applies what 1x applies over the same ticks, forward and backward, across a handover, a loop and a foreign feeder (tests at 0.5x, 1.5x, 2x, 2.5x, 3x, 4x, and `tl run`, Unity and the IL2CPP and CoreCLR players give the same hashes for sped-up scenes).
- **Crossed boundaries in Unity:** `ITlTrack` event methods report the boundaries crossed within a step. A 2x step crossing ticks 7 and 8 reports starts at both ticks when both are authored.

## Quick check before you ship a kind

| Your change | Comes back on rewind? |
|---|---|
| Clip or marker pulse, signed with `frame.Direction` | yes |
| Game pulse | Applies once on delivery |
| Per-tick sum signed with `frame.Direction` | yes |
| Per-tick sum without `frame.Direction` | no, it keeps adding |
| Your own per-frame integration | close, not exact |
| Clamp, min, max in Apply | no |
| Set from the clip (Motion) | follows the clip, forgets what was before it |

All of them come back with the rewind buffer.

## The rewind buffer

Add one component and the world remembers its last ticks:

```csharp
var entity = entityManager.CreateEntity(typeof(TlRewind), typeof(TlRewindRequest));
entityManager.SetComponentData(entity, new TlRewind { Ticks = 1000 });
```

Everything tl changes comes back as it was: every playback, every value your kinds changed, one-shot hits, timelines that already ended. A world without the component pays nothing: no system runs and no memory is used. Remove the component to switch it off again.

Go back with a request. It works from any system or job, and takes effect at the start of the next fixed step:

```csharp
requests.Add(TlRewindRequest.GoTo(buffer.Now - 500));
requests.Add(TlRewindRequest.Back());
requests.Add(TlRewindRequest.Forward(5));
requests.Add(TlRewindRequest.Return());
requests.Add(TlRewindRequest.Rewind(buffer.Now - 40));
```

`GoTo`, `Back` and `Forward` show the past while the present is kept. Timelines stand still until you `Return` to the present, or `Resume` to play on from the tick you look at. `Rewind` is `GoTo` and `Resume` in one: the ticks after it are gone.

`TlRewindBuffer` is on the same entity. It has `Now`, `Latest`, `Oldest`, `Looking` and `NativeBytes`, and the same calls for code on the main thread, which take effect at once. Your own systems keep running while the world looks at the past, so skip the ones that move the game:

```csharp
if (SystemAPI.TryGetSingleton<TlRewindBuffer>(out var buffer) && buffer.Looking) return;
```

### Your own components

The buffer finds what tl changes by itself. Name the components your own systems change, once, when the buffer exists. Buffers, tags and components that you switch on and off work too:

```csharp
buffer.Keep<LocalTransform>().Keep<Ammo>();
```

`Leave<T>` takes a type out. A component that was added or removed since comes back or goes away with the rest.

### Characters that died

A destroyed entity can't be brought back, so destroy with `TlDestroy` in place of `DestroyEntity`:

```csharp
entityManager.TlDestroy(enemy);
commandBuffer.TlDestroy(enemy);
```

The entity and everything in its `LinkedEntityGroup` disappear at once: they are disabled and carry `TlDestroyed`. Going back to a tick where it was alive shows it again, with the same `Entity`. It is destroyed for good when the buffer no longer holds a tick where it lived. Without a buffer, `TlDestroy` destroys at once. Entities that were born after the tick you look at are hidden, and destroyed when you play on from there.

`buffer.Missing` counts entities that should be there and aren't, because something destroyed them another way.

### A shot that arrives late

With netcode, a shot can arrive 40 ticks after it was fired. Go back to its tick, put it in, and play the ticks again:

```csharp
buffer.Again(entityManager, shot.Tick, () => Step(inputs[tick++]));
```

`Step` applies that tick's input and updates your fixed-step systems and `TlRewindRecordSystem`. The world ends exactly where it would be if the shot had arrived in time. `Repeating` is `true` meanwhile, so sounds and effects can stay quiet. tl doesn't need Netcode for Entities for this and doesn't include it. When you use it, its own snapshots bring back the ghost components, and `buffer.Rewind` at the tick it rolls back to brings back tl's.

### What it doesn't cover

- Components that tl doesn't change and you don't name with `Keep`, managed components and shared components.
- `DestroyEntity`. Use `TlDestroy`.
- `TimelineEvent<T>` buffers are empty while you look at the past. Events are raised again when you play on from there.
- Publishing another library starts the buffer again. It holds nothing from before that. If you publish while you look at the past, the world comes back to the present first, exactly as it was, and then takes the new library. This differs from plain .NET, where the world stays in the past until you call `Return` or `Resume`: in Unity a publish rewrites the playbacks of every entity, so the present has to be there when it happens.
- Replacing the parameter table while you look at the past: when the new table has the same size, `Return` writes the present's values into it. When it has another size, the present can't be brought back. `Return` throws and `GoTo` returns `false`. Call `Resume` to play on from the tick you look at. A library published at that moment does this for you.
- An entity that is born again when you play the ticks again is a new `Entity`. Don't keep the old one in your input.
- Changes you make after a fixed step count as part of the next one.

The speed inside Unity is not measured yet. `eng/rewind-bench.sh` measures it.

