using Tl.Gen.Tlb;
using Xunit;
using Xunit.Abstractions;

namespace Tl.Systems.Tests.Edges;

public sealed unsafe class MaximumLoopSentinelTests(ITestOutputHelper output)
{
    const int Rows = 4;

    static TypedTimeline Loop(int length, TypedTrack track)
    {
        var timeline = new TypedTimeline { Duration = (uint)length, Loops = true };
        timeline.Tracks.Add(track);
        return timeline;
    }

    readonly record struct LapReceipt(int Finite, int Due0, int Due1, int ExpectedDue, int[] Before, int[] Previous, int[] After);

    [Theory]
    [InlineData(65534)]
    [InlineData(65535)]
    public void TheFirstCountedSilentLapAndAnIncomingPredecessorRemainDistinct(int length)
    {
        var counted = Loop(length, PackEdgeTests.Track((0, 1, new LitClip { Amount = 2 }), (length - 1, length, new LitClip { Amount = 7 })));
        var lead = new TypedTimeline { Duration = 1, Next = "t1" };
        lead.Tracks.Add(PackEdgeTests.Track((0, 1, new LitClip { Amount = 4 })));
        var quiet = Loop(length, PackEdgeTests.Track((0, 1, new LitClip { Amount = 3 })));
        var library = PackEdgeTests.Bake(counted, lead, quiet);
        var loose = Play(false);
        var packed = Play(true);

        output.WriteLine($"TL766_LAP duration={length} loose={Describe(loose)} packed={Describe(packed)}");
        Assert.True(loose.Before.SequenceEqual(new[] { 1, 1, 2, 0 }) &&
            loose.Previous.SequenceEqual(new[] { 7, 7, 4 }) &&
            loose.After.SequenceEqual(new[] { length - 1, length - 1, 0 }), "TL766_LOOSE_HANDOVER_CONTROL");
        Assert.True(packed.Finite == 3 && packed.Due0 == packed.ExpectedDue && packed.Due1 == packed.ExpectedDue &&
            packed.Before.SequenceEqual(loose.Before) && packed.Previous.SequenceEqual(loose.Previous) &&
            packed.After.SequenceEqual(loose.After), $"TL766_PACKED_COUNTED_LAP duration={length} {Describe(packed)}");

        LapReceipt Play(bool pack)
        {
            using var world = new TimelineWorld(library);
            using var players = new PlaybackTable(Rows);
            using var kinds = new KindStore(world, players) { DenseEnabled = pack };
            var lits = new Lit[Rows];
            var glares = new Glare[Rows];
            var beams = new Beam[Rows];

            void Step(bool forward = true)
            {
                world.Tick(players, forward);
                new LitSystem { Lits = lits, Glares = glares, Beams = beams }.Run(world, players, forward);
            }

            players.Start(0, 1, (ushort)(length - 3));
            players.Start(1, 1, (ushort)(length - 3));
            players.Start(3, 3, (ushort)(length - 3));
            for (var step = 0; step < 4; step++) Step();
            Assert.Equal(0, players.TickOf(0, 1));
            Assert.Equal(0, players.TickOf(1, 1));
            Assert.Equal(0, players.TickOf(3, 3));
            Assert.All(new[] { 0, 1, 3 }, row =>
            {
                Assert.Equal(pack, players.SystemView.IsDense(row));
                Assert.True(players.HistoryOf(row, 0).Empty);
            });

            players.KeepHandovers = true;
            players.Resume(1, 1);
            Step();
            int mask = -1, due0 = -1, due1 = -1, expectedDue = -1;
            if (pack)
            {
                ref var b = ref kinds.Blocks;
                Assert.True(players.SystemView.IsDense(0));
                Assert.True(players.SystemView.IsDense(1));
                Assert.True(players.SystemView.IsDense(3));
                Assert.True(b.Pack != null);
                Assert.Equal(b.Step, b.Turned);
                Assert.Equal(0, b.Lead);
                Assert.Equal(unchecked((ushort)(b.Clock + 1)), players.DenseClock);
                Assert.Equal((int)ushort.MaxValue, b.Pack->CalmOf(0, false, 0, false));
                Assert.Equal((int)ushort.MaxValue, b.Pack->CalmOf(2, false, 0, false));
                var chunk = b.Chunks;
                mask = (int)(chunk->Finite & 11ul);
                due0 = (mask & 1) != 0 ? chunk->Due[0] : -1;
                due1 = (mask & 2) != 0 ? chunk->Due[1] : -1;
                expectedDue = unchecked((ushort)(players.DenseClock + length - 1));
            }

            for (var step = 1; step < length - 2; step++) Step();
            players.Start(2, 2);
            Step();
            Assert.Equal(length - 1, players.TickOf(0, 1));
            Assert.Equal(length - 1, players.TickOf(1, 1));
            Assert.Equal(pack, players.SystemView.IsDense(0));
            Assert.Equal(pack, players.SystemView.IsDense(1));
            Step();
            for (var row = 0; row < 3; row++)
            {
                Assert.Equal(0, players.TickOf(row, 1));
                Assert.Equal(2, lits[row].Amount);
            }
            Assert.Equal(0, players.TickOf(3, 3));
            Assert.Equal(3, lits[3].Amount);
            int[] before = [players.HistoryOf(0, 0).Before(1, 0), players.HistoryOf(1, 0).Before(1, 0), players.HistoryOf(2, 0).Before(1, 0), players.HistoryOf(3, 0).Before(3, 0)];
            Assert.True(players.HistoryOf(3, 0).Empty);

            Step(false);
            int[] previous = [lits[0].Amount, lits[1].Amount, lits[2].Amount];
            Step(false);
            int[] after = [players.TickOf(0, 1), players.TickOf(1, 1), players.TickOf(2, 2)];
            return new LapReceipt(mask, due0, due1, expectedDue, before, previous, after);
        }
    }

