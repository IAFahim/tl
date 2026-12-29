using Xunit;

namespace Tl.Rewind.Tests;

public sealed unsafe partial class UseTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(0, true)]
    [InlineData(8, false)]
    [InlineData(8, true)]
    public void ReadingAClosedLatestTickDoesNotChangeAfterLookingOrReturning(int ticks, bool packed)
    {
        using var game = new Game(packed);
        int[] rows = [0, 63, 64, Rows - 1];
        static int Value(int tick, int row) => tick * 100 + row + 1;
        static int Late(int row) => 20_000 + row;
        foreach (var row in rows) game.Bag[row] = Value(0, row);
        using var buffer = new RewindBuffer(game.Players, 5).Keep(game.Bag);

        for (var tick = 1; tick <= ticks; tick++)
        {
            foreach (var row in rows) game.Bag[row] = Value(tick, row);
            game.Step(false);
            buffer.Record();
        }

        var latest = buffer.Latest;
        Assert.Equal((long)ticks, latest);
        Assert.Equal(Math.Max(0L, latest - 5), buffer.Oldest);

        void ExpectClosed()
        {
            Assert.Equal(latest, buffer.Latest);
            foreach (var row in rows)
            {
                Assert.Equal(Value(ticks, row), buffer.Read<int>(row, latest));
                if (ticks > 0)
                    Assert.Equal(Value(ticks - 1, row), buffer.Read<int>(row, latest - 1));
            }
        }

        ExpectClosed();
        foreach (var row in rows) game.Bag[row] = Late(row);
        ExpectClosed();

        var past = Math.Max(0, ticks - 2);
        Assert.True(buffer.GoTo(past));
        Assert.Equal(ticks != 0, buffer.Looking);
        foreach (var row in rows)
            Assert.Equal(ticks == 0 ? Late(row) : Value(past, row), game.Bag[row]);
        ExpectClosed();
        if (buffer.Looking)
        {
            foreach (var row in rows) game.Bag[row] = -1;
            ExpectClosed();
        }

        buffer.Return();
        Assert.False(buffer.Looking);
        foreach (var row in rows) Assert.Equal(Late(row), game.Bag[row]);
        ExpectClosed();

        game.Step(false);
        buffer.Record();
        Assert.Equal(latest + 1, buffer.Latest);
        foreach (var row in rows)
        {
            Assert.Equal(Value(ticks, row), buffer.Read<int>(row, latest));
            Assert.Equal(Late(row), buffer.Read<int>(row, latest + 1));
        }

        Assert.True(buffer.GoTo(latest));
        foreach (var row in rows) Assert.Equal(Value(ticks, row), game.Bag[row]);
        foreach (var row in rows) game.Bag[row] = -row - 1;
        buffer.Resume();
        Assert.Equal(latest, buffer.Latest);
        Assert.False(buffer.Looking);
        foreach (var row in rows) Assert.Equal(-row - 1, buffer.Read<int>(row, latest));
    }
}
