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
        var samples = (int)Tape->Samples;
        var depth = KindRules.Depth(Tape->Crossings, samples);
        var listed = false;
        var each = (code.Traits & OnDemandTraits.Each) != 0;
        for (var step = 0; step < depth; step++)
        {
            var has = false;
            TValue total = default;
            void Take(TKind code, in TValue value, void* row)
            {
                if (each) code.Apply(in value, row);
                else if (has) code.Combine(ref total, in value);
                else (total, has) = (value, true);
            }
            for (var q = 0; q < samples + Count; q++)
            {
                var sampled = q < samples;
                var s = sampled ? Tape->Crossings[q].AsPlayback() : Slots[q - samples];
                if (s.Timeline == 0 || !KindScore.Listed(s.Flags) || plan->First[Plan.Motion.RowOf(in s)] < 0) continue;
                var backward = (s.Flags & Reverse) != 0;
                for (var k = Plan.Rules.PairStart[s.Timeline - 1]; k < Plan.Rules.PairStart[s.Timeline]; k++)
                {
                    var feeder = Plan.Rules.Pairs[k] & 0xffff;
                    var route = Plan.Routes[feeder];
                    if (route < 0 || route >> 16 != kind || Plan.Rules.Sec.Feeders[feeder].Trigger != 0) continue;
                    var window = (int)(Plan.Rules.Pairs[k] >> 16);
                    ref readonly var range = ref Plan.Rules.Sec.Windows(Plan.Rules.Sec.Timelines + s.Timeline - 1)[window];
                    if (s.Tick < range.Start || s.Tick >= range.End) continue;
                    if (!sampled) listed = true;
                    if (sampled ? Tape->Crossings[q].Substep != step : step != 0 || s.Rate != 0) break;
                    if ((s.Flags & Paused) != 0) break;
                    var synthetic = (s.Flags & Began) != 0 && ((s.Flags & ReenterPending) != 0 || s.Tick != (backward ? range.End - 1 : range.Start));
                    if (Plan.Evaluate<TKind, TValue, TDelta, TSum>(code, s.Timeline - 1, window, route & 0xffff, s.Tick, backward, synthetic ? FrameFlags.Synthetic : FrameFlags.None, out var value)) Take(code, in value, Row);
                }
            }
            for (var i = 0; i < Tape->Count; i++)
            {
                ref readonly var e = ref Tape->Entries[i];
                if (e.Route >> 16 != kind || (samples == 0 ? 0 : e.From.Substep) != step) continue;
                var extra = ((e.Head.Flags & KindEntryFlags.Synthetic) != 0 ? FrameFlags.Synthetic : FrameFlags.None) | ((e.Head.Flags & KindEntryFlags.Interrupted) != 0 ? FrameFlags.Interrupted : FrameFlags.None);
                if (!Plan.Evaluate<TKind, TValue, TDelta, TSum>(code, e.Head.Timeline - 1, e.Head.Step, e.Route & 0xffff, e.From.Tick, e.From.Direction < 0, extra, out var value)) continue;
                listed = true;
                Take(code, in value, Row);
            }
            if (has) code.Apply(in total, Row);
        }
        if (!listed && (code.Traits & OnDemandTraits.Idle) != 0) code.Idle(Row);
    }
}
