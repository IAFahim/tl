using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Tl.Gen.Tlb;
using Tl.Systems.Tests;

public static class Cross
{
    static readonly PackOp[] Skipped = { PackOp.Apply, PackOp.Peek, PackOp.Snap, PackOp.Detour, PackOp.Poke, PackOp.Crowd, PackOp.Short, PackOp.Bind, PackOp.Tune };
    static readonly string[] Columns = { "Stat", "Sums", "Lanes", "Floats", "Pulsed", "Both", "Odd", "Pulled", "Ledger", "Debt", "Tuned", "Chimed", "Mixed", "Purse", "Heading", "Armed" };
    static readonly Assembly Game = Assembly.Load("Tl.Unity.PackedRows.Tests");
    static readonly Type Plain = Assembly.Load("CrossPlain").GetType("CrossPlainHost", true);
    static readonly Type Unity = Game.GetType("CrossUnityHost", true);
    static readonly BakeKinds Kinds = LibraryBake.Kinds(new[] { Game });
    static readonly Dictionary<string, (byte[] Bytes, bool HasKinds)> Baked = new();
    static long _steps, _back, _events;
    static bool _full;

    static (byte[] Bytes, bool HasKinds) Library(PackScript script, int variant)
    {
        var key = $"{script.Flavor} {script.Library} {variant} {string.Join(" ", script.Without)}";
        if (Baked.TryGetValue(key, out var made)) return made;
        if (Baked.Count > 200) Baked.Clear();
        var bytes = PackLibrary.Make(script.Flavor, script.Library, variant, script.Without).Bake(Game, Kinds);
        using var world = new Tl.TimelineWorld(bytes);
        using var players = new Tl.PlaybackTable(1, 1);
        using var kinds = new Tl.KindStore(world, players);
        return Baked[key] = (bytes, kinds.KindCount != 0);
    }

    static string Show(ulong word) => word == 0 ? "empty" : $"timeline {word & 0xFFFF} tick {word >> 16 & 0xFFFF} channel {word >> 32 & 0xFF} flags {(Tl.PlaybackFlags)(byte)(word >> 40)} rate {word >> 48 & 0xFF} phase {word >> 56}";

    static PackFault Play(PackScript script)
    {
        var library = Library(script, 0);
        if (!library.HasKinds) return null;
        var acts = script.Sorted().Where(a => a.Frame == 0 && a.Step < script.Steps && a.Entity < script.Rows && !Skipped.Contains(a.Op)).ToArray();
        var handovers = (script.Seed & 2) == 0;
        using var plain = (ICrossHost)Activator.CreateInstance(Plain, library.Bytes, script.Rows, script.Slots, handovers);
        using var unity = (ICrossHost)Activator.CreateInstance(Unity, library.Bytes, script.Rows, handovers);
        ulong[] left = new ulong[256], right = new ulong[256];
        bool forward = true, waiting = false;
        int step = 0, next = 0;
        var at = "";
        try
        {
            for (; step < script.Steps; step++)
            {
                var runs = 1;
                at = "the requests";
                for (; next < acts.Length && acts[next].Step == step; next++)
                {
                    var act = acts[next];
                    switch (act.Op)
                    {
                        case PackOp.Flip: forward = !forward; break;
                        case PackOp.Skip: runs = 0; break;
                        case PackOp.Twice: runs = 2; break;
                        case PackOp.Reload:
                            var other = Library(script, act.A);
                            if (waiting || !other.HasKinds) break;
                            plain.Reload(other.Bytes);
                            unity.Reload(other.Bytes);
                            break;
                        default:
                            plain.Send(in act);
                            unity.Send(in act);
                            break;
                    }
                }
                at = "the .NET tick";
                plain.Tick(forward);
                at = "the Unity tick";
                unity.Tick(forward);
                waiting = runs == 0;
                for (; runs > 0; runs--)
                {
                    at = "the .NET kinds";
                    plain.Run(forward);
                    at = "the Unity kinds";
                    unity.Run(forward);
                    if (Heard(plain.Events(), unity.Events(), step) is { } heard) return heard;
                }
                at = "the comparison";
                _steps++;
                if (!forward) _back++;
                if (Compare(plain, unity, script.Rows, step, left, right) is { } fault) return fault;
            }
        }
        catch (Exception error)
        {
            var inner = error is TargetInvocationException { InnerException: { } more } ? more : error;
            if (inner.Message.Contains("more than 65,535 entries"))
            {
                _full = true;
                return null;
            }
            return new PackFault(step, -1, "exception in " + at, inner.GetType().Name + ": " + inner.Message, inner.StackTrace ?? "");
        }
        return null;
    }

