using static Tl.PlaybackFlags;

namespace Tl;

[StructLayout(LayoutKind.Sequential, Size = 8)]
internal struct Facts
{
    public ushort Duration, Next;
    public byte Loop, Hold;
}

internal struct Piece
{
    public int Row, From, To, Slot;
    public long Laps, Crossed;
}

internal unsafe struct Pieces
{
    public Piece* Items, End;
    public int Room, Count, First, Ticks, Slot, Before;

    [MethodImpl(AggressiveInlining)]
    public void Add(int row, int from, int to, int slot, long laps, long crossed)
    {
        var at = Room == 1 ? 0 : Count - First;
        if ((uint)at < (uint)Room) Items[at] = new() { Row = row, From = from, To = to, Slot = slot, Laps = laps, Crossed = crossed };
        Count++;
    }
}

internal unsafe struct Motion
{
    public Facts* Facts;
    public long* Cycles;
    public LibraryTimeline* Rules;
    public int Timelines;

    [MethodImpl(AggressiveInlining)]
    internal static bool Moves(PlaybackFlags flags) => (flags & (Paused | Ended | Stopping | StartPending)) == 0;

    [MethodImpl(AggressiveInlining)]
    internal static long Crossings(in Playback s, int ticks) => s.Rate == 0 ? ticks : (s.Phase & 15) + (long)s.Rate * ticks >> 4;

    internal static long TickOf(in Playback s, long crossing) => s.Rate == 0 ? crossing : (16 * crossing - (s.Phase & 15) + s.Rate - 1) / s.Rate;

    [MethodImpl(AggressiveInlining)]
    internal readonly ref Facts FactsOf(int row) => ref Facts[row < Timelines ? row : row - Timelines];

    [MethodImpl(AggressiveInlining)]
    internal readonly int RowOf(in Playback s) => (s.Flags & Reverse) != 0 ? s.Timeline - 1 + Timelines : s.Timeline - 1;

    [MethodImpl(AggressiveInlining)]
    internal readonly int PlaceOf(in Playback s) => (s.Flags & Reverse) != 0 ? Facts[s.Timeline - 1].Duration - 1 - s.Tick : s.Tick;

    internal readonly Playback Seen(KindPlan* plan, in Playback s, out bool stays)
    {
        var seen = s;
        var owes = PlaybackRules.Owing(in s);
        stays = plan->Sets && !owes && (s.Flags & (Reverse | HasSideState)) == (Reverse | HasSideState) && s.Tick == 0 && Facts[s.Timeline - 1].Loop == 0;
        if (stays || plan->Sets && owes) seen.Flags ^= Reverse;
        return seen;
    }

    internal readonly bool Locate(in Playback s, long crossing, out Piece place)
    {
        fixed (Piece* at = &place)
        {
            var last = new Pieces { Items = at, Room = 1 };
            *at = default;
            Path(in s, 0, crossing, ref last);
            return last.Count != 0 && at->Crossed == crossing;
        }
    }

    [MethodImpl(AggressiveInlining)]
    internal readonly void Path(in Playback s, int slot, long left, ref Pieces pieces)
    {
        if (left == 0) return;
        var row = RowOf(in s);
        var at = PlaceOf(in s);
        var f = Facts[s.Timeline - 1];
        var to = at + left;
        if (to < f.Duration) pieces.Add(row, at, (int)to, slot, 0, left);
        else if (f.Loop != 0)
        {
            var laps = to <= uint.MaxValue ? (uint)to / f.Duration : to / f.Duration;
            pieces.Add(row, at, (int)(to - laps * f.Duration), slot, laps, left);
        }
        else Chain(row, at, slot, left, ref pieces);
    }

