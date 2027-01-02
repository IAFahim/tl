using Xunit;

namespace Tl.Rewind.Tests;

public sealed unsafe partial class UseTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(64)]
    [InlineData(130)]
    public void KeepingTheSameRawRangeAgainDoesNotReplaceItsEarlierHistory(int count)
    {
        using var world = new TimelineWorld(Library);
        using var players = new PlaybackTable(1);
        players.Start(0, 1);
        world.ApplyRequests(players);
        world.Advance(players);
        var initialTick = players.TickOf(0, 1);
        int* first = stackalloc int[count];
        int* other = stackalloc int[count];
        new Span<int>(first, count).Fill(100);
        new Span<int>(other, count).Fill(100);
        using var buffer = new RewindBuffer(players, 8).Keep(first, count).Keep(other, count);

        first[0] = 101;
        first[count - 1] = 111;
        other[0] = 201;
        world.Advance(players);
        buffer.Record();
        var bytes = buffer.NativeBytes;
        Assert.Same(buffer, buffer.Keep(first, count));
        var repeatedBytes = buffer.NativeBytes;
        first[0] = 102;
        first[count - 1] = 112;
        other[0] = 202;
        world.Advance(players);
        buffer.Record();
        Assert.Equal(2L, buffer.Latest);
        Assert.Equal(100, buffer.Read<int>(0, 0));
        Assert.True(buffer.GoTo(0));
        Assert.Equal(initialTick, players.TickOf(0, 1));
        Assert.Equal((100, 100, 100), (first[0], first[count - 1], other[0]));
        Assert.True(buffer.GoTo(1));
        Assert.Equal((101, 111, 201), (first[0], first[count - 1], other[0]));
        buffer.Return();
        Assert.Equal((102, 112, 202), (first[0], first[count - 1], other[0]));
        Assert.Equal(bytes, repeatedBytes);
        Assert.Equal(2, buffer.Kept.Count());

        buffer.Rewind(1);
        first[0] = 103;
        first[count - 1] = 113;
        other[0] = 203;
        world.Advance(players);
        buffer.Record();
        Assert.Equal(2L, buffer.Latest);
        Assert.True(buffer.GoTo(0));
        Assert.Equal((100, 100, 100), (first[0], first[count - 1], other[0]));
        buffer.Return();
        Assert.Equal((103, 113, 203), (first[0], first[count - 1], other[0]));
    }

    [Fact]
    public void RawRangeRegistrationRetainsDistinctTypesLengthsAndLeave()
    {
        using var world = new TimelineWorld(Library);
        using var players = new PlaybackTable(1);
        world.ApplyRequests(players);
        int* held = stackalloc int[2];
        held[0] = -1;
        held[1] = 10;
        using var buffer = new RewindBuffer(players, 8).Keep(held, 2);
        buffer.Keep(held, 2);
        buffer.Keep((uint*)held, 2);
        buffer.Keep(held, 1);
        buffer.Keep(held, 0);
        buffer.Keep(held, 0);
        Assert.Equal(new[] { "Int32", "UInt32", "Int32", "Int32" }, buffer.Kept);
        Assert.Equal(-1, buffer.Read<int>(0, buffer.Latest));
        Assert.Equal(uint.MaxValue, buffer.Read<uint>(0, buffer.Latest));
        buffer.Leave<int>();
        Assert.Equal("UInt32", Assert.Single(buffer.Kept));
        Assert.Throws<ArgumentException>(() => buffer.Read<int>(0, buffer.Latest));
        Assert.Equal(uint.MaxValue, buffer.Read<uint>(0, buffer.Latest));
        buffer.Leave<uint>();
        Assert.Empty(buffer.Kept);

        buffer.Keep(held, 2);
        held[0] = 20;
        world.Advance(players);
        buffer.Record();
        Assert.True(buffer.GoTo(0));
        Assert.Equal((-1, 10), (held[0], held[1]));
        buffer.Return();
        Assert.Equal((20, 10), (held[0], held[1]));
        Assert.Equal("Int32", Assert.Single(buffer.Kept));
    }
}
