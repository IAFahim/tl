# Use tl in a .NET game

This page builds a small fight in a console program and then goes through what a game needs every day. All the code on it is one program: each block goes into the file named above it, and a block for a file that already exists goes at its end. CI builds the page from the packages and compares the output.

Unity has [its own course](../unity/README.md). The clips, tracks, kinds and columns are the same there.

## The project

```sh
dotnet tool install --global Tl.Bake
dotnet new console -n Arena
cd Arena
dotnet add package Tl.CSharp
mkdir timelines
```

This file bakes the timelines after every build that changed a timeline or the code, and puts the library beside the program.

`Directory.Build.targets`:

```xml
<Project>
  <ItemGroup>
    <Timeline Include="timelines/**/*.json" />
  </ItemGroup>
  <Target Name="BakeTimelines" AfterTargets="Build" Inputs="@(Timeline);$(TargetPath)" Outputs="$(OutDir)game.tlib">
    <Exec Command="tl bake timelines -o &quot;$(OutDir)game.tlib&quot; --assembly &quot;$(TargetPath)&quot;" />
  </Target>
  <Target Name="PublishTimelines" AfterTargets="Publish">
    <Copy SourceFiles="$(OutDir)game.tlib" DestinationFolder="$(PublishDir)" />
  </Target>
</Project>
```

