using Xunit;

namespace Tl.Core.Tests;

public unsafe class StateHashTests
{
    [Fact]
    public void BytesHashLittleEndianWordsAndZeroPadTheTail()
    {
        var data = stackalloc byte[] { 1, 2, 3, 4, 5, 6 };
        var bytes = TlStateHash.Begin();
        bytes.Bytes(data, 6);
        var words = TlStateHash.Begin();
        words.Word(0x04030201u);
        words.Word(0x0605u);
        Assert.Equal(words.Value, bytes.Value);
    }

    [Fact]
    public void FloatHashesItsBitsAndFloatLaneSignExtendsThem()
    {
        var a = TlStateHash.Begin();
        a.Float(-1f);
        var b = TlStateHash.Begin();
        b.Word(0xBF800000u);
        Assert.Equal(b.Value, a.Value);
        var c = TlStateHash.Begin();
        c.FloatLane(-1f);
        var d = TlStateHash.Begin();
        d.Lane(0xFFFFFFFFBF800000UL);
        Assert.Equal(d.Value, c.Value);
        Assert.NotEqual(a.Value, c.Value);
    }

    [Fact]
    public void SlotsHashTheCountThenEachEightBytePlayback()
    {
        var slots = stackalloc Playback[1];
        slots[0] = new Playback { Timeline = 2, Tick = 7, Channel = 1, Flags = PlaybackFlags.Reverse };
        var a = TlStateHash.Begin();
        a.Slots(slots, 1);
        var b = TlStateHash.Begin();
        b.Word(1);
        b.Word(2u | 7u << 16);
        b.Word(1u | 1u << 8);
        b.Word(0);
        b.History(default);
        Assert.Equal(b.Value, a.Value);
        var c = TlStateHash.Begin();
        c.Column(slots[0]);
        Assert.NotEqual(a.Value, c.Value);
    }

    [Fact]
    public void KeyedHashIncludesTheOwningSlotAfterTheFixedWidthRun()
    {
        using var a = new PlaybackTable(1, 1);
        using var b = new PlaybackTable(1, 1);
        var aSlots = new PlaybackTable.Slots(a, 0);
        var bSlots = new PlaybackTable.Slots(b, 0);
        foreach (var slot in new[] { new Playback { Timeline = 2 }, new Playback { Timeline = 1, Channel = 1 } })
        {
            Assert.True(aSlots.TryAdd(in slot));
            Assert.True(bSlots.TryAdd(in slot));
        }
        aSlots.SetInstanceKey(0, 1);
        bSlots.SetInstanceKey(1, 1);
        var aView = a.View;
        var bView = b.View;
        var hashA = TlStateHash.Begin();
        var hashB = TlStateHash.Begin();
        hashA.Slots(in aView, a, 0);
        hashB.Slots(in bView, b, 0);
        var expected = TlStateHash.Begin();
        expected.SlotWords(bView.RunOf(0), 2);
        expected.Word(1);
        expected.Word(1);
        expected.Word(1);
        expected.History(default);
        expected.History(default);
        Assert.Equal(expected.Value, hashB.Value);
        Assert.NotEqual(hashA.Value, hashB.Value);
    }

    [Fact]
    public void RowsWithIdenticalPlaybackHashDifferentRewindState()
    {
        using var players = new PlaybackTable(1, 1);
        var slots = new PlaybackTable.Slots(players, 0);
        Assert.True(slots.TryAdd(new Playback { Timeline = 2 }));
        var view = players.View;
        var direct = TlStateHash.Begin();
        direct.Slots(in view, players, 0);
        MotionHistory history = default;
        history.Hand(new Playback { Timeline = 1, Tick = 9 });
        slots.SetHistory(0, history);
        var reached = TlStateHash.Begin();
        reached.Slots(in view, players, 0);
        Assert.NotEqual(direct.Value, reached.Value);
    }

}
