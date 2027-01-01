using static Tl.KindStore;
using static System.Math;
using static Tl.KindLanes;

namespace Tl;

internal unsafe struct PackBag<T> where T : unmanaged
{
    internal T* Items;
    internal int Count;
    int _room;

    internal readonly ref T this[int i] => ref Items[i];

    internal ref T Add(T item)
    {
        Reserve(ref Items, ref _room, Count + 1, Count, 16);
        Items[Count] = item;
        return ref Items[Count++];
    }

    internal void Free()
    {
        NativeMemory.AlignedFree(Items);
        this = default;
    }
}

internal unsafe partial struct KindPackBuild(KindTables tables, KindScore score, KindLanes* lanes, KindValues* spans, KindPulseValues* table, KindPulseValues* sides, uint* meta, bool mixed)
{
    const int Widest = 8, Distinct = 1 << 15;

    struct Plan
    {
        internal int* Codes;
        internal int Kind, Bits, Field, Index, Side, At, Word, Runs, Next;
        internal PackTop Top;
        internal bool Tops, Marks;
        internal ushort Rank, Ref;
    }

    struct Ranked
    {
        internal long Priority;
        internal byte* Value;
        internal int Seen, Id, Order;
    }

    PackBag<Plan> _plans;
    PackBag<PackField> _fields;
    PackBag<nint> _floats, _starts;
    PackBag<PackWord> _words;
    PackBag<Ranked> _ranked;
    PackBag<Listing> _lists;
    Kept* _kept;
    int* _at, _slots;
    bool* _fits, _has;
    int _half, _known, _last, _room, _widest, _runs, _mid;
    byte* _values;
    long* _codes;
    ulong _kinds, _pulseKinds, _listed;
    bool _cues;
    internal ulong* Ears;
    internal int EarCount;
    internal ushort*[] Routes = null!;
    internal ulong Bound;

    readonly int Rows => 2 * _half;

    internal KindPack* Build(ulong kinds, int limit)
    {
        for (var k = _kinds = kinds; k != 0; k &= k - 1)
            if (!lanes[Tz(k)].Fits) _listed |= k & (0ul - k);
        Admit();
        KindPack* built = null;
        if (_half != 0)
        {
            for (var k = kinds; k != 0; k &= k - 1) Take(Tz(k));
            for (var e = 0; e < EarCount; e++) Ear(e);
            while (!Place())
                if ((_kinds & ~_listed) != 0 || EarCount == 0) Give(Heaviest());
                else
                {
                    EarCount = 0;
                    Remove(-1);
                }
            built = Fill(limit);
        }
        Drop();
        return built;
    }

    void Take(int kind)
    {
        if (!Encode(kind, (_listed >> kind & 1) != 0)) Give(kind);
    }

    void Give(int kind)
    {
        Remove(kind);
        if ((_listed >> kind & 1) == 0)
        {
            _listed |= 1ul << kind;
            Take(kind);
            return;
        }
        _kinds &= ~(1ul << kind);
        _pulseKinds &= ~(1ul << kind);
    }

    void Remove(int kind)
    {
        int plans = 0, lists = 0;
        for (var i = 0; i < _plans.Count; i++)
        {
            var plan = _plans[i];
            if (plan.Kind != kind)
            {
                _plans[plans++] = plan;
                continue;
            }
            NativeMemory.AlignedFree(plan.Codes);
            if (plan.Field < 0) continue;
            ref var field = ref _fields[plan.Field];
            NativeMemory.AlignedFree(field.Table);
            field.Table = null;
            if (field.Op != PackOp.Float) continue;
            field.Op = PackOp.Int;
            NativeMemory.AlignedFree((void*)_floats[field.Lane]);
            for (var f = field.Lane + 1; f < _floats.Count; f++) _floats[f - 1] = _floats[f];
            _floats.Count--;
            for (var f = 0; f < _fields.Count; f++)
                if (_fields[f].Op == PackOp.Float && _fields[f].Lane > field.Lane) _fields[f].Lane--;
        }
        _plans.Count = plans;
        for (var i = 0; i < _lists.Count; i++)
            if (kind < 0 || _lists[i].To != KindStore.Listing(kind, 0) && _lists[i].To != KindStore.Listing(kind, 1) && _lists[i].To != KindStore.Listing(kind, 2)) _lists[lists++] = _lists[i];
            else Free4(_lists[i].At, _lists[i].Data);
        _lists.Count = lists;
    }

    void Drop()
    {
        for (var i = 0; i < _fields.Count; i++) NativeMemory.AlignedFree(_fields[i].Table);
        for (var i = 0; i < _plans.Count; i++) NativeMemory.AlignedFree(_plans[i].Codes);
        for (var i = 0; i < _floats.Count; i++) NativeMemory.AlignedFree((void*)_floats[i]);
        for (var i = 0; i < _starts.Count; i++) NativeMemory.AlignedFree((void*)_starts[i]);
        for (var i = 0; i < _lists.Count; i++) Free4(_lists[i].At, _lists[i].Data);
        Free4(_at, _fits, _has, _slots);
        Free4(_kept, _values, _codes);
        _plans.Free();
        _fields.Free();
        _floats.Free();
        _starts.Free();
        _words.Free();
        _ranked.Free();
        _lists.Free();
    }

