# Tl.Params

`tl-params` bakes a [tl](https://github.com/IAFahim/tl) library in which clip fields can take their value from each entity. One timeline then serves a weak and a strong fighter. `tl` bakes everything else, and refuses these fields.

## Try it

```sh
dotnet tool install --global Tl.Params --prerelease
dotnet new console -n Duel
cd Duel
dotnet add package Tl.CSharp --prerelease
mkdir timelines
```

Declare the param in the project and name it in the clip. `default` is what an entity without a value of its own gets; without it that is zero.

`timelines/tl.project.json`:

```json
{ "schema": 1, "tickRate": 60, "timelines": ["*.json"], "params": [ { "name": "power", "type": "float" } ] }
```

`timelines/hit.json`:

```json
{
  "duration": 10,
  "tracks": [ { "namespace": "Tl", "type": "TlNoSettings<Duel.HitClip>", "clips": [
    { "namespace": "Duel", "type": "HitClip", "start": 2, "end": 3,
      "data": { "Amount": { "param": "power", "default": 5 } } } ] } ]
}
```

The clip's code doesn't change. It reads `frame.Clip.Amount` as always.

`Hit.cs`:

```cs
using Tl;

namespace Duel;

[TlClip("Duel/Hit")]
public struct HitClip { public float Amount; }

public struct HitTrack : ITlTrack<HitClip>
{
    [Pulse(typeof(Sum<Damage>), On = ClipEvent.Start)]
    public static Damage Hit(in TlFrame<HitClip> frame) => new() { Taken = frame.Direction * frame.Clip.Amount };
}

[TlState]
public partial struct Damage { public float Taken; }
```

A **layout** lists the params that a group of entities has. `ValuesOf` points at an entity's own numbers, in the order of its layout.

`Program.cs`:

```cs
using Duel;
using Tl;

using var world = new TimelineWorld(File.ReadAllBytes("game.tlib"));
using var players = new PlaybackTable(entityCapacity: 2);
using var kinds = new KindStore(world, players);
using var values = new ParamTable(world.ParamCount, slotsPerEntity: 1, players.EntityCapacity);
players.Params = values.Rows;

const int plain = 0, strong = 1;
var fighter = values.AddLayout([(ushort)world.ParamOf("power")]);
values.SetLayout(strong, fighter);
unsafe { values.ValuesOf(strong)[0] = BitConverter.SingleToInt32Bits(20f); }

players.Start(plain, world.Find("hit"));
players.Start(strong, world.Find("hit"));
for (var i = 0; i < 10; i++)
{
    world.Tick(players);
    new Tl.Generated.TlAuto_Duel().Run(world, players);
}
var damage = kinds.Column<Damage>();
Console.WriteLine($"{damage[plain].Taken} and {damage[strong].Taken}");
```

```sh
dotnet build -c Release -o bin/game
tl-params library timelines --assembly bin/game/Duel.dll --out game.tlib
dotnet run -c Release
```

```
5 and 20
```

- A param is a `float`, an `int` or a `bool` (0 or 1). Enum fields take an `int`. Every value is 32 bits: write an `int` as it is.
- Change a value at any time between two steps.
- `tl-params library` takes `--ids Timelines.g.cs` and `--namespace` like `tl library`. `tl-params dump game.tlib` lists what is chained.
- A kind fed by such a clip runs on slower rules for the entities with values of their own.
- Keep `Tl.Params` and `Tl.CSharp` on the same version.
