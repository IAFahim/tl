using System.Diagnostics;
using Siege;
using Tl;

[OnDemand("Siege.Clear", "Siege.Guard", "Siege.Hurt", "Siege.Watch", "Siege.Show", "Siege.Fill", "Siege.Spike", "Tl.Derived.While_Siege_Aura", "Tl.Derived.Set_Siege_Badge")]
public partial struct Lean { public Purse Purse; public Combo Combo; public Mix Mix; }

[OnDemand("Tl.Pack.Motion.MotionPosition", "Tl.Pack.Motion.MotionStep", "Tl.Pack.Motion.MotionYaw", "Tl.Pack.Motion.MotionScale", "Tl.Pack.Motion.MotionTint")]
public partial struct Alone { public Tl.Pack.Stats.Health Health; }
[OnDemand]
public partial struct Posed { public Tl.Pack.Stats.Health Health; public Tl.Pack.Motion.Pose Pose; public Tl.Pack.Motion.Tint Tint; }

static class Costs
{
    public static void Packs()
    {
        var library = Extra.Plain(6, 60, true, static (line, i) =>
        {
            Extra.Add(line, 5, 40, new Tl.Pack.Stats.HitClip { Amount = 1 + i });
            if (i % 2 == 0) Extra.Add(line, 5, 40, new Tl.Pack.Motion.MoveClip { Priority = i }); else Extra.Add(line, 5, 40, new Tl.Pack.Motion.StepClip());
        });
        using var world = new TimelineWorld(library);
        const int n = 1000;
        using var alone = new OnDemandTable<Alone>(world, n);
        using var posed = new OnDemandTable<Posed>(world, n);
        for (var e = 0; e < n; e++) for (ushort t = 1; t <= 4; t++) { alone[e].Start(t); posed[e].Start(t); }
        for (var i = 0; i < 500; i++) { alone.Tick(); posed.Tick(); }
        double A() => Each(20, () => { alone.Tick(); for (var e = 0; e < n; e++) alone.Read<Tl.Pack.Stats.Health>(e); }) / n;
        double B() => Each(20, () => { posed.Tick(); for (var e = 0; e < n; e++) posed.Read<Tl.Pack.Stats.Health>(e); }) / n;
        A(); B(); A(); B();
        Console.WriteLine($"tl's own packs, 4 playing: Health read from a struct of Health {A():F2} us, from a struct of Health, Pose and Tint {B():F2} us");
    }

    static double Each(int times, Action act) { act(); var t = Stopwatch.GetTimestamp(); for (var i = 0; i < times; i++) act(); return Stopwatch.GetElapsedTime(t).TotalMicroseconds / times; }
    public static void Go()
    {
        Packs();
        var library = Extra.Plain(4, 60, true, static (line, i) =>
        {
            if (i == 0) { line.Loops = false; line.Duration = 4; Extra.Add(line, 0, 2, new ClearClip { Low = 1 }); }
            else if (i == 3) Extra.Add(line, 5, 40, new LootClip { Gold = 2 });
            else { Extra.Add(line, 2, 40, new FillClip { By = i }); Extra.Add(line, 5, 45, new ChainClip { Hits = i + 2, Rank = (byte)i }); }
        });
        using var world = new TimelineWorld(library);
        using var full = new OnDemandTable<Unit>(world, 2);
        using var lean = new OnDemandTable<Lean>(world, 2);
        for (ushort t = 1; t <= 4; t++) { full[0].Start(t); lean[0].Start(t); }
        foreach (var until in new[] { 100, 3_600, 36_000, 216_000 })
        {
            while (full.Now < until) { full.Tick(); lean.Tick(); }
            for (var i = 0; i < 3; i++) { full.Tick(); lean.Tick(); full.Read<Unit>(0); lean.Read<Lean>(0); }
            var times = until > 10_000 ? 200 : 2000;
            Console.WriteLine($"tick {until}, entity read on every tick: struct where a kind replaces and another adds to one component: Purse {Each(times, () => { full.Tick(); full.Read<Purse>(0); }):F2} us, Meter {Each(times, () => { full.Tick(); full.Read<Meter>(0); }):F2} us; struct without such a pair: Purse {Each(times, () => { lean.Tick(); lean.Read<Purse>(0); }):F2} us, Combo {Each(times, () => { lean.Tick(); lean.Read<Combo>(0); }):F2} us");
        }
    }
}
