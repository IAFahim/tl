using System.Diagnostics;

namespace TimeAsMath;

public static unsafe class Checks
{
    static int _failed;

    static void Report(string name, bool ok, string detail)
    {
        if (!ok) _failed++;
        Console.WriteLine($"{(ok ? "pass" : "FAIL")} {name}: {detail}");
    }

    static Outputs Of(Today today, int e) => new(today.Motion[e].X, today.Motion[e].Y, today.Stamina[e].Value, today.Health[e].Value);

    public static int Run(string part)
    {
        var clock = Stopwatch.StartNew();
        if (part is "steady" or "all")
        {
            Steady("whole numbers", new ShapeOptions(1), 1, true);
            Steady("uneven priorities", new ShapeOptions(1, Rough: true), 2, true);
            Steady("finite timelines", new ShapeOptions(1, Rough: true, Finite: true), 3, true);
            Steady("long timelines", new ShapeOptions(20, Rough: true, Finite: true), 4, true);
            Steady("fractions", new ShapeOptions(1, Grain: 0.37f, Rough: true), 5, false);
            Steady("long fractions", new ShapeOptions(20, Grain: 0.37f, Rough: true), 6, false);
        }
        if (part is "commands" or "all")
        {
            for (var seed = 0; seed < 6; seed++) Commands("loops", new ShapeOptions(1, Rough: true), 100 + seed, true);
            for (var seed = 0; seed < 6; seed++) Commands("finite", new ShapeOptions(1, Rough: true, Finite: true), 200 + seed, false);
            Commands("long", new ShapeOptions(20, Rough: true), 300, true);
        }
        if (part is "time" or "all")
        {
            Backward();
            Rollback();
            Prediction();
            Drift();
        }
        Console.WriteLine($"{(_failed == 0 ? "all checks passed" : _failed + " checks failed")} in {clock.Elapsed.TotalSeconds:F1} s");
        return _failed == 0 ? 0 : 1;
    }

    sealed class Rig : IDisposable
    {
        internal readonly Tables Tables;
        internal readonly Today Today;
        internal readonly Crowd Crowd;
        internal readonly Ahead Outputs, Totals;
        internal readonly int Entities;
        internal int Lazy, Every;
        internal string First = "";

        internal Rig(ShapeOptions shape, int entities, int capacity, Journal? journal = null)
        {
            var library = Shape.Library(shape);
            Entities = entities;
            Tables = new Tables(library, true);
            Today = new Today(library, entities, capacity);
            Crowd = new Crowd(Tables, entities, capacity, journal);
            Outputs = new Ahead(Tables, entities, capacity, 32, Tiles.Outputs);
            Totals = new Ahead(Tables, entities, capacity, 16, Tiles.Totals);
        }

        internal void Start(int e, ushort timeline, ushort at)
        {
            Today.Players.Start(e, timeline, at);
            Crowd.Start(e, timeline, at);
            Outputs.Start(e, timeline, at);
            Totals.Start(e, timeline, at);
        }

        internal void Tick(bool forward = true)
        {
            Today.Tick(forward);
            Crowd.Tick();
            Outputs.Tick();
            Totals.Tick();
        }

        internal void Compare(int tick, bool lazy = true, bool every = true)
        {
            for (var e = 0; e < Entities; e++)
            {
                var want = Of(Today, e);
                if (lazy && Crowd.Read(e) != want && Lazy++ == 0) First += $" lazy tick {tick} entity {e} want {want} got {Crowd.Read(e)}";
                if (every && Outputs.Read(e) != want && Every++ == 0) First += $" outputs-ahead tick {tick} entity {e} want {want} got {Outputs.Read(e)}";
                if (every && Totals.Read(e) != want && Every++ == 0) First += $" totals-ahead tick {tick} entity {e} want {want} got {Totals.Read(e)}";
            }
        }

        public void Dispose()
        {
            Outputs.Dispose();
            Totals.Dispose();
            Crowd.Dispose();
            Today.Dispose();
            Tables.Dispose();
        }
    }

