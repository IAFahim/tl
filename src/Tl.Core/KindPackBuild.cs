using static Tl.KindStore;

namespace Tl;

internal sealed unsafe partial class KindPackBuild(KindTables tables, KindScore score, KindLanes* lanes, KindValues* spans, KindPulseValues* table, KindPulseValues* sides, uint* meta, bool mixed)
{
    const int Widest = 8;

    sealed class Plan(int kind, int[] codes, int bits, PackTop? top, ushort rank)
    {
        internal readonly int Kind = kind, Bits = bits;
        internal readonly int[] Codes = codes;
        internal readonly PackTop? Top = top;
        internal readonly ushort Rank = rank;
        internal int Field = -1, Index, Side = -1;
        internal ushort Ref;
        internal int At, Word;
    }

    readonly List<Plan> _plans = new();
    readonly List<PackField> _fields = new();
    readonly List<float[]> _floats = new();
    readonly List<PackWord> _words = new();
    int[] _at = [];
    int _half;
    ulong _kinds, _pulseKinds;
    bool[] _fits = [];

    internal KindPack* Build(ulong kinds, int limit)
    {
        for (var k = _kinds = kinds; k != 0; k &= k - 1)
            if (!lanes[Tz(k)].Fits) _listed |= k & (0ul - k);
        while (true)
        {
            _plans.Clear();
            _lists.Clear();
            Drop();
            _words.Clear();
            Admit();
            if (_half == 0) return null;
            var failed = 0ul;
            for (var k = _kinds; k != 0; k &= k - 1)
                if (!Encode(Tz(k), (_listed & k & (0ul - k)) != 0)) failed |= k & (0ul - k);
            for (var e = 0; failed == 0 && e < EarCount; e++) Ear(e);
            if (failed == 0 && Place()) return Fill(limit);
            if (failed == 0 && EarCount != 0)
            {
                EarCount = 0;
                continue;
            }
            if (failed == 0) failed = 1ul << 63 - Leading((_kinds & ~_listed) != 0 ? _kinds & ~_listed : _kinds);
            _kinds &= ~(failed & _listed);
            _listed |= failed;
        }
    }

    static int Leading(ulong value)
    {
        var n = 0;
        while ((value >> 63) == 0) { value <<= 1; n++; }
        return n;
    }

    void Drop()
    {
        foreach (var field in _fields) NativeMemory.AlignedFree(field.Table);
        _fields.Clear();
        _floats.Clear();
    }

    void Admit()
    {
        _pulseKinds = 0;
        for (var k = _kinds; k != 0; k &= k - 1)
            if (Side(Tz(k))) _pulseKinds |= k & (0ul - k);
        _at = new int[tables.TimelineCount];
        _fits = new bool[tables.TimelineCount];
        _half = 0;
        for (var t = 0; t < tables.TimelineCount; t++)
        {
            var fits = _fits[t] = meta[t] != 0 && tables.Timelines[t].Duration is > 0 and < ushort.MaxValue;
            _at[t] = _half;
            if (fits) _half = checked(_half + (int)tables.Timelines[t].Duration);
        }
    }

    static int Row(int half, int at, int duration, int tick, int d) => d * half + at + (d == 0 ? tick : duration - 1 - tick);

    bool Encode(int kind, bool listed)
        => (listed ? lanes[kind].Pulses || lanes[kind].Alone || List(kind, 0) : Encode(kind)) && ((!listed && lanes[kind].Pulses) || !Side(kind) || List(kind, 1)) && Cue(kind);

    bool Cue(int kind)
    {
        if ((Bound >> kind & 1) != 0 && !lanes[kind].Pulses && !lanes[kind].Alone) List(kind, 2);
        return true;
    }

