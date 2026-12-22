using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using KindFeatures;

return Run(args);

static int Run(string[] args)
{
    if (args.Contains("--help") || args.Contains("--list")) return List();
    var quick = args.Contains("--quick");
    var shapes = Arg("--shapes", quick ? "10000x40,10000x4L,200000x2" : "10000x40,50000x100,1000000x2,1000000x4,10000x4L,1000000x1L").Split(',').Select(Shape.Parse).ToArray();
    var names = Arg("--features", quick ? "all" : "calm").Split(',');
    var features = names is ["all"] ? Features.List : names.Select(static n => Features.List.FirstOrDefault(f => f.Name == n) ?? throw new ArgumentException("No feature '" + n + "'; see --list.")).ToArray();
    var mixes = Arg("--mixes", "");
    var budget = double.Parse(Arg("--time", quick ? "1" : "20"), CultureInfo.InvariantCulture);
    var rounds = int.Parse(Arg("--rounds", quick ? "3" : "5"), CultureInfo.InvariantCulture);
    var workers = int.Parse(Arg("--workers", "0"), CultureInfo.InvariantCulture);
    var part = Arg("--part", "1/1").Split('/').Select(static n => int.Parse(n, CultureInfo.InvariantCulture)).ToArray();
    var json = Arg("--json", "");
    var arm = Arg("--arm", "");
    var memory = args.Contains("--memory");
    var control = args.Contains("--control");
    var solo = args.Contains("--solo");
    var failed = false;
    var first = true;
    if (arm.Length == 0) Console.WriteLine(memory ? Row.MemoryHead : Row.Head);
    foreach (var shape in shapes)
        for (var f = 0; f < features.Length; f++)
        {
            if (f % part[1] != part[0] - 1) continue;
            var feature = features[f];
            foreach (var mix in mixes switch { "" => [feature.Quick], "all" => feature.Mixes, _ => mixes.Split(',').Select(static m => double.Parse(m, CultureInfo.InvariantCulture)).ToArray() })
            {
                var scenario = feature.On(shape, mix);
                if (workers != 0) scenario = scenario with { Workers = workers };
                if (scenario.Workers > Environment.ProcessorCount)
                {
                    Console.WriteLine($"{feature.Name} {shape}: skipped, {scenario.Workers} workers need {scenario.Workers} cores and this process may use {Environment.ProcessorCount}");
                    continue;
                }
                var row = new Row { Feature = feature.Name, What = feature.What, Mix = mix, Shape = shape.ToString(), Workers = scenario.Workers, Control = control };
                if (arm.Length != 0)
                {
                    Console.WriteLine(Memory(scenario, shape, arm == "new" && !control).ToString(CultureInfo.InvariantCulture));
                    continue;
                }
                if (memory)
                {
                    row.NewBytes = Child(args, feature.Name, mix, shape, "new");
                    row.TodayBytes = Child(args, feature.Name, mix, shape, "today");
                    Console.WriteLine(row.MemoryLine);
                }
                else
                {
                    Measure(row, scenario, shape, new Limits(budget, rounds, quick ? first ? 1500 : 150 : first ? 3000 : 1000, quick, control, solo));
                    first = false;
                    Console.WriteLine(row.Line);
                    if (row.Diff != null) Console.WriteLine($"DIFF {feature.Name} mix {mix.ToString(CultureInfo.InvariantCulture)} {shape}: {row.Diff}");
                    failed |= row.Diff != null;
                }
                if (json.Length != 0) File.AppendAllText(json, JsonSerializer.Serialize(row) + "\n");
            }
        }
    return failed ? 1 : 0;

    string Arg(string name, string fallback)
    {
        var at = Array.IndexOf(args, name);
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
    }
}

static int List()
{
    foreach (var f in Features.List)
        Console.WriteLine($"{f.Name,-14} mixes {string.Join(",", f.Mixes.Select(static m => m.ToString(CultureInfo.InvariantCulture))),-10} default {f.Quick.ToString(CultureInfo.InvariantCulture),-5} {f.What}");
    return 0;
}