    static void Steady(string name, ShapeOptions shape, int seed, bool lazyExact)
    {
        const int entities = 160, active = 12;
        var ticks = shape.Stretch == 1 ? 400 : 1500;
        using var rig = new Rig(shape, entities, active);
        var random = new Random(seed);
        for (var e = 0; e < entities; e++)
            for (var k = 0; k < active; k++)
                rig.Start(e, (ushort)(1 + random.Next(Shape.Timelines)), (ushort)random.Next(30 * shape.Stretch));
        for (var t = 0; t < ticks; t++)
        {
            rig.Tick();
            rig.Compare(t, lazyExact);
        }
        Report($"steady, {name}", rig.Lazy == 0 && rig.Every == 0, $"{entities}x{active}, {ticks} ticks, {(lazyExact ? rig.Lazy + " lazy and " : "")}{rig.Every} every-tick mismatches{rig.First}");
    }

    static void Commands(string name, ShapeOptions shape, int seed, bool reverses)
    {
        const int entities = 64, capacity = 48, ticks = 500;
        using var rig = new Rig(shape, entities, capacity);
        var random = new Random(seed);
        var commands = 0;
        var known = new List<ushort>[entities];
        for (var e = 0; e < entities; e++) known[e] = new List<ushort>();
        for (var t = 0; t < ticks; t++)
        {
            for (var e = 0; e < entities; e++)
            {
                if (random.Next(6) != 0) continue;
                commands++;
                var timeline = known[e].Count == 0 ? (ushort)1 : known[e][random.Next(known[e].Count)];
                switch (random.Next(9))
                {
                    case 0 or 1 or 2:
                        var fresh = (ushort)(1 + random.Next(Shape.Timelines));
                        known[e].Add(fresh);
                        rig.Start(e, fresh, (ushort)random.Next(80));
                        break;
                    case 3:
                        rig.Today.Players.Stop(e, timeline);
                        rig.Crowd.Stop(e, timeline);
                        rig.Outputs.Stop(e, timeline);
                        rig.Totals.Stop(e, timeline);
                        break;
                    case 4:
                        var speed = (ushort)(random.Next(3) == 0 ? 16 : random.Next(1, 80));
                        rig.Today.Players.SetSpeed(e, timeline, speed);
                        rig.Crowd.SetSpeed(e, timeline, speed);
                        rig.Outputs.SetSpeed(e, timeline, speed);
                        rig.Totals.SetSpeed(e, timeline, speed);
                        break;
                    case 5:
                        var pause = random.Next(2) == 0;
                        if (pause) rig.Today.Players.Pause(e, timeline);
                        else rig.Today.Players.Resume(e, timeline);
                        rig.Crowd.Pause(e, timeline, pause);
                        rig.Outputs.Pause(e, timeline, pause);
                        rig.Totals.Pause(e, timeline, pause);
                        break;
                    case 6 when reverses:
                        var on = random.Next(2) == 0;
                        rig.Today.Players.Reverse(e, timeline, on);
                        rig.Crowd.Reverse(e, timeline, on);
                        rig.Outputs.Reverse(e, timeline, on);
                        rig.Totals.Reverse(e, timeline, on);
                        break;
                    case 7:
                        rig.Today.Walk[e].Value = random.Next(1, 9) * 0.25f;
                        rig.Crowd.SetWalk(e, rig.Today.Walk[e].Value);
                        rig.Outputs.SetWalk(e, rig.Today.Walk[e].Value);
                        rig.Totals.SetWalk(e, rig.Today.Walk[e].Value);
                        break;
                    case 8:
                        rig.Today.Jump[e].Value = random.Next(1, 9) * 0.25f;
                        rig.Crowd.SetJump(e, rig.Today.Jump[e].Value);
                        rig.Outputs.SetJump(e, rig.Today.Jump[e].Value);
                        rig.Totals.SetJump(e, rig.Today.Jump[e].Value);
                        break;
                    default:
                        rig.Today.Health[e].Value += 5;
                        rig.Crowd.Heal(e, 5);
                        rig.Outputs.Heal(e, 5);
                        rig.Totals.Heal(e, 5);
                        break;
                }
            }
            rig.Tick();
            if (random.Next(3) == 0) rig.Crowd.Settle(random.Next(entities));
            rig.Compare(t);
        }
        Report($"commands, {name}, seed {seed}", rig.Lazy == 0 && rig.Every == 0, $"{commands} commands over {ticks} ticks, {rig.Lazy} lazy and {rig.Every} every-tick mismatches{rig.First}");
    }

