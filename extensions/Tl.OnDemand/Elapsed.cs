using static Tl.OnDemandTraits;
using static Tl.PlaybackPace;

namespace Tl;

internal unsafe struct Elapsed
{
    public KindPlan* Plans;
    public Motion Motion;
    public Playback* Slots;
    public int Count;
    public Pieces Pieces;
    public int Ticks, Segment, Entity;
    public SparseRows<Side> Side;
    public byte* Memos;
    public bool Keep, Rated;

    public readonly void Open(Piece* items, int room, int ticks, out Pieces pieces)
    {
        pieces = new() { Items = items, Room = room, Ticks = ticks };
        Turn(0, ref pieces);
    }

    readonly Piece* Turn(int first, ref Pieces pieces)
    {
        if (first == 0) pieces.Slot = pieces.Before = 0;
        (pieces.First, pieces.Count) = (first, pieces.Before);
        var last = first + pieces.Room;
        for (var i = pieces.Slot; i < Count; i++)
        {
            var before = pieces.Count;
            if (Slots[i].Timeline != 0 && PlaybackRules.Moves(Slots[i].Flags)) Motion.Path(in Slots[i], i, Motion.Crossings(in Slots[i], pieces.Ticks), ref pieces);
            if (pieces.Count <= last) continue;
            (pieces.Slot, pieces.Before) = (i, before);
            break;
        }
        pieces.End = pieces.Items + Math.Min(pieces.Count - first, pieces.Room);
        return pieces.Items;
    }

    [MethodImpl(AggressiveInlining)]
    public readonly Piece* Begin(ref Pieces pieces) => pieces.Count == 0 ? null : pieces.First == 0 ? pieces.Items : Turn(0, ref pieces);

    [MethodImpl(AggressiveInlining)]
    public readonly Piece* Next(Piece* p, ref Pieces pieces)
        => ++p != pieces.End ? p : pieces.First + pieces.Room >= pieces.Count ? null : Turn(pieces.First + pieces.Room, ref pieces);

    [MethodImpl(AggressiveInlining)]
    public readonly long LastIn(KindPlan* plan, ref Pieces pieces)
    {
        long best = 0;
        for (var p = Begin(ref pieces); p != null; p = Next(p, ref pieces))
        {
            if (!plan->Has(p->Row)) continue;
            var duration = Motion.FactsOf(p->Row).Duration;
            var quiet = plan->QuietAt(p->Row, p->To);
            var back = p->To - quiet;
            if (quiet < 0)
            {
                if (p->Laps == 0 || (quiet = plan->QuietAt(p->Row, duration - 1)) < 0) continue;
                back = p->To + duration - quiet;
            }
            best = Math.Max(best, PlaybackRules.CrossingTick(in Slots[p->Slot], p->Crossed - back));
        }
        return best;
    }

    public readonly bool Rests(KindPlan* plan)
    {
        for (var i = 0; i < Count && !plan->Adds; i++)
        {
            var s = KindRules.SetterDirection(Slots[i], plan->Sets);
            if (s.Timeline == 0 || !KindScore.Listed(s.Flags)) continue;
            int row = Motion.RowOf(in s), at = Motion.PlaceOf(in s);
            if (PlaybackRules.Moves(s.Flags))
            {
                var until = Motion.Crossings(in s, Ticks);
                for (var crossing = Motion.Crossings(in s, Ticks - 1) + 1; crossing <= until; crossing++)
                    if (Motion.Locate(in s, crossing, out var pulsed) && plan->Has(pulsed.Row) && plan->Lasts[plan->Find(pulsed.Row, pulsed.To)].Pulses != 0) return false;
                if (until != 0)
                {
                    if (!Motion.Locate(in s, until, out var place)) continue;
                    row = place.Row;
                    at = place.To;
                }
            }
            else if (plan->Sets && KindRules.SetterBoundary(in s, Motion.Rules) &&
                KindRules.SetPredecessor(ref s, Motion.Rules, Motion.Timelines, Side.Get(SparseRows.Key(Entity, i)).History.Predecessor))
                (row, at) = (s.Timeline - 1, s.Tick);
            if (plan->Has(row) && plan->Lasts[plan->Find(row, at)].Spans != 0) return false;
        }
        return true;
    }

    public readonly long Depth(long tick)
    {
        long depth = 1;
        for (var i = 0; Rated && i < Count; i++)
            if (Slots[i].Timeline != 0 && PlaybackRules.Moves(Slots[i].Flags))
                depth = Math.Max(depth, Motion.Crossings(in Slots[i], (int)tick) - Motion.Crossings(in Slots[i], (int)tick - 1));
        return depth;
    }

