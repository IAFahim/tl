using System.Runtime.InteropServices;
using Tl;
using static KernReview.Program;
namespace KernReview;

static unsafe class Cues
{
    static T* New<T>(long n) where T : unmanaged => (T*)NativeMemory.AllocZeroed((nuint)Math.Max(1, n) * (nuint)sizeof(T));

    public static void Run()
    {
        foreach (var many in new[] { 1, 255, 256, 257, 300 })
        {
            const int T = 3, D = 8;
            var tls = New<LibraryTimeline>(T);
            var meta = New<uint>(T);
            var pulse = New<int>(T);
            var score = new KindScore { CellBase = New<int>(T + 1), TimelineCount = T, Masks = New<LibraryKindTimeline>(T), Cells = T * D, Start = New<int>(T * D + 1) };
            for (var t = 0; t < T; t++) { (tls[t].Duration, meta[t], pulse[t], score.CellBase[t], score.Masks[t].KindMask) = (D, D | 0x8000_0000u, int.MinValue, t * D, 1); }
            var per = new int[T * D];
            for (var c = 0; c < per.Length; c++) { per[c] = c == 5 ? many : 1; score.Start[c + 1] = score.Start[c] + per[c]; }
            score.Spans = New<KindSpan>(score.Start[T * D]);
            var steps = New<LibraryStep>(1);
            steps->WindowEnd = D;
            for (var n = 0; n < score.Start[T * D]; n++) score.Spans[n].Step = steps;
            var lanes = New<KindLanes>(64);
            lanes[0] = new KindLanes(1, false, 4) { Lists = 2 };
            int zero = 0;
            lanes[0].Add(&zero, &zero, 4);
            var values = New<KindValues>(64);
            var stride = 12;
            values[0].Row = New<int>(T);
            for (var t = 0; t < T; t++) values[0].Row[t] = t * D;
            values[0].Data = New<byte>(T * D * stride); (values[0].Stride, values[0].Front, values[0].Back, values[0].TimelineCount) = (stride, 4, 8, T);
            for (var r = 0; r < T * D; r++) { *(uint*)(values[0].Data + r * stride) = 7; *(int*)(values[0].Data + r * stride + 4) = *(int*)(values[0].Data + r * stride + 8) = per[r]; }
            var routes = New<ushort>(256);
            var tables = new KindTables { Timelines = tls, TimelineCount = T, PulseBase = pulse, PulseBits = New<byte>(1), PulseMasks = New<ulong>(2) };
            var build = new KindPackBuild(tables, score, lanes, values, New<KindPulseValues>(64), New<KindPulseValues>(128), meta, false) { Routes = [routes], Bound = 1 };
            var p = build.Build(1, 65536);
            var has = p->Kind[0].Side[2] != 0;
            int lost = 0;
            for (var t = 0; t < T; t++)
                for (var tick = 0; tick < D; tick++)
                    if (has && p->Lists[KindStore.Listing(0, 2)].At[p->Span[t] + tick] == 0) lost++;
            Check("cue rows present", !has || lost == 0, () => $"{many} clips on one tick: the kind says it has cues, but {lost} of {T * D} ticks with clips hold none");
            KindPack.Free(p);
        }
    }
}
