#if NET
using System.Runtime.Intrinsics;
using X = System.Runtime.Intrinsics.X86;
#endif

using static Tl.PlaybackFlags;

namespace Tl;

public sealed unsafe partial class KindStore
{
    internal const MethodImplOptions Optimized = (MethodImplOptions)512, Inline = MethodImplOptions.AggressiveInlining;
    const ulong WrapBoundary = 1ul << 63;
    const int WordSlots = 8192;
    byte* _eligible;
    int* _rowBase;
    int _rowHalf = -1;
    ulong* _leave;
    KindPulseBuffer* _lanes;
    int _laneCount;
    int _denseEpoch, _eligibleEpoch = -1, _denseDir;
    ulong _pulseKinds;
    bool _directWraps, _denseReady, _denseValues;
    internal bool DenseEnabled = true, PulseHitsEnabled = true, SpanValuesEnabled = true;

    void BuildRows()
    {
        var count = Math.Max(1, _timelineCount);
        _rowBase = Zeroed<int>(count);
        _eligible = Zeroed<byte>(count);
        _rowHalf = KindBuild.RowSpace(_tls, _timelineCount, _rowBase);
        _eligibleEpoch = -1;
    }

    void BuildLeave()
    {
        var rows = 1 + 2 * _rowHalf;
        var gaps = Zeroed<ushort>(2 * _rowHalf);
        _leave = Zeroed<ulong>(2 * rows);
        _leave[0] = 0xFFFF0001ul;
        _leave[rows] = 0x10001ul;
        for (var t = 0; t < _timelineCount; t++)
        {
            var duration = Duration(t);
            var loops = (_spanMeta[t] & 0x8000_0000u) != 0;
            if (!loops && duration != 0) _pulseKinds = ulong.MaxValue;
            for (var d = 0; d < 2; d++)
            {
                var dir = 1 - 2 * d;
                var row = _rowBase[t];
                var gap = gaps + d * _rowHalf + row - 1;
                var front = _leave + d * rows + row;
                var back = _leave + (1 - d) * rows + row + _rowHalf + duration - 1;
                for (var tick = dir > 0 ? duration - 1 : 0; (uint)tick < (uint)duration; tick -= dir)
                {
                    var next = tick + dir;
                    var wraps = (uint)next >= (uint)duration;
                    if (wraps && !loops) { gap[tick] = 1; continue; }
                    if (wraps) next = dir > 0 ? 0 : duration - 1;
                    var cell = 1 + _t.PulseCell(t, next, d);
                    gap[tick] = wraps || cell != 0 ? (ushort)1 : (ushort)(1 + gap[next]);
                    var kinds = cell == 0 ? 0 : _pulseMasks[cell - 1];
                    _pulseKinds |= kinds;
                    var shift = next - tick - dir;
                    var boundary = wraps ? WrapBoundary : 0;
                    var record = Math.Min(kinds, 0x3FFFul) << 48 | (ulong)cell << 32 | boundary | (wraps ? 0ul : gap[next]);
                    front[tick] = record | (ulong)(ushort)shift << 16;
                    back[-tick] = record | (ulong)(ushort)-shift << 16;
                }
                if (!loops) continue;
                var closing = dir > 0 ? duration - 1 : 0;
                var incoming = gap[duration - 1 - closing];
                front[closing] |= incoming;
                back[-closing] |= incoming;
            }
        }
        Free4(gaps, null);
    }

    void ReleaseRows()
    {
        Free4(_rowBase, _leave, _eligible);
        for (var i = 0; i < _laneCount; i++) _lanes[i].Free();
        NativeMemory.AlignedFree(_lanes);
        _pulseKinds = 0;
        _directWraps = false;
        _lanes = null;
        _laneCount = 0;
        _rowBase = null;
        _leave = null;
        _eligible = null;
        _rowHalf = -1;
        _denseReady = _denseValues = false;
    }

