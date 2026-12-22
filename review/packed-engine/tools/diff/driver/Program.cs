using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using DiffContract;

namespace DiffDriver;

sealed class Context(string folder, string name) : AssemblyLoadContext(name)
{
    protected override Assembly? Load(AssemblyName assembly)
    {
        if (assembly.Name == "DiffContract") return null;
        var path = Path.Combine(folder, assembly.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}

public sealed record Fault(int At, string Where, string Left, string Right);

static class Program
{
    static readonly List<(string Name, Func<IArm> Make)> Arms = [];
    static long s_steps, s_entitySteps, s_packed, s_looks, s_playing;
    static readonly long[] Ops = new long[Enum.GetValues<Op>().Length];

    static Func<IArm> Load(string spec)
    {
        var slow = spec.EndsWith(":slow");
        var name = slow ? spec[..^5] : spec;
        var folder = Path.IsPathRooted(name) ? name : Path.Combine(Root, "out", name);
        var type = new Context(folder, spec).LoadFromAssemblyPath(Path.Combine(folder, "DiffGame.dll")).GetType("DiffGame.Arm", true)!;
        type.GetField("Slow")!.SetValue(null, slow);
        return () => (IArm)Activator.CreateInstance(type)!;
    }

    static string Root = "";

    static Fault? Compare(IArm a, IArm b, int table, bool slots, int at, List<Section> sa, List<Section> sb, ref byte[] ba, ref byte[] bb)
    {
        int na = a.Look(table, slots, sa, ref ba), nb = b.Look(table, slots, sb, ref bb);
        s_looks++;
        if (na == nb && ba.AsSpan(0, na).SequenceEqual(bb.AsSpan(0, nb))) return null;
        for (var i = 0; i < Math.Min(sa.Count, sb.Count); i++)
        {
            Section x = sa[i], y = sb[i];
            for (var n = 0; n < Math.Max(x.Count, y.Count); n++)
            {
                if (n >= x.Count || n >= y.Count) return new Fault(at, $"table {table} {x.Name}: count", x.Count.ToString(), y.Count.ToString());
                var l = ba.AsMemory(x.At + n * x.Stride, x.Stride);
                var r = bb.AsMemory(y.At + n * y.Stride, y.Stride);
                if (l.Span.SequenceEqual(r.Span)) continue;
                return new Fault(at, $"table {table} {x.Name}[{n}]", x.Show?.Invoke(l) ?? Convert.ToHexString(l.Span), y.Show?.Invoke(r) ?? Convert.ToHexString(r.Span));
            }
        }
        return new Fault(at, "layout", na.ToString(), nb.ToString());
    }

    internal static string Share { get { var t = $"packed {100.0 * s_packed / Math.Max(1, s_playing):0}% of playing"; s_packed = s_playing = 0; return t; } }

    static string s_doing = "";

    internal static Fault? Play(Script script, bool count)
    {
        var arms = Arms.Select(a => a.Make()).ToArray();
        List<Section> sa = [], sb = [];
        byte[] ba = [], bb = [];
        try
        {
            foreach (var arm in arms) arm.Open(script.Spec);
            for (var i = 0; i < script.Spec.Libraries.Count; i++)
                if (!arms[0].Library(i).AsSpan().SequenceEqual(arms[1].Library(i))) return new Fault(-1, "baked library " + i, arms[0].Library(i).Length.ToString(), arms[1].Library(i).Length.ToString());
            for (var i = 0; i < script.Acts.Count; i++)
            {
                var act = script.Acts[i];
                s_doing = $"{i} {act}";
                if (act.T >= script.Spec.Tables.Count || act.E >= script.Spec.Tables[act.T].Entities) continue;
                if (count) Ops[(int)act.Op]++;
                var x = arms[0].Do(in act);
                var y = arms[1].Do(in act);
                if (x != y) return new Fault(i, "result of " + act, x, y);
                if (x.StartsWith("threw")) return null;
                if (count && act.Op == Op.Tick)
                {
                    s_steps++;
                    s_entitySteps += script.Spec.Tables[act.T].Entities;
                    s_packed += arms[1].PackedNow(act.T);
                    s_playing += arms[1].PlayingNow(act.T);
                }
                if (act.Op == Op.Run && Compare(arms[0], arms[1], act.T, false, i, sa, sb, ref ba, ref bb) is { } one) return one;
                if (act.Op == Op.View && Compare(arms[0], arms[1], act.T, true, i, sa, sb, ref ba, ref bb) is { } two) return two;
            }
            return null;
        }
        finally { foreach (var arm in arms) arm.Dispose(); }
    }

    static (Script, Fault) Shrink(Script script, Fault fault, double seconds)
    {
        var watch = Stopwatch.StartNew();
        Script best = script.With(script.Acts.Take(fault.At + 1).ToList());
        var last = fault;
        bool Try(Script s)
        {
            if (watch.Elapsed.TotalSeconds > seconds) return false;
            Fault? f;
            try { f = Play(s, false); } catch (Exception) { return false; }
            if (f == null || f.At < 0) return false;
            (best, last) = (s.With(s.Acts.Take(f.At + 1).ToList(), s.Spec), f);
            return true;
        }
        Try(best);
        for (var again = true; again && watch.Elapsed.TotalSeconds < seconds;)
        {
            again = false;
            foreach (var e in new[] { 1, 2, 3, 5, 9, 17, 33, 63, 64, 65, 128 })
            {
                var spec = new Spec { Libraries = best.Spec.Libraries, Workers = best.Spec.Workers, PackLimit = best.Spec.PackLimit, Tables = best.Spec.Tables.Select(t => new TablePlan { Entities = Math.Min(t.Entities, e), Slots = t.Slots, Reach = t.Reach }).ToList() };
                if (spec.Tables.Zip(best.Spec.Tables).All(p => p.First.Entities == p.Second.Entities)) break;
                if (Try(best.With(best.Acts, spec))) { again = true; break; }
            }
            var entities = best.Acts.Select(a => (a.T, a.E)).Distinct().ToList();
            if (entities.Count > 1 && entities.Count < 400)
                foreach (var (t, e) in entities)
                {
                    var some = best.Acts.Where(a => a.Op is Op.Tick or Op.Run or Op.Save or Op.Restore or Op.View or Op.Reload || (a.T, a.E) != (t, e)).ToList();
                    if (some.Count < best.Acts.Count && Try(best.With(some))) again = true;
                }
            for (var size = Math.Max(1, best.Acts.Count / 2); size >= 1; size = size == 1 ? 0 : Math.Max(1, size / 2))
                for (var at = best.Acts.Count - size; at >= 0; at -= size)
                {
                    if (at + size > best.Acts.Count) continue;
                    var some = new List<Act>(best.Acts);
                    some.RemoveRange(at, size);
                    if (Try(best.With(some))) again = true;
                    if (watch.Elapsed.TotalSeconds > seconds) return (best, last);
                }
            Spec Copy(int workers, int limit) => new() { Libraries = best.Spec.Libraries, Tables = best.Spec.Tables, Workers = workers, PackLimit = limit };
            if (best.Spec.Workers != 0 && Try(best.With(best.Acts, Copy(0, best.Spec.PackLimit)))) again = true;
            if (best.Spec.PackLimit != 65536 && Try(best.With(best.Acts, Copy(best.Spec.Workers, 65536)))) again = true;
            foreach (var t in best.Spec.Libraries[0].Timelines.ToArray())
                for (var k = t.Tracks.Count - 1; k >= 0 && t.Tracks.Count > 1; k--)
                {
                    var name = t.Name; var track = k;
                    LibraryPlan Less(LibraryPlan from) { var to = new LibraryPlan(); foreach (var o in from.Timelines) { if (o.Name != name) { to.Timelines.Add(o); continue; } var c = new TimelinePlan { Name = o.Name, Duration = o.Duration, Loops = o.Loops, Hold = o.Hold, Next = o.Next, Channel = o.Channel, Markers = o.Markers }; for (var j = 0; j < o.Tracks.Count; j++) if (j != track) c.Tracks.Add(o.Tracks[j]); to.Timelines.Add(c); } return to; }
                    var first = Less(best.Spec.Libraries[0]);
                    var spec = new Spec { Tables = best.Spec.Tables, Workers = best.Spec.Workers, PackLimit = best.Spec.PackLimit, Libraries = [first, ReferenceEquals(best.Spec.Libraries[0], best.Spec.Libraries[1]) ? first : Less(best.Spec.Libraries[1])] };
                    if (Try(best.With(best.Acts, spec))) { again = true; break; }
                }
        }
        return (best, last);
    }

    static string Print(Script s, Fault f)
    {
        var used = s.Acts.Where(a => a.Op is Op.Start or Op.Seek).Select(a => a.A);
        var text = $"profile {s.Profile} seed {s.Seed}: {f.Where}\n  {Arms[0].Name}: {f.Left}\n  {Arms[1].Name}: {f.Right}\n";
        text += $"tables {string.Join("; ", s.Spec.Tables.Select(t => $"{t.Entities} entities x {t.Slots} slots" + (t.Reach != 0 ? $" reach {t.Reach}" : "")))}, workers {s.Spec.Workers}, limit {s.Spec.PackLimit}\nlibrary 0:\n{Plans.Describe(s.Spec.Libraries[0], used)}";
        if (s.Acts.Any(a => a.Op == Op.Reload)) text += "library 1:\n" + Plans.Describe(s.Spec.Libraries[1], used);
        var run = "";
        foreach (var a in s.Acts) run += "  " + a + "\n";
        return text + $"{s.Acts.Count} acts:\n" + run;
    }

    static readonly System.Text.Json.JsonSerializerOptions Json = new() { IncludeFields = true, WriteIndented = true };
    static string Save(Script s) => System.Text.Json.JsonSerializer.Serialize(new { s.Profile, s.Seed, s.Spec, Acts = s.Acts.Select(a => a.Code).ToList() }, Json);

    sealed class Kept { public string Profile { get; set; } = ""; public int Seed { get; set; } public Spec Spec { get; set; } = new(); public List<string> Acts { get; set; } = []; }

    static int Replay(string file, bool dump)
    {
        var kept = System.Text.Json.JsonSerializer.Deserialize<Kept>(File.ReadAllText(file), Json)!;
        var script = new Script { Profile = kept.Profile, Seed = kept.Seed, Spec = kept.Spec, Acts = kept.Acts.ConvertAll(Act.Parse) };
        var fault = Play(script, false);
        Console.WriteLine(fault == null ? $"{file}: no difference" : dump ? Print(script, fault) : $"{file}: {fault.Where}\n  {Arms[0].Name}: {fault.Left}\n  {Arms[1].Name}: {fault.Right}");
        if (!dump) return fault == null ? 0 : 1;
        var arms = Arms.Select(a => a.Make()).ToArray();
        foreach (var arm in arms) arm.Open(script.Spec);
        var before = arms.Select(_ => new Dictionary<string, string>()).ToArray();
        foreach (var act in script.Acts)
        {
            Console.WriteLine("> " + act);
            for (var a = 0; a < arms.Length; a++)
            {
                var result = arms[a].Do(in act);
                var sections = new List<Section>(); byte[] bytes = [];
                arms[a].Look(act.T, act.Op == Op.View || Environment.GetEnvironmentVariable("DIFF_SLOTS") != null, sections, ref bytes);
                if (result != "") Console.WriteLine($"    {Arms[a].Name} returns {result}");
                foreach (var s in sections)
                    for (var n = 0; n < s.Count; n++)
                    {
                        var m = bytes.AsMemory(s.At + n * s.Stride, s.Stride);
                        var text = s.Show?.Invoke(m) ?? Convert.ToHexString(m.Span);
                        var key = $"t{act.T} {s.Name}[{n}]";
                        if (before[a].TryGetValue(key, out var old) ? old == text : m.Span.IndexOfAnyExcept((byte)0) < 0) continue;
                        before[a][key] = text;
                        Console.WriteLine($"    {Arms[a].Name} {key}: {text}");
                    }
            }
        }
        foreach (var arm in arms) arm.Dispose();
        return fault == null ? 0 : 1;
    }

    static int Main(string[] args)
    {
        string Arg(string name, string or) { var i = Array.IndexOf(args, "--" + name); return i < 0 ? or : args[i + 1]; }
        Root = Arg("root", Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../..")));
        foreach (var a in Arg("arms", "base,feat").Split(',')) Arms.Add((a, Load(a)));
        if (args.Contains("--replay")) { var bad = 0; foreach (var file in Arg("replay", "").Split(',').SelectMany(f => Directory.Exists(f) ? Directory.GetFiles(f, "*.json").Order().ToArray() : [f])) bad += Replay(file, args.Contains("--dump")); return bad == 0 ? 0 : 1; }
        if (args.Contains("--save")) { File.WriteAllText(Arg("save", ""), Save(Writer.Make(Arg("profiles", ""), int.Parse(Arg("seeds", "0"))))); return 0; }
        if (args.Contains("--probe")) return Probes.Run(Arg("probe", "all"), Arms);
        var profiles = Arg("profiles", string.Join(',', Shape.All.Where(s => s.Name is not ("wrap" or "vast")).Select(s => s.Name))).Split(',');
        var range = Arg("seeds", "0-1000000").Split('-');
        int from = int.Parse(range[0]), to = int.Parse(range[^1]);
        double seconds = double.Parse(Arg("seconds", "50")), patience = double.Parse(Arg("shrink", "20"));
        var most = int.Parse(Arg("faults", "3"));
        var log = Arg("log", "");
        var watch = Stopwatch.StartNew();
        int played = 0, faults = 0, crashed = 0;
        var spent = new Dictionary<string, double>();
        for (var seed = from; seed <= to && watch.Elapsed.TotalSeconds < seconds && faults < most; seed++)
            foreach (var profile in profiles)
            {
                if (watch.Elapsed.TotalSeconds > seconds || faults >= most) break;
                var script = Writer.Make(profile, seed);
                if (log != "") File.WriteAllText(log, $"{profile} {seed}");
                var began = watch.Elapsed.TotalSeconds;
                Fault? fault;
                try { fault = Play(script, true); }
                catch (Exception e) { Console.WriteLine($"profile {profile} seed {seed} CRASHED at {s_doing}: {e}"); crashed++; faults++; continue; }
                played++;
                spent[profile] = spent.GetValueOrDefault(profile) + (watch.Elapsed.TotalSeconds - began);
                if (fault == null) continue;
                faults++;
                Console.WriteLine($"=== FAULT profile {profile} seed {seed} act {fault.At} of {script.Acts.Count}: {fault.Where}\n  {Arms[0].Name}: {fault.Left}\n  {Arms[1].Name}: {fault.Right}");
                if (patience > 0 && fault.At >= 0) { var (small, last) = Shrink(script, fault, patience); Console.WriteLine(Print(small, last)); var file = Path.Combine(Root, "faults", $"{profile}-{seed}.json"); Directory.CreateDirectory(Path.GetDirectoryName(file)!); File.WriteAllText(file, Save(small)); Console.WriteLine("saved " + file); }
                Console.Out.Flush();
            }
        Console.WriteLine($"played {played} scripts in {watch.Elapsed.TotalSeconds:0} s, faults {faults}, crashed {crashed}, steps {s_steps}, entity-steps {s_entitySteps}, packed {100.0 * s_packed / Math.Max(1, s_playing):0.0}% of {s_playing} playing entity-steps, looks {s_looks}");
        Console.WriteLine(string.Join(" ", Enum.GetValues<Op>().Select(o => $"{o} {Ops[(int)o]}")));
        Console.WriteLine(string.Join(" ", spent.Select(p => $"{p.Key} {p.Value:0.0}s")));
        return faults == 0 ? 0 : 1;
    }
}
