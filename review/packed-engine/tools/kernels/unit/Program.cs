using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
namespace KernReview;

static class Program
{
    public static readonly SortedDictionary<string, (long Ok, long Bad)> Tally = new();
    static readonly Dictionary<string, int> Shown = new();

    public static void Check(string what, bool ok, Func<string> say)
    {
        var t = Tally.GetValueOrDefault(what);
        Tally[what] = ok ? (t.Ok + 1, t.Bad) : (t.Ok, t.Bad + 1);
        if (ok) return;
        var n = Shown.GetValueOrDefault(what);
        Shown[what] = n + 1;
        if (n < 4) Console.WriteLine($"FAIL {what}: {say()}");
    }

    static int Main(string[] args)
    {
        var mode = args.Length > 0 ? args[0] : "kernels";
        var seed = args.Length > 1 ? int.Parse(args[1]) : 1;
        var rounds = args.Length > 2 ? int.Parse(args[2]) : 200;
        Console.WriteLine($"mode {mode} seed {seed} rounds {rounds}  Avx512BW={Avx512BW.IsSupported} Avx2={Avx2.IsSupported} Avx={Avx.IsSupported} Sse2={Sse2.IsSupported} V128={Vector128.IsHardwareAccelerated} V256={Vector256.IsHardwareAccelerated} V512={Vector512.IsHardwareAccelerated}");
        if (mode == "kernels") Kernels.Run(seed, rounds);
        else if (mode == "packs") Packs.Run(seed, rounds, args.Length > 3 ? args[3] : "");
        else if (mode == "size") Sizes.Run(int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3]), int.Parse(args[4]));
        else if (mode == "cues") Cues.Run();
        else if (mode == "simd") Kernels.Packed();
        long bad = 0;
        foreach (var (k, v) in Tally) { Console.WriteLine($"  {k,-34} ok {v.Ok,10}  bad {v.Bad}"); bad += v.Bad; }
        Console.WriteLine(bad == 0 ? "ALL OK" : $"BAD {bad}");
        return bad == 0 ? 0 : 1;
    }
}