    static PackFault Compare(ICrossHost plain, ICrossHost unity, int rows, int step, ulong[] left, ulong[] right)
    {
        for (var row = 0; row < rows; row++)
        {
            int n = plain.Slots(row, left), m = unity.Slots(row, right);
            for (var i = 0; i < Math.Max(n, m); i++)
            {
                ulong x = i < n ? left[i] : 0, y = i < m ? right[i] : 0;
                if (x != y) return new PackFault(step, row, "slot " + i, Show(x), Show(y));
            }
            if (n != m) return new PackFault(step, row, "count of slots", n.ToString(), m.ToString());
            if (plain.SlotHash(row) != unity.SlotHash(row)) return new PackFault(step, row, "keys or history of the slots", "", "");
        }
        for (var c = 0; c < Columns.Length; c++)
        {
            byte[] x = plain.Column(c), y = unity.Column(c);
            var same = x.AsSpan().CommonPrefixLength(y);
            if (same == x.Length) continue;
            var size = x.Length / rows;
            var row = same / size;
            return new PackFault(step, row, $"column {Columns[c]} byte {same % size}", Convert.ToHexString(x, row * size, size), Convert.ToHexString(y, row * size, size));
        }
        return plain.Dropped == unity.Dropped ? null : new PackFault(step, -1, "dropped pulses, starts", plain.Dropped.ToString(), unity.Dropped.ToString());
    }

    static PackFault Heard(List<Heard> plain, List<Heard> unity, int step)
    {
        var x = plain.OrderBy(static h => h.Kind, StringComparer.Ordinal).ThenBy(static h => h.Row).ToList();
        var y = unity.OrderBy(static h => h.Kind, StringComparer.Ordinal).ThenBy(static h => h.Row).ToList();
        _events += x.Count;
        for (var i = 0; i < Math.Max(x.Count, y.Count); i++)
            if (i >= x.Count || i >= y.Count || x[i] != y[i])
                return new PackFault(step, i < x.Count ? x[i].Row : y[i].Row, "event " + i, i < x.Count ? x[i].ToString() : "none", i < y.Count ? y[i].ToString() : "none");
        return null;
    }

    public static void Main(string[] args)
    {
        int from = int.Parse(args[1]), count = int.Parse(args[2]);
        if (count < 1) throw new ArgumentException("Play at least one game of each kind.");
        var faults = 0;
        foreach (var profile in args[0].Split(','))
        {
            _steps = _back = _events = 0;
            var full = 0;
            var watch = Stopwatch.StartNew();
            var before = faults;
            var games = profile is "tight" or "gaps" ? count * 25 : count;
            for (var seed = from; seed < from + games; seed++)
            {
                var script = PackScript.Make(profile, seed).With(reach: 0);
                _full = false;
                if (Play(script) is not { } fault)
                {
                    if (_full) full++;
                    continue;
                }
                faults++;
                Console.WriteLine($"FAILED: {profile} seed {seed}, step {fault.Step}, row {fault.Entity}, {fault.Where}\n  .NET  {fault.New}\n  Unity {fault.Old}");
                if (faults > 3) continue;
                var (small, last) = new PackShrinker(Play, 10).Shrink(script, fault);
                Console.WriteLine(small.Print(last, PackLibrary.Make(small.Flavor, small.Library, 0, small.Without)));
            }
            Console.WriteLine($"{profile}: {games - full - (faults - before)} of {games} games the same, {_steps} steps, {_back} of them back, {_events} events, {watch.Elapsed.TotalSeconds:0.0} s");
            if (full != 0) Console.WriteLine($"  {full} more were the same until a row held 65,535 entries, the most .NET takes, and were not compared after that");
        }
        if (faults != 0) throw new InvalidOperationException($"{faults} games differ between .NET and Unity.");
    }
}
