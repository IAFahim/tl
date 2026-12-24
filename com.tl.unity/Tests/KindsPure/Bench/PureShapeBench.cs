using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using Tl.Gen.Tlb;
using Tl.Unity;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;

[module: System.Runtime.CompilerServices.SkipLocalsInit]

namespace KindPure
{
    public static unsafe class PureShapeBench
    {
        const int TimelineCount = 500;
        const int TracksPerTimeline = 16;
        const int ShortestDuration = 30;
        const int DurationSpread = 31;
        const int BlendOverlapTicks = 5;
        public const int LiveTracks = 8;

        public static void RunBatch()
        {
            var args = Environment.GetCommandLineArgs();
            var log = Path.Combine(UnityEngine.Application.dataPath, "..", "PureShapeBench.log");
            var rowsList = "10000,50000";
            var activeList = "40,100";
            var warmup = 40;
            var measure = 16;
            var runs = 5;
            for (var i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-pureLog") log = args[i + 1];
                if (args[i] == "-pureRows") rowsList = args[i + 1];
                if (args[i] == "-pureActive") activeList = args[i + 1];
                if (args[i] == "-pureWarmup") warmup = int.Parse(args[i + 1], CultureInfo.InvariantCulture);
                if (args[i] == "-pureMeasure") measure = int.Parse(args[i + 1], CultureInfo.InvariantCulture);
                if (args[i] == "-pureRuns") runs = int.Parse(args[i + 1], CultureInfo.InvariantCulture);
            }
            Unity.Burst.BurstCompiler.Options.EnableBurstCompileSynchronously = true;
            Unity.Burst.BurstCompiler.Options.EnableBurstSafetyChecks = false;
            Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobDebuggerEnabled = false;
            NativeLeakDetection.Mode = NativeLeakDetectionMode.Disabled;
            using var writer = new StreamWriter(log, append: true);
            Row(writer, "env unity=" + UnityEngine.Application.unityVersion + " burst=" + Unity.Burst.BurstCompiler.IsEnabled + " workers=" + Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount + " threadIndices=" + Unity.Jobs.LowLevel.Unsafe.JobsUtility.ThreadIndexCount + " timelines=" + TimelineCount + " live=" + LiveTracks + " warmup=" + warmup + " measure=" + measure + " runs=" + runs);
            var library = Library(LiveTracks);
            var split = Array.IndexOf(args, "-pureSplit") >= 0;
            var parts = Array.IndexOf(args, "-pureParts") >= 0;
            var every = 0;
            string perfControl = null, perfAck = null;
            for (var i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-pureRequestEvery") every = int.Parse(args[i + 1], CultureInfo.InvariantCulture);
                if (args[i] == "-perfControl") perfControl = args[i + 1];
                if (args[i] == "-perfAck") perfAck = args[i + 1];
            }
            var dense = Array.IndexOf(args, "-pureExplicit") < 0;
            foreach (var rowsText in rowsList.Split(','))
            foreach (var activeText in activeList.Split(','))
            {
                var rows = int.Parse(rowsText, CultureInfo.InvariantCulture);
                var active = int.Parse(activeText, CultureInfo.InvariantCulture);
                if (parts) Parts(writer, library, rows, active, warmup, dense);
                else if (split) Split(writer, library, rows, active, warmup, measure, dense, perfControl, perfAck);
                else Cell(writer, library, rows, active, warmup, measure, runs, every, dense);
            }
        }

        static void Perf(string control, string ack, string command)
        {
            if (control == null || ack == null) return;
            File.AppendAllText(control, command + "\n");
            using var reply = new StreamReader(ack);
            reply.ReadLine();
        }

