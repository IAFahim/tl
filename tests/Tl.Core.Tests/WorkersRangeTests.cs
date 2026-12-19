using Xunit;

namespace Tl.Core.Tests;

public sealed unsafe class WorkersRangeTests
{
    static int Entity(long word, int n) => word <= 0 ? 0 : (int)Math.Min(word * 64, n);

    [Fact]
    public void ClampRangeMapsEveryWordRangeToItsEntitiesInsideTheTable()
    {
        foreach (var n in new[] { 0, 1, 63, 64, 65, 127, 128, 129, 1000 })
            for (var first = -2; first <= 20; first++)
                for (var last = -2; last <= 20; last++)
                {
                    TlWorkers.ClampRange(n, first, last, out var firstEntity, out var endEntity);
                    var expectedFirst = Entity(first, n);
                    Assert.Equal(expectedFirst, firstEntity);
                    Assert.Equal(Math.Max(expectedFirst, Entity(last, n)), endEntity);
                    Assert.InRange(firstEntity, 0, n);
                    Assert.InRange(endEntity, firstEntity, n);
                }
    }

    [Fact]
    public void ClampRangeStaysInsideTheTableAtTheIntLimits()
    {
        foreach (var (first, last) in new[] { (int.MinValue, int.MaxValue), (int.MaxValue, int.MinValue), (int.MaxValue, int.MaxValue), (int.MinValue, int.MinValue) })
        {
            TlWorkers.ClampRange(200, first, last, out var firstEntity, out var endEntity);
            Assert.InRange(firstEntity, 0, 200);
            Assert.InRange(endEntity, firstEntity, 200);
        }
    }

    static ulong Next(ref ulong state)
    {
        state ^= state << 13;
        state ^= state >> 7;
        state ^= state << 17;
        return state;
    }

    static int Count(ulong* bits, int from, int to)
    {
        var count = 0;
        for (var w = from; w < to; w++) count += System.Numerics.BitOperations.PopCount(bits[w]);
        return count;
    }

    [Fact]
    public void SplitCutsEachChunkAtTheWordThatFillsItAndEndsAtTheLastWord()
    {
        var state = 0x9E3779B97F4A7C15UL;
        var bits = stackalloc ulong[333];
        var ends = stackalloc int[500];
        foreach (var words in new[] { 0, 1, 2, 7, 64, 333 })
            foreach (var chunks in new[] { 1, 2, 3, 8, 64, 500 })
                for (var density = 0; density < 4; density++)
                {
                    for (var w = 0; w < words; w++)
                    {
                        var r = Next(ref state);
                        bits[w] = density switch { 0 => 0, 1 => r & Next(ref state) & Next(ref state), 2 => r, _ => ulong.MaxValue };
                    }
                    TlWorkers.Split(bits, words, ends, chunks);
                    var target = Math.Max(1, (Count(bits, 0, words) + chunks - 1) / chunks);
                    Assert.Equal(words, ends[chunks - 1]);
                    var start = 0;
                    for (var c = 0; c < chunks; c++)
                    {
                        Assert.InRange(ends[c], start, words);
                        if (c < chunks - 1 && ends[c] < words)
                        {
                            Assert.True(ends[c] > start);
                            Assert.True(Count(bits, start, ends[c]) >= target);
                            Assert.True(Count(bits, start, ends[c] - 1) < target);
                        }
                        start = ends[c];
                    }
                }
    }

    [Fact]
    public void SplitRejectsMissingBuffersAndEmptyChunkCounts()
    {
        var bits = stackalloc ulong[1];
        var ends = stackalloc int[1];
        var bitsAt = (nint)bits;
        var endsAt = (nint)ends;
        Assert.Throws<ArgumentNullException>(() => TlWorkers.Split(null, 1, (int*)endsAt, 1));
        Assert.Throws<ArgumentNullException>(() => TlWorkers.Split((ulong*)bitsAt, 1, null, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => TlWorkers.Split((ulong*)bitsAt, -1, (int*)endsAt, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => TlWorkers.Split((ulong*)bitsAt, 1, (int*)endsAt, 0));
    }
}
