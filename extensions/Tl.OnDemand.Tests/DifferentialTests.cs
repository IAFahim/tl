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
    readonly Rows<OreView> _ore;
    readonly Rows<MixView> _mix;
    readonly List<ushort>[] _known;
    public readonly List<string> Log = new();
    readonly List<(int Entity, Action<Requests> Command)> _sent = new();
    readonly List<(List<(int Entity, Action<Requests> Command)> Sent, Moment[] Then)> _past = new();
    readonly bool _recording;
    int _tick;

    readonly record struct Moment(ArenaView Arena, PureView Pure, PackView Pack, PoseView Pose, OreView Ore, MixView Mix);
    Moment Of(int e) => new(_today.Arena[e], _today.Pure[e], _today.Pack[e], _today.Pose[e], _today.Ore[e], _today.Mix[e]);
    int _floor = 1;

    public double Worst => new[] { _arena.Worst, _pure.Worst, _pack.Worst, _pose.Worst, _ore.Worst, _mix.Worst }.Max();
    public (long Today, long Here) Dropped => (_today.Players.DroppedStarts, _arena.Table.DroppedStarts);
    public int Most => Enumerable.Range(0, _entities).Max(e => _today.Players.SlotCountOf(e));

    public Match(Shape shape, int entities, int slots, int rewind = 0, bool recording = false, bool? keeps = null)
    {
        _recording = recording;
        _shape = shape;
        _random = new Random(shape.Seed * 31 + 7);
        _entities = entities;
        var library = Libraries.Random(shape);
        var remembers = keeps ?? shape.Seed % 2 == 0;
        _today = new Today(library, entities, slots, remembers);
        _arena = new(library, entities, slots, rewind, remembers);
        _pure = new(library, entities, slots, rewind, remembers);
        _pack = new(library, entities, slots, rewind, remembers);
        _pose = new(library, entities, slots, rewind, remembers);
        _ore = new(library, entities, slots, rewind, remembers);
        _mix = new(library, entities, slots, rewind, remembers);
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
        _ore.Watch(e, _today.Ore[e]);
        _mix.Watch(e, _today.Mix[e]);
    }

    void Order(int entity, Action<Requests> command)
    {
        command(_arena.Table[entity]);
        command(_pure.Table[entity]);
        command(_pack.Table[entity]);
        command(_pose.Table[entity]);
        command(_ore.Table[entity]);
        command(_mix.Table[entity]);
    }

    void Step()
    {
        _arena.Table.Tick();
        _pure.Table.Tick();
        _pack.Table.Tick();
        _pose.Table.Tick();
        _ore.Table.Tick();
        _mix.Table.Tick();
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
        if (_recording) _past.Add((new(_sent), Enumerable.Range(0, _entities).Select(Of).ToArray()));
        _sent.Clear();
        for (var e = 0; e < _entities; e++) if (readOneIn == 1 || _random.Next(readOneIn) == 0) Compare(e);
    }

    void Compare(int e) => Check(e, _tick, Of(e));

    public void CompareAll() { for (var e = 0; e < _entities; e++) Compare(e); }

    public void Silent(int ticks)
    {
        for (var i = 1; i <= ticks; i++)
        {
            _today.Tick();
            Step();
            _tick++;
            if (i % 997 == 0 || i == ticks) for (var e = 0; e < _entities; e++) Watch(e);
        }
    }

    public void Flood(int e, int starts)
    {
        for (var n = 0; n < starts; n++)
        {
            var (line, at) = ((ushort)_random.Next(1, _shape.Timelines + 1), (ushort)_random.Next(_shape.Longest));
            _known[e].Add(line);
            Send(e, $"start {line} at {at}", r => r.Start(line, at));
        }
    }

    void Check(int e, int tick, Moment then)
    {
        var wrong = Differs(e, tick, then, Read(e, 0)) ?? (tick == _tick && Slots(_arena.Table, e) != Slots(_today.Players, e) ? "playbacks" : null);
        if (wrong == null) return;
        var log = Log.Where(line => line.Split(' ')[0].EndsWith(":" + e, StringComparison.Ordinal)).TakeLast(12);
        Assert.Fail($"seed {_shape.Seed} tick {tick} entity {e}: {wrong}\n{string.Join("\n", log)}\nslots: {Slots(_arena.Table, e)}\ntoday: {Slots(_today.Players, e)}");
    }

    Moment Read(int e, int ahead) => new(_arena.Read(e, ahead), _pure.Read(e, ahead), _pack.Read(e, ahead), _pose.Read(e, ahead), _ore.Read(e, ahead), _mix.Read(e, ahead));

    string? Differs(int e, int tick, Moment want, Moment got)
        => _arena.Differs(e, want.Arena, got.Arena, tick) ?? _pure.Differs(e, want.Pure, got.Pure, tick) ?? _pack.Differs(e, want.Pack, got.Pack, tick)
            ?? _pose.Differs(e, want.Pose, got.Pose, tick) ?? _ore.Differs(e, want.Ore, got.Ore, tick) ?? _mix.Differs(e, want.Mix, got.Mix, tick);

    public void Scribble(int e)
    {
        _today.Arena[e].Rage.Level = _random.Next(100);
        _today.Arena[e].Shield.Strength = _random.Next(100);
        _today.Pure[e].Walk.Value = _random.Next(4);
        _today.Pack[e].Health.Value = _random.Next(100);
        _today.Pose[e].Pose.Position.x = _random.Next(100);
        _today.Pose[e].Height.Value = _random.Next(100);
        _today.Ore[e].Life.Value = _random.Next(100);
        _today.Mix[e].Mix.Level = _random.Next(100);
        _today.Push(e);
        Watch(e);
        _arena.Table.Write(e, _today.Arena[e].Rage);
        _arena.Table.Write(e, _today.Arena[e].Shield);
        _pure.Table.Write(e, _today.Pure[e].Walk);
        _pack.Table.Write(e, _today.Pack[e].Health);
        _pose.Table.Write(e, _today.Pose[e].Pose);
        _pose.Table.Write(e, _today.Pose[e].Height);
        _ore.Table.Write(e, _today.Ore[e].Life);
        _mix.Table.Write(e, _today.Mix[e].Mix);
        Compare(e);
    }

    public void Rewind(int back)
    {
        var target = Math.Max(_floor, _tick - back);
        _arena.Table.Rewind(target);
        _pure.Table.Rewind(target);
        _pack.Table.Rewind(target);
        _pose.Table.Rewind(target);
        _ore.Table.Rewind(target);
        _mix.Table.Rewind(target);
        for (; ; target++)
        {
            for (var e = 0; e < _entities; e++) Check(e, target, _past[target - 1].Then[e]);
            if (target == _tick) return;
            foreach (var (entity, command) in _past[target].Sent) Order(entity, command);
            Step();
        }
    }

    public void Foresee(int ahead)
    {
        var foreseen = Enumerable.Range(0, _entities).Select(e => Read(e, ahead)).ToArray();
        for (var n = 0; n < ahead; n++) Tick(int.MaxValue, 997);
        for (var e = 0; e < _entities; e++)
        {
            var wrong = Differs(e, _tick, Of(e), foreseen[e]);
            Assert.True(wrong == null, $"seed {_shape.Seed} tick {_tick} entity {e} foreseen {ahead} ticks ahead: {wrong}");
        }
    }

    public void Damage(int kind)
    {
        switch (kind)
        {
            case 1: Damage(_pure.Table, "sum", static (plan, row) => plan->Blocks[row].Edges &= ~(plan->Blocks[row].Edges - 1) | 1); break;
            case 2: Damage(_pure.Table, "sum", static (plan, row) => plan->Blocks[row].First++); break;
            case 3: Damage(_arena.Table, "fold", static (plan, row) => { for (var i = 0; i < plan->Levels * plan->Tracks[row].Words; i++) plan->Bits[plan->Tracks[row].At + i] ^= 0xff; }); break;
            case 4: Damage(_arena.Table, "last", static (plan, row) => plan->Lasts[plan->Blocks[row].First + 2].Values++); break;
            case 5: Damage(_arena.Table, "last", static (plan, row) => plan->Lasts[plan->Blocks[row].First + 2].Quiet--); break;
            case 6: Damage(_pack.Table, "sum", static (plan, row) => ((int*)plan->Items)[3 * (plan->Blocks[row].First + 1) + 1]++); break;
            default: for (var t = 0; t < _shape.Timelines; t++) if (_pose.Table.Plan.Motion.Facts[t].Duration > 2) _pose.Table.Plan.Motion.Facts[t].Duration--; break;
        }
    }

    unsafe delegate void Harm(KindPlan* plan, int row);

    static unsafe void Damage<TRow>(OnDemandTable<TRow> table, string kind, Harm harm) where TRow : unmanaged, IOnDemandRow
    {
        for (var k = 0; k < table.Plan.KindCount; k++)
            for (var row = 0; (table.Plan.Kinds[k].Folds ? "fold" : table.Plan.Kinds[k].Adds ? "sum" : "last") == kind && row < 2 * table.Plan.Motion.Timelines; row++)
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
        _ore.Reload(library);
        _mix.Reload(library);
        _floor = Math.Max(1, _tick + 1);
    }

    public static string Slots(PlaybackTable table, int e)
    {
        var view = table.View;
        return $"{table.CountOf(e)}: " + Show(new Span<Playback>(view.RunOf(e), view.SlotCountOf(e)).ToArray().Where(static s => PlaybackRules.IsLive(in s)));
    }

    static string Show(IEnumerable<Playback> slots) => string.Join("; ", slots.Select(static s => $"line {s.Timeline} tick {s.Tick} {s.Flags} rate {s.Rate} phase {s.Phase} channel {s.Channel}"));

    public static string Slots(OnDemandTable<ArenaView> table, int e)
    {
        var slots = new Playback[256];
        var count = table.Slots(e, slots);
        return $"{table.CountOf(e)}: " + Show(slots.Take(count));
    }

    public void Dispose()
    {
        _today.Dispose();
        _arena.Dispose();
        _pure.Dispose();
        _pack.Dispose();
        _pose.Dispose();
        _ore.Dispose();
        _mix.Dispose();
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

    public static TheoryData<int, bool> Both(int first, int count)
    {
        var data = new TheoryData<int, bool>();
        for (var i = 0; i < count + Extra; i++) { data.Add(first + i, false); data.Add(first + i, true); }
        return data;
    }

    [Fact]
    public void ASlowPlaybackStandingAtAHandoverKeepsItsValue() => RandomCommandsGiveTodaysValuesOnEveryTick(300);

    [Fact]
    public void APackedRowLetsASlowPlaybackAtAHandoverGoTheSameWay() => PlaybacksBeyondTheFixedCapacityMatch(2070, true);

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
    [MemberData(nameof(Both), 2000, 4)]
    public void PlaybacksBeyondTheFixedCapacityMatch(int seed, bool keeps)
    {
        using var match = new Match(new Shape(seed, Channels: 0), 12, 1 + seed % 3, keeps: keeps);
        for (var tick = 0; tick < 300; tick++) match.Tick(3);
    }

    [Theory]
    [MemberData(nameof(Both), 3000, 4)]
    public void RewindingRestoresEveryValueAndReplaysTheSame(int seed, bool keeps)
    {
        var random = new Random(seed);
        using var match = new Match(new Shape(seed), 16, 2 + seed % 3, rewind: 24, recording: true, keeps);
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

    [Theory]
    [MemberData(nameof(Both), 8000, 3)]
    public void TimelinesOnBlockEdgesMatch(int seed, bool keeps)
    {
        using var match = new Match(new Shape(seed, Grid: 64, Longest: 256), 12, 1 + seed % 4, keeps: keeps);
        for (var tick = 0; tick < 600; tick++) match.Tick(20, 7);
        match.CompareAll();
    }

    [Theory]
    [MemberData(nameof(Both), 9000, 2)]
    public void LongTimelinesMatchAcrossLongGaps(int seed, bool keeps)
    {
        using var match = new Match(seed % 2 == 0 ? new Shape(seed, Longest: 4000) : new Shape(seed, Longest: 60000, Timelines: 6), 4, 1 + seed % 3, keeps: keeps);
        for (var round = 0; round < 5; round++)
        {
            for (var tick = 0; tick < 25; tick++) match.Tick(3);
            match.Silent(6000 + seed % 64);
            match.CompareAll();
        }
    }

    [Theory]
    [MemberData(nameof(Both), 10000, 2)]
    public void FullTablesDropTheSameStartsAndRewind(int seed, bool keeps)
    {
        var random = new Random(seed);
        using var match = new Match(new Shape(seed, Channels: 0, Longest: 40, Timelines: 12), 2, 255 + seed % 2, rewind: 6, recording: true, keeps);
        for (var round = 0; round < 25; round++)
        {
            for (var e = 0; e < 2; e++) match.Flood(e, 30);
            for (var tick = 0; tick < 3; tick++) match.Tick(5);
            match.Rewind(random.Next(7));
            Assert.Equal(match.Dropped.Today, match.Dropped.Here);
        }
        Assert.InRange(match.Most, 65, 256);
    }

    [Theory]
    [MemberData(nameof(Both), 11000, 3)]
    public void RewindsAcrossSpillsAndReloadsMatch(int seed, bool keeps)
    {
        var random = new Random(seed);
        using var match = new Match(new Shape(seed, Channels: seed % 2, Longest: 20), 8, 1, rewind: 1 + seed % 24, recording: true, keeps);
        for (var tick = 1; tick <= 240; tick++)
        {
            match.Tick(2);
            if (random.Next(5) == 0) match.Rewind(random.Next(2 + seed % 24));
            if (tick % 80 == 0) match.Reload(new Shape(seed + tick, Channels: seed % 2, Longest: 20));
        }
    }
}
