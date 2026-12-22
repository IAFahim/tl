using System.Runtime.InteropServices;
using DiffContract;
namespace DiffDriver;

static unsafe class Probes
{
    static TimelinePlan Line(string name, int duration, string end, params (string Type, int Start, int End)[] clips)
    {
        var t = new TimelinePlan { Name = name, Duration = duration, Loops = end == "loops", Hold = end == "holds", Next = end is "loops" or "holds" or "ends" ? null : end };
        foreach (var (type, start, stop) in clips) t.Tracks.Add(new TrackPlan { Type = type, Clips = [new ClipPlan { Start = start, End = stop, Raw = [3, 5, 7] }] });
        return t;
    }

    static Script Of(LibraryPlan lib, int entities, int slots, List<Act> acts) => new() { Profile = "probe", Spec = new Spec { Libraries = [lib, lib], Tables = [new TablePlan { Entities = entities, Slots = slots }] }, Acts = acts };

    static bool Say(string name, Script s)
    {
        var f = Program.Play(s, true);
        Console.WriteLine($"{name}: {(f == null ? "same, " + Program.Share : $"DIFFERENT at act {f.At} {(f.At >= 0 ? s.Acts[f.At] : default)}: {f.Where}\n  {f.Left}\n  {f.Right}")}");
        return f == null;
    }

    static bool Long(bool forward, bool flips, int only = 0)
    {
        var good = true;
        foreach (var duration in new[] { 65533, 65534, 65535 })
            foreach (var end in new[] { "loops", "holds", "ends", "t002" })
            {
                if (only != 0 && duration != only) continue;
                var lib = new LibraryPlan();
                lib.Timelines.Add(Line("t001", duration, end, ("Hit", 0, 3), ("Num", 10, 20), ("Hit", duration - 4, duration), ("Num", duration - 5, duration)));
                lib.Timelines.Add(Line("t002", 7, "loops", ("Num", 1, 3), ("Hit", 0, 7)));
                var acts = new List<Act>();
                for (var e = 0; e < 3; e++) acts.Add(new Act { Op = Op.Start, E = e, A = 1, B = e == 0 ? forward ? 0 : duration - 1 : e == 1 ? forward ? 1 : duration - 2 : 40000 });
                for (var step = 0; step < 66100; step++)
                {
                    var go = forward;
                    if (flips && step % 9000 is > 100 and < 105) go = !go;
                    acts.Add(new Act { Op = Op.Tick, A = go ? 1 : 0 });
                    if (step is < 30 or > 65500 || step % 97 == 0) { acts.Add(new Act { Op = Op.Run, A = 0, B = 3 }); acts.Add(new Act { Op = Op.Run, A = 3, B = 3 }); }
                    if (step is < 5 or > 65525 || step % 5000 == 0) acts.Add(new Act { Op = Op.View });
                }
                good &= Say($"{duration} ticks, {end}, world {(forward ? "forward" : "backward")}{(flips ? " with flips" : "")}", Of(lib, 3, 2, acts));
            }
        return good;
    }

    static bool Between()
    {
        var good = true;
        for (var seed = 1; seed <= 60; seed++)
        {
            var r = new Rand((ulong)seed);
            var lib = Plans.Library(r, r.Pick("plain", "medium", "mixed", "chains"));
            var ids = lib.Timelines.Count;
            int rows = r.Pick(1, 64, 65, 200), slots = r.Pick(1, 4, 14);
            var acts = new List<Act>();
            void Go(int a) { acts.Add(new Act { Op = Op.Tick, A = a }); }
            void Runs() { for (var s = 0; s < 9; s++) acts.Add(new Act { Op = Op.Run, A = s, B = rows }); }
            for (var e = 0; e < rows; e++) for (var n = r.In(1, slots); n > 0; n--) acts.Add(new Act { Op = Op.Start, E = e, A = r.In(1, ids), B = r.Below(3) });
            for (var i = 0; i < 40; i++) { Go(1); Runs(); }
            for (var round = 0; round < 6; round++)
            {
                Go(r.Below(2)); acts.Add(new Act { Op = Op.Save, A = 1 }); Runs();
                for (var i = r.Below(40); i > 0; i--) { Go(r.Chance(0.8) ? 1 : 0); if (r.Chance(0.9)) Runs(); }
                Go(r.Below(2)); acts.Add(new Act { Op = Op.Restore, A = 1 }); if (r.Chance(0.5)) acts.Add(new Act { Op = Op.Restore, A = 1 });
                Runs(); if (r.Chance(0.5)) Runs(); acts.Add(new Act { Op = Op.View });
                for (var i = 3; i > 0; i--) { Go(r.Chance(0.5) ? 1 : 0); Runs(); }
            }
            acts.Add(new Act { Op = Op.View });
            var f = Program.Play(Of(lib, rows, slots, acts), true);
            if (f != null) { good = false; Console.WriteLine($"restore between tick and systems, seed {seed}: DIFFERENT at act {f.At} {acts[Math.Max(0, f.At)]}: {f.Where}\n  {f.Left}\n  {f.Right}"); }
        }
        Console.WriteLine("restore between tick and systems: " + (good ? "same in 60 scripts" : "differences above"));
        return good;
    }

