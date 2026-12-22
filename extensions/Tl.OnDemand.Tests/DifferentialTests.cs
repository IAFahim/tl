using Arena;
using Tl;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed unsafe class Match : IDisposable
{
    readonly Random _random;
    readonly Shape _shape;
    readonly int _entities;
    readonly Today _today;
    readonly Rows<ArenaView> _arena;
    readonly Rows<PureView> _pure;
    readonly Rows<PackView> _pack;
    readonly Rows<PoseView> _pose;
    readonly List<ushort>[] _known;
    public readonly List<string> Log = new();
    readonly List<(int Entity, Action<Requests> Command)> _sent = new();
    readonly List<(List<(int Entity, Action<Requests> Command)> Sent, ArenaView[] Arena, PureView[] Pure, PackView[] Pack, PoseView[] Pose)> _past = new();
    readonly bool _recording;
    int _tick;

    public double Worst => Math.Max(Math.Max(_arena.Worst, _pure.Worst), Math.Max(_pack.Worst, _pose.Worst));

    public Match(Shape shape, int entities, int slots, int rewind = 0, bool recording = false)
    {
        _recording = recording;
        _shape = shape;
        _random = new Random(shape.Seed * 31 + 7);
        _entities = entities;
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
        Order(entity, command);
        _sent.Add((entity, command));
    }

    void Watch(int e)
    {
        _arena.Watch(e, _today.Arena[e]);
        _pure.Watch(e, _today.Pure[e]);
        _pack.Watch(e, _today.Pack[e]);
        _pose.Watch(e, _today.Pose[e]);
    }

    void Order(int entity, Action<Requests> command)
    {
        command(_arena.Table[entity]);
        command(_pure.Table[entity]);
        command(_pack.Table[entity]);
        command(_pose.Table[entity]);
    }

    void Step()
    {
        _arena.Table.Tick();
        _pure.Table.Tick();
        _pack.Table.Tick();
        _pose.Table.Tick();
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
        for (var e = 0; e < _entities; e++) Watch(e);
        Step();
        _tick++;
        if (_recording) _past.Add((new(_sent), [.. _today.Arena], [.. _today.Pure], [.. _today.Pack], [.. _today.Pose]));
        _sent.Clear();
        for (var e = 0; e < _entities; e++) if (readOneIn == 1 || _random.Next(readOneIn) == 0) Compare(e);
    }

    void Compare(int e) => Check(e, _tick, _today.Arena[e], _today.Pure[e], _today.Pack[e], _today.Pose[e], 0);

    void Check(int e, int tick, ArenaView arena, PureView pure, PackView pack, PoseView pose, int ahead)
    {
        var wrong = _arena.Differs(e, arena, _arena.Table.Read<ArenaView>(e, ahead), tick)
            ?? _pure.Differs(e, pure, _pure.Table.Read<PureView>(e, ahead), tick)
            ?? _pack.Differs(e, pack, _pack.Table.Read<PackView>(e, ahead), tick)
            ?? _pose.Differs(e, pose, _pose.Table.Read<PoseView>(e, ahead), tick)
            ?? (tick == _tick && Slots(_arena.Table, e) != Slots(_today.Players, e) ? "playbacks" : null);
        if (wrong == null) return;
        var log = Log.Where(line => line.Split(' ')[0].EndsWith(":" + e, StringComparison.Ordinal)).TakeLast(12);
        Assert.Fail($"seed {_shape.Seed} tick {tick} entity {e}: {wrong}\n{string.Join("\n", log)}\nslots: {Slots(_arena.Table, e)}\ntoday: {Slots(_today.Players, e)}");
    }

    public void Scribble(int e)
    {
        _today.Arena[e].Rage.Level = _random.Next(100);
        _today.Arena[e].Shield.Strength = _random.Next(100);
        _today.Pure[e].Walk.Value = _random.Next(4);
        _today.Pack[e].Health.Value = _random.Next(100);
        _today.Pose[e].Pose.Position.x = _random.Next(100);
        _today.Pose[e].Height.Value = _random.Next(100);
        _today.Push(e);
        Watch(e);
        _arena.Table.Write(e, _today.Arena[e].Rage);
        _arena.Table.Write(e, _today.Arena[e].Shield);
        _pure.Table.Write(e, _today.Pure[e].Walk);
        _pack.Table.Write(e, _today.Pack[e].Health);
        _pose.Table.Write(e, _today.Pose[e].Pose);
        _pose.Table.Write(e, _today.Pose[e].Height);
        Compare(e);
    }

    public void Rewind(int back)
    {
        var target = Math.Max(1, _tick - back);
        _arena.Table.Rewind(target);
        _pure.Table.Rewind(target);
        _pack.Table.Rewind(target);
        _pose.Table.Rewind(target);
        for (; ; target++)
        {
            for (var e = 0; e < _entities; e++) Compare(e, target);
            if (target == _tick) return;
            foreach (var (entity, command) in _past[target].Sent) Order(entity, command);
            Step();
        }
    }

    void Compare(int e, int tick)
    {
        var past = _past[tick - 1];
        Check(e, tick, past.Arena[e], past.Pure[e], past.Pack[e], past.Pose[e], 0);
    }

    public void Foresee(int ahead)
    {
        for (var e = 0; e < _entities; e++)
            _ahead.Add((_arena.Table.Read<ArenaView>(e, ahead), _pure.Table.Read<PureView>(e, ahead), _pack.Table.Read<PackView>(e, ahead), _pose.Table.Read<PoseView>(e, ahead)));
        for (var n = 0; n < ahead; n++) Tick(int.MaxValue);
        for (var e = 0; e < _entities; e++)
        {
            var tick = _tick;
            var (arena, pure, pack, pose) = _ahead[e];
            var wrong = _arena.Differs(e, _today.Arena[e], arena, tick) ?? _pure.Differs(e, _today.Pure[e], pure, tick) ?? _pack.Differs(e, _today.Pack[e], pack, tick) ?? _pose.Differs(e, _today.Pose[e], pose, tick);
            Assert.True(wrong == null, $"seed {_shape.Seed} tick {_tick} entity {e} foreseen {ahead} ticks ahead: {wrong}");
        }
        _ahead.Clear();
    }

    readonly List<(ArenaView, PureView, PackView, PoseView)> _ahead = new();

    public void Damage(int kind)
    {
        switch (kind)
        {
            case 1: Damage(_pure.Table, KindClass.Sum, static (plan, row) => plan->Blocks[row].Edges &= ~(plan->Blocks[row].Edges - 1) | 1); break;
            case 2: Damage(_pure.Table, KindClass.Sum, static (plan, row) => plan->Blocks[row].First++); break;
            case 3: Damage(_pure.Table, KindClass.Fold, static (plan, row) => plan->Bits[plan->Tracks[row].At] ^= 0xff); break;
            case 4: Damage(_arena.Table, KindClass.Last, static (plan, row) => plan->Lasts[plan->Blocks[row].First + 2].Values++); break;
            case 5: Damage(_arena.Table, KindClass.Last, static (plan, row) => plan->Quiet[plan->Blocks[row].First + 2]--); break;
            case 6: Damage(_pack.Table, KindClass.Sum, static (plan, row) => ((int*)plan->Items)[3 * (plan->Blocks[row].First + 1) + 1]++); break;
            default: for (var t = 0; t < _shape.Timelines; t++) if (_pose.Table.Plan.Motion.Facts[t].Duration > 2) _pose.Table.Plan.Motion.Facts[t].Duration--; break;
        }
    }

    unsafe delegate void Harm(KindPlan* plan, int row);

    static unsafe void Damage<TRow>(OnDemandTable<TRow> table, KindClass kind, Harm harm) where TRow : unmanaged, IOnDemandRow
    {
        for (var k = 0; k < table.Plan.KindCount; k++)
            for (var row = 0; table.Plan.Kinds[k].Class == kind && row < 2 * table.Plan.Motion.Timelines; row++)
                if (table.Plan.Kinds[k].Blocks != null && table.Plan.Kinds[k].Has(row)) harm(table.Plan.Kinds + k, row);
    }

    public void Reload(Shape shape)
    {
        var library = Libraries.Random(shape);
        _today.World.Reload(library);
        _arena.Reload(library);
        _pure.Reload(library);
        _pack.Reload(library);
        _pose.Reload(library);
    }

    public static string Slots(PlaybackTable table, int e)
    {
        var view = table.View;
        return Show(new Span<Playback>(view.RunOf(e), view.CountOf(e)).ToArray().Where(static s => PlaybackRules.IsLive(in s)));
    }

    static string Show(IEnumerable<Playback> slots) => string.Join("; ", slots.Select(static s => $"line {s.Timeline} tick {s.Tick} {s.Flags} rate {s.Rate} phase {s.Phase} channel {s.Channel}"));

    public static string Slots(OnDemandTable<ArenaView> table, int e)
    {
        var slots = new Playback[256];
        var count = table.Slots(e, slots);
        return Show(slots.Take(count));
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

public sealed class DifferentialTests(Xunit.Abstractions.ITestOutputHelper output)
{
    static readonly int Extra = int.TryParse(Environment.GetEnvironmentVariable("TL_ONDEMAND_SEEDS"), out var seeds) ? seeds : 0;

    public static TheoryData<int> Seeds(int first, int count)
    {
        var data = new TheoryData<int>();
        for (var i = 0; i < count + Extra; i++) data.Add(first + i);
        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds), 1, 8)]
    public void RandomCommandsGiveTodaysValuesOnEveryTick(int seed)
    {
        using var match = new Match(new Shape(seed), 24, 4);
        for (var tick = 0; tick < 400; tick++) match.Tick(12);
    }

    [Theory]
    [MemberData(nameof(Seeds), 1000, 4)]
    public void ValuesReadRarelyMatchAfterLongGaps(int seed)
    {
        using var match = new Match(new Shape(seed), 24, 4);
        for (var tick = 0; tick < 3000; tick++) match.Tick(200, 40);
    }

    [Theory]
    [MemberData(nameof(Seeds), 2000, 4)]
    public void PlaybacksBeyondTheFixedCapacityMatch(int seed)
    {
        using var match = new Match(new Shape(seed, Channels: 0), 12, 1 + seed % 3);
        for (var tick = 0; tick < 300; tick++) match.Tick(3);
    }

    [Theory]
    [MemberData(nameof(Seeds), 3000, 4)]
    public void RewindingRestoresEveryValueAndReplaysTheSame(int seed)
    {
        var random = new Random(seed);
        using var match = new Match(new Shape(seed), 16, 2 + seed % 3, rewind: 24, recording: true);
        for (var tick = 0; tick < 300; tick++)
        {
            match.Tick(8);
            if (tick > 1 && random.Next(4) == 0) match.Rewind(random.Next(25));
        }
    }

    [Theory]
    [MemberData(nameof(Seeds), 4000, 4)]
    public void ReadingAheadGivesTheValuesThatArrive(int seed)
    {
        using var match = new Match(new Shape(seed), 16, 4);
        for (var round = 0; round < 12; round++)
        {
            for (var tick = 0; tick < 20; tick++) match.Tick(8);
            match.Foresee(1 + round * 7);
        }
    }

    [Theory]
    [MemberData(nameof(Seeds), 5000, 4)]
    public void WrittenValuesCarryOn(int seed)
    {
        var random = new Random(seed);
        using var match = new Match(new Shape(seed), 16, 4);
        for (var tick = 0; tick < 300; tick++)
        {
            match.Tick(12);
            if (random.Next(3) == 0) match.Scribble(random.Next(16));
        }
    }

    [Theory]
    [MemberData(nameof(Seeds), 6000, 4)]
    public void AReloadedLibraryCarriesOnLikeToday(int seed)
    {
        using var match = new Match(new Shape(seed), 16, 4);
        for (var round = 0; round < 5; round++)
        {
            for (var tick = 0; tick < 60; tick++) match.Tick(10);
            match.Reload(new Shape(seed + 100 * (round + 1)));
        }
        for (var tick = 0; tick < 60; tick++) match.Tick(10);
    }

    [Theory]
    [MemberData(nameof(Seeds), 7000, 4)]
    public void FractionsDifferByLessThanOneRoundingPerTick(int seed)
    {
        using var match = new Match(new Shape(seed, Whole: false), 16, 4);
        for (var tick = 0; tick < 2000; tick++) match.Tick(60, 5);
        output.WriteLine($"seed {seed}: largest difference is {match.Worst:P1} of one rounding per tick");
        Assert.InRange(match.Worst, 0, 1);
    }
}
