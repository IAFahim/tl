using Arena;
using Tl.Gen.Tlb;
using Xunit;

namespace Tl.OnDemand.Tests;

public sealed class MixedRateSettersTests
{
    const ushort Fast = 1, Slow = 2;

    static byte[] Library(bool changing)
    {
        var fast = Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 1 }));
        var slow = changing
            ? Libraries.Line(24, false, null, (0, 2, new ShieldClip { Strength = 2 }), (2, 3, new ShieldClip { Strength = 4 }))
            : Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 2 }));
        slow.Markers.Add(new TypedMarker { Type = typeof(MixedRateSetterMark), Tick = 2, Data = ValueBytes.Of(new MixedRateSetterMark { Points = 7 }) });
        return Libraries.Of(fast, slow);
    }

    static int TickOf(OnDemandTable<ArenaView> table, int entity, ushort timeline)
    {
        Span<Playback> slots = stackalloc Playback[PlaybackTable.MaxSlots];
        var count = table.Slots(entity, slots);
        foreach (var slot in slots[..count])
            if (slot.Timeline == timeline) return slot.Tick;
        return -1;
    }

    static void Start(OnDemandTable<ArenaView> table)
    {
        for (var row = 0; row < 2; row++)
        {
            table[row].Start(Fast);
            table[row].Start(Slow);
        }
        table.Tick();
    }

    [Fact]
    public void MixedRateSettersKeepBothBitsForwardAndBackward()
    {
        using var world = new TimelineWorld(Library(changing: false));
        using var table = new OnDemandTable<ArenaView>(world, 2, 2);
        Start(table);
        Assert.Equal(3, table.Read<Shield>(0).Strength);
        table[0].SetSpeed(Slow, 8);
        var forwardBits = new int[12];
        var backBits = new int[11];
        for (var i = 0; i < forwardBits.Length; i++)
        {
            table.Tick();
            forwardBits[i] = table.Read<Shield>(0).Strength;
            Assert.Equal(3, table.Read<Shield>(1).Strength);
        }
        Assert.Equal(7, table.Read<Score>(0).Points);
        for (var row = 0; row < 2; row++)
        {
            table[row].Reverse(Fast, true);
            table[row].Reverse(Slow, true);
        }
        for (var i = 0; i < backBits.Length; i++)
        {
            table.Tick();
            backBits[i] = table.Read<Shield>(0).Strength;
            Assert.Equal(3, table.Read<Shield>(1).Strength);
        }
        Assert.Equal(0, table.Read<Score>(0).Points);
        Assert.Equal(Enumerable.Repeat(3, 12), forwardBits);
        Assert.Equal(Enumerable.Repeat(3, 11), backBits);
    }

    [Fact]
    public void MixedRateSettersUseTheCurrentSpanAcrossPauseAndRateChanges()
    {
        using var world = new TimelineWorld(Library(changing: true));
        using var table = new OnDemandTable<ArenaView>(world, 2, 2);
        Start(table);
        void Check(int tick, int bits, int marks)
            => Assert.Equal((tick, bits, marks), (TickOf(table, 0, Slow), table.Read<Shield>(0).Strength, table.Read<Score>(0).Points));

        table[0].SetSpeed(Slow, 8);
        table.Tick();
        Check(0, 3, 0);
        table.Tick();
        Check(1, 3, 0);
        table[0].Pause(Fast);
        table[0].Pause(Slow);
        var beforePause = TickOf(table, 0, Fast);
        table.Tick();
        Check(1, 3, 0);
        table.Tick();
        Check(1, 3, 0);
        Assert.Equal(beforePause, TickOf(table, 0, Fast));
        table[0].Resume(Fast);
        table[0].Resume(Slow);
        table[0].SetSpeed(Slow, 16);
        table.Tick();
        Check(2, 5, 7);
        table[0].SetSpeed(Slow, 8);
        table.Tick();
        Check(2, 5, 7);
        table.Tick();
        Check(3, 1, 7);
        table.Tick();
        Check(3, 1, 7);
    }
}

public struct MixedRateSetterMark { public int Points; }

public struct MixedRateSetterMarkTrack : IMarker<MixedRateSetterMark>
{
    [Pulse(typeof(Sum<Score>), On = ClipEvent.Marker)]
    public static Score Mark(in MarkerFrame<MixedRateSetterMark> frame) => new() { Points = frame.Direction * frame.Marker.Points };
}