    static bool Leaks(List<(string Name, Func<IArm> Make)> arms, string guard)
    {
        var stats = (delegate* unmanaged<long*, void>)NativeLibrary.GetExport(NativeLibrary.Load(guard), "guard_stats");
        var good = true;
        var n = stackalloc long[3];
        foreach (var (name, make) in arms)
        {
            var counts = new List<string>();
            long first = 0, last = 0;
            for (var cycle = 0; cycle < 14; cycle++)
            {
                foreach (var profile in new[] { "calm", "rates", "reloads", "images", "chains", "full" })
                {
                    if (profile == "chains" || profile == "full" && cycle % 4 != 0) continue;
                    var s = Writer.Make(profile, 900 + cycle % 2);
                    if (s.Spec.Tables.Sum(t => (long)t.Entities * t.Slots) > 6000) continue;
                    using var arm = make();
                    arm.Open(s.Spec);
                    foreach (var a in s.Acts) { if (a.T >= s.Spec.Tables.Count || a.E >= s.Spec.Tables[a.T].Entities) continue; if (arm.Do(in a).StartsWith("threw")) break; }
                }
                GC.Collect(); GC.WaitForPendingFinalizers();
                stats(n);
                counts.Add($"{n[0]}");
                if (cycle == 5) first = n[0];
                last = n[0];
            }
            Console.WriteLine($"leaks {name}: live blocks after each cycle {string.Join(" ", counts)}: {(last <= first ? "steady" : "GROWS")}, {n[2]} blocks made");
            good &= last <= first || name.StartsWith("base");
        }
        return good;
    }

    static void Blocks(List<(string Name, Func<IArm> Make)> arms, string guard)
    {
        var stats = (delegate* unmanaged<long*, void>)NativeLibrary.GetExport(NativeLibrary.Load(guard), "guard_stats");
        var n = stackalloc long[3];
        foreach (var profile in new[] { "calm", "rates", "images", "quiet" })
            for (var seed = 900; seed < 904; seed++)
                foreach (var (name, make) in arms)
                {
                    var s = Writer.Make(profile, seed);
                    using var arm = make();
                    stats(n); var at = n[2];
                    arm.Open(s.Spec);
                    stats(n); var open = n[2] - at;
                    var per = new SortedDictionary<Op, long>(); var ticks = new List<long>();
                    foreach (var a in s.Acts)
                    {
                        if (a.T >= s.Spec.Tables.Count || a.E >= s.Spec.Tables[a.T].Entities) continue;
                        stats(n); var before = n[2];
                        if (arm.Do(in a).StartsWith("threw")) break;
                        stats(n);
                        per[a.Op] = per.GetValueOrDefault(a.Op) + n[2] - before;
                        if (a.Op == Op.Tick) ticks.Add(n[2] - before);
                    }
                    Console.WriteLine($"blocks {profile} {seed} {name}: open {open}, {string.Join(" ", per.Where(p => p.Value > 0).Select(p => $"{p.Key} {p.Value}"))}; first ticks {string.Join(" ", ticks.Take(6))}; ticks with over 100: {ticks.Count(t => t > 100)} of {ticks.Count}, median {ticks.Order().ElementAt(ticks.Count / 2)}");
                }
    }

    public static int Run(string name, List<(string Name, Func<IArm> Make)> arms)
    {
        var good = true;
        if (name is "long" or "all") good &= Long(true, false) & Long(false, false);
        if (name is "longflips" or "all") good &= Long(true, true) & Long(false, true);
        if (name.StartsWith("back:")) good &= Long(false, false, int.Parse(name[5..]));
        if (name.StartsWith("flip:")) good &= Long(true, true, int.Parse(name[5..])) & Long(false, true, int.Parse(name[5..]));
        if (name is "between" or "all") good &= Between();
        if (name.StartsWith("blocks:")) Blocks(arms, name[7..]);
        if (name.StartsWith("leaks:")) good &= Leaks(arms, name[6..]);
        return good ? 0 : 1;
    }
}
