using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Tl.Unity;
using Unity.Collections;
using Unity.Entities;
using Op = Tl.RequestOp;

namespace KindPure
{
    // leak: worlds made, stepped and disposed; peak: live bytes per step; worlds: packed entities moved or copied to a world with another clock; long: many steps, packed against explicit
    public static unsafe class RvProbe
    {
        static Dictionary<string, string> _args;
        static int I(string name, int fallback) => _args.TryGetValue(name, out var v) ? int.Parse(v, CultureInfo.InvariantCulture) : fallback;

        public static void Run(string[] args)
        {
            _args = args.Skip(1).Select(static a => a.Split('=')).ToDictionary(static a => a[0], static a => a.Length > 1 ? a[1] : "1");
            var library = PureShapeBench.Library(PureShapeBench.LiveTracks);
            switch (args[0])
            {
                case "leak": Leak(library); break;
                case "peak": Peak(library); break;
                case "worlds": Worlds(library); break;
                case "long": Long(library); break;
                case "raw": Raw(library); break;
            }
        }

        static void Leak(byte[] library)
        {
            for (var i = 0; i < I("times", 6); i++)
            {
                var game = PureShapeBench.World(library, I("rows", 2000), I("active", 20));
                for (var s = 0; s < 60; s++) game.Step();
                if (i % 2 == 1) { game.Request(0, Op.Reverse, 1, 1); game.Request(3, Op.StopAll, 0, 0); for (var s = 0; s < 6; s++) game.Step(s % 3 != 0); }
                var full = StandIn.Heap.LiveBytes;
                game.Dispose();
                Console.WriteLine($"RV leak round {i}: live {full} -> {StandIn.Heap.LiveBytes} bytes, {StandIn.Heap.LiveBlocks} blocks");
            }
        }

        static void Peak(byte[] library)
        {
            var rows = I("rows", 5000);
            var held = StandIn.Heap.LiveBytes;
            using var game = PureShapeBench.World(library, rows, I("active", 100));
            var line = "RV live bytes per row: made " + (StandIn.Heap.LiveBytes - held) / rows;
            for (var s = 1; s <= 200; s++)
            {
                game.Step();
                game.Entities.CompleteAllTrackedJobs();
                if (s < 6 || s == 34 || s == 72 || s % 50 == 0) line += $", step {s} {(StandIn.Heap.LiveBytes - held) / rows}";
            }
            Console.WriteLine(line);
        }

        static string Show(PureWorld game, Entity e)
        {
            game.Entities.CompleteAllTrackedJobs();
            var real = stackalloc global::Tl.Playback[KindSlots.MaxSlots];
            var n = TimelineTicks.Read(game.Entities, e, real, KindSlots.MaxSlots);
            var text = "";
            for (var i = 0; i < n; i++) text += (i == 0 ? "" : " ") + real[i].Timeline + "@" + real[i].Tick;
            var motion = game.Entities.GetComponentData<Movement_MotionData>(e).Value;
            return text + " motion " + motion.X.ToString("R", CultureInfo.InvariantCulture) + "," + motion.Y.ToString("R", CultureInfo.InvariantCulture) + " stamina " + game.Entities.GetComponentData<Movement_StaminaData>(e).Value.Value + " health " + game.Entities.GetComponentData<Vitals_HealthData>(e).Value.Value;
        }

        static List<string> Travel(byte[] library, bool dense, string how, int lead)
        {
            var log = new List<string>();
            using var a = PureShapeBench.World(library, 100, I("active", 3), dense);
            using var b = PureShapeBench.World(library, 100, I("active", 3), dense);
            for (var i = 0; i < 40; i++) a.Step();
            for (var i = 0; i < 40 + lead; i++) b.Step();
            Entity[] here;
            if (how == "move")
            {
                using var query = a.Entities.CreateEntityQuery(typeof(Playback));
                b.Entities.CompleteAllTrackedJobs();
                a.Entities.CompleteAllTrackedJobs();
                b.Entities.MoveEntitiesFrom(out var moved, a.Entities, query);
                here = moved.ToArray();
            }
            else
            {
                using var source = new NativeArray<Entity>(a.Rows, Allocator.Temp);
                using var made = new NativeArray<Entity>(a.Rows.Length, Allocator.Temp);
                b.Entities.CompleteAllTrackedJobs();
                a.Entities.CompleteAllTrackedJobs();
                b.Entities.CopyEntitiesFrom(a.Entities, source, made);
                here = made.ToArray();
            }
            log.Add(Show(b, here[5]));
            for (var i = 0; i < 10; i++)
            {
                b.Step();
                log.Add(Show(b, here[5]));
            }
            return log;
        }

        static void Worlds(byte[] library)
        {
            foreach (var how in new[] { "move", "copy" })
                foreach (var lead in new[] { 0, 7 })
                {
                    List<string> packed, exact;
                    try { packed = Travel(library, true, how, lead); exact = Travel(library, false, how, lead); }
                    catch (Exception e) { Console.WriteLine($"RV worlds {how} lead {lead}: {e.GetType().Name} {e.Message}"); continue; }
                    var at = Enumerable.Range(0, packed.Count).FirstOrDefault(i => packed[i] != exact[i], -1);
                    Console.WriteLine(at < 0 ? $"RV worlds {how} lead {lead}: same" : $"RV worlds {how} lead {lead}: differs {at} steps after\n  packed   {packed[at]}\n  explicit {exact[at]}");
                }
        }

        static void Long(byte[] library)
        {
            using var a = PureShapeBench.World(library, 70, 3, true);
            using var b = PureShapeBench.World(library, 70, 3, false);
            var steps = I("steps", 70000);
            var back = I("back", 0) != 0;
            for (var i = 0; i < steps; i++)
            {
                a.Step(!back); b.Step(!back);
                if ((i & 1023) != 0 && i < steps - 1 && (i < 65530 || i > 65545)) continue;
                if (a.Hash() == b.Hash()) continue;
                Console.WriteLine("RV long: differs at step " + i);
                return;
            }
            Console.WriteLine($"RV long: same after {steps} steps, back {back}, packed {a.DenseRows()} of 70");
        }

        static void Raw(byte[] library)
        {
            using var game = PureShapeBench.World(library, 10, 1, true);
            var line = "RV raw ticks of row 0:";
            for (var i = 0; i < 12; i++) { game.Step(); game.Entities.CompleteAllTrackedJobs(); line += " " + game.Entities.GetBuffer<Playback>(game.Rows[0], true)[0].Tick; }
            Console.WriteLine(line);
        }
    }
}
