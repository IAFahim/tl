using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace TimeAsMath;

public static class Bench
{
    [DllImport("libc", EntryPoint = "malloc_trim")] static extern int Trim(nuint pad);

    static long Resident()
    {
        Trim(0);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        foreach (var line in File.ReadLines("/proc/self/status"))
            if (line.StartsWith("RssAnon:", StringComparison.Ordinal))
                return long.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1], CultureInfo.InvariantCulture) * 1024;
        return 0;
    }

    static double Median(List<double> values)
    {
        values.Sort();
        return values[values.Count / 2];
    }

    sealed class Arm(string name, Action step, int unit = 1)
    {
        internal readonly string Name = name;
        readonly List<double> _samples = new();

        internal void Warm(double milliseconds)
        {
            for (var pass = 0; pass < 4; pass++)
            {
                var clock = Stopwatch.StartNew();
                for (var i = 0; i < 40 || clock.Elapsed.TotalMilliseconds < milliseconds; i++) step();
                Thread.Sleep(150);
            }
        }

        internal void Round(double milliseconds)
        {
            var steps = 0;
            var clock = Stopwatch.StartNew();
            do
            {
                for (var i = 0; i < 8; i++) step();
                steps += 8;
            }
            while (clock.Elapsed.TotalMilliseconds < milliseconds);
            _samples.Add(clock.Elapsed.TotalMilliseconds / steps / unit);
        }

        internal string Line(long active)
        {
            if (Environment.GetEnvironmentVariable("RAW") != null) Console.WriteLine(Name + " " + string.Join(" ", _samples.Select(static s => s.ToString("F4", CultureInfo.InvariantCulture))));
            var ms = Median(_samples);
            return $"arm={Name,-22} msPerStep={ms,12:F6} min={_samples[0],12:F6} max={_samples[^1],12:F6} nsPerActive={ms * 1e6 / active,10:F5}";
        }
    }

    public static int Run(string[] args)
    {
        string Arg(string name, string fallback)
        {
            var at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
        }
        int Number(string name, int fallback) => int.Parse(Arg(name, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);

        int entities = Number("--rows", 10000), active = Number("--active", 40), rounds = Number("--rounds", 7), reach = Number("--reach", 64), stretch = Number("--stretch", 1);
        int budget = Number("--ms", 300), churn = Number("--churn", 0);
        var capacity = churn == 0 ? active : active + 8;
        var repeat = args.Contains("--repeat");
        var arms = Arg("--arms", "today,idle,watch1,lazy64,lazyall,ahead,totals").Split(',');
        var shape = new ShapeOptions(stretch);
        var library = Shape.Library(shape);
        long playing = (long)entities * active;
        Console.WriteLine($"cell rows={entities} active={active} stretch={stretch} durations={30 * stretch}-{60 * stretch} starts={(repeat ? "repeating" : "random")} reach={reach} churn={churn}/10000 rounds={rounds} dotnet={Environment.Version}");

        ushort Timeline(int e, int k, Random random) => repeat ? (ushort)(1 + (e * 7 + k * 13) % Shape.Timelines) : (ushort)(1 + random.Next(Shape.Timelines));
        ushort At(int e, int k, Random random) => repeat ? (ushort)((e * 31 + k * 17) % (30 * stretch)) : (ushort)random.Next(30 * stretch);

        var list = new List<Arm>();
        Today? today = null;
        Crowd? crowd = null;
        Ahead? ahead = null, totals = null;
        Tables? tables = null;
        double sink = 0;

        Action Churning(Action<int, ushort> stop, Action<int, ushort, ushort> start, Action tick)
        {
            if (churn == 0) return tick;
            var random = new Random(11);
            var playingNow = new ushort[playing];
            for (long i = 0; i < playing; i++)
            {
                playingNow[i] = Timeline((int)(i / active), (int)(i % active), random);
                At((int)(i / active), (int)(i % active), random);
            }
            return () =>
            {
                for (var i = 0L; i < (long)entities * churn / 10000; i++)
                {
                    var e = random.Next(entities);
                    ref var slot = ref playingNow[(long)e * active + random.Next(active)];
                    stop(e, slot);
                    slot = (ushort)(1 + random.Next(Shape.Timelines));
                    start(e, slot, (ushort)random.Next(30 * stretch));
                }
                tick();
            };
        }

        void Fill(string what, Action<int, ushort, ushort> start, Action first)
        {
            var random = new Random(11);
            var clock = Stopwatch.StartNew();
            for (var e = 0; e < entities; e++)
                for (var k = 0; k < active; k++)
                {
                    var timeline = Timeline(e, k, random);
                    start(e, timeline, At(e, k, random));
                }
            first();
            Console.WriteLine($"setup {what} ms={clock.Elapsed.TotalMilliseconds:F1}");
        }

        if (arms.Contains("today"))
        {
            var before = Resident();
            today = new Today(library, entities, capacity);
            Fill("today", (e, t, at) => today.Players.Start(e, t, at), () => today.Tick());
            for (var i = 0; i < 40; i++) today.Tick();
            var after = Resident();
            Console.WriteLine($"memory today residentBytes={after - before} perEntity={(after - before) / entities} perPlayback={(double)(after - before) / playing:F1} scoreBytes={ScoreBytes(today)} spanValueBytes={SpanBytes(today)}");
            list.Add(new Arm("today", Churning((e, t) => today.Players.Stop(e, t), (e, t, at) => today.Players.Start(e, t, at), () => today.Tick())));
        }
        var needsStream = arms.Any(static a => a is "ahead" or "totals");
        if (arms.Any(static a => a != "today"))
        {
            var clock = Stopwatch.StartNew();
            tables = new Tables(library, needsStream);
            Console.WriteLine($"bake ms={clock.Elapsed.TotalMilliseconds:F1} lazyBytes={tables.LazyBytes} everyTickBytes={tables.DenseBytes} segments={tables.SegmentCount} classes={tables.ClassCount}");
        }
        if (arms.Any(static a => a is "idle" or "edits" or "watch1" or "lazy64" or "lazyall" or "lazyy"))
        {
            var before = Resident();
            crowd = new Crowd(tables!, entities, capacity);
            Fill("lazy", (e, t, at) => crowd!.Start(e, t, at), () => crowd!.Tick());
            var after = Resident();
            Console.WriteLine($"memory lazy residentBytes={after - before} perEntity={(after - before) / entities} perPlayback={(double)(after - before) / playing:F1} computedPerEntity={crowd.Bytes / entities}");
        }
        Ahead Build(Tiles tiles, string what)
        {
            var before = Resident();
            var made = new Ahead(tables!, entities, capacity, reach, tiles);
            Fill(what, (e, t, at) => made.Start(e, t, at), () => made.Tick());
            for (var i = 0; i < 2 * reach; i++) made.Tick();
            var after = Resident();
            Console.WriteLine($"memory {what} residentBytes={after - before} perEntity={(after - before) / entities} perPlayback={(double)(after - before) / playing:F1} statePerEntity={made.StateBytes / entities} tilePerEntity={made.TileBytes / entities}");
            return made;
        }
        if (arms.Contains("ahead")) ahead = Build(Tiles.Outputs, "ahead");
        if (arms.Contains("totals")) totals = Build(Tiles.Totals, "totals");
        var pick = new Random(3);
        var chosen = new int[entities];
        var outputs = new Outputs[entities];
        void Look(int count)
        {
            crowd!.Settle(chosen.AsSpan(0, count), outputs);
            for (var i = 0; i < count; i++) sink += outputs[i].X + outputs[i].Y + outputs[i].Stamina + outputs[i].Health;
        }
        foreach (var arm in arms)
            switch (arm)
            {
                case "edits": list.Add(new Arm("lazy, edits only", Churning(crowd!.Stop, (e, t, at) => crowd!.Start(e, t, at), () => crowd!.Tick()))); break;
                case "watch1":
                    list.Add(new Arm("lazy, 1% read", () =>
                    {
                        crowd!.Tick();
                        var count = Math.Max(1, entities / 100);
                        for (var i = 0; i < count; i++) chosen[i] = pick.Next(entities);
                        Look(count);
                    }));
                    break;
                case "lazy64":
                    list.Add(new Arm("lazy, all per 64", () =>
                    {
                        crowd!.Tick();
                        var count = 0;
                        for (var e = crowd.Now & 63; e < entities; e += 64) chosen[count++] = e;
                        Look(count);
                    }));
                    break;
                case "lazyall":
                    list.Add(new Arm("lazy, all read", () =>
                    {
                        crowd!.Tick();
                        for (var e = 0; e < entities; e++) chosen[e] = e;
                        Look(entities);
                    }));
                    break;
                case "lazyy": list.Add(new Arm("lazy, all Y read", () => { crowd!.Tick(); for (var e = 0; e < entities; e++) sink += crowd.ReadY(e); })); break;
                case "ahead": list.Add(new Arm("ahead, all outputs", Churning(ahead!.Stop, (e, t, at) => ahead!.Start(e, t, at), () => ahead!.Tick()))); break;
                case "totals": list.Add(new Arm("totals, all outputs", Churning(totals!.Stop, (e, t, at) => totals!.Start(e, t, at), () => totals!.Tick()))); break;
            }
        foreach (var arm in list) arm.Warm(budget);
        for (var r = 0; r < rounds; r++)
            foreach (var arm in list) arm.Round(budget);
        if (arms.Contains("idle"))
        {
            var idle = new Arm("lazy, nothing read", () => crowd!.Tick());
            idle.Warm(0.1);
            for (var r = 0; r < rounds; r++) idle.Round(0.5);
            list.Add(idle);
        }
        foreach (var arm in list) Console.WriteLine(arm.Line(playing));
        Console.WriteLine($"sink={sink:G4}");
        today?.Dispose();
        crowd?.Dispose();
        ahead?.Dispose();
        totals?.Dispose();
        tables?.Dispose();
        return 0;
    }

    static unsafe long ScoreBytes(Today today)
    {
        var score = today.Store.Score;
        return (long)(score.Cells + 1) * 4 + (long)score.Start[score.Cells] * sizeof(Tl.KindSpan);
    }

    static long SpanBytes(Today today)
    {
        long bytes = 0;
        for (var k = 0; k < today.Store.KindCount; k++) bytes += today.Store.SpanValueBytes(k) + today.Store.PulseValueBytes(k);
        return bytes;
    }
}
