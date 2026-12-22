using Tl;

namespace SimdColumns;

public static class Check
{
    public static int Run(int first, int seeds, int steps)
    {
        var failed = 0;
        foreach (var finite in new[] { false, true })
            foreach (var scale in new[] { 1f, 0.1f })
            {
                var library = Shape.Library(8, scale, finite);
                foreach (var tier in new[] { 2, 1, 0 })
                {
                    if (tier == 2 && !System.Runtime.Intrinsics.X86.Avx512Vbmi.IsSupported || tier == 1 && !System.Runtime.Intrinsics.X86.Avx2.IsSupported) continue;
                    Kernels.Wide = tier == 2;
                    Kernels.Simd = tier >= 1;
                    for (var seed = first; seed < first + seeds; seed++)
                    {
                        var error = One(library, finite, (uint)seed, steps, out var requests, out var packed);
                        Console.WriteLine($"check finite={finite} scale={scale} tier={tier switch { 2 => "avx512", 1 => "avx2", _ => "scalar" }} seed={seed} steps={steps} requests={requests} packedColumns={packed} {error ?? "equal"}");
                        if (error != null) failed++;
                    }
                }
            }
        return failed == 0 ? 0 : 1;
    }

    static string? One(byte[] library, bool finite, uint seed, int steps, out int requests, out int packed)
    {
        var rows = 131 + (int)seed * 77;
        const int slots = 12;
        using var theirs = new Data(rows);
        using var ours = new Data(rows);
        using var today = new Today(library, theirs, slots);
        using var tables = new Tables(library, Today.KindNames, false);
        using var columns = new Columns(tables, rows, 4) { AheadFrom = seed % 3 == 0 ? 256 : seed % 3 == 1 ? 1 : 7 };
        using var workers = seed % 5 == 0 ? new TlWorkers(3) : null;
        var state = seed * 0x9E3779B9u | 1;
        var alike = seed % 2 == 0;
        requests = packed = 0;
        uint Roll(uint n) => Shape.Next(ref state) % n;
        for (var e = 0; e < rows; e++)
            for (var k = 0; k < 6; k++)
            {
                var timeline = (ushort)(1 + (alike ? (e / 64 * 31 + k * 57) % Shape.Timelines : Roll(Shape.Timelines)));
                var tick = (ushort)Roll(60);
                today.Players.Start(e, timeline, tick);
                columns.Start(e, timeline, tick);
            }
        var forward = true;
        for (var step = 0; step < steps; step++)
        {
            if (step == 3) packed = columns.Pack();
            if (step > 0)
            {
                if (Roll(40) == 0) forward = !forward;
                var view = today.Players.View;
                for (var n = Roll(12); n > 0; n--)
                {
                    var e = (int)Roll((uint)rows);
                    var count = today.Players.CountOf(e);
                    var kind = Roll(5);
                    requests++;
                    if (kind == 0)
                    {
                        if (count >= slots) continue;
                        var timeline = (ushort)(1 + (alike && Roll(4) != 0 ? (uint)(e / 64 * 31 + Roll(6) * 57) % Shape.Timelines : Roll(Shape.Timelines)));
                        var tick = (ushort)Roll(60);
                        today.Players.Start(e, timeline, tick);
                        columns.Start(e, timeline, tick);
                        continue;
                    }
                    if (count == 0) continue;
                    var (id, _, live) = columns.Read(e, (int)Roll((uint)count));
                    if (id == 0 || !today.Players.IsPlaying(e, id)) continue;
                    switch (kind)
                    {
                        case 1: today.Players.Stop(e, id); columns.Stop(e, id); break;
                        case 2: today.Players.Pause(e, id); columns.Pause(e, id); break;
                        case 3: today.Players.Resume(e, id); columns.Resume(e, id); break;
                        case 4 when live:
                            var to = (ushort)Roll(60);
                            today.Players.Seek(e, id, to);
                            columns.Seek(e, id, to);
                            break;
                    }
                }
            }
            today.Step(forward);
            columns.Step(forward, in ours.Bodies, step % 5 == 0, workers);
            if ((theirs.Differs(ours) ?? today.Differs(columns)) is { } error) return $"DIFFERS step {step}: {error}";
        }
        return null;
    }
}