static void Measure(Row row, Scenario scenario, Shape shape, Limits pace)
{
    var script = new Script(scenario, Library.Of(scenario.Library), shape);
    if (scenario.Reload) Library.Of(scenario.Library with { Seed = 1 });
    script.Fill(0);
    using var today = new Arm(false, scenario, script, shape, new Arm.Columns(scenario, shape.Rows));
    using var fresh = new Arm(!pace.Control, scenario, script, shape, new Arm.Columns(scenario, shape.Rows));
    (row.NewSetupMs, row.TodaySetupMs) = (fresh.SetupMs, today.SetupMs);
    var full = scenario.Rollback switch { 0 => Script.Window, < 3 => Script.Window / 2, _ => Script.Window / 8 };
    var frames = pace.Quick && !scenario.Patterned ? Math.Max(1, full / 8) : full;
    var end = 0;
    var clock = Stopwatch.StartNew();
    while (end < 2 * frames || clock.Elapsed.TotalMilliseconds < pace.WarmMs && end < 32 * Script.Window)
    {
        Next();
        today.RunTo(end);
        fresh.RunTo(end);
        row.Diff ??= fresh.DiffColumns(today) is { } early ? $"by step {end}: {early}" : null;
    }
    if (pace.Quick && !scenario.Patterned)
    {
        var seconds = clock.Elapsed.TotalSeconds / end * pace.Rounds;
        while (frames < full && frames * 2 * seconds < pace.Seconds && end % (frames * 2) == 0) frames *= 2;
    }
    var mine = new List<double>();
    var its = new List<double>();
    var packed = 0.0;
    clock.Restart();
    while (mine.Count < pace.Rounds || clock.Elapsed.TotalSeconds < pace.Seconds && mine.Count < 3 * pace.Rounds)
    {
        Next();
        if (pace.Solo) { Round(fresh, mine, ref row.NewAlloc); packed += fresh.Packed; continue; }
        if ((mine.Count & 1) == 0) { Round(today, its, ref row.TodayAlloc); Round(fresh, mine, ref row.NewAlloc); }
        else { Round(fresh, mine, ref row.NewAlloc); Round(today, its, ref row.TodayAlloc); }
        packed += fresh.Packed;
        row.Diff ??= fresh.DiffColumns(today) is { } diff ? $"by step {end}: {diff}" : null;
        if (mine.Count >= 3 && clock.Elapsed.TotalSeconds > 3 * pace.Seconds) break;
    }
    row.Playing = fresh.Playing();
    row.Diff ??= !pace.Solo && fresh.DiffSlots(today) is { } last ? $"by step {end}: {last}" : null;
    row.Rounds = mine.Count;
    row.Steps = mine.Count * frames;
    row.Packed = packed / mine.Count / shape.Rows;
    row.Requests = (double)script.Planned / script.Filled;
    (row.NewMs, row.NewMin, row.NewMax) = Middle(mine);
    (row.TodayMs, row.TodayMin, row.TodayMax) = pace.Solo ? default : Middle(its);

    void Next()
    {
        if (end == script.Filled) script.Fill(end);
        end += frames;
    }

    void Round(Arm arm, List<double> times, ref long allocated)
    {
        var before = Allocated();
        var start = Stopwatch.GetTimestamp();
        arm.RunTo(end);
        var ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        allocated += Allocated() - before;
        times.Add(ms / frames);
    }

    long Allocated() => scenario.Workers > 1 ? GC.GetTotalAllocatedBytes(true) : GC.GetAllocatedBytesForCurrentThread();
}

static (double Median, double Least, double Most) Middle(List<double> times)
{
    times.Sort();
    var half = times.Count / 2;
    return ((times.Count & 1) != 0 ? times[half] : (times[half - 1] + times[half]) / 2, times[0], times[^1]);
}

static double Child(string[] args, string feature, double mix, Shape shape, string arm)
{
    var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true };
    if (Path.GetFileNameWithoutExtension(start.FileName) == "dotnet") start.ArgumentList.Add(typeof(Arm).Assembly.Location);
    string[] own = ["--memory", "--arm", arm, "--features", feature, "--mixes", mix.ToString(CultureInfo.InvariantCulture), "--shapes", shape.ToString()];
    foreach (var text in own) start.ArgumentList.Add(text);
    if (args.Contains("--control")) start.ArgumentList.Add("--control");
    using var child = Process.Start(start)!;
    var text1 = child.StandardOutput.ReadToEnd();
    child.WaitForExit();
    return child.ExitCode == 0 ? double.Parse(text1, CultureInfo.InvariantCulture) : throw new InvalidOperationException(text1);
}

static double Memory(Scenario scenario, Shape shape, bool packs)
{
    var script = new Script(scenario, Library.Of(scenario.Library), shape);
    if (scenario.Reload) Library.Of(scenario.Library with { Seed = 1 });
    script.Fill(0);
    script.Fill(Script.Window);
    var columns = new Arm.Columns(scenario, shape.Rows);
    var before = Resident();
    using var arm = new Arm(packs, scenario, script, shape, columns);
    arm.RunTo(2 * Script.Window);
    var bytes = Resident() - before;
    return bytes / (double)arm.Playing();
}

[DllImport("libc", EntryPoint = "malloc_trim")] static extern int Trim(nuint pad);

static long Resident()
{
    if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException("--memory reads /proc/self/status.");
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
    _ = Trim(0);
    var line = File.ReadLines("/proc/self/status").First(static l => l.StartsWith("RssAnon:", StringComparison.Ordinal));
    return long.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1], CultureInfo.InvariantCulture) * 1024;
}

readonly record struct Limits(double Seconds, int Rounds, double WarmMs, bool Quick, bool Control, bool Solo);
