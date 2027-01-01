using Xunit;

namespace Tl.Core.Tests;

public sealed class DetachedTableTests
{
    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(12)]
    public void AnEntityThatEndsAfterTheKindStoreIsGoneLeavesItsNeighbourAlone(int detach)
    {
        using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "kinds.tlib")));
        using var players = new PlaybackTable(2, 1);
        using (var kinds = new KindStore(world, players))
        {
            players.Start(0, 4);
            players.Start(0, 2);
            players.Start(1, 3);
            for (var tick = 0; tick < detach; tick++) world.Tick(players);
        }
        for (var tick = detach; tick < 30; tick++)
        {
            Assert.Equal(1, players.SlotCountOf(1));
            Assert.Equal(tick - 1, players.TickOf(1, 3));
            world.Advance(players);
        }
        Assert.Equal(0, players.CountOf(0));
    }
}
