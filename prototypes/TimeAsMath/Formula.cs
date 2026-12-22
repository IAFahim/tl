using System.Numerics;

namespace TimeAsMath;

public static unsafe class Formula
{
    public static double Travel(Tables tables, Play* plays, int count, int from, int to)
    {
        if (to < from) return -Travel(tables, plays, count, to, from);
        if (count == 0 || to == from) return 0;
        for (var i = 0; i < count; i++)
            if (plays[i].Rate != 16 && plays[i].Rate != 0) return Walk(tables, plays, count, from, to);
        var at = stackalloc uint[count];
        double total = 0;
        for (var i = 0; i < count; i++) at[i] = (uint)plays[i].At(from);
        for (var left = to - from; left > 0; left -= 64)
        {
            var open = left >= 64 ? ulong.MaxValue : (1ul << left) - 1;
            for (var i = 0; i < count; i++) at[i] = Tables.Wrap(tables.Rows + plays[i].Row, at[i]);
            for (var c = 0; c < tables.ClassCount && open != 0; c++)
                for (var i = count - 1; i >= 0 && open != 0; i--)
                {
                    if (plays[i].Rate == 0) continue;
                    var cell = tables.LevelStart + plays[i].Row * tables.ClassCount + c;
                    for (var l = cell[0]; l < cell[1]; l++)
                    {
                        var level = tables.Levels + l;
                        var word = tables.Bits + level->Bits + (at[i] >> 6);
                        var shift = (int)at[i] & 63;
                        var won = (word[0] >> shift | word[1] << 1 << (63 - shift)) & open;
                        total += level->Speed * (double)BitOperations.PopCount(won);
                        open &= ~won;
                    }
                }
            for (var i = 0; i < count; i++) at[i] += 64;
        }
        return total;
    }

    static double Walk(Tables tables, Play* plays, int count, int from, int to)
    {
        double total = 0;
        for (var now = from; now < to; now++)
        {
            var deepest = 1;
            for (var i = 0; i < count; i++) deepest = Math.Max(deepest, Crossed(in plays[i], now));
            for (var step = 0; step < deepest; step++) total += Pick(tables, plays, count, now, step);
        }
        return total;
    }

    static int Crossed(in Play play, int now) => play.At(now + 1) - play.At(now);

    static float Pick(Tables tables, Play* plays, int count, int now, int step)
    {
        for (var c = 0; c < tables.ClassCount; c++)
            for (var fast = 0; fast < 2; fast++)
                for (var i = count - 1; i >= 0; i--)
                {
                    if (plays[i].Rate == 16 != (fast == 0) || step >= Crossed(in plays[i], now)) continue;
                    var at = Tables.Wrap(tables.Rows + plays[i].Row, (uint)(plays[i].At(now) + step));
                    var cell = tables.LevelStart + plays[i].Row * tables.ClassCount + c;
                    for (var l = cell[0]; l < cell[1]; l++)
                        if ((tables.Bits[tables.Levels[l].Bits + (at >> 6)] >> (int)(at & 63) & 1) != 0) return tables.Levels[l].Speed;
                }
        return 0;
    }
}
