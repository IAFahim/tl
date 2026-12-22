using System.Diagnostics;
using Siege;
using Tl;
using Tl.Gen.Tlb;

static unsafe class Timing
{
    static byte[] Library(int count) => Extra.Plain(count, 90, true, static (line, i) =>
    {
        var r = new Random(i * 31 + 5);
        for (var n = 0; n < 2; n++)
        {
            int a = r.Next(40), b = a + 10 + r.Next(40);
            if (n == 0) Extra.Add(line, a, b, new LootClip { Gold = r.Next(1, 9), Dust = 1 }); else Extra.Add(line, a, b, new ChainClip { Hits = r.Next(8), Rank = (byte)r.Next(3) });
        }
        Extra.Add(line, 5, 80, new GuardClip { Strength = r.Next(1, 9) });
    });
    static double Median(int runs, Action act)
    {
        var all = new double[runs];
        for (var i = 0; i < runs; i++) { var t = Stopwatch.GetTimestamp(); act(); all[i] = Stopwatch.GetElapsedTime(t).TotalMilliseconds; }
        Array.Sort(all);
        return all[runs / 2];
    }
    static long Resident() { GC.Collect(); GC.WaitForPendingFinalizers(); foreach (var l in File.ReadLines("/proc/self/status")) if (l.StartsWith("VmRSS")) return long.Parse(l.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]) * 1024; return 0; }

    static void Fill(Action<int, ushort> start, int n, int active, int lines)
    {
        var r = new Random(3);
        for (var e = 0; e < n; e++) for (var k = 0; k < active; k++) start(e, (ushort)(1 + r.Next(lines)));
    }

    public static int Go(string[] args)
    {
        int n = int.Parse(args[1]), active = int.Parse(args[2]);
        const int lines = 200;
        var library = Library(lines);
        var r = new Random(9);
        int[] Pick(int percent) { if (percent == 100) return Enumerable.Range(0, n).ToArray(); var s = new HashSet<int>(); while (s.Count < n / 100 * percent) s.Add(r.Next(n)); return s.ToArray(); }
        var base0 = Resident();
        if (args[3] == "today")
        {
            using var today = new Usual(library, n, Math.Max(4, active));
            Fill((e, t) => today.World.Requests(today.Players).For(e, -1).Start(t), n, active, lines);
            for (var i = 0; i < 40; i++) today.Tick();
            Console.WriteLine($"today: tick {Median(41, today.Tick):F3} ms; memory {(Resident() - base0) / (double)n:F0} bytes per entity (all ten columns included)");
            var some = Pick(1);
            Console.WriteLine($"today: tick with 1% starting and stopping {Median(41, () => { foreach (var e in some) { today.World.Requests(today.Players).For(e, -1).Stop(1); today.World.Requests(today.Players).For(e, -1).Start(1); } today.Tick(); }):F3} ms");
            return 0;
        }
        if (args[3] == "lean") { Demand<Lean>(library, n, active, lines, Pick, base0); return 0; }
        Demand<Unit>(library, n, active, lines, Pick, base0);
        return 0;
    }

    static void Demand<T>(byte[] library, int n, int active, int lines, Func<int, int[]> Pick, long base0) where T : unmanaged, IOnDemandRow
    {
        var r = new Random(12);
        using var world = new TimelineWorld(library);
        using var table = new OnDemandTable<T>(world, n, Math.Max(4, active), 8);
        Fill((e, t) => table[e].Start(t), n, active, lines);
        for (var i = 0; i < 40; i++) table.Tick();
        for (var e = 0; e < n; e++) table.Read<T>(e);
        Console.WriteLine($"on demand: memory {(Resident() - base0) / (double)n:F0} bytes per entity, NativeBytes {table.NativeBytes / (double)n:F0}");
        Console.WriteLine($"on demand: idle tick {Median(41, () => { for (var i = 0; i < 2_000; i++) table.Tick(); }) / 2_000 * 1e6:F1} ns");
        for (var e = 0; e < n; e++) table.Read<T>(e);
        foreach (var percent in new[] { 1, 10, 100 })
        {
            var who = Pick(percent);
            Purse[] a = new Purse[who.Length]; Combo[] b = new Combo[who.Length]; T[] c = new T[who.Length];
            var x = Median(41, () => { table.Tick(); table.Read<Purse>(who, a); });
            var y = Median(41, () => { table.Tick(); table.Read<Combo>(who, b); });
            var z = Median(21, () => { table.Tick(); table.Read<T>(who, c); });
            Console.WriteLine($"on demand: tick and read {percent}%: Purse {x:F3} ms ({x / who.Length * 1e6:F0} ns each), Combo {y:F3} ms ({y / who.Length * 1e6:F0} ns each), the whole struct {z:F3} ms ({z / who.Length * 1e6:F0} ns each)");
        }
        var changed = Pick(1);
        Console.WriteLine($"on demand: tick with 1% starting and stopping {Median(41, () => { foreach (var e in changed) { table[e].Stop(1); table[e].Start(1); } table.Tick(); }):F3} ms");
        var before = GC.GetAllocatedBytesForCurrentThread();
        var vitals = new Purse[changed.Length]; before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++) { foreach (var e in changed) { table[e].Stop(1); table[e].Start(1); } table.Tick(); table.Read<Purse>(changed, vitals); }
        Console.WriteLine($"on demand: {GC.GetAllocatedBytesForCurrentThread() - before} managed bytes in 200 such ticks with reads");
        for (var e = 0; e < Math.Min(n, 200); e++) table[e].SetSpeed(1, 24);
        for (var e = 0; e < Math.Min(n, 200); e++) { table[e].Start(1); table[e].Start(2); table[e].SetSpeed(1, 24); }
        table.Tick();
        foreach (var gap in new[] { 600, 36_000, 216_000 })
        {
            for (var i = 0; i < gap; i++) table.Tick();
            double plain = Median(9, () => table.Read<Combo>(n - 1 - r.Next(n - 300))), fast = 0; 
            var t = Stopwatch.GetTimestamp(); for (var e = 0; e < 50; e++) table.Read<Combo>(e); fast = Stopwatch.GetElapsedTime(t).TotalMilliseconds / 50;
            Console.WriteLine($"on demand: first read of Combo after {gap} unread ticks: {plain:F3} ms, with a timeline at 1.5 speed {fast:F3} ms");
        }
    }
}
