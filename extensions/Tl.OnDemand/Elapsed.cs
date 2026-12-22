namespace Tl;

internal unsafe struct Elapsed : IHistory
{
    public KindPlan* Plans;
    public Motion Motion;
    public Playback* Slots;
    public int Count;
    public Pieces Pieces;
    public int Ticks { readonly get; set; }
    public byte* Memos;
    public bool Keep;
    bool _rated;

    public readonly KindPlan* Plan(int kind) => Plans + kind;

    public void Open(Piece* items, int room)
    {
        Pieces = new() { Items = items, Room = room };
        Motion.Decode(Slots, Count, Ticks, ref Pieces);
        for (var i = 0; i < Count; i++) _rated |= Slots[i].Rate != 0;
    }

    public readonly long Last<TKind, TValue, TDelta, TSum>(int kind, TKind code)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
        => LastIn(Plans + kind, in Pieces);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    readonly long LastIn(KindPlan* plan, in Pieces pieces)
    {
        long best = 0;
        for (var i = 0; i < pieces.Count; i++)
        {
            ref readonly var p = ref pieces.Items[i];
            var first = plan->First[p.Row];
            if (first < 0) continue;
            var duration = Motion.Facts[p.Row < Motion.Timelines ? p.Row : p.Row - Motion.Timelines].Duration;
            var quiet = plan->QuietAt(first, p.To);
            var back = p.To - quiet;
            if (quiet < 0)
            {
                if (p.Laps == 0 || (quiet = plan->QuietAt(first, duration - 1)) < 0) continue;
                back = p.To + duration - quiet;
            }
            if (back >= p.To - p.From + p.Laps * duration) continue;
            best = Math.Max(best, Motion.TickOf(in Slots[p.Slot], p.Crossed - back));
        }
        return best;
    }

