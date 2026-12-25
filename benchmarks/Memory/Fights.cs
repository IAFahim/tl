using System.Reflection;
using Fight;
using Tl;

namespace MemoryBench;

static class Scenes
{
    public const string All = "duel,pack,arena,horde,raid,battle", Quick = "horde";
    static readonly Options Chosen = Options.Of(Environment.GetCommandLineArgs());
    static readonly Library Baked = Library.Bake(Chosen);

    public static IScene Open(string shape, double edits) => new Fights(Baked, Shape.Of(shape), Chosen);
}

sealed unsafe class Fights : IScene
{
    readonly FightWorld _fight;
    readonly long[] _at = new long[Phase.Count + 1];

    public Fights(Library library, Shape shape, Options options)
    {
        Name = shape.Name;
        _fight = new(library, shape, options);
        Columns = [.. _fight.ColumnList.Select(c => new KeptBlock(c.Name, c.At, (long)c.Stride * _fight.Fighters))];
    }

    public string Name { get; }
    public TimelineWorld World => _fight.World;
    public PlaybackTable Players => _fight.Players;
    public KindStore Store => _fight.Kinds;
    public IReadOnlyList<Kept> Columns { get; }

    public IEnumerable<nint> Blocks => _fight.Blocks;
    public IEnumerable<object> Events => new[] { "_cues", "_windows" }.Select(name => typeof(FightWorld).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_fight)!);

    public void Step(long tick)
    {
        _fight.Step = (int)tick;
        _fight.Run(_at);
    }

    public void Dispose() => _fight.Dispose();
}
