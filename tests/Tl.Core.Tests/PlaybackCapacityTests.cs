using Xunit;

namespace Tl.Core.Tests;

public sealed unsafe class PlaybackCapacityTests
{
    static byte[] Kinds() => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "kinds.tlib"));

    [Fact]
    public void OneBigEntityLeavesEveryOtherEntityInline()
    {
        using var players = new PlaybackTable(40_001);
        var big = new PlaybackTable.Slots(players, 0);
        for (var i = 0; i < 154; i++)
            big.TryAdd(new Playback { Timeline = (ushort)(1 + i), Tick = (ushort)i });
        for (var e = 1; e < 40_001; e++)
        {
            var slots = new PlaybackTable.Slots(players, e);
            for (var i = 0; i < 4; i++)
                slots.TryAdd(new Playback { Timeline = (ushort)(1 + i), Tick = (ushort)i });
        }

        Assert.Equal(154, players.SlotCountOf(0));
        Assert.Equal(4, players.SlotCountOf(1));
        Assert.Equal(4, players.SlotCountOf(40_000));
        Assert.True(players.IsSpilled(0));
        var view = players.View;
        for (var e = 1; e < 40_001; e++)
            Assert.True((view.Spilled[e >> 6] & (1ul << (e & 63))) == 0);
        Assert.Equal(154, view.SlotOf(0, 153)->Timeline);
        Assert.Equal(4, view.SlotOf(40_000, 3)->Timeline);

        const long rows = 40_001;
        var inline = rows * 4 * sizeof(Playback);
        const long counts = rows * sizeof(int);
        const long spilled = (rows + 63) / 64 * sizeof(ulong);
        var arena = 512 * sizeof(Playback);
        Assert.Equal(inline + counts + spilled + arena, players.NativeBytes);
    }

    [Fact]
    public void ReserveMovesOnlyTheReservedEntity()
    {
        using var players = new PlaybackTable(4);
        var before = new Playback*[4];
        for (var e = 0; e < 4; e++)
            before[e] = players.View.RunOf(e);
        var run = players.Reserve(2, 8);
        Assert.Equal((nint)run, (nint)players.View.RunOf(2));
        Assert.NotEqual((nint)before[2], (nint)run);
        Assert.True(players.IsSpilled(2));
        for (var e = 0; e < 4; e++)
        {
            if (e == 2) continue;
            Assert.Equal((nint)before[e], (nint)players.View.RunOf(e));
            Assert.False(players.IsSpilled(e));
        }
        var inline = players.Reserve(2, 4);
        Assert.Equal((nint)before[2], (nint)inline);
        Assert.False(players.IsSpilled(2));
    }

    [Fact]
    public void EntityReturnsInlineWhenItsCountFitsAgain()
    {
        using var players = new PlaybackTable(2, 4);
        var inline = players.View.RunOf(0);
        var slots = new PlaybackTable.Slots(players, 0);
        for (var i = 0; i < 10; i++)
            Assert.True(slots.TryAdd(new Playback { Timeline = 1, Tick = (ushort)i }));
        Assert.True(players.IsSpilled(0));
        for (var i = 9; i >= 4; i--)
            players.RemoveSlot(0, i);
        Assert.Equal(4, players.SlotCountOf(0));
        Assert.False(players.IsSpilled(0));
        Assert.Equal((nint)inline, (nint)players.View.RunOf(0));
        for (var i = 0; i < 4; i++)
            Assert.Equal((ushort)i, players.View.SlotOf(0, i)->Tick);
    }

    [Fact]
    public void RatedSamplingKeepsAllLiveRowsInline()
    {
        using var world = new TimelineWorld(Kinds());
        using var players = new PlaybackTable(4);
        using var store = new KindStore(world, players);
        for (var e = 0; e < 4; e++)
            for (var tl = 1; tl <= 4; tl++)
                players.Start(e, (ushort)tl);
        world.Tick(players);
        var runs = new Playback*[4];
        for (var e = 0; e < 4; e++)
        {
            runs[e] = players.View.RunOf(e);
            Assert.Equal(4, players.SlotCountOf(e));
        }
        players.View.SlotOf(0, 2)->Rate = 32;
        players.View.SlotOf(0, 2)->Tick = 39;
        var other = runs[0][1];
        world.Tick(players);
        Assert.Equal(other.Timeline, runs[0][1].Timeline);
        Assert.Equal(other.Tick + 1, runs[0][1].Tick);
        Assert.Equal(8, sizeof(KindCrossing));
        Assert.NotEqual((nint)runs[0], (nint)store.CrossingsOf(0));
        Assert.Equal(4, players.SlotCountOf(0));
        Assert.Equal((nint)runs[0], (nint)players.View.RunOf(0));
        Assert.Equal(2, store.SamplesOf(0));
        Assert.Equal((ushort)3, players.View.SlotOf(0, 2)->Timeline);
        for (var e = 1; e < 4; e++)
        {
            Assert.Equal(4, players.SlotCountOf(e));
            Assert.Equal((nint)runs[e], (nint)players.View.RunOf(e));
            Assert.Equal(0, store.SamplesOf(e));
        }
    }
}