    void Admit()
    {
        _pulseKinds = 0;
        for (var k = _kinds; k != 0; k &= k - 1)
            if (Side(Tz(k))) _pulseKinds |= k & (0ul - k);
        _at = Zeroed<int>(tables.TimelineCount);
        _fits = Zeroed<bool>(tables.TimelineCount);
        _half = 0;
        for (var t = 0; t < tables.TimelineCount; t++)
        {
            var fits = _fits[t] = meta[t] != 0 && tables.Timelines[t].Duration is > 0 and <= ushort.MaxValue;
            _at[t] = _half;
            if (fits) _half = checked(_half + (int)tables.Timelines[t].Duration);
        }
        _has = Zeroed<bool>(Rows);
    }

    readonly int Before(int timeline, int tick) => tick != 0 ? tick - 1 : (meta[timeline] & 0x8000_0000u) != 0 ? (int)tables.Timelines[timeline].Duration - 1 : -1;

    readonly bool Spans(int timeline, int tick, int kind)
        => tick >= 0 && score.CellOf((ushort)(timeline + 1), tick, kind) is >= 0 and var at && score.Start[at] != score.Start[at + 1];

    static int Row(int half, int at, int duration, int tick, int d) => d * half + at + (d == 0 ? tick : duration - 1 - tick);

    ref Plan Add(int kind, int* codes, int bits, int runs = -1) => ref _plans.Add(new Plan { Kind = kind, Codes = codes, Bits = bits, Field = -1, Side = -1, Runs = runs });

    bool Encode(int kind, bool listed)
        => (listed ? lanes[kind].Pulses || lanes[kind].Alone || List(kind, 0) : Encode(kind)) && ((!listed && lanes[kind].Pulses) || !Side(kind) || List(kind, 1)) && Cue(kind);

    bool Cue(int kind) => (Bound >> kind & 1) == 0 || lanes[kind].Pulses || lanes[kind].Alone || List(kind, 2);

    [MethodImpl(Optimized)]
    bool Encode(int kind)
    {
        ref var l = ref lanes[kind];
        if (_codes == null) _codes = (long*)NativeMemory.AlignedAlloc((nuint)Rows * 8, 64);
        if (l.Bytes > _widest)
        {
            NativeMemory.AlignedFree(_values);
            _values = (byte*)NativeMemory.AlignedAlloc((nuint)(Rows + 1) * (nuint)(_widest = l.Bytes), 64);
        }
        var starts = new PackBag<int>();
        var into = _values;
        var many = false;
        for (var i = 0; i < 2 * tables.TimelineCount; i++)
        {
            int t = i % tables.TimelineCount, d = i / tables.TimelineCount, duration = (int)tables.Timelines[t].Duration, first = starts.Count;
            if (!_fits[t]) continue;
            var v = spans + kind;
            var p = table + kind;
            var head = l.Pulses ? null : (byte*)v->HeadOf((ushort)(t + 1), 0);
            for (var at = 0; at < duration; at++)
            {
                var tick = d == 0 ? at : duration - 1 - at;
                if (d == 1 && l.Sets) tick = Before(t, tick);
                var has = false;
                if (l.Pulses)
                {
                    var cell = tables.PulseCell(t, tick, d);
                    for (var n = cell < 0 ? 0 : p->Start[cell]; cell >= 0 && n < p->Start[cell + 1]; n++)
                    {
                        many |= has;
                        if (has) l.Join(into, p->Data + (nint)n * p->Stride);
                        else CopyValue(into, p->Data + (nint)n * p->Stride, l.Bytes);
                        has = true;
                    }
                }
                else if (head != null && tick >= 0 && (*(uint*)(head + (nint)tick * v->Stride) >> (v->Shift + 1 + d) & 1) != 0)
                {
                    CopyValue(into, head + (nint)tick * v->Stride + (d == 0 ? v->Front : v->Back), l.Bytes);
                    has = true;
                }
                if (starts.Count > first && has == _has[starts.Count - 1] && (!has || Alike(into - l.Bytes, into, l.Bytes))) continue;
                _has[starts.Count] = has;
                starts.Add(d * _half + _at[t] + at);
                into += l.Bytes;
            }
            if (d == 0) _mid = starts.Count;
        }
        _runs = starts.Count;
        starts.Add(Rows);
        _starts.Add((nint)starts.Items);
        return l.Combine switch
        {
            1 => Sums(kind, ref l, _values, _codes, many),
            5 => Picks(kind, ref l, _values, _codes),
            4 => Bits(kind, ref l, _values),
            _ => Ranks(kind, ref l, _values),
        };
    }

    static bool Alike(byte* a, byte* b, int bytes)
        => bytes == 4 ? *(int*)a == *(int*)b : bytes == 8 ? *(long*)a == *(long*)b : new ReadOnlySpan<byte>(a, bytes).SequenceEqual(new ReadOnlySpan<byte>(b, bytes));