    void DenseBegin(int step)
    {
        _denseReady = DenseEnabled && _rowHalf > 0 && _players.RawView.SlotsPerEntity <= WordSlots / 64;
        if (_denseReady && _eligibleEpoch != _denseEpoch)
        {
            _eligibleEpoch = _denseEpoch;
            _denseValues = false;
            for (var k = 0; k < _kindCount; k++) _denseValues |= _values[k].Data != null;
            for (var t = 0; t < _timelineCount; t++)
            {
                var ok = _spanMeta[t] != 0;
                for (var p = _pairStart[t]; ok && p < _pairStart[t + 1]; p++)
                {
                    var feeder = _sec.Feeders + (_pairs[p] & 0xffff);
                    if (feeder->Trigger == 0 && (_values[feeder->Kind].Data == null || _feeding.Contains(_kindNames[feeder->Kind]))) ok = false;
                }
                _eligible[t] = ok ? (byte)1 : (byte)0;
            }
        }
        _denseReady &= _denseValues;
        if (_denseReady && _leave == null) BuildLeave();
        var direct = _denseReady && step > 0 && _pulseKinds != ulong.MaxValue && (_pulseKinds & ~_t.FastPulseMask) == 0 && (_pulseKinds & _t.DisabledPulses) == 0;
        if (!_denseReady || step != _denseDir || direct != _directWraps) UndenseAll();
        _directWraps = direct;
        if (_denseReady) _players.EnsureDense();
    }

    [MethodImpl(Inline)]
    int Duration(int t) => (int)(_spanMeta[t] & 0x3FFF_FFFFu);

    [MethodImpl(Inline)]
    int RowOf(int t, bool reverse, int tick) => _rowBase[t] + (reverse ? _rowHalf + Duration(t) - 1 - tick : tick);

    internal void Settle(int entity)
    {
        var slots = _players.SlotsOf(entity);
        var origins = _players.OriginsOf(entity);
        var n = _players.CountOf(entity);
        var clock = _players.DenseClock;
        for (var i = 0; i < n; i++)
        {
            ref var slot = ref slots[i];
            if (slot.Timeline == 0) continue;
            var t = slot.Timeline - 1;
            var row = (ushort)(origins[i] + clock) - _rowBase[t];
            slot.Tick = (ushort)((slot.Flags & Reverse) != 0 ? _rowHalf + Duration(t) - 1 - row : row);
        }
    }

    internal void Undense(int entity)
    {
        Settle(entity);
        _players.SetDense(entity, false);
    }

    internal void UndenseAll()
    {
        var dense = _players.DenseBits;
        if (dense == null) return;
        for (var w = 0; w < _players.PlayingWords; w++)
            for (var bits = dense[w]; bits != 0; bits &= bits - 1) Undense((w << 6) + Tz(bits));
    }

    void Densify(int entity, ushort clock, int step)
    {
        var h = _players.Params.Header;
        if (_sampled && SamplesOf(entity) != 0 || _boundKinds != 0 && h != null && (uint)entity < (uint)h->Count && h->Layouts[entity] != 0) return;
        var slots = _players.SlotsOf(entity);
        var n = _players.CountOf(entity);
        var origins = _players.OriginsOf(entity);
        var dues = _players.DenseDuesOf(entity);
        var allowed = _directWraps ? 0 : Reverse | HasSideState;
        var live = false;
        for (var i = 0; i < n; i++)
        {
            var s = slots + i;
            dues[i] = (ushort)(clock + step);
            if (s->Timeline == 0)
            {
                origins[i] = (ushort)(0 - clock);
                continue;
            }
            var t = s->Timeline - 1;
            if ((s->Flags & ~allowed) != 0 || s->Rate != 0 || _eligible[t] == 0) return;
            origins[i] = (ushort)(RowOf(t, (s->Flags & Reverse) != 0, s->Tick) - clock);
            live = true;
        }
        if (!live) return;
        for (var kinds = _mask[entity]; kinds != 0; kinds &= kinds - 1)
        {
            var kind = Tz(kinds);
            var table = _tables[kind];
            if (table != null && table->IsActive(RowOf(entity, kind))) return;
        }
        _players.SetDense(entity, true);
    }

