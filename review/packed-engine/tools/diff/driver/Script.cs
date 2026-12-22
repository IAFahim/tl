using DiffContract;
namespace DiffDriver;

public sealed class Script
{
    public string Profile = "";
    public int Seed;
    public Spec Spec = new();
    public List<Act> Acts = [];
    public Script With(List<Act> acts, Spec? spec = null) => new() { Profile = Profile, Seed = Seed, Spec = spec ?? Spec, Acts = acts };
}

public sealed record Shape(string Name, string[] Flavors, int[] Entities, int[] Slots, int Steps, double Requests, double Fill, double Skip, double Odd, double Flip, double Pulse, double Image, double Reload, double Rate, double Look)
{
    static readonly int[] Any = [1, 2, 5, 63, 64, 65, 130, 200, 333];
    static readonly int[] AnySlots = [1, 2, 3, 4, 5, 8, 16, 31];
    public static readonly Shape[] All =
    [
        new("calm", ["plain", "medium", "mixed", "wide"], [1, 63, 64, 65, 130, 333], [1, 2, 4, 8, 13, 16, 32], 260, 0.3, 0.9, 0, 0, 0.004, 0, 0, 0, 0.02, 0.05),
        new("busy", ["plain", "short", "medium", "mixed", "chains"], Any, AnySlots, 160, 6, 0.7, 0.03, 0.05, 0.03, 0.2, 0.01, 0.002, 0.15, 0.15),
        new("skips", ["plain", "medium", "mixed", "chains"], Any, AnySlots, 200, 1.5, 0.8, 0.25, 0.15, 0.04, 0.4, 0.04, 0.003, 0.1, 0.1),
        new("images", ["plain", "medium", "mixed", "chains", "short"], Any, AnySlots, 160, 2, 0.8, 0.12, 0.1, 0.05, 0.25, 0.25, 0.01, 0.12, 0.1),
        new("reloads", ["plain", "medium", "mixed", "chains"], Any, AnySlots, 160, 2, 0.8, 0.1, 0.05, 0.04, 0.25, 0.06, 0.06, 0.1, 0.1),
        new("rates", ["plain", "medium", "mixed", "chains", "short"], Any, AnySlots, 180, 4, 0.8, 0.04, 0.05, 0.03, 0.1, 0.02, 0, 0.7, 0.1),
        new("flips", ["plain", "medium", "chains", "short", "mixed"], Any, AnySlots, 220, 1, 0.9, 0.04, 0.03, 0.35, 0.1, 0.03, 0, 0.1, 0.1),
        new("full", ["plain", "medium", "mixed"], [1, 3, 64, 65], [100, 200, 255, 256], 90, 6, 1.0, 0.05, 0.05, 0.03, 0.2, 0.03, 0, 0.05, 0.1),
        new("vast", ["vast"], [1, 3, 64], [2, 4, 16], 260, 1, 1.0, 0.05, 0.05, 0.02, 0.1, 0.03, 0.002, 0.1, 0.05),
        new("big", ["plain", "medium", "mixed", "wide"], [1000, 2500, 5000], [1, 2, 4, 8], 70, 20, 0.7, 0.05, 0.05, 0.03, 0.2, 0.02, 0, 0.1, 0.05),
        new("wrap", ["plain", "chains", "medium", "vast"], [1, 2], [2, 4], 67000, 0.002, 1.0, 0.0005, 0, 0.0002, 0.0005, 0.0003, 0, 0.02, 0.002),
        new("many", ["plain", "medium", "mixed"], [1, 64, 65, 130], [1, 4, 8], 120, 3, 0.8, 0.1, 0.1, 0.05, 0.2, 0.08, 0.01, 0.1, 0.1),
        new("knots", ["chains", "short"], [1, 2, 63, 65], [31, 40, 64, 100], 150, 3, 1.0, 0.05, 0.05, 0.3, 0.2, 0.08, 0.01, 0.1, 0.2),
        new("quiet", ["plain", "medium", "mixed"], [64, 65, 130], [1, 2, 4], 700, 0.03, 0.9, 0.01, 0.01, 0.003, 0.03, 0.01, 0.001, 0.02, 0.03),
    ];
}