    public readonly bool At(int slot, long tick, long step, out Piece place)
    {
        place = default;
        ref readonly var s = ref Slots[slot];
        if (s.Timeline == 0 || !PlaybackRules.Moves(s.Flags)) return false;
        var crossing = Motion.Crossings(in s, (int)tick - 1) + 1 + step;
        return crossing <= Motion.Crossings(in s, (int)tick) && Motion.Locate(in s, crossing, out place);
    }

    public readonly bool Held(int slot, int tick, long step, KindPlan* plan, out Piece place)
    {
        place = default;
        ref readonly var s = ref Slots[slot];
        if (!ProjectHold(in s, tick, step, out var crossed)) return false;
        if (crossed != 0) return Motion.Locate(in s, crossed, out place);
        var seen = KindRules.SetterDirection(s, plan->Sets);
        if (plan->Sets && KindRules.SetterBoundary(in seen, Motion.Rules))
        {
            if (!KindRules.SetPredecessor(ref seen, Motion.Rules, Motion.Timelines, Side.Get(SparseRows.Key(Entity, slot)).History.Predecessor)) return false;
            (place.Row, place.To) = (seen.Timeline - 1, seen.Tick);
        }
        else (place.Row, place.To) = (Motion.RowOf(in seen), Motion.PlaceOf(in seen));
        return true;
    }

    [MethodImpl(NoInlining)]
    public readonly long LastBefore(KindPlan* plan, long until)
    {
        var items = stackalloc Piece[View.Rooms];
        Open(items, View.Rooms, (int)until, out var pieces);
        return LastIn(plan, ref pieces);
    }

    public bool Shared(KindPlan* plan)
    {
        var slot = -1;
        for (var p = Begin(ref Pieces); p != null; p = Next(p, ref Pieces))
        {
            if (!plan->Has(p->Row) || p->Slot == slot) continue;
            if (slot >= 0) return true;
            slot = p->Slot;
        }
        return false;
    }

    internal struct Leg
    {
        public int Row, At, Late;
        public ulong Mask;
    }

    public readonly void Legs(KindPlan* plan, int slot, long start, int ticks, Leg* legs, ref int count)
    {
        ref readonly var s = ref Slots[slot];
        if (s.Timeline == 0 || !PlaybackRules.Moves(s.Flags)) return;
        var facts = Motion.Facts[s.Timeline - 1];
        var row = Motion.RowOf(in s);
        if (!plan->Has(row) && (facts.Loop != 0 || facts.Next == 0)) return;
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
            facts = Motion.FactsOf(place.Row);
            var stay = facts.Loop != 0 ? 64 : facts.Duration - place.To;
            var until = Math.Min(64, late + stay);
            if (plan->Has(place.Row)) Put(legs, ref count, new() { Row = place.Row, At = place.To, Late = late, Mask = ulong.MaxValue >> (64 - until) & ulong.MaxValue << late });
            late = until;
        }
    }

    static void Put(Leg* legs, ref int count, in Leg leg)
    {
        if (count < PlaybackTable.MaxSlots) legs[count] = leg;
        count++;
    }

    public readonly int Room(KindPlan* plan, int row, int at)
    {
        var duration = Motion.FactsOf(row).Duration;
        if (!plan->Has(row)) return duration - 1 - at;
        var run = plan->Lasts + plan->Find(row, at);
        return run->Pulses != 0 ? 0 : run[1].Start - 1 - at;
    }
}