        static void Split(StreamWriter writer, byte[] library, int rows, int active, int warmup, int measure, bool dense, string perfControl, string perfAck)
        {
            using var game = World(library, rows, active, dense);
            for (var i = 0; i <= warmup; i++) game.Step();
            game.Entities.CompleteAllTrackedJobs();
            var parts = new double[3];
            var samples = new double[3][];
            for (var s = 0; s < 3; s++) samples[s] = new double[measure];
            Perf(perfControl, perfAck, "enable");
            for (var i = 0; i < measure; i++)
            {
                game.StepEachSystemCompleted(parts);
                for (var s = 0; s < 3; s++) samples[s][i] = parts[s] * 1000.0 / Stopwatch.Frequency;
            }
            Perf(perfControl, perfAck, "disable");
            for (var s = 0; s < 3; s++) Array.Sort(samples[s]);
            Row(writer, string.Format(CultureInfo.InvariantCulture, "split rows={0} active={1} dense={2} denseRows={3} precombined={4} tickMs={5:F3} movementMs={6:F3} vitalsMs={7:F3} tickMeanMs={8:F4} movementMeanMs={9:F4}",
                rows, active, dense, game.DenseRows(), game.Precombined("KindPure.Locomotion") && game.Precombined("KindPure.Lift"), samples[0][measure / 2], samples[1][measure / 2], samples[2][measure / 2], Mean(samples[0]), Mean(samples[1])));
            Row(writer, Memory(game, rows, active, dense));
        }

        [BurstCompile(CompileSynchronously = true)]
        struct PartsJob : IJobChunk
        {
            public KindPackView Pack;
            [ReadOnly] public ComponentTypeHandle<TimelineDenseChunk> DenseChunkHandle;
            [ReadOnly] public BufferTypeHandle<Playback> PlaybackHandle;
            [NativeDisableUnsafePtrRestriction] public ulong* Sum;
            public v128 Asked;
            public int Speed, Lift, Depth, Rounds;

            public void Execute(in ArchetypeChunk chunk, int index, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                for (var i = 0; i < Rounds; i++) *Sum += Once(in chunk);
            }

            [global::Unity.Burst.CompilerServices.SkipLocalsInit]
            [MethodImpl(MethodImplOptions.NoInlining)]
            ulong Once(in ArchetypeChunk chunk)
            {
                if (!Pack.Begin(in chunk, ref DenseChunkHandle, ref PlaybackHandle, out var rows)) return 0;
                if (Depth == 0) return rows.Rows0;
                var room = stackalloc byte[rows.Room];
                rows.Load(in chunk, ref PlaybackHandle, room);
                if (Depth == 1) return rows.Rows0;
                v128 speeds = rows.Hits(Speed, Asked), lifts = rows.Hits(Lift, Asked);
                var sum = speeds.ULong0 ^ speeds.ULong1 ^ lifts.ULong0 ^ lifts.ULong1;
                if (Depth == 2) return sum;
                v128 fast = rows.Listed(Speed, Asked), high = rows.Listed(Lift, Asked);
                sum += fast.ULong0 ^ fast.ULong1 ^ high.ULong0 ^ high.ULong1;
                if (Depth == 3) return sum;
                var values = stackalloc Speed[128];
                rows.Read(Speed, speeds, values);
                sum += ((ulong*)values)[7];
                if (Depth == 4) return sum;
                var rises = stackalloc float[128];
                rows.Read(Lift, lifts, rises);
                return sum + ((ulong*)rises)[7];
            }
        }

        [BurstCompile(CompileSynchronously = true)]
        struct ZeroJob : Unity.Jobs.IJob
        {
            [NativeDisableUnsafePtrRestriction] public ulong* Sum;
            public int Mode, Rounds;