    bool Encode(int kind)
    {
        ref var l = ref lanes[kind];
        var has = new bool[2 * _half];
        var values = new byte[(long)2 * _half * l.Bytes];
        var many = false;
        fixed (byte* to = values)
            for (var t = 0; t < tables.TimelineCount; t++)
            {
                if (!_fits[t]) continue;
                var duration = (int)tables.Timelines[t].Duration;
                for (var tick = 0; tick < duration; tick++)
                    for (var d = 0; d < 2; d++)
                    {
                        var row = Row(_half, _at[t], duration, tick, d);
                        var into = to + (long)row * l.Bytes;
                        if (!l.Pulses)
                        {
                            var v = spans + kind;
                            var head = v->HeadOf((ushort)(t + 1), (ushort)tick);
                            if (head == null || (*head >> (v->Shift + 1 + d) & 1) == 0) continue;
                            Buffer.MemoryCopy((byte*)head + (d == 0 ? v->Front : v->Back), into, l.Bytes, l.Bytes);
                            has[row] = true;
                            continue;
                        }
                        var cell = tables.PulseCell(t, tick, d);
                        if (cell < 0) continue;
                        var p = table + kind;
                        for (var i = p->Start[cell]; i < p->Start[cell + 1]; i++)
                        {
                            var next = p->Data + (nint)i * p->Stride;
                            many |= has[row];
                            if (has[row]) l.Join(into, next);
                            else Buffer.MemoryCopy(next, into, l.Bytes, l.Bytes);
                            has[row] = true;
                        }
                    }
            }
        fixed (byte* at = values)
            return l.Combine switch
            {
                1 => Sums(kind, ref l, has, at, many),
                5 => Picks(kind, ref l, has, at),
                4 => Bits(kind, ref l, has, at),
                _ => Ranks(kind, ref l, has, at),
            };
    }

    static int Width(long value)
    {
        var bits = 0;
        while (value != 0) { value >>= 1; bits++; }
        return bits;
    }

    bool Sums(int kind, ref KindLanes l, bool[] has, byte* values, bool many)
    {
        var first = _plans.Count;
        var floats = false;
        for (var i = 0; i < l.Count; i++)
        {
            int type = l.List.Type[i], at = l.List.At[i], shift = 0;
            var field = new PackField { Op = PackOp.Int, At = at, Size = KindLanes.SizeOf(type) };
            var whole = type != KindLanes.Float;
            var codes = new long[has.Length];
            if (!whole)
            {
                whole = Whole(l, has, values, at, codes, out shift);
                if (whole) field.Scale = 1f / (1 << shift);
                else field.Op = PackOp.Float;
            }
            else
                for (var r = 0; r < has.Length; r++)
                    if (has[r]) codes[r] = KindLanes.Read(values + (long)r * l.Bytes + at, type);
            if (!whole)
            {
                if (many || !l.Pulses && spans[kind].Mixed || _floats.Count == Widest) return false;
                floats = true;
                field.Lane = _floats.Count;
                var column = new float[has.Length];
                for (var r = 0; r < has.Length; r++) column[r] = has[r] ? *(float*)(values + (long)r * l.Bytes + at) : -0f;
                _floats.Add(column);
                _fields.Add(field);
                _plans.Add(new Plan(kind, [], 0, null, 0) { Field = _fields.Count - 1, Index = -1 });
                continue;
            }
            field.Flip = !mixed && Parts(codes, true) < Parts(codes, false);
            for (var r = _half; field.Flip && r < codes.Length; r++) codes[r] = -codes[r];
            _fields.Add(field);
            var part = 0;
            for (var sign = 0; sign < 2; sign++)
            {
                var most = 0L;
                foreach (var code in codes) most = Math.Max(most, sign == 0 ? code : -code);
                for (var bit = 0; most >> bit != 0; bit += 8)
                {
                    var chunk = new int[has.Length];
                    for (var r = 0; r < chunk.Length; r++) chunk[r] = (int)(Math.Max(0, sign == 0 ? codes[r] : -codes[r]) >> bit & 255);
                    if (part == PackField.Refs || _plans.Count - first >= PackKind.Refs - 1) return false;
                    var top = _fields[^1];
                    top.Up[part] = (byte)bit;
                    if (sign != 0) top.Minus |= 1u << part;
                    top.Count = part + 1;
                    top.Mask = ushort.MaxValue;
                    _fields[^1] = top;
                    _plans.Add(new Plan(kind, chunk, Math.Min(8, Width(most >> bit)), null, 0) { Field = _fields.Count - 1, Index = part++ });
                }
            }
            if (part == 0) _plans.Add(new Plan(kind, [], 0, null, 0) { Field = _fields.Count - 1, Index = -1 });
        }
        var mark = new int[has.Length];
        var any = false;
        for (var r = 0; r < has.Length; r++)
        {
            if (!has[r]) continue;
            var seen = false;
            for (var p = first; !floats && !seen && p < _plans.Count; p++) seen = _plans[p].Codes.Length != 0 && _plans[p].Codes[r] != 0;
            if (seen || l.Linear && !floats) continue;
            mark[r] = 1;
            any = true;
        }
        if (any) _plans.Add(new Plan(kind, mark, 1, null, 0));
        return true;
    }

