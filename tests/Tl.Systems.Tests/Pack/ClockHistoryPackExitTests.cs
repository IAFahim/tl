using Tl.Gen.Tlb;
using Xunit;
using Xunit.Abstractions;

namespace Tl.Systems.Tests.Edges;

public sealed unsafe class ClockHistoryPackExitTests(ITestOutputHelper output)
{
    const int Rows = 4, Length = 8;
    const uint Key = 17;

    readonly record struct Receipt(ulong Slot, uint Key, ulong History, int Tick, int One, int Two, float Lift, bool RunningAtPoke, bool RunningAfter);

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(3, true)]
    public void AViewEditAfterLeavingThePackDoesNotCountAnUncrossedLap(int exit, bool poke)
    {
        var loop = new TypedTimeline { Duration = Length, Loops = true };
        loop.Tracks.Add(PackEdgeTests.Track((0, Length, new RiseClip { Height = 2 })));
        if (exit == 3) loop.Tracks.Add(PackEdgeTests.Track((0, Length, new ShareClip { Whole = 6, By = 2 })));
        var library = PackEdgeTests.Bake(loop);
        var loose = Play(false);
        var packed = Play(true);
        output.WriteLine($"TL995_CLOCK exit={exit} poke={poke} loose={loose} packed={packed}");
        Assert.Equal(poke ? Length - 1 : 0, loose.Tick);
        Assert.Equal(Key, loose.Key);
        Assert.Equal(poke ? 0 : 1, loose.One);
        Assert.Equal(poke ? 1 : 0, loose.Two);
        Assert.Equal(2f, loose.Lift);
        Assert.Equal(loose.Slot, packed.Slot);
        Assert.Equal(loose.Key, packed.Key);
        Assert.Equal(loose.Tick, packed.Tick);
        Assert.Equal(loose.Lift, packed.Lift);
        Assert.True(loose.History == packed.History && loose.One == packed.One && loose.Two == packed.Two,
            $"TL995_UNCROSSED_LAP exit={exit} poke={poke} loose={loose} packed={packed}");

        Receipt Play(bool pack)
        {
            using var world = new TimelineWorld(library);
            using var players = new PlaybackTable(Rows, 1) { KeepHandovers = true };
            using var kinds = new KindStore(world, players) { DenseEnabled = pack };
            (kinds.Blocks.FewRows, kinds.Blocks.CrowdRows) = (1, 1);
            var rises = new Rises[Rows];
            var shares = new Shares[Rows];

            void Step()
            {
                world.Tick(players);
                new RiseSystem { Rises = rises }.Run(world, players);
            }

            long Serial() => kinds.Blocks.Pack == null ? 0 : kinds.Blocks.Pack->Serial;

            players.Start(0, 1, Length - 2, Key);
            for (var i = 0; i < Length + 1; i++) Step();
            Assert.Equal(Length - 2, players.TickOf(0, 1));
            Assert.Equal(Key, players.InstanceKeyOf(0, 0));
            var before = players.HistoryOf(0, 0);
            Assert.False(before.Empty);
            Assert.Equal(0, before.Before(1, -1));
            Assert.Equal(pack, players.SystemView.IsDense(0));
            Assert.Equal(pack, players.Running(0, 0));

            if (exit == 3)
            {
                using var image = new PlaybackImage();
                players.Save(image);
                var serial = Serial();
                var oldRise = rises[0];
                var oldShare = shares[0];
                new ShareSystem { Shares = shares }.Run(world, players);
                Step();
                if (pack)
                {
                    Assert.NotEqual(0L, serial);
                    Assert.NotEqual(serial, Serial());
                }
                players.Restore(image);
                rises[0] = oldRise;
                shares[0] = oldShare;
                Assert.False(players.SystemView.IsDense(0));
                Assert.Equal(Length - 2, players.TickOf(0, 1));
            }
            if (exit == 1 || exit == 3) kinds.Blocks.CrowdRows = Rows + 1;
            if (exit == 2) kinds.Blocks.CrowdRows = Rows;
            Step();
            Assert.Equal(Length - 1, players.TickOf(0, 1));
            Assert.Equal(pack && exit == 0, players.SystemView.IsDense(0));
            var waiting = players.HistoryOf(0, 0);
            Assert.False(waiting.Empty);
            Assert.Equal(0, waiting.Before(1, -1));
            var running = players.Running(0, 0);
            if (poke)
            {
                var view = players.View;
                Assert.Equal(1, view.SlotCountOf(0));
                view.SlotOf(0, 0)->Tick = Length - 2;
            }
            Step();
            var settled = players.View;
            Assert.Equal(1, settled.SlotCountOf(0));
            var slot = settled.SlotOf(0, 0);
            var history = players.HistoryOf(0, 0);
            Assert.False(history.Empty);
            Assert.Equal((ushort)0, history.Predecessor);
            var hash = TlStateHash.Begin();
            hash.History(in history);
            return new Receipt(*(ulong*)slot, players.InstanceKeyOf(0, 0), hash.Value, slot->Tick,
                history.Before(1, -1), history.Before(1, -2), rises[0].Total, running, players.Running(0, 0));
        }
    }
}
