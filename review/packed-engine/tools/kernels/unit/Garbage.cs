using Tl;
namespace KernReview;

static unsafe class Sizes
{
    static long Status(string name) { foreach (var line in File.ReadAllLines("/proc/self/status")) if (line.StartsWith(name)) return long.Parse(new string(line.Where(char.IsDigit).ToArray())); return 0; }

    public static void Run(int kinds, int lines, int ticks, int distinct)
    {
        var random = new Random(3);
        var given = new List<Lib.Kind>();
        for (var k = 0; k < kinds; k++)
        {
            var kind = new Lib.Kind { Combine = 2, Bytes = 4 };
            kind.Fields.Add((0, 4));
            for (var t = 0; t < lines; t++)
                if (random.Next(4) == 0)
                    for (var tick = 0; tick < ticks; tick++)
                    {
                        var v = new List<byte[]> { BitConverter.GetBytes(random.Next(distinct)) };
                        kind.Values[(t, tick, 0)] = kind.Values[(t, tick, 1)] = v;
                    }
            given.Add(kind);
        }
        GC.Collect();
        var before = Status("VmRSS");
        File.WriteAllText("/proc/self/clear_refs", "5");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        using var lib = new Lib(new Random(1), Enumerable.Repeat(ticks, lines).ToArray(), kinds, 65536, false, given);
        var p = lib.Pack;
        long rows = 2L * lines * ticks;
        if (p == null) { Console.WriteLine("  no pack"); return; }
        int listed = System.Numerics.BitOperations.PopCount(p->Listed), left = kinds - System.Numerics.BitOperations.PopCount(p->Kinds);
        Console.WriteLine($"  kinds {kinds} timelines {lines} x {ticks} ticks ({rows:N0} rows): words {p->Words}, listed {listed}, left out {left}, so {listed + 2 * left + 1} full encodings of every kind; pack {p->Bytes:N0} bytes");
        if (Environment.GetEnvironmentVariable("KERN_TIMES") == "1") Console.WriteLine($"  harness and build {watch.Elapsed.TotalSeconds:0.00} s; peak {Status("VmHWM") - before:N0} kB over start");
        var again = System.Diagnostics.Stopwatch.StartNew();
        var second = lib.Fresh.Build((1ul << kinds) - 1, 65536);
        if (Environment.GetEnvironmentVariable("KERN_TIMES") == "1") Console.WriteLine($"  build alone {again.Elapsed.TotalSeconds:0.00} s");
        KindPack.Free(second);
    }
}
