using System.Diagnostics;
using System.Globalization;

#if FIGHT_FUSED
namespace FightFused;
#else
namespace Fight;
#endif

sealed class Timing
{
    public required string Name;
    public required long[][] Runs;
    public required double[] Setup;
    public required double[] First;
    public long Allocated;
    public ulong Hash;

    public double[] Of(int steps, params int[] phases)
    {
        var result = new double[steps];
        var across = new double[Runs.Length];
        for (var s = 0; s < steps; s++)
        {
            for (var r = 0; r < Runs.Length; r++) across[r] = Sum(Runs[r], s, phases);
            result[s] = Stats.Median(across);
        }
        return result;
    }

    public double Slowest(int steps, params int[] phases)
    {
        var worst = 0d;
        foreach (var run in Runs)
            for (var s = 0; s < steps; s++) worst = Math.Max(worst, Sum(run, s, phases));
        return worst;
    }

    static double Sum(long[] run, int step, int[] phases)
    {
        var sum = 0L;
        foreach (var phase in phases) sum += run[step * Phase.Count + phase];
        return sum * 1e9 / Stopwatch.Frequency;
    }
}

static class Stats
{
    public static double Median(ReadOnlySpan<double> values) => At(values, 0.5);

    public static double At(ReadOnlySpan<double> values, double share)
    {
        var sorted = values.ToArray();
        Array.Sort(sorted);
        var at = share * (sorted.Length - 1);
        var low = (int)at;
        return low + 1 == sorted.Length ? sorted[low] : sorted[low] + (sorted[low + 1] - sorted[low]) * (at - low);
    }
}

sealed class Measure(Library library, Options options, int runs, int warmSteps, int betweenMegabytes, int stepsPerSecond)
{
    static readonly int[] Tl = [Phase.Send, Phase.Tick, Phase.Systems], Game = [Phase.Decide, Phase.Move];
    readonly long[] _between = new long[betweenMegabytes * (1 << 20) / sizeof(long)];
    readonly long _pace = stepsPerSecond == 0 ? 0 : Stopwatch.Frequency / stepsPerSecond;
    long _sink, _due;

