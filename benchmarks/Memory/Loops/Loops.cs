using KindFeatures;
using KindPure;
using Tl;

namespace MemoryBench;

static class Scenes
{
    public const string All = "10000x4,10000x40,50000x100,1000000x1,1000000x4", Quick = "10000x4";

    public static IScene Open(string shape, double edits)
    {
        var parts = shape.Split('x');
        return new Loops(int.Parse(parts[0]), int.Parse(parts[1]), edits);
    }
}

sealed class Loops : IScene
{
    const int Lasts = 30;
    static readonly Library Baked = Library.Of(new LibraryPlan());

    readonly int _rows, _active, _edits;
    readonly Motion[] _motion;
    readonly Stamina[] _stamina;
    readonly Health[] _health;
    readonly WalkStat[] _walk;
    readonly JumpPower[] _jump;

    public Loops(int rows, int active, double edits)
    {
        (_rows, _active, _edits) = (rows, active, (int)(edits / 100 * rows));
        (_motion, _stamina, _health, _walk, _jump) = (new Motion[rows], new Stamina[rows], new Health[rows], new WalkStat[rows], new JumpPower[rows]);
        Array.Fill(_walk, new WalkStat { Value = 1 });
        Array.Fill(_jump, new JumpPower { Value = 1 });
        Array.Fill(_health, new Health { Value = 1_000_000 });
        World = new(Baked.Bytes);
        Players = new(rows, active + (_edits > 0 ? 2 : 0));
        var reach = new ulong[rows];
        Array.Fill(reach, (1ul << Baked.Kinds.Length) - 1);
        Store = new(World, Players, Baked.Kinds, reach);
        Columns = [new Kept<Motion>(_motion), new Kept<Stamina>(_stamina), new Kept<Health>(_health)];
        for (var e = 0; e < rows; e++)
            for (var k = 0; k < active; k++) Players.Start(e, Pick(e, k), (ushort)((e * 31L + k * 17) % 30));
    }

    public string Name => $"{_rows}x{_active}";
    public TimelineWorld World { get; }
    public PlaybackTable Players { get; }
    public KindStore Store { get; }
    public IReadOnlyList<Kept> Columns { get; }

    public IEnumerable<nint> Blocks => [];
    public IEnumerable<object> Events => [];

    static ushort Pick(int entity, int k) => (ushort)(1 + (entity * 7L + k * 13) % Baked.Timelines.Length);

    (int Entity, ushort Timeline) Edit(long tick, int n)
    {
        var any = (ulong)(tick * 1_000_003 + n) * 0x9E3779B97F4A7C15;
        any ^= any >> 29;
        var entity = (int)(any % (ulong)_rows);
        return (entity, Pick(entity, _active + (int)(any >> 40) % 50));
    }

    public void Step(long tick)
    {
        for (var n = 0; n < _edits; n++)
        {
            var (entity, timeline) = Edit(tick, n);
            Players.Start(entity, timeline);
            if (tick < Lasts) continue;
            (entity, timeline) = Edit(tick - Lasts, n);
            Players.Stop(entity, timeline);
        }
        World.Tick(Players);
        new Movement { Motion = _motion, WalkStat = _walk, JumpPower = _jump, Stamina = _stamina }.Run(World, Players);
        new Vitals { Health = _health }.Run(World, Players);
    }

    public void Dispose()
    {
        Store.Dispose();
        Players.Dispose();
        World.Dispose();
    }
}