    [MethodImpl(Optimized)]
    void DenseRange(int step, int first, int end, KindPulseBuffer* buffers)
    {
        var view = _players.RawView;
        var stride = (uint)view.SlotsPerEntity;
        var from = _players.DenseClock;
        var to = (ushort)(from + step);
        var leave = _leave + (step > 0 ? 0 : 1 + 2 * _rowHalf);
        var list = stackalloc ushort[WordSlots + 4];
        var hits = stackalloc ulong[WordSlots];
        var magic = (1u << 24) / stride + 1;
        var direct = _directWraps && _t.EntryPulse == null && _t.DisabledPulses == 0;
        for (var w = first; direct && w < end; w++)
            direct = view.Dense[w] == ~0ul >> Math.Max(0, 64 - view.EntityCount + (w << 6)) && view.Spilled[w] == 0;
        var group = direct ? WordSlots / 64 / (int)stride : 1;
        for (var w = first; w < end; w += group)
        {
            var entity = w << 6;
            var bits = direct ? 0 : _players.PlayingBits[w];
            var fast = direct ? ~0ul : view.Dense[w] & bits & ~view.Spilled[w];
            var pending = bits & ~fast;
            var offset = (nuint)entity * stride;
            var origins = view.Origins + offset;
            var due = _players.InlineDues + offset;
            int count = 0, h = 0;
            var union = 0ul;
            if (fast != 0)
            {
                count = Hits(due, Math.Min(Math.Min(group, end - w) << 6, view.EntityCount - entity) * (int)stride, to, list);
                if (!direct) pending |= Look(list, count, origins, view.Counts + entity, leave, magic, stride, fast, entity);
                union = Arrive(list, count, due, origins, view.Counts + entity, leave, magic, stride, from, step, ~fast | pending, hits);
            }
            for (; ; pending &= pending - 1)
            {
                var e = count;
                if (pending != 0)
                    for (e = h; e < count && list[e] < Tz(pending) * stride;) e++;
                Pulses(hits + h, e - h, union, (uint)entity, buffers);
                h = e;
                if (pending == 0) break;
                AdvanceRow(entity + Tz(pending), step, to, leave, buffers);
            }
        }
    }

    void Pulses(ulong* hits, int count, ulong union, uint entity, KindPulseBuffer* buffers)
    {
        var masks = union == 0x3FFF ? _pulseMasks : null;
        if (union == 0x3FFF) union = ~0ul >> 64 - _kindCount;
        for (; union != 0; union &= union - 1)
        {
            var k = Tz(union);
            var b = buffers + k;
            var on = (_t.DisabledPulses >> k & 1) != 0 ? _tables[k]->Enabled : null;
            b->Room(count + 8);
            b->Count += Emit(hits, count, b->Items + b->Count, k, masks, on, entity);
        }
    }

    [MethodImpl(Optimized)]
    static ulong Arrive(ushort* list, int count, ushort* due, ushort* origins, int* counts, ulong* leave, uint magic, uint stride, ushort from, int step, ulong skip, ulong* hits)
    {
        var union = 0ul;
        for (var j = 0; j < count; j++)
        {
            uint at = list[j];
            var row = (uint)((ulong)at * magic >> 24);
            var slot = at - row * stride;
            var record = slot < (uint)counts[row] && (skip >> (int)row & 1) == 0 ? leave[(ushort)(origins[at] + from)] : 0;
            origins[at] += (ushort)(record >> 16);
            due[at] = (ushort)(from + step * (1 + (ushort)record));
            hits[j] = (record & 0x3FFF_FFFF_0000_0000ul) | row << 8 | slot;
            union |= record;
        }
        return union >> 48 & 0x3FFF;
    }

