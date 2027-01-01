using System.Reflection;
using Tl.Gen.Tlb;
using Xunit;
using Xunit.Abstractions;

namespace Tl.Systems.Tests;

public sealed unsafe class FirstLoopSetterTests(ITestOutputHelper output)
{
    const int Cohort = 64, Duration = 5;
    const string Kind = "Tl.Derived.While_FirstLoopFixture_LoopValue";

    const string Source = """
        using Tl;
        namespace FirstLoopFixture;

        [TlState] public partial struct LoopValue { public int Value; }
        [TlClip("FirstLoop/Value")] public struct LoopClip { public int Seed; }

        public struct LoopTrack : ITlTrack<LoopClip>
        {
            [Feeds(typeof(While<LoopValue>))]
            public static LoopValue Show(in TlFrame<LoopClip> frame) => new() { Value = frame.Tick + 1 };
        }
        """;

    const string Host = """
        using System;
        using Tl;

        public static class LoopHost
        {
            public static (Action<bool>, Func<int, int>) Bind(TimelineWorld world, PlaybackTable players)
            {
                var rows = players.EntityCapacity;
                @DECL@
                return (forward => new /*AUTO*/ { /*INIT*/ }.Run(world, players, forward),
                    entity => a0[entity].Value);
            }
        }
        """;

    sealed record Fixture(byte[] Bytes, MethodInfo Bind);

    static readonly Lazy<Fixture> Prepared = new(static () =>
    {
        var domain = TestDomain.Build("FirstLoopFixture", Source, "FirstLoopFixture", Host);
        Assert.Contains(Kind, domain.Generated, StringComparison.Ordinal);
        Assert.Contains("global::FirstLoopFixture.LoopTrack.Show(", domain.Generated, StringComparison.Ordinal);
        var timeline = new TypedTimeline { Name = "loop", Duration = Duration, Loops = true };
        timeline.Tracks.Add(TestDomain.Track(domain.Domain.GetType("FirstLoopFixture.LoopClip", true)!,
            (0, Duration, TestDomain.Pack(0))));
        var other = new TypedTimeline { Name = "other", Duration = 100, Loops = true };
        other.Tracks.Add(TestDomain.Track(domain.Domain.GetType("FirstLoopFixture.LoopClip", true)!, (90, 100, TestDomain.Pack(0))));
        return new Fixture(TestDomain.Library([timeline, other], domain.Domain),
            domain.Host.GetType("LoopHost", true)!.GetMethod("Bind")!);
    });

    sealed class Game : IDisposable
    {
        readonly TimelineWorld _world;
        readonly KindStore _kinds;
        readonly Action<bool> _evaluate;
        readonly Func<int, int> _value;
        readonly int _kind;
        public readonly PlaybackTable Players = new(2 * Cohort);
        public readonly ushort Timeline;

        public Game(bool packed, bool keeps = true)
        {
            var fixture = Prepared.Value;
            Players.KeepHandovers = keeps;
            _world = new(fixture.Bytes);
            _kinds = new(_world, Players) { DenseEnabled = packed };
            Timeline = _world.Find("loop");
            Assert.NotEqual((ushort)0, Timeline);
            _kind = _kinds.IndexOf(Kind);
            Assert.InRange(_kind, 0, _kinds.KindCount - 1);
            Assert.Equal(1, _kinds.KindCount);
            (_evaluate, _value) = ((Action<bool>, Func<int, int>))fixture.Bind.Invoke(null, [_world, Players])!;
            _evaluate(true);
            Assert.True(_kinds.HasLanes(_kind), "the generated setter did not register its lanes");
            Assert.Equal(0, Players.Steps);
        }

        public void Start(int first)
        {
            for (var row = first; row < first + Cohort; row++)
                Players.Start(row, Timeline);
        }

        public void Step(bool forward)
        {
            _world.Tick(Players, forward);
            _evaluate(forward);
        }

        public void Detach() => _kinds.Dispose();
        public void StopPacking() => _kinds.DenseEnabled = false;

        public void StartSlowNeighbour()
        {
            var other = _world.Find("other");
            for (var row = 0; row < Cohort; row++)
            {
                Players.Start(row, other);
                Players.SetSpeed(row, other, 8);
            }
        }

        public void Write(int first, ushort tick)
        {
            var view = Players.View;
            for (var row = first; row < first + Cohort; row++) view.SlotOf(row, 0)->Tick = tick;
        }
        public void Advance(bool forward) => _world.Advance(Players, forward);

        public int PackedRows(int first)
        {
            var packed = 0;
            var view = Players.SystemView;
            for (var row = first; row < first + Cohort; row++)
                if (view.IsDense(row)) packed++;
            return packed;
        }

