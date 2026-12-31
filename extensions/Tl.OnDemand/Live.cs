using static Tl.OnDemandTraits;
using static Tl.PlaybackFlags;
using static Tl.PlaybackPace;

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
    bool _has, _moved;

    public void Combine()
    {
        var samples = (int)In.Tape->Samples;
        var depth = KindRules.Depth(In.Tape->Crossings, samples);
        var listed = false;
        for (var step = 0; step < depth; step++)
        {
            (_total, _has, _moved) = (default, false, false);
            if (Spans(samples, step, false, ref listed) && (_has || _moved)) Spans(samples, step, true, ref listed);
            for (var i = 0; i < In.Tape->Count; i++)
            {
                if ((samples == 0 ? 0 : In.Tape->Entries[i].From.Substep) != step || !Pulse(in In.Tape->Entries[i], out var value)) continue;
                listed = true;
                Take(in value);
            }
            if (_has) Code.Apply(in _total, In.Row);
        }
        if (!listed && (Code.Traits & Idle) != 0) Code.Idle(In.Row);
    }

    bool Spans(int samples, int step, bool held, ref bool listed)
    {
        var want = !held && step > 0 && Mine->Sets && In.Count > 1;
        for (var q = held && step == 0 ? samples : 0; q < samples + In.Count; q++)
        {
            var sampled = q < samples;
            var s = sampled ? In.Tape->Crossings[q].AsPlayback() : In.Slots[q - samples];
            if (!held && (sampled ? In.Tape->Crossings[q].Substep == step : step == 0 && s.Rate == 0 && KindScore.Listed(s.Flags)) && (s.Flags & Paused) == 0)
                _moved |= s.Timeline == 0 ? sampled : Mine->Has(In.Plan.Motion.RowOf(in s));
            if (s.Timeline == 0 || !KindScore.Listed(s.Flags)) continue;
            if (held && !TryHold(ref s, In.Tape->Crossings, samples, q, step)) continue;
            var seen = KindRules.SetterDirection(s, Mine->Sets);
            var before = Mine->Sets && KindRules.SetterBoundary(in seen, In.Plan.Motion.Rules);
            if (before && !KindRules.SetPredecessor(ref seen, in In.Plan.Rules, In.Tape->Crossings, samples, q, In.Side, In.Side.Entity)) continue;
            var row = before ? seen.Timeline - 1 : In.Plan.Motion.RowOf(in seen);
            if (!Mine->Has(row)) continue;
            ref readonly var run = ref Mine->Lasts[Mine->Find(row, before ? seen.Tick : In.Plan.Motion.PlaceOf(in seen))];
            if (run.Spans == 0) continue;
            if (!sampled) listed = true;
            if (!held && (sampled ? In.Tape->Crossings[q].Substep != step : step != 0 || s.Rate != 0))
            {
                want |= !sampled && Mine->Sets && In.Count > 1 && IsGap(in s);
                continue;
            }
            if ((s.Flags & Paused) != 0) continue;
            if (!before && ((s.Flags & Began) == 0 || Mine->Sets && (s.Flags & Reverse) != 0))
            {
                for (var n = 0; n < run.Spans; n++) Take(in ((TValue*)Mine->Values)[run.Values + n]);
                continue;
            }
            if (before) s = seen;
            for (var k = In.Plan.Rules.PairStart[s.Timeline - 1]; k < In.Plan.Rules.PairStart[s.Timeline]; k++)
                if (Span(in s, k, out var value)) Take(in value);
        }
        return want;
    }

    void Take(in TValue value)
    {
        if ((Code.Traits & Each) != 0) Code.Apply(in value, In.Row);
        else if (_has) Code.Combine(ref _total, in value);
        else (_total, _has) = (value, true);
    }

    readonly bool Span(in Playback s, int pair, out TValue value)
    {
        value = default;
        var feeder = In.Plan.Rules.Pairs[pair] & 0xffff;
        var route = In.Plan.Routes[feeder];
        if (route < 0 || route >> 16 != Kind || In.Plan.Rules.Sec.Feeders[feeder].Trigger != 0) return false;
        var window = (int)(In.Plan.Rules.Pairs[pair] >> 16);
        ref readonly var range = ref In.Plan.Rules.Sec.Windows(In.Plan.Rules.Sec.Timelines + s.Timeline - 1)[window];
        if (s.Tick < range.Start || s.Tick >= range.End) return false;
        var backward = (s.Flags & Reverse) != 0;
        var synthetic = (s.Flags & Began) != 0 && ((s.Flags & ReenterPending) != 0 || s.Tick != (backward ? range.End - 1 : range.Start));
        return In.Plan.Evaluate<TKind, TValue, TDelta, TSum>(Code, s.Timeline - 1, window, route & 0xffff, s.Tick, backward, synthetic ? FrameFlags.Synthetic : FrameFlags.None, out value);
    }

    readonly bool Pulse(in Entry e, out TValue value)
    {
        value = default;
        if (e.Route >> 16 != Kind) return false;
        var extra = ((e.Head.Flags & KindEntryFlags.Synthetic) != 0 ? FrameFlags.Synthetic : FrameFlags.None) | ((e.Head.Flags & KindEntryFlags.Interrupted) != 0 ? FrameFlags.Interrupted : FrameFlags.None);
        return In.Plan.Evaluate<TKind, TValue, TDelta, TSum>(Code, e.Head.Timeline - 1, e.Head.Step, e.Route & 0xffff, e.From.Tick, e.From.Direction < 0, extra, out value);
    }
}
