using System;
using System.Globalization;
using System.IO;
using KindPure;
using Unity.Collections;
using Unity.Jobs.LowLevel.Unsafe;

namespace RewindBench
{
    public static class Bench
    {
        public static void Run()
        {
            Unity.Burst.BurstCompiler.Options.EnableBurstCompileSynchronously = true;
            Unity.Burst.BurstCompiler.Options.EnableBurstSafetyChecks = false;
            JobsUtility.JobDebuggerEnabled = false;
            NativeLeakDetection.Mode = NativeLeakDetectionMode.Disabled;
            using var writer = new StreamWriter(Arg("-rewindLog", "RewindBench.log"), true);
            var library = PureShapeBench.Library(PureShapeBench.LiveTracks);
            RewindShapeBench.Cell(library, 200, 4, 2, 2, 320);
            foreach (var shape in Arg("-rewindShapes", "10000/4/20/10/2001").Split(','))
                foreach (var workers in Arg("-rewindWorkers", "11,0").Split(','))
                {
                    var parts = Array.ConvertAll(shape.Split('/'), part => int.Parse(part, CultureInfo.InvariantCulture));
                    JobsUtility.JobWorkerCount = Math.Min(int.Parse(workers, CultureInfo.InvariantCulture), JobsUtility.JobWorkerMaximumCount);
                    var line = RewindShapeBench.Cell(library, parts[0], parts[1], parts[2], parts[3], parts[4]);
                    writer.WriteLine(line);
                    writer.Flush();
                    UnityEngine.Debug.Log(line);
                    GC.Collect();
                }
        }

        static string Arg(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
        }
    }
}