    [MethodImpl(Optimized)]
    static int Emit(ulong* hits, int count, KindPulseHit* items, int k, ulong* masks, ulong* enabled, uint entity)
    {
        var c = 0;
#if NET
        if (masks == null && enabled == null && X.Avx512F.IsSupported)
        {
            for (var bit = Vector512.Create(1ul << 48 + k); count > 0; hits += 8, count -= 8)
            {
                var e = Vector512.Load(hits);
                var m = Vector512.Equals(e & bit, bit) & Vector512.LessThan(Vector512<ulong>.Indices, Vector512.Create((ulong)count));
                e = X.Avx512F.Compress(e, m, e);
                var a = ((e & Vector512.Create(0xFFFF_0000_0000ul)) + (e >> 8 & Vector512.Create(0xFFFFFFul)) + Vector512.Create(entity - (1ul << 32))).AsUInt32();
                var s = (e & Vector512.Create(0xFFul)).AsUInt32();
                var p = (uint*)(items + c);
                X.Avx512F.PermuteVar16x32x2(a, Vector512.Create(0u, 1, 16, 2, 3, 18, 4, 5, 20, 6, 7, 22, 8, 9, 24, 10), s).Store(p);
                X.Avx512F.PermuteVar16x32x2(a, Vector512.Create(11u, 26, 12, 13, 28, 14, 15, 30, 0, 0, 0, 0, 0, 0, 0, 0), s).GetLower().Store(p + 16);
                c += Pop(m.ExtractMostSignificantBits());
            }
            return c;
        }
#endif
        for (var j = 0; j < count; j++)
        {
            var e = hits[j];
            var kinds = e >> 48;
            if (kinds == 0x3FFF) kinds = masks[(ushort)(e >> 32) - 1];
            var row = entity + ((uint)e >> 8);
            *(ulong*)(items + c) = (e & 0xFFFF_0000_0000ul) + row - (1ul << 32);
            *(uint*)((byte*)(items + c) + 8) = (byte)e;
            c += (int)(kinds >> k) & (enabled == null ? 1 : (int)(enabled[row >> 6] >> (int)row) & 1);
        }
        return c;
    }

    [MethodImpl(Inline)]
    static int Hits(ushort* dues, int n, ushort at, ushort* list)
    {
        int c = 0, i = 0;
#if NET
        if (Vector128.IsHardwareAccelerated)
            for (var t = Vector128.Create(at); i + 16 <= n; i += 16)
            {
                ulong bits = Vector128.Narrow(Vector128.Equals(Vector128.Load(dues + i), t), Vector128.Equals(Vector128.Load(dues + i + 8), t)).ExtractMostSignificantBits();
                var e = c + Pop(bits);
                for (; c < e; c += 4, bits &= bits - 1)
                {
                    list[c] = (ushort)(i + Tz(bits));
                    list[c + 1] = (ushort)(i + Tz(bits &= bits - 1));
                    list[c + 2] = (ushort)(i + Tz(bits &= bits - 1));
                    list[c + 3] = (ushort)(i + Tz(bits &= bits - 1));
                }
                c = e;
            }
#endif
        for (; i < n; i++)
            if (dues[i] == at) list[c++] = (ushort)i;
        return c;
    }

    ulong Look(ushort* list, int count, ushort* origins, int* counts, ulong* leave, uint magic, uint stride, ulong fast, int entity)
    {
        var bad = 0ul;
        for (var j = 0; j < count; j++)
        {
            uint at = list[j];
            var row = (int)((ulong)at * magic >> 24);
            var slot = (int)(at - row * stride);
            var e = entity + row;
            if (slot >= counts[row] || (fast >> row & 1) == 0) continue;
            var record = leave[(ushort)(origins[at] + _players.DenseClock)];
            var kinds = record >> 48 & 0x3FFF;
            if (kinds == 0x3FFF) kinds = _pulseMasks[(ushort)(record >> 32) - 1];
            if ((ushort)record == 0 || (kinds & ~(_t.EntryPulse != null && (_t.EntryPulse[e >> 6] >> e & 1) != 0 ? 0 : _t.FastPulseMask)) != 0 ||
                (record & WrapBoundary) != 0 && (_players.SlotsOf(e)[slot].Flags & HasSideState) != 0) bad |= 1ul << row;
        }
        return bad;
    }

