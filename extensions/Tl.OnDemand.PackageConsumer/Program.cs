using Tl;

using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "game.tlib")));
using var table = new OnDemandTable<Game.Unit>(world, entityCapacity: 10, rewindTicks: 20);
table.Write(3, new Game.Life { Value = 100 });
table.Write(3, new Game.Speed { Value = 2 });
table[3].Start(world.Find("walk"));
for (var i = 0; i < 25; i++) table.Tick();
var late = table.Read<Game.Unit>(3);
table.Rewind(5);
var early = table.Read<Game.Unit>(3);
if (table.Read<Game.Life>(3, ahead: 20).Value != late.Life.Value) return 1;
Console.WriteLine($"{late.Life.Value} {late.Place.X} {early.Life.Value} {early.Place.X}");
return 0;

namespace Game
{
    [TlState] public partial struct Life { public int Value; }
    [TlState] public partial struct Speed { public float Value; }
    [TlState] public partial struct Place { public float X; }

    [TlClip("Game/Drip")] public struct DripClip { public int By; }
    [TlClip("Game/Go")] public struct GoClip { public float Rate; }

    [TlKind]
    public struct DripKind
    {
        public static void Combine(ref int total, in int next) => total += next;
        public static void Apply(in int total, ref Life life) => life.Value -= total;
    }

    [TlKind]
    public struct GoKind
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Place place, in Speed speed) => place.X += total * speed.Value;
    }

    public struct DripTrack : ITlTrack<DripClip>
    {
        [Feeds(typeof(DripKind))] public static int Drip(in TlFrame<DripClip> frame) => frame.Clip.By;
    }

    public struct GoTrack : ITlTrack<GoClip>
    {
        [Feeds(typeof(GoKind))] public static float Go(in TlFrame<GoClip> frame) => frame.Clip.Rate;
    }

    [OnDemand]
    public partial struct Unit
    {
        public Life Life;
        public Place Place;
        public Speed Speed;
    }
}
