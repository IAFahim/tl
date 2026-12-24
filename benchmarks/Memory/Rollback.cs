using System.Collections;
using System.Diagnostics;
using System.Reflection;
using Tl;

namespace MemoryBench;

public readonly record struct Spread(double Median, double P99, double Slowest)
{
    public static Spread Of(List<double> times)
    {
        times.Sort();
        return new(times[times.Count / 2], times[Math.Min(times.Count - 1, (int)Math.Ceiling(times.Count * 0.99) - 1)], times[^1]);
    }

    public override string ToString() => FormattableString.Invariant($"{Median:0.0000} ms (p99 {P99:0.0000}, slowest {Slowest:0.0000})");
}

public readonly record struct Jump(int Ticks, double GoBackMs, double ReturnMs, double ReplayMs);

public sealed record Rollback
{
    const int Warm = 200, Ring = 40, Turn = 50;
    static readonly int[] Distances = [1, 40, 500, 1000];

    public required string Scene { get; init; }
    public required int Entities { get; init; }
    public required double Playing { get; init; }
    public required int Ticks { get; init; }
    public required Spread Step { get; init; }
    public required Spread StepKept { get; init; }
    public required Spread Record { get; init; }
    public required long FixedBytes { get; init; }
    public required long Bytes { get; init; }
    public required Dictionary<string, long> LogBytes { get; init; }
    public required Jump[] Jumps { get; init; }
    public required Spread StepBack { get; init; }
    public required long SnapshotBytes { get; init; }
    public required Spread SnapshotSave { get; init; }
    public required Spread SnapshotLoad { get; init; }
    public required double SnapshotReplayMs { get; init; }
    public double BytesPerTick => (Bytes - FixedBytes) / (double)Ticks;

    public static Rollback Of(Func<IScene> open, int ticks)
    {
        var tick = 0L;
        List<double> plain = [], kept = [], record = [], save = [], load = [];
        using var twin = open();
        using var game = open();
        for (; tick < Warm; tick++)
        {
            twin.Step(tick);
            game.Step(tick);
        }
        using var buffer = new RewindBuffer(game.Players, ticks);
        foreach (var column in game.Columns) column.In(buffer);
        var start = buffer.NativeBytes;
        var origin = tick - buffer.Latest;
        void Play()
        {
            game.Step(buffer.Latest + origin);
            buffer.Record();
        }
        for (var i = 0; i < ticks + Warm; i += Turn)
        {
            for (var j = 0; j < Turn; j++) plain.Add(Time(() => twin.Step(tick++)));
            for (var j = 0; j < Turn; j++)
            {
                kept.Add(Time(() => game.Step(buffer.Latest + origin)));
                record.Add(Time(buffer.Record));
            }
        }
        var all = buffer.NativeBytes;
        var logs = Logs(buffer, game);
        using var ring = new Snapshots(twin, Ring + 1);
        for (var i = 0; i < 4 * (Ring + 1); i++)
        {
            save.Add(Time(() => ring.Save(tick)));
            twin.Step(tick++);
        }
        save.RemoveRange(0, 2 * (Ring + 1));
        for (var i = 0; i < 41; i++) load.Add(Time(() => ring.Load(tick - 1 - i % Ring)));
        var again = Median(9, () =>
        {
            var from = tick - Ring;
            ring.Load(from);
            for (var t = from; t < tick; t++)
            {
                if (t != from) ring.Save(t);
                twin.Step(t);
            }
        });
        var jumps = new List<Jump>();
        foreach (var back in Distances)
        {
            if (back > buffer.Latest - buffer.Oldest) break;
            var go = Median(21, () => Must(buffer.GoTo(buffer.Latest - back)), buffer.Return);
            var home = Median(21, buffer.Return, null, () => Must(buffer.GoTo(buffer.Latest - back)));
            jumps.Add(new(back, go, home, Median(back <= 40 ? 9 : 3, () => Must(buffer.Again(buffer.Latest - back, Play)))));
        }
        buffer.Return();
        var steps = new List<double>();
        for (var i = 0; i < 100; i++) steps.Add(Time(() => Must(buffer.Back())));
        buffer.Return();
        return new()
        {
            Scene = game.Name,
            Entities = game.Players.EntityCapacity,
            Playing = MemoryBench.Bytes.Live(game) / (double)game.Players.EntityCapacity,
            Ticks = ticks,
            Step = Spread.Of(plain),
            StepKept = Spread.Of(kept),
            Record = Spread.Of(record),
            FixedBytes = start,
            Bytes = all,
            LogBytes = logs,
            Jumps = [.. jumps],
            StepBack = Spread.Of(steps),
            SnapshotBytes = ring.Bytes,
            SnapshotSave = Spread.Of(save),
            SnapshotLoad = Spread.Of(load),
            SnapshotReplayMs = again,
        };
    }