    static void Backward()
    {
        const int entities = 96, active = 6;
        using var rig = new Rig(new ShapeOptions(1, Rough: true), entities, active);
        var random = new Random(9);
        for (var e = 0; e < entities; e++)
            for (var k = 0; k < active; k++) rig.Start(e, (ushort)(1 + random.Next(Shape.Timelines)), (ushort)random.Next(30));
        var forward = true;
        for (var t = 0; t < 600; t++)
        {
            if (t % 97 == 96)
            {
                forward = !forward;
                rig.Crowd.ReverseAll();
            }
            rig.Tick(forward);
            rig.Compare(t, true, false);
        }
        Report("world runs backward and forward", rig.Lazy == 0, $"600 ticks, 6 turns, {rig.Lazy} lazy mismatches{rig.First}");
    }

    static void Rollback()
    {
        const int entities = 48, ticks = 400;
        using var tables = new Tables(Shape.Library(new ShapeOptions(1, Grain: 0.37f, Rough: true, Finite: true)), false);
        using var journal = new Journal();
        using var crowd = new Crowd(tables, entities, 8, journal);
        var random = new Random(21);
        var seen = new Outputs[ticks + 1][];
        for (var t = 0; t <= ticks; t++)
        {
            seen[t] = Enumerable.Range(0, entities).Select(crowd.Read).ToArray();
            for (var n = 0; n < 5; n++)
            {
                var e = random.Next(entities);
                switch (random.Next(5))
                {
                    case 0: crowd.Settle(e); break;
                    case 1: crowd.SetJump(e, random.Next(1, 9) * 0.3f); break;
                    case 2: crowd.SetWalk(e, random.Next(1, 9) * 0.3f); break;
                    default: crowd.Start(e, (ushort)(1 + random.Next(Shape.Timelines)), random.Next(30)); break;
                }
            }
            crowd.Tick();
        }
        var bytes = journal.Bytes;
        var wrong = 0;
        var jumps = 0;
        for (var t = ticks; t >= 0; t -= 1 + random.Next(20), jumps++)
        {
            crowd.ScrubTo(t);
            for (var e = 0; e < entities; e++) if (crowd.Read(e) != seen[t][e]) wrong++;
        }
        Report("rollback to any earlier tick", wrong == 0, $"{jumps} jumps back over {ticks} ticks with 5 edits per tick, {wrong} bit mismatches, journal {bytes / (5 * (ticks + 1))} B per edit");
    }

    static void Prediction()
    {
        const int entities = 96;
        using var rig = new Rig(new ShapeOptions(1), entities, 4);
        var random = new Random(31);
        for (var e = 0; e < entities; e++)
            for (var k = 0; k < 4; k++) rig.Start(e, (ushort)(1 + random.Next(Shape.Timelines)), (ushort)random.Next(30));
        rig.Tick();
        var said = Enumerable.Range(0, entities).Select(e => rig.Crowd.WhenHealthReaches(e, -200, 1 << 20)).ToArray();
        var wrong = 0;
        for (var t = 2; t <= said.Max(); t++)
        {
            rig.Tick();
            for (var e = 0; e < entities; e++) if (Of(rig.Today, e).Health <= -200 != t >= said[e]) wrong++;
        }
        Report("tick at which health runs out", wrong == 0, $"{entities} predictions made at tick 1 for ticks {said.Min()} to {said.Max()}, {wrong} wrong");
    }

    static void Drift()
    {
        const int entities = 128, active = 12, ticks = 20000;
        var shape = new ShapeOptions(1, Grain: 0.37f, Rough: true);
        using var rig = new Rig(shape, entities, active);
        using var exact = new Tables(Shape.Library(shape), false);
        var random = new Random(41);
        for (var e = 0; e < entities; e++)
            for (var k = 0; k < active; k++) rig.Start(e, (ushort)(1 + random.Next(Shape.Timelines)), (ushort)random.Next(30));
        for (var t = 0; t < 1000; t++) rig.Tick();
        Print(1000);
        for (var t = 1000; t < ticks; t++) rig.Tick();
        Print(ticks);

        void Print(int after)
        {
            double x = 0, y = 0;
            for (var e = 0; e < entities; e++)
            {
                var a = Of(rig.Today, e);
                var b = rig.Crowd.Read(e);
                x = Math.Max(x, Math.Abs((double)a.X - b.X) / Math.Abs(b.X));
                y = Math.Max(y, Math.Abs((double)a.Y - b.Y) / Math.Abs(b.Y));
            }
            Console.WriteLine($"info fractional values after {after} ticks: largest relative gap between tl and the formula is X {x:E2}, Y {y:E2} (float epsilon 1.19E-07)");
        }
    }
}
