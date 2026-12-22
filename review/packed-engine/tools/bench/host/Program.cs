using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using RvContract;

static class Program
{
    sealed class Context(string folder) : AssemblyLoadContext(folder)
    {
        protected override Assembly? Load(AssemblyName name)
        {
            if (name.Name == "RvContract") return null;
            var path = Path.Combine(folder, name.Name + ".dll");
            return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
        }
    }

    static Func<IBenchArm> Load(string arm)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "..", arm);
        folder = Path.GetFullPath(folder);
        var type = new Context(folder).LoadFromAssemblyPath(Path.Combine(folder, "RvArm.dll")).GetType("RvArm.Arm", true)!;
        return () => (IBenchArm)Activator.CreateInstance(type)!;
    }

    static double Ms(long from) => Stopwatch.GetElapsedTime(from).TotalMilliseconds;
    static double Mid(List<double> v) { var s = v.Order().ToArray(); return s[s.Length / 2]; }

    [StructLayout(LayoutKind.Sequential)] struct Mall { public nuint arena, ordblks, smblks, hblks, hblkhd, usmblks, fsmblks, uordblks, fordblks, keepcost; }
    [DllImport("libc")] static extern Mall mallinfo2();
    [DllImport("libc")] static extern int malloc_trim(nuint pad);
    static long Native() { var m = mallinfo2(); return (long)(m.uordblks + m.hblkhd); }
    static long Status(string key) => long.Parse(File.ReadLines("/proc/self/status").First(l => l.StartsWith(key)).Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]) * 1024;
    static long Rss() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); malloc_trim(0); return Status("RssAnon:"); }

    static int Main(string[] args)
    {
        if (args[0] == "mem") { Memory(args[1], Shape.Parse(args[2])); return 0; }
        var arms = args[0].Split(',').Select(Load).ToArray();
        Console.WriteLine("shape | old ms | new ms | faster | paired | worst step old/new | setup old/new ms | steps 1..4 old | steps 1..4 new | garbage old/new | packed old/new | state");
        foreach (var text in args[1..])
        {
            var s = Shape.Parse(text);
            var a = arms.Select(static f => f()).ToArray();
            var setup = new double[2]; var first = new double[2][]; var worst = new double[2]; var garbage = new long[2];
            for (var i = 0; i < 2; i++) a[i].Bake(s);
            for (var round = 0; round < 2; round++)
                for (var i = 0; i < 2; i++)
                {
                    if (round == 1) { a[i].Dispose(); }
                    GC.Collect(); GC.WaitForPendingFinalizers();
                    var t = Stopwatch.GetTimestamp();
                    a[i].Open(s);
                    setup[i] = Ms(t);
                    first[i] = new double[4];
                    for (var k = 0; k < 4; k++) { t = Stopwatch.GetTimestamp(); a[i].Step(); first[i][k] = Ms(t); }
                }
            for (var done = 4; done < s.Warm; done += 16)
                for (var i = 0; i < 2; i++)
                    for (var k = 0; k < 16; k++) { var t = Stopwatch.GetTimestamp(); a[i].Step(); worst[i] = Math.Max(worst[i], Ms(t)); }
            var times = new List<double>[] { [], [] };
            var pairs = new List<double>();
            for (var done = 0; done < s.Measure; done += s.Burst)
            {
                var mids = new double[2];
                for (var j = 0; j < 2; j++)
                {
                    var i = (done / s.Burst & 1) == 0 ? j : 1 - j;
                    a[i].Step();
                    var burst = new List<double>(s.Burst);
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    for (var k = 0; k < s.Burst; k++) { var t = Stopwatch.GetTimestamp(); a[i].Step(); burst.Add(Ms(t)); }
                    garbage[i] += GC.GetAllocatedBytesForCurrentThread() - before;
                    times[i].AddRange(burst); mids[i] = Mid(burst);
                }
                pairs.Add(mids[0] / mids[1]);
            }
            var packed = a.Select(static x => x.Packed()).ToArray();
            var h = a.Select(static x => x.Hash()).ToArray();
            double o = Mid(times[0]), n = Mid(times[1]);
            Console.WriteLine($"{text} | {o:0.####} | {n:0.####} | {o / n:0.00}x | {Mid(pairs):0.00}x | {worst[0]:0.##}/{worst[1]:0.##} | {setup[0]:0.#}/{setup[1]:0.#} | {string.Join(' ', first[0].Select(static x => x.ToString("0.##")))} | {string.Join(' ', first[1].Select(static x => x.ToString("0.##")))} | {garbage[0]}/{garbage[1]} | {packed[0]}/{packed[1]} | {(h[0] == h[1] ? "same" : "DIFFERENT")}");
            foreach (var x in a) x.Dispose();
        }
        return 0;
    }

    static void Memory(string arm, Shape s)
    {
        var a = Load(arm)();
        var tiny = Shape.Parse("Rows=64,Active=2"); a.Bake(tiny); a.Open(tiny); for (var i = 0; i < 40; i++) a.Step(); a.Dispose();
        a.Bake(s);
        long native = Native(), rss = Rss();
        a.Open(s); a.Step();
        long n1 = Native() - native, r1 = Rss() - rss;
        for (var i = 1; i < 40; i++) a.Step();
        long n40 = Native() - native, r40 = Rss() - rss;
        for (var i = 40; i < 300; i++) a.Step();
        long n300 = Native() - native, r300 = Rss() - rss;
        Console.WriteLine($"{arm} {s.Name} | native bytes/row after 1, 40, 300 steps: {n1 / s.Rows} {n40 / s.Rows} {n300 / s.Rows} | resident {r1 / s.Rows} {r40 / s.Rows} {r300 / s.Rows} | total native MB {n300 / 1048576.0:0.0} | peak MB {(Status("VmHWM:")) / 1048576.0:0}");
    }
}
