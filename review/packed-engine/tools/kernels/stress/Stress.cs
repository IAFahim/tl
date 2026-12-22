using System.Reflection;
using System.Runtime.InteropServices;
using Tl.Gen.Tlb;
namespace Tl.Systems.Tests;

internal static class TestDomain
{
    internal static byte[] Pack(params object[] values)
    {
        var bytes = new List<byte>();
        var align = 1;
        foreach (var value in values)
        {
            var piece = value switch { float f => BitConverter.GetBytes(f), int i => BitConverter.GetBytes(i), bool b => new[] { (byte)(b ? 1 : 0) }, _ => throw new ArgumentException(value.GetType().Name) };
            var unit = Math.Min(piece.Length, 4);
            align = Math.Max(align, unit);
            while (bytes.Count % unit != 0) bytes.Add(0);
            bytes.AddRange(piece);
        }
        while (bytes.Count % align != 0) bytes.Add(0);
        return bytes.ToArray();
    }
}

static class Stress
{
    [DllImport("libfence.so")] static extern int fence_live();
    [DllImport("libfence.so")] static extern int fence_broken();
    [DllImport("libfence.so")] static extern int fence_count();
    [DllImport("libfence.so")] static extern void fence_list(int from);

    static int Main(string[] args)
    {
        var profiles = args[0] == "all" ? new[] { "calm", "churn", "shots", "chains", "rated", "rewinds", "events", "pulses", "returns", "everything", "full" } : args[0].Split(',');
        int from = int.Parse(args[1]), to = int.Parse(args[2]);
        var fenced = (Environment.GetEnvironmentVariable("LD_PRELOAD") ?? "").Contains("libfence");
        var domain = typeof(PackGame.Sums).Assembly;
        var kinds = LibraryBake.Kinds([domain]);
        long steps = 0, packed = 0, playing = 0, scripts = 0, blocks = 0, leaks = 0, wide = 0;
        var bad = 0;
        Console.WriteLine($"AVX-512 {System.Runtime.Intrinsics.X86.Avx512BW.IsSupported} AVX2 {System.Runtime.Intrinsics.X86.Avx2.IsSupported} fenced {fenced} {Environment.GetEnvironmentVariable("FENCE")}");
        foreach (var profile in profiles)
            for (var seed = from; seed < to; seed++)
            {
                var script = PackScript.Make(profile, seed);
                if (Environment.GetEnvironmentVariable("KERN_LIMIT") is { } limit) script = script.With(limit: int.Parse(limit));
                byte[] Library(int variant) => PackLibrary.Make(script.Flavor, script.Library, variant, script.Without).Bake(domain, kinds);
                var first = Library(0);
                byte[][] libraries = [first, script.Acts.Any(static a => a.Op == PackOp.Reload && a.A == 1) ? Library(1) : first];
                var tally = new PackTally();
                int before = fenced ? fence_live() : 0, count = fenced ? fence_count() : 0;
                var fault = PackStressHost.Run(script, libraries, tally);
                scripts++;
                if (fenced)
                {
                    blocks += fence_count() - count;
                    if (fence_live() != before) { leaks += fence_live() - before; if (bad++ < 5) { Console.WriteLine($"LEAK {profile} {seed}: {fence_live() - before} blocks"); fence_list(count); } }
                    if (fence_broken() != 0) { Console.WriteLine($"BROKEN {profile} {seed}"); return 3; }
                }
                (steps, packed, playing) = (steps + tally.Steps, packed + tally.Packed, playing + tally.Playing);
                if (fault != null && bad++ < 5) Console.WriteLine($"FAULT {profile} {seed} step {fault.Step} entity {fault.Entity}: {fault.Where}: new {fault.New} old {fault.Old[..Math.Min(300, fault.Old.Length)]}");
            }
        Console.WriteLine($"scripts {scripts} steps {steps} playing entity-steps {playing} packed {packed}; native blocks {blocks}, leaked {leaks}; bad {bad}");
        return bad == 0 ? 0 : 1;
    }
}
