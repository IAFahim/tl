using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TimeAsMath;

[StructLayout(LayoutKind.Sequential, Size = 8)]
public struct Play
{
    public ushort Row;
    public byte Rate, Held;
    public int Origin;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly int Fine(int now) => Rate * now + Origin;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly int At(int now) => Fine(now) >> 4;
}

static unsafe class Slots
{
    const int Normal = 16;

    internal static bool Free(Tables tables, in Play play, int now)
    {
        if (play.Row == 0) return now - play.Origin >= 0;
        var row = tables.Rows + play.Row;
        return row->Loops == 0 && play.At(now) > row->Duration;
    }

    internal static bool Is(Tables tables, in Play play, ushort timeline, int now)
        => (play.Row == timeline || play.Row == tables.Rows[timeline].Mirror) && !Free(tables, in play, now);

    internal static int Open(Tables tables, Play* plays, ushort* count, int capacity, int now)
    {
        var slot = 0;
        while (slot < *count && !Free(tables, in plays[slot], now)) slot++;
        if (slot == capacity) return -1;
        if (slot == *count) plays[(*count)++] = default;
        return slot;
    }

    internal static Play Begin(Tables tables, ushort timeline, ref int at, int now)
    {
        var row = tables.Rows + timeline;
        at = row->Loops != 0 ? at % row->Duration : Math.Min(at, row->Duration - 1);
        return new Play { Row = timeline, Rate = Normal, Origin = Normal * (at - now) };
    }

    internal static Play Ended(int now) => new() { Origin = now + 2 };

    internal static Play AtSpeed(in Play play, int sixteenths, int now)
    {
        var rate = sixteenths == 0 ? Normal : Math.Min(sixteenths, byte.MaxValue);
        var fine = rate == Normal ? play.Fine(now) & ~15 : play.Fine(now);
        return play.Rate == 0
            ? play with { Held = (byte)rate, Origin = fine }
            : play with { Rate = (byte)rate, Origin = fine - rate * now };
    }

    internal static Play Paused(in Play play, bool pause, int now)
    {
        if (pause == (play.Rate == 0)) return play;
        var fine = play.Fine(now);
        return pause
            ? play with { Held = play.Rate, Rate = 0, Origin = fine }
            : play with { Rate = play.Held, Origin = fine - play.Held * now };
    }

    internal static Play Mirrored(Tables tables, in Play play, int now)
    {
        var row = tables.Rows + play.Row;
        var fine = play.Fine(now);
        var tick = (fine >> 4) - 1;
        tick = row->Loops != 0 ? (tick + row->Duration) % row->Duration : Math.Min(tick, row->Duration - 1);
        return play with { Row = (ushort)row->Mirror, Origin = (row->Duration - tick << 4) + (fine & 15) - play.Rate * now };
    }
}
