using System.Globalization;
using KindPure;

namespace EventDriven;

public static unsafe class Check
{
    public static int Run(string[] args)
    {
        var steps = 1500;
        var failures = 0;
        var seeds = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 3;
        foreach (var ends in args.Length > 1 ? [args[1]] : new[] { "loop", "finite", "chain" })
            foreach (var lifts in new[] { "whole", "fraction", "curve" })
                foreach (var ops in new[] { false, true })
                    foreach (var slots in new[] { 3, 24 })
                    {
                        var shape = new Shape("check", 60, 1, lifts, ends);
                        var timelines = Shapes.Build(shape);
                        var library = Shapes.Bake(timelines);
                        var certified = SumCertificate.For(timelines, slots);
                        foreach (var mode in new[] { SumMode.Float, SumMode.Double, SumMode.Refold })
                        {
                            if (mode == SumMode.Float && certified != SumMode.Float) continue;
                            for (var seed = 1; seed <= seeds; seed++)
                            {
                                using var workers = seed % 3 == 0 ? new Tl.TlWorkers(3) : null;
                                using var today = new TodayArm(library, 200, slots, true);
                                using IArm edge = mode == SumMode.Double
                                    ? new EdgeArm<double>(new PureTables<double>(timelines, mode), 200, slots, 6 + seed, true)
                                    : new EdgeArm<float>(new PureTables<float>(timelines, mode), 200, slots, 6 + seed, true);
                                var line = Compare(today, edge, 200, slots, shape.Timelines, steps, ops, seed, mode == SumMode.Double && lifts == "fraction", ends != "chain", ends != "chain" && seed % 2 == 0, workers);
                                if (line.StartsWith("FAIL", StringComparison.Ordinal)) failures++;
                                Console.WriteLine($"ends={ends} lifts={lifts} ops={ops} slots={slots} sum={mode} certified={certified} seed={seed} {line}");
                            }
                        }
                    }
        Console.WriteLine(failures == 0 ? "ALL EQUAL" : $"{failures} FAILED");
        return failures == 0 ? 0 : 1;
    }

    static string Compare(IArm today, IArm edge, int entities, int slots, int timelines, int steps, bool ops, int seed, bool rounds, bool reverses, bool turns, Tl.TlWorkers? workers)
    {
        var random = new Random(seed * 7919);
        for (var e = 0; e < entities; e++)
            for (var k = 0; k < (ops ? slots / 2 : slots); k++)
            {
                var timeline = (ushort)(1 + random.Next(timelines));
                var at = random.Next(70);
                today.Start(e, timeline, at);
                edge.Start(e, timeline, at);
            }
        var worst = 0d;
        var forward = true;
        long count = 0;
        for (var step = 0; step < steps; step++)
        {
            if (step != 0 && (ops || step % 7 == 0))
                for (var n = 0; n < 12; n++)
                {
                    var e = random.Next(entities);
                    today.TickOf(e, random.Next(slots), out var held);
                    var op = ops ? random.Next(reverses ? 9 : 7) : 0;
                    var timeline = held == 0 || op < 2 ? (ushort)(1 + random.Next(timelines)) : held;
                    var at = random.Next(70);
                    if (op < 2 && !edge.HasRoom(e)) continue;
                    count++;
                    foreach (var arm in new[] { today, edge })
                        switch (op)
                        {
                            case 0 or 1: arm.Start(e, timeline, at); break;
                            case 2 or 3: arm.Stop(e, timeline); break;
                            case 4: arm.Pause(e, timeline); break;
                            case 5: arm.Resume(e, timeline); break;
                            case 6: arm.Seek(e, timeline, at); break;
                            case 7: arm.Reverse(e, timeline, true); break;
                            case 8: arm.Reverse(e, timeline, false); break;
                        }
                }
            if (turns && random.Next(40) == 0) forward = !forward;
            today.Step(null, forward);
            edge.Step(workers, forward);
            var a = today.Columns;
            var b = edge.Columns;
            for (var e = 0; e < entities; e++)
            {
                for (var i = 0; i < slots; i++)
                {
                    var x = today.TickOf(e, i, out var tx);
                    var y = edge.TickOf(e, i, out var ty);
                    if (x != y || tx != ty) return $"FAIL step={step} entity={e} slot={i} today=({tx},{x}) edge=({ty},{y})";
                }
                if (a.Health[e].Value != b.Health[e].Value || a.Stamina[e].Value != b.Stamina[e].Value)
                    return $"FAIL step={step} entity={e} health {a.Health[e].Value} {b.Health[e].Value} stamina {a.Stamina[e].Value} {b.Stamina[e].Value}";
                var same = BitConverter.SingleToInt32Bits(a.Motion[e].X) == BitConverter.SingleToInt32Bits(b.Motion[e].X)
                    && (rounds || BitConverter.SingleToInt32Bits(a.Motion[e].Y) == BitConverter.SingleToInt32Bits(b.Motion[e].Y));
                if (!same) return $"FAIL step={step} entity={e} motion {a.Motion[e].X:R},{a.Motion[e].Y:R} {b.Motion[e].X:R},{b.Motion[e].Y:R}";
                worst = Math.Max(worst, Math.Abs((double)a.Motion[e].Y - b.Motion[e].Y) / Math.Max(1, Math.Abs(a.Motion[e].Y)));
            }
        }
        return "equal steps=" + steps + " requests=" + count + (rounds ? " worstRelativeY=" + worst.ToString("E2", CultureInfo.InvariantCulture) : "");
    }
}
