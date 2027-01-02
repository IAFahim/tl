using Arena;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed class PausedSettersTests
{
    const ushort Chained = 1, Empty = 2, Inside = 3, Stance = 4, Whole = 5;

    static byte[] Library() => Libraries.Of(
        Libraries.Line(4, false, "line2", (0, 4, new ShieldClip { Strength = 1 })),
        new() { Duration = 40, Loops = true },
        Libraries.Line(600, false, null, (2, 6, new ShieldClip { Strength = 1 })),
        Libraries.Line(8, true, null, (0, 6, new ShieldClip { Strength = 2 })),
        Libraries.Line(4, false, null, (0, 4, new ShieldClip { Strength = 1 })));

    static string Play(OnDemandTable<ArenaView> table, int ticks, int every)
    {
        var seen = new List<int>();
        for (var i = 1; i <= ticks; i++)
        {
            table.Tick();
            if (i % every == 0) seen.Add(table.Read<Shield>(0).Strength);
        }
        return string.Join(" ", seen);
    }

    [Theory]
    [InlineData(Inside, 16, 1, "2 2 3 3 3 3 2 2 2 2 2 2 2 2")]
    [InlineData(Whole, 16, 1, "3 3 3 3 2 2 2 2")]
    [InlineData(Chained, 16, 1, "3 3 3 3 2 2 2 2")]
    [InlineData(Whole, 32, 1, "3 3 2 2 2 2")]
    [InlineData(Chained, 32, 1, "3 3 2 2 2 2")]
    [InlineData(Whole, 8, 1, "2 3 3 3 3 3 3 3 3 2 2 2")]
    [InlineData(Inside, 16, 100, "2 2 2 2 2 2 2 2")]
    [InlineData(Whole, 16, 100, "2 2")]
    [InlineData(Whole, 1, 50, "3 2 2")]
    [InlineData(Chained, 16, 100, "2 2")]
    public void AnotherPlaybackComesAndGoesOverAPausedSetter(ushort visitor, ushort speed, int every, string expected)
    {
        using var world = new TimelineWorld(Library());
        using var table = new OnDemandTable<ArenaView>(world, 1, 2);
        table[0].Start(Stance);
        Assert.Equal("2 2 2", Play(table, 3, 1));
        table[0].Pause(Stance);
        Assert.Equal("2 2", Play(table, 2, 1));
        table[0].Start(visitor);
        if (speed != 16) table[0].SetSpeed(visitor, speed);
        Assert.Equal(expected, Play(table, expected.Split(' ').Length * every, every));
        table[0].Resume(Stance);
        Assert.Equal("2 2 2 0 0 2", Play(table, 6, 1));
    }

    [Fact]
    public void APausedSetterDoesNotOverwriteARowWhereNothingOfItsKindMoved()
    {
        using var world = new TimelineWorld(Library());
        using var table = new OnDemandTable<ArenaView>(world, 1, 2);
        table[0].Start(Stance);
        Play(table, 3, 1);
        table[0].Pause(Stance);
        Play(table, 1, 1);
        table.Write(0, new Shield { Strength = 99 });
        Assert.Equal("99 99 99", Play(table, 3, 1));
        table[0].Start(Empty);
        Assert.Equal("99 99 99", Play(table, 150, 50));
    }
}