    public void Warm(Shape shape, double seconds)
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed.TotalSeconds < seconds)
            foreach (var exact in (bool[])[false, true]) Run(library, shape, exact, 300, null, out _, out _, out _, out _);
    }

    void Run(Library library, Shape shape, bool exact, int steps, long[]? into, out double setup, out double first, out long allocated, out ulong hash)
    {
        Span<long> at = stackalloc long[Phase.Count + 1];
        var from = Stopwatch.GetTimestamp();
        using var world = new FightWorld(library, shape, options with { Exact = exact });
        setup = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
        world.Run(at);
        first = Stopwatch.GetElapsedTime(at[Phase.Send], at[Phase.Systems + 1]).TotalMilliseconds;
        for (var s = 1; s < warmSteps; s++) world.Run(at);
        var before = GC.GetTotalAllocatedBytes(true);
        for (var s = 0; s < steps; s++)
        {
            if (into != null) Between();
            world.Run(at);
            if (into == null) continue;
            for (var p = 0; p < Phase.Count; p++) into[s * Phase.Count + p] = at[p + 1] - at[p];
        }
        allocated = GC.GetTotalAllocatedBytes(true) - before;
        if (world.Dropped != 0 || world.Full) throw new InvalidOperationException($"{shape.Name} dropped {world.Dropped} requests or pulses, order list full: {world.Full}.");
        hash = world.Hash();
    }

    void Between()
    {
        var sum = 0L;
        for (var i = 0; i < _between.Length; i += 8) sum += _between[i]++;
        _sink += sum;
        if (_pace == 0) return;
        var left = _due - Stopwatch.GetTimestamp();
        if (left > 0) Thread.Sleep(TimeSpan.FromSeconds(left / (double)Stopwatch.Frequency));
        _due = Math.Max(_due, Stopwatch.GetTimestamp()) + _pace;
    }

    Timing[] Time(Shape shape, int steps)
    {
        var arms = ((string Name, bool Exact)[])[("packed", false), ("exact", true)];
        var timings = arms.Select(a => new Timing { Name = a.Name, Runs = [.. Enumerable.Range(0, runs).Select(_ => new long[steps * Phase.Count])], Setup = new double[runs], First = new double[runs] }).ToArray();
        foreach (var (_, exact) in arms) Run(library, shape, exact, steps, null, out _, out _, out _, out _);
        for (var r = 0; r < runs; r++)
            for (var a = 0; a < arms.Length; a++)
            {
                var timing = timings[a];
                Run(library, shape, arms[a].Exact, steps, timing.Runs[r], out timing.Setup[r], out timing.First[r], out var allocated, out timing.Hash);
                timing.Allocated = Math.Max(timing.Allocated, allocated);
            }
        if (timings[0].Hash != timings[1].Hash) throw new InvalidOperationException($"{shape.Name}: the packed and the exact run ended in different states.");
        return timings;
    }

    public TrackResult Against(Library changed, string kind, string change, Shape shape, int steps)
    {
        var (playing, packed, packedBefore) = Follow(changed, shape, steps);
        Library[] arms = [library, changed];
        var timings = arms.Select(_ => new Timing { Name = kind, Runs = [.. Enumerable.Range(0, runs).Select(_ => new long[steps * Phase.Count])], Setup = new double[runs], First = new double[runs] }).ToArray();
        for (var clock = Stopwatch.StartNew(); clock.Elapsed.TotalSeconds < 0.5;)
            foreach (var arm in arms) Run(arm, shape, false, steps, null, out _, out _, out _, out _);
        for (var r = 0; r < runs; r++)
            for (var i = 0; i < arms.Length; i++)
            {
                var a = (i + r) % arms.Length;
                Run(arms[a], shape, false, steps, timings[a].Runs[r], out timings[a].Setup[r], out timings[a].First[r], out _, out _);
            }
        return new()
        {
            Kind = kind, Change = change, Shape = shape.Name, Fighters = shape.Fighters, Workers = options.Workers, Runs = runs, Steps = steps, WarmSteps = warmSteps, BetweenMegabytes = betweenMegabytes, StepsPerSecond = stepsPerSecond,
            Timelines = changed.Changed.Count(static c => c > 0), Tracks = changed.Changed.Sum(), Playing = playing / shape.Fighters, Packed = packed / shape.Fighters, PackedBefore = packedBefore / shape.Fighters,
            LibraryBytes = changed.Bytes.Length, LibraryBytesBefore = library.Bytes.Length,
            Ms = Middle(1, Tl), MsBefore = Middle(0, Tl), SendMs = Middle(1, Phase.Send) - Middle(0, Phase.Send), TickMs = Middle(1, Phase.Tick) - Middle(0, Phase.Tick), SystemsMs = Middle(1, Phase.Systems) - Middle(0, Phase.Systems), GameMs = Middle(1, Game) - Middle(0, Game),
        };

        double Middle(int arm, params int[] phases) => timings[arm].Of(steps, phases).Average() / 1e6;
    }

    (double Playing, double Packed, double PackedBefore) Follow(Library changed, Shape shape, int steps)
    {
        Span<long> at = stackalloc long[Phase.Count + 1];
        using var before = new FightWorld(library, shape, options);
        using var after = new FightWorld(changed, shape, options);
        Census first = new(before), second = new(after);
        double playing = 0, packed = 0, packedBefore = 0;
        for (var s = 0; s < warmSteps + steps; s++)
        {
            before.Run(at);
            after.Run(at);
            if (!before.SameOrders(after)) throw new InvalidOperationException($"{shape.Name}: with other tracks the fighters did something else in step {s}.");
            if (s < warmSteps) continue;
            packedBefore += first.Read().Packed;
            packed += second.Read().Packed;
            playing += second.Playing(changed.Changed);
        }
        return (playing / steps, packed / steps, packedBefore / steps);
    }

    StepFacts[] Count(Shape shape, int steps, out FightTotals totals)
    {
        Span<long> at = stackalloc long[Phase.Count + 1];
        using var world = new FightWorld(library, shape, options);
        var census = new Census(world);
        for (var s = 0; s < warmSteps; s++) world.Run(at);
        var from = world.Tally;
        var facts = new StepFacts[steps];
        for (var s = 0; s < steps; s++)
        {
            world.Run(at);
            facts[s] = census.Read();
        }
        totals = new(world.Kinds.KindCount, world.Players.SlotsPerEntity, from, world.Tally);
        return facts;
    }

    public Result Report(Shape shape, int steps, string? folder)
    {
        var facts = Count(shape, steps, out var totals);
        var timings = Time(shape, steps);
        if (folder != null) Save(shape, steps, folder, facts, timings);
        double fighters = shape.Fighters, live = facts.Average(static f => f.Live), seconds = steps / 60d;
        return new()
        {
            Shape = shape.Name, Game = shape.Game, Fighters = shape.Fighters, Workers = options.Workers, Runs = runs, Steps = steps, WarmSteps = warmSteps, BetweenMegabytes = betweenMegabytes, StepsPerSecond = stepsPerSecond, Without = options.Left, Twice = options.Doubled,
            Kinds = totals.Kinds, SlotsPerFighter = totals.Slots, LibraryBytes = library.Bytes.Length, TimelinesPerFighter = live / fighters, MostTimelines = facts.Max(static f => f.MostLive), OverSlots = Share(static f => f.Spilled),
            Starts = Each(static f => f.Starts), Stops = Each(static f => f.Stops), Pauses = Each(static f => f.Pauses), SpeedChanges = Each(static f => f.Speeds), Pulses = Each(static f => f.Pulses),
            Attacks = totals.PerSecond(static t => t.Attacks, seconds, fighters), Hits = totals.PerSecond(static t => t.Hits, seconds, fighters),
            Packed = Share(static f => f.Packed), PackedLowest = facts.Min(f => f.Packed / fighters), InHitStop = Share(static f => f.Paused), AtOtherSpeed = Share(static f => f.Hurried), Asked = Share(static f => f.Asked),
            Unexplained = Share(static f => f.Other), Resting = Share(static f => f.Resting), Arms = [.. timings.Select(Of)],
        };

        double Each(Func<StepFacts, int> of) => facts.Sum(f => (long)of(f)) / seconds / fighters;
        double Share(Func<StepFacts, int> of) => facts.Average(of) / fighters;

        ArmResult Of(Timing timing)
        {
            var tl = timing.Of(steps, Tl);
            var middle = Stats.Median(tl);
            return new()
            {
                Arm = timing.Name, MedianMs = middle / 1e6, P99Ms = Stats.At(tl, 0.99) / 1e6, SlowestStepMs = tl.Max() / 1e6, SlowestSeenMs = timing.Slowest(steps, Tl) / 1e6, NsPerFighter = middle / fighters, NsPerTimeline = middle / live,
                SendMs = Middle(Phase.Send), TickMs = Middle(Phase.Tick), SystemsMs = Middle(Phase.Systems), GameMs = Middle(Game), SetupMs = Stats.Median(timing.Setup), FirstStepMs = Stats.Median(timing.First), AllocatedBytes = timing.Allocated,
            };

            double Middle(params int[] phases) => Stats.Median(timing.Of(steps, phases)) / 1e6;
        }
    }

    static void Save(Shape shape, int steps, string folder, StepFacts[] facts, Timing[] timings)
    {
        Directory.CreateDirectory(folder);
        using var file = new StreamWriter(Path.Combine(folder, $"{shape.Name}.csv"));
        file.WriteLine($"step,{StepFacts.Header},{string.Join(',', timings.SelectMany(static t => Phase.Names.Select(p => $"{t.Name}_{p}_ns").Append($"{t.Name}_tl_ns")))}");
        var columns = timings.SelectMany(t => Enumerable.Range(0, Phase.Count).Select(p => t.Of(steps, p)).Append(t.Of(steps, Tl))).ToArray();
        for (var s = 0; s < steps; s++) file.WriteLine($"{s},{facts[s]},{string.Join(',', columns.Select(c => c[s].ToString("F0", CultureInfo.InvariantCulture)))}");
    }
}

readonly record struct FightTotals(int Kinds, int Slots, Tally From, Tally To)
{
    public double PerSecond(Func<Tally, long> of, double seconds, double fighters) => (of(To) - of(From)) / seconds / fighters;
}