    void AdvanceRow(int entity, int step, ushort to, ulong* leave, KindPulseBuffer* buffers)
    {
        if (_players.IsDense(entity) && _players.IsSpilled(entity) && StepSpill(entity, step, to, leave, buffers)) return;
        if (buffers != _pulseHits) buffers[_kindCount].Push(entity, 0);
        else Exact(entity, step, to);
    }

    bool StepSpill(int entity, int step, ushort to, ulong* leave, KindPulseBuffer* buffers)
    {
        var origins = _players.OriginsOf(entity);
        var dues = _players.DenseDuesOf(entity);
        var n = _players.CountOf(entity);
        var list = stackalloc ushort[PlaybackTable.MaxSlots + 4];
        var hits = stackalloc ulong[PlaybackTable.MaxSlots];
        var count = Hits(dues, n, to, list);
        if (Look(list, count, origins, &n, leave, 0, 1, 1, entity) != 0) return false;
        Pulses(hits, count, Arrive(list, count, dues, origins, &n, leave, 0, 1, _players.DenseClock, step, 0, hits), (uint)entity, buffers);
        return true;
    }

    void Exact(int entity, int step, ushort to)
    {
        if (_players.IsDense(entity)) Undense(entity);
        var sink = default(BufferPulseSink);
        if (KindRules.TickEntity(in _t, _players.SlotsOf(entity), _players.CountOf(entity), ref _kindRows, entity, step, ref sink))
            Densify(entity, to, step);
        else _players.PlayingBits[entity >> 6] &= ~(1ul << entity);
    }

    void Lanes(int step, int words, TlWorkers workers)
    {
        int chunks = Math.Min(workers.WorkerCount * 4, words), per = _kindCount + 1, n = chunks * per;
        if (_laneCount < n)
        {
            var lanes = Zeroed<KindPulseBuffer>(n);
            Buffer.MemoryCopy(_lanes, lanes, n * sizeof(KindPulseBuffer), _laneCount * sizeof(KindPulseBuffer));
            NativeMemory.AlignedFree(_lanes);
            _lanes = lanes;
            _laneCount = n;
        }
        var ends = stackalloc int[chunks];
        var start = stackalloc int[per];
        TlWorkers.Split(_players.PlayingBits, words, ends, chunks);
        var state = stackalloc IntPtr[] { TlWorkers.Pin(this), (IntPtr)step };
        try { workers.Run(&Lane, state, ends, chunks); }
        finally { TlWorkers.Free(state[0]); }
        for (var k = 0; k < _kindCount; k++) start[k] = _pulseHits[k].Count;
        for (var c = _kindCount; c < n; c += per)
        {
            for (var i = 0; i < _lanes[c].Count; i++)
                Exact(_lanes[c].Items[i].Entity, step, (ushort)(_players.DenseClock + step));
            _lanes[c].Count = 0;
        }
        for (var k = 0; k < _kindCount; k++)
        {
            var dst = _pulseHits + k;
            int a = dst->Count, o = a;
            for (var c = k; c < n; c += per) o += _lanes[c].Count;
            dst->Room(o - a--);
            dst->Count = o;
            for (var c = n - per + k; c >= 0; c -= per)
            {
                for (var b = _lanes[c].Count - 1; b >= 0; b--)
                {
                    var hit = _lanes[c].Items[b];
                    while (a >= start[k] && dst->Items[a].Entity > hit.Entity) dst->Items[--o] = dst->Items[a--];
                    dst->Items[--o] = hit;
                }
                _lanes[c].Count = 0;
            }
        }
    }

    static void Lane(void* state, int first, int end, int chunk)
    {
        var store = (KindStore)TlWorkers.Target(*(IntPtr*)state)!;
        store.DenseRange((int)((IntPtr*)state)[1], first, end, store._lanes + chunk * (store._kindCount + 1));
    }
}