            [global::Unity.Burst.CompilerServices.SkipLocalsInit]
            public void Execute()
            {
                var lane = stackalloc ushort[96];
                for (var i = 0; i < 96; i++) lane[i] = (ushort)(i * 7919);
                lane = (ushort*)((ulong)lane + 63 & ~63ul);
                for (var i = 0ul; i < (ulong)Rounds; i++)
                    *Sum += Mode == 0 ? Module(i) : Mode == 1 ? Net(i) : Mode == 2 ? Burst(i) : Mode == 3 ? Clear(i)
                        : Mode == 4 ? Most(lane, (uint)i | 0x40000, 16) : Mode == 5 ? Most(lane, (uint)i | 0x40000, 64) : Mode == 6 ? Packs(lane, (uint)i | 0x40000, 16) : Packs(lane, (uint)i | 0x40000, 64);
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            static ulong Most(ushort* lane, uint mark, int lanes)
            {
                var has = 0ul;
                var bits = System.Runtime.Intrinsics.Vector256.Create((ushort)(mark >> 16));
                for (var i = 0; i < lanes; i += 16) has |= (ulong)System.Runtime.Intrinsics.Vector256.ExtractMostSignificantBits(System.Runtime.Intrinsics.Vector256.Equals(System.Runtime.Intrinsics.Vector256.Load(lane + i) & bits, default)) << i;
                return ~has;
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            static ulong Packs(ushort* lane, uint mark, int lanes)
            {
                var has = 0ul;
                if (!System.Runtime.Intrinsics.X86.Avx2.IsSupported) return 0;
                var bits = System.Runtime.Intrinsics.Vector256.Create((ushort)(mark >> 16));
                for (var i = 0; i < lanes; i += 32)
                {
                    System.Runtime.Intrinsics.Vector256<short> x = System.Runtime.Intrinsics.Vector256.AsInt16(System.Runtime.Intrinsics.Vector256.Equals(System.Runtime.Intrinsics.Vector256.Load(lane + i) & bits, default)), y = System.Runtime.Intrinsics.Vector256.AsInt16(System.Runtime.Intrinsics.Vector256.Equals(System.Runtime.Intrinsics.Vector256.Load(lane + i + 16) & bits, default));
                    has |= (ulong)(uint)System.Runtime.Intrinsics.X86.Avx2.MoveMask(System.Runtime.Intrinsics.Vector256.AsByte(System.Runtime.Intrinsics.X86.Avx2.Permute4x64(System.Runtime.Intrinsics.Vector256.AsInt64(System.Runtime.Intrinsics.X86.Avx2.PackSignedSaturate(x, y)), 0xD8))) << i;
                }
                return ~has;
            }

            static ulong Use(byte* room, ulong i)
            {
                for (var k = 1ul; k < 5; k++) room[i * k * 7 & 4095] = (byte)k;
                return room[i * 13 & 4095];
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            static ulong Module(ulong i)
            {
                var room = stackalloc byte[4096];
                return Use(room, i);
            }

            [System.Runtime.CompilerServices.SkipLocalsInit]
            [MethodImpl(MethodImplOptions.NoInlining)]
            static ulong Net(ulong i)
            {
                var room = stackalloc byte[4096];
                return Use(room, i);
            }

            [global::Unity.Burst.CompilerServices.SkipLocalsInit]
            [MethodImpl(MethodImplOptions.NoInlining)]
            static ulong Burst(ulong i)
            {
                var room = stackalloc byte[4096];
                return Use(room, i);
            }

            [global::Unity.Burst.CompilerServices.SkipLocalsInit]
            [MethodImpl(MethodImplOptions.NoInlining)]
            static ulong Clear(ulong i)
            {
                var room = stackalloc byte[4096];
                UnsafeUtility.MemClear(room, 4096);
                return Use(room, i);
            }
        }

        static void Zero(StreamWriter writer)
        {
            var sum = 0ul;
            var text = "zero";
            for (var mode = 0; mode < 8; mode++)
            {
                var best = double.MaxValue;
                for (var take = 0; take < 15; take++)
                {
                    var start = Stopwatch.GetTimestamp();
                    Unity.Jobs.IJobExtensions.Run(new ZeroJob { Sum = &sum, Mode = mode, Rounds = 20000 });
                    best = Math.Min(best, (Stopwatch.GetTimestamp() - start) * 1e9 / Stopwatch.Frequency / 20000);
                }
                text += string.Format(CultureInfo.InvariantCulture, " {0}={1:F1}", new[] { "module", "net", "burst", "clear", "most16", "most64", "packs16", "packs64" }[mode], best);
            }
            Row(writer, text);
        }

        static void Parts(StreamWriter writer, byte[] library, int rows, int active, int warmup, bool dense)
        {
            using var game = World(library, rows, active, dense);
            for (var i = 0; i <= warmup; i++) game.Step();
            var entities = game.Entities;
            entities.CompleteAllTrackedJobs();
            using var published = entities.CreateEntityQuery(ComponentType.ReadOnly<TimelineLibrary>());
            using var clock = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineDense>().WithOptions(EntityQueryOptions.IncludeSystems).Build(entities);
            using var chunks = new EntityQueryBuilder(Allocator.Temp).WithAll<Playback, LocomotionEntry>().Build(entities);
            var index = published.GetSingleton<TimelineLibrary>().Kinds;
            var sum = 0ul;
            var job = new PartsJob
            {
                Pack = KindPackView.Of(in clock, in index, true, 0),
                DenseChunkHandle = entities.GetComponentTypeHandle<TimelineDenseChunk>(true),
                PlaybackHandle = entities.GetBufferTypeHandle<Playback>(true),
                Sum = &sum,
                Speed = index.KindOf(KindIndex.IdOf("KindPure.Locomotion")),
                Lift = index.KindOf(KindIndex.IdOf("KindPure.Lift")),
                Rounds = 50,
            };
            var count = chunks.CalculateChunkCount();
            Zero(writer);
            foreach (var asked in new[] { new v128(~0ul, ~0ul), new v128(~0ul, 0ul), new v128(0ul, ~0ul) })
            {
                var text = "";
                job.Asked = asked;
                for (job.Depth = 0; job.Depth < 6; job.Depth++)
                {
                    var best = double.MaxValue;
                    for (var take = 0; take < 15; take++)
                    {
                        var start = Stopwatch.GetTimestamp();
                        job.Run(chunks);
                        best = Math.Min(best, (Stopwatch.GetTimestamp() - start) * 1e9 / Stopwatch.Frequency / count / job.Rounds);
                    }
                    text += string.Format(CultureInfo.InvariantCulture, " {0}={1:F1}", new[] { "begin", "load", "hits", "listed", "speed", "lift" }[job.Depth], best);
                }
                Row(writer, string.Format(CultureInfo.InvariantCulture, "parts rows={0} active={1} chunks={2} words={3} nsPerChunk{4} sum={5:X}", rows, active, count, asked.ULong1 == 0 ? "first" : asked.ULong0 == 0 ? "last" : "both", text, sum));
            }
        }

        static double Mean(double[] sorted)
        {
            var kept = sorted.Length - sorted.Length / 50;
            var sum = 0.0;
            for (var i = 0; i < kept; i++) sum += sorted[i];
            return sum / kept;
        }

        static void Row(StreamWriter writer, string text)
        {
            var line = "TlPureShape: " + text;
            writer.WriteLine(line);
            writer.Flush();
            UnityEngine.Debug.Log(line);
        }

        static int DurationOf(int timeline) => ShortestDuration + timeline * 7 % DurationSpread;

        static bool Blends(int track) => track < 4 || track == 8 || track == 9;

        static uint Next(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        static byte[] Raw<T>(T value) where T : unmanaged
        {
            var bytes = new byte[sizeof(T)];
            fixed (byte* at = bytes) *(T*)at = value;
            return bytes;
        }

        public static byte[] Library(int liveTracks)
        {
            var names = new List<string>();
            for (var i = 0; i < TimelineCount; i++) names.Add("shape" + (i + 1).ToString("D4", CultureInfo.InvariantCulture));
            var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(WalkTrack).Assembly });
            var parts = new List<global::Tl.LibraryPart>();
            var state = 0x9E3779B9u;
            for (var i = 0; i < TimelineCount; i++)
            {
                var duration = DurationOf(i);
                var timeline = new TypedTimeline { Name = names[i], Duration = (uint)duration, Loops = true };
                for (var track = 0; track < TracksPerTimeline; track++)
                {
                    var covered = Math.Max(1, duration * liveTracks / TracksPerTimeline);
                    var start = Next(ref state) % (uint)(duration - covered + 1);
                    var end = start + (uint)covered;
                    var split = Blends(track) && covered >= 2 * BlendOverlapTicks - 1;
                    var firstEnd = split ? start + (uint)((covered + BlendOverlapTicks) / 2) : end;
                    var secondStart = firstEnd - BlendOverlapTicks;
                    var seed = i + track;
                    var typed = new TypedTrack { Name = "t" + track };
                    if (track < 8)
                    {
                        typed.Type = typeof(ArcTrack);
                        typed.Data = Raw(new ArcTrack { Scale = 1f });
                        typed.Clips.Add(new TypedClip { Type = typeof(ArcClip), Start = start, End = firstEnd, Data = Raw(new ArcClip { Velocity = 1 + seed % 5 }) });
                        if (split) typed.Clips.Add(new TypedClip { Type = typeof(ArcClip), Start = secondStart, End = end, Data = Raw(new ArcClip { Velocity = 1 + (seed + 2) % 5 }) });
                    }
                    else if (track < 12)
                    {
                        var priority = (byte)(seed % 3);
                        typed.Type = typeof(WalkTrack);
                        typed.Data = Raw(new WalkTrack { Scale = 1f });
                        var walk = Raw(new WalkClip { Speed = 1 + priority, Priority = priority });
                        typed.Clips.Add(new TypedClip { Type = typeof(WalkClip), Start = start, End = firstEnd, Data = walk });
                        if (split) typed.Clips.Add(new TypedClip { Type = typeof(WalkClip), Start = secondStart, End = end, Data = walk });
                    }
                    else if (track < 14)
                    {
                        typed.Type = typeof(HitTrack);
                        typed.Data = Raw(new HitTrack { Scale = 1f });
                        typed.Clips.Add(new TypedClip { Type = typeof(HitClip), Start = start, End = end, Data = Raw(new HitClip { Amount = 1 + seed % 5 }) });
                    }
                    else
                    {
                        typed.Type = typeof(StatTrack);
                        typed.Data = Raw(new StatTrack { Scale = 1f });
                        typed.Clips.Add(new TypedClip { Type = typeof(StatClip), Start = start, End = end, Data = Raw(new StatClip { Delta = 1 + seed % 3 }) });
                    }
                    timeline.Tracks.Add(typed);
                }
                var tlb = LibraryBake.BakeTyped(timeline, manifest);
                parts.Add(new global::Tl.LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds) });
            }
            return global::Tl.LibraryAssembler.Assemble(parts, 60, global::Tl.LibrarySettings.Default);
        }