    static int Width(long value)
    {
        var bits = 0;
        while (value != 0) { value >>= 1; bits++; }
        return bits;
    }

    [MethodImpl(Optimized)]
    bool Sums(int kind, ref KindLanes l, byte* values, long* codes, bool many)
    {
        var first = _plans.Count;
        var floats = false;
        for (var i = 0; i < l.Count; i++)
        {
            int type = l.List.Type[i], at = l.List.At[i], shift = 0;
            var field = new PackField { Op = PackOp.Int, At = at, Size = SizeOf(type) };
            var whole = type != Float;
            Flood(codes, default, _runs);
            if (!whole)
            {
                whole = Whole(l, kind, many || !l.Pulses && spans[kind].Mixed, values, at, codes, out shift);
                if (whole) field.Scale = 1f / (1 << shift);
                else field.Op = PackOp.Float;
            }
            else
                for (var r = 0; r < _runs; r++)
                    if (_has[r]) codes[r] = Read(values + (long)r * l.Bytes + at, type);
            if (!whole)
            {
                if (many || !l.Pulses && spans[kind].Mixed || _floats.Count == Widest) return false;
                floats = true;
                field.Lane = _floats.Count;
                var column = Zeroed<float>(Rows);
                var starts = (int*)_starts[_starts.Count - 1];
                for (var r = 0; r < _runs; r++) Flood(column + starts[r], _has[r] ? *(float*)(values + (long)r * l.Bytes + at) : -0f, starts[r + 1] - starts[r]);
                _floats.Add((nint)column);
                _fields.Add(field);
                Blank(kind);
                continue;
            }
            field.Flip = !mixed && Parts(codes, true) < Parts(codes, false);
            for (var r = _mid; field.Flip && r < _runs; r++) codes[r] = -codes[r];
            _fields.Add(field);
            var part = 0;
            for (var sign = 0; sign < 2; sign++)
            {
                var most = 0L;
                for (var r = 0; r < _runs; r++) most = Max(most, sign == 0 ? codes[r] : -codes[r]);
                for (var bit = 0; most >> bit != 0; bit += 8)
                {
                    if (part == PackField.Refs || _plans.Count - first >= PackKind.Refs - 1) return false;
                    var chunk = Zeroed<int>(_runs);
                    for (var r = 0; r < _runs; r++) chunk[r] = (int)(Max(0, sign == 0 ? codes[r] : -codes[r]) >> bit & 255);
                    ref var top = ref _fields[_fields.Count - 1];
                    top.Up[part] = (byte)bit;
                    if (sign != 0) top.Minus |= 1u << part;
                    top.Count = part + 1;
                    top.Mask = ushort.MaxValue;
                    ref var plan = ref Add(kind, chunk, Min(8, Width(most >> bit)), _starts.Count - 1);
                    (plan.Field, plan.Index) = (_fields.Count - 1, part++);
                }
            }
            if (part == 0) Blank(kind);
        }
        int* mark = null;
        for (var r = 0; r < _runs; r++)
        {
            if (!_has[r]) continue;
            var seen = false;
            for (var p = first; !floats && !seen && p < _plans.Count; p++) seen = _plans[p].Codes != null && _plans[p].Codes[r] != 0;
            if (seen || l.Linear && !floats) continue;
            if (mark == null) mark = Zeroed<int>(_runs);
            mark[r] = 1;
        }
        if (mark != null) Add(kind, mark, 1, _starts.Count - 1).Marks = true;
        return true;
    }

    void Blank(int kind)
    {
        ref var plan = ref Add(kind, null, 0);
        (plan.Field, plan.Index) = (_fields.Count - 1, -1);
    }

    [MethodImpl(Optimized)]
    readonly int Parts(long* codes, bool flip)
    {
        long low = 0, high = 0;
        for (var r = 0; r < _runs; r++)
        {
            var code = flip && r >= _mid ? -codes[r] : codes[r];
            low = Max(low, -code);
            high = Max(high, code);
        }
        return (Width(low) + 7) / 8 + (Width(high) + 7) / 8;
    }

    [MethodImpl(Optimized)]
    readonly bool Whole(in KindLanes l, int kind, bool parted, byte* values, int at, long* codes, out int shift)
    {
        shift = 0;
        for (var r = 0; r < _runs; r++)
            if (_has[r] && !Fits(*(float*)(values + (long)r * l.Bytes + at), ref shift)) return false;
        for (var pass = 0; parted && pass < 2; pass++)
            if (!Apart(l, kind, at, pass == 1, ref shift)) return false;
        for (var r = 0; r < _runs; r++)
        {
            if (!_has[r]) continue;
            var value = *(float*)(values + (long)r * l.Bytes + at) * (1 << shift);
            if (Abs(value) > ushort.MaxValue) return false;
            codes[r] = (long)value;
        }
        return true;
    }