    readonly void Chain(int row, int at, int slot, long left, ref Pieces pieces)
    {
        long crossed = 0;
        for (; ; )
        {
            var f = FactsOf(row);
            var rest = f.Duration - 1 - at;
            if (left <= rest || f.Loop != 0)
            {
                var to = at + left;
                var laps = to / f.Duration;
                pieces.Add(row, at, (int)(to - laps * f.Duration), slot, laps, crossed + left);
                return;
            }
            crossed += rest;
            left -= rest;
            if (rest != 0) pieces.Add(row, at, f.Duration - 1, slot, 0, crossed);
            if (row >= Timelines || f.Next == 0) return;
            row = f.Next - 1;
            at = -1;
            var cycle = Cycles[row];
            if (cycle == 0 || left <= cycle) continue;
            var laps0 = (left - 1) / cycle;
            var end = crossed + (laps0 - 1) * cycle;
            var node = row;
            do
            {
                var last = Facts[node].Duration - 1;
                end += last + 1;
                pieces.Add(node, last, last, slot, laps0, end);
                node = Facts[node].Next - 1;
            } while (node != row);
            crossed += laps0 * cycle;
            left -= laps0 * cycle;
        }
    }

    internal readonly void FindCycles()
    {
        var seen = new int[Timelines];
        for (var start = 0; start < Timelines; start++)
        {
            var t = start;
            for (; seen[t] == 0; t = Facts[t].Next - 1)
            {
                seen[t] = start + 1;
                if (Facts[t].Loop != 0 || Facts[t].Next == 0) break;
            }
            if (seen[t] != start + 1 || Facts[t].Loop != 0 || Facts[t].Next == 0) continue;
            long length = 0;
            var node = t;
            do { length += Facts[node].Duration; node = Facts[node].Next - 1; } while (node != t);
            do { Cycles[node] = length; node = Facts[node].Next - 1; } while (node != t);
        }
    }

    internal readonly void Settle(ref Playback s, int ticks, MotionHistory* past)
    {
        if (s.Timeline == 0) return;
        if ((s.Flags & Stopping) != 0) { s = default; return; }
        if (!Moves(s.Flags)) { s.Flags &= ~(Began | ReenterPending); return; }
        var left = Crossings(in s, ticks);
        if (left != 0) s.Flags &= ~(Began | ReenterPending);
        var f = Facts[s.Timeline - 1];
        var back = (s.Flags & Reverse) != 0;
        long rest = back ? s.Tick : f.Duration - 1 - s.Tick;
        for (long crossed = 0; left > rest;)
        {
            crossed += rest;
            left -= rest;
            s.Tick = (ushort)(back ? 0 : f.Duration - 1);
            if (f.Loop != 0)
            {
                var laps = (left - 1) / f.Duration;
                if (past != null && (s.Flags & HasSideState) != 0)
                {
                    PlaybackRules.Move(ref s, Rules, Timelines, true, past);
                    if (!back) ((ulong*)past)[1] += (ulong)laps;
                }
                left -= laps * f.Duration + 1;
                s.Tick = (ushort)(back ? f.Duration - 1 : 0);
                break;
            }
            if (back || f.Next == 0)
            {
                if (!back && f.Hold == 0) { s = default; return; }
                s.Flags |= back ? PlaybackRules.Parked : Ended;
                ticks = (int)TickOf(in s, crossed + 1);
                left = 0;
                break;
            }
            var cycle = Cycles[s.Timeline - 1];
            if (cycle != 0 && left > 8 * cycle)
            {
                var skipped = left / cycle - 6;
                left -= skipped * cycle;
                crossed += skipped * cycle;
            }
            PlaybackRules.Move(ref s, Rules, Timelines, true, past);
            if (past != null) s.Flags |= HasSideState;
            s.Flags &= ~(StartPending | Began);
            crossed++;
            left--;
            f = Facts[s.Timeline - 1];
            rest = f.Duration - 1;
            if (left == 0) s.Flags |= Began;
        }
        s.Tick = (ushort)(back ? s.Tick - left : s.Tick + left);
        if (s.Rate != 0) s.Phase = (byte)(s.Phase & 64 | s.Phase + s.Rate * ticks & 15);
    }

    internal static int Due(in Playback s)
    {
        if (s.Timeline == 0) return 0;
        if ((s.Flags & (StartPending | Ended)) == StartPending || (s.Flags & (ReenterPending | Began)) == ReenterPending || PlaybackRules.Resumes(s.Flags, true)) return 1;
        var owes = PlaybackRules.Owing(in s);
        return Moves(s.Flags) && (owes || (s.Flags & (Reverse | HasSideState)) == (Reverse | HasSideState)) ? (int)Math.Min(TickOf(in s, owes ? 1 : Math.Max(1, (int)s.Tick)), int.MaxValue) : 0;
    }
}