Keep `Tl.CSharp` and `Tl.Bake` on the same version ([what a version promises](https://github.com/IAFahim/tl/blob/main/docs/versions.md)). In a team, install the tool per repository (`dotnet new tool-manifest`, then `dotnet tool install Tl.Bake`) and write `dotnet tl` instead of `tl`.

## The code a clip needs

A **clip** is what the designer types. A **track** turns it into a value. A **kind** adds up the values that meet on one entity and writes the result into a **column**, which holds one value per entity. They find each other by type.

`Combat.cs`:

```cs
using Tl;

namespace Arena;

[TlClip("Combat/Hit")]
public struct HitClip { public int Amount; }

public struct HitTrack : ITlTrack<HitClip>
{
    [Pulse(typeof(Damage), On = ClipEvent.Start)]
    public static int Hit(in TlFrame<HitClip> frame) => frame.Direction * frame.Clip.Amount;

    public static void OnClipStart(in TlFrame<HitClip> frame, ref Events<Struck> events)
        => events.Raise(new Struck { Amount = frame.Clip.Amount });
}

[TlClip("Combat/Poison")]
public struct PoisonClip { public int Amount; public int Every; }

public struct PoisonTrack : ITlTrack<PoisonClip>
{
    [Feeds(typeof(Damage))]
    public static int Drain(in TlFrame<PoisonClip> frame)
        => frame.WithinClip % frame.Clip.Every == 0 ? frame.Direction * frame.Clip.Amount : 0;
}

[TlKind(Accepts = KindEntries.Both)]
public struct Damage
{
    public static void Combine(ref int total, in int next) => total += next;
    public static void Apply(in int total, ref Health health) => health.Value -= total;
}

[TlState]
public partial struct Health { public int Value; }

public struct Struck { public int Amount; }
```

- `[Pulse]` sends a value once: at the clip's first tick (`ClipEvent.Start`), its last tick (`End`) or a marker. `[Feeds]` sends one on every tick the clip plays.
- `Accepts` says which of the two a kind takes: `Spans` (from `[Feeds]`, the default), `Pulses` or `Both`.
- With `Combine`, everything that arrives on one tick becomes one total and `Apply` runs once. With `Mode = KindMode.Each` there is no `Combine`, and `Apply` runs for each value.
- An event tells your game that something happened, for a sound or a number on the screen. It changes nothing by itself.
- Multiply by `frame.Direction` whatever should be undone when time runs backward.

`timelines/tl.project.json`:

```json
{ "schema": 1, "tickRate": 60, "channels": ["action"], "timelines": ["*.json"] }
```

`timelines/attack.json`:

```json
{
  "duration": 30, "channel": "action",
  "tracks": [ { "namespace": "Tl", "type": "TlNoSettings<Arena.HitClip>", "clips": [
    { "namespace": "Arena", "type": "HitClip", "start": 12, "end": 13, "data": { "Amount": 10 } } ] } ]
}
```

`timelines/poison.json`:

```json
{
  "duration": 60,
  "tracks": [ { "namespace": "Tl", "type": "TlNoSettings<Arena.PoisonClip>", "clips": [
    { "namespace": "Arena", "type": "PoisonClip", "start": 0, "end": 60, "data": { "Amount": 2, "Every": 10 } } ] } ]
}
```

[JSON format](https://github.com/IAFahim/tl/blob/main/docs/json-format.md) has every key. `tl --json --assembly <path>/Arena.dll` lists the types and fields you can write.

## The loop

`Program.cs`:

```cs
using Arena;
using Tl;

var path = Path.Combine(AppContext.BaseDirectory, "game.tlib");
using var world = new TimelineWorld(File.ReadAllBytes(path));
using var players = new PlaybackTable(entityCapacity: 1000);
using var kinds = new KindStore(world, players);
using var struck = new Events<Struck>(capacity: 64);

var health = kinds.Column<Health>();
health.Fill(new Health { Value = 100 });
var attack = world.Find("attack");
var poison = world.Find("poison");

void Step()
{
    world.Tick(players);
    new Tl.Generated.TlAuto_Arena { Struck = struck.Writer }.Run(world, players);
    foreach (var hit in struck.Drain())
        Console.WriteLine($"entity {hit.Entity.Index} was struck for {hit.Value.Amount}");
}

const int hero = 7;
players.Start(hero, attack);
players.Start(hero, poison);
for (var i = 0; i < 25; i++) Step();
Console.WriteLine($"health {health[hero].Value}");
```

`dotnet run -c Release` prints:

```
entity 7 was struck for 10
health 84
```

- An entity is a row number from 0 up to the capacity. You decide which row is whom.
- A column starts at zero, so set starting values yourself, as `Fill` does here.
- What you ask for (`Start`, `Stop` and so on) happens at the next `Tick`.
- `TlAuto_Arena` is written at build time and named after the assembly. It has a field for each event type and each column, with the name of the type: `Struck` here. When two types share a name, both get their namespace in front, as in `Arena_Struck`. An event field you leave empty drops its events.
- Look timelines up by name. Their numbers change when you add one.

## Everyday tasks

### Ask what is playing

`Program.cs`:

```cs
Console.WriteLine($"attacking {players.IsPlaying(hero, attack)}, poisoned {players.IsPlaying(hero, poison)}");
Console.WriteLine($"poison is at tick {players.TickOf(hero, poison)}");
if (players.Find(hero, channel: 1, out var action))
    Console.WriteLine($"channel 1 plays {world.NameOf(action.Timeline)} and is at tick {action.Tick}");
```

```
attacking True, poisoned True
poison is at tick 24
channel 1 plays attack and is at tick 24
```

`TickOf` is -1 when the entity doesn't play the timeline, and takes the first one when it plays it more than once. `Find` looks in a channel, numbered from 1 in the order of `channels`. A timeline without a channel has channel 0, which `Find` doesn't search. `NameOf` turns the number of a timeline back into its name. `CountOf(entity)` says how many timelines an entity plays.

### Stop, replace and pause

`Program.cs`:

```cs
players.Start(hero, attack);
players.Stop(hero, poison);
Step();
Console.WriteLine($"attacking {players.IsPlaying(hero, attack)}, poisoned {players.IsPlaying(hero, poison)}");
players.Pause(hero, attack);
for (var i = 0; i < 50; i++) Step();
players.Resume(hero, attack);
for (var i = 0; i < 12; i++) Step();
Console.WriteLine($"health {health[hero].Value}");
```

```
attacking True, poisoned False
entity 7 was struck for 10
health 74
```

A channel holds one timeline per entity, so the second `Start` replaced the first attack. Timelines without a channel stack: starting `poison` twice poisons twice. [Playback control](https://github.com/IAFahim/tl/blob/main/docs/playback-control.md) has every verb, speeds and seeking included.

### Do damage from your own code

`Program.cs`:

```cs
var damage = DamageKind.Pulses(kinds);
damage.To(hero, 5);
Step();
Console.WriteLine($"health {health[hero].Value}");
```

```
health 69
```

Each kind that accepts pulses gets such a class, named after it. Take the sender once and keep it. The value goes through `Combine` and `Apply` with everything else of that tick. You can also write the column between two steps: `health[hero].Value = 100`.

### Give a row to a new entity

`Program.cs`:

```cs
players.Reset(hero);
health[hero] = new Health { Value = 100 };
players.Start(hero, poison);
Step();
Console.WriteLine($"health {health[hero].Value}");
```

```
health 98
```

`Reset` forgets the old one without playing the ends of its clips. `StopAll` does play them.

### Switch something on while a clip plays

`While<T>` writes the value on every tick a clip gives one, and zero again when none does. A [paused](playback-control.md) timeline still counts when another one sets the same value, so the value is right again when that one is over. It goes back exactly when the game [plays backward](rewind.md#backward-play). `Set<T>` keeps the last value and `Sum<T>` adds. They are ready-made kinds, so you only write the clip, the track and the column.

`Combat.cs`:

```cs
[TlClip("Combat/Block")]
public struct BlockClip { }

public struct BlockTrack : ITlTrack<BlockClip>
{
    [Feeds(typeof(While<Guard>))]
    public static Guard Hold(in TlFrame<BlockClip> frame) => new() { Up = true };
}

[TlState]
public partial struct Guard { public bool Up; }
```

`timelines/block.json`:

```json
{
  "duration": 40, "channel": "action",
  "tracks": [ { "namespace": "Tl", "type": "TlNoSettings<Arena.BlockClip>", "clips": [
    { "namespace": "Arena", "type": "BlockClip", "start": 5, "end": 20 } ] } ]
}
```

`Program.cs`:

```cs
var guard = kinds.Column<Guard>();
players.Start(hero, world.Find("block"));
for (var i = 0; i < 10; i++) Step();
Console.Write($"guard {guard[hero].Up}, ");
for (var i = 0; i < 20; i++) Step();
Console.WriteLine($"then {guard[hero].Up}");
```

```
guard True, then False
```

### Run at a fixed rate

tl counts ticks, not seconds. Call `Step` as often as `tickRate` says, however long a frame takes:

`Program.cs`:

```cs
var clock = System.Diagnostics.Stopwatch.StartNew();
var steps = 0L;
while (steps < 30)
{
    var due = (long)(clock.Elapsed.TotalSeconds * 60);
    steps = Math.Max(steps, due - 5);
    for (; steps < due; steps++) Step();
    Thread.Sleep(1);
}
```

After a long pause this plays at most 5 ticks and skips the rest, so the game doesn't freeze to catch up.

### Use more cores

`Program.cs`:

```cs
using var workers = new TlWorkers(Environment.ProcessorCount);
world.Tick(players, forward: true, workers);
new Tl.Generated.TlAuto_Arena { Struck = struck.Writer }.Run(world, players, forward: true, workers);
```

The result is the same with any number of workers. The other threads wake up only when more than about 0.1 ms of work is left, so a small world doesn't pay for them. When the last run of the same system had more than about 0.4 ms of work, they wake up at once. Use one set for the whole game, and call `Tick`, `Run` and the verbs from one thread.

### Go back in time

`Program.cs`:

```cs
health[hero].Value = 100;
players.Reset(hero);
players.Start(hero, poison);
for (var i = 0; i < 15; i++) Step();
using var image = new PlaybackImage();
players.Save(image);
var saved = health.ToArray();
for (var i = 0; i < 15; i++) Step();
Console.Write($"health {health[hero].Value}, ");
players.Restore(image);
saved.CopyTo(health);
Console.WriteLine($"back to {health[hero].Value}");
```

```
health 94, back to 96
```

Save the columns together with the image. To go back any number of ticks without doing this by hand, use the package [`Tl.Rewind`](https://github.com/IAFahim/tl/blob/main/docs/rewind.md). `world.Tick(players, forward: false)` plays everything backward instead.

### Save the game to disk

A `PlaybackImage` can't be written to a file. After a step and before you ask for new starts, write down your columns, what plays and at which tick. To load, start each timeline at that tick, play one step and then put the columns back. That step plays the saved tick once more, and the columns undo what it did:

`Program.cs`:

```cs
var file = new List<(string Timeline, int Tick)>();
unsafe
{
    var view = players.View;
    for (var slot = 0; slot < view.SlotCountOf(hero); slot++)
    {
        var playback = view.SlotOf(hero, slot);
        if (playback->Timeline != 0 && (playback->Flags & PlaybackFlags.Stopping) == 0)
            file.Add((world.NameOf(playback->Timeline), view.TickOf(playback)));
    }
}
var savedHealth = health[hero];

players.Reset(hero);
foreach (var (timeline, tick) in file) players.Start(hero, world.Find(timeline), (ushort)tick);
Step();
health[hero] = savedHealth;
for (var i = 0; i < 15; i++) Step();
Console.WriteLine($"{file[0].Timeline} from tick {file[0].Tick}, health {health[hero].Value}");
```

```
poison from tick 14, health 94
```

Start every entity before that one step, and put all columns back after it. Its events are repeats, so don't act on them. This works for timelines that loop, hold or hand over to a `next`, too. A timeline that was stopped or replaced stays in its slot for one more step, marked `Stopping`, so the code leaves it out.

It keeps no pauses, speeds or directions. If your game uses them, save `playback->Flags` and `playback->Rate` too. When you load, call `Reverse` before that one step, and `Pause` and `SetSpeed` after it. A speed that isn't a whole number can then be one tick off. Reading `View` costs time, so don't do it on every step.

### Change a timeline while the game runs

Bake again and hand the new bytes to the world. What plays goes on from its tick:

`Program.cs`:

```cs
world.Reload(File.ReadAllBytes(path));
Step();
Console.WriteLine($"still poisoned {players.IsPlaying(hero, poison)}");
```

```
still poisoned True
```

Look the timeline numbers up again after a reload that added or removed one. After changing the fields of a clip struct, bake again: with an older library the first `Run` throws and names the struct.

### Look inside

```sh
dotnet run -c Release
dotnet build -c Release -o bin/game
tl inspect bin/game/game.tlib attack --pulses
```

The last command lists each one-shot of `attack` with its tick, kind and method. `tl decode game.tlib -o folder --assembly Arena.dll` turns a library back into JSON, and `tl run` plays a [scene file](https://github.com/IAFahim/tl/blob/main/docs/json-format.md) and prints a hash of the result, which is handy in a test.

## What a track method can ask

| `TlFrame<TClip>` | |
|---|---|
| `Clip` | The clip, with the designer's values. |
| `Direction` | `1`, or `-1` when time runs backward. `IsBackward` is the same as a `bool`. |
| `Progress` | `WithinClip / ClipLength`: 0 on the first tick, just under 1 on the last. |
| `WithinClip`, `ClipLength` | Ticks since the clip began, and how many it has. |
| `Tick` | The timeline's tick. |
| `TrackIndex` | Which track of the timeline this is. |
| `Has(FrameFlags.Interrupted)` | The clip ends early, because something stopped or replaced its timeline. |

A clip field can take its value from each entity: see [`Tl.Params`](../tools/Tl.Params/pack-readme.md). It can also be a `TlCurve` (16 numbers, read with `Evaluate(frame.Progress)`), a `TlText` (read with `world.Text(...)`), an enum, a `TimelineId` or a struct of your own. A marker is a struct at one tick: write `struct Step : IMarker<StepMark>` with a `[Pulse(..., On = ClipEvent.Marker)]` method that takes `in MarkerFrame<StepMark>`.

## When something is off

| You see | Do this |
|---|---|
| The bake can't find a type | Build first. Write the namespace and type as `tl --json` lists them. A track is `TlNoSettings<Namespace.Clip>` in the namespace `Tl`. |
| `Timelines` or a kind's sender class doesn't exist yet | `tl library` writes `Timelines.g.cs`, which the first build doesn't have. Use `world.Find`. A sender exists for kinds that accept pulses. |
| "rebake the library" | The library is older than the code. Build again. |
| Two clips on one track don't add up | They blend, or the first one counts. Put them on two tracks. |
| A start in the middle plays too much or too little | A clip that covers the tick you start at sends its start pulse there, but raises no `OnClipStart`. A clip that is already over doesn't play at all. |
| A value stays after its clip | A kind writes only when a clip feeds it. Use `While<T>`, or give the kind an `Idle(ref Column column)`. |
| An event never arrives | Give its field of the generated system the `Writer` of your `Events<T>`. A field left empty drops its events. |
| A start does nothing | `Find` gave 0 because no timeline has that name, or the entity already plays 256: look at `players.DroppedStarts`. |