    int Parts(long[] codes, bool flip)
    {
        long low = 0, high = 0;
        for (var r = 0; r < codes.Length; r++)
        {
            var code = flip && r >= _half ? -codes[r] : codes[r];
            low = Math.Max(low, -code);
            high = Math.Max(high, code);
        }
        return (Width(low) + 7) / 8 + (Width(high) + 7) / 8;
    }

    static bool Whole(in KindLanes l, bool[] has, byte* values, int at, long[] codes, out int shift)
    {
        shift = 0;
        for (var r = 0; r < has.Length; r++)
        {
            if (!has[r]) continue;
            var value = *(float*)(values + (long)r * l.Bytes + at);
            if (float.IsNaN(value) || float.IsInfinity(value) || value == 0 && 1 / value < 0) return false;
            while (shift < 16 && value * (1 << shift) != (float)Math.Truncate(value * (1 << shift))) shift++;
            if (shift == 16) return false;
        }
        for (var r = 0; r < has.Length; r++)
        {
            if (!has[r]) continue;
            var value = *(float*)(values + (long)r * l.Bytes + at) * (1 << shift);
            if (Math.Abs(value) > ushort.MaxValue) return false;
            codes[r] = (long)value;
        }
        return true;
    }

    static PackField Table(int at, int size, int entries, byte[] data)
    {
        var table = Zeroed<byte>(Math.Max(1, data.Length));
        data.CopyTo(new Span<byte>(table, data.Length));
        return new PackField { Op = PackOp.Table, At = at, Size = size, Count = 1, Table = table, Back = data.Length > entries * size ? entries * size : 0 };
    }

    void Top(int kind, int[] codes, int bits, PackTop top, int free, PackField field)
    {
        _fields.Add(field);
        _plans.Add(new Plan(kind, codes, bits, top, (ushort)(0xFFFF << 16 - bits + free)) { Field = _fields.Count - 1 });
    }

    sealed class Ranking
    {
        internal readonly Dictionary<string, (long Priority, int Id)> Ids = new(StringComparer.Ordinal);
        internal readonly SortedDictionary<long, int> Counts = new();
        internal readonly Dictionary<long, int> Order = new();
        internal int Most = 1;

        internal void Add(string name, long priority, int code)
        {
            if (Ids.ContainsKey(name)) return;
            Counts.TryGetValue(priority, out var count);
            if (code < 0) code = count;
            Ids.Add(name, (priority, code));
            Counts[priority] = count + 1;
            Most = Math.Max(Most, code + 1);
        }

        internal void Rank(bool descending)
        {
            foreach (var priority in Counts.Keys) Order.Add(priority, descending ? Counts.Count - Order.Count : Order.Count + 1);
        }
    }