        static string Memory(PureWorld game, int rows, int active, bool dense)
        {
            var entities = game.Entities;
            entities.CompleteAllTrackedJobs();
            var archetype = entities.GetChunk(game.Rows[0]).Archetype;
            var capacity = archetype.ChunkCapacity;
            var sample = Math.Min(rows, 4096);
            long heap = 0;
            for (var i = 0; i < sample; i++)
            {
                var row = game.Rows[(long)i * rows / sample];
                heap += Spilled(entities.GetBuffer<Tl.Unity.Playback>(row, true).Capacity, 4, 8);
                heap += Spilled(entities.GetBuffer<Tl.Unity.TimelineRequest>(row, true).Capacity, 4, sizeof(Tl.Unity.TimelineRequest));
                heap += Spilled(entities.GetBuffer<LocomotionEntry>(row, true).Capacity, LocomotionKind.InlineCapacity, sizeof(LocomotionEntry));
                heap += Spilled(entities.GetBuffer<LiftEntry>(row, true).Capacity, LiftKind.InlineCapacity, sizeof(LiftEntry));
                heap += Spilled(entities.GetBuffer<StatChangeEntry>(row, true).Capacity, StatChangeKind.InlineCapacity, sizeof(StatChangeEntry));
                heap += Spilled(entities.GetBuffer<DamageEntry>(row, true).Capacity, DamageKind.InlineCapacity, sizeof(DamageEntry));
            }
            return string.Format(CultureInfo.InvariantCulture, "memory rows={0} active={1} dense={2} chunkCapacity={3} chunkBytesPerRow={4:F1} heapBytesPerRow={5:F1}", rows, active, dense, capacity, 16384.0 / capacity, (double)heap / sample);
        }

