using Tl.Gen.Tlb;
using Xunit;

namespace Tl.Rewind.Tests;

public sealed class ByteLimitTests
{
    static byte[] Library()
    {
        var timeline = new TypedTimeline { Name = "line", Duration = 32, Loops = true };
        var tlb = LibraryBake.BakeTyped(timeline, LibraryBake.Manifest(["line"], [], 60));
        return LibraryAssembler.Assemble([new LibraryPart { Name = "line", Tlb = tlb }], 60, LibrarySettings.Default);
    }

    [Theory]
    [InlineData(256, false)]
    [InlineData(512, false)]
    [InlineData(1024, false)]
    [InlineData(4096, false)]
    [InlineData(65536, false)]
    [InlineData(-1, false)]
    [InlineData(256, true)]
    [InlineData(65536, true)]
    public void FeasibleByteLimitDropsCompleteHistoryAndCanRecordAgain(int slack, bool seek)
    {
        var bytes = Library();
        long baseline;
        using (var world = new TimelineWorld(bytes))
        using (var players = new PlaybackTable(2, 4))
        {
            players.Start(0, world.Find("line"));
            world.ApplyRequests(players);
            world.Advance(players);
            using var wide = new RewindBuffer(players, 8).Keep(new int[256]);
            baseline = wide.NativeBytes;
        }

        using var live = new TimelineWorld(bytes);
        using var table = new PlaybackTable(2, 4);
        var line = live.Find("line");
        table.Start(0, line);
        live.ApplyRequests(table);
        live.Advance(table);
        var cells = new int[256];
        var cap = slack < 0 ? 0 : baseline + slack;
        using var buffer = new RewindBuffer(table, 8, cap).Keep(cells);
        Assert.Equal(baseline, buffer.NativeBytes);

        int[] rows = [3, 63, 64, 255];
        var ticks = new int[14];
        ticks[0] = table.TickOf(0, line);
        long oldest = 0;
        for (var tick = 1; tick <= 12; tick++)
        {
            for (var row = 0; row < cells.Length; row++) cells[row] = tick * 1000 + row;
            if (seek)
            {
                table.Seek(0, line, (ushort)(tick * 2));
                live.ApplyRequests(table);
            }
            live.Advance(table);
            buffer.Record();
            ticks[tick] = table.TickOf(0, line);
            Assert.Equal((long)tick, buffer.Latest);
            Assert.Equal((long)tick, buffer.Now);
            Assert.InRange(buffer.Oldest, oldest, buffer.Latest);
            oldest = buffer.Oldest;
            if (cap != 0) Assert.InRange(buffer.NativeBytes, baseline, cap);
            if (slack >= 0 && slack < 4096) Assert.Equal(buffer.Latest, buffer.Oldest);
            if (slack == -1 || slack == 65536) Assert.Equal(Math.Max(0L, tick - 8L), buffer.Oldest);
            foreach (var row in rows)
            {
                Assert.Equal(tick * 1000 + row, cells[row]);
                for (var frame = oldest; frame <= tick; frame++)
                    Assert.Equal(frame == 0 ? 0 : (int)frame * 1000 + row, buffer.Read<int>(row, frame));
            }
        }

        Assert.False(buffer.GoTo(oldest - 1));
        Assert.True(buffer.GoTo(oldest));
        Assert.Equal(ticks[(int)oldest], table.TickOf(0, line));
        foreach (var row in rows) Assert.Equal(oldest == 0 ? 0 : (int)oldest * 1000 + row, cells[row]);
        buffer.Return();
        Assert.Equal(ticks[12], table.TickOf(0, line));
        Assert.False(buffer.Looking);

        foreach (var row in rows) cells[row] = 20_000 + row;
        Assert.True(buffer.GoTo(buffer.Latest));
        foreach (var row in rows)
        {
            Assert.Equal(12_000 + row, buffer.Read<int>(row, 12));
            Assert.Equal(20_000 + row, cells[row]);
        }
        buffer.Return();
        foreach (var row in rows) Assert.Equal(20_000 + row, cells[row]);

        live.Advance(table);
        buffer.Record();
        ticks[13] = table.TickOf(0, line);
        Assert.Equal(13L, buffer.Latest);
        if (cap != 0) Assert.InRange(buffer.NativeBytes, baseline, cap);
        foreach (var row in rows)
        {
            Assert.Equal(20_000 + row, buffer.Read<int>(row, 13));
            if (buffer.Oldest <= 12) Assert.Equal(12_000 + row, buffer.Read<int>(row, 12));
        }
        Assert.True(buffer.GoTo(buffer.Oldest));
        Assert.Equal(ticks[(int)buffer.Oldest], table.TickOf(0, line));
        buffer.Return();
        Assert.Equal(ticks[13], table.TickOf(0, line));
        Assert.Equal(13L, buffer.Now);
        foreach (var row in rows) Assert.Equal(20_000 + row, cells[row]);
    }
}
