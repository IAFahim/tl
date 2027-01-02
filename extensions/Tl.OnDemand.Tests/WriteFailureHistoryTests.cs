using System.Runtime.InteropServices;
using Arena;
using Tl;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed class WriteFailureHistoryTests
{
    static byte[] Library() => Libraries.Of(
        Libraries.Line(100, true, null, (0, 100, new BiteClip { Damage = 1 })),
        Libraries.Line(100, true, null, (0, 5, new TollClip { By = 2 }), (5, 6, new TollClip { By = 0 }), (6, 100, new TollClip { By = 4 })));

    static void PlayToll(OnDemandTable<TollView> table, int bad)
    {
        table[0].Start(1);
        table[1].Start(1);
        table[bad].Start(2);
        for (var i = 0; i < 6; i++) table.Tick();
        Assert.Equal((6, -6, -6), (table.Now, table.Read<Life>(0).Value, table.Read<Life>(1).Value));
    }

    static byte[] Slots<TRow>(OnDemandTable<TRow> table, int entity) where TRow : unmanaged, IOnDemandRow
    {
        var slots = new Playback[PlaybackTable.MaxSlots];
        return MemoryMarshal.AsBytes(slots.AsSpan(0, table.Slots(entity, slots))).ToArray();
    }

    static void Same(OnDemandTable<TollView> a, OnDemandTable<TollView> b, int bad = -1)
    {
        Assert.Equal((a.Now, a.DroppedStarts), (b.Now, b.DroppedStarts));
        for (var e = 0; e < 2; e++)
        {
            Assert.Equal(a.Read<Life>(e).Value, b.Read<Life>(e).Value);
            Assert.Equal(Slots(a, e), Slots(b, e));
            if (e == bad) continue;
            Assert.Equal(a.Read<Purse>(e).Value, b.Read<Purse>(e).Value);
            Assert.Equal(a.Read<Fee>(e).Value, b.Read<Fee>(e).Value);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void FailedWritesDoNotKeepUndoHistory(int depth)
    {
        using var world = new TimelineWorld(Library());
        using var table = new OnDemandTable<TollView>(world, 2, rewindTicks: depth);
        using var clean = new OnDemandTable<TollView>(world, 2, rewindTicks: depth);
        PlayToll(table, 0);
        PlayToll(clean, 0);
        var before = table.NativeBytes;
        Assert.Throws<DivideByZeroException>(() => table.Write(0, new Life { Value = 71 }));
        var first = table.NativeBytes;
        for (var i = 0; i < 512; i++)
        {
            var value = i;
            Assert.Throws<DivideByZeroException>(() => table.Write(0, new Life { Value = value }));
        }
        var after = table.NativeBytes;
        Same(table, clean, 0);
        Assert.Equal((before, before), (first, after));

        table.Tick(); clean.Tick();
        table.Write(0, new Life { Value = 50 }); clean.Write(0, new Life { Value = 50 });
        Same(table, clean);
        Assert.Equal((50, 25), (table.Read<Life>(0).Value, table.Read<Purse>(0).Value));
        if (depth == 0) return;
        table.Rewind(6); clean.Rewind(6); Same(table, clean, 0);
        table.Tick(); clean.Tick(); Same(table, clean);
    }

    [Fact]
    public void FirstWriteAtCurrentAnchorCanStillBeUndone()
    {
        using var world = new TimelineWorld(Library());
        using var table = new OnDemandTable<TollView>(world, 2, rewindTicks: 4);
        using var clean = new OnDemandTable<TollView>(world, 2, rewindTicks: 4);
        table[0].Start(1); clean[0].Start(1);
        table.Tick(); clean.Tick();
        Same(table, clean);
        Assert.Equal(-1, table.Read<Life>(0).Value);
        table.Write(0, new Life { Value = 100 });
        var once = table.NativeBytes;
        for (var i = 0; i < 513; i++) table.Write(0, new Life { Value = 101 + i });
        Assert.Equal((613, once), (table.Read<Life>(0).Value, table.NativeBytes));
        table.Rewind(1);
        Same(table, clean);
        Assert.Equal(-1, table.Read<Life>(0).Value);
        table.Tick(); clean.Tick(); Same(table, clean);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void ALiveReadFailureKeepsEarlierWritesAndRestoresBothRows(int depth)
    {
        using var world = new TimelineWorld(Library());
        using var table = new OnDemandTable<TollView>(world, 2, rewindTicks: depth);
        using var clean = new OnDemandTable<TollView>(world, 2, rewindTicks: depth);
        PlayToll(table, 1);
        PlayToll(clean, 1);
        table.Write(0, new Life { Value = 42 }); clean.Write(0, new Life { Value = 42 });
        table[0].Pause(1);
        table[1].Pause(1);
        Assert.Throws<DivideByZeroException>(table.Tick);
        Same(table, clean, 1);
        Assert.Equal((6, 42), (table.Now, table.Read<Life>(0).Value));
        table.Tick(); clean.Tick(); Same(table, clean);
        if (depth == 0) return;
        table.Rewind(6); clean.Rewind(6); Same(table, clean, 1);
        Assert.Equal(-6, table.Read<Life>(0).Value);
        table.Tick(); clean.Tick(); Same(table, clean);
    }

    [Fact]
    public void AScheduledReadAheadMatchesTheValueThatArrives()
    {
        using var world = new TimelineWorld(Libraries.Single(9, false, (0, 9, new HeatClip { Rate = 1 })));
        using var table = new OnDemandTable<ArenaView>(world, 1, rewindTicks: 8);
        using var future = new OnDemandTable<ArenaView>(world, 1, rewindTicks: 8);
        foreach (var arm in new[] { table, future })
        {
            arm[0].Start(1, 8);
            arm[0].SetSpeed(1, 4);
            arm[0].Reverse(1, true);
            arm.Tick();
        }
        var now = table.Now;
        var slots = Slots(table, 0);
        var forecast = table.Read<Heat>(0, 3).Value;
        Assert.Equal(now, table.Now);
        Assert.Equal(slots, Slots(table, 0));
        for (var i = 0; i < 3; i++) future.Tick();
        Assert.Equal((-1f, forecast), (forecast, future.Read<Heat>(0).Value));
        for (var i = 0; i < 3; i++) table.Tick();
        Assert.Equal(forecast, table.Read<Heat>(0).Value);
        Assert.Equal(Slots(future, 0), Slots(table, 0));
    }
}
