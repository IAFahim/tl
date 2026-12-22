using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Tl;

namespace EventDriven;

public static unsafe class Bench
{
    static string[] _args = [];

    static string Arg(string name, string fallback)
    {
        var at = Array.IndexOf(_args, name);
        return at >= 0 && at + 1 < _args.Length ? _args[at + 1] : fallback;
    }

    static int Number(string name, int fallback) => int.Parse(Arg(name, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);

    public static int Run(string[] args)
    {
        _args = args;
        var shape = new Shape(Arg("--name", "kindshape"), Number("--timelines", 500), Number("--scale", 1), Arg("--lifts", "whole"), Arg("--ends", "loop"),
            Number("--lift", 8), Number("--walk", 4), Number("--hit", 2), Number("--stat", 2));
        var entities = Number("--rows", 10000);
        var slots = Number("--active", 40);
        var timelines = Shapes.Build(shape);
        var certified = SumCertificate.For(timelines, slots);
        var sum = Arg("--sum", "auto") switch { "float" => SumMode.Float, "double" => SumMode.Double, "refold" => SumMode.Refold, _ => certified };
        if (sum == SumMode.Double) Cell(shape, new PureTables<double>(timelines, sum), entities, slots);
        else Cell(shape, new PureTables<float>(timelines, sum), entities, slots);
        return 0;

        void Cell<TSum>(Shape s, PureTables<TSum> tables, int rows, int active) where TSum : unmanaged, INumber<TSum> => Measure(s, timelines, tables, rows, active, certified);
    }

    static void Begin(IArm arm, Shape shape, int entities, int slots, string starts, ushort[] playing)
    {
        var random = new Random(12345);
        for (var e = 0; e < entities; e++)
            for (var k = 0; k < slots; k++)
            {
                var timeline = starts == "pattern" ? (e * 7 + k * 13) % shape.Timelines : random.Next(shape.Timelines);
                var at = starts == "pattern" ? (e * 31 + k * 17) % 30 : starts == "sync" ? 0 : random.Next(Shapes.DurationOf(shape, timeline));
                arm.Start(e, (ushort)(timeline + 1), at);
                if (playing.Length != 0) playing[e * slots + k] = (ushort)(timeline + 1);
            }
    }

    static void Measure<TSum>(Shape shape, List<Tl.Gen.Tlb.TypedTimeline> timelines, PureTables<TSum> tables, int entities, int slots, SumMode certified) where TSum : unmanaged, INumber<TSum>
    {
        var starts = Arg("--starts", "random");
        var only = Arg("--only", "both");
        var rounds = Number("--rounds", 7);
        var measure = Number("--measure", 16);
        var warmup = Number("--warmup", 48);
        var fit = entities * (long)slots / tables.Rows / 40;
        var shift = Number("--tile", entities <= 1 << 16 || fit <= 1 ? 30 : Math.Max(16, BitOperations.Log2((uint)(entities / fit - 1)) + 1));
        var library = only == "edge" ? [] : Shapes.Bake(timelines);
        using var workers = Number("--workers", 1) > 1 ? new TlWorkers(Number("--workers", 1)) : null;
        var arms = new List<(string Name, IArm Arm, List<double> All, List<double> Medians, double Setup, long Resident, ushort[] Playing)>();
        EdgeArm<TSum>? edge = null;
        var churn = Number("--churn", 0);
        var room = slots + (churn == 0 ? 0 : 8);
        foreach (var name in new[] { "today", "edge", "wheel" })
        {
            if (only != "both" && !only.Split(',').Contains(name) || only == "both" && name == "wheel") continue;
            var before = Resident();
            var playing = churn == 0 ? [] : new ushort[entities * slots];
            var clock = Stopwatch.StartNew();
            IArm arm = name == "today" ? new TodayArm(library, entities, room, false) : name == "wheel" ? new WheelArm<TSum>(tables, entities, slots) : edge = new EdgeArm<TSum>(tables, entities, room, shift, false);
            Begin(arm, shape, entities, slots, starts, playing);
            arm.Step(workers);
            var setup = clock.Elapsed.TotalMilliseconds;
            for (var i = 0; i < warmup; i++) arm.Step(workers);
            arms.Add((name, arm, [], [], setup, Resident() - before, playing));
        }
        if (edge != null) edge.Schedule.Held.Wide = Arg("--apply", "wide") == "wide";
        long allocated = 0;
        for (var round = 0; round < rounds; round++)
            foreach (var arm in arms)
            {
                var random = new Random(round);
                arm.Arm.Step(workers);
                arm.Arm.Step(workers);
                var samples = new double[measure];
                var held = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < measure; i++)
                {
                    var from = Stopwatch.GetTimestamp();
                    for (var c = 0; c < churn; c++) Replace(arm.Arm, random, entities, slots, shape, arm.Playing);
                    arm.Arm.Step(workers);
                    samples[i] = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
                }
                allocated = Math.Max(allocated, GC.GetAllocatedBytesForCurrentThread() - held);
                arm.All.AddRange(samples);
                Array.Sort(samples);
                arm.Medians.Add(samples[measure / 2]);
            }
        var differ = arms.Count == 2 ? Differences(arms[0].Arm, arms[1].Arm, entities) : "single";
        var active = (double)entities * slots;
        var text = new System.Text.StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"cell shape={shape.Name} scale={shape.Scale} timelines={shape.Timelines} lifts={shape.Lifts} ends={shape.Ends} starts={starts} churn={churn} rows={entities} active={slots} workers={workers?.WorkerCount ?? 1}");
        var typical = new double[3];
        for (var a = 0; a < arms.Count; a++)
        {
            var arm = arms[a];
            arm.Medians.Sort();
            arm.All.Sort();
            typical[a] = arm.Medians[arm.Medians.Count / 2];
            if (arm.Arm is WheelArm<TSum> wheel) text.Append(CultureInfo.InvariantCulture, $" | wheelBytes={wheel.NativeBytes / active:F2}");
            text.Append(CultureInfo.InvariantCulture, $" | {arm.Name} ms={typical[a]:F3} range={arm.Medians[0]:F3}-{arm.Medians[^1]:F3} p99={arm.All[arm.All.Count * 99 / 100]:F3} max={arm.All[^1]:F3} ns/active={typical[a] * 1e6 / active:F3} setupMs={arm.Setup:F0} residentPerRow={arm.Resident / entities}");
        }
        if (edge != null)
        {
            for (var i = 0; i < 64; i++) { edge.Schedule.Step(); edge.Schedule.Measure(); }
            var schedule = edge.Schedule;
            text.Append(CultureInfo.InvariantCulture, $" | sum={tables.Mode} certified={certified} tiles={schedule.TileCount} visitsPerActive={schedule.Visits / 64.0 / active:F4} listsPerStep={schedule.Crossed / 64} edges={tables.EdgeSets.Sum(static s => s.Ticks.Length) / 2} playbackBytes={schedule.NativeBytes / active:F2} heldBytesPerRow={(double)schedule.Held.EntityBytes / entities:F1} sharedBytes={schedule.Held.SharedBytes}");
        }
        if (arms.Count == 2) text.Append(CultureInfo.InvariantCulture, $" | faster={typical[0] / typical[1]:F1}x");
        text.Append(CultureInfo.InvariantCulture, $" alloc={allocated} {differ}");
        Console.WriteLine(text.ToString());
        foreach (var arm in arms) arm.Arm.Dispose();
    }

    static void Replace(IArm arm, Random random, int entities, int slots, Shape shape, ushort[] playing)
    {
        var entity = random.Next(entities);
        ref var held = ref playing[entity * slots + random.Next(slots)];
        arm.Stop(entity, held);
        held = (ushort)(1 + random.Next(shape.Timelines));
        var at = random.Next(Shapes.DurationOf(shape, held - 1));
        if (!arm.HasRoom(entity)) throw new InvalidOperationException("The prototype holds a fixed number of slots per entity.");
        arm.Start(entity, held, at);
    }

    static string Differences(IArm today, IArm edge, int entities)
    {
        var a = today.Columns;
        var b = edge.Columns;
        long different = 0;
        var worst = 0d;
        for (var e = 0; e < entities; e++)
        {
            if (a.Health[e].Value != b.Health[e].Value || a.Stamina[e].Value != b.Stamina[e].Value || BitConverter.SingleToInt32Bits(a.Motion[e].X) != BitConverter.SingleToInt32Bits(b.Motion[e].X))
                return $"MISMATCH at entity {e}";
            if (BitConverter.SingleToInt32Bits(a.Motion[e].Y) == BitConverter.SingleToInt32Bits(b.Motion[e].Y)) continue;
            different++;
            worst = Math.Max(worst, Math.Abs((double)a.Motion[e].Y - b.Motion[e].Y) / Math.Max(1e-9, Math.Abs(a.Motion[e].Y)));
        }
        return different == 0 ? "identical" : "ydiffers=" + different + " worstRelative=" + worst.ToString("E2", CultureInfo.InvariantCulture);
    }

    [DllImport("libc", EntryPoint = "malloc_trim")] static extern int Trim(nuint pad);

    static long Resident()
    {
        if (OperatingSystem.IsLinux()) Trim(0);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        foreach (var line in File.ReadLines("/proc/self/status"))
            if (line.StartsWith("RssAnon:", StringComparison.Ordinal))
                return long.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1], CultureInfo.InvariantCulture) * 1024;
        return -1;
    }
}
