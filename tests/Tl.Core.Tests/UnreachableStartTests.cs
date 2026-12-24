using Xunit;

namespace Tl.Core.Tests;

public sealed unsafe class UnreachableStartTests
{
    static byte[] Kinds() => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "kinds.tlib"));

    static ushort FirstTimelineWithKinds(TimelineWorld world)
    {
        var section = world.View.Kinds;
        for (ushort timeline = 1; timeline <= section.TimelineCount; timeline++)
            if (section.TimelineOf(timeline)->KindMask != 0)
                return timeline;
        return 0;
    }

    static string[] KindNames(TimelineWorld world)
    {
        var section = world.View.Kinds;
        var names = new string[section.KindCount];
        for (var kind = 0; kind < names.Length; kind++) names[kind] = section.NameOf(kind);
        return names;
    }

    [Fact]
    public void AStartTheEntityCannotHoldIsCountedAndDroppedOrThrowsInCheckedBuilds()
    {
        using var world = new TimelineWorld(Kinds());
        using var players = new PlaybackTable(2);
        var timeline = FirstTimelineWithKinds(world);
        Assert.NotEqual(0, timeline);
        using var kinds = new KindStore(world, players, KindNames(world), [~0ul, 0ul]);
        players.Start(0, timeline);
        players.Start(1, timeline);
#if TL_CHECKED
        var thrown = Assert.Throws<ArgumentException>(() => world.Tick(players));
        Assert.Contains("cannot reach kind", thrown.Message);
        Assert.Equal(0, players.SlotCountOf(0));
#else
        world.Tick(players);
        Assert.Equal(1L, players.DroppedStarts);
        Assert.True(players.IsPlaying(0, timeline));
        Assert.False(players.IsPlaying(1, timeline));
        Assert.Equal(0, players.SlotCountOf(1));
        players.Start(1, timeline);
        world.Tick(players);
        Assert.Equal(2L, players.DroppedStarts);
#endif
    }

#if !TL_CHECKED
    [Fact]
    public void ARetriedUnreachableStartAllocatesNothing()
    {
        using var world = new TimelineWorld(Kinds());
        using var players = new PlaybackTable(2);
        var timeline = FirstTimelineWithKinds(world);
        using var kinds = new KindStore(world, players, KindNames(world), [~0ul, 0ul]);
        for (var i = 0; i < 8; i++) { players.Start(1, timeline); world.Tick(players); }
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 256; i++) { players.Start(1, timeline); world.Tick(players); }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0L, allocated);
        Assert.Equal(264L, players.DroppedStarts);
    }
#endif

    [Fact]
    public void AStartOfIdZeroFromAFindMissIsANoOp()
    {
        using var world = new TimelineWorld(Kinds());
        using var players = new PlaybackTable(1);
        using var kinds = new KindStore(world, players);
        players.Start(0, world.Find("no such timeline"));
        world.Tick(players);
        Assert.Equal(0, players.SlotCountOf(0));
        Assert.Equal(0L, players.DroppedStarts);
        var timeline = FirstTimelineWithKinds(world);
        players.Start(0, 0);
        players.Start(0, timeline);
        world.Tick(players);
        Assert.True(players.IsPlaying(0, timeline));
        Assert.Equal(1, players.SlotCountOf(0));
    }

    [Fact]
    public void AReachableStartCountsNothing()
    {
        using var world = new TimelineWorld(Kinds());
        using var players = new PlaybackTable(2);
        using var kinds = new KindStore(world, players);
        var timeline = FirstTimelineWithKinds(world);
        players.Start(0, timeline);
        players.Start(1, timeline);
        world.Tick(players);
        Assert.Equal(0L, players.DroppedStarts);
        Assert.True(players.IsPlaying(0, timeline));
        Assert.True(players.IsPlaying(1, timeline));
    }

    [Theory]
    [InlineData(255, 0)]
    [InlineData(256, 0)]
    [InlineData(257, 1)]
    [InlineData(300, 44)]
    public void OverflowCountsAtAdmissionAndRestoresWithPendingRequests(int starts, long dropped)
    {
        using var world = new TimelineWorld(Kinds());
        using var players = new PlaybackTable(2);
        using var kinds = new KindStore(world, players);
        using var checkpoint = new PlaybackImage();
        for (int i = 0; i < starts; i++) players.Start(0, 2);
        players.Start(1, 2);
        players.Save(checkpoint);
        for (int pass = 0; pass < 2; pass++)
        {
            if (pass != 0) players.Restore(checkpoint);
            Assert.Equal(0, players.DroppedStarts);
            world.ApplyRequests(players);
            Assert.Equal(Math.Min(starts, PlaybackTable.MaxSlots), players.SlotCountOf(0));
            Assert.Equal(1, players.SlotCountOf(1));
            Assert.Equal(dropped, players.DroppedStarts);
            players.Reset(0);
            players.Start(0, 2);
            world.ApplyRequests(players);
            Assert.Equal(1, players.SlotCountOf(0));
            Assert.Equal(dropped, players.DroppedStarts);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FullChannelReplacementOnlyDropsWhenItCannotFreeThePreviousSlot(bool pending)
    {
        using var world = new TimelineWorld(Kinds());
        using var players = new PlaybackTable(1);
        using var kinds = pending ? new KindStore(world, players) : null;
        players.Start(0, 1);
        for (uint key = 1; key < PlaybackTable.MaxSlots; key++) players.Start(0, 2, 0, key);
        players.Start(0, 2, 0, 1);
        players.Start(0, 0);
        players.Start(0, 3);
        world.ApplyRequests(players);
        Assert.Equal(PlaybackTable.MaxSlots, players.SlotCountOf(0));
        Assert.Equal(pending ? 1 : 0, players.DroppedStarts);
        Assert.Equal(pending, players.IsPlaying(0, 1));
        Assert.Equal(!pending, players.IsPlaying(0, 3));
        Assert.Equal(1u, players.InstanceKeyOf(0, 1));
    }

    [Fact]
    public void RejectedStartsOnAFullRowDoNotAllocate()
    {
        using var world = new TimelineWorld(Kinds());
        using var players = new PlaybackTable(1);
        using var kinds = new KindStore(world, players);
        for (int i = 0; i < PlaybackTable.MaxSlots; i++) players.Start(0, 2);
        world.ApplyRequests(players);
        for (int i = 0; i < 8; i++) { players.Start(0, 2); world.ApplyRequests(players); }
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 64; i++) { players.Start(0, 2); world.ApplyRequests(players); }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, allocated);
        Assert.Equal(72, players.DroppedStarts);
    }
}
