using System.Diagnostics;
using Tl;

namespace SimdColumns;

public sealed record Plan(int Rows, int Active, string Starts, string Layout, float Scale, bool Pack, bool Floats, bool User, int Workers, int Rounds, bool Skip, int Sets, int Ahead, int Churn);

public static unsafe class Bench
{
    public static double Median(int samples, int repeat, Action body)
    {
        var times = new double[samples];
        for (var i = 0; i < samples; i++)
        {
            var start = Stopwatch.GetTimestamp();
            for (var r = 0; r < repeat; r++) body();
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds / repeat;
        }
        Array.Sort(times);
        return times[samples / 2];
    }

    static double Median(List<double> values)
    {
        if (values.Count == 0) return 0;
        values.Sort();
        return values[values.Count / 2];
    }

    static long Resident()
    {
        Trim(0);
        GC.Collect(2, GCCollectionMode.Aggressive, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Aggressive, true, true);
        foreach (var line in File.ReadLines("/proc/self/status"))
            if (line.StartsWith("RssAnon:", StringComparison.Ordinal)) return long.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]) * 1024;
        return 0;
    }

    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "malloc_trim")] static extern int Trim(nuint pad);

    static void Fill(Plan plan, Action<int, ushort, ushort> start)
    {
        var state = 0xA5A5A5A5u;
        var block = Math.Max(1, plan.Rows / plan.Sets);
        for (var row = 0; row < plan.Rows; row++)
        {
            var e = plan.Layout == "grouped" ? row / block % plan.Sets + plan.Sets * (row % block) : row;
            for (var k = 0; k < plan.Active; k++)
            {
                var timeline = plan.Starts == "random" ? (int)(Shape.Next(ref state) % Shape.Timelines) : (int)((e % plan.Sets * 7L + k * 13) % Shape.Timelines);
                var tick = plan.Starts == "shape" ? (int)((e * 31L + k * 17) % Shape.Shortest) : (int)(Shape.Next(ref state) % (uint)Shape.DurationOf(timeline));
                start(row, (ushort)(1 + timeline), (ushort)tick);
            }
        }
    }

    public static int Run(Plan plan)
    {
        var library = Shape.Library(8, plan.Scale, false);
        using var workers = plan.Workers > 1 ? new TlWorkers(plan.Workers) : null;
        using var theirs = new Data(plan.Rows);
        using var ours = new Data(plan.Rows);
        using var line = new Data(plan.Rows);

        const int steps = Tables.Ahead;
        var before = Resident();
        var clock = Stopwatch.StartNew();
        Today? today = null;
        if (!plan.Skip)
        {
            today = new Today(library, theirs, plan.Active);
            Fill(plan, today.Players.Start);
            today.Step(true, workers);
        }
        var todaySetup = clock.Elapsed.TotalMilliseconds;
        for (var i = 1; i < steps; i++) today?.Step(true, workers);
        var todayBytes = Resident() - before;

        clock.Restart();
        using var tables = new Tables(library, Today.KindNames, plan.Floats);
        var tableSetup = clock.Elapsed.TotalMilliseconds;
        before = Resident();
        clock.Restart();
        using var columns = new Columns(tables, plan.Rows, plan.Active) { AheadFrom = plan.Ahead };
        Fill(plan, columns.Start);
        columns.Step(true, in ours.Bodies, plan.User, workers);
        var packed = plan.Pack ? columns.Pack() : 0;
        var columnSetup = clock.Elapsed.TotalMilliseconds;
        for (var i = 1; i < steps; i++) columns.Step(true, in ours.Bodies, plan.User, workers);
        var columnBytes = Resident() - before;

        var ids = plan.Churn == 0 ? [] : new ushort[(long)plan.Rows * plan.Active];
        var filled = 0;
        if (plan.Churn != 0) Fill(plan, (_, timeline, _) => ids[filled++] = timeline);
        List<double> a = new(), b = new(), c = new(), worstA = new(), worstB = new();
        long allocated = 0;
        for (var round = -1; round < plan.Rounds; round++)
        {
            Time(a, worstA, 0x51u, (e, id) => { today!.Players.Stop(e, id); today.Players.Start(e, id); }, () => today!.Step(true, workers), today != null);
            Time(b, worstB, 0x51u, (e, id) => { columns.Stop(e, id); columns.Start(e, id); }, () =>
            {
                var heap = GC.GetAllocatedBytesForCurrentThread();
                columns.Step(true, in ours.Bodies, plan.User, workers);
                allocated += GC.GetAllocatedBytesForCurrentThread() - heap;
            }, true);
            Time(c, new(), 1, (_, _) => { }, () => Plain.Columns(in line.Bodies, plan.Rows, 1f, 2f, 1, 1), true);
            if (round >= 0) continue;
            allocated = 0;

            void Time(List<double> into, List<double> worst, uint seed, Action<int, ushort> restart, Action body, bool run)
            {
                var state = seed + (uint)(round + 1) * 0x9E3779B9u;
                double sum = 0, most = 0;
                for (var i = 0; run && i < steps; i++)
                {
                    var start = Stopwatch.GetTimestamp();
                    for (var n = 0; n < plan.Churn; n++)
                    {
                        var e = (int)(Shape.Next(ref state) % (uint)plan.Rows);
                        restart(e, ids[(long)e * plan.Active + Shape.Next(ref state) % (uint)plan.Active]);
                    }
                    body();
                    var ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    sum += ms;
                    most = Math.Max(most, ms);
                }
                if (round < 0) return;
                into.Add(sum / steps);
                worst.Add(most);
            }
        }
        var error = today == null ? "not compared" : theirs.Differs(ours) ?? today.Differs(columns) ?? "equal";
        double active = (double)plan.Rows * plan.Active, was = Median(a), now = Median(b), apply = Median(c);
        Console.WriteLine($"cell rows={plan.Rows} active={plan.Active} starts={plan.Starts} layout={plan.Layout} pack={plan.Pack} floats={tables.Floats} sets={plan.Sets} ahead={plan.Ahead} user={plan.User} workers={plan.Workers} churn={plan.Churn} wide={Kernels.Wide} " +
            $"todayMs={was:F3} columnsMs={now:F3} speedup={was / now:F1} todayNs={was * 1e6 / active:F2} columnsNs={now * 1e6 / active:F3} plainMs={apply:F3} abovePlainNs={(now - apply) * 1e6 / active:F3} todayWorstMs={Median(worstA):F2} columnsWorstMs={Median(worstB):F2} " +
            $"todayBytesPerPlayback={todayBytes / active:F1} columnsStateBytes={columns.PlaybackBytes / active:F2} columnsBytesPerPlayback={columns.Bytes / active:F2} columnsResidentPerPlayback={columnBytes / active:F1} tableBytes={tables.Bytes} bits={tables.Lift.Bits}+{tables.Damage.Bits}+{tables.Stat.Bits}@{tables.Key} packedColumns={packed} " +
            $"todaySetupMs={todaySetup:F0} tableSetupMs={tableSetup:F0} columnsSetupMs={columnSetup:F0} allocated={allocated} result={error}");
        today?.Dispose();
        return error is "equal" or "not compared" ? 0 : 1;
    }
}
