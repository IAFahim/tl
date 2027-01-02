using Xunit;

namespace Tl.Rewind.Tests;

public sealed unsafe partial class UseTests
{
    static void AssertKeyedLifetime(PlaybackTable players, int tick, uint key)
    {
        Assert.Equal(1, players.SlotCountOf(0));
        Assert.Equal(tick, players.TickOf(0, 1));
        Assert.Equal(key, players.InstanceKeyOf(0, 0));
    }

    static void StartKeyedLifetime(TimelineWorld world, PlaybackTable players)
    {
        Assert.Equal((ushort)1, world.Find("a-walk"));
        players.Start(0, 1, 0, 7);
        world.ApplyRequests(players);
        world.Advance(players);
        AssertKeyedLifetime(players, 1, 7);
    }

    static void RecordKeyedLifetimeChange(TimelineWorld world, PlaybackTable players, RewindBuffer buffer)
    {
        world.Advance(players);
        buffer.Record();
        AssertKeyedLifetime(players, 2, 7);
        var at = (ushort)players.TickOf(0, 1);
        players.StopInstance(0, 7);
        players.Start(0, 1, at, 9);
        world.ApplyRequests(players);
        world.Advance(players);
        buffer.Record();
        Assert.Equal(2L, buffer.Latest);
        AssertKeyedLifetime(players, 3, 9);
        Assert.True(buffer.GoTo(1));
        AssertKeyedLifetime(players, 2, 7);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeyedHistoryFailsFastAfterItsPlaybackTableIsDisposed(bool looking)
    {
        using var world = new TimelineWorld(Library);
        using var players = new PlaybackTable(1, 2);
        StartKeyedLifetime(world, players);
        using var buffer = new RewindBuffer(players, 8);
        RecordKeyedLifetimeChange(world, players, buffer);
        if (!looking)
        {
            buffer.Return();
            AssertKeyedLifetime(players, 3, 9);
        }
        else Assert.Throws<InvalidOperationException>(() => buffer.Record());
        Assert.Equal(looking, buffer.Looking);
        Assert.False(buffer.GoTo(-1));
        var before = (buffer.Now, buffer.Latest, buffer.Oldest, buffer.Looking, buffer.Repeating);

        players.Dispose();

        Assert.Throws<ObjectDisposedException>(() => buffer.Record());
        Assert.Throws<ObjectDisposedException>(() => buffer.GoTo(0));
        Assert.Throws<ObjectDisposedException>(() => buffer.GoTo(-1));
        Assert.Throws<ObjectDisposedException>(() => buffer.Return());
        Assert.Throws<ObjectDisposedException>(() => buffer.Resume());
        var replayed = false;
        Assert.Throws<ObjectDisposedException>(() => buffer.Again(0, () => replayed = true));
        Assert.False(replayed);
        Assert.Equal(before, (buffer.Now, buffer.Latest, buffer.Oldest, buffer.Looking, buffer.Repeating));
    }

    [Fact]
    public void DisposingKeyedHistoryBeforeItsPlaybackTableRestoresThePresentAndAllowsNewHistory()
    {
        using var world = new TimelineWorld(Library);
        using var players = new PlaybackTable(1, 2);
        StartKeyedLifetime(world, players);
        using (var buffer = new RewindBuffer(players, 8))
        {
            RecordKeyedLifetimeChange(world, players, buffer);
            Assert.True(buffer.Looking);
        }
        AssertKeyedLifetime(players, 3, 9);

        using var next = new RewindBuffer(players, 8);
        world.Advance(players);
        next.Record();
        AssertKeyedLifetime(players, 4, 9);
        Assert.True(next.GoTo(0));
        AssertKeyedLifetime(players, 3, 9);
        next.Return();
        AssertKeyedLifetime(players, 4, 9);
    }
}