    bool Ranks(int kind, bool[] has, byte* values, int stride, int at, int size, bool descending, Func<IntPtr, (string, long)> read, long[]? direct = null, PackField to = default)
    {
        var sides = mixed ? 1 : 2;
        var ranks = new Ranking[sides];
        int ids = 1, orders = 0;
        for (var side = 0; side < sides; side++)
        {
            var ranking = ranks[side] = new Ranking();
            for (var r = side * _half; r < (mixed ? has.Length : (side + 1) * _half); r++)
            {
                if (!has[r]) continue;
                var (name, priority) = read((IntPtr)(values + (long)r * stride));
                ranking.Add(name, priority, direct == null ? -1 : (int)direct[r]);
            }
            ranking.Rank(descending);
            ids = Math.Max(ids, ranking.Most);
            orders = Math.Max(orders, ranking.Counts.Count);
        }
        int free = Width(ids - 1), bits = Width(orders) + free, entries = 1 << bits;
        if (bits > 15) return false;
        if (orders == 0) return true;
        var codes = new int[has.Length];
        var data = new byte[sides * entries * size];
        for (var r = 0; r < has.Length; r++)
        {
            if (!has[r]) continue;
            var value = values + (long)r * stride;
            var side = mixed || r < _half ? 0 : 1;
            var (priority, id) = ranks[side].Ids[read((IntPtr)value).Item1];
            codes[r] = ranks[side].Order[priority] << free | id;
            new ReadOnlySpan<byte>(value + at, size).CopyTo(data.AsSpan((side * entries + codes[r]) * size));
        }
        var field = Table(at, size, entries, data);
        if (direct != null) (field.Direct, field.Scale, field.Flip, field.Mask) = (to.At, to.Scale, to.Flip, (uint)((1 << free) - 1));
        Top(kind, codes, bits, free == 0 ? PackTop.Most : PackTop.Last, free, field);
        return true;
    }

    bool Picks(int kind, ref KindLanes l, bool[] has, byte* values)
    {
        var at = new int[l.Count];
        var type = new int[l.Count];
        for (var i = 0; i < l.Count; i++) (at[i], type[i]) = (l.List.At[i], l.List.Type[i]);
        var name = new char[2 * l.Bytes];
        var direct = new long[has.Length];
        var to = new PackField();
        var only = Array.IndexOf(type, KindLanes.Float);
        if (only < 0 || Array.FindIndex(at, x => x != at[0] && x != at[only]) >= 0 || !Whole(l, has, values, at[only], direct, out var shift)) direct = null;
        else (to.At, to.Scale) = (at[only], 1f / (1 << shift));
        to.Flip = direct != null && !mixed && Array.Exists(direct, static x => x < 0);
        for (var r = 0; direct != null && r < has.Length; r++)
            if ((direct[r] = to.Flip && r >= _half ? -direct[r] : direct[r]) is < 0 or > 255) direct = null;
        return Ranks(kind, has, values, l.Bytes, 0, l.Bytes, false, value =>
        {
            var n = 0;
            for (var i = 1; i < at.Length; i++)
                for (var b = 0; b < KindLanes.SizeOf(type[i]); b++) name[n++] = (char)((byte*)value)[at[i] + b];
            return (new string(name, 0, n), KindLanes.Read((byte*)value + at[0], type[0]));
        }, direct, to);
    }

    bool Ranks(int kind, ref KindLanes l, bool[] has, byte* values)
    {
        for (var i = 0; i < l.Count; i++)
        {
            int at = l.List.At[i], type = l.List.Type[i];
            if (!Ranks(kind, has, values, l.Bytes, at, KindLanes.SizeOf(type), l.Combine == 3, value =>
            {
                var read = KindLanes.Read((byte*)value + at, type);
                return (read.ToString(System.Globalization.CultureInfo.InvariantCulture), read);
            })) return false;
        }
        return true;
    }

    bool Bits(int kind, ref KindLanes l, bool[] has, byte* values)
    {
        var used = new List<(int At, int Mask)>();
        for (var b = 0; b < l.Bytes; b++)
            for (var m = 1; m < 256; m <<= 1)
                for (var r = 0; r < has.Length; r++)
                {
                    if (!has[r] || (values[(long)r * l.Bytes + b] & m) == 0) continue;
                    if (Covers(in l, b)) used.Add((b, m));
                    break;
                }
        if (used.Count > 12) return false;
        var any = false;
        for (var r = 0; r < has.Length && !any; r++) any = has[r];
        if (!any) return true;
        var bits = Math.Max(1, used.Count);
        var data = new byte[(1 << bits) * l.Bytes];
        for (var code = 0; code < 1 << used.Count; code++)
            for (var i = 0; i < used.Count; i++)
                if ((code >> i & 1) != 0) data[code * l.Bytes + used[i].At] |= (byte)used[i].Mask;
        var codes = new int[has.Length];
        var mark = new int[has.Length];
        for (var r = 0; r < has.Length; r++)
        {
            if (!has[r]) continue;
            for (var i = 0; i < used.Count; i++)
                if ((values[(long)r * l.Bytes + used[i].At] & used[i].Mask) != 0) codes[r] |= 1 << i;
            if (codes[r] == 0) mark[r] = 1;
        }
        Top(kind, codes, bits, PackTop.Any, 0, Table(0, l.Bytes, 1 << bits, data));
        if (Array.IndexOf(mark, 1) >= 0) _plans.Add(new Plan(kind, mark, 1, null, 0));
        return true;
    }

