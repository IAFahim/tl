using System.Runtime.InteropServices;
using Arena;
using Tl;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed class ReloadFailureQueueTests
{
    static byte[] Library(int by) => Libraries.Of(
        Libraries.Line(9, true, null, (0, 9, new BiteClip { Damage = 1 })),
        Libraries.Line(9, true, null, (0, 5, new FeeClip { By = 2 }), (5, 6, new FeeClip { By = by })));

    static byte[] Slots(OnDemandTable<TollView> table, int entity)
    {
        var slots = new Playback[PlaybackTable.MaxSlots];
        return MemoryMarshal.AsBytes(slots.AsSpan(0, table.Slots(entity, slots))).ToArray();
    }

    static void Begin(OnDemandTable<TollView> table)
    {
        table[0].Start(1);
        table.Tick();
        Assert.Equal((1, 1, -1, 0, 0), (table.Now, table.CountOf(0), table.Read<Life>(0).Value,
            table.CountOf(1), table.Read<Life>(1).Value));
    }

    static void Refused(OnDemandTable<TollView> table)
    {
        var failed = Assert.Throws<InvalidOperationException>(table.Tick);
        Assert.Contains("Kind 'Arena.FeeKind' can't be worked out at tick 5 of timeline 2: ", failed.Message);
        Assert.IsType<DivideByZeroException>(failed.InnerException);
        Assert.Equal((1, 1, -1, 0, 0), (table.Now, table.CountOf(0), table.Read<Life>(0).Value,
            table.CountOf(1), table.Read<Life>(1).Value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void AFailedLibraryRefreshDoesNotReplayOldRequestsAfterRecovery(int depth)
    {
        byte[] good = Library(4);
        using var world = new TimelineWorld(good);
        using var busy = new OnDemandTable<TollView>(world, 2, rewindTicks: depth);
        using var clean = new OnDemandTable<TollView>(world, 2, rewindTicks: depth);
        Begin(busy);
        Begin(clean);
        world.Reload(Library(0));
        busy[0].Pause(1);
        busy[1].Start(1);
        var first = Slots(busy, 0);
        Refused(busy);
        Refused(clean);
        Assert.Equal(first, Slots(busy, 0));
        Assert.Equal(Slots(clean, 0), Slots(busy, 0));

        world.Reload(good);
        busy.Tick();
        clean.Tick();
        Console.WriteLine($"ONDEMAND_RELOAD_QUEUE depth={depth} now={busy.Now} busyCount1={busy.CountOf(1)} cleanCount1={clean.CountOf(1)} busyLife1={busy.Read<Life>(1).Value} cleanLife1={clean.Read<Life>(1).Value}");
        Assert.Equal(2, busy.Now);
        Assert.Equal(clean.Now, busy.Now);
        Assert.Equal(clean.DroppedStarts, busy.DroppedStarts);
        Assert.Equal(0, clean.CountOf(1));
        Assert.Equal(clean.CountOf(1), busy.CountOf(1));
        for (var e = 0; e < 2; e++)
        {
            Assert.Equal(clean.Read<Life>(e).Value, busy.Read<Life>(e).Value);
            Assert.Equal(clean.Read<Fee>(e).Value, busy.Read<Fee>(e).Value);
            Assert.Equal(Slots(clean, e), Slots(busy, e));
        }

        busy[1].Start(1);
        clean[1].Start(1);
        busy.Tick();
        clean.Tick();
        Assert.Equal((1, -1), (busy.CountOf(1), busy.Read<Life>(1).Value));
        Assert.Equal(Slots(clean, 1), Slots(busy, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void AGoodLibraryRefreshStillAppliesQueuedRequests(int depth)
    {
        using var world = new TimelineWorld(Library(4));
        using var table = new OnDemandTable<TollView>(world, 2, rewindTicks: depth);
        Begin(table);
        world.Reload(Library(3));
        table[1].Start(1);
        table.Tick();
        Assert.Equal((2, 1, -1), (table.Now, table.CountOf(1), table.Read<Life>(1).Value));
    }
}
