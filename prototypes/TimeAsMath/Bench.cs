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

        internal void Warm(double milliseconds, int least)
        {
            var clock = Stopwatch.StartNew();
            for (var i = 0; i < least || clock.Elapsed.TotalMilliseconds < milliseconds; i++) step();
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
        var budget = Number("--ms", 300);
        var repeat = args.Contains("--repeat");
        var arms = Arg("--arms", "today,idle,watch1,lazy64,lazyall,stream").Split(',');
        var shape = new ShapeOptions(stretch);
        var library = Shape.Library(shape);
        long playing = (long)entities * active;
        Console.WriteLine($"cell rows={entities} active={active} stretch={stretch} durations={30 * stretch}-{60 * stretch} starts={(repeat ? "repeating" : "random")} reach={reach} rounds={rounds} dotnet={Environment.Version}");

        ushort Timeline(int e, int k, Random random) => repeat ? (ushort)(1 + (e * 7 + k * 13) % Shape.Timelines) : (ushort)(1 + random.Next(Shape.Timelines));
        ushort At(int e, int k, Random random) => repeat ? (ushort)((e * 31 + k * 17) % (30 * stretch)) : (ushort)random.Next(30 * stretch);

        var list = new List<Arm>();
        Today? today = null;
        Crowd? crowd = null;
        Stream? stream = null;
        Tables? tables = null;
        double sink = 0;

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
            today = new Today(library, entities, active);
            Fill("today", (e, t, at) => today.Players.Start(e, t, at), () => today.Tick());
            for (var i = 0; i < 40; i++) today.Tick();
            var after = Resident();
            Console.WriteLine($"memory today residentBytes={after - before} perEntity={(after - before) / entities} perPlayback={(double)(after - before) / playing:F1} scoreBytes={ScoreBytes(today)} spanValueBytes={SpanBytes(today)}");
            list.Add(new Arm("today", () => today.Tick()));
        }
        var needsStream = arms.Contains("stream");
        if (arms.Any(static a => a != "today"))
        {
            var clock = Stopwatch.StartNew();
            tables = new Tables(library, needsStream);
            Console.WriteLine($"bake ms={clock.Elapsed.TotalMilliseconds:F1} lazyBytes={tables.LazyBytes} everyTickBytes={tables.DenseBytes} segments={tables.SegmentCount} classes={tables.ClassCount}");
        }
        if (arms.Any(static a => a is "idle" or "watch1" or "lazy64" or "lazyall" or "lazyy"))
        {
            var before = Resident();
            crowd = new Crowd(tables!, entities, active);
            Fill("lazy", (e, t, at) => crowd.Start(e, t, at), () => crowd.Tick());
            var after = Resident();
            Console.WriteLine($"memory lazy residentBytes={after - before} perEntity={(after - before) / entities} perPlayback={(double)(after - before) / playing:F1} computedPerEntity={crowd.Bytes / entities}");
        }
        if (needsStream)
        {
            var before = Resident();
            stream = new Stream(tables!, entities, active, reach);
            Fill("stream", (e, t, at) => stream.Start(e, t, at), () => stream.Tick());
            for (var i = 0; i < 2 * reach; i++) stream.Tick();
            var after = Resident();
            Console.WriteLine($"memory stream residentBytes={after - before} perEntity={(after - before) / entities} perPlayback={(double)(after - before) / playing:F1} statePerEntity={stream.StateBytes / entities} tilePerEntity={stream.TileBytes / entities}");
        }
        var pick = new Random(3);
        void Look(int e)
        {
            var o = crowd!.Settle(e);
            sink += o.X + o.Y + o.Stamina + o.Health;
        }
        foreach (var arm in arms)
            switch (arm)
            {
                case "watch1": list.Add(new Arm("lazy, 1% read", () => { crowd!.Tick(); for (var i = 0; i < Math.Max(1, entities / 100); i++) Look(pick.Next(entities)); })); break;
                case "lazy64": list.Add(new Arm("lazy, all per 64", () => { crowd!.Tick(); for (var e = crowd.Now & 63; e < entities; e += 64) Look(e); })); break;
                case "lazyall": list.Add(new Arm("lazy, all read", () => { crowd!.Tick(); for (var e = 0; e < entities; e++) Look(e); })); break;
                case "lazyy": list.Add(new Arm("lazy, all Y read", () => { crowd!.Tick(); for (var e = 0; e < entities; e++) sink += crowd.ReadY(e); })); break;
                case "stream": list.Add(new Arm("every tick, all", () => stream!.Tick())); break;
            }
        foreach (var arm in list) arm.Warm(budget * 2, 64);
        for (var r = 0; r < rounds; r++)
            foreach (var arm in list) arm.Round(budget);
        if (arms.Contains("idle"))
        {
            var idle = new Arm("lazy, nothing read", () => crowd!.Tick());
            idle.Warm(1, 1 << 16);
            for (var r = 0; r < rounds; r++) idle.Round(0.5);
            list.Add(idle);
        }
        foreach (var arm in list) Console.WriteLine(arm.Line(playing));
        Console.WriteLine($"sink={sink:G4}");
        today?.Dispose();
        crowd?.Dispose();
        stream?.Dispose();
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
