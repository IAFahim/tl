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
        var step = new Step<TRow, TKind, TValue, TDelta, TSum> { In = this, Mine = plan, Kind = kind, Code = code };
        if (plan->Class == KindClass.Sum) step.Gather();
        else step.Combine();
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

    public void Gather()
    {
        var samples = (int)In.Tape->Samples;
        TSum sum = default;
        var any = false;
        for (var q = 0; q < samples + In.Count; q++)
        {
            var s = q < samples ? In.Tape->Crossings[q].AsPlayback() : In.Slots[q - samples];
            if (s.Timeline == 0 || !KindScore.Listed(s.Flags) || (s.Flags & Paused) != 0 || q >= samples && s.Rate != 0) continue;
            var row = In.Plan.Motion.RowOf(in s);
            if (!Mine->Has(row)) continue;
            if ((s.Flags & Began) != 0)
            {
                for (var k = In.Plan.Rules.PairStart[s.Timeline - 1]; k < In.Plan.Rules.PairStart[s.Timeline]; k++)
                {
                    if (!Span(in s, k, out var value)) continue;
                    any = true;
                    Code.Delta(in value, out var delta);
                    Code.Add(ref sum, in delta, 1);
                }
                continue;
            }
            var run = Mine->Find(row, In.Plan.Motion.PlaceOf(in s));
            any |= Mine->Marks && Mine->Quiet[run] == KindPlan.Always;
            Code.Add(ref sum, in ((SumRun<TDelta, TSum>*)Mine->Items)[run].Slope, 1);
        }
        for (var i = 0; i < In.Tape->Count; i++)
        {
            if (!Pulse(in In.Tape->Entries[i], out var value)) continue;
            any = true;
            Code.Delta(in value, out var delta);
            Code.Add(ref sum, in delta, 1);
        }
        if (Mine->Marks && !any) return;
        var total = Code.Total(in sum);
        Code.Merge(in total, Mine->Sample, In.Row);
    }

    public void Combine()
    {
        var samples = (int)In.Tape->Samples;
        var depth = KindRules.Depth(In.Tape->Crossings, samples);
        var listed = false;
        for (var step = 0; step < depth; step++)
        {
            (_total, _has) = (default, false);
            for (var q = 0; q < samples + In.Count; q++)
            {
                var sampled = q < samples;
                var s = sampled ? In.Tape->Crossings[q].AsPlayback() : In.Slots[q - samples];
                if (s.Timeline == 0 || !KindScore.Listed(s.Flags)) continue;
                var row = In.Plan.Motion.RowOf(in s);
                if (!Mine->Has(row)) continue;
                ref readonly var run = ref Mine->Lasts[Mine->Find(row, In.Plan.Motion.PlaceOf(in s))];
                if (run.Spans == 0) continue;
                if (!sampled) listed = true;
                if (sampled ? In.Tape->Crossings[q].Substep != step : step != 0 || s.Rate != 0) continue;
                if ((s.Flags & Paused) != 0) continue;
                if ((s.Flags & Began) == 0)
                {
                    for (var n = 0; n < run.Spans; n++) Take(in ((TValue*)Mine->Values)[run.Values + n]);
                    continue;
                }
                for (var k = In.Plan.Rules.PairStart[s.Timeline - 1]; k < In.Plan.Rules.PairStart[s.Timeline]; k++)
                    if (Span(in s, k, out var value)) Take(in value);
            }
            for (var i = 0; i < In.Tape->Count; i++)
            {
                if ((samples == 0 ? 0 : In.Tape->Entries[i].From.Substep) != step || !Pulse(in In.Tape->Entries[i], out var value)) continue;
                listed = true;
                Take(in value);
            }
            if (_has) Code.Apply(in _total, In.Row);
        }
        if (!listed && (Code.Traits & OnDemandTraits.Idle) != 0) Code.Idle(In.Row);
    }

    void Take(in TValue value)
    {
        if ((Code.Traits & OnDemandTraits.Each) != 0) Code.Apply(in value, In.Row);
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