    static bool Fits(float value, ref int shift)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value == 0 && 1 / value < 0) return false;
        while (shift < 16 && value * (1 << shift) != (float)Truncate(value * (1 << shift))) shift++;
        return shift < 16;
    }

    readonly bool Apart(in KindLanes l, int kind, int at, bool sums, ref int shift)
    {
        var from = Parts(kind, 0);
        if (from == null) return false;
        for (var t = 0; t < tables.TimelineCount; t++)
            for (int cell = 0, n = 0; _fits[t] && n < 2 * (int)tables.Timelines[t].Duration; n++)
            {
                cell = l.Pulses ? tables.PulseCell(t, n >> 1, n & 1) : 2 * score.CellOf((ushort)(t + 1), n >> 1, kind) + (n & 1);
                var sum = 0f;
                for (var i = cell < 0 ? 0 : from->Start[cell]; cell >= 0 && i < from->Start[cell + 1]; i++)
                {
                    var part = *(float*)(from->Data + (nint)i * from->Stride + at);
                    if (!Fits(part, ref shift)) return false;
                    sum += Abs(part * (1 << shift));
                }
                if (sums && sum > ushort.MaxValue) return false;
            }
        return true;
    }

    void Top(int kind, int* codes, int bits, PackTop top, int free, PackField field)
    {
        _fields.Add(field);
        ref var plan = ref Add(kind, codes, bits, _starts.Count - 1);
        (plan.Field, plan.Top, plan.Tops, plan.Rank) = (_fields.Count - 1, top, true, (ushort)(0xFFFF << 16 - bits + free));
    }

    static bool Same(in KindLanes l, byte* a, byte* b, int from, int to)
    {
        for (var i = from; i < to; i++)
            if (SizeOf(l.List.Type[i]) == 8 ? *(long*)(a + l.List.At[i]) != *(long*)(b + l.List.At[i]) : Read(a + l.List.At[i], Raw(l.List.Type[i])) != Read(b + l.List.At[i], Raw(l.List.Type[i]))) return false;
        return true;
    }

    static int Raw(int type) => type == Float ? 5 : type;

    static uint Hash(in KindLanes l, byte* value, int from, int to)
    {
        var hash = 0ul;
        for (var i = from; i < to; i++)
            hash = (hash ^ (ulong)(SizeOf(l.List.Type[i]) == 8 ? *(long*)(value + l.List.At[i]) : Read(value + l.List.At[i], Raw(l.List.Type[i])))) * 0x9E3779B97F4A7C15ul;
        return (uint)(hash >> 40);
    }

    [MethodImpl(Optimized)]
    bool Rank(in KindLanes l, byte* values, int by, int from, int to, int start, int end, bool descending, long* direct, int* codes, ref int ids, ref int orders)
    {
        if (_slots == null) _slots = Zeroed<int>(2 * Distinct);
        else Flood(_slots, default, 2 * Distinct);
        int first = _ranked.Count, last = -1;
        for (var r = start; r < end; r++)
        {
            if (!_has[r]) continue;
            var value = values + (long)r * l.Bytes;
            if (last >= 0 && Same(l, _ranked[last].Value, value, from, to))
            {
                codes[r] = last;
                continue;
            }
            var slot = (int)(Hash(l, value, from, to) & 2 * Distinct - 1);
            while (_slots[slot] != 0 && !Same(l, _ranked[_slots[slot] - 1].Value, value, from, to)) slot = slot + 1 & 2 * Distinct - 1;
            if (_slots[slot] == 0)
            {
                if (_ranked.Count - first == Distinct) return false;
                _ranked.Add(new Ranked { Priority = Read(value + l.List.At[by], l.List.Type[by]), Value = value, Seen = _ranked.Count, Id = direct == null ? -1 : (int)direct[r] });
                _slots[slot] = _ranked.Count;
            }
            codes[r] = last = _slots[slot] - 1;
        }
        var count = _ranked.Count - first;
        var sorted = _slots;
        for (var i = 0; i < count; i++) sorted[i] = first + i;
        Sort(sorted, count);
        int order = 0, id = 0;
        for (var i = 0; i < count; i++)
        {
            ref var at = ref _ranked[sorted[i]];
            if (i == 0 || at.Priority != _ranked[sorted[i - 1]].Priority) (order, id) = (order + 1, 0);
            at.Order = order;
            if (direct == null) at.Id = id++;
            ids = Max(ids, at.Id + 1);
        }
        for (var i = 0; descending && i < count; i++) _ranked[first + i].Order = order + 1 - _ranked[first + i].Order;
        orders = Max(orders, order);
        return true;
    }

    readonly void Sort(int* items, int count)
    {
        for (var i = count / 2 - 1; i >= 0; i--) Sink(items, i, count);
        for (var n = count - 1; n > 0; n--)
        {
            (items[0], items[n]) = (items[n], items[0]);
            Sink(items, 0, n);
        }
    }

    readonly void Sink(int* items, int at, int count)
    {
        for (var child = 2 * at + 1; child < count; at = child, child = 2 * at + 1)
        {
            if (child + 1 < count && After(items[child + 1], items[child])) child++;
            if (!After(items[child], items[at])) return;
            (items[at], items[child]) = (items[child], items[at]);
        }
    }

    readonly bool After(int a, int b) => _ranked[a].Priority != _ranked[b].Priority ? _ranked[a].Priority > _ranked[b].Priority : _ranked[a].Seen > _ranked[b].Seen;

    [MethodImpl(Optimized)]
    bool Ranks(int kind, in KindLanes l, byte* values, int by, int from, int to, int at, int size, bool descending, long* direct = null, PackField shape = default)
    {
        int sides = mixed ? 1 : 2, ids = 1, orders = 0;
        var codes = Zeroed<int>(_runs);
        _ranked.Count = 0;
        for (var side = 0; side < sides; side++)
            if (!Rank(l, values, by, from, to, side * _mid, mixed || side == 1 ? _runs : _mid, descending, direct, codes, ref ids, ref orders))
                orders = int.MaxValue;
        int free = Width(ids - 1), bits = Width(orders) + free, entries = 1 << bits;
        if (bits > 15 || orders == 0)
        {
            NativeMemory.AlignedFree(codes);
            return bits <= 15;
        }
        var data = Zeroed<byte>(sides * entries * size);
        for (var r = 0; r < _runs; r++)
        {
            if (!_has[r]) continue;
            ref var rank = ref _ranked[codes[r]];
            codes[r] = rank.Order << free | rank.Id;
            Buffer.MemoryCopy(values + (long)r * l.Bytes + at, data + ((mixed || r < _mid ? 0 : entries) + codes[r]) * size, size, size);
        }
        var field = new PackField { Op = PackOp.Table, At = at, Size = size, Count = 1, Table = data, Back = sides == 2 ? entries * size : 0 };
        if (direct != null) (field.Direct, field.Scale, field.Flip, field.Mask) = (shape.At, shape.Scale, shape.Flip, (uint)((1 << free) - 1));
        Top(kind, codes, bits, free == 0 ? PackTop.Most : PackTop.Last, free, field);
        return true;
    }

    [MethodImpl(Optimized)]
    bool Picks(int kind, ref KindLanes l, byte* values, long* direct)
    {
        var to = new PackField();
        var only = 0;
        Flood(direct, default, _runs);
        while (only < l.Count && l.List.Type[only] != Float) only++;
        var plain = only < l.Count;
        for (var i = 0; plain && i < l.Count; i++) plain = l.List.At[i] == l.List.At[0] || l.List.At[i] == l.List.At[only];
        if (plain && Whole(l, kind, false, values, l.List.At[only], direct, out var shift)) (to.At, to.Scale) = (l.List.At[only], 1f / (1 << shift));
        else direct = null;
        for (var r = 0; direct != null && !mixed && r < _runs; r++) to.Flip |= direct[r] < 0;
        for (var r = 0; direct != null && r < _runs; r++)
            if ((direct[r] = to.Flip && r >= _mid ? -direct[r] : direct[r]) is < 0 or > 255) direct = null;
        return Ranks(kind, l, values, 0, 1, l.Count, 0, l.Bytes, false, direct, to);
    }

    bool Ranks(int kind, ref KindLanes l, byte* values)
    {
        for (var i = 0; i < l.Count; i++)
            if (!Ranks(kind, l, values, i, i, i + 1, l.List.At[i], SizeOf(l.List.Type[i]), l.Combine == 3)) return false;
        return true;
    }

    bool Bits(int kind, ref KindLanes l, byte* values)
    {
        int* at = stackalloc int[12], mask = stackalloc int[12];
        int used = 0;
        for (var b = 0; b < l.Bytes; b++)
        {
            if (!Covers(in l, b)) continue;
            var seen = 0;
            for (var r = 0; r < _runs; r++)
                if (_has[r]) seen |= values[(long)r * l.Bytes + b];
            for (var m = 1; m < 256; m <<= 1)
            {
                if ((seen & m) == 0) continue;
                if (used == 12) return false;
                (at[used], mask[used++]) = (b, m);
            }
        }
        if (new ReadOnlySpan<bool>(_has, _runs).IndexOf(true) < 0) return true;
        var bits = Max(1, used);
        var data = Zeroed<byte>((1 << bits) * l.Bytes);
        for (var code = 0; code < 1 << used; code++)
            for (var i = 0; i < used; i++)
                if ((code >> i & 1) != 0) data[code * l.Bytes + at[i]] |= (byte)mask[i];
        var codes = Zeroed<int>(_runs);
        int* mark = null;
        for (var r = 0; r < _runs; r++)
        {
            if (!_has[r]) continue;
            for (var i = 0; i < used; i++)
                if ((values[(long)r * l.Bytes + at[i]] & mask[i]) != 0) codes[r] |= 1 << i;
            if (codes[r] != 0) continue;
            if (mark == null) mark = Zeroed<int>(_runs);
            mark[r] = 1;
        }
        Top(kind, codes, bits, PackTop.Any, 0, new PackField { Op = PackOp.Table, Size = l.Bytes, Count = 1, Table = data });
        if (mark != null) Add(kind, mark, 1, _starts.Count - 1).Marks = true;
        return true;
    }

    static bool Covers(in KindLanes l, int at)
    {
        for (var i = 0; i < l.Count; i++)
            if (at >= l.List.At[i] && at < l.List.At[i] + SizeOf(l.List.Type[i])) return true;
        return false;
    }

    bool Place()
    {
        _words.Count = 0;
        for (var i = 0; i < _plans.Count; i++)
        {
            ref var plan = ref _plans[i];
            if (!plan.Tops) continue;
            plan.Word = _words.Count;
            plan.At = 16 - plan.Bits;
            plan.Ref = (ushort)(plan.Word * 256 + 192);
            _words.Add(new PackWord { Key = (byte)plan.At, Top = plan.Top, Rank = plan.Rank, Marks = byte.MaxValue });
        }
        for (var bits = 8; bits > 0; bits--)
            for (var i = 0; i < _plans.Count; i++)
            {
                ref var plan = ref _plans[i];
                if (plan.Tops || plan.Marks || plan.Codes == null || plan.Bits != bits) continue;
                var w = 0;
                while (w < _words.Count && !(_words[w].Slots < 3 && _words[w].Bits + bits <= _words[w].Key)) w++;
                if (w == _words.Count) _words.Add(new PackWord { Key = 15 });
                ref var word = ref _words[w];
                plan.Word = w;
                plan.At = word.Bits;
                plan.Ref = (ushort)(w * 256 + word.Slots * 64);
                if (word.Slots == 1) word.Second = word.Bits;
                if (word.Slots == 2) word.Third = word.Bits;
                word.Slots++;
                word.Bits += (byte)bits;
                if (word.Slots < 2) word.Second = word.Bits;
                if (word.Slots < 3) word.Third = word.Bits;
                word.Sums = (ushort)((1 << word.Bits) - 1);
            }
        for (var i = 0; i < _plans.Count; i++)
        {
            ref var plan = ref _plans[i];
            if (!plan.Marks) continue;
            var w = 0;
            while (w < _words.Count && !(_words[w].Marks < 16 && _words[w].Bits + _words[w].Marks < 16)) w++;
            if (w == _words.Count) _words.Add(default);
            ref var word = ref _words[w];
            word.Top = PackTop.Any;
            plan.At = word.Key = (byte)(15 - word.Marks++);
            (plan.Word, plan.Ref) = (w, (ushort)(w * 256 + 192));
        }
        return _words.Count <= Widest;
    }

    readonly uint Sign(in Plan plan) => (plan.Marks ? 0x10000u << plan.At - _words[plan.Word].Key : 0xFFFF0000u) | plan.Ref;

    readonly int Heaviest()
    {
        var kinds = (_kinds & ~_listed) != 0 ? _kinds & ~_listed : _kinds;
        var cost = stackalloc int[64];
        Flood(cost, default, 64);
        for (var i = 0; i < _plans.Count; i++)
            if (_plans[i].Kind >= 0) cost[_plans[i].Kind] += _plans[i].Tops ? 16 : _plans[i].Bits;
        var most = Tz(kinds);
        for (; kinds != 0; kinds &= kinds - 1)
            if (cost[Tz(kinds)] >= cost[most]) most = Tz(kinds);
        return most;
    }

    [MethodImpl(Optimized)]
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
        p->Duration = Zeroed<int>(count);
        p->Span = Zeroed<int>(2 * count);
        p->CalmAt = Zeroed<int>(2 * count);
        p->Calm = Zeroed<ushort>(2 * _half);
        p->Cells = KindPack.Empty + 1;
        p->SpanCells = 2 * KindPack.Ahead;
        for (var v = 0; v < 2 * count; v++)
        {
            int t = v % count, h = v / count;
            if (v == count)
            {
                p->Half = p->SpanCells;
                p->SpanCells += 2 * KindPack.Ahead;
            }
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
        p->Wide = p->Cells > limit || 2 * count >= limit;
        p->SpanCells = p->SpanCells + 63 & ~63;
        p->Narrow = !p->Wide && p->SpanCells - (mixed ? 0 : p->Half) <= limit;
        p->Owner = Zeroed<byte>(p->Cells * (p->Wide ? 4 : 2));
        for (var v = 0; v < 2 * count; v++)
            for (int cell = p->First[v], end = cell + p->Duration[v % count]; cell != 0 && cell < end; cell++)
                if (p->Wide) ((int*)p->Owner)[cell] = v + 1;
                else ((ushort*)p->Owner)[cell] = (ushort)(v + 1);
        p->Start(NativeMemory.AlignedAlloc((nuint)p->Room, 64));
        p->Spans = Zeroed<ushort>(Max(1, p->Words * p->SpanCells));
        p->Word = Zeroed<PackWord>(Max(1, p->Words));
        Copy(_words.Items, p->Word, p->Words);
        if (p->Floats != 0)
        {
            p->Lifts = Zeroed<float>(p->Floats * p->SpanCells);
            Flood(p->Lifts, -0f, p->Floats * p->SpanCells);
        }
        p->Bytes = (2L * p->Words + 4L * p->Floats) * p->SpanCells + 6L * _half + (p->Wide ? 4L : 2L) * p->Cells + 28L * count + p->Room;
        Lists(p);
        Edges(p);
        for (var v = 0; v < 2 * count; v++)
        {
            int t = v % count, h = v / count, duration = p->Duration[t];
            if (duration == 0) continue;
            var loops = (meta[t] & 0x8000_0000u) != 0;
            int from = h * _half + _at[t], to = p->Span[v], length = loops ? duration + KindPack.Ahead : duration;
            for (var n = 0; n < _plans.Count; n++)
            {
                ref var plan = ref _plans[n];
                if (plan.Codes == null) continue;
                var into = p->Spans + (nint)plan.Word * p->SpanCells + to;
                for (var starts = plan.Runs < 0 ? null : (int*)_starts[plan.Runs]; starts != null && starts[plan.Next] < from + duration; plan.Next++)
                    for (int lap = starts[plan.Next] - from, end = starts[plan.Next + 1] - from, bits = plan.Codes[plan.Next] << plan.At; bits != 0 && lap < length; lap += duration, end += duration)
                        for (var i = lap; i < Min(end, length); i++) into[i] |= (ushort)bits;
                for (var i = 0; plan.Runs < 0 && i < length; i += duration)
                    for (int j = 0, end = Min(duration, length - i); j < end; j++) into[i + j] |= (ushort)(plan.Codes[from + j] << plan.At);
            }
            for (var n = 0; n < p->Floats; n++)
                for (var i = 0; i < length; i += duration) Copy((float*)_floats[n] + from, p->Lifts + (nint)n * p->SpanCells + to + i, Min(duration, length - i));
            for (var n = 0; n < _lists.Count; n++)
                for (var i = 0; i < length; i += duration) Copy(_lists[n].At + from, p->Lists[_lists[n].To].At + to + i, Min(duration, length - i));
        }
        Bind(p);
        BindEars(p);
        p->Size = 2 * Pop(p->Held) + 4 * p->Floats;
        return p;
    }

    void Bind(KindPack* p)
    {
        p->Kind = Zeroed<PackKind>(64);
        p->Fields = Zeroed<PackField>(Max(1, _fields.Count));
        var at = 0;
        for (var kinds = _kinds; kinds != 0; kinds &= kinds - 1)
        {
            var k = Tz(kinds);
            var kind = p->Kind + k;
            kind->First = at;
            kind->Bytes = lanes[k].Bytes;
            var last = -1;
            for (var i = 0; i < _plans.Count; i++)
            {
                ref var plan = ref _plans[i];
                if (plan.Kind != k) continue;
                if (plan.Side >= 0)
                {
                    kind->Side[plan.Side] = Sign(plan);
                    kind->Lanes |= 1ul << plan.Ref / 64;
                    continue;
                }
                if (plan.Codes != null && (!plan.Tops || kind->Marks == 0)) kind->Mark[kind->Marks++] = Sign(plan);
                if (plan.Field < 0) continue;
                if (plan.Field != last)
                {
                    last = plan.Field;
                    p->Fields[at++] = _fields[last];
                    kind->Count++;
                }
                if (plan.Index >= 0) p->Fields[at - 1].Ref[plan.Index] = plan.Ref;
            }
            for (var i = 0; i < kind->Marks; i++) kind->Lanes |= 1ul << (ushort)kind->Mark[i] / 64;
            var lifts = 0ul;
            for (var i = kind->First; i < at; i++)
                if (p->Fields[i].Op == PackOp.Float) lifts |= 3ul << 4 * p->Words + 2 * p->Fields[i].Lane;
                else for (var r = 0; r < p->Fields[i].Count; r++) kind->Lanes |= 1ul << p->Fields[i].Ref[r] / 64;
            p->Held |= kind->Lanes;
            kind->Lanes |= lifts;
        }
        _fields.Count = 0;
    }

    bool Hard(int timeline, int tick, int d) => tables.PulseCell(timeline, tick, d) is >= 0 and var cell && (tables.PulseMasks[cell] & ~_pulseKinds) != 0;

    [MethodImpl(Optimized)]
    void Settle(ushort* calm, int timeline, int duration, int d)
    {
        var loops = (meta[timeline] & 0x8000_0000u) != 0;
        for (var pass = 0; pass < 2; pass++)
            for (var i = duration - 1; i >= 0; i--)
            {
                var next = i + 1 == duration ? 0 : i + 1;
                if (next == 0 && !loops || Hard(timeline, d == 0 ? next : duration - 1 - next, d)) calm[i] = 1;
                else if (next == 0 && pass == 0) calm[i] = ushort.MaxValue;
                else calm[i] = calm[next] == ushort.MaxValue ? ushort.MaxValue : (ushort)Min(ushort.MaxValue - 1, calm[next] + 1);
            }
    }

    [MethodImpl(Optimized)]
    void Edges(KindPack* p)
    {
        p->Edges = Zeroed<byte>(2 * _half);
        ulong cues = 0, idles = 0, sets = 0;
        for (var m = _kinds; m != 0; m &= m - 1)
        {
            if ((lanes[Tz(m)].Lists & KindLists.Cues) != 0) cues |= m & (0ul - m);
            if (lanes[Tz(m)].Idles) idles |= m & (0ul - m);
            if (lanes[Tz(m)].Sets) sets |= m & (0ul - m);
        }
        var sec = tables.Sec;
        var ties = 0ul;
        for (var m = _pulseKinds; m != 0; m &= m - 1)
        {
            ref var l = ref lanes[Tz(m)];
            var plain = l.Pulses && (_listed & m & (0ul - m)) == 0 && l.Combine != 5;
            for (var i = 0; plain && i < l.Count; i++) plain = l.List.Type[i] is not (KindLanes.Float or KindLanes.Double);
            if (!plain) ties |= m & (0ul - m);
        }
        p->Ties = ties;
        p->Setters = sets;
        var fires = new PackBag<uint>();
        for (var t = 0; t < tables.TimelineCount; t++)
        {
            p->Rounds |= tables.Timelines[t].Loop > 1;
            if (!_fits[t] || tables.KindCount == 0) continue;
            var duration = (int)tables.Timelines[t].Duration;
            var beforeStart = sets != 0 && duration != 0 && Before(t, 0) < 0 ? Row(_half, _at[t], duration, 0, 1) : -1;
            if (beforeStart >= 0)
            {
                p->Edges[beforeStart] = (byte)PackEdge.Holds;
                p->Holds = true;
            }
            if (sec.Timelines[t].KindMask == 0) continue;
            var tk = sec.Timelines + t;
            var windows = sec.Windows(tk);
            var events = sec.Events(tk);
            fires.Count = 0;
            for (var k = tables.PairStart[t]; k < tables.PairStart[t + 1]; k++)
                if (sec.Feeders[tables.Pairs[k] & 0xffff].Trigger != 0) fires.Add(tables.Pairs[k]);
            for (var tick = 0; tick < duration; tick++)
                for (var d = 0; d < 2; d++)
                {
                    var edgeRow = Row(_half, _at[t], duration, tick, d);
                    PackEdge edge = edgeRow == beforeStart ? PackEdge.Holds : 0;
                    var cell = tables.PulseCell(t, tick, d);
                    int n = 0, to = 0;
                    if (cell >= 0)
                    {
                        (n, to) = ((int)sec.EventStart(tk, tick, d), (int)sec.EventEnd(tk, tick, d));
                        edge |= PackEdge.Fires;
                        if ((tables.PulseMasks[cell] & _pulseKinds) != 0) edge |= PackEdge.Reenters;
                        if ((tables.PulseMasks[cell] & ~_pulseKinds) != 0) edge |= PackEdge.Outside;
                        if ((tables.PulseMasks[cell] & ties) != 0) edge |= PackEdge.Ties;
                        if ((tables.PulseMasks[cell] & idles) != 0) edge |= PackEdge.Idles;
                    }
                    for (var f = 0; f < fires.Count; f++)
                    {
                        var pair = fires[f];
                        var window = windows[pair >> 16];
                        var trigger = sec.Feeders[pair & 0xffff].Trigger;
                        if (!(trigger == 1 ? tick >= window.Start && tick < window.End : tick == (trigger == 2 ? window.End - 1 : window.Start))) continue;
                        if (trigger == 1 && tick != window.Start)
                        {
                            edge |= PackEdge.Fires | ((ties >> sec.Feeders[pair & 0xffff].Kind & 1) != 0 ? PackEdge.Begins : PackEdge.Extra);
                            continue;
                        }
                        while (n < to && events[n].Op < (byte)KindEventOp.PulseStart) n++;
                        if (n >= to || events[n].Window != pair >> 16 || events[n].Feeder != (pair & 0xffff)) edge |= PackEdge.Begins | PackEdge.Fires;
                        else n++;
                    }
                    for (; n < to; n++)
                        if (events[n].Op >= (byte)KindEventOp.PulseStart) edge |= PackEdge.Begins;
                    for (var m = cues | idles; m != 0; m &= m - 1)
                    {
                        var at = score.CellOf((ushort)(t + 1), tick, Tz(m));
                        if (at < 0 || score.Start[at] == score.Start[at + 1]) continue;
                        if ((idles >> Tz(m) & 1) != 0) edge |= PackEdge.Idles;
                        if ((cues >> Tz(m) & 1) == 0) continue;
                        edge |= PackEdge.Reenters;
                        for (var s = score.Start[at]; s < score.Start[at + 1]; s++)
                            if (score.Spans[s].Step != null && tick != (d != 0 ? score.Spans[s].Step->WindowEnd - 1 : score.Spans[s].Step->WindowStart)) edge |= PackEdge.Begins;
                    }
                    for (var m = sets & idles; m != 0; m &= m - 1)
                        if (Spans(t, Before(t, tick), Tz(m))) edge |= PackEdge.Idles;
                    p->Edges[edgeRow] = (byte)edge;
                }
        }
        fires.Free();
    }
}
