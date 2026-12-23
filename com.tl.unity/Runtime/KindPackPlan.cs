#if NET
using PackMemory = System.Runtime.InteropServices.NativeMemory;
#else
using PackMemory = Tl.NativeAlloc;
#endif
using Unity.Mathematics;

namespace Tl.Unity
{
    internal static unsafe class KindPackPlan
    {
        const int CellLimit = ushort.MaxValue + 1, Marked = 192;

        internal static PackTables* Build(in KindIndex index, global::Tl.KindLanes* shapes, ulong shaped, ulong spans, ulong pulses, bool mixed)
        {
            var meta = Zeroed<uint>(index.TimelineCount);
            var lanes = Zeroed<global::Tl.KindLanes>(64);
            for (var t = 0; t < index.TimelineCount; t++)
                if (Fits(in index, t, spans)) meta[t] = index.SpanMeta[t];
            var asked = 0ul;
            for (var kinds = spans | pulses; kinds != 0; kinds &= kinds - 1)
            {
                var k = math.tzcnt(kinds);
                var pulse = (pulses >> k & 1) != 0;
                if (!pulse && ((shaped >> k & 1) == 0 && Any(in index, k, meta, false) || Any(in index, k, meta, true))) continue;
                lanes[k] = (shaped >> k & 1) != 0 ? Of(in shapes[k], pulse) : new global::Tl.KindLanes(1, false, 0) { Pulses = pulse };
                asked |= 1ul << k;
            }
            var build = new global::Tl.KindPackBuild(index.Tables, index.Score, lanes, index.Values, index.PulseValuesTable, null, meta, mixed);
            var tables = Take(build.Build(asked, CellLimit), spans, pulses);
            KindDense.Free(meta);
            KindDense.Free(lanes);
            return tables;
        }

        internal static void Release(PackTables* tables)
        {
            if (tables == null) return;
            global::Tl.KindPack.Free(tables->Source);
            KindDense.Free(tables->Word);
            KindDense.Free(tables->Fields);
            KindDense.Free(tables->Kind);
            KindDense.Free(tables);
        }

        static bool Fits(in KindIndex index, int t, ulong spans)
        {
            if (index.Timelines[t].Duration >= ushort.MaxValue) return false;
            for (var p = index.PairStart[t]; p < index.PairStart[t + 1]; p++)
            {
                var feeder = index.Sec.Feeders + (index.Pairs[p] & 0xffff);
                if (feeder->Trigger == 0 && (spans >> feeder->Kind & 1) == 0) return false;
            }
            return true;
        }

        static global::Tl.KindLanes Of(in global::Tl.KindLanes shape, bool pulse)
            => new global::Tl.KindLanes(shape.Combine, pulse && shape.Linear, shape.Bytes) { Pulses = pulse, Count = shape.Count, List = shape.List };

        static bool Any(in KindIndex index, int kind, uint* meta, bool half)
        {
            ref var values = ref index.Values[kind];
            for (var t = 0; t < index.TimelineCount; t++)
            {
                var at = meta[t] == 0 ? null : (byte*)values.HeadOf((ushort)(t + 1), 0);
                if (at == null) continue;
                for (var end = at + (long)index.Timelines[t].Duration * values.Stride; at != end; at += values.Stride)
                {
                    var bits = *(uint*)at >> values.Shift & 7;
                    if (half ? bits is not (0 or 7) : bits != 0) return true;
                }
            }
            return false;
        }

        static PackTables* Take(global::Tl.KindPack* p, ulong spans, ulong pulses)
        {
            if (p == null) return null;
            Drop(ref p->Frame);
            Drop(ref p->Used);
            Drop(ref p->Edges);
            Drop(ref p->Ticks);
            Drop(ref p->Rise);
            Drop(ref p->Where);
            Drop(ref p->Now);
            Drop(ref p->Cast);
            Drop(ref p->Marked);
            p->Few.Free();
            for (var i = 0; i < 192; i++)
            {
                Drop(ref p->Lists[i].At);
                Drop(ref p->Lists[i].Data);
            }
            var fields = 0;
            for (var k = 0; k < 64; k++) fields = math.max(fields, p->Kind[k].First + p->Kind[k].Count);
            var tables = Zeroed<PackTables>(1);
            *tables = new PackTables
            {
                Timelines = p->Timelines,
                Words = p->Words,
                Floats = p->Floats,
                Cells = p->Cells,
                SpanCells = p->SpanCells,
                Wide = p->Wide,
                Mixed = p->Mixed,
                Kinds = p->Kinds & ~p->Listed,
                Pulses = p->Pulses,
                Walked = p->Listed & p->Pulses,
                Spans = spans,
                First = p->First,
                Duration = p->Duration,
                Span = p->Span,
                Calm = p->Calm,
                CalmAt = p->CalmAt,
                Rows = p->Spans,
                Lifts = p->Lifts,
                Word = Zeroed<PackWordPlan>(p->Words),
                Fields = Zeroed<PackFieldPlan>(fields),
                Kind = Zeroed<PackKindPlan>(64),
                Source = p,
            };
            for (var w = 0; w < p->Words; w++)
            {
                ref var from = ref p->Word[w];
                var top = from.Rank != 0 || from.Marks != 0;
                tables->Word[w] = new PackWordPlan { Sums = from.Sums, Rank = from.Rank, Second = from.Second, Third = from.Third, Key = from.Key, SumCount = from.Slots, HasTop = top, Top = from.Top, Slot = (byte)tables->Slots };
                tables->Slots += from.Slots + (top ? 1 : 0);
            }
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
            }
            for (var k = 0; k < 64; k++)
            {
                ref var from = ref p->Kind[k];
                ref var to = ref tables->Kind[k];
                var listed = (p->Listed >> k & 1) != 0;
                to.First = from.First;
                to.Count = from.Count;
                to.Bytes = from.Bytes;
                to.Marks = listed ? from.Side[1] != 0 ? 1 : 0 : from.Marks;
                for (var m = 0; m < to.Marks; m++)
                {
                    var mark = listed ? from.Side[1] : from.Mark[m];
                    to.Mark[m] = Slot(tables, (ushort)mark);
                    to.Bits[m] = (ushort)(mark >> 16);
                }
            }
            return tables;
        }

        static byte Slot(PackTables* tables, int at)
        {
            var word = tables->Word + (at >> 8);
            return (byte)(word->Slot + ((at & 255) == Marked ? word->SumCount : (at & 255) >> 6));
        }

        static void Drop<T>(ref T* block) where T : unmanaged
        {
            PackMemory.AlignedFree(block);
            block = null;
        }

        static T* Zeroed<T>(int count) where T : unmanaged => (T*)KindDense.Zeroed((long)count * sizeof(T));
    }
}
