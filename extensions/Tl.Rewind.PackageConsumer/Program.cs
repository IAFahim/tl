using Tl;

using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "game.tlib")));
using var players = new PlaybackTable(entityCapacity: 4);
using var kinds = new KindStore(world, players);
var places = new Game.Place[4];
using var buffer = new RewindBuffer(players, rewindTicks: 100).Keep(places);

players.Start(2, world.Find("walk"));
for (var i = 0; i < 50; i++) Step();
var now = places[2].X;

if (!buffer.GoTo(buffer.Now - 40)) return 1;
var past = places[2].X;
buffer.Return();
if (places[2].X != now) return 2;

buffer.Rewind(buffer.Now - 25);
var rewound = places[2].X;
for (var i = 0; i < 25; i++) Step();
if (places[2].X != now) return 3;

Console.WriteLine($"{now} {past} {rewound}");
return 0;

void Step()
{
    world.Tick(players);
    new Game.MoveSystem { Places = places }.Run(world, players);
    buffer.Record();
}

namespace Game
{
    [TlState] public partial struct Place { public float X; }

    [TlClip("Game/Go")] public struct GoClip { public float Rate; }

    [TlKind]
    public struct GoKind
    {
        public static void Combine(ref float total, in float next) => total += next;
        public static void Apply(in float total, ref Place place) => place.X += total;
    }

    public struct GoTrack : ITlTrack<GoClip>
    {
        [Feeds(typeof(GoKind))] public static float Go(in TlFrame<GoClip> frame) => frame.Clip.Rate;
    }

    [TimelineSystem]
    public ref partial struct MoveSystem
    {
        public Span<Place> Places;
    }
}