    static bool Covers(in KindLanes l, int at)
    {
        for (var i = 0; i < l.Count; i++)
            if (at >= l.List.At[i] && at < l.List.At[i] + KindLanes.SizeOf(l.List.Type[i])) return true;
        return false;
    }

    bool Place()
    {
        foreach (var plan in _plans)
        {
            if (plan.Top == null) continue;
            plan.Word = _words.Count;
            plan.At = 16 - plan.Bits;
            plan.Ref = (ushort)(plan.Word * 256 + 192);
            _words.Add(new PackWord { Key = (byte)plan.At, Top = plan.Top.Value, Rank = plan.Rank });
        }
        foreach (var plan in _plans.Where(static p => p.Top == null && p.Codes.Length != 0).OrderByDescending(static p => p.Bits))
        {
            var w = _words.FindIndex(word => word.Slots < 3 && word.Bits + plan.Bits <= word.Key);
            if (w < 0)
            {
                w = _words.Count;
                _words.Add(new PackWord { Key = 15 });
            }
            var word = _words[w];
            plan.Word = w;
            plan.At = word.Bits;
            plan.Ref = (ushort)(w * 256 + word.Slots * 64);
            if (word.Slots == 1) word.Second = word.Bits;
            if (word.Slots == 2) word.Third = word.Bits;
            word.Slots++;
            word.Bits += (byte)plan.Bits;
            if (word.Slots < 2) word.Second = word.Bits;
            if (word.Slots < 3) word.Third = word.Bits;
            word.Sums = (ushort)((1 << word.Bits) - 1);
            _words[w] = word;
        }
        return _words.Count <= Widest;
    }

    KindPack* Fill(int limit)
    {
        var count = tables.TimelineCount;
        var p = Zeroed<KindPack>(1);
        p->Timelines = count;
        p->Words = _words.Count;
        p->Floats = _floats.Count;
        p->Record = p->Words * 512 + p->Floats * 256;
        p->Kinds = _kinds;
        p->Listed = _listed & _kinds;
        p->Mixed = mixed;
        p->Pulses = _pulseKinds;
        p->First = Zeroed<int>(2 * count);
        p->Now = Zeroed<int>(count);
        p->Duration = Zeroed<int>(count);
        p->Span = Zeroed<int>(2 * count);
        p->Used = Zeroed<byte>(3 * count);
        p->CalmAt = Zeroed<int>(2 * count);
        p->Calm = Zeroed<ushort>(2 * _half);
        p->Cells = KindPack.Empty + 1;
        p->SpanCells = 2 * KindPack.Ahead;
        for (var v = 0; v < 2 * count; v++)
        {
            int t = v % count, h = v / count;
            if (!_fits[t]) continue;
            var duration = p->Duration[t] = (int)tables.Timelines[t].Duration;
            if (mixed || h == 0)
            {
                p->First[v] = p->Cells;
                p->Cells += duration;
            }
            p->Span[v] = p->SpanCells;
            p->SpanCells += duration + KindPack.Ahead;
            p->CalmAt[v] = h * _half + _at[t];
            Settle(p->Calm + p->CalmAt[v], t, duration, h);
        }
        p->Wide = p->Cells > limit;
        p->SpanCells = p->SpanCells + 63 & ~63;
        var cells = p->Cells;
        p->Cells = p->Cells + 63 & ~63;
        p->Spans = Zeroed<ushort>(Math.Max(1, p->Words * p->SpanCells));
        p->Frame = Zeroed<ushort>(p->Words * p->Cells + 2 * KindPack.Pad);
        p->Where = Zeroed<int>(cells + KindPack.Pad);
        p->Word = Zeroed<PackWord>(Math.Max(1, p->Words));
        for (var w = 0; w < p->Words; w++) p->Word[w] = _words[w];
        if (p->Floats != 0)
        {
            p->Lifts = Zeroed<float>(p->Floats * p->SpanCells);
            p->Rise = Zeroed<float>(p->Floats * p->Cells + KindPack.Pad);
            new Span<float>(p->Lifts, p->Floats * p->SpanCells).Fill(-0f);
            new Span<float>(p->Rise, p->Floats * p->Cells).Fill(-0f);
        }
        p->Bytes = 2L * p->Words * (p->SpanCells + p->Cells) + 4L * p->Floats * (p->SpanCells + p->Cells) + 4L * cells + 6L * _half + 27L * count;
        Lists(p);
        Edges(p);
        for (var v = 0; v < 2 * count; v++)
        {
            int t = v % count, h = v / count, duration = p->Duration[t];
            if (duration == 0) continue;
            var loops = (meta[t] & 0x8000_0000u) != 0;
            for (var i = 0; i < duration + KindPack.Ahead; i++)
            {
                if (i >= duration && !loops) break;
                var row = h * _half + _at[t] + i % duration;
                var to = p->Span[v] + i;
                foreach (var plan in _plans)
                    if (plan.Codes.Length != 0) p->Spans[plan.Word * p->SpanCells + to] |= (ushort)(plan.Codes[row] << plan.At);
                for (var f = 0; f < p->Floats; f++) p->Lifts[f * p->SpanCells + to] = _floats[f][row];
                foreach (var list in _lists) p->Lists[list.To].At[to] = list.At[row];
            }
        }
        Bind(p);
        BindEars(p);
        return p;
    }

