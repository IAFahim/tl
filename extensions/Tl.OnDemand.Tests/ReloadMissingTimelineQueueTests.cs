using System.Runtime.InteropServices;
using Arena;
using Tl;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed class ReloadMissingTimelineQueueTests
{
    static byte[] Library(byte first, bool second) => second
        ? Libraries.Of(Libraries.Line(9, true, null, (0, 9, new BiteClip { Damage = first })),
            Libraries.Line(9, true, null, (0, 9, new BiteClip { Damage = 2 })))
        : Libraries.Single(9, true, (0, 9, new BiteClip { Damage = first }));

    static byte[] Slots(OnDemandTable<TollView> table, int entity)
    {
        var slots = new Playback[PlaybackTable.MaxSlots];
        return MemoryMarshal.AsBytes(slots.AsSpan(0, table.Slots(entity, slots))).ToArray();
    }

    static void Begin(OnDemandTable<TollView> table)
    {
        table[0].Start(2);
        table.Tick();
        Assert.Equal((1, 1, -2, 0, 0), (table.Now, table.CountOf(0), table.Read<Life>(0).Value,
            table.CountOf(1), table.Read<Life>(1).Value));
    }

    static void Refused(OnDemandTable<TollView> table)
    {
        var error = Assert.Throws<ArgumentException>(table.Tick);
        Assert.Contains("Entity 0 plays timeline 2, which the reloaded library doesn't hold", error.Message);
        Assert.Equal((1, 1, -2, 0, 0), (table.Now, table.CountOf(0), table.Read<Life>(0).Value,
            table.CountOf(1), table.Read<Life>(1).Value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void ARejectedMissingTimelineRefreshDoesNotReplayRequestsWhenRestored(int depth)
    {
        using var world = new TimelineWorld(Library(1, true));
        using var busy = new OnDemandTable<TollView>(world, 2, rewindTicks: depth);
        using var clean = new OnDemandTable<TollView>(world, 2, rewindTicks: depth);
        Begin(busy);
        Begin(clean);
        var before = Slots(busy, 0);
        world.Reload(Library(3, false));
        busy[1].Start(1);
        Refused(busy);
        Refused(clean);
        Assert.Equal(before, Slots(busy, 0));
        Assert.Equal(Slots(clean, 0), Slots(busy, 0));

        world.Reload(Library(5, true));
        busy.Tick();
        clean.Tick();
        Console.WriteLine($"ONDEMAND_MISSING_TIMELINE_QUEUE depth={depth} now={busy.Now} busyCount1={busy.CountOf(1)} cleanCount1={clean.CountOf(1)} busyLife1={busy.Read<Life>(1).Value} cleanLife1={clean.Read<Life>(1).Value}");
        Assert.Equal(2, busy.Now);
        Assert.Equal(clean.Now, busy.Now);
        Assert.Equal(clean.DroppedStarts, busy.DroppedStarts);
        Assert.Equal(0, clean.CountOf(1));
        Assert.Equal(clean.CountOf(1), busy.CountOf(1));
        for (var e = 0; e < 2; e++)
        {
            Assert.Equal(clean.Read<Life>(e).Value, busy.Read<Life>(e).Value);
            Assert.Equal(Slots(clean, e), Slots(busy, e));
        }

        busy[1].Start(1);
        clean[1].Start(1);
        busy.Tick();
        clean.Tick();
        Assert.Equal((1, -5), (busy.CountOf(1), busy.Read<Life>(1).Value));
        Assert.Equal((1, -5), (clean.CountOf(1), clean.Read<Life>(1).Value));
        Assert.Equal(Slots(clean, 1), Slots(busy, 1));
    }
}
