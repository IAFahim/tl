using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using KindPure;
using Tl;

namespace Tl.OnDemand.Bench;

[OnDemand]
public partial struct Fighter
{
    public Motion Motion;
    public Health Health;
    public Stamina Stamina;
    public WalkStat Walk;
    public JumpPower Jump;
}

public static class Program
{
    static readonly string[] Names = typeof(Movement).Assembly.GetTypes().Where(static t => t.Namespace == "KindPure" && t.IsDefined(typeof(TimelineKindAttribute), false)).Select(static t => t.FullName!).Order(StringComparer.Ordinal).ToArray();

    [DllImport("libc")]
    static extern int malloc_trim(nuint pad);

    static long Resident()
    {
        malloc_trim(0);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        foreach (var line in File.ReadLines("/proc/self/status"))
            if (line.StartsWith("RssAnon:", StringComparison.Ordinal)) return long.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1], CultureInfo.InvariantCulture) * 1024;
        return 0;
    }

    static void Time(string name, long units, int runs, int steps, Action step)
    {
        for (var pass = 0; pass < 4; pass++)
        {
            var clock = Stopwatch.StartNew();
            for (var i = 0; i < 8 || clock.ElapsedMilliseconds < 400; i++) step();
            Thread.Sleep(200);
        }
        var samples = new double[runs];
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        for (var r = 0; r < runs; r++)
        {
            var clock = Stopwatch.StartNew();
            for (var i = 0; i < steps; i++) step();
            samples[r] = clock.Elapsed.TotalMicroseconds / steps;
        }
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        Array.Sort(samples);
        Console.WriteLine($"{name,-34} {samples[runs / 2],12:F3} us  [{samples[0]:F3}..{samples[^1]:F3}]  {samples[runs / 2] * 1000 / units,9:F4} ns each  {bytes / (runs * (long)steps)} B");
    }

    public static void Main(string[] args)
    {
        int Number(string name, int fallback) => Array.IndexOf(args, name) is >= 0 and var at ? int.Parse(args[at + 1], CultureInfo.InvariantCulture) : fallback;
        int entities = Number("--rows", 10000), active = Number("--active", 40), stretch = Number("--stretch", 1), runs = Number("--runs", 7), rewind = Number("--rewind", 8);
        var arm = Array.IndexOf(args, "--arm") is >= 0 and var a ? args[a + 1] : "both";
        var library = Shape.Library(new ShapeOptions(stretch));
        var playing = (long)entities * active;
        Console.WriteLine($"rows={entities} active={active} stretch={stretch}");
        void Fill(Action<int, ushort, ushort> start)
        {
            var random = new Random(11);
            for (var e = 0; e < entities; e++)
                for (var k = 0; k < active; k++) start(e, (ushort)random.Next(1, Shape.Timelines + 1), (ushort)random.Next(30 * stretch));
        }
        var churn = Math.Max(1, entities / 100);
        var edits = new Random(5);
        void Edit(Action<int, ushort, ushort> start, Action<int, ushort> stop)
        {
            for (var i = 0; i < churn; i++)
            {
                var e = edits.Next(entities);
                stop(e, (ushort)edits.Next(1, Shape.Timelines + 1));
                start(e, (ushort)edits.Next(1, Shape.Timelines + 1), 0);
                stop(e, (ushort)edits.Next(1, Shape.Timelines + 1));
            }
        }
        if (arm is "both" or "today") Today(library, entities, active, playing, runs, rewind, Fill, Edit);
        if (arm == "rewind") Back(library, entities, active, runs, rewind, Fill, Edit);
        if (arm is "both" or "demand") Demand(library, entities, active, playing, runs, rewind, Fill, Edit);
    }

    static void Today(byte[] library, int entities, int active, long playing, int runs, int rewind, Action<Action<int, ushort, ushort>> fill, Action<Action<int, ushort, ushort>, Action<int, ushort>> edit)
    {
        var before = Resident();
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(entities, active);
        var reach = new ulong[entities];
        Array.Fill(reach, (1ul << Names.Length) - 1);
        using var kinds = new KindStore(world, players, Names, reach);
        var motion = new Motion[entities];
        var stamina = new Stamina[entities];
        var health = new Health[entities];
        var walk = new WalkStat[entities];
        var jump = new JumpPower[entities];
        Array.Fill(walk, new WalkStat { Value = 1 });
        Array.Fill(jump, new JumpPower { Value = 1 });
        void Tick()
        {
            world.Tick(players);
            new Movement { Motion = motion, WalkStat = walk, JumpPower = jump, Stamina = stamina }.Run(world, players);
            new Vitals { Health = health }.Run(world, players);
        }
        fill(players.Start);
        Tick();
        for (var i = 0; i < 40; i++) Tick();
        Console.WriteLine($"today memory {(Resident() - before) / (double)entities:F0} B per entity, {(Resident() - before) / (double)playing:F1} B per playback");
        var steps = (int)Math.Max(2, 40_000_000 / playing / 10);
        Time("today: tick", playing, runs, steps, Tick);
        Time("today: tick, 1% edited", playing, runs, steps, () => { edit(players.Start, players.Stop); Tick(); });
        var image = new PlaybackImage();
        Time($"today: save every tick", playing, runs, 4, () => players.Save(image));
        Time($"today: tick and save", playing, runs, 4, () => { Tick(); players.Save(image); });
        Time($"today: restore and redo {rewind}", playing, runs, 2, () => { players.Restore(image); for (var i = 0; i < rewind; i++) { players.Save(image); Tick(); } });
    }

    static void Back(byte[] library, int entities, int active, int runs, int depth, Action<Action<int, ushort, ushort>> fill, Action<Action<int, ushort, ushort>, Action<int, ushort>> edit)
    {
        using var world = new TimelineWorld(library);
        using var players = new PlaybackTable(entities, active);
        fill(players.Start);
        world.ApplyRequests(players);
        using var image = new PlaybackImage();
        players.Save(image);
        Console.WriteLine($"today: one saved tick holds {image.Length:N0} B, {depth} of them {image.Length * depth / 1048576.0:N0} MB");
        using var table = new OnDemandTable<Fighter>(world, entities, active, depth);
        fill((e, t, at) => table[e].Start(t, at));
        table.Tick();
        for (var i = 0; i < depth; i++) table.Tick();
        var quiet = table.NativeBytes;
        void Changed() { for (var i = 0; i < depth; i++) { edit((e, t, s) => table[e].Start(t, s), (e, t) => table[e].Stop(t)); table.Tick(); } }
        Changed();
        Console.WriteLine($"on demand: {depth} ticks kept, nothing changed {quiet / 1048576.0:N1} MB, 1% changed on every tick {table.NativeBytes / 1048576.0:N1} MB, {(table.NativeBytes - quiet) / (double)(depth * Math.Max(1, entities / 100)):N0} B for each changed entity");
        double[] forward = new double[runs], jump = new double[runs], step = new double[runs];
        for (var r = -2; r < runs; r++)
        {
            var clock = Stopwatch.StartNew();
            Changed();
            if (r >= 0) forward[r] = clock.Elapsed.TotalMilliseconds;
            clock.Restart();
            table.Rewind(table.Now - depth);
            if (r >= 0) jump[r] = clock.Elapsed.TotalMilliseconds;
            Changed();
            clock.Restart();
            for (var i = 0; i < depth; i++) table.Rewind(table.Now - 1);
            if (r >= 0) step[r] = clock.Elapsed.TotalMilliseconds;
        }
        Array.Sort(forward);
        Array.Sort(jump);
        Array.Sort(step);
        Console.WriteLine($"on demand: play {depth} ticks {forward[runs / 2]:F1} ms, jump back {depth} ticks {jump[runs / 2]:F1} ms, step back one tick {step[runs / 2] * 1000 / depth:F1} us");
    }

    static void Demand(byte[] library, int entities, int active, long playing, int runs, int rewind, Action<Action<int, ushort, ushort>> fill, Action<Action<int, ushort, ushort>, Action<int, ushort>> edit)
    {
        var before = Resident();
        using var world = new TimelineWorld(library);
        var clock = Stopwatch.StartNew();
        using var table = new OnDemandTable<Fighter>(world, entities, active, rewind);
        Console.WriteLine($"on demand: created in {clock.Elapsed.TotalMilliseconds:F1} ms");
        for (var e = 0; e < entities; e++)
        {
            table.Write(e, new WalkStat { Value = 1 });
            table.Write(e, new JumpPower { Value = 1 });
        }
        fill((e, t, at) => table[e].Start(t, at));
        table.Tick();
        for (var i = 0; i < 40; i++) table.Tick();
        Console.WriteLine($"on demand memory {(Resident() - before) / (double)entities:F0} B per entity, {(Resident() - before) / (double)playing:F1} B per playback (table says {table.NativeBytes / (double)entities:F0})");
        var random = new Random(3);
        double sink = 0;
        var few = Math.Max(1, entities / 100);
        var some = new int[few];
        var motions = new Motion[few];
        var healths = new Health[few];
        var order = Enumerable.Range(0, entities).ToArray();
        random.Shuffle(order);
        var at = 0;
        void Pick()
        {
            for (var i = 0; i < few; i++) { some[i] = order[at]; if (++at == entities) at = 0; }
        }
        Time("on demand: 1% read motion", few, runs, 200, () => { table.Tick(); Pick(); table.Read<Motion>(some, motions); sink += motions[0].X; });
        Time("on demand: 1% read health", few, runs, 200, () => { table.Tick(); Pick(); table.Read<Health>(some, healths); sink += healths[0].Value; });
        var all = Enumerable.Range(0, entities).ToArray();
        var everyMotion = new Motion[entities];
        var everyHealth = new Health[entities];
        var everyStep = (int)Math.Max(2, 4_000_000 / playing);
        Time("on demand: all read motion", entities, runs, everyStep, () => { table.Tick(); table.Read<Motion>(all, everyMotion); });
        Time("on demand: all read health", entities, runs, everyStep, () => { table.Tick(); table.Read<Health>(all, everyHealth); });
        Time("on demand: tick, 1% edited", few, runs, 50, () => { edit((e, t, s) => table[e].Start(t, s), (e, t) => table[e].Stop(t)); table.Tick(); });
        Time($"on demand: rewind {rewind} and redo, 1% edited", few, runs, 20, () => { table.Rewind(table.Now - rewind); for (var i = 0; i < rewind; i++) { edit((e, t, s) => table[e].Start(t, s), (e, t) => table[e].Stop(t)); table.Tick(); } });
        Time($"on demand: rewind {rewind} and redo, unedited", 1, runs, 200, () => { table.Rewind(table.Now - rewind); for (var i = 0; i < rewind; i++) table.Tick(); });
        Time("on demand: tick, nothing read", playing, runs, 20000, table.Tick);
        Console.WriteLine($"on demand memory after edits, table says {table.NativeBytes / (double)entities:F0} B per entity {(sink == 0.5 ? " " : "")}");
    }
}
