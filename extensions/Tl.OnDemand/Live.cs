using static Tl.OnDemandTraits;
using static Tl.PlaybackFlags;
using static Tl.KindRules;

namespace Tl;

internal unsafe struct Entry
{
    public KindEntry Head;
    public KindProvenance From;
    public int Route;
}

internal unsafe struct Tape
{
    public Entry* Entries;
    public KindCrossing* Crossings;
    public int Count, Capacity, CrossingRoom;
    public ushort Samples;

    public void Free()
    {
        AlignedFree(Entries);
        AlignedFree(Crossings);
        this = default;
    }
}

internal unsafe struct Live<TRow> : IOnDemandVisitor where TRow : unmanaged, IOnDemandRow
{
    public Plan<TRow> Plan;
    public Tape* Tape;
    public Playback* Slots;
    public int Count;
    public OnDemandTable<TRow>.Sink Side;
    public void* Row;

    void IOnDemandVisitor.Visit<TKind, TValue, TDelta, TSum>(int kind, ulong columns, TKind code)
    {
        var plan = Plan.Kinds + kind;
        if (plan->Section < 0) return;
        new Step<TRow, TKind, TValue, TDelta, TSum> { In = this, Mine = plan, Kind = kind, Code = code }.Combine();
    }
}

internal unsafe struct Step<TRow, TKind, TValue, TDelta, TSum>
    where TRow : unmanaged, IOnDemandRow where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
{
    public Live<TRow> In;
    public KindPlan* Mine;
    public int Kind;
    public TKind Code;
    TValue _total;
    bool _has;

    public void Combine()
    {
        var samples = (int)In.Tape->Samples;
        var depth = Depth(In.Tape->Crossings, samples);
        var listed = false;
        for (var step = 0; step < depth; step++)
        {
            (_total, _has) = (default, false);
            Spans(samples, step, step == depth - 1, ref listed);
            for (var i = 0; i < In.Tape->Count; i++)
            {
                if ((samples == 0 ? 0 : In.Tape->Entries[i].From.Substep) == step) listed |= Pulse(in In.Tape->Entries[i]);
            }
            if (_has) Code.Apply(in _total, In.Row);
        }
        if (!listed && (Code.Traits & Idle) != 0) Code.Idle(In.Row);
    }

    void Spans(int samples, int step, bool last, ref bool listed)
    {
        var copies = In.Tape->Crossings;
        bool holds = Mine->Sets && (Code.Traits & Each) == 0, moved = false;
        for (int n = holds ? samples : 0, p = samples - n; n < samples + In.Count; n++)
        {
            var q = n;
            var still = n < samples && copies[n].Substep != step;
            var s = n < samples ? copies[n].AsPlayback() : StateAt(In.Slots, n - samples, copies, samples, step, ref p, out q, out still);
            var hidden = !holds && still || Hides(in s, still);
            var active = s.Timeline != 0 && KindScore.Listed(s.Flags);
            if (holds && !moved && !still && !hidden)
                moved = s.Timeline != 0 ? (q < samples || active) && Mine->Has(In.Plan.Motion.RowOf(in s))
                    : q < samples && Departed(copies, q);
            if (!active) continue;
            if (still) s.Flags &= ~Began;
            var seen = SetterDirection(s, Mine->Sets);
            var before = Mine->Sets && SetterBoundary(in seen, In.Plan.Motion.Rules);
            if (before && !SetPredecessor(ref seen, in In.Plan.Rules, copies, samples, q, In.Side, In.Side.Entity)) continue;
            var row = before ? seen.Timeline - 1 : In.Plan.Motion.RowOf(in seen);
            if (!Mine->Has(row)) continue;
            ref readonly var run = ref Mine->Lasts[Mine->Find(row, before ? seen.Tick : In.Plan.Motion.PlaceOf(in seen))];
            if (run.Spans == 0) continue;
            listed |= last && n >= samples;
            if (hidden) continue;
            moved |= !still;
            if (!before && ((s.Flags & Began) == 0 || Mine->Sets && (s.Flags & Reverse) != 0))
            {
                for (var k = 0; k < run.Spans; k++) Take(in ((TValue*)Mine->Values)[run.Values + k]);
                continue;
            }
            if (before) s = seen;
            for (var k = In.Plan.Rules.PairStart[s.Timeline - 1]; k < In.Plan.Rules.PairStart[s.Timeline]; k++)
                Span(in s, k);
        }
        _has &= moved || !holds;
    }

    readonly bool Departed(KindCrossing* copies, int q)
    {
        var slot = copies[q].Slot;
        if (Mine->Has(In.Side.Before[slot])) return true;
        while (--q >= 0 && copies[q].Slot == slot)
            if (Mine->Has(In.Plan.Motion.RowOf(copies[q].AsPlayback()))) return true;
        return false;
    }

    void Take(in TValue value)
    {
        if ((Code.Traits & Each) != 0) Code.Apply(in value, In.Row);
        else if (_has) Code.Combine(ref _total, in value);
        else (_total, _has) = (value, true);
    }

    void Span(in Playback s, int pair)
    {
        var feeder = In.Plan.Rules.Pairs[pair] & 0xffff;
        var route = In.Plan.Routes[feeder];
        if (route < 0 || route >> 16 != Kind || In.Plan.Rules.Sec.Feeders[feeder].Trigger != 0) return;
        var window = (int)(In.Plan.Rules.Pairs[pair] >> 16);
        ref readonly var range = ref In.Plan.Rules.Sec.Windows(In.Plan.Rules.Sec.Timelines + s.Timeline - 1)[window];
        if (s.Tick < range.Start || s.Tick >= range.End) return;
        var backward = (s.Flags & Reverse) != 0;
        var synthetic = (s.Flags & Began) != 0 && ((s.Flags & ReenterPending) != 0 || s.Tick != (backward ? range.End - 1 : range.Start));
        if (In.Plan.Evaluate<TKind, TValue, TDelta, TSum>(Code, s.Timeline - 1, window, route & 0xffff, s.Tick, backward, synthetic ? FrameFlags.Synthetic : FrameFlags.None, out var value)) Take(in value);
    }

    bool Pulse(in Entry e)
    {
        if (e.Route >> 16 != Kind) return false;
        var extra = ((e.Head.Flags & KindEntryFlags.Synthetic) != 0 ? FrameFlags.Synthetic : FrameFlags.None) | ((e.Head.Flags & KindEntryFlags.Interrupted) != 0 ? FrameFlags.Interrupted : FrameFlags.None);
        if (!In.Plan.Evaluate<TKind, TValue, TDelta, TSum>(Code, e.Head.Timeline - 1, e.Head.Step, e.Route & 0xffff, e.From.Tick, e.From.Direction < 0, extra, out var value)) return false;
        Take(in value);
        return true;
    }
}