        public void ExpectPosition(int first, int tick, bool packed)
        {
            Assert.Equal(packed, _kinds.IsPacking(_kind));
            Assert.Equal(packed ? Cohort : 0, PackedRows(first));
            for (var row = first; row < first + Cohort; row++)
            {
                var view = Players.SystemView;
                Assert.Equal(1, view.SlotCountOf(row));
                Assert.Equal(Timeline, view.SlotOf(row, 0)->Timeline);
                Assert.Equal(tick, Players.TickOf(row, Timeline));
            }
            Assert.Equal(packed ? Cohort : 0, PackedRows(first));
        }

        public void ExpectValue(int first, int expected, string when)
        {
            for (var row = first; row < first + Cohort; row++)
            {
                var actual = _value(row);
                Assert.True(actual == expected, $"{when}: row {row} at world time {Players.Time} has value {actual}, expected {expected}");
            }
        }

        public string See(int row)
        {
            var view = Players.SystemView;
            if (view.SlotCountOf(row) == 0) return $"row {row} absent, value {_value(row)}";
            var state = *view.SlotOf(row, 0);
            return $"row {row} timeline {state.Timeline}, tick {Players.TickOf(row, Timeline)}, flags {state.Flags}, "
                + $"rate {state.Rate}, phase {state.Phase}, history empty {Players.HistoryOf(row, 0).Empty}, value {_value(row)}";
        }

