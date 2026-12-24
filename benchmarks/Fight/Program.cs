using System.Globalization;
using System.Runtime.InteropServices;
#if FIGHT_FUSED
using FightFused;
#else
using Fight;
#endif

return Run(args);

static int Run(string[] args)
{
    var mode = args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal) ? args[0] : "measure";
    var shapes = Arg("--shapes", "all") is var list && list == "all" ? Shape.All : list.Split(',').Select(Shape.Of).ToArray();
    var options = Options.Of(args);
    var library = Library.Bake(options);
    switch (mode)
    {
        case "verify": return Verify(library, shapes, options, Number("--steps", 1200));
        case "measure": return Time(library, shapes, options, Number("--runs", 5), Number("--steps", 1200), Number("--warm", 300), Number("--between", 0), Number("--pace", 0), Arg("--out", ""), Arg("--json", ""));
        case "tracks": return EachTrack(library, shapes, options, Arg("--kinds", "all") is var names && names == "all" ? Tracks.All : Tracks.Of(names.Split(',')), Number("--runs", 5), Number("--steps", 1200), Number("--warm", 300), Number("--between", 0), Number("--pace", 0), Arg("--json", ""));
        case "export": return Export(library, shapes, options, Arg("--out", "."));
        case "trace": return Trace(library, shapes[0], options, Number("--steps", 600), Number("--show", -1));
        default: throw new ArgumentException($"No mode '{mode}'. The modes are measure, tracks, verify, trace and export.");
    }

    string Arg(string name, string fallback)
    {
        var at = Array.IndexOf(args, name);
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : fallback;
    }

    int Number(string name, int fallback) => int.Parse(Arg(name, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
}

static int Verify(Library library, Shape[] shapes, Options options, int steps)
{
    var failed = false;
    var at = new long[Phase.Count + 1];
    foreach (var shape in shapes)
    {
        using var world = new FightWorld(library, shape, options);
        using var exact = new FightWorld(library, shape, options with { Exact = true, Workers = 1 });
        string? diff = null;
        for (var i = 0; i < steps && diff == null; i++)
        {
            world.Run(at);
            exact.Run(at);
            diff = world.Differs(exact);
        }
        failed |= diff != null || world.Full || world.Dropped != 0;
        Console.WriteLine($"verify shape={shape.Name} steps={world.Step} workers={options.Workers} hash={world.Hash():X16} dropped={world.Dropped} full={world.Full} {(diff == null ? "same" : "DIFFERENT: " + diff)}");
    }
    return failed ? 1 : 0;
}

static int Time(Library library, Shape[] shapes, Options options, int runs, int steps, int warm, int between, int pace, string folder, string json)
{
    var measure = new Measure(library, options, runs, warm, between, pace);
    Console.WriteLine($"{Result.Name} version; {library.Bytes.Length} byte library; {options.Workers} workers; {runs} runs of {steps} steps after {warm} warm-up steps; {between} MB touched between steps; {(pace == 0 ? "back to back" : pace + " steps a second")}; without: {options.Left}; twice: {options.Doubled}");
    Console.WriteLine($"{Host.Processor}; {Environment.ProcessorCount} processors; {Host.Runtime}; vectors of {Host.VectorBits} bits");
    measure.Warm(Shape.Of("horde"), 3);
    foreach (var shape in shapes)
    {
        var result = measure.Report(shape, steps, folder.Length == 0 ? null : folder);
        Console.WriteLine(result.ToText());
        if (json.Length != 0) File.AppendAllText(json, result.ToJson() + "\n");
    }
    return 0;
}

static int EachTrack(Library library, Shape[] shapes, Options options, TrackKind[] kinds, int runs, int steps, int warm, int between, int pace, string json)
{
    var measure = new Measure(library, options, runs, warm, between, pace);
    var cases = new List<(string Kind, string Change, Options Options)> { ("none", "same", options) };
    cases.AddRange(kinds.Select(k => (k.Name, "twice", options with { Twice = [.. options.Twice, k] })));
    cases.AddRange(kinds.Where(static k => !k.Decides).Select(k => (k.Name, "without", options with { Without = [.. options.Without, k] })));
    Console.WriteLine($"{Result.Name} version; {library.Bytes.Length} byte library; {options.Workers} workers; {runs} runs of {steps} steps after {warm} warm-up steps; {between} MB touched between steps; {(pace == 0 ? "back to back" : pace + " steps a second")}");
    Console.WriteLine($"{Host.Processor}; {Environment.ProcessorCount} processors; {Host.Runtime}; vectors of {Host.VectorBits} bits");
    measure.Warm(Shape.Of("horde"), 3);
    foreach (var shape in shapes)
    {
        foreach (var (kind, change, changed) in cases)
        {
            var result = measure.Against(Library.Bake(changed), kind, change, shape, steps);
            Console.WriteLine(result.ToText());
            if (json.Length != 0) File.AppendAllText(json, result.ToJson() + "\n");
        }
    }
    return 0;
}

static unsafe int Export(Library library, Shape[] shapes, Options options, string folder)
{
    int[] checkpoints = [1, 2, 10, 60, 300, 600, 900, 1200];
    var at = new long[Phase.Count + 1];
    var file = Path.Combine(folder, Result.Name);
    Directory.CreateDirectory(folder);
    File.WriteAllBytes($"{file}-library.bytes", library.Bytes);
    var effects = library.Effects;
    File.WriteAllBytes($"{file}-rules.bytes", [.. new ReadOnlySpan<byte>(&effects, sizeof(Effects)), .. MemoryMarshal.AsBytes<Moves>(library.Classes)]);
    File.WriteAllLines(Path.Combine(folder, "shapes.txt"), Shape.All.Select(static s => $"{s.Name} {s.Fighters} {s.BrawlSize} {s.Heroes} {s.PassivesPerHero} {s.PassivesPerFoe}"));
    var expected = new List<string>();
    foreach (var shape in shapes)
    {
        using var world = new FightWorld(library, shape, options);
        foreach (var step in checkpoints)
        {
            while (world.Step < step) world.Run(at);
            expected.Add($"{shape.Name} {step} {Hashes(world)}");
        }
    }
    File.WriteAllLines($"{file}-expected.txt", expected);
    Console.WriteLine($"{Result.Name}: {library.Bytes.Length} bytes and {expected.Count} states in {folder}");
    return 0;
}

static string Hashes(FightWorld world) => string.Join(' ', world.ColumnList.Select((c, n) => $"{c.Name}={world.HashOf(n):X8}"));

static int Trace(Library library, Shape shape, Options options, int steps, int show)
{
    var at = new long[Phase.Count + 1];
    using var world = new FightWorld(library, shape, options);
    for (var i = 0; i < steps; i++)
    {
        world.Run(at);
        Console.WriteLine($"{i} {Hashes(world)}");
        if (Math.Abs(i - show) < 3) foreach (var order in world.LastOrders) Console.WriteLine($"  order {i} {order.Kind} {order.Fighter} {(order.Kind == OrderKind.Start ? library.TimelineNames[order.Value - 1] : order.Value)}");
        if (i == show) for (var f = 0; f < shape.Fighters; f++) Console.WriteLine($"  {f} {string.Join(' ', world.ColumnList.Select((c, n) => $"{c.Name}={world.Show(n, f)}"))}");
    }
    return 0;
}
