using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Tl.Unity;
using Unity.Collections;
using Unity.Entities;
using Op = Tl.RequestOp;

namespace KindPure
{
    public struct RvGroup : ISharedComponentData { public int Value; }

    public static unsafe class RvBench
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct Spec { public long Seconds, Nanos; }
        [System.Runtime.InteropServices.DllImport("libc")] static extern int clock_gettime(int id, out Spec spec);
        static double Cpu() { clock_gettime(3, out var s); return s.Seconds * 1e6 + s.Nanos * 1e-3; }
        static Dictionary<string, string> _args;
        static string A(string name, string fallback) => _args.TryGetValue(name, out var v) ? v : fallback;
        static int I(string name, int fallback) => int.Parse(A(name, fallback.ToString()), CultureInfo.InvariantCulture);

        // lines timelines of `ticks` ticks, one looping (or not) timeline each with walk, arc, hit and stat clips
        static byte[] Library(int lines, int ticks, bool loops, int kinds)
        {
            var lib = new Lib();
            var r = new Rand(77);
            for (var i = 0; i < lines; i++)
            {
                var line = new Line { Duration = (uint)(ticks + i % 7), Loops = loops };
                for (var type = 0; type < 4; type++)
                {
                    if ((kinds >> type & 1) == 0) continue;
                    var track = new Track { Type = type, Scale = 1f };
                    var from = r.Of(ticks / 2);
                    track.Clips.Add(new Clip { Start = (uint)from, End = (uint)(from + Math.Max(1, ticks / 2)), F = 1 + i % 5, I = 1 + i % 3, P = (byte)(i % 3) });
                    line.Tracks.Add(track);
                }
                lib.Lines.Add(line);
            }
            return Baker.Bake(lib);
        }

        public static void Run(string[] args)
        {
            _args = args.Select(static a => a.Split('=')).ToDictionary(static a => a[0], static a => a.Length > 1 ? a[1] : "1");
            var lines = I("lines", 500);
            var ticks = I("ticks", 45);
            var loops = I("loops", 1) != 0;
            var library = A("shape", "0") == "1" ? PureShapeBench.Library(PureShapeBench.LiveTracks) : Library(lines, ticks, loops, I("kinds", 15));
            if (A("shape", "0") == "1") lines = 500;
            var warm = I("warm", 100);
            var measure = I("measure", 200);
            foreach (var rowsText in A("rows", "1000").Split(','))
                foreach (var activeText in A("active", "4").Split(','))
                    Cell(library, lines, int.Parse(rowsText), int.Parse(activeText), warm, measure);
        }