    static string Describe(LapReceipt r) =>
        $"finite={r.Finite} due={r.Due0}/{r.Due1}/{r.ExpectedDue} before={string.Join(',', r.Before)} previous={string.Join(',', r.Previous)} after={string.Join(',', r.After)}";

    [Fact]
    public void MaximumLengthOutsideMarkersArriveOnTheNextLapInBothDirections()
    {
        const int length = ushort.MaxValue;
        var loop = Loop(length, PackEdgeTests.Track((0, 1, new RiseClip { Height = 2 })));
        loop.Markers.Add(new TypedMarker { Type = typeof(TallyMark), Tick = 0, Data = BitConverter.GetBytes(5) });
        var library = PackEdgeTests.Bake(loop);
        var loose = Play(false);
        var packed = Play(true);
        output.WriteLine($"TL766_PULSE duration={length} loose={string.Join(',', loose)} packed={string.Join(',', packed)}");
        Assert.Equal(new[] { 5, -5, 5, -5 }, loose);
        Assert.Equal(loose, packed);

        int[] Play(bool pack)
        {
            using var world = new TimelineWorld(library);
            using var players = new PlaybackTable(2);
            using var kinds = new KindStore(world, players) { DenseEnabled = pack };
            using var tolls = new Events<Toll>(4);
            var rises = new Rises[2];
            var tallies = new global::Tl.Systems.Tests.Tally[2];

            void Step()
            {
                world.Tick(players);
                new RiseSystem { Rises = rises }.Run(world, players);
            }

            void Hear() => new TallySystem { Tallies = tallies, Tolls = tolls.Writer }.Run(world, players);

            players.Start(0, 1, (ushort)(length - 2));
            players.Start(1, 1, 2);
            players.Reverse(1, 1, true);
            for (var i = 0; i < 3; i++) Step();
            Assert.Equal(0, players.TickOf(0, 1));
            Assert.Equal(0, players.TickOf(1, 1));
            Assert.Equal(pack, players.SystemView.IsDense(0));
            Assert.Equal(pack, players.SystemView.IsDense(1));
            if (pack)
            {
                var p = kinds.Blocks.Pack;
                Assert.True(p != null);
                Assert.Equal(65534, p->CalmOf(0, false, 0, false));
                Assert.Equal(65534, p->CalmOf(0, true, 0, false));
                Assert.Equal(1, p->CalmOf(0, false, length - 1, false));
                Assert.Equal(1, p->CalmOf(0, true, 1, false));
            }

            Hear();
            Assert.Equal(5, tallies[0].Marks);
            Assert.Equal(-5, tallies[1].Marks);
            tallies[0] = tallies[1] = default;
            for (var i = 0; i < length - 1; i++) Step();
            Assert.Equal(length - 1, players.TickOf(0, 1));
            Assert.Equal(1, players.TickOf(1, 1));
            Assert.Equal(pack, players.SystemView.IsDense(0));
            Assert.Equal(pack, players.SystemView.IsDense(1));
            Step();
            Assert.Equal(0, players.TickOf(0, 1));
            Assert.Equal(0, players.TickOf(1, 1));
            Assert.Equal(2f, rises[0].Total);
            Assert.Equal(2f, rises[1].Total);
            Hear();
            var first0 = tallies[0].Marks;
            var first1 = tallies[1].Marks;
            Step();
            Hear();
            return [first0, first1, tallies[0].Marks, tallies[1].Marks];
        }
    }
}
