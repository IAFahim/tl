using Xunit;

namespace Tl.Rewind.Tests;

public sealed unsafe partial class UseTests
{
    [Fact]
    public void KeepingTheSameArrayAgainDoesNotReplaceItsEarlierHistory()
    {
        using var world = new TimelineWorld(Library);
        using var players = new PlaybackTable(1);
        players.Start(0, 1);
        world.ApplyRequests(players);
        world.Advance(players);
        var initialTick = players.TickOf(0, 1);
        int[] first = [100], other = [200];
        using var buffer = new RewindBuffer(players, 8).Keep(first).Keep(other);

        Step(101, 201);
        var bytes = buffer.NativeBytes;
        Assert.Same(buffer, buffer.Keep(first));
        var repeatedBytes = buffer.NativeBytes;
        Step(102, 202);
        Assert.Equal(2L, buffer.Latest);
        Assert.True(buffer.GoTo(0));
        Assert.Equal(initialTick, players.TickOf(0, 1));
        Assert.Equal((100, 200), (first[0], other[0]));
        Assert.True(buffer.GoTo(1));
        Assert.Equal((101, 201), (first[0], other[0]));
        buffer.Return();
        Assert.Equal((102, 202), (first[0], other[0]));
        Assert.Equal(bytes, repeatedBytes);
        Assert.Equal(2, buffer.Kept.Count());

        buffer.Rewind(1);
        Step(103, 203);
        Assert.Equal(2L, buffer.Latest);
        Assert.True(buffer.GoTo(0));
        Assert.Equal((100, 200), (first[0], other[0]));
        buffer.Return();
        Assert.Equal((103, 203), (first[0], other[0]));

        void Step(int a, int b)
        {
            first[0] = a;
            other[0] = b;
            world.Advance(players);
            buffer.Record();
        }
    }

    [Fact]
    public void DistinctArraysOfOneTypeAndKeepingAgainAfterLeaveStayIndependent()
    {
        using var world = new TimelineWorld(Library);
        using var players = new PlaybackTable(1);
        players.Start(0, 1);
        world.ApplyRequests(players);
        world.Advance(players);
        int[] first = [10], other = [10];
        using var buffer = new RewindBuffer(players, 8).Keep(first).Keep(other);
        first[0] = 11;
        other[0] = 21;
        world.Advance(players);
        buffer.Record();
        Assert.True(buffer.GoTo(0));
        Assert.Equal((10, 10), (first[0], other[0]));
        Assert.Throws<InvalidOperationException>(() => buffer.Keep(first));
        buffer.Return();
        Assert.Equal((11, 21), (first[0], other[0]));
        buffer.Leave<int>();
        Assert.Empty(buffer.Kept);
        buffer.Keep(first);
        Assert.Single(buffer.Kept);
        first[0] = 12;
        other[0] = 22;
        world.Advance(players);
        buffer.Record();
        Assert.True(buffer.GoTo(1));
        Assert.Equal((11, 22), (first[0], other[0]));
        buffer.Return();
        Assert.Equal((12, 22), (first[0], other[0]));
    }

    [Fact]
    public void CompatibleArrayViewsStillHaveDistinctRegistrationTypes()
    {
        using var world = new TimelineWorld(Library);
        using var players = new PlaybackTable(1);
        world.ApplyRequests(players);
        int[] signed = [-1];
        var unsigned = (uint[])(object)signed;
        Assert.Same(signed, unsigned);
        using var buffer = new RewindBuffer(players, 8).Keep(signed).Keep(unsigned);
        Assert.Equal(new[] { "Int32", "UInt32" }, buffer.Kept);
        Assert.Equal(-1, buffer.Read<int>(0, buffer.Latest));
        Assert.Equal(uint.MaxValue, buffer.Read<uint>(0, buffer.Latest));
        buffer.Leave<int>();
        Assert.Equal("UInt32", Assert.Single(buffer.Kept));
        Assert.Throws<ArgumentException>(() => buffer.Read<int>(0, buffer.Latest));
        Assert.Equal(uint.MaxValue, buffer.Read<uint>(0, buffer.Latest));
    }
}
