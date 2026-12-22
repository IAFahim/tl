using System.Diagnostics;
using System.Globalization;
using SharedPlaybacks;
using Tl;

unsafe
{
    var mode = Text("--mode", "bench");
    var starts = Enum.Parse<Starts>(Text("--starts", "Random"), true);
    var loops = !args.Contains("--once");
    var rough = args.Contains("--rough");
    var share = args.Contains("--share");
    var stretch = Number("--stretch", 1);
    var pool = Number("--pool", 0);
    var warmup = Number("--warmup", 48);
    var measure = Number("--measure", 32);
    var runs = Number("--runs", 3);
    var churn = double.Parse(Text("--churn", "0"), CultureInfo.InvariantCulture);
    var arms = Text("--arms", "tl,shared").Split(',');

    var workerCount = Number("--workers", 1);
    using var workers = workerCount > 1 ? new TlWorkers(workerCount) : null;

    var library = Shapes.Library(loops, rough, stretch);
    var watch = Stopwatch.StartNew();
    var baked = TodaysTl.Bake(library, loops, stretch);
    var bakeMs = watch.Elapsed.TotalMilliseconds;
    foreach (var cell in Text("--cells", "10000x40,50000x100,1000000x2,1000000x4").Split(','))
    {
        var at = cell.Split('x');
        var rows = int.Parse(at[0], CultureInfo.InvariantCulture);
        var active = int.Parse(at[1], CultureInfo.InvariantCulture);
        if (mode == "check") Check(rows, active);
        else Bench(rows, active);
    }

    string Text(string name, string fallback)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
    }

    int Number(string name, int fallback) => int.Parse(Text(name, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);

    void Fill(int rows, int active, Action<int, int, int> start)
    {
        var state = 0xA5F1523Du;
        for (var e = 0; e < rows; e++)
            for (var k = 0; k < active; k++)
            {
                Shapes.Place(starts, pool == 0 ? rows : pool, rows, e, k, stretch, ref state, out var timeline, out var tick);
                start(e, timeline, tick);
            }
    }

    void Churn(int rows, int active, ref uint state, Action<int, int> stop, Action<int, int, int> start)
    {
        for (var n = (int)(rows * (double)active * churn); n > 0; n--)
        {
            var e = (int)(Shapes.Next(ref state) % (uint)rows);
            var old = 1 + (int)(Shapes.Next(ref state) % Shapes.TimelineCount);
            var timeline = 1 + (int)(Shapes.Next(ref state) % Shapes.TimelineCount);
            var tick = (int)(Shapes.Next(ref state) % (uint)Shapes.DurationOf(timeline - 1, stretch));
            stop(e, old);
            start(e, timeline, tick);
        }
    }

    void Check(int rows, int active)
    {
        var slots = active + (churn > 0 || !loops ? Math.Max(2, active / 2) : 0);
        if (active <= 4 && slots > 4) slots = 4;
        using var shared = SharedTable.Create(baked, rows, slots, share);
        using var tl = new TodaysTl(library, rows, slots);
        using var a = new Columns(rows);
        using var b = new Columns(rows);
        for (var e = 0; rough && e < rows; e++)
        {
            a.At.Walk[e].Value = b.At.Walk[e].Value = 0.5f + e % 7 * 0.13f;
            a.At.Jump[e].Value = b.At.Jump[e].Value = 0.7f + e % 5 * 0.29f;
        }
        var state = 77u;
        long dropped = 0;
        Fill(rows, active, (e, t, tick) => { tl.Players.Start(e, (ushort)t, (ushort)tick); shared.Start(e, t, tick); });
        if (share) shared.ShareRows();
        for (var step = 0; step < measure + warmup; step++)
        {
            if (share && step % 20 == 10) shared.ShareRows();
            if (step > 0 && churn > 0)
                Churn(rows, active, ref state,
                    (e, t) => { tl.Players.Stop(e, (ushort)t); shared.Stop(e, t); },
                    (e, t, tick) =>
                    {
                        if (shared.Start(e, t, tick)) tl.Players.Start(e, (ushort)t, (ushort)tick);
                        else dropped++;
                    });
            tl.Step(in a.At, workers);
            shared.Step(in b.At, workers);
            if (Columns.Differ(a, b) is not { } difference) continue;
            Console.WriteLine($"check FAILED rows={rows} active={active} starts={starts} loops={loops} rough={rough} churn={churn} share={share} step={step}: {difference}");
            if (args.Contains("--trace"))
            {
                var entity = int.Parse(difference.Split(' ')[1], CultureInfo.InvariantCulture);
                var view = tl.Players.View;
                var slotsText = "";
                for (var s = 0; s < view.CountOf(entity); s++) slotsText += view.RunOf(entity)[s].Timeline == 0 ? "- " : $"{view.RunOf(entity)[s].Timeline}@{view.RunOf(entity)[s].Tick}{(view.RunOf(entity)[s].Flags == 0 ? "" : view.RunOf(entity)[s].Flags)} ";
                Console.WriteLine("tl     " + slotsText + Environment.NewLine + "shared " + shared.Describe(entity));
            }
            Environment.ExitCode = 1;
            return;
        }
        Console.WriteLine($"check ok rows={rows} active={active} slots={slots} starts={starts} loops={loops} rough={rough} churn={churn} share={share} steps={measure + warmup} rejectedStarts={dropped} hash={a.Hash():X16}={b.Hash():X16}");
    }

    void Bench(int rows, int active)
    {
        var slots = Number("--slots", active);
        var both = arms.Length == 2;
        var results = new double[2][];
        var setups = new double[2];
        var bytes = new long[2];
        var hashes = new ulong[2];
        var allocated = new long[2];
        double shareMs = 0, firstMs = 0;
        var sharedRows = 0;
        long evaluated = 0, sharedBytes = 0, dropped = 0;
        var perStep = (int)(rows * (double)active * churn);
        for (var arm = 0; arm < 2; arm++) results[arm] = new double[runs * measure];
        using var tlColumns = new Columns(arms.Contains("tl") ? rows : 1);
        using var ourColumns = new Columns(arms.Contains("shared") ? rows : 1);
        TodaysTl? tl = null;
        SharedTable? shared = null;
        if (arms.Contains("shared"))
        {
            var before = Resident();
            watch.Restart();
            shared = SharedTable.Create(baked, rows, slots, share);
            Fill(rows, active, (e, t, tick) => shared.Start(e, t, tick));
            setups[1] = watch.Elapsed.TotalMilliseconds;
            if (share)
            {
                watch.Restart();
                shared.ShareRows();
                shareMs = watch.Elapsed.TotalMilliseconds;
            }
            watch.Restart();
            shared.Step(in ourColumns.At, workers);
            firstMs = watch.Elapsed.TotalMilliseconds;
            for (var i = 0; i < 3; i++) shared.Step(in ourColumns.At, workers);
            bytes[1] = Resident() - before;
            sharedBytes = shared.TableBytes;
        }
        if (arms.Contains("tl"))
        {
            var before = Resident();
            watch.Restart();
            tl = new TodaysTl(library, rows, slots);
            Fill(rows, active, (e, t, tick) => tl.Players.Start(e, (ushort)t, (ushort)tick));
            tl.Step(in tlColumns.At, workers);
            setups[0] = watch.Elapsed.TotalMilliseconds;
            for (var i = 0; i < 3; i++) tl.Step(in tlColumns.At, workers);
            bytes[0] = Resident() - before;
        }
        const int Round = 16;
        var playing = churn > 0 && loops ? new ushort[(long)rows * active] : [];
        if (playing.Length != 0)
        {
            var at = 0;
            Fill(rows, active, (_, t, _) => playing[at++] = (ushort)t);
        }
        var requests = new (int Entity, ushort Old, ushort New, ushort Tick, bool Taken)[perStep * Round];
        var state = 77u;
        var count = 0;
        for (var done = -warmup; done < runs * measure; done += Round)
        {
            for (var i = 0; i < requests.Length; i++)
            {
                var e = (int)(Shapes.Next(ref state) % (uint)rows);
                var timeline = (ushort)(1 + Shapes.Next(ref state) % Shapes.TimelineCount);
                var tick = loops ? (ushort)(Shapes.Next(ref state) % (uint)Shapes.DurationOf(timeline - 1, stretch)) : (ushort)0;
                ushort old = 0;
                if (loops)
                {
                    ref var held = ref playing[(long)e * active + Shapes.Next(ref state) % active];
                    old = held;
                    held = timeline;
                }
                requests[i] = (e, old, timeline, tick, true);
            }
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; shared != null && i < Round; i++)
            {
                var from = Stopwatch.GetTimestamp();
                for (var r = i * perStep; r < (i + 1) * perStep; r++)
                {
                    ref var request = ref requests[r];
                    if (loops) shared.Stop(request.Entity, request.Old);
                    request.Taken = shared.Start(request.Entity, request.New, request.Tick);
                    if (!request.Taken) dropped++;
                }
                shared.Step(in ourColumns.At, workers);
                if (done >= 0) results[1][Math.Min(count + i, runs * measure - 1)] = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
            }
            if (done >= 0) allocated[1] += GC.GetAllocatedBytesForCurrentThread() - before;
            before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; tl != null && i < Round; i++)
            {
                var from = Stopwatch.GetTimestamp();
                for (var r = i * perStep; r < (i + 1) * perStep; r++)
                {
                    ref var request = ref requests[r];
                    if (loops) tl.Players.Stop(request.Entity, request.Old);
                    if (request.Taken) tl.Players.Start(request.Entity, request.New, request.Tick);
                }
                tl.Step(in tlColumns.At, workers);
                if (done >= 0) results[0][Math.Min(count + i, runs * measure - 1)] = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
            }
            if (done >= 0) allocated[0] += GC.GetAllocatedBytesForCurrentThread() - before;
            if (done < 0)
            {
                evaluated = shared?.Evaluated ?? 0;
                continue;
            }
            count += Round;
        }
        if (tl != null) hashes[0] = tlColumns.Hash();
        if (shared != null)
        {
            hashes[1] = ourColumns.Hash();
            sharedRows = shared.Rows;
            evaluated = (shared.Evaluated - evaluated) / count;
        }
        if (both && hashes[0] != hashes[1]) throw new InvalidOperationException("The arms ended in different states.");
        for (var arm = 0; arm < 2; arm++)
        {
            if (arm == 0 ? tl == null : shared == null) continue;
            var sorted = results[arm];
            Array.Sort(sorted);
            var ms = sorted[sorted.Length / 2];
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "{0,-6} {1}x{2} slots={3} starts={4}{18} loops={5} churn={6} workers={19} share={7} ms={8:F4} p10={9:F4} p90={10:F4} max={11:F4} nsPerActive={12:F3} setupMs={13:F0} residentPerPlayback={14:F2} alloc={15}{16} hash={17:X16}",
                arm == 0 ? "tl" : "shared", rows, active, slots, starts, loops, churn, share, ms, sorted[sorted.Length / 10], sorted[sorted.Length * 9 / 10], sorted[^1], ms * 1e6 / ((double)rows * active),
                setups[arm], bytes[arm] / ((double)rows * active), allocated[arm],
                arm == 0 ? "" : $" nativePerPlayback={shared!.NativeBytes / ((double)rows * active):F2} tableBytes={sharedBytes} rows={sharedRows} rowsPerStep={evaluated} shareMs={shareMs:F1} firstMs={firstMs:F1} dropped={dropped} bakeMs={bakeMs:F0}", hashes[arm], pool == 0 ? "" : ":" + pool, workerCount));
        }
        tl?.Dispose();
        shared?.Dispose();
    }

    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "malloc_trim")] static extern int Trim(nuint pad);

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
}
