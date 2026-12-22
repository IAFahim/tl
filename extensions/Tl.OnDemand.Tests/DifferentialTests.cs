using Arena;
using Tl;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed class Match : IDisposable
{
    readonly Random _random;
    readonly Shape _shape;
    readonly int _entities;
    readonly double _tolerance;
    readonly Today _today;
    readonly Rows<ArenaView> _arena;
    readonly Rows<PureView> _pure;
    readonly Rows<PackView> _pack;
    readonly Rows<PoseView> _pose;
    readonly List<ushort>[] _known;
    public readonly List<string> Log = new();
    int _tick;

    public double Worst => Math.Max(Math.Max(_arena.Worst, _pure.Worst), Math.Max(_pack.Worst, _pose.Worst));

    public Match(Shape shape, int entities, int slots, int rewind = 0, double tolerance = 0)
    {
        _shape = shape;
        _random = new Random(shape.Seed * 31 + 7);
        _entities = entities;
        _tolerance = tolerance;
        var library = Libraries.Random(shape);
        _today = new Today(library, entities, slots);
        _arena = new(library, entities, slots, rewind);
        _pure = new(library, entities, slots, rewind);
        _pack = new(library, entities, slots, rewind);
        _pose = new(library, entities, slots, rewind);
        _known = new List<ushort>[entities];
        for (var e = 0; e < entities; e++)
        {
            _known[e] = new();
            _today.Pure[e].Walk.Value = 1 + e % 3;
            _today.Pure[e].Jump.Value = 1 + e % 2;
            _today.Pack[e].Health.Value = 100;
            _today.Push(e);
            _pure.Table.Write(e, _today.Pure[e].Walk);
            _pure.Table.Write(e, _today.Pure[e].Jump);
            _pack.Table.Write(e, _today.Pack[e].Health);
        }
    }

    void Send(int entity, string text, Action<Requests> command)
    {
        Log.Add($"{_tick}:{entity} {text}");
        command(_today.World.Requests(_today.Players).For(entity, -1));
        command(_arena.Table[entity]);
        command(_pure.Table[entity]);
        command(_pack.Table[entity]);
        command(_pose.Table[entity]);
    }

    public void Command(int e)
    {
        var line = _known[e].Count == 0 ? (ushort)1 : _known[e][_random.Next(_known[e].Count)];
        var channel = (byte)_random.Next(1, _shape.Channels + 2);
        switch (_random.Next(24))
        {
            case < 8:
                line = (ushort)_random.Next(1, _shape.Timelines + 1);
                _known[e].Add(line);
                var at = (ushort)(_random.Next(2) == 0 ? 0 : _random.Next(_shape.Longest));
                var key = _random.Next(4) == 0 ? (uint)_random.Next(1, 5) : 0;
                Send(e, $"start {line} at {at} key {key}", r => r.Start(line, at, key));
                break;
            case 8: Send(e, $"stop {line}", r => r.Stop(line)); break;
            case 9: Send(e, $"stop channel {channel}", r => r.StopChannel(channel)); break;
            case 10: if (_random.Next(4) == 0) Send(e, "stop all", r => r.StopAll()); break;
            case 11: Send(e, $"pause {line}", r => r.Pause(line)); break;
            case 12 or 13: Send(e, $"resume {line}", r => r.Resume(line)); break;
            case 14: { var to = (ushort)_random.Next(_shape.Longest); Send(e, $"seek {line} {to}", r => r.Seek(line, to)); break; }
            case 15 or 16: { var back = _random.Next(2) == 0; Send(e, $"reverse {line} {back}", r => r.Reverse(line, back)); break; }
            case 17: { var speed = (ushort)(_random.Next(3) == 0 ? 16 : _random.Next(0, 70)); Send(e, $"speed {line} {speed}", r => r.SetSpeed(line, speed)); break; }
            case 18: { var speed = (ushort)_random.Next(1, 40); Send(e, $"channel speed {channel} {speed}", r => r.SetChannelSpeed(channel, speed)); break; }
            case 19: { var named = (uint)_random.Next(1, 5); Send(e, $"stop key {named}", r => r.StopInstance(named)); break; }
            case 20: { var to = (ushort)_random.Next(_shape.Longest); Send(e, $"seek channel {channel} {to}", r => r.SeekChannel(channel, to)); break; }
            case 21: { var back = _random.Next(2) == 0; Send(e, $"reverse channel {channel} {back}", r => r.ReverseChannel(channel, back)); break; }
            case 22: { var pause = _random.Next(2) == 0; Send(e, $"pause channel {channel} {pause}", r => { if (pause) r.PauseChannel(channel); else r.ResumeChannel(channel); }); break; }
            default: if (_random.Next(8) == 0) Send(e, "reset", r => r.Reset()); break;
        }
    }

    public void Tick(int oneIn, int readOneIn = 1)
    {
        for (var e = 0; e < _entities; e++)
            for (var n = _random.Next(oneIn) == 0 ? 1 + _random.Next(3) : 0; n > 0; n--) Command(e);
        _today.Tick();
        _arena.Table.Tick();
        _pure.Table.Tick();
        _pack.Table.Tick();
        _pose.Table.Tick();
        _tick++;
        for (var e = 0; e < _entities; e++) if (readOneIn == 1 || _random.Next(readOneIn) == 0) Compare(e);
    }

    readonly List<string>[] _trace = Enumerable.Range(0, 64).Select(static _ => new List<string>()).ToArray();
    public string Trace(int e) => string.Join("\n", _trace[e]);
    void Compare(int e)
    {
        _trace[e].Add($"{_tick} today {_today.Arena[e].Shield.Strength} demand {_arena.Table.Read<ArenaView>(e).Shield.Strength} {Slots(_arena.Table, e)}");
        var wrong = _arena.Differs(_today.Arena[e], _arena.Table.Read<ArenaView>(e), _tolerance)
            ?? _pure.Differs(_today.Pure[e], _pure.Table.Read<PureView>(e), _tolerance)
            ?? _pack.Differs(_today.Pack[e], _pack.Table.Read<PackView>(e), _tolerance)
            ?? _pose.Differs(_today.Pose[e], _pose.Table.Read<PoseView>(e), _tolerance);
        if (wrong == null) return;
        var log = Log.Where(line => line.Split(' ')[0].EndsWith(":" + e, StringComparison.Ordinal)).TakeLast(12);
        Assert.Fail($"seed {_shape.Seed} tick {_tick} entity {e}: {wrong}\n{string.Join("\n", log)}\nslots: {Slots(_arena.Table, e)}");
    }

    public static string Slots(OnDemandTable<ArenaView> table, int e)
    {
        var slots = new Playback[32];
        var count = table.Slots(e, slots);
        return string.Join("; ", slots.Take(count).Select(static s => $"line {s.Timeline} tick {s.Tick} {s.Flags} rate {s.Rate} phase {s.Phase} channel {s.Channel}"));
    }

    public void Dispose()
    {
        _today.Dispose();
        _arena.Dispose();
        _pure.Dispose();
        _pack.Dispose();
        _pose.Dispose();
    }
}

public sealed class DifferentialTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void RandomCommandsGiveTodaysValuesOnEveryTick(int seed)
    {
        using var match = new Match(new Shape(seed), 24, 4, tolerance: 1e-3);
        for (var tick = 0; tick < 400; tick++) match.Tick(12);
    }
}
public sealed class DebugTests
{
    [Fact]
    public void Trace()
    {
        using var match = new Match(new Shape(7), 24, 4, tolerance: 1e-3);
        for (var tick = 0; tick < 13; tick++) match.Tick(12);
        try { match.Tick(12); } catch (Exception) { }
        throw new Exception(match.Trace(18));
    }
}