    static void Must(bool reached)
    {
        if (!reached) throw new InvalidOperationException("The buffer does not hold that tick.");
    }

    static double Time(Action body)
    {
        var from = Stopwatch.GetTimestamp();
        body();
        return Stopwatch.GetElapsedTime(from).TotalMilliseconds;
    }

    static double Median(int runs, Action body, Action? after = null, Action? before = null)
    {
        var times = new List<double>();
        for (var i = 0; i < runs; i++)
        {
            before?.Invoke();
            times.Add(Time(body));
            after?.Invoke();
        }
        return Spread.Of(times).Median;
    }

    static Dictionary<string, long> Logs(RewindBuffer buffer, IScene game)
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        object Get(object of, string name) => of.GetType().GetField(name, Any)?.GetValue(of) ?? of.GetType().GetProperty(name, Any)!.GetValue(of)!;
        var logs = new Dictionary<string, long>
        {
            ["playbacks"] = (long)Get(Get(buffer, "_slots"), "LogBytes"),
            ["queues and kind entries"] = (long)Get(Get(buffer, "_rests"), "Bytes"),
        };
        var at = 0;
        foreach (var column in (IEnumerable)Get(buffer, "_columns"))
        {
            var name = column.GetType().GetField("Type", Any)!.GetValue(column) == null ? "which kinds are on and live" : at < game.Columns.Count ? game.Columns[at++].Name : (string)Get(column, "Name");
            logs[name] = logs.GetValueOrDefault(name) + (long)Get(column, "LogBytes");
        }
        return logs;
    }

    public void Print(TextWriter to)
    {
        double each = Entities;
        to.WriteLine($"{Scene}: {Entities:N0} entities, {Playing:0.0} playing, {Ticks} ticks kept");
        to.WriteLine($"  step without buffer {Step}, with buffer {StepKept}");
        to.WriteLine($"  record {Record}");
        to.WriteLine($"  buffer {Bytes / 1048576.0:0.0} MB: fixed {FixedBytes / each:0.0} B/entity, then {BytesPerTick:N0} B a tick = {BytesPerTick / each:0.00} B/entity");
        to.WriteLine($"  {string.Join(", ", LogBytes.Select(l => $"{l.Key} {l.Value / (double)Ticks:N0}"))} B a tick");
        foreach (var jump in Jumps) to.WriteLine($"  back {jump.Ticks,4}: go back {jump.GoBackMs:0.000} ms, return {jump.ReturnMs:0.000} ms, go back and replay {jump.ReplayMs:0.00} ms");
        to.WriteLine($"  each of 100 steps back in a row {StepBack}");
        to.WriteLine($"  full snapshot {SnapshotBytes / each:0.0} B/entity each tick: save {SnapshotSave}, load {SnapshotLoad}, load and replay {Ring} {SnapshotReplayMs:0.00} ms");
        to.WriteLine($"  {Ticks} full snapshots would take {SnapshotBytes * (double)Ticks / 1048576:N0} MB, {SnapshotBytes * (double)Ticks / Bytes:0.0} times the buffer");
    }
}