        static void Cell(byte[] library, int lines, int rows, int active, int warm, int measure)
        {
            GC.Collect();
            var spread = I("groups", 0);
            var every = I("every", 0);
            var flip = I("flip", 0);
            var restart = I("restart", 0);
            var skip = I("skip", 0);
            var ticks = I("ticks", 45);
            if (A("shape", "0") == "1") ticks = 30;
            var held = StandIn.Heap.LiveBytes;
            using var game = new PureWorld(rows, library, null, false, I("glide", 0) != 0 ? PureRows.Glide : PureRows.Eager, I("dense", 1) != 0);
            if (spread > 0)
                for (var e = 0; e < rows; e++) game.Entities.AddSharedComponent(game.Rows[e], new RvGroup { Value = e / spread });
            var random = new Rand(5);
            var randomly = I("random", 1) != 0;
            for (var e = 0; e < rows; e++)
                for (var k = 0; k < active; k++)
                    game.Start(e, (ushort)(1 + (randomly ? random.Of(lines) : (e * 7 + k * 13) % lines)), (ushort)(randomly ? random.Of(ticks) : (e * 31 + k * 17) % ticks));
            var steps = 0;
            var forward = true;
            game.RequestEvery(every);
            void One()
            {
                if (flip > 0 && steps % flip == flip - 1) forward = !forward;
                if (restart > 0)
                    for (var e = steps % restart; e < rows; e += restart) game.Start(e, (ushort)(1 + random.Of(lines)), 0);
                steps++;
                if (every > 0) game.RequestHandle.Update(game.World.Unmanaged);
                game.Step(forward, true, skip == 0 || steps % skip != 0);
            }
            var setup = "";
            for (var i = 0; i < 4; i++)
            {
                var gc = GC.GetAllocatedBytesForCurrentThread();
                var from = Cpu();
                One();
                setup += (i == 0 ? "" : "/") + ((Cpu() - from) / 1000).ToString("F1", CultureInfo.InvariantCulture) + "ms," + (GC.GetAllocatedBytesForCurrentThread() - gc) / 1024 + "K";
            }
            for (var i = 0; i < warm; i++) One();
            if (I("rev", 0) != 0)
            {
                { var one = game.Entities.GetBuffer<Playback>(game.Rows[0], true)[0]; game.Request(0, Op.Reverse, one.Timeline, 1); }
                var line = "";
                for (var i = 0; i < 5; i++)
                {
                    var gc = GC.GetAllocatedBytesForCurrentThread();
                    var from = Cpu();
                    One();
                    line += (i == 0 ? "" : " / ") + ((Cpu() - from) / 1000).ToString("F2", CultureInfo.InvariantCulture) + "ms," + (GC.GetAllocatedBytesForCurrentThread() - gc) / 1024 + "K";
                }
                Console.WriteLine("RV first reversed playback, next steps: " + line);
            }
            var samples = new double[measure];
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < measure; i++)
            {
                var start = Cpu();
                One();
                samples[i] = Cpu() - start;
            }
            var garbage = GC.GetAllocatedBytesForCurrentThread() - before;
            var mean = samples.Average();
            var top = samples.Max();
            Array.Sort(samples);
            var bytes = StandIn.Heap.LiveBytes - held;
            var extra = "";
#if FUZZ_NEW
            var world = TimelineTicks.Dense(game.Entities).World;
            if (world != null && world->Tables != null)
            {
                long windows = 0, cells = 0; int blocks = 0, live = 0;
                var lanes = 0;
                for (var i = 0; i < Math.Min(world->BlockCount, world->BlockCapacity); i++)
                {
                    var b = world->Blocks + i;
                    if (b->Lanes == 0) continue;
                    blocks++;
                    lanes = b->Lanes;
                    if (b->Window != null) { live++; windows += (long)PackTables.Ahead * world->Tables->Record(b->Lanes); }
                    cells += (long)b->Capacity * b->Lanes * 2;
                }
                var frame = world->Frame == null ? 0 : 2L * world->Tables->Words * world->Tables->Cells + 4L * world->Tables->Floats * world->Tables->Cells;
                extra = " words=" + world->Tables->Words + " slots=" + world->Tables->Slots + " floats=" + world->Tables->Floats + " cells=" + world->Tables->Cells + " spanCells=" + world->Tables->SpanCells + " tables=" + world->Tables->Bytes + " frame=" + frame + " blocks=" + blocks + " windows=" + live + "/" + windows + " columns=" + cells + " lanes=" + lanes;
                bytes += world->Tables->Bytes;
            }
#else
            var index = game.Entities.CreateEntityQuery(typeof(TimelineLibrary)).GetSingleton<TimelineLibrary>().Kinds;
            if (index.Dense != null) extra = " denseTable=" + (index.Dense->Table != null) + " stride=" + index.Dense->Stride + " rows=" + index.Dense->Rows + " bytes=" + 2L * index.Dense->Rows * index.Dense->Stride;
#endif
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "RV rows={0} active={1} median={2:F1} mean={3:F1} max={4:F1} cpu-us p10={12:F1} steps={5} garbage={6} bytes={7} perRow={8:F0} dense={9} hash={10:X16}{11}",
                rows, active, samples[measure / 2], mean, top, setup, garbage, bytes, (double)bytes / rows, game.DenseRows(), game.Hash(), extra, samples[measure / 10]));
        }
    }
}
