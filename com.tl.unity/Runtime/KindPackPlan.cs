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
        const int CellLimit = ushort.MaxValue + 1;

        internal static PackTables* Build(in KindIndex index, global::Tl.KindLanes* shapes, ulong shaped, ulong spans, ulong pulses, bool mixed, ulong* ears, int earCount)
        {
            var meta = Zeroed<uint>(index.TimelineCount);
            var lanes = Zeroed<global::Tl.KindLanes>(64);
            var values = Zeroed<global::Tl.KindValues>(64);
            for (var k = 0; k < index.KindCount; k++) values[k] = index.TakesSpanValues(k) ? index.Values[k] : index.JoinedValues[k];
            for (var t = 0; t < index.TimelineCount; t++)
                if (Fits(in index, t, spans)) meta[t] = index.SpanMeta[t];
            var asked = 0ul;
            for (var kinds = spans | pulses; kinds != 0; kinds &= kinds - 1)
            {
                var k = math.tzcnt(kinds);
                var pulse = (pulses >> k & 1) != 0;
                if (!pulse && (values[k].Data == null || (shaped >> k & 1) == 0 && Any(in index, in values[k], meta, false) || Any(in index, in values[k], meta, true))) continue;
                lanes[k] = (shaped >> k & 1) != 0 ? Of(in shapes[k], pulse) : new global::Tl.KindLanes(1, false, 0) { Pulses = pulse };
                asked |= 1ul << k;
            }
            var build = new global::Tl.KindPackBuild(index.Tables, index.Score, lanes, values, index.PulseValuesTable, null, meta, mixed) { Ears = ears, EarCount = earCount };
            var tables = Take(build.Build(asked, CellLimit), spans);
            KindDense.Free(meta);
            KindDense.Free(lanes);
            KindDense.Free(values);
            return tables;
        }

        internal static void Release(PackTables* tables)
        {
            if (tables == null) return;
            global::Tl.KindPack.Free(tables->Source);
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

        static bool Any(in KindIndex index, in global::Tl.KindValues values, uint* meta, bool half)
        {
            for (var t = 0; t < index.TimelineCount; t++)
            {
                var at = meta[t] == 0 ? null : (byte*)values.HeadOf((ushort)(t + 1), 0);
                if (at == null) continue;
                for (var end = at + (long)index.Timelines[t].Duration * values.Stride; at != end; at += values.Stride)
                {
                    var bits = *(uint*)at >> values.Shift & 7;
                    if (half ? bits != 0 && (bits & 6) != 6 : bits != 0) return true;
                }
            }
            return false;
        }

        static PackTables* Take(global::Tl.KindPack* p, ulong spans)
        {
            if (p == null) return null;
            Drop(ref p->Laps);
            for (var i = 0; i < 192; i++)
            {
                Drop(ref p->Lists[i].At);
                Drop(ref p->Lists[i].Data);
            }
            var tables = Zeroed<PackTables>(1);
            *tables = new PackTables { Source = p, Kinds = p->Kinds & ~p->Listed, Pulses = p->Pulses, Walked = p->Listed & p->Pulses, Spans = spans };
            return tables;
        }

        static void Drop<T>(ref T* block) where T : unmanaged
        {
            PackMemory.AlignedFree(block);
            block = null;
        }

        static T* Zeroed<T>(int count) where T : unmanaged => (T*)KindDense.Zeroed((long)count * sizeof(T));
    }
}
