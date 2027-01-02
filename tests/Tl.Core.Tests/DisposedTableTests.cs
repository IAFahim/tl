using Xunit;

namespace Tl.Core.Tests;

public sealed class DisposedTableTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(-1, 0)]
    [InlineData(4, 0)]
    [InlineData(1, -1)]
    [InlineData(1, PlaybackTable.MaxSlots)]
    public void DisposedInstanceKeyQueriesThrowEvenWithoutKeys(int entity, int slot)
    {
        using var players = new PlaybackTable(4);
        Assert.Equal(0u, players.InstanceKeyOf(entity, slot));
        players.Dispose();
        Assert.Throws<ObjectDisposedException>(() => players.InstanceKeyOf(entity, slot));
    }

    [Fact]
    public void AKeyedPlayCanBeRetiredBeforeDisposingTheTable()
    {
        using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "v1.tlib")));
        using var players = new PlaybackTable(4);
        players.Start(1, 1, 0, 77);
        world.ApplyRequests(players);
        Assert.Equal(1, players.SlotCountOf(1));
        Assert.Equal(77u, players.InstanceKeyOf(1, 0));
        Assert.Equal(0u, players.InstanceKeyOf(0, 0));
        players.StopInstance(1, 77);
        world.ApplyRequests(players);
        Assert.Equal(0, players.SlotCountOf(1));
        Assert.Equal(0u, players.InstanceKeyOf(1, 0));
        players.Dispose();
        Assert.Throws<ObjectDisposedException>(() => players.InstanceKeyOf(1, 0));
    }

    [Fact]
    public void ADisposedTableWithLiveKeysThrowsForEveryKeyQuery()
    {
        using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "v1.tlib")));
        using var players = new PlaybackTable(4);
        var alias = players;
        players.Start(1, 1, 0, 77);
        players.Start(2, 1, 0, 91);
        world.ApplyRequests(players);
        Assert.Equal(1, players.SlotCountOf(1));
        Assert.Equal(1, players.SlotCountOf(2));
        (int Entity, int Slot, uint Key)[] queries =
        [
            (1, 0, 77u), (2, 0, 91u), (1, 1, 0u), (0, 0, 0u),
            (-1, 0, 0u), (4, 0, 0u), (1, -1, 0u), (1, PlaybackTable.MaxSlots, 0u)
        ];
        foreach (var (entity, slot, key) in queries)
            Assert.Equal(key, players.InstanceKeyOf(entity, slot));

        players.Dispose();
        Assert.Equal(4, alias.EntityCapacity);
        foreach (var (entity, slot, _) in queries)
        {
            var error = Assert.Throws<ObjectDisposedException>(() => alias.InstanceKeyOf(entity, slot));
            Assert.Equal(nameof(PlaybackTable), error.ObjectName);
        }

        alias.Dispose();
        Assert.Equal(4, players.EntityCapacity);
        Assert.Equal(nameof(PlaybackTable), Assert.Throws<ObjectDisposedException>(() => players.InstanceKeyOf(1, 0)).ObjectName);
    }

    [Fact]
    public void ADisposedTableThrows()
    {
        using var world = new TimelineWorld(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "v1.tlib")));
        using var image = new PlaybackImage();
        var players = new PlaybackTable(4);
        players.Start(1, 1);
        world.ApplyRequests(players, true);
        world.Advance(players);
        players.Save(image);
        Assert.Equal(1, players.SlotCountOf(1));
        players.Dispose();
        players.Dispose();
        Action[] uses = [() => players.CountOf(1), () => players.SlotCountOf(1), () => players.IsPlaying(1, 1), () => players.Find(1, 1, out _), () => players.Start(1, 1), () => players.Start(1, 1, 0, 7), () => players.StopInstance(1, 7), () => players.StopAll(1),
            () => players.Seek(1, 1, 3), () => players.SetSpeed(1, 1, 8), () => players.Reset(1), () => players.Save(image), () => players.Restore(image), () => _ = players.View];
        foreach (var use in uses) Assert.Throws<ObjectDisposedException>(use);
    }
}
