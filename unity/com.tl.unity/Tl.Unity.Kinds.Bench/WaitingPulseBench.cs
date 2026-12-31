using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Tl.Gen.Tlb;
using Tl.Unity;
using Unity.Collections;
using Unity.Entities;

namespace KindGame
{
    public static unsafe class WaitingPulseBench
    {
        const int Rows = 20000, Timelines = 4;
        static readonly (int Skipped, int Playbacks)[] Cases = { (0, 1), (0, 4), (2, 1), (2, 4), (3, 4) };

        public static void RunBatch()
        {
            var args = Environment.GetCommandLineArgs();
            var log = Path.Combine(UnityEngine.Application.dataPath, "..", "WaitingPulseBench.log");
            for (var i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-waitLog") log = args[i + 1];
            Unity.Burst.BurstCompiler.Options.EnableBurstCompileSynchronously = true;
            Unity.Burst.BurstCompiler.Options.EnableBurstSafetyChecks = false;
            Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobDebuggerEnabled = false;
            NativeLeakDetection.Mode = NativeLeakDetectionMode.Disabled;
            using var writer = new StreamWriter(log, append: true);
            Row(writer, "env unity=" + UnityEngine.Application.unityVersion + " burst=" + Unity.Burst.BurstCompiler.IsEnabled + " workers=" + Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount);
            var library = Library();
            foreach (var one in Cases) Cell(writer, library, one.Skipped, one.Playbacks);
        }

        static void Row(StreamWriter writer, string text)
        {
            writer.WriteLine("TlWaitingPulses: " + text);
            writer.Flush();
            UnityEngine.Debug.Log("TlWaitingPulses: " + text);
        }

        static byte[] Raw<T>(T value) where T : unmanaged
        {
            var bytes = new byte[sizeof(T)];
            fixed (byte* at = bytes) *(T*)at = value;
            return bytes;
        }

        static byte[] Library()
        {
            var names = new List<string>();
            for (var i = 0; i < Timelines; i++) names.Add("wait" + i.ToString(CultureInfo.InvariantCulture));
            var manifest = LibraryBake.Manifest(names, new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(WalkTrack).Assembly });
            var parts = new List<global::Tl.LibraryPart>();
            for (var i = 0; i < Timelines; i++)
            {
                var timeline = new TypedTimeline { Name = names[i], Duration = 16, Loops = true };
                var hits = new TypedTrack { Name = "hits", Type = typeof(HitTrack), Data = Raw(new HitTrack { Scale = 1f }) };
                var stats = new TypedTrack { Name = "stats", Type = typeof(StatTrack), Data = Raw(new StatTrack { Scale = 1f }) };
                for (uint at = 0; at < 16; at += 2)
                {
                    hits.Clips.Add(new TypedClip { Name = "hit", Type = typeof(HitClip), Start = at, End = at + 1, Data = Raw(new HitClip { Amount = 1 + i }) });
                    stats.Clips.Add(new TypedClip { Name = "stat", Type = typeof(StatClip), Start = at, End = at + 1, Data = Raw(new StatClip { Delta = 1 + i }) });
                }
                timeline.Tracks.Add(hits);
                timeline.Tracks.Add(stats);
                var tlb = LibraryBake.BakeTyped(timeline, manifest);
                parts.Add(new global::Tl.LibraryPart { Name = names[i], Tlb = tlb, Kinds = LibraryBake.KindPayload(names[i], tlb, kinds) });
            }
            return global::Tl.LibraryAssembler.Assemble(parts, 60, global::Tl.LibrarySettings.Default);
        }

        static void Play(KindWorld game, int skipped, int steps)
        {
            for (var s = 0; s < steps; s++)
            {
                for (var i = 0; i < skipped; i++) game.TickHandle.Update(game.World.Unmanaged);
                game.Step();
            }
            game.Entities.CompleteAllTrackedJobs();
        }

        static void Cell(StreamWriter writer, byte[] library, int skipped, int playbacks)
        {
            using var game = new KindWorld(Rows, library);
            for (var e = 0; e < Rows; e++)
            {
                var requests = game.Entities.GetBuffer<TimelineRequest>(game.Rows[e]);
                for (var k = 0; k < playbacks; k++) requests.Add(TimelineRequest.Start(0, (ushort)(k + 1), (ushort)(e & 7)));
            }
            Play(game, skipped, 64);
            var samples = new double[15];
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var run = 0; run < samples.Length; run++)
            {
                var start = Stopwatch.GetTimestamp();
                Play(game, skipped, 32);
                samples[run] = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency / 32;
            }
            var spent = GC.GetAllocatedBytesForCurrentThread() - before;
            Array.Sort(samples);
            long health = 0, stamina = 0;
            for (var row = 0; row < Rows; row++)
            {
                health += game.Health(row);
                stamina += game.Stamina(row);
            }
            Row(writer, string.Format(CultureInfo.InvariantCulture, "skipped={0} playbacks={1} stepMs={2:F4} minMs={3:F4} alloc={4} health={5} stamina={6}", skipped, playbacks, samples[samples.Length / 2], samples[0], spent, health, stamina));
        }
    }
}
