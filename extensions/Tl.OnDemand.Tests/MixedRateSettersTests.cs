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

    [Theory]
    [InlineData(24, 16, false)]
    [InlineData(40, 24, false)]
    [InlineData(24, 24, true)]
    [InlineData(4, 4, true)]
    [InlineData(8, 8, true)]
    [InlineData(12, 12, true)]
    public void MixedRateSettersKeepBothBitsAcrossSubsteps(ushort fastRate, ushort slowRate, bool stagger)
    {
        using var world = new TimelineWorld(Library(changing: false));
        using var table = new OnDemandTable<ArenaView>(world, 2, 2);
        Start(table);
        table[0].SetSpeed(Fast, fastRate);
        if (stagger) table.Tick();
        table[0].SetSpeed(Slow, slowRate);
        for (var i = 0; i < 8; i++)
        {
            table.Tick();
            Assert.Equal(3, table.Read<Shield>(0).Strength);
        }
        table[0].Reverse(Fast, true);
        table[0].Reverse(Slow, true);
        for (var i = 0; i < 7; i++)
        {
            table.Tick();
            Assert.Equal(3, table.Read<Shield>(0).Strength);
        }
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

    [Theory]
    [InlineData(24, 1, "3 2 2 2 2 2 2")]
    [InlineData(24, 2, "3 3 2 2 2 2 2")]
    [InlineData(24, 24, "3 3 3 3 3 3 3")]
    [InlineData(1, 1, "3 2 2 2 2 2 2")]
    [InlineData(9, 9, "3 3 2 2 2 2 2", 8, 1)]
    public void ASetterWhoseClipEndedLeavesWhileTheOtherPlaybackStands(int duration, int end, string expected, int seek = 0, ushort speed = 8)
    {
        var first = Libraries.Line(duration, false, null, (0, end, new ShieldClip { Strength = 1 }));
        var second = Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 2 }));
        using var world = new TimelineWorld(Libraries.Of(first, second));
        using var table = new OnDemandTable<ArenaView>(world, 2, 2);
        Start(table);
        var seen = new List<int> { table.Read<Shield>(0).Strength };
        table[0].SetSpeed(Slow, speed);
        if (seek != 0) table[0].Seek(Fast, (ushort)seek);
        for (var i = 0; i < 6; i++)
        {
            table.Tick();
            seen.Add(table.Read<Shield>(0).Strength);
        }
        Assert.Equal(expected, string.Join(" ", seen));
    }

    [Fact]
    public void APlaybackThatEndsMidStepTakesItsValueWithIt()
    {
        var first = Libraries.Line(4, false, null, (0, 4, new ShieldClip { Strength = 1 }));
        var second = Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 2 }));
        using var world = new TimelineWorld(Libraries.Of(first, second));
        using var table = new OnDemandTable<ArenaView>(world, 2, 2);
        Start(table);
        table[0].SetSpeed(Fast, 40);
        Assert.Equal("3 2 2", string.Join(" ", Enumerable.Range(0, 3).Select(_ =>
        {
            table.Tick();
            return table.Read<Shield>(0).Strength;
        })));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnEndingPlaybackRefreshesOnlyItsOwnStandingSetter(bool sameKind)
    {
        var first = sameKind
            ? Libraries.Line(2, false, null, (0, 2, new ShieldClip { Strength = 1 }))
            : Libraries.Line(2, false, null, (0, 2, new HeatClip { Rate = 1 }));
        var second = Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 2 }));
        using var world = new TimelineWorld(Libraries.Of(first, second));
        using var table = new OnDemandTable<ArenaView>(world, 1, 2);
        table[0].Start(Fast);
        table[0].Start(Slow);
        table.Tick();
        Assert.Equal(0, TickOf(table, 0, Fast));
        Assert.Equal(0, TickOf(table, 0, Slow));
        Assert.Equal(sameKind ? 3 : 2, table.Read<Shield>(0).Strength);

        table[0].SetSpeed(Slow, 4);
        table.Tick();
        Assert.Equal(1, TickOf(table, 0, Fast));
        Assert.Equal(0, TickOf(table, 0, Slow));
        table.Write(0, new Shield { Strength = 99, Glow = 99 });

        table.Tick();
        Assert.Equal(-1, TickOf(table, 0, Fast));
        Assert.Equal(0, TickOf(table, 0, Slow));
        var after = table.Read<Shield>(0);
        Assert.Equal(sameKind ? (2, 0f, true) : (99, 99f, false), (after.Strength, after.Glow, after.Up));

        table.Tick();
        Assert.Equal(0, TickOf(table, 0, Slow));
        after = table.Read<Shield>(0);
        Assert.Equal(sameKind ? (2, 0f, true) : (99, 99f, false), (after.Strength, after.Glow, after.Up));

        table.Tick();
        Assert.Equal(1, TickOf(table, 0, Slow));
        after = table.Read<Shield>(0);
        Assert.Equal((2, 1f, true), (after.Strength, after.Glow, after.Up));
    }

    [Theory]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    public void RemovingAPlaybackDoesNotMoveAnUnrelatedStandingSetter(bool stopped, bool eager, bool sameKind)
    {
        var duration = stopped ? 24 : 2;
        var first = sameKind
            ? Libraries.Line(duration, false, null, (0, duration, new ShieldClip { Strength = 1 }))
            : Libraries.Line(duration, false, null, (0, duration, new HeatClip { Rate = 1 }));
        var second = Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 2 }));
        using var world = new TimelineWorld(Libraries.Of(first, second));
        using var table = new OnDemandTable<ArenaView>(world, 1, 2);

        table[0].Start(Fast);
        table[0].Start(Slow);
        table.Tick();
        Assert.Equal(sameKind ? 3 : 2, table.Read<Shield>(0).Strength);
        table[0].SetSpeed(Slow, 4);
        table.Tick();
        Assert.Equal(1, TickOf(table, 0, Fast));
        Assert.Equal(0, TickOf(table, 0, Slow));

        if (stopped)
        {
            table[0].Stop(Fast);
            table.Tick();
            Assert.Equal(-1, TickOf(table, 0, Fast));
            Assert.Equal(0, TickOf(table, 0, Slow));
        }

        void CheckShield(int strength, float glow, bool up)
        {
            var value = table.Read<Shield>(0);
            Assert.Equal((strength, glow, up), (value.Strength, value.Glow, value.Up));
        }

        table.Write(0, new Shield { Strength = 99, Glow = 99 });
        CheckShield(99, 99f, false);
        if (eager) table[0].SetSpeed(Slow, 4);
        table.Tick();
        Assert.Equal(-1, TickOf(table, 0, Fast));
        Assert.Equal(0, TickOf(table, 0, Slow));
        Assert.Equal(1, table.CountOf(0));
        if (sameKind) CheckShield(2, 0f, true);
        else CheckShield(99, 99f, false);

        if (!stopped)
        {
            table.Tick();
            Assert.Equal(0, TickOf(table, 0, Slow));
            if (sameKind) CheckShield(2, 0f, true);
            else CheckShield(99, 99f, false);
        }
        table.Tick();
        Assert.Equal(1, TickOf(table, 0, Slow));
        CheckShield(2, 1f, true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APlaybackEndingAfterAHandoverRefreshesOnlyTheSuccessorsStandingSetter(bool sameKind)
    {
        var first = Libraries.Line(2, false, "line3", (0, 2, new HeatClip { Rate = 1 }));
        var second = Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 2 }));
        var third = sameKind
            ? Libraries.Line(1, false, null, (0, 1, new ShieldClip { Strength = 1 }))
            : Libraries.Line(1, false, null, (0, 1, new HeatClip { Rate = 1 }));
        using var world = new TimelineWorld(Libraries.Of(first, second, third));
        using var table = new OnDemandTable<ArenaView>(world, 1, 2);
        table[0].Start(Fast);
        table[0].Start(Slow);
        table.Tick();
        table[0].SetSpeed(Slow, 4);
        table.Tick();
        Assert.Equal(1, TickOf(table, 0, Fast));
        Assert.Equal(0, TickOf(table, 0, Slow));
        Assert.Equal(-1, TickOf(table, 0, 3));
        Assert.Equal(2, table.CountOf(0));
        table.Write(0, new Shield { Strength = 99, Glow = 99 });

        table[0].SetSpeed(Fast, 32);
        table.Tick();
        Assert.Equal(-1, TickOf(table, 0, Fast));
        Assert.Equal(-1, TickOf(table, 0, 3));
        Assert.Equal(0, TickOf(table, 0, Slow));
        Assert.Equal(1, table.CountOf(0));
        var shield = table.Read<Shield>(0);
        Assert.Equal(sameKind ? (2, 0f, true) : (99, 99f, false), (shield.Strength, shield.Glow, shield.Up));
    }

    [Fact]
    public void ASetterLeavingThroughAHandoverStillRefreshesTheRemainingStandingSetter()
    {
        var first = Libraries.Line(2, false, "line3", (0, 2, new ShieldClip { Strength = 1 }));
        var second = Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 2 }));
        var third = Libraries.Line(1, false, null, (0, 1, new HeatClip { Rate = 1 }));
        using var world = new TimelineWorld(Libraries.Of(first, second, third));
        using var table = new OnDemandTable<ArenaView>(world, 1, 2);

        void CheckShield(int strength, float glow, bool up)
        {
            var value = table.Read<Shield>(0);
            Assert.Equal((strength, glow, up), (value.Strength, value.Glow, value.Up));
        }

        table[0].Start(Fast);
        table[0].Start(Slow);
        table.Tick();
        CheckShield(3, 0f, true);
        table[0].SetSpeed(Slow, 4);
        table.Tick();
        Assert.Equal(1, TickOf(table, 0, Fast));
        Assert.Equal(0, TickOf(table, 0, Slow));
        Assert.Equal(-1, TickOf(table, 0, 3));
        Assert.Equal(2, table.CountOf(0));
        CheckShield(3, 1f, true);
        Assert.Equal(0f, table.Read<Heat>(0).Value);

        table.Write(0, new Shield { Strength = 99, Glow = 99 });
        CheckShield(99, 99f, false);
        table[0].SetSpeed(Fast, 32);
        table.Tick();
        Assert.Equal(-1, TickOf(table, 0, Fast));
        Assert.Equal(-1, TickOf(table, 0, 3));
        Assert.Equal(0, TickOf(table, 0, Slow));
        Assert.Equal(1, table.CountOf(0));
        Assert.Equal(1f, table.Read<Heat>(0).Value);
        CheckShield(2, 0f, true);

        table.Tick();
        Assert.Equal(0, TickOf(table, 0, Slow));
        CheckShield(2, 0f, true);
        table.Tick();
        Assert.Equal(1, TickOf(table, 0, Slow));
        CheckShield(2, 1f, true);
        Assert.Equal(1f, table.Read<Heat>(0).Value);
    }

    [Fact]
    public void AnEndingPlaybackDoesNotBorrowTheEarlierSlotsCrossing()
    {
        var first = Libraries.Line(24, false, null, (0, 24, new HeatClip { Rate = 1 }));
        var second = Libraries.Line(2, false, null, (0, 2, new ShieldClip { Strength = 1 }));
        var third = Libraries.Line(24, false, null, (0, 24, new ShieldClip { Strength = 2 }));
        using var world = new TimelineWorld(Libraries.Of(first, second, third));
        using var table = new OnDemandTable<ArenaView>(world, 1, 3);
        table[0].Start(1);
        table[0].Start(2);
        table[0].Start(3);
        table.Tick();
        table[0].SetSpeed(1, 32);
        table[0].SetSpeed(3, 4);
        table.Tick();
        Assert.Equal(2, TickOf(table, 0, 1));
        Assert.Equal(1, TickOf(table, 0, 2));
        Assert.Equal(0, TickOf(table, 0, 3));
        Assert.Equal(3, table.CountOf(0));
        table.Write(0, new Shield { Strength = 99, Glow = 99 });

        table[0].SetSpeed(3, 4);
        table.Tick();
        Assert.Equal(4, TickOf(table, 0, 1));
        Assert.Equal(-1, TickOf(table, 0, 2));
        Assert.Equal(0, TickOf(table, 0, 3));
        Assert.Equal(2, table.CountOf(0));
        var shield = table.Read<Shield>(0);
        Assert.Equal((2, 0f, true), (shield.Strength, shield.Glow, shield.Up));
    }

    [Fact]
    public void ASetterStaysOnBetweenItsStepsAfterASeek()
    {
        using var world = new TimelineWorld(Library(changing: false));
        using var table = new OnDemandTable<ArenaView>(world, 2, 2);
        Start(table);
        table[0].SetSpeed(Slow, 8);
        table[0].Seek(Slow, 5);
        table.Tick();
        for (var i = 0; i < 8; i++)
        {
            table.Tick();
            Assert.Equal(3, table.Read<Shield>(0).Strength);
        }
    }
}

public struct MixedRateSetterMark { public int Points; }

public struct MixedRateSetterMarkTrack : IMarker<MixedRateSetterMark>
{
    [Pulse(typeof(Sum<Score>), On = ClipEvent.Marker)]
    public static Score Mark(in MarkerFrame<MixedRateSetterMark> frame) => new() { Points = frame.Direction * frame.Marker.Points };
}