    public readonly bool Rests<TKind, TValue, TDelta, TSum>(int kind, TKind code)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var plan = Plans + kind;
        for (var i = 0; i < Count && plan->Class == KindClass.Last; i++)
        {
            ref readonly var s = ref Slots[i];
            if (s.Timeline == 0 || !KindScore.Listed(s.Flags)) continue;
            int row = Motion.RowOf(in s), at = Motion.PlaceOf(in s);
            if (Motion.Moves(s.Flags))
            {
                var until = Motion.Crossings(in s, Ticks);
                for (var crossing = Motion.Crossings(in s, Ticks - 1) + 1; crossing <= until; crossing++)
                    if (Motion.Locate(in s, crossing, out var pulsed) && plan->First[pulsed.Row] is >= 0 and var start && plan->Lasts[plan->Find(start, pulsed.To)].Pulses != 0) return false;
                if (until != 0)
                {
                    if (!Motion.Locate(in s, until, out var place)) continue;
                    row = place.Row;
                    at = place.To;
                }
            }
            var first = plan->First[row];
            if (first >= 0 && plan->Lasts[plan->Find(first, at)].Spans != 0) return false;
        }
        return true;
    }

    public readonly bool Fold<TKind, TValue, TDelta, TSum>(int kind, TKind code, long tick, out TValue total)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        total = default;
        var plan = Plans + kind;
        var has = false;
        if (!_rated && tick == Ticks)
        {
            var pulses = false;
            for (var i = 0; i < Pieces.Count; i++)
                if (Pieces.Items[i].Crossed == tick) pulses |= Take<TKind, TValue, TDelta, TSum>(plan, code, Pieces.Items[i].Row, Pieces.Items[i].To, true, ref total, ref has);
            for (var i = 0; pulses && i < Pieces.Count; i++)
                if (Pieces.Items[i].Crossed == tick) Take<TKind, TValue, TDelta, TSum>(plan, code, Pieces.Items[i].Row, Pieces.Items[i].To, false, ref total, ref has);
            return has;
        }
        for (var step = Depth(tick) - 1; step >= 0; step--)
            if (Fold<TKind, TValue, TDelta, TSum>(plan, code, tick, step, out total)) return true;
        return false;
    }

    readonly long Depth(long tick)
    {
        long depth = 1;
        for (var i = 0; _rated && i < Count; i++)
            if (Slots[i].Rate != 0 && Slots[i].Timeline != 0 && Motion.Moves(Slots[i].Flags))
                depth = Math.Max(depth, Motion.Crossings(in Slots[i], (int)tick) - Motion.Crossings(in Slots[i], (int)tick - 1));
        return depth;
    }

    readonly bool Fold<TKind, TValue, TDelta, TSum>(KindPlan* plan, TKind code, long tick, long step, out TValue total)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        total = default;
        var has = false;
        for (var pass = 0; pass < 2; pass++)
            for (var i = 0; i < Count; i++)
                if (Slots[i].Rate != 0 == (pass == 0) && At(i, tick, step, out var place)) Take<TKind, TValue, TDelta, TSum>(plan, code, place.Row, place.To, true, ref total, ref has);
        for (var i = 0; i < Count; i++)
            if (At(i, tick, step, out var place)) Take<TKind, TValue, TDelta, TSum>(plan, code, place.Row, place.To, false, ref total, ref has);
        return has;
    }

    readonly bool At(int slot, long tick, long step, out Piece place)
    {
        place = default;
        ref readonly var s = ref Slots[slot];
        if (s.Timeline == 0 || !Motion.Moves(s.Flags) || s.Rate == 0 && step != 0) return false;
        var crossing = Motion.Crossings(in s, (int)tick - 1) + 1 + step;
        return crossing <= Motion.Crossings(in s, (int)tick) && Motion.Locate(in s, crossing, out place);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Take<TKind, TValue, TDelta, TSum>(KindPlan* plan, TKind code, int row, int at, bool spans, ref TValue total, ref bool has)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var first = plan->First[row];
        if (first < 0) return false;
        ref readonly var run = ref plan->Lasts[plan->Find(first, at)];
        var value = (TValue*)plan->Values + run.Values + (spans ? 0 : run.Spans);
        for (var n = spans ? run.Spans : run.Pulses; n > 0; n--, value++)
        {
            if (has && (code.Traits & OnDemandTraits.Each) == 0) code.Combine(ref total, in *value);
            else total = *value;
            has = true;
        }
        return run.Pulses != 0;
    }

    public readonly bool Sum<TKind, TValue, TDelta, TSum>(int kind, TKind code, long after, long until, out TSum sum)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        sum = default;
        var plan = Plans + kind;
        if (plan->Class == KindClass.Fold && Shared(plan)) return after == 0 && Memos != null ? Resume<TKind, TValue, TDelta, TSum>(plan, code, until, ref sum) : Compete<TKind, TValue, TDelta, TSum>(plan, code, after, until, ref sum);
        if (after == 0 && until == Ticks)
        {
            if (plan->Marks && LastIn(plan, in Pieces) == 0) return false;
            Add<TKind, TValue, TDelta, TSum>(plan, code, in Pieces, ref sum);
            return true;
        }
        if (plan->Marks && LastBefore(plan, until) <= after) return false;
        AddUntil<TKind, TValue, TDelta, TSum>(plan, code, until, ref sum);
        if (after == 0) return true;
        TSum early = default;
        AddUntil<TKind, TValue, TDelta, TSum>(plan, code, after, ref early);
        code.Add(ref sum, in early, -1);
        return true;
    }

    readonly long LastBefore(KindPlan* plan, long until)
    {
        using var pieces = new Scratch(in Motion, Slots, Count, (int)until);
        return LastIn(plan, in pieces.Pieces);
    }

    readonly void AddUntil<TKind, TValue, TDelta, TSum>(KindPlan* plan, TKind code, long until, ref TSum sum)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        using var pieces = new Scratch(in Motion, Slots, Count, (int)until);
        Add<TKind, TValue, TDelta, TSum>(plan, code, in pieces.Pieces, ref sum);
    }

    readonly ref struct Scratch
    {
        public readonly Pieces Pieces;

        public Scratch(in Motion motion, Playback* slots, int count, int ticks)
        {
            Pieces = default;
            motion.Decode(slots, count, ticks, ref Pieces);
            var room = Pieces.Count;
            Pieces = new() { Items = KindStore.Zeroed<Piece>(Math.Max(2, room)), Room = Math.Max(2, room) };
            motion.Decode(slots, count, ticks, ref Pieces);
        }

        public void Dispose() => NativeMemory.AlignedFree(Pieces.Items);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static void Add<TKind, TValue, TDelta, TSum>(KindPlan* plan, TKind code, in Pieces pieces, ref TSum sum)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var runs = (SumRun<TDelta, TSum>*)plan->Items;
        for (var i = 0; i < pieces.Count; i++)
        {
            ref readonly var p = ref pieces.Items[i];
            var first = plan->First[p.Row];
            if (first < 0) continue;
            var end = runs + plan->Find(first, p.To);
            if (p.Laps == 0 && p.From >= end->Start)
            {
                code.Add(ref sum, in end->Slope, p.To - p.From);
                continue;
            }
            code.Add(ref sum, in end->Prefix, 1);
            code.Add(ref sum, in end->Slope, p.To - end->Start);
            if (p.From >= 0)
            {
                var begin = runs + plan->Find(first, p.From);
                code.Add(ref sum, in begin->Prefix, -1);
                code.Add(ref sum, in begin->Slope, begin->Start - p.From);
            }
            if (p.Laps != 0) code.Add(ref sum, in ((TSum*)plan->Totals)[p.Row], p.Laps);
        }
    }

    readonly bool Shared(KindPlan* plan)
    {
        var slot = -1;
        for (var i = 0; i < Pieces.Count; i++)
        {
            if (plan->First[Pieces.Items[i].Row] < 0 || Pieces.Items[i].Slot == slot) continue;
            if (slot >= 0) return true;
            slot = Pieces.Items[i].Slot;
        }
        return false;
    }

    readonly bool Resume<TKind, TValue, TDelta, TSum>(KindPlan* plan, TKind code, long until, ref TSum sum)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var memo = (Memo<TSum>*)(Memos + plan->Memo);
        var version = Volatile.Read(ref memo->Version);
        var known = *memo;
        Thread.MemoryBarrier();
        var clean = (version & 1) == 0 && Volatile.Read(ref memo->Version) == version;
        long from = 0;
        if (clean && known.Ticks <= until)
        {
            from = known.Ticks;
            sum = known.Sum;
        }
        var any = from == until || Compete<TKind, TValue, TDelta, TSum>(plan, code, from, until, ref sum);
        if (Keep && clean && known.Ticks != until && Interlocked.CompareExchange(ref memo->Version, version + 1, version) == version)
        {
            memo->Ticks = (int)until;
            memo->Sum = sum;
            Volatile.Write(ref memo->Version, version + 2);
        }
        return !plan->Marks || any || LastIn(plan, in Pieces) != 0;
    }

    readonly bool Compete<TKind, TValue, TDelta, TSum>(KindPlan* plan, TKind code, long after, long until, ref TSum sum)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        if (plan->Levels == 0) return Walk<TKind, TValue, TDelta, TSum>(plan, code, after, until, ref sum);
        for (var i = 0; _rated && i < Count; i++)
            if (Slots[i].Rate != 0 && Slots[i].Timeline != 0 && Motion.Moves(Slots[i].Flags) && (plan->First[Motion.RowOf(in Slots[i])] >= 0 || Motion.Facts[Slots[i].Timeline - 1].Next != 0))
                return Walk<TKind, TValue, TDelta, TSum>(plan, code, after, until, ref sum);
        return Race<TKind, TValue, TDelta, TSum>(plan, code, after, until, ref sum);
    }

    struct Leg
    {
        public int Row, At, Late;
        public ulong Mask;
    }

    readonly bool Race<TKind, TValue, TDelta, TSum>(KindPlan* plan, TKind code, long after, long until, ref TSum sum)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        const int Room = PlaybackTable.MaxSlots;
        var legs = stackalloc Leg[Room];
        var any = !plan->Marks;
        var span = 64;
        for (var start = after + 1; start <= until;)
        {
            var ticks = (int)Math.Min(span, until - start + 1);
            var count = 0;
            for (var i = 0; i < Count && count <= Room; i++) Legs(plan, i, start, ticks, legs, ref count);
            if (count > Room)
            {
                span >>= 1;
                continue;
            }
            var open = ulong.MaxValue >> (64 - ticks);
            for (var level = plan->Levels - 1; level >= 0 && open != 0; level--)
                for (var n = 0; n < count && open != 0; n++)
                {
                    ref readonly var leg = ref legs[plan->FirstWins ? n : count - 1 - n];
                    var track = plan->Tracks[leg.Row];
                    var words = plan->Bits + track.At + level * track.Words + (leg.At >> 6);
                    var bits = words[0] >> leg.At;
                    if ((leg.At & 63) != 0) bits |= words[1] << (64 - (leg.At & 63));
                    bits = bits << leg.Late & leg.Mask & open;
                    if (bits == 0) continue;
                    any = true;
                    open &= ~bits;
                    Collect<TKind, TValue, TDelta, TSum>(plan, code, in leg, bits, level, ref sum);
                }
            start += ticks;
        }
        return any;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    readonly void Collect<TKind, TValue, TDelta, TSum>(KindPlan* plan, TKind code, in Leg leg, ulong bits, int level, ref TSum sum)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var duration = Motion.Facts[leg.Row < Motion.Timelines ? leg.Row : leg.Row - Motion.Timelines].Duration;
        var deltas = (TDelta*)(plan->Pulsed && (level & 1) != (plan->FirstWins ? 1 : 0) ? plan->PulseDeltas : plan->SpanDeltas);
        while (bits != 0)
        {
            var tick = KindStore.Tz(bits);
            var at = leg.At + tick - leg.Late;
            while (at >= duration) at -= duration;
            var run = plan->Find(plan->First[leg.Row], at);
            var next = run + 1 < plan->Runs ? plan->Lasts[run + 1].Start : 0;
            var end = tick + (next > at ? next : duration) - at;
            var mine = end >= 64 ? bits : bits & (1ul << end) - 1;
            code.Add(ref sum, in deltas[run], KindStore.Pop(mine));
            bits &= ~mine;
        }
    }

    readonly void Legs(KindPlan* plan, int slot, long start, int ticks, Leg* legs, ref int count)
    {
        ref readonly var s = ref Slots[slot];
        if (s.Timeline == 0 || !Motion.Moves(s.Flags)) return;
        var facts = Motion.Facts[s.Timeline - 1];
        var row = Motion.RowOf(in s);
        if (plan->First[row] < 0 && (facts.Loop != 0 || facts.Next == 0)) return;
        var at = Motion.PlaceOf(in s) + start;
        if (facts.Loop != 0)
        {
            at = at <= uint.MaxValue ? (uint)at % facts.Duration : at % facts.Duration;
            Put(legs, ref count, new() { Row = row, At = (int)at, Mask = ulong.MaxValue });
            return;
        }
        for (var late = 0; late < ticks;)
        {
            if (!Motion.Locate(in s, start + late, out var place)) return;
            facts = Motion.Facts[place.Row < Motion.Timelines ? place.Row : place.Row - Motion.Timelines];
            var stay = facts.Loop != 0 ? 64 : facts.Duration - place.To;
            var until = Math.Min(64, late + stay);
            if (plan->First[place.Row] >= 0) Put(legs, ref count, new() { Row = place.Row, At = place.To, Late = late, Mask = ulong.MaxValue >> (64 - until) & ulong.MaxValue << late });
            late = until;
        }
    }

    static void Put(Leg* legs, ref int count, in Leg leg)
    {
        if (count < PlaybackTable.MaxSlots) legs[count] = leg;
        count++;
    }

    readonly bool Walk<TKind, TValue, TDelta, TSum>(KindPlan* plan, TKind code, long after, long until, ref TSum sum)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var any = !plan->Marks;
        for (var tick = after + 1; tick <= until;)
        {
            var end = until;
            var depth = Depth(tick);
            for (var i = 0; i < Count && end > tick; i++)
            {
                if (_rated && Slots[i].Rate != 0) end = tick;
                else if (At(i, tick, 0, out var place)) end = Math.Min(end, tick + Room(plan, place.Row, place.To));
            }
            for (long step = 0; step < depth; step++)
            {
                if (!Fold<TKind, TValue, TDelta, TSum>(plan, code, tick, step, out var total)) continue;
                any = true;
                code.Delta(in total, out var delta);
                code.Add(ref sum, in delta, end - tick + 1);
            }
            tick = end + 1;
        }
        return any;
    }

    readonly int Room(KindPlan* plan, int row, int at)
    {
        var duration = Motion.Facts[row < Motion.Timelines ? row : row - Motion.Timelines].Duration;
        var first = plan->First[row];
        if (first < 0) return duration - 1 - at;
        var run = plan->Find(first, at);
        if (plan->Lasts[run].Pulses != 0) return 0;
        var next = run + 1 < plan->Runs ? plan->Lasts[run + 1].Start : 0;
        return (next > at ? next : duration) - 1 - at;
    }
}