        static long Spilled(int capacity, int inline, int element) => capacity > inline ? (long)capacity * element : 0;

        public static PureWorld World(byte[] library, int rows, int active, bool dense = true)
        {
            var game = new PureWorld(rows, library, dense);
            for (var e = 0; e < rows; e++)
                for (var k = 0; k < active; k++)
                    game.Start(e, (ushort)(1 + (e * 7 + k * 13) % TimelineCount), (ushort)((e * 31 + k * 17) % ShortestDuration));
            return game;
        }

        public static ulong Play(byte[] library, int rows, int active, int steps, out bool precombined)
        {
            using var game = World(library, rows, active);
            for (var i = 0; i < steps; i++) game.Step();
            precombined = game.Precombined("KindPure.Locomotion") && game.Precombined("KindPure.Lift");
            return game.Hash();
        }

        static void Cell(StreamWriter writer, byte[] library, int rows, int active, int warmup, int measure, int runs, int every, bool dense)
        {
            var medians = new List<double>();
            var means = new List<double>();
            var hash = 0ul;
            long allocated = 0;
            double setupMs = 0;
            var precombined = false;
            var requestHeap = 0;
            var chunkCapacity = 0;
            for (var run = 0; run < runs; run++)
            {
                var setup = Stopwatch.StartNew();
                using var game = World(library, rows, active, dense);
                game.RequestEvery(every);
                game.Step();
                game.Entities.CompleteAllTrackedJobs();
                setupMs = setup.Elapsed.TotalMilliseconds;
                for (var i = 0; i < warmup; i++) game.Step();
                game.Entities.CompleteAllTrackedJobs();
                var samples = new double[measure];
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < measure; i++)
                {
                    var start = Stopwatch.GetTimestamp();
                    game.Step();
                    game.Entities.CompleteAllTrackedJobs();
                    samples[i] = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                }
                var spent = GC.GetAllocatedBytesForCurrentThread() - before;
                allocated = Math.Max(allocated, spent);
                Array.Sort(samples);
                medians.Add(samples[measure / 2]);
                means.Add(Mean(samples));
                requestHeap = game.RequestHeapBytes(4096);
                chunkCapacity = game.Entities.GetChunk(game.Rows[0]).Archetype.ChunkCapacity;
                hash = game.Hash();
                precombined = game.Precombined("KindPure.Locomotion") && game.Precombined("KindPure.Lift");
            }
            medians.Sort();
            means.Sort();
            var ms = medians[medians.Count / 2];
            Row(writer, string.Format(CultureInfo.InvariantCulture, "cell rows={0} active={1} requestEvery={10} dense={13} precombined={2} stepMs={3:F3} minMs={4:F3} maxMs={5:F3} nsPerActive={6:F2} setupMs={7:F0} alloc={8} chunkCapacity={11} requestHeapBytesPerRow={12} meanMs={14:F4} hash={9:X16}",
                rows, active, precombined, ms, medians[0], medians[medians.Count - 1], ms * 1e6 / ((double)rows * active), setupMs, allocated, hash, every, chunkCapacity, requestHeap, dense, means[means.Count / 2]));
        }
    }
}
