using static Tl.OnDemandTraits;
using static Tl.KindStore;

namespace Tl;

[StructLayout(LayoutKind.Sequential, Size = 16)]
internal struct Block
{
    public ulong Edges;
    public int First, More;
}

internal static unsafe class Bits
{
    [MethodImpl(AggressiveInlining)]
    public static bool Same<T>(in T a, in T b) where T : unmanaged
    {
        fixed (T* left = &a, right = &b) return new ReadOnlySpan<byte>(left, sizeof(T)).SequenceEqual(new ReadOnlySpan<byte>(right, sizeof(T)));
    }
}

internal struct LastRun
{
    public int Start, Values, Quiet;
    public ushort Spans, Pulses;
    public const int Always = int.MaxValue;
}

internal struct SumRun<TDelta, TSum> where TDelta : unmanaged where TSum : unmanaged
{
    public int Start;
    public TDelta Slope;
    public TSum Prefix;
}

internal struct Track
{
    public int At, Words;
}

internal unsafe struct Memo<TSum> where TSum : unmanaged
{
    public static int Bytes => (sizeof(Memo<TSum>) + 15) & ~7;
    public int Version, Ticks;
    public TSum Sum;
}

internal unsafe struct KindPlan
{
    public bool Adds, Folds, Marks, Rough;
    public int Section;
    public ulong Columns, Group;
    public Block* Blocks;
    public void* Items;
    public LastRun* Lasts;
    public void* Values;
    public void* Sample;
    public Track* Tracks;
    public ulong* Bits;
    public void* SpanDeltas;
    public void* PulseDeltas;
    public int Levels, Memo, Turns;
    public bool FirstWins, Pulsed;

    [MethodImpl(AggressiveInlining)]
    public readonly bool Has(int row) => Blocks[row].Edges != 0;

    [MethodImpl(AggressiveInlining)]
    public readonly int Find(int row, int at)
    {
        var block = Blocks + row;
        if (at >= 64) block += block->More + (at >> 6);
        return block->First + Pop(block->Edges & ulong.MaxValue >> (63 - (at & 63)));
    }

    [MethodImpl(AggressiveInlining)]
    public readonly int QuietAt(int row, int at)
    {
        var quiet = Lasts[Find(row, at)].Quiet;
        return quiet == LastRun.Always ? at : quiet;
    }
}

internal sealed unsafe class Plan<TRow> : IDisposable where TRow : unmanaged, IOnDemandRow
{
    readonly List<nint> _blocks = new();
    internal readonly TimelineWorld World;
    internal readonly ulong Epoch;
    internal readonly KindPlan* Kinds;
    internal readonly int KindCount;
    internal readonly Motion Motion;
    internal readonly KindTables Rules;
    internal readonly int* Routes;
    internal readonly ulong Tangled;
    internal bool Idles { get; private set; }
    internal int MemoBytes { get; set; }
    internal long Bytes { get; private set; }

