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
            const int WordLimit = 8, FlagBits = 12, CellLimit = ushort.MaxValue + 1, Sum = 1, Or = 4, UShort = 3;

            readonly KindIndex _index;
            readonly global::Tl.KindLanes* _shapes;
            readonly bool _mixed;
            readonly uint[] _meta;
            readonly int[] _at;
            readonly int[] _kindOf = new int[64];
            readonly int[] _bitOf = new int[128];
            readonly int _half;
            ulong _spans, _pulses, _walkSpans, _walkPulses, _ringing, _idleSpans, _idlePulses, _holes, _zeros, _marked;
            bool _solid;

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
                        if (!Lists(k, shaped && !shapes[k].Pulses) && (pulses & bit) == 0) _idleSpans |= bit;
                        else if (shaped && !shapes[k].Pulses) _spans |= bit;
                        else _walkSpans |= bit;
                    }
                    if ((pulses & bit) == 0) continue;
                    if (Rings(k))
                    {
                        if (shaped && shapes[k].Pulses) _pulses |= bit;
                        else _ringing |= bit;
                    }
                    else if ((spans & bit) == 0) _idlePulses |= bit;
                }
                _zeros &= _spans & ~_holes;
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
                var linear = shaped && _shapes[kind].Linear && _shapes[kind].Combine == Sum;
                bool any = false, holes = false, zeros = false;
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
                        if (!linear || zeros) continue;
                        zeros = (bits & 2) != 0 && Zero(in _shapes[kind], at + v.Front) || (bits & 4) != 0 && Zero(in _shapes[kind], at + v.Back);
                    }
                }
                if (holes) _holes |= 1ul << kind;
                if (zeros) _zeros |= 1ul << kind;
                return any;
            }

            static bool Zero(in global::Tl.KindLanes shape, byte* value)
            {
                for (var i = 0; i < shape.Count; i++)
                {
                    var at = value + shape.List.At[i];
                    if (shape.List.Type[i] == global::Tl.KindLanes.Float ? *(float*)at != 0 : global::Tl.KindLanes.Read(at, shape.List.Type[i]) != 0) return false;
                }
                return true;
            }

            bool Rings(int kind)
            {
                var start = _index.PulseValuesTable[kind].Start;
                for (var t = 0; t < _index.TimelineCount; t++)
                {
                    if (_at[t] < 0 || _index.PulseBase[t] < 0) continue;
                    var cell = 2 * _index.PulseBase[t];
                    if (start[cell + 2 * (int)_index.Timelines[t].Duration] != start[cell]) return true;
                }
                return false;
            }

            internal PackTables* Make()
            {
                if (_half == 0) return null;
                if ((_spans | _pulses) == ~0ul) Walk(1ul << 63);
                Narrow();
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
                    var again = (lost & _pulses) != 0;
                    Walk(lost);
                    if (!again && !weighed)
                    {
                        weighed = true;
                        again = Weigh(p);
                    }
                    if (!again) return Take(p);
                    global::Tl.KindPack.Free(p);
                }
            }

            void Narrow()
            {
                int words = 0;
                var tops = 0ul;
                for (var k = 0; k < 64; k++)
                {
                    if (((_spans | _pulses) >> k & 1) == 0 || _shapes[k].Combine == Sum) continue;
                    tops |= 1ul << k;
                    words += Tops(k);
                }
                while (words + ((_holes & _spans | _ringing) != 0 ? 1 : 0) > WordLimit)
                {
                    var kind = Highest((tops & _pulses) != 0 ? tops & _pulses : tops);
                    for (var k = 0; k < 64; k++)
                        if (kind == 1ul << k) words -= Tops(k);
                    tops &= ~kind;
                    Walk(kind);
                }
            }

            int Tops(int kind) => _shapes[kind].Combine is 2 or 3 ? _shapes[kind].Count : 1;

            void Walk(ulong kinds)
            {
                _walkSpans |= kinds & _spans;
                _ringing |= kinds & _pulses;
                _spans &= ~kinds;
                _pulses &= ~kinds;
            }

            static int Count(ulong value)
            {
                var count = 0;
                for (; value != 0; value &= value - 1) count++;
                return count;
            }

            static ulong Highest(ulong value)
            {
                while ((value & value - 1) != 0) value &= value - 1;
                return value;
            }

            int Flags(bool weighed)
            {
                _walkPulses = _ringing;
                var fixedBits = Count(_holes & _spans) + Count(_walkPulses);
                if (!weighed) _marked = fixedBits == 0 ? _zeros : 0;
                if (fixedBits + Count(_zeros & _spans & ~_marked) > FlagBits) _marked = _zeros;
                for (; fixedBits > FlagBits && _walkPulses != 0; fixedBits--) _walkPulses &= ~Highest(_walkPulses);
                for (; fixedBits > FlagBits; fixedBits--) Walk(Highest(_holes & _spans));
                var bits = 0;
                for (var i = 0; i < 128; i++)
                {
                    var set = i < 64 ? (_holes | _zeros & ~_marked) & _spans : _walkPulses;
                    _bitOf[i] = (set >> i & 1) != 0 ? bits++ : -1;
                }
                if ((_spans | _pulses) == 0 && bits == 0) _solid = true;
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
                for (var i = 0; i < 128; i++)
                {
                    var k = i & 63;
                    if (((i < 64 ? _spans : _pulses) >> k & 1) == 0) continue;
                    var shape = _shapes[k];
                    lanes[next] = (_marked >> k & 1) == 0 ? shape : new global::Tl.KindLanes(shape.Combine, false, shape.Bytes) { Pulses = shape.Pulses, Count = shape.Count, List = shape.List };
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
                var kinds = 0ul;
                for (var i = 1; i < 64 && _kindOf[i] >= 0; i++)
                {
                    if ((_zeros & _spans & 1ul << _kindOf[i]) == 0) continue;
                    var floats = false;
                    for (var f = 0; f < p->Kind[i].Count; f++) floats |= p->Fields[p->Kind[i].First + f].Op == global::Tl.PackOp.Float;
                    if (!floats) kinds |= 1ul << _kindOf[i];
                }
                if ((_zeros & _spans) == 0) return false;
                var cost = 0;
                var widths = new int[17];
                for (var w = 0; w < p->Words; w++)
                {
                    cost += 64 + p->Word[w].Slots + (p->Word[w].Rank != 0 ? 1 : 0);
                    widths[p->Word[w].Second]++;
                    widths[p->Word[w].Third - p->Word[w].Second]++;
                    widths[p->Word[w].Bits - p->Word[w].Third]++;
                }
                var count = Count(kinds);
                var flags = Count(_holes & _spans) + Count(_walkPulses) + (_solid ? 1 : 0);
                if (_marked != 0) widths[1] -= count;
                var listed = Place(p, widths, flags + count);
                widths[1] += count;
                var marks = Place(p, widths, flags);
                if (Math.Min(listed, marks) >= cost) return false;
                _zeros = kinds;
                _marked = listed < marks ? 0 : kinds;
                return true;
            }

            static int Place(global::Tl.KindPack* p, int[] widths, int flags)
            {
                var room = new int[128];
                var sums = new int[128];
                var words = 0;
                if (flags != 0) room[words++] = 16 - flags;
                for (var w = p->Kind[0].Marks != 0 ? 1 : 0; w < p->Words; w++)
                    if (p->Word[w].Rank != 0) room[words++] = p->Word[w].Key;
                var slots = words;
                for (var width = 16; width > 0; width--)
                    for (var n = widths[width]; n > 0; n--, slots++)
                    {
                        var w = 0;
                        while (w < words && (sums[w] == 3 || room[w] < width)) w++;
                        if (w == words) room[words++] = 15;
                        room[w] -= width;
                        sums[w]++;
                    }
                return words * 64 + slots;
            }

            PackTables* Take(global::Tl.KindPack* p)
            {
                global::Tl.NativeAlloc.AlignedFree(p->Frame);
                global::Tl.NativeAlloc.AlignedFree(p->Rise);
                global::Tl.NativeAlloc.AlignedFree(p->Where);
                global::Tl.NativeAlloc.AlignedFree(p->Now);
                global::Tl.NativeAlloc.AlignedFree(p->Used);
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
                    tables->Kind[k].Listed = (_spans >> k & 1) != 0 ? (short)_bitOf[k] : (short)PackTables.Unflagged;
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