public static class Writer
{
    public static Script Make(string profile, int seed)
    {
        var shape = Shape.All.First(s => s.Name == profile);
        var r = new Rand((ulong)(uint)seed * 1000003UL + (ulong)Array.IndexOf(Shape.All, shape));
        var script = new Script { Profile = profile, Seed = seed };
        var spec = script.Spec;
        var flavor = r.Pick(shape.Flavors);
        var lib = Plans.Library(r, flavor);
        spec.Libraries.Add(lib);
        spec.Libraries.Add(shape.Reload > 0 ? Plans.Changed(r, lib) : lib);
        spec.PackLimit = r.Pick(65536, 65536, 65536, 512, 1);
        var tables = profile == "many" ? r.In(2, 4) : r.Chance(0.15) ? 2 : 1;
        var twin = r.Chance(0.5);
        for (var t = 0; t < tables; t++)
        {
            if (t > 0 && twin) { spec.Tables.Add(spec.Tables[0]); continue; }
            var n = r.Pick(shape.Entities);
            var s = r.Pick(shape.Slots);
            spec.Tables.Add(new TablePlan { Entities = n, Slots = s, Reach = profile is not ("vast" or "wrap") && r.Chance(0.1) ? r.In(1, 9) : 0 });
        }
        spec.Workers = r.Chance(0.4) ? r.Pick(1, 2, 3, 4, 8) : 0;
        if (Environment.GetEnvironmentVariable("DIFF_KNOWN") == null && spec.Tables.Any(static t => t.Reach != 0)) spec.Workers = 0;
        var acts = script.Acts;
        var ids = lib.Timelines.Count;
        var palette = new List<int>();
        for (var i = r.In(1, Math.Max(1, ids)); i > 0; i--) palette.Add(r.In(1, ids));
        var steps = shape.Steps;
        var used = lib.Timelines.SelectMany(t => t.Tracks).Select(k => k.Type).ToHashSet();
        var systems = new List<int>();
        void Sys(int s, params string[] of) { if (of.Any(used.Contains)) systems.Add(s); }
        Sys(0, "Num", "Tiny", "Long", "Vote"); Sys(1, "Real", "Force"); Sys(2, "Act", "Idle"); Sys(3, "Hit", "Spark", "Both"); Sys(4, "Pull"); Sys(5, "Fire", "Debt"); Sys(6, "Ping", "Pong", "Stay"); Sys(7, "Bent"); Sys(8, "Gold", "Aim");
        if (lib.Timelines.Any(t => t.Markers.Count > 0) && !systems.Contains(3)) systems.Add(3);
        if (r.Chance(0.3)) for (var i = systems.Count - 1; i > 0; i--) { var j = r.Below(i + 1); (systems[i], systems[j]) = (systems[j], systems[i]); }
        var late = r.Chance(0.2) ? r.In(1, Math.Min(60, steps / 2)) : 0;
        int Id() => r.Chance(0.9) ? palette[r.Below(palette.Count)] : r.In(1, ids);
        int Slots(int t) => spec.Tables[t].Slots;
        int Tick(int id) { var d = lib.Timelines[id - 1].Duration; return r.Pick(0, 0, 0, d - 1, Math.Max(0, d - 2), r.Below(d), r.Below(d), Math.Min(65535, d + r.Below(5))); }
        int Speed() => r.Pick(0, 1, 4, 8, 15, 16, 17, 24, 32, 40, 48, 64, 100, 160, 255, 256, 300);
        var saved = new Dictionary<int, int>();
        var known = Environment.GetEnvironmentVariable("DIFF_KNOWN") != null;
        var bound = Enumerable.Range(0, tables).Select(static _ => new HashSet<int>()).ToArray();
        void Request(int t)
        {
            var e = r.Below(spec.Tables[t].Entities);
            var id = Id();
            var via = r.Chance(0.2) ? 1 + r.Below(4) : 0;
            var key = r.Chance(0.1) ? (uint)r.In(1, 4) : 0;
            if (r.Chance(shape.Rate)) { acts.Add(r.Chance(0.7) ? new Act { Op = Op.Speed, T = t, E = e, A = id, B = Speed(), C = via } : new Act { Op = Op.SpeedChannel, T = t, E = e, A = r.In(0, 2), B = Speed(), C = via }); return; }
            var op = r.Below(100) switch { < 45 => Op.Start, < 55 => Op.Stop, < 57 => Op.StopInstance, < 59 => Op.StopChannel, < 61 => Op.StopAll, < 66 => Op.Pause, < 72 => Op.Resume, < 80 => Op.Seek, < 87 => Op.Reverse, < 89 => Op.PauseChannel, < 91 => Op.ResumeChannel, < 93 => Op.SeekChannel, < 95 => Op.ReverseChannel, < 96 => Op.Reset, _ => Op.Start };
            var a = op is Op.StopChannel or Op.PauseChannel or Op.ResumeChannel or Op.SeekChannel or Op.ReverseChannel ? r.In(0, 2) : id;
            var b = op is Op.Start or Op.Seek or Op.SeekChannel ? Tick(id) : op is Op.Reverse or Op.ReverseChannel ? r.Below(2) : 0;
            if (op == Op.StopInstance) key = (uint)r.In(1, 4); else if (op != Op.Start) key = 0;
            acts.Add(new Act { Op = op, T = t, E = e, A = a, B = b, C = via, Key = key });
        }
        for (var t = 0; t < tables; t++)
            for (var e = 0; e < spec.Tables[t].Entities; e++)
                for (var n = r.Chance(shape.Fill) ? r.In(1, Math.Min(Slots(t) + r.Below(3), 256)) : 0; n > 0; n--)
                {
                    var id = Id();
                    acts.Add(new Act { Op = Op.Start, T = t, E = e, A = id, B = Tick(id), Key = r.Chance(0.03) ? (uint)r.In(1, 9) : 0 });
                }
        var forward = new bool[tables];
        Array.Fill(forward, !r.Chance(0.1));
        for (var step = 0; step < steps; step++)
            for (var t = 0; t < tables; t++)
            {
                if (tables > 1 && r.Chance(0.1)) continue;
                var rows = spec.Tables[t].Entities;
                for (var n = shape.Requests; n > 0; n--) if (n >= 1 || r.Chance(n)) Request(t);
                void Odd(bool ticked = false)
                {
                    if (r.Chance(shape.Pulse)) acts.Add(new Act { Op = Op.Pulse, T = t, E = r.Below(rows), A = r.Below(18), B = r.In(-50, 50) });
                    if (r.Chance(shape.Odd * 0.5)) acts.Add(new Act { Op = Op.Enable, T = t, E = r.Below(rows), A = r.Below(71), B = r.Below(2) });
                    if (r.Chance(shape.Odd * 0.5)) Request(t);
                    if (r.Chance(shape.Odd * 0.3)) acts.Add(new Act { Op = Op.Find, T = t, E = r.Below(rows), A = r.Below(3) });
                    if (r.Chance(shape.Odd * 0.3)) acts.Add(new Act { Op = Op.Enters, T = t, E = r.Below(rows), A = Id() });
                    if (r.Chance(shape.Odd * 0.3))
                    {
                        var act = new Act { Op = Op.Layout, T = t, E = r.Below(rows), A = r.Below(4) };
                        if (known || step == 0 && !ticked || act.A == 0 || bound[t].Count != 0)
                        {
                            acts.Add(act);
                            if (act.A == 0) bound[t].Remove(act.E); else bound[t].Add(act.E);
                        }
                    }
                    if (r.Chance(shape.Odd * 0.5)) acts.Add(new Act { Op = Op.Param, T = t, E = r.Below(rows), A = r.Below(3), B = r.Below(3) == 0 ? BitConverter.SingleToInt32Bits(r.In(-9, 9) * 0.3f) : r.In(-9, 9) });
                    if (r.Chance(shape.Odd * 0.2)) acts.Add(new Act { Op = Op.Poke, T = t, E = r.Below(rows), A = 1, B = r.In(0, 999) });
                    if (r.Chance(shape.Odd * 0.2)) acts.Add(new Act { Op = Op.Hash, T = t });
                    if (r.Chance(shape.Odd * 0.2)) acts.Add(new Act { Op = Op.Hits, T = t, A = r.Below(60) });
                    if (r.Chance(shape.Odd * 0.2)) acts.Add(new Act { Op = Op.Apply, T = t, A = forward[t] ? 1 : 0 });
                    if (r.Chance(shape.Look * 0.3)) acts.Add(new Act { Op = Op.View, T = t });
                    if (r.Chance(shape.Image * 0.35))
                    {
                        var i = r.Below(3);
                        if (r.Chance(0.45) || !saved.TryGetValue(i, out var from)) { acts.Add(new Act { Op = Op.Save, T = t, A = i }); saved[i] = t; }
                        else if (from == t || twin && tables > 1) { acts.Add(new Act { Op = Op.Restore, T = t, A = i }); if (r.Chance(0.2)) acts.Add(new Act { Op = Op.Restore, T = t, A = i }); }
                    }
                    if (r.Chance(shape.Reload * 0.3)) acts.Add(new Act { Op = Op.Reload, T = t, A = r.Below(2) });
                }
                Odd();
                if (r.Chance(shape.Flip)) forward[t] = !forward[t];
                acts.Add(new Act { Op = Op.Tick, T = t, A = forward[t] ? 1 : 0, B = r.Chance(0.5) ? 1 : 0 });
                if (r.Chance(0.3)) Odd(true);
                foreach (var s in systems)
                {
                    if (step < late && s == systems[^1]) continue;
                    var runs = r.Chance(shape.Skip) ? 0 : r.Chance(shape.Odd * 0.3) ? 2 : 1;
                    for (; runs > 0; runs--) acts.Add(new Act { Op = Op.Run, T = t, A = s, B = r.Chance(shape.Odd * 0.5) ? r.In(1, rows) : rows, C = r.Chance(0.5) ? 1 : 0 });
                    if (r.Chance(0.15)) Odd(true);
                }
                if (r.Chance(shape.Look)) acts.Add(new Act { Op = Op.View, T = t });
                if (r.Chance(shape.Odd * 0.02)) acts.Add(new Act { Op = Op.Remake, T = t });
            }
        for (var t = 0; t < tables; t++) acts.Add(new Act { Op = Op.View, T = t });
        return script;
    }
}