    internal Plan(TimelineWorld world, bool keep)
    {
        World = world;
        Epoch = world.PlaybackEpoch;
        var view = world._view;
        var count = view.TimelineCount;
        var motion = new Motion { Facts = Own<Facts>(count), Cycles = Own<long>(count), Rules = Own<LibraryTimeline>(count), Timelines = count };
        for (var t = 0; t < count; t++)
        {
            var from = view.Timelines[t];
            motion.Rules[t] = from;
            motion.Facts[t] = new() { Duration = (ushort)from.Duration, Next = from.Next, Loop = from.Loop, Hold = from.Hold };
        }
        motion.FindCycles();
        Motion = motion;
        KindCount = default(TRow).KindCount;
        Kinds = Own<KindPlan>(KindCount);
        var section = view.Kinds;
        Routes = Own<int>(section.FeederCount);
        new Span<int>(Routes, section.FeederCount).Fill(-1);
        Rules = new KindTables { Timelines = view.Timelines, TimelineCount = count, Handovers = keep, Sec = section, KindCount = section.IsEmpty ? 0 : section.KindCount };
        if (Rules.KindCount != 0) ListPairs(in section, count, out Rules.Pairs, out Rules.PairStart);
        try
        {
            var bind = new Bind { Plan = this };
            default(TRow).Kinds(ref bind);
            Recognize();
            for (var k = 0; k < KindCount; k++)
                if (!Kinds[k].Adds && Kinds[k].Section >= 0 && Kinds[k].Group == 0) Tangled |= Tangle(Kinds[k].Columns);
            var build = new Build { Plan = this };
            default(TRow).Kinds(ref build);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    ulong Tangle(ulong group)
    {
        int found, turns;
        for (var known = 0; ; known = found)
        {
            found = turns = 0;
            for (var k = 0; k < KindCount; k++)
            {
                if (Kinds[k].Section < 0 || (Kinds[k].Columns & group) == 0) continue;
                group |= Kinds[k].Columns;
                found++;
                if (!Kinds[k].Adds) turns++;
            }
            if (found == 1) return 0;
            if (found == known) break;
        }
        for (var k = 0; k < KindCount; k++)
            if (Kinds[k].Section >= 0 && (Kinds[k].Columns & group) != 0) (Kinds[k].Group, Kinds[k].Turns) = (group, turns);
        return group;
    }

    void Recognize()
    {
        var fed = 0ul;
        for (var t = 0; Rules.KindCount != 0 && t < Motion.Timelines; t++) fed |= Rules.Sec.Timelines[t].KindMask;
        var known = default(TRow).Known.Split('\n');
        for (; fed != 0; fed &= fed - 1)
            if (Rules.Sec.NameOf(Tz(fed)) is var id && Array.IndexOf(known, id) < 0)
                throw new InvalidOperationException($"The loaded library feeds kind '{id}', which {typeof(TRow).Name} was not compiled with, so what it changes would be missed. Declare {typeof(TRow).Name} in a project that sees that kind, or write [OnDemand(\"{id}\")] if it changes none of these components.");
    }

    internal T* Own<T>(long count) where T : unmanaged
    {
        var bytes = (nuint)Math.Max(1, count) * (nuint)sizeof(T);
        var at = Zeroed(bytes);
        _blocks.Add((nint)at);
        Bytes += (long)bytes;
        return (T*)at;
    }

    internal T* Own<T>(List<T> items) where T : unmanaged
    {
        var at = Own<T>(items.Count);
        for (var i = 0; i < items.Count; i++) at[i] = items[i];
        return at;
    }

    public void Dispose()
    {
        foreach (var block in _blocks) AlignedFree((void*)block);
        _blocks.Clear();
    }

    void ListPairs(in KindSectionView section, int count, out uint* list, out int* start)
    {
        start = Own<int>(count + 1);
        var pairs = new List<uint>();
        for (var t = 0; t < count; t++)
        {
            start[t] = pairs.Count;
            var kinds = section.Timelines + t;
            if (kinds->KindMask == 0) continue;
            var set = new SortedSet<uint>();
            foreach (var e in new ReadOnlySpan<LibraryKindEvent>(section.Events(kinds), (int)kinds->EventCount))
                if (e.Op != 0) set.Add((uint)e.Window << 16 | e.Feeder);
            pairs.AddRange(set);
        }
        start[count] = pairs.Count;
        list = Own(pairs);
    }

    internal LibraryStep* StepOf(int timeline, in LibraryWindow window, ushort tick)
    {
        var stage = LibraryViewReader.StageAt(Rules.Timelines + timeline, tick);
        return stage == null ? null : StepOf(stage, in window);
    }

    static LibraryStep* StepOf(LibraryStage* stage, in LibraryWindow window)
    {
        var step = stage->Steps;
        for (var end = step + stage->StepCount; step < end; step++)
            if (step->TrackIndex == window.Track && step->Pair == window.Pair && step->WindowStart == window.Start && step->WindowEnd == window.End) return step;
        return null;
    }

    internal bool Evaluate<TKind, TValue, TDelta, TSum>(TKind code, int timeline, int window, int feeder, ushort tick, bool backward, FrameFlags extra, out TValue value, LibraryStage* stage = null)
        where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
    {
        ref readonly var w = ref Rules.Sec.Windows(Rules.Sec.Timelines + timeline)[window];
        var tl = Rules.Timelines + timeline;
        if ((w.Flags & 1) != 0)
        {
            if (!World.TryResolveMarker(tl->Id, w.Pair, code.MarkerBytes(feeder), out var marker)) throw new InvalidOperationException("Tl: marker values are not published for this library.");
            return code.Evaluate(feeder, null, tl, tick, backward, extra, marker, out value);
        }
        var step = stage == null ? StepOf(timeline, in w, tick) : StepOf(stage, in w);
        if (step != null && tick >= step->WindowStart && tick < step->WindowEnd) return code.Evaluate(feeder, step, tl, tick, backward, extra, null, out value);
        value = default;
        return false;
    }

    struct Bind : IOnDemandVisitor
    {
        public Plan<TRow> Plan;

        void IOnDemandVisitor.Visit<TKind, TValue, TDelta, TSum>(int kind, ulong columns, TKind code)
        {
            var section = Plan.Rules.Sec;
            var at = Plan.Rules.KindCount == 0 ? -1 : section.IndexOf(code.Id);
            Plan.Kinds[kind].Section = at;
            Plan.Kinds[kind].Columns = columns;
            Plan.Kinds[kind].Adds = (code.Traits & Adds) != 0;
            if (at < 0) return;
            Plan.Idles |= (code.Traits & Idle) != 0;
            if (section.Kinds[at].ValueBytes != sizeof(TValue)) throw new InvalidOperationException($"Kind '{code.Id}' is {sizeof(TValue)} bytes in code but {section.Kinds[at].ValueBytes} in the loaded library; rebake the library with tl.");
            var lines = code.Feeders.Length == 0 ? [] : code.Feeders.Split('\n');
            for (var f = 0; f < section.FeederCount; f++)
            {
                var feeder = section.Feeders[f];
                if (feeder.Kind != at) continue;
                var line = Array.IndexOf(lines, section.Text(feeder.ConsumerOffset, feeder.ConsumerLength) + "." + section.Text(feeder.MethodOffset, feeder.MethodLength) + ":" + feeder.Trigger);
                if (line < 0) throw new InvalidOperationException($"Kind '{code.Id}' is fed by '{section.Text(feeder.ConsumerOffset, feeder.ConsumerLength)}' in the loaded library, which {typeof(TRow).Name} was not compiled with; rebake the library with tl, or reference the assembly that feeds it.");
                Plan.Routes[f] = kind << 16 | line;
            }
        }
    }

    struct Build : IOnDemandVisitor
    {
        public Plan<TRow> Plan;

        void IOnDemandVisitor.Visit<TKind, TValue, TDelta, TSum>(int kind, ulong columns, TKind code)
        {
            var plan = Plan.Kinds + kind;
            if (plan->Section < 0) return;
            plan->Folds = (code.Traits & Folds) != 0;
            plan->Marks = (code.Traits & Marks) != 0;
            new Maker<TRow, TKind, TValue, TDelta, TSum>(Plan, plan, kind, code).Make();
        }
    }
}

internal sealed unsafe class Maker<TRow, TKind, TValue, TDelta, TSum>(Plan<TRow> all, KindPlan* plan, int kind, TKind code)
    where TRow : unmanaged, IOnDemandRow where TKind : struct, IOnDemandKind<TValue, TDelta, TSum> where TValue : unmanaged where TDelta : unmanaged where TSum : unmanaged
{
    readonly List<TValue> _values = new();
    readonly List<LastRun> _runs = new();
    readonly List<(int Row, int First, int End)> _rows = new();
    readonly int _lines = all.Motion.Timelines;
    int _row, _at;

    internal void Make()
    {
        try
        {
            Record();
            if (plan->Marks && _values.Count != 0) plan->Sample = all.Own(_values.GetRange(0, 1));
            Store();
            plan->Folds |= plan->Rough;
            if (plan->Folds) Rank();
        }
        catch (Exception e)
        {
            throw new InvalidOperationException($"Kind '{code.Id}' can't be worked out at tick {_at} of timeline {_row % _lines + 1}: {e.Message} Fix what that clip feeds it, or play the timeline on a PlaybackTable.", e);
        }
    }

    void Locate(int row, int start) => (_row, _at) = (row, row < _lines ? start : all.Motion.FactsOf(row).Duration - 1 - start);

    void Record()
    {
        var section = all.Rules.Sec;
        var bit = 1ul << plan->Section;
        var mine = new List<(int Window, int Feeder, LibraryWindow Range)>();
        var before = 0;
        for (var row = 0; row < 2 * _lines; row++)
        {
            var t = row % _lines;
            var back = row != t;
            var kinds = section.Timelines + t;
            var duration = (int)all.Rules.Timelines[t].Duration;
            if ((kinds->KindMask & bit) == 0 || duration == 0) continue;
            mine.Clear();
            var windows = section.Windows(kinds);
            for (var k = all.Rules.PairStart[t]; k < all.Rules.PairStart[t + 1]; k++)
            {
                var route = all.Routes[all.Rules.Pairs[k] & 0xffff];
                if (route >= 0 && route >> 16 == kind && section.Feeders[all.Rules.Pairs[k] & 0xffff].Trigger == 0) mine.Add(((int)(all.Rules.Pairs[k] >> 16), route & 0xffff, windows[all.Rules.Pairs[k] >> 16]));
            }
            var events = section.Events(kinds);
            var quiet = -1;
            _runs.Add(new() { Start = before });
            before = duration;
            var first = _runs.Count;
            for (var at = 0; at < duration; at++)
            {
                Locate(row, at);
                var tick = (ushort)_at;
                var stage = LibraryViewReader.StageAt(all.Rules.Timelines + t, tick);
                var run = new LastRun { Start = at, Values = _values.Count };
                foreach (var (window, feeder, range) in mine)
                    if (tick >= range.Start && tick < range.End && all.Evaluate<TKind, TValue, TDelta, TSum>(code, t, window, feeder, tick, back, FrameFlags.None, out var value, stage))
                    {
                        _values.Add(value);
                        run.Spans++;
                    }
                for (var n = section.EventStart(kinds, tick, back ? 1 : 0); n < section.EventEnd(kinds, tick, back ? 1 : 0); n++)
                {
                    var route = all.Routes[events[n].Feeder];
                    if (events[n].Op < (byte)KindEventOp.PulseStart || route < 0 || route >> 16 != kind) continue;
                    if (!all.Evaluate<TKind, TValue, TDelta, TSum>(code, t, events[n].Window, route & 0xffff, tick, back, FrameFlags.None, out var value, stage)) continue;
                    _values.Add(value);
                    run.Pulses++;
                }
                if (at != 0 && run.Pulses == 0 && Same(_runs[^1], run))
                {
                    _values.RemoveRange(run.Values, run.Spans);
                    if (run.Spans != 0) quiet = at;
                    continue;
                }
                if (run.Spans + run.Pulses != 0) quiet = at;
                run.Quiet = run.Spans != 0 ? LastRun.Always : quiet;
                _runs.Add(run);
            }
            _rows.Add((row, first, _runs.Count));
        }
        _runs.Add(new() { Start = before });
    }

    bool Same(LastRun was, LastRun now)
    {
        if (was.Pulses != 0 || was.Spans != now.Spans) return false;
        for (var i = 0; i < now.Spans; i++)
        {
            TValue a = _values[was.Values + i], b = _values[now.Values + i];
            if (!Bits.Same(a, b)) return false;
        }
        return true;
    }

    void Store()
    {
        var each = (code.Traits & Each) != 0;
        var blocks = new List<Block>(new Block[2 * _lines]);
        var sums = all.Own<SumRun<TDelta, TSum>>(_runs.Count);
        foreach (var (row, first, end) in _rows)
        {
            var duration = all.Motion.FactsOf(row).Duration;
            var edges = new ulong[(duration + 63) >> 6];
            TSum prefix = default;
            for (var n = first; n < end; n++)
            {
                var run = _runs[n];
                Locate(row, run.Start);
                TSum tick = default;
                TValue total = default;
                for (var i = 0; i < run.Spans + run.Pulses; i++)
                {
                    if (i == 0 || each) total = _values[run.Values + i];
                    else code.Combine(ref total, _values[run.Values + i]);
                    if (!each && i + 1 < run.Spans + run.Pulses) continue;
                    code.Delta(in total, out var delta);
                    code.Add(ref tick, in delta, 1);
                }
                var slope = code.Total(in tick);
                code.Add(ref prefix, in tick, 1);
                sums[n] = new() { Start = run.Start, Slope = slope, Prefix = prefix };
                plan->Rough |= code.Rough(in prefix);
                code.Add(ref prefix, in slope, (n + 1 < end ? _runs[n + 1].Start : duration) - 1 - run.Start);
                plan->Rough |= code.Rough(in prefix);
                edges[run.Start >> 6] |= 1ul << run.Start;
            }
            var front = first - 1;
            sums[front].Prefix = prefix;
            blocks[row] = new() { Edges = edges[0], First = front, More = blocks.Count - row - 1 };
            front += Pop(edges[0]);
            for (var word = 1; word < edges.Length; word++)
            {
                blocks.Add(new() { Edges = edges[word], First = front });
                front += Pop(edges[word]);
            }
        }
        plan->Blocks = all.Own(blocks);
        plan->Lasts = all.Own(_runs);
        plan->Values = all.Own(_values);
        plan->Items = sums;
    }

    void Rank()
    {
        plan->Memo = all.MemoBytes;
        all.MemoBytes += (plan->Turns + 1) * Memo<TSum>.Bytes - 8;
        if ((code.Traits & Each) != 0) return;
        var seen = new Dictionary<string, int>();
        var values = new List<TValue>();
        var at = new int[2 * _runs.Count];
        Array.Fill(at, -1);
        var spans = all.Own<TDelta>(_runs.Count);
        var pulses = all.Own<TDelta>(_runs.Count);
        var pulsed = false;
        foreach (var (row, from, end) in _rows)
            for (var i = 2 * from; i < 2 * end; i++)
            {
                var run = _runs[i >> 1];
                Locate(row, run.Start);
                var first = run.Values + (i & 1) * run.Spans;
                var count = (i & 1) == 0 ? run.Spans : run.Pulses;
                if (count == 0) continue;
                pulsed |= (i & 1) != 0;
                var total = _values[first];
                for (var n = 1; n < count; n++) code.Combine(ref total, _values[first + n]);
                code.Delta(in total, out ((i & 1) == 0 ? spans : pulses)[i >> 1]);
                at[i] = Known(total);
                for (var n = 0; count > 1 && n < count; n++) Known(_values[first + n]);
            }
        int Known(TValue value)
        {
            var key = Convert.ToBase64String(new ReadOnlySpan<byte>(&value, sizeof(TValue)));
            if (seen.TryGetValue(key, out var known)) return known;
            seen[key] = values.Count;
            values.Add(value);
            return values.Count - 1;
        }
        if (values.Count > 512 || !Orders(values, out var level, out var levels, out plan->FirstWins) || levels > 32) return;
        plan->SpanDeltas = spans;
        plan->PulseDeltas = pulses;
        plan->Pulsed = pulsed;
        plan->Levels = pulsed ? 2 * levels : levels;
        plan->Tracks = all.Own<Track>(2L * _lines);
        var size = 0;
        for (var row = 0; row < 2 * _lines; row++)
        {
            if (!plan->Has(row)) continue;
            plan->Tracks[row] = new() { At = size, Words = (all.Motion.Facts[row % _lines].Duration + 64 >> 6) + 2 };
            size += plan->Tracks[row].Words * plan->Levels;
        }
        plan->Bits = all.Own<ulong>(size);
        for (var row = 0; row < 2 * _lines; row++)
        {
            var facts = all.Motion.Facts[row % _lines];
            if (!plan->Has(row)) continue;
            for (var position = 0; position < (facts.Loop != 0 ? facts.Duration + 64 : facts.Duration); position++)
            {
                var run = plan->Find(row, position % facts.Duration);
                for (var kind = 0; kind < 2; kind++)
                {
                    var value = at[2 * run + kind];
                    if (value < 0) continue;
                    var place = pulsed ? 2 * level[value] + (plan->FirstWins ? 1 - kind : kind) : level[value];
                    plan->Bits[plan->Tracks[row].At + place * plan->Tracks[row].Words + (position >> 6)] |= 1ul << position;
                }
            }
        }
    }

    bool Orders(List<TValue> values, out int[] level, out int levels, out bool firstWins)
    {
        var count = values.Count;
        level = new int[count];
        levels = 0;
        firstWins = false;
        var next = new bool[count, count];
        for (var a = 0; a < count; a++)
            for (var b = 0; b < count; b++)
            {
                TValue left = values[a], right = values[b], total = left;
                code.Combine(ref total, in right);
                next[a, b] = Bits.Same(total, right);
                if (!next[a, b] && !Bits.Same(total, left)) return false;
            }
        var beats = new int[count];
        int later = 0, earlier = 0;
        for (var a = 0; a < count; a++)
            for (var b = 0; b < count; b++)
            {
                if (a == b) continue;
                if (next[b, a] && !next[a, b]) beats[a]++;
                if (next[a, b] && next[b, a]) later++;
                if (!next[a, b] && !next[b, a]) earlier++;
            }
        firstWins = earlier != 0;
        if (later != 0 && earlier != 0) return false;
        for (var a = 0; a < count; a++)
            for (var b = 0; b < count; b++)
                if (a != b && beats[a] > beats[b] != (next[b, a] && !next[a, b])) return false;
        var order = new SortedSet<int>(beats).ToList();
        for (var a = 0; a < count; a++) level[a] = order.IndexOf(beats[a]);
        levels = order.Count;
        return true;
    }
}