    void Bind(KindPack* p)
    {
        p->Kind = Zeroed<PackKind>(64);
        p->Fields = Zeroed<PackField>(Math.Max(1, _fields.Count));
        var at = 0;
        for (var kinds = _kinds; kinds != 0; kinds &= kinds - 1)
        {
            var k = Tz(kinds);
            var kind = p->Kind + k;
            kind->First = at;
            kind->Bytes = lanes[k].Bytes;
            var last = -1;
            foreach (var plan in _plans)
            {
                if (plan.Kind != k) continue;
                if (plan.Side >= 0)
                {
                    kind->Side[plan.Side] = (ushort)(plan.Ref + 1);
                    kind->Lanes |= 1ul << plan.Ref / 64;
                    continue;
                }
                if (plan.Codes.Length != 0 && (plan.Top == null || kind->Marks == 0)) kind->Mark[kind->Marks++] = plan.Ref;
                if (plan.Field < 0) continue;
                if (plan.Field != last)
                {
                    last = plan.Field;
                    p->Fields[at++] = _fields[last];
                    kind->Count++;
                }
                if (plan.Index >= 0) p->Fields[at - 1].Ref[plan.Index] = plan.Ref;
            }
            for (var i = 0; i < kind->Marks; i++) kind->Lanes |= 1ul << kind->Mark[i] / 64;
            for (var i = kind->First; i < at; i++)
                if (p->Fields[i].Op == PackOp.Float) kind->Lanes |= 3ul << 4 * p->Words + 2 * p->Fields[i].Lane;
                else for (var r = 0; r < p->Fields[i].Count; r++) kind->Lanes |= 1ul << p->Fields[i].Ref[r] / 64;
        }
        _fields.Clear();
    }

    void Settle(ushort* calm, int timeline, int duration, int d)
    {
        var loops = (meta[timeline] & 0x8000_0000u) != 0;
        bool Hard(int i)
        {
            var cell = tables.PulseCell(timeline, d == 0 ? i : duration - 1 - i, d);
            return cell >= 0 && (tables.PulseMasks[cell] & ~_pulseKinds) != 0;
        }
        for (var pass = 0; pass < 2; pass++)
            for (var i = duration - 1; i >= 0; i--)
            {
                var next = i + 1 == duration ? 0 : i + 1;
                if (next == 0 && !loops || Hard(next)) calm[i] = 1;
                else if (next == 0 && pass == 0) calm[i] = ushort.MaxValue;
                else calm[i] = (ushort)Math.Min(ushort.MaxValue, calm[next] == ushort.MaxValue ? ushort.MaxValue : calm[next] + 1);
            }
    }
}