        public void Dispose()
        {
            _kinds.Dispose();
            Players.Dispose();
            _world.Dispose();
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ATickTheGameWritesDoesNotAddALapThatWasNotPlayed(bool leaves, bool neighbour)
    {
        using var packed = new Game(true);
        using var plain = new Game(false);
        foreach (var game in new[] { packed, plain })
        {
            game.Start(0);
            if (neighbour) game.StartSlowNeighbour();
            for (var i = 0; i <= Duration + 1; i++) game.Step(true);
            if (leaves) game.StopPacking();
            game.Step(true);
            game.Write(0, 0);
            for (var i = 1; i < Duration; i++) game.Step(true);
        }
        for (var row = 0; row < Cohort; row++)
            Assert.Equal(plain.Players.HistoryOf(row, 0).Before(plain.Timeline, -1), packed.Players.HistoryOf(row, 0).Before(packed.Timeline, -1));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASetterReturnsToItsInitialValueAfterTheFirstLoopTick(bool packed)
    {
        using var game = new Game(packed);
        game.ExpectValue(0, 0, "unplayed loop");
        game.Start(0);
        game.Step(true);
        game.ExpectPosition(0, 0, packed);
        game.ExpectValue(0, 1, "first forward tick");
        output.WriteLine($"Before reverse: time {game.Players.Time}, packed {game.PackedRows(0)}, {game.See(0)}");

        game.Step(false);
        output.WriteLine($"After reverse: time {game.Players.Time}, packed {game.PackedRows(0)}, {game.See(0)}");
        game.ExpectValue(0, 0, "fresh first loop crossing");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WithoutHistoryTheFirstLoopTickShowsTheLastValue(bool packed)
    {
        using var game = new Game(packed, false);
        game.Start(0);
        game.Step(true);
        game.Step(false);
        game.ExpectValue(0, Duration, "a loop without history");
        Assert.True(game.Players.HistoryOf(0, 0).Empty);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(false, 2)]
    [InlineData(false, 3)]
    [InlineData(true, 1)]
    [InlineData(true, 2)]
    [InlineData(true, 3)]
    public void ASetterAtAnActualLoopWrapShowsThePrecedingLap(bool packed, int laps)
    {
        using var game = new Game(packed);
        Wrap(game, laps, false);
        game.ExpectPosition(0, 0, packed);

        game.Step(false);
        game.ExpectPosition(0, 0, packed);
        game.ExpectValue(0, Duration, "real loop wrap");
        output.WriteLine($"Real wrap after {laps} laps: time {game.Players.Time}, packed {game.PackedRows(0)}");
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(false, 2)]
    [InlineData(false, 3)]
    [InlineData(true, 1)]
    [InlineData(true, 2)]
    [InlineData(true, 3)]
    public void ASetterDistinguishesFirstLoopCrossingFromActualWrapInTheSameWorld(bool packed, int laps)
    {
        using var game = new Game(packed);
        Wrap(game, laps, true);
        game.ExpectPosition(0, 0, packed);
        game.ExpectPosition(Cohort, 0, packed);
        game.ExpectValue(Cohort, 1, "late cohort's first forward tick");
        Assert.Equal(1 + laps * Duration, game.Players.Time);
        output.WriteLine($"Before reverse: time {game.Players.Time}, old packed {game.PackedRows(0)}, late packed {game.PackedRows(Cohort)}");
        output.WriteLine(game.See(0));
        output.WriteLine(game.See(Cohort));

        game.Step(false);
        output.WriteLine($"After reverse: time {game.Players.Time}, old packed {game.PackedRows(0)}, late packed {game.PackedRows(Cohort)}");
        output.WriteLine(game.See(0));
        output.WriteLine(game.See(Cohort));
        game.ExpectValue(0, Duration, "old cohort has a preceding lap");
        game.ExpectValue(Cohort, 0, "fresh first loop crossing");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void PackedAndLooseLoopsCountTheSameLapsThroughChangesAndRestores(int seed)
    {
        using var packed = new Game(true);
        using var loose = new Game(false);
        using PlaybackImage packedImage = new(), looseImage = new();
        var random = new Random(seed);
        void Both(Action<Game> act) { act(packed); act(loose); }
        Both(static game => { game.Start(0); game.Step(true); });
        var dense = 0;
        for (var round = 0; round < 1500; round++)
        {
            var (row, tick, speed, forward) = (random.Next(Cohort), (ushort)random.Next(Duration), (ushort)random.Next(8, 40), random.Next(3) != 0);
            switch (random.Next(24))
            {
                case 0: Both(game => game.Players.Pause(row, game.Timeline)); break;
                case 1: Both(game => game.Players.Resume(row, game.Timeline)); break;
                case 2: Both(game => game.Players.Seek(row, game.Timeline, tick)); break;
                case 3: Both(game => game.Players.Reverse(row, game.Timeline, forward)); break;
                case 4: Both(game => game.Players.SetSpeed(row, game.Timeline, speed)); break;
                case 5: Both(game => game.Players.SetSpeed(row, game.Timeline, 16)); break;
                case 6: Both(game => game.Players.Stop(row, game.Timeline)); break;
                case 7: Both(game => game.Players.Start(row, game.Timeline, tick)); break;
                case 8: packed.Players.Save(packedImage); loose.Players.Save(looseImage); break;
                case 9 when packedImage.Length > 0: packed.Players.Restore(packedImage); loose.Players.Restore(looseImage); break;
            }
            for (var steps = random.Next(1, 14); steps > 0; steps--) Both(game => game.Step(forward));
            dense += packed.PackedRows(0);
            for (var e = 0; e < Cohort; e++)
            {
                Assert.Equal(loose.See(e), packed.See(e));
                Assert.Equal(Laps(loose, e), Laps(packed, e));
            }
        }
        Assert.True(dense > 1500 * Cohort / 4, $"only {dense} packed rows were compared");
    }

    [Theory]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(9, true)]
    [InlineData(13, true)]
    [InlineData(9, false)]
    [InlineData(13, false)]
    public void ATableThatLosesItsKindStoreKeepsCountingTheSameLaps(int before, bool forward)
    {
        using var packed = new Game(true);
        using var loose = new Game(false);
        foreach (var game in new[] { packed, loose })
        {
            game.Start(0);
            for (var step = 0; step <= before; step++) game.Step(true);
        }
        Assert.Equal(Cohort, packed.PackedRows(0));
        packed.Detach();
        loose.Detach();
        for (var step = 0; step < 3 * Duration; step++)
        {
            Assert.Equal(Laps(loose, 0), Laps(packed, 0));
            packed.Advance(forward);
            loose.Advance(forward);
            Assert.Equal(loose.Players.TickOf(0, loose.Timeline), packed.Players.TickOf(0, packed.Timeline));
        }
        Assert.Equal(Laps(loose, 0), Laps(packed, 0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void ALoopThatNeverStopsCountsItsLapsAfterTheClockHasGoneRound(int way)
    {
        const int Hop = 1 << 30, Play = 60;
        using var packed = new Game(true);
        using var loose = new Game(false);
        var half = way * ((1 << 29) - Play / 2);
        foreach (var game in new[] { packed, loose })
        {
            game.Players.Time = half;
            game.Start(0);
            for (var row = 0; way < 0 && row < Cohort; row++) game.Players.Reverse(row, game.Timeline, true);
        }
        var skipped = 0L;
        for (var hop = 0; hop < 6; hop++)
        {
            for (var step = 0; step < Play; step++)
            {
                packed.Step(way > 0);
                loose.Step(way > 0);
            }
            Assert.Equal(Cohort, packed.PackedRows(0));
            Assert.Equal(TotalLaps(loose, 0) + skipped / Duration, TotalLaps(packed, 0));
            var jump = (Hop - Play) / Duration * Duration;
            packed.Players.Time += way * jump;
            skipped += jump;
        }
    }

    static long TotalLaps(Game game, int row)
    {
        var history = game.Players.HistoryOf(row, 0);
        return *(long*)((byte*)&history + 8);
    }

    static string Laps(Game game, int row)
    {
        var history = game.Players.HistoryOf(row, 0);
        history.Generation = 0;
        return Convert.ToHexString(new ReadOnlySpan<byte>(&history, sizeof(MotionHistory)));
    }

    static void Wrap(Game game, int laps, bool startLate)
    {
        game.Start(0);
        for (var step = 0; step <= laps * Duration; step++)
        {
            if (startLate && step == laps * Duration)
            {
                game.ExpectValue(Cohort, 0, "late cohort before start");
                game.Start(Cohort);
            }
            game.Step(true);
            game.ExpectValue(0, step % Duration + 1, "ordinary forward loop");
        }
    }
}
