using static Tl.PlaybackFlags;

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
        NativeMemory.AlignedFree(Entries);
        NativeMemory.AlignedFree(Crossings);
        this = default;
    }
}

internal unsafe struct Live<TRow> : IOnDemandVisitor where TRow : unmanaged, IOnDemandRow
{
    public Plan<TRow> Plan;
    public Tape* Tape;
    public Playback* Slots;
    public int Count;
    public void* Row;

    public readonly void Visit<TKind, TValue, TDelta, TSum>(int kind, ulong columns, TKind code)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var plan = Plan.Kinds + kind;
        if (plan->Section < 0) return;
        if (plan->Class == KindClass.Sum) Gather<TKind, TValue, TDelta, TSum>(plan, kind, code);
        else Combine<TKind, TValue, TDelta, TSum>(plan, kind, code);
    }

    readonly void Gather<TKind, TValue, TDelta, TSum>(KindPlan* plan, int kind, TKind code)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var samples = (int)Tape->Samples;
        TSum sum = default;
        var any = false;
        for (var q = 0; q < samples + Count; q++)
        {
            var s = q < samples ? Tape->Crossings[q].AsPlayback() : Slots[q - samples];
            if (s.Timeline == 0 || !KindScore.Listed(s.Flags) || (s.Flags & Paused) != 0 || q >= samples && s.Rate != 0) continue;
            var row = Plan.Motion.RowOf(in s);
            if (plan->First[row] < 0) continue;
            if ((s.Flags & Began) != 0)
            {
                for (var k = Plan.Rules.PairStart[s.Timeline - 1]; k < Plan.Rules.PairStart[s.Timeline]; k++)
                {
                    if (!Span<TKind, TValue, TDelta, TSum>(code, kind, in s, k, out var value)) continue;
                    any = true;
                    code.Delta(in value, out var delta);
                    code.Add(ref sum, in delta, 1);
                }
                continue;
            }
            var run = plan->Find(plan->First[row], Plan.Motion.PlaceOf(in s));
            any |= plan->Marks && plan->Quiet[run] == KindPlan.Always;
            code.Add(ref sum, in ((SumRun<TDelta, TSum>*)plan->Items)[run].Slope, 1);
        }
        for (var i = 0; i < Tape->Count; i++)
        {
            if (!Pulse<TKind, TValue, TDelta, TSum>(code, kind, in Tape->Entries[i], out var value)) continue;
            any = true;
            code.Delta(in value, out var delta);
            code.Add(ref sum, in delta, 1);
        }
        if (plan->Marks && !any) return;
        var total = code.Total(in sum);
        code.Merge(in total, Row);
    }

    readonly void Combine<TKind, TValue, TDelta, TSum>(KindPlan* plan, int kind, TKind code)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        var samples = (int)Tape->Samples;
        var depth = KindRules.Depth(Tape->Crossings, samples);
        var listed = false;
        for (var step = 0; step < depth; step++)
        {
            var fold = new Folding<TKind, TValue, TDelta, TSum> { Code = code, Row = Row };
            for (var q = 0; q < samples + Count; q++)
            {
                var sampled = q < samples;
                var s = sampled ? Tape->Crossings[q].AsPlayback() : Slots[q - samples];
                if (s.Timeline == 0 || !KindScore.Listed(s.Flags)) continue;
                var first = plan->First[Plan.Motion.RowOf(in s)];
                if (first < 0) continue;
                ref readonly var run = ref plan->Lasts[plan->Find(first, Plan.Motion.PlaceOf(in s))];
                if (run.Spans == 0) continue;
                if (!sampled) listed = true;
                if (sampled ? Tape->Crossings[q].Substep != step : step != 0 || s.Rate != 0) continue;
                if ((s.Flags & Paused) != 0) continue;
                if ((s.Flags & Began) == 0)
                {
                    for (var n = 0; n < run.Spans; n++) fold.Take(in ((TValue*)plan->Values)[run.Values + n]);
                    continue;
                }
                for (var k = Plan.Rules.PairStart[s.Timeline - 1]; k < Plan.Rules.PairStart[s.Timeline]; k++)
                    if (Span<TKind, TValue, TDelta, TSum>(code, kind, in s, k, out var value)) fold.Take(in value);
            }
            for (var i = 0; i < Tape->Count; i++)
            {
                if ((samples == 0 ? 0 : Tape->Entries[i].From.Substep) != step || !Pulse<TKind, TValue, TDelta, TSum>(code, kind, in Tape->Entries[i], out var value)) continue;
                listed = true;
                fold.Take(in value);
            }
            if (fold.Has) code.Apply(in fold.Total, Row);
        }
        if (!listed && (code.Traits & OnDemandTraits.Idle) != 0) code.Idle(Row);
    }

    struct Folding<TKind, TValue, TDelta, TSum>
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        public TKind Code;
        public void* Row;
        public TValue Total;
        public bool Has;

        public void Take(in TValue value)
        {
            if ((Code.Traits & OnDemandTraits.Each) != 0) Code.Apply(in value, Row);
            else if (Has) Code.Combine(ref Total, in value);
            else (Total, Has) = (value, true);
        }
    }

    readonly bool Span<TKind, TValue, TDelta, TSum>(TKind code, int kind, in Playback s, int pair, out TValue value)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        value = default;
        var feeder = Plan.Rules.Pairs[pair] & 0xffff;
        var route = Plan.Routes[feeder];
        if (route < 0 || route >> 16 != kind || Plan.Rules.Sec.Feeders[feeder].Trigger != 0) return false;
        var window = (int)(Plan.Rules.Pairs[pair] >> 16);
        ref readonly var range = ref Plan.Rules.Sec.Windows(Plan.Rules.Sec.Timelines + s.Timeline - 1)[window];
        if (s.Tick < range.Start || s.Tick >= range.End) return false;
        var backward = (s.Flags & Reverse) != 0;
        var synthetic = (s.Flags & Began) != 0 && ((s.Flags & ReenterPending) != 0 || s.Tick != (backward ? range.End - 1 : range.Start));
        return Plan.Evaluate<TKind, TValue, TDelta, TSum>(code, s.Timeline - 1, window, route & 0xffff, s.Tick, backward, synthetic ? FrameFlags.Synthetic : FrameFlags.None, out value);
    }

    readonly bool Pulse<TKind, TValue, TDelta, TSum>(TKind code, int kind, in Entry e, out TValue value)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        value = default;
        if (e.Route >> 16 != kind) return false;
        var extra = ((e.Head.Flags & KindEntryFlags.Synthetic) != 0 ? FrameFlags.Synthetic : FrameFlags.None) | ((e.Head.Flags & KindEntryFlags.Interrupted) != 0 ? FrameFlags.Interrupted : FrameFlags.None);
        return Plan.Evaluate<TKind, TValue, TDelta, TSum>(code, e.Head.Timeline - 1, e.Head.Step, e.Route & 0xffff, e.From.Tick, e.From.Direction < 0, extra, out value);
    }
}