internal unsafe struct Reading<TKind, TValue, TDelta, TSum>
    where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
{
    public Elapsed* In;
    public KindPlan* Plan;
    public TKind Code;
    TSum _each;

    readonly bool Each => (Code.Traits & OnDemandTraits.Each) != 0;

    public long Last()
    {
        var best = In->LastIn(Plan, ref In->Pieces);
        if (Plan->Sets && !Each && In->Rated && In->Count > 1)
            for (var tick = Math.Min(In->Ticks, best + 16); tick > best; tick--)
                if (Fold(tick, out _)) return tick;
        return best;
    }

    public readonly bool Rests() => (Code.Traits & Idle) != 0 && In->Rests(Plan);

    [MethodImpl(AggressiveInlining)]
    public void Merge(long after, long until, void* row)
    {
        if (!Sum(after, until, out var sum)) return;
        TDelta delta = Code.Total(in sum), none = default;
        if ((Code.Traits & Reads) != 0 && Bits.Same(delta, none) && In->LastBefore(Plan, until) <= after) return;
        Code.Merge(in delta, Plan->Sample, row);
    }

    public void Apply(long tick, void* row)
    {
        if (Fold(tick, out var total)) Code.Apply(in total, row);
    }

    bool Fold(long tick, out TValue total)
    {
        total = default;
        var has = false;
        if (!In->Rated && tick == In->Ticks)
        {
            var pulses = false;
            for (var p = In->Begin(ref In->Pieces); p != null; p = In->Next(p, ref In->Pieces))
                if (p->Crossed == tick) pulses |= Take(in *p, true, ref total, ref has);
            for (var p = pulses ? In->Begin(ref In->Pieces) : null; p != null; p = In->Next(p, ref In->Pieces))
                if (p->Crossed == tick) Take(in *p, false, ref total, ref has);
            return has;
        }
        for (var step = In->Depth(tick) - 1; step >= 0; step--)
            if (Fold(tick, step, out total)) return true;
        return false;
    }

    bool Fold(long tick, long step, out TValue total)
    {
        total = default;
        bool has = false, moved = false;
        for (var pass = 0; pass < 2; pass++)
            for (var i = 0; i < In->Count; i++)
                if (In->Slots[i].Rate != 0 == (pass == 0) && In->At(i, tick, step, out var place))
                {
                    moved |= Plan->Has(place.Row);
                    Take(in place, true, ref total, ref has);
                }
        if (moved && Plan->Sets && In->Rated && In->Count > 1 && !Each)
            for (var i = 0; i < In->Count; i++)
                if (In->Held(i, (int)tick, step, Plan, out var place)) Take(in place, true, ref total, ref has);
        for (var i = 0; i < In->Count; i++)
            if (In->At(i, tick, step, out var place)) Take(in place, false, ref total, ref has);
        return has;
    }

    [MethodImpl(AggressiveInlining)]
    bool Take(in Piece place, bool spans, ref TValue total, ref bool has)
    {
        if (!Plan->Has(place.Row)) return false;
        ref readonly var run = ref Plan->Lasts[Plan->Find(place.Row, place.To)];
        var value = (TValue*)Plan->Values + run.Values + (spans ? 0 : run.Spans);
        for (var n = spans ? run.Spans : run.Pulses; n > 0; n--, value++)
        {
            if (has && !Each) Code.Combine(ref total, in *value);
            else total = *value;
            has = true;
            if (!Each || !Plan->Folds) continue;
            Code.Delta(in *value, out var delta);
            Code.Add(ref _each, in delta, 1);
        }
        return run.Pulses != 0;
    }

    [MethodImpl(AggressiveInlining)]
    bool Sum(long after, long until, out TSum sum)
    {
        sum = default;
        if (Plan->Folds && (Plan->Rough || In->Shared(Plan))) return until - after > 1 && In->Memos != null ? Resume(after, until, ref sum) : Compete(after, until, ref sum);
        if (after == 0 && until == In->Ticks)
        {
            if (Plan->Marks && Last() == 0) return false;
            Add(ref In->Pieces, ref sum);
            return true;
        }
        if (Plan->Marks && In->LastBefore(Plan, until) <= after) return false;
        AddUntil(until, ref sum);
        if (after == 0) return true;
        TSum early = default;
        AddUntil(after, ref early);
        Code.Add(ref sum, in early, -1);
        return true;
    }

    [MethodImpl(NoInlining)]
    void AddUntil(long until, ref TSum sum)
    {
        var items = stackalloc Piece[View.Rooms];
        In->Open(items, View.Rooms, (int)until, out var pieces);
        Add(ref pieces, ref sum);
    }

    [MethodImpl(AggressiveInlining)]
    void Add(ref Pieces pieces, ref TSum sum)
    {
        var runs = (SumRun<TDelta, TSum>*)Plan->Items;
        for (var p = In->Begin(ref pieces); p != null; p = In->Next(p, ref pieces))
        {
            if (!Plan->Has(p->Row)) continue;
            var end = runs + Plan->Find(p->Row, p->To);
            if (p->Laps == 0 && p->From >= end->Start)
            {
                Code.Add(ref sum, in end->Slope, p->To - p->From);
                continue;
            }
            Code.Add(ref sum, in end->Prefix, 1);
            Code.Add(ref sum, in end->Slope, p->To - end->Start);
            if (p->From >= 0)
            {
                var begin = runs + Plan->Find(p->Row, p->From);
                Code.Add(ref sum, in begin->Prefix, -1);
                Code.Add(ref sum, in begin->Slope, begin->Start - p->From);
            }
            if (p->Laps != 0) Code.Add(ref sum, in runs[Plan->Blocks[p->Row].First].Prefix, p->Laps);
        }
    }

    bool Resume(long after, long until, ref TSum sum)
    {
        var memo = (Memo<TSum>*)(In->Memos + Plan->Memo + In->Segment * Memo<TSum>.Bytes);
        var from = In->Segment == 0 ? null : (long*)memo - 1;
        var version = Volatile.Read(ref memo->Version);
        var known = *memo;
        var fits = from == null ? after == 0 : *from == after;
        Thread.MemoryBarrier();
        var clean = (version & 1) == 0 && Volatile.Read(ref memo->Version) == version;
        fits &= clean && known.Ticks <= until;
        if (fits) sum = known.Sum;
        var start = fits ? known.Ticks : after;
        var whole = until & ~63L;
        var any = start < whole && Compete(start, whole, ref sum);
        if (start < whole)
        {
            start = whole;
            if (In->Keep && clean && Interlocked.CompareExchange(ref memo->Version, version + 1, version) == version)
            {
                Thread.MemoryBarrier();
                memo->Ticks = (int)whole;
                memo->Sum = sum;
                if (from != null) *from = after;
                Volatile.Write(ref memo->Version, version + 2);
            }
        }
        if (start < until) any |= Compete(start, until, ref sum);
        return !Plan->Marks || any || (after == 0 ? Last() : In->LastBefore(Plan, until)) > after;
    }

    bool Compete(long after, long until, ref TSum sum)
    {
        if (Plan->Levels == 0) return Walk(after, until, ref sum);
        for (var i = 0; In->Rated && i < In->Count; i++)
        {
            ref readonly var s = ref In->Slots[i];
            if (s.Rate != 0 && s.Timeline != 0 && PlaybackRules.Moves(s.Flags) && (Plan->Has(In->Motion.RowOf(in s)) || In->Motion.Facts[s.Timeline - 1].Next != 0)) return Walk(after, until, ref sum);
        }
        return Race(after, until, ref sum);
    }

    bool Race(long after, long until, ref TSum sum)
    {
        const int Room = PlaybackTable.MaxSlots;
        var legs = stackalloc Elapsed.Leg[Room];
        var any = !Plan->Marks;
        var span = 64;
        for (var start = after + 1; start <= until;)
        {
            var ticks = (int)Math.Min(span, Math.Min(until, (start - 1 | 63) + 1) - start + 1);
            var count = 0;
            for (var i = 0; i < In->Count && count <= Room; i++) In->Legs(Plan, i, start, ticks, legs, ref count);
            if (count > Room)
            {
                span >>= 1;
                continue;
            }
            var open = ulong.MaxValue >> (64 - ticks);
            for (var level = Plan->Levels - 1; level >= 0 && open != 0; level--)
                for (var n = 0; n < count && open != 0; n++)
                {
                    ref readonly var leg = ref legs[Plan->FirstWins ? n : count - 1 - n];
                    var track = Plan->Tracks[leg.Row];
                    var words = Plan->Bits + track.At + level * track.Words + (leg.At >> 6);
                    var bits = words[0] >> leg.At;
                    if ((leg.At & 63) != 0) bits |= words[1] << (64 - (leg.At & 63));
                    bits = bits << leg.Late & leg.Mask & open;
                    if (bits == 0) continue;
                    any = true;
                    open &= ~bits;
                    Collect(in leg, bits, level, ref sum);
                }
            start += ticks;
            if ((start - 1 & 63) == 0) span = 64;
        }
        return any;
    }

    [MethodImpl(AggressiveInlining)]
    void Collect(in Elapsed.Leg leg, ulong bits, int level, ref TSum sum)
    {
        var duration = In->Motion.FactsOf(leg.Row).Duration;
        var deltas = (TDelta*)(Plan->Pulsed && (level & 1) != (Plan->FirstWins ? 1 : 0) ? Plan->PulseDeltas : Plan->SpanDeltas);
        while (bits != 0)
        {
            var tick = KindStore.Tz(bits);
            var at = leg.At + tick - leg.Late;
            while (at >= duration) at -= duration;
            var run = Plan->Find(leg.Row, at);
            var end = tick + Plan->Lasts[run + 1].Start - at;
            var mine = end >= 64 ? bits : bits & (1ul << end) - 1;
            Code.Add(ref sum, in deltas[run], KindStore.Pop(mine));
            bits &= ~mine;
        }
    }

    bool Walk(long after, long until, ref TSum sum)
    {
        var any = !Plan->Marks;
        for (var tick = after + 1; tick <= until;)
        {
            var end = Math.Min(until, (tick - 1 | 63) + 1);
            var depth = In->Depth(tick);
            for (var i = 0; i < In->Count && end > tick; i++)
            {
                if (In->Rated && In->Slots[i].Rate != 0) end = tick;
                else if (In->At(i, tick, 0, out var place)) end = Math.Min(end, tick + In->Room(Plan, place.Row, place.To));
            }
            for (long step = 0; step < depth; step++)
            {
                _each = default;
                if (!Fold(tick, step, out var total)) continue;
                any = true;
                Code.Delta(in total, out var delta);
                if (Each) delta = Code.Total(in _each);
                Code.Add(ref sum, in delta, end - tick + 1);
            }
            tick = end + 1;
        }
        return any;
    }
}
