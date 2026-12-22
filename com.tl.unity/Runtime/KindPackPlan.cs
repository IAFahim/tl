#if NET
using PackMemory = System.Runtime.InteropServices.NativeMemory;
#else
using PackMemory = Tl.NativeAlloc;
#endif
using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Tl.Unity
{
    internal static unsafe class KindPackPlan
    {
        internal static PackTables* Build(in KindIndex index, global::Tl.KindLanes* shapes, ulong laneKinds, ulong spanKinds, ulong pulseKinds, bool mixed)
            => new Draft(in index, shapes, laneKinds, spanKinds, pulseKinds, mixed).Make();

        internal static void Release(PackTables* tables)
        {
            if (tables == null) return;
            global::Tl.KindPack.Free(tables->Source);
            UnsafeUtility.Free(tables->Word, Allocator.Persistent);
            UnsafeUtility.Free(tables->Fields, Allocator.Persistent);
            UnsafeUtility.Free(tables->Kind, Allocator.Persistent);
            UnsafeUtility.Free(tables, Allocator.Persistent);
        }

        sealed class Draft
        {
            struct Reach
            {
                internal double Low, High, BackLow, BackHigh;
                internal int Shift;
            }

            const int WordLimit = 8, FlagBits = 12, Fractions = 16, CellLimit = ushort.MaxValue + 1, Sum = 1, Most = 2, Least = 3, Or = 4, UShort = 3;

            readonly KindIndex _index;
            readonly global::Tl.KindLanes* _shapes;
            readonly bool _mixed;
            readonly uint[] _meta;
            readonly int[] _at;
            readonly int[] _kindOf = new int[64];
            readonly int[] _bitOf = new int[128];
            readonly int[] _tops = new int[128];
            readonly int[] _keys = new int[WordLimit];
            readonly int[][] _widths = new int[128][];
            readonly int[] _order;
            readonly Reach[] _reach = new Reach[global::Tl.KindLanes.Most];
            readonly int _half;
            ulong _spans, _pulses, _walkSpans, _walkPulses, _ringing, _idleSpans, _idlePulses, _listed, _quiet, _holes, _zeros, _floats, _marked;
            bool _solid, _zero;

            internal Draft(in KindIndex index, global::Tl.KindLanes* shapes, ulong laneKinds, ulong spanKinds, ulong pulseKinds, bool mixed)
            {
                _index = index;
                _shapes = shapes;
                _mixed = mixed;
                ulong spans = 0, pulses = 0;
                for (var k = 0; k < index.KindCount; k++)
                {
                    if (index.PerEntity(k)) continue;
                    var bit = 1ul << k;
                    if ((spanKinds & bit) != 0 && index.Values[k].Data != null) spans |= bit;
                    if ((pulseKinds & *index.TablePulses & bit) != 0 && index.PulseValuesTable[k].Data != null) pulses |= bit;
                }
                _meta = new uint[Math.Max(1, index.TimelineCount)];
                _at = new int[_meta.Length];
                for (var t = 0; t < index.TimelineCount; t++)
                {
                    _at[t] = -1;
                    if ((spans | pulses) == 0 || !Fits(t, spans)) continue;
                    _meta[t] = index.SpanMeta[t];
                    _at[t] = _half;
                    _half = checked(_half + (int)index.Timelines[t].Duration);
                }
                if (_half == 0) return;
                for (var k = 0; k < index.KindCount; k++)
                {
                    var bit = 1ul << k;
                    var shaped = shapes != null && (laneKinds & bit) != 0 && shapes[k].Fits;
                    if ((spans & bit) != 0)
                    {
                        var packs = shaped && !shapes[k].Pulses;
                        var lists = Lists(k, packs);
                        if (!lists && (pulses & bit) == 0) _idleSpans |= bit;
                        else if (packs && _widths[k] != null) _spans |= bit;
                        else _walkSpans |= bit;
                        if (!lists) _quiet |= bit;
                    }
                    if ((pulses & bit) == 0) continue;
                    if (Rings(k, shaped && shapes[k].Pulses))
                    {
                        if (_widths[64 + k] != null) _pulses |= bit;
                        else _ringing |= bit;
                    }
                    else if ((spans & bit) == 0) _idlePulses |= bit;
                }
                _zeros &= _spans & ~_holes;
                _order = Narrow();
            }

            bool Fits(int t, ulong spans)
            {
                if (_index.SpanMeta[t] == 0 || _index.Timelines[t].Duration >= ushort.MaxValue) return false;
                for (var p = _index.PairStart[t]; p < _index.PairStart[t + 1]; p++)
                {
                    var feeder = _index.Sec.Feeders + (_index.Pairs[p] & 0xffff);
                    if (feeder->Trigger == 0 && (spans >> feeder->Kind & 1) == 0) return false;
                }
                return true;
            }

            bool Lists(int kind, bool shaped)
            {
                ref var v = ref _index.Values[kind];
                bool any = false, holes = false, sums = shaped && _shapes[kind].Combine == Sum;
                for (var t = 0; t < _index.TimelineCount; t++)
                {
                    var at = _at[t] < 0 ? null : (byte*)v.HeadOf((ushort)(t + 1), 0);
                    if (at == null) continue;
                    for (var end = at + (long)_index.Timelines[t].Duration * v.Stride; at != end; at += v.Stride)
                    {
                        var bits = *(uint*)at >> v.Shift & 7;
                        if (bits == 0) continue;
                        any = true;
                        holes |= bits != 7;
                        if (!sums) continue;
                        if ((bits & 2) != 0) Note(in _shapes[kind], at + v.Front, false);
                        if ((bits & 4) != 0) Note(in _shapes[kind], at + v.Back, true);
                    }
                }
                if (holes) _holes |= 1ul << kind;
                if (shaped && any) Measure(kind, false);
                return any;
            }

            bool Rings(int kind, bool shaped)
            {
                ref var v = ref _index.PulseValuesTable[kind];
                bool any = false, many = false, sums = shaped && _shapes[kind].Combine == Sum;
                var total = stackalloc byte[64];
                for (var t = 0; t < _index.TimelineCount; t++)
                {
                    if (_at[t] < 0 || _index.PulseBase[t] < 0) continue;
                    var start = v.Start + 2 * _index.PulseBase[t];
                    var cells = 2 * (int)_index.Timelines[t].Duration;
                    if (start[cells] == start[0]) continue;
                    any = true;
                    for (var c = 0; sums && c < cells; c++)
                    {
                        if (start[c] == start[c + 1]) continue;
                        var from = v.Data + (long)start[c] * v.Stride;
                        if (start[c + 1] - start[c] > 1)
                        {
                            many = true;
                            UnsafeUtility.MemCpy(total, from, _shapes[kind].Bytes);
                            for (var i = start[c] + 1; i < start[c + 1]; i++) _shapes[kind].Join(total, v.Data + (long)i * v.Stride);
                            from = total;
                        }
                        Note(in _shapes[kind], from, (c & 1) != 0);
                    }
                }
                if (shaped && any) Measure(64 + kind, many);
                return any;
            }

            void Note(in global::Tl.KindLanes shape, byte* value, bool back)
            {
                var zero = true;
                for (var i = 0; i < shape.Count; i++)
                {
                    ref var reach = ref _reach[i];
                    var at = value + shape.List.At[i];
                    double v;
                    if (shape.List.Type[i] == global::Tl.KindLanes.Float)
                    {
                        if (*(uint*)at == 0) continue;
                        v = *(float*)at;
                        if (v == 0 || double.IsNaN(v) || double.IsInfinity(v)) reach.Shift = Fractions;
                        while (reach.Shift < Fractions && v * (1 << reach.Shift) != Math.Floor(v * (1 << reach.Shift))) reach.Shift++;
                    }
                    else
                    {
                        v = global::Tl.KindLanes.Read(at, shape.List.Type[i]);
                        if (v == 0) continue;
                    }
                    zero = false;
                    if (back)
                    {
                        reach.BackLow = Math.Max(reach.BackLow, -v);
                        reach.BackHigh = Math.Max(reach.BackHigh, v);
                    }
                    else
                    {
                        reach.Low = Math.Max(reach.Low, -v);
                        reach.High = Math.Max(reach.High, v);
                    }
                }
                _zero |= zero;
            }

            void Measure(int use, bool many)
            {
                ref var shape = ref _shapes[use & 63];
                var bit = 1ul << use;
                var widths = new int[17];
                if (shape.Combine != Sum)
                {
                    _tops[use] = shape.Combine is Most or Least ? shape.Count : 1;
                    _widths[use] = widths;
                    return;
                }
                for (var i = 0; i < shape.Count; i++)
                {
                    var r = _reach[i];
                    _reach[i] = default;
                    var scale = 1 << r.Shift;
                    if (r.Shift == Fractions || shape.List.Type[i] == global::Tl.KindLanes.Float && scale * Math.Max(Math.Max(r.Low, r.High), Math.Max(r.BackLow, r.BackHigh)) > ushort.MaxValue)
                    {
                        widths[0]++;
                        continue;
                    }
                    long low = (long)(scale * Math.Max(r.Low, r.BackLow)), high = (long)(scale * Math.Max(r.High, r.BackHigh));
                    long turnedLow = (long)(scale * Math.Max(r.Low, r.BackHigh)), turnedHigh = (long)(scale * Math.Max(r.High, r.BackLow));
                    if (!_mixed && Parts(turnedLow) + Parts(turnedHigh) < Parts(low) + Parts(high)) (low, high) = (turnedLow, turnedHigh);
                    for (; low != 0; low >>= 8) widths[Width(low)]++;
                    for (; high != 0; high >>= 8) widths[Width(high)]++;
                }
                if (widths[0] != 0)
                {
                    widths[1]++;
                    _floats |= bit;
                }
                else if (_zero && !shape.Linear) widths[1]++;
                else if (_zero && use < 64) _zeros |= bit;
                _zero = false;
                if (!many || widths[0] == 0) _widths[use] = widths;
            }

            static int Parts(long value)
            {
                var parts = 0;
                for (; value != 0; value >>= 8) parts++;
                return parts;
            }

            static int Width(long value)
            {
                var width = 0;
                for (; value != 0 && width < 8; value >>= 1) width++;
                return width;
            }

            int[] Narrow()
            {
                var order = new int[Pop(_spans) + Pop(_pulses)];
                var next = 0;
                for (var i = 0; i < 128; i++)
                {
                    if (!Packs(i)) continue;
                    var weight = 16 * _tops[i] + 32 * _widths[i][0];
                    for (var w = 1; w < 17; w++) weight += w * _widths[i][w];
                    order[next++] = (i >> 6 << 24) + (weight << 7) + i;
                }
                Array.Sort(order);
                var widths = new int[17];
                var tops = 0;
                ulong spans = 0;
                for (var i = 0; i < order.Length; i++)
                {
                    order[i] &= 127;
                    Add(widths, order[i], 1);
                    tops += _tops[order[i]];
                }
                if (order.Length < 64 && Room(widths, tops, _spans, 0)) return order;
                Array.Clear(widths, 0, widths.Length);
                tops = next = 0;
                foreach (var use in order)
                {
                    var bit = use < 64 ? 1ul << use : 0;
                    Add(widths, use, 1);
                    if (next < 63 && Room(widths, tops + _tops[use], spans | bit, 1))
                    {
                        next++;
                        tops += _tops[use];
                        spans |= bit;
                        continue;
                    }
                    Add(widths, use, -1);
                    Walk(1ul << use);
                }
                return order;
            }

            void Add(int[] widths, int use, int sign)
            {
                for (var w = 0; w < 17; w++) widths[w] += sign * _widths[use][w];
            }

            bool Room(int[] widths, int tops, ulong spans, int flags)
            {
                if (tops > WordLimit || widths[0] > WordLimit) return false;
                for (var w = 0; w < tops; w++) _keys[w] = 15;
                flags = Math.Max(flags, Pop(_holes & spans | _walkSpans & ~_quiet) + Pop(_ringing));
                return Math.Min(Place(widths, tops, flags + Pop(_zeros & spans), 0), Place(widths, tops, flags, Pop(_zeros & spans))) >> 6 <= WordLimit;
            }

            int Place(int[] widths, int tops, int flags, int marks)
            {
                var room = stackalloc int[256];
                var sums = stackalloc int[256];
                var words = 0;
                if (flags != 0) (room[words], sums[words++]) = (16 - flags, 0);
                for (var w = 0; w < tops; w++) (room[words], sums[words++]) = (_keys[w], 0);
                var slots = words;
                for (var width = 16; width > 0; width--)
                    for (var n = widths[width] + (width == 1 ? marks : 0); n > 0; n--, slots++)
                    {
                        if (words > 4 * WordLimit) return int.MaxValue;
                        var w = 0;
                        while (w < words && (sums[w] == 3 || room[w] < width)) w++;
                        if (w == words) (room[words], sums[words++]) = (15, 0);
                        room[w] -= width;
                        sums[w]++;
                    }
                return words * 64 + slots;
            }

            bool Packs(int use) => ((use < 64 ? _spans : _pulses) >> use & 1) != 0;

            internal PackTables* Make()
            {
                if (_half == 0) return null;
                for (var weighed = false;;)
                {
                    var p = Pack(Flags(weighed));
                    if (p == null)
                    {
                        if (_solid) return null;
                        _solid = true;
                        continue;
                    }
                    var lost = 0ul;
                    for (var i = 1; i < 64; i++)
                        if (_kindOf[i] >= 0 && (p->Kinds >> i & 1) == 0) lost |= 1ul << _kindOf[i];
                    Walk(lost);
                    if (lost == 0 && (weighed || !Weigh(p))) return Take(p);
                    weighed |= lost == 0;
                    global::Tl.KindPack.Free(p);
                }
            }

            void Walk(ulong kinds)
            {
                _walkSpans |= kinds & _spans;
                _ringing |= kinds & _pulses;
                _spans &= ~kinds;
                _pulses &= ~kinds;
            }

            static int Pop(ulong value) => global::Tl.KindStore.Pop(value);

            static ulong Highest(ulong value)
            {
                while ((value & value - 1) != 0) value &= value - 1;
                return value;
            }

            int Bits() => Pop(_holes & _spans) + Pop(_listed) + Pop(_walkPulses);

            int Flags(bool weighed)
            {
                _walkPulses = _ringing;
                _listed = _walkSpans & ~_quiet;
                if (!weighed)
                {
                    int tops = 0, zeros = Pop(_zeros & _spans);
                    var widths = new int[17];
                    for (var i = 0; i < 128; i++)
                    {
                        if (!Packs(i)) continue;
                        Add(widths, i, 1);
                        for (var n = 0; n < _tops[i]; n++) _keys[tops++] = 15;
                    }
                    _marked = Place(widths, tops, Bits(), zeros) <= Place(widths, tops, Bits() + zeros, 0) ? _zeros : 0;
                }
                if (Bits() + Pop(_zeros & _spans & ~_marked) > FlagBits) _marked = _zeros;
                while (Bits() > FlagBits)
                    if (_listed != 0) _listed &= ~Highest(_listed);
                    else if (_walkPulses != 0) _walkPulses &= ~Highest(_walkPulses);
                    else Walk(Highest(_holes & _spans));
                var bits = 0;
                for (var i = 0; i < 128; i++)
                {
                    var set = i < 64 ? (_holes | _zeros & ~_marked) & _spans | _listed : _walkPulses;
                    _bitOf[i] = (set >> i & 1) != 0 ? bits++ : -1;
                }
                _solid = bits == 0 && (_solid || (_spans | _pulses) == 0);
                return bits;
            }

            global::Tl.KindPack* Pack(int flags)
            {
                var lanes = new global::Tl.KindLanes[64];
                var spans = new global::Tl.KindValues[64];
                var pulses = new global::Tl.KindPulseValues[64];
                var rows = flags != 0 || _solid ? FlagRows(flags) : new ulong[1];
                var asked = flags != 0 || _solid ? 1ul : 0ul;
                for (var i = 0; i < 64; i++) _kindOf[i] = -1;
                var next = 1;
                foreach (var use in _order)
                {
                    if (!Packs(use)) continue;
                    var k = use & 63;
                    var shape = _shapes[k];
                    lanes[next] = ((_marked | _floats) >> k & 1) == 0 ? shape : new global::Tl.KindLanes(shape.Combine, false, shape.Bytes) { Pulses = shape.Pulses, Count = shape.Count, List = shape.List };
                    spans[next] = _index.Values[k];
                    pulses[next] = _index.PulseValuesTable[k];
                    asked |= 1ul << next;
                    _kindOf[next++] = k;
                }
                lanes[0] = new global::Tl.KindLanes(Or, false, sizeof(ushort)) { Count = 1 };
                lanes[0].List.Type[0] = UShort;
                var tables = _index.Tables;
                fixed (int* pairStart = new int[_index.TimelineCount + 1], at = _at)
                fixed (ulong* row = rows, stops = Stops())
                fixed (uint* meta = _meta)
                fixed (global::Tl.KindLanes* lane = lanes)
                fixed (global::Tl.KindValues* span = spans)
                fixed (global::Tl.KindPulseValues* pulse = pulses)
                {
                    span[0] = new global::Tl.KindValues { Row = at, Data = (byte*)row, Stride = 8, Front = 4, Back = 6, TimelineCount = _index.TimelineCount };
                    tables.PairStart = pairStart;
                    tables.PulseMasks = stops;
                    return new global::Tl.KindPackBuild(tables, lane, span, pulse, meta, _mixed).Build(asked, CellLimit);
                }
            }

            ulong[] FlagRows(int flags)
            {
                var rows = new ulong[_half];
                if (_solid)
                    for (var r = 0; r < rows.Length; r++) rows[r] = 0x1_0001_0000_0000ul << flags | 6;
                for (var i = 0; i < 128; i++)
                {
                    if (_bitOf[i] < 0) continue;
                    var k = i & 63;
                    var both = 0x1_0001_0000_0000ul << _bitOf[i];
                    for (var t = 0; t < _index.TimelineCount; t++)
                    {
                        if (_at[t] < 0) continue;
                        var duration = (int)_index.Timelines[t].Duration;
                        if (i < 64)
                        {
                            ref var v = ref _index.Values[k];
                            var head = (byte*)v.HeadOf((ushort)(t + 1), 0);
                            for (var tick = 0; head != null && tick < duration; tick++, head += v.Stride)
                                if ((*(uint*)head >> v.Shift & 1) != 0) rows[_at[t] + tick] |= both | 6;
                            continue;
                        }
                        if (_index.PulseBase[t] < 0) continue;
                        var start = _index.PulseValuesTable[k].Start + 2 * _index.PulseBase[t];
                        for (var c = 0; c < 2 * duration; c++)
                            if (start[c + 1] > start[c]) rows[_at[t] + (c >> 1)] |= both & 0xFFFFul << 32 + 16 * (c & 1) | 2ul << (c & 1);
                    }
                }
                return rows;
            }

            ulong[] Stops()
            {
                var cells = 1;
                for (var t = 0; t < _index.TimelineCount; t++)
                    if (_at[t] >= 0 && _index.PulseBase[t] >= 0) cells = Math.Max(cells, 2 * (_index.PulseBase[t] + (int)_index.Timelines[t].Duration));
                var stops = new ulong[cells];
                var lanes = _pulses | _walkPulses | _idlePulses;
                for (var t = 0; t < _index.TimelineCount; t++)
                {
                    if (_at[t] < 0 || _index.PulseBase[t] < 0) continue;
                    var from = 2 * _index.PulseBase[t];
                    for (var c = from; c < from + 2 * (int)_index.Timelines[t].Duration; c++)
                        if ((_index.PulseMasks[c] & ~lanes) != 0) stops[c] = 1;
                }
                return stops;
            }

            bool Weigh(global::Tl.KindPack* p)
            {
                int cost = 0, tops = 0, zeros = Pop(_zeros & _spans);
                var widths = new int[17];
                for (var w = 0; w < p->Words; w++)
                {
                    cost += 64 + p->Word[w].Slots + (p->Word[w].Rank != 0 ? 1 : 0);
                    widths[p->Word[w].Second]++;
                    widths[p->Word[w].Third - p->Word[w].Second]++;
                    widths[p->Word[w].Bits - p->Word[w].Third]++;
                    if (p->Word[w].Rank != 0 && (w != 0 || p->Kind[0].Marks == 0)) _keys[tops++] = p->Word[w].Key;
                }
                var flags = Bits() + (_solid ? 1 : 0);
                if (_marked != 0) widths[1] -= zeros;
                var listed = Place(widths, tops, flags + zeros, 0);
                var marks = Place(widths, tops, flags, zeros);
                if (Math.Min(listed, marks) >= cost) return false;
                _marked = listed < marks ? 0 : _zeros;
                return true;
            }

            PackTables* Take(global::Tl.KindPack* p)
            {
                PackMemory.AlignedFree(p->Frame);
                PackMemory.AlignedFree(p->Rise);
                PackMemory.AlignedFree(p->Where);
                PackMemory.AlignedFree(p->Now);
                PackMemory.AlignedFree(p->Used);
                p->Frame = null;
                p->Rise = null;
                p->Where = null;
                p->Now = null;
                p->Used = null;
                var fields = 0;
                for (var i = 0; i < 64; i++) fields += p->Kind[i].Count;
                var tables = Zeroed<PackTables>(1);
                *tables = new PackTables
                {
                    Timelines = p->Timelines,
                    Words = p->Words,
                    Floats = p->Floats,
                    Cells = p->Cells,
                    SpanCells = p->SpanCells,
                    FlagSlot = -1,
                    Wide = p->Wide,
                    Mixed = p->Mixed,
                    Kinds = _spans | _pulses | _idleSpans | _idlePulses,
                    Pulses = _pulses | _idlePulses,
                    WalkSpans = _walkSpans,
                    WalkPulses = _walkPulses,
                    First = p->First,
                    Duration = p->Duration,
                    Span = p->Span,
                    Calm = p->Calm,
                    CalmAt = p->CalmAt,
                    Rows = p->Spans,
                    Lifts = p->Lifts,
                    Word = Zeroed<PackWordPlan>(p->Words),
                    Fields = Zeroed<PackFieldPlan>(Math.Max(1, fields)),
                    Kind = Zeroed<PackKindPlan>(64),
                    Source = p,
                };
                for (var w = 0; w < p->Words; w++)
                {
                    ref var from = ref p->Word[w];
                    tables->Word[w] = new PackWordPlan
                    {
                        Sums = from.Sums,
                        Rank = from.Rank,
                        Second = from.Second,
                        Third = from.Third,
                        Key = from.Key,
                        SumCount = from.Slots,
                        HasTop = from.Rank != 0,
                        Top = from.Top,
                        Slot = (byte)tables->Slots,
                    };
                    tables->Slots += from.Slots + (from.Rank != 0 ? 1 : 0);
                }
                var bytes = 0L;
                for (var f = 0; f < fields; f++)
                {
                    ref var from = ref p->Fields[f];
                    ref var to = ref tables->Fields[f];
                    to = new PackFieldPlan { Op = from.Op, At = from.At, Size = from.Size, Count = from.Count, Lane = from.Lane, Back = from.Back, Minus = from.Minus, Flip = from.Flip, Scale = from.Scale, Table = from.Table };
                    for (var r = 0; r < from.Count && from.Op != global::Tl.PackOp.Float; r++)
                    {
                        to.Ref[r] = Slot(tables, from.Ref[r]);
                        to.Up[r] = from.Up[r];
                    }
                    if (from.Table != null) bytes += from.Back != 0 ? 2L * from.Back : (long)from.Size << 16 - p->Word[from.Ref[0] >> 8].Key;
                }
                if (p->Kind[0].Marks != 0) tables->FlagSlot = Slot(tables, p->Kind[0].Mark[0]);
                for (var k = 0; k < 64; k++)
                {
                    tables->Kind[k].Listed = (short)_bitOf[k];
                    tables->Kind[k].Walked = (short)_bitOf[64 + k];
                }
                for (var i = 1; i < 64 && _kindOf[i] >= 0; i++)
                {
                    if ((p->Kinds >> i & 1) == 0) continue;
                    ref var from = ref p->Kind[i];
                    ref var to = ref tables->Kind[_kindOf[i]];
                    to.First = from.First;
                    to.Count = from.Count;
                    to.Bytes = from.Bytes;
                    to.Marks = from.Marks;
                    for (var m = 0; m < from.Marks; m++) to.Mark[m] = Slot(tables, from.Mark[m]);
                }
                bytes += 28L * p->Timelines + 4L * _half + 2L * p->Words * p->SpanCells + 4L * p->Floats * p->SpanCells;
                bytes += p->Words * (long)(sizeof(global::Tl.PackWord) + sizeof(PackWordPlan)) + Math.Max(1, fields) * (long)(sizeof(global::Tl.PackField) + sizeof(PackFieldPlan));
                tables->Bytes = bytes + 64L * (sizeof(global::Tl.PackKind) + sizeof(PackKindPlan)) + sizeof(global::Tl.KindPack) + sizeof(PackTables);
                return tables;
            }

            static byte Slot(PackTables* tables, int at)
            {
                var word = tables->Word + (at >> 8);
                return (byte)(word->Slot + ((at & 255) == 192 ? word->SumCount : (at & 255) >> 6));
            }

            static T* Zeroed<T>(int count) where T : unmanaged
            {
                var bytes = (long)count * UnsafeUtility.SizeOf<T>();
                var block = UnsafeUtility.Malloc(bytes, 16, Allocator.Persistent);
                UnsafeUtility.MemClear(block, bytes);
                return (T*)block;
            }
        }
    }
}
