using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tl.Unity;
using Unity.Collections;
using Unity.Entities;
using Playback = Tl.Unity.Playback;

namespace KindPure
{
    public struct RewindRow : IComponentData { public int Id; }
    public struct RewindShield : IComponentData { public int Points; }
    public struct RewindPlace : IComponentData { public float X, Y, Z; }
    public struct RewindTeam : IComponentData { }
    [InternalBufferCapacity(2)]
    public struct RewindLoot : IBufferElementData { public int Item; }

    [TestFixture]
    public class RewindTests
    {
        enum Op { Request, Damage, Stat, Spawn, Destroy, DestroyLater, Team, Shield, Points, Sleep, Mute, Place, Loot, Drop }

        struct Act
        {
            public Op Op;
            public int Row;
            public global::Tl.RequestOp Ask;
            public ushort Timeline;
            public int At;
        }

        sealed class Script
        {
            public readonly List<Act>[] Steps;
            public readonly bool[] Forward;
            public readonly bool[] Second;
            public readonly PureRows Rows;
            public readonly int Count;

            public Script(uint seed, int steps, int rows, bool lives, bool swaps, bool turns, int kind = -1)
            {
                var random = new Random((int)seed);
                Count = rows;
                Rows = (PureRows)(kind < 0 ? (int)(seed % 3) : kind);
                Steps = new List<Act>[steps];
                Forward = new bool[steps];
                Second = new bool[steps];
                var alive = new List<int>();
                for (var r = 0; r < rows; r++) alive.Add(r);
                var next = rows;
                var forward = true;
                var second = false;
                for (var s = 0; s < steps; s++)
                {
                    if (turns && random.Next(18) == 0) forward = !forward;
                    if (swaps && random.Next(70) == 0) second = !second;
                    Forward[s] = forward;
                    Second[s] = second;
                    var acts = Steps[s] = new List<Act>();
                    var busy = random.Next(4) == 0 ? 1 : 0;
                    foreach (var row in alive)
                        if (random.Next(1000) < (s == 0 ? 900 : busy != 0 ? 120 : 15)) acts.Add(Ask(random, row, s == 0));
                    if (!lives) continue;
                    if (random.Next(12) == 0 && alive.Count > 2)
                    {
                        var at = random.Next(alive.Count);
                        acts.Add(new Act { Op = random.Next(2) == 0 ? Op.Destroy : Op.DestroyLater, Row = alive[at] });
                        alive.RemoveAt(at);
                    }
                    if (random.Next(12) == 0)
                    {
                        alive.Add(next);
                        acts.Add(new Act { Op = Op.Spawn, Row = next++ });
                    }
                    if (alive.Count == 0) continue;
                    for (var n = random.Next(3); n > 0; n--)
                        acts.Add(new Act { Op = (Op)((int)Op.Team + random.Next(8)), Row = alive[random.Next(alive.Count)], At = random.Next(1, 100) });
                }
            }

            public static Act Ask(Random random, int row, bool start)
            {
                var act = new Act { Row = row, Timeline = (ushort)(1 + random.Next(5)) };
                switch (start ? 0 : random.Next(13))
                {
                    case 0: case 1: case 2: case 3: act.Ask = global::Tl.RequestOp.Start; act.At = random.Next(12); break;
                    case 4: act.Ask = global::Tl.RequestOp.Stop; break;
                    case 5: act.Ask = global::Tl.RequestOp.Speed; act.At = 8 + 8 * random.Next(4); break;
                    case 6: act.Ask = global::Tl.RequestOp.Reverse; act.At = random.Next(2); break;
                    case 7: act.Ask = global::Tl.RequestOp.Seek; act.At = random.Next(12); break;
                    case 8: act.Ask = global::Tl.RequestOp.Pause; break;
                    case 9: act.Ask = global::Tl.RequestOp.Resume; break;
                    case 10: act.Op = Op.Damage; act.At = random.Next(1, 9); break;
                    case 11: act.Op = Op.Stat; act.At = random.Next(1, 9); break;
                    default: act.Ask = global::Tl.RequestOp.StopAll; break;
                }
                return act;
            }
        }

        sealed unsafe class Game : IDisposable
        {
            public readonly PureWorld World;
            public readonly EntityManager Entities;
            readonly Script _script;
            readonly EntityQuery _rows, _step, _clock;
            readonly SystemHandle _record;
            readonly bool _systems;
            bool _second;
            public TlRewindBuffer Buffer;

            public Game(Script script, byte[] first, byte[] second, int ticks, long bytes, bool systems)
            {
                _script = script;
                _systems = systems;
                World = new PureWorld(script.Count, first, second, false, script.Rows, true);
                Entities = World.Entities;
                for (var r = 0; r < World.Rows.Length; r++) Fit(World.Rows[r], r);
                _rows = new EntityQueryBuilder(Allocator.Temp).WithAll<RewindRow>().WithNone<TlDestroyed>().WithOptions(EntityQueryOptions.IncludeDisabledEntities).Build(Entities);
                _step = Entities.CreateEntityQuery(typeof(TimelineStep));
                _clock = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineKindClock>().WithOptions(EntityQueryOptions.IncludeSystems).Build(Entities);
                _record = World.World.CreateSystem<TlRewindRecordSystem>();
                if (ticks != 0) Buffer = TlRewindBuffer.Create(Entities, ticks, bytes).Keep<RewindShield>().Keep<RewindPlace>().Keep<RewindLoot>().Leave<Movement_WalkStatData>();
            }

            void Fit(Entity entity, int id)
            {
                Entities.AddComponentData(entity, new RewindRow { Id = id });
                Entities.AddComponentData(entity, new RewindPlace { X = id });
                Entities.AddBuffer<RewindLoot>(entity);
            }

            Dictionary<int, Entity> Map()
            {
                var map = new Dictionary<int, Entity>();
                using var entities = _rows.ToEntityArray(Allocator.Temp);
                foreach (var entity in entities) map.Add(Entities.GetComponentData<RewindRow>(entity).Id, entity);
                return map;
            }

            public void Play(int step) => Play(_script.Steps[step], _script.Forward[step], _script.Second[step]);

            public void Play(List<Act> acts, bool forward, bool second)
            {
                if (second != _second) World.HotSwapLibrary(_second = second);
                var map = Map();
                foreach (var act in acts)
                {
                    if (act.Op == Op.Spawn)
                    {
                        var made = World.Spawn(_script.Rows);
                        Fit(made, act.Row);
                        map.Add(act.Row, made);
                        Entities.GetBuffer<TimelineRequest>(made).Add(TimelineRequest.Start(0, (ushort)(1 + act.Row % 5), 0));
                        continue;
                    }
                    if (!map.TryGetValue(act.Row, out var row)) continue;
                    switch (act.Op)
                    {
                        case Op.Request: Entities.GetBuffer<TimelineRequest>(row).Add(new TimelineRequest { Slot = 0, Timeline = act.Timeline, At = (ushort)act.At, Op = act.Ask }); break;
                        case Op.Damage: Send(row, DamageKind.Id, act.At); break;
                        case Op.Stat: Send(row, StatChangeKind.Id, act.At); break;
                        case Op.Destroy: Entities.TlDestroy(row); map.Remove(act.Row); break;
                        case Op.DestroyLater: Entities.AddComponent<TlDestroyed>(row); break;
                        case Op.Team: if (Entities.HasComponent<RewindTeam>(row)) Entities.RemoveComponent<RewindTeam>(row); else Entities.AddComponent<RewindTeam>(row); break;
                        case Op.Shield: if (Entities.HasComponent<RewindShield>(row)) Entities.RemoveComponent<RewindShield>(row); else Entities.AddComponentData(row, new RewindShield { Points = act.At }); break;
                        case Op.Points: if (Entities.HasComponent<RewindShield>(row)) Entities.SetComponentData(row, new RewindShield { Points = act.At }); break;
                        case Op.Sleep: Entities.SetEnabled(row, !Entities.IsEnabled(row)); break;
                        case Op.Mute: Entities.SetComponentEnabled<LocomotionEnabled>(row, !Entities.IsComponentEnabled<LocomotionEnabled>(row)); break;
                        case Op.Place: Entities.SetComponentData(row, new RewindPlace { X = act.At, Y = act.Row }); break;
                        case Op.Drop: if (Entities.HasBuffer<RewindLoot>(row)) Entities.RemoveComponent<RewindLoot>(row); else Entities.AddBuffer<RewindLoot>(row).Add(new RewindLoot { Item = act.At }); break;
                        case Op.Loot:
                            if (!Entities.HasBuffer<RewindLoot>(row)) break;
                            var loot = Entities.GetBuffer<RewindLoot>(row);
                            if (act.At > 60) loot.Clear();
                            else loot.Add(new RewindLoot { Item = act.At });
                            break;
                    }
                }
                _step.SetSingleton(new TimelineStep { Forward = forward });
                World.Step(forward);
                if (!Buffer.IsCreated || _systems) _record.Update(World.World.Unmanaged);
                else
                {
                    using var dead = Entities.CreateEntityQuery(typeof(TlDestroyed));
                    using var entities = dead.ToEntityArray(Allocator.Temp);
                    foreach (var entity in entities) Entities.TlDestroy(entity);
                    Buffer.Record(Entities);
                }
            }

            void Send(Entity to, int kind, int value)
            {
                var sender = Entities.GetComponentData<TimelineKindTick>(World.TickHandle).BeginPulses(1);
                var writer = sender.Writer;
                writer.Begin(0);
                new KindPulses<int>(writer, kind).To(to, value);
                writer.End();
            }

            public List<string> Look()
            {
                Entities.CompleteAllTrackedJobs();
                var seen = new List<string>();
                var clock = _clock.GetSingleton<TimelineKindClock>();
                seen.Add("clock " + clock.Now + " " + clock.GlideStepDir + " " + clock.GlideLimit + " " + _step.GetSingleton<TimelineStep>().Forward);
                var map = Map();
                var ids = new List<int>(map.Keys);
                ids.Sort();
                var slots = stackalloc global::Tl.Playback[KindSlots.MaxSlots];
                foreach (var id in ids)
                {
                    var row = map[id];
                    var at = "row " + id + " ";
                    seen.Add(at + "sleeps " + !Entities.IsEnabled(row));
                    seen.Add(at + "shield " + (Entities.HasComponent<RewindShield>(row) ? Entities.GetComponentData<RewindShield>(row).Points : -1));
                    var place = Entities.GetComponentData<RewindPlace>(row);
                    seen.Add(at + "place " + place.X + " " + place.Y);
                    var items = Entities.HasBuffer<RewindLoot>(row) ? "" : "none";
                    if (Entities.HasBuffer<RewindLoot>(row)) foreach (var item in Entities.GetBuffer<RewindLoot>(row, true)) items += item.Item + " ";
                    seen.Add(at + "loot " + items);
                    var motion = Entities.GetComponentData<Movement_MotionData>(row).Value;
                    seen.Add(at + "motion " + *(int*)&motion.X + " " + *(int*)&motion.Y);
                    seen.Add(at + "stamina " + Entities.GetComponentData<Movement_StaminaData>(row).Value.Value);
                    seen.Add(at + "health " + Entities.GetComponentData<Vitals_HealthData>(row).Value.Value);
                    seen.Add(at + "active " + Entities.IsComponentEnabled<LocomotionActive>(row) + Entities.IsComponentEnabled<LiftActive>(row) + Entities.IsComponentEnabled<StatChangeActive>(row) + Entities.IsComponentEnabled<DamageActive>(row));
                    seen.Add(at + "enabled " + Entities.IsComponentEnabled<LocomotionEnabled>(row) + Entities.IsComponentEnabled<LiftEnabled>(row));
                    seen.Add(at + "entries " + Entities.GetBuffer<LocomotionEntry>(row, true).Length + Entities.GetBuffer<LiftEntry>(row, true).Length + Entities.GetBuffer<StatChangeEntry>(row, true).Length + Entities.GetBuffer<DamageEntry>(row, true).Length);
                    seen.Add(at + "requests " + Entities.GetBuffer<TimelineRequest>(row, true).Length);
                    var count = TimelineTicks.Read(Entities, row, slots, KindSlots.MaxSlots);
                    var text = "";
                    var over = true;
                    for (var i = 0; i < count; i++) over &= (slots[i].Flags & global::Tl.PlaybackFlags.Ended) != 0;
                    seen.Add(at + "playing " + (over || Entities.IsComponentEnabled<TimelinePlaying>(row)) + " " + Entities.GetComponentData<TimelinePlaying>(row).Copies);
                    for (var i = 0; i < count; i++) text += "[" + slots[i].Timeline + " " + slots[i].Tick + " " + slots[i].Flags + " " + slots[i].Rate + " " + slots[i].Phase + "]";
                    var hash = global::Tl.TlStateHash.Begin();
                    TimelineSlots.Hash(ref hash, Entities, row, slots, count);
                    seen.Add(at + "slots " + text + " " + hash.Value);
                }
                return seen;
            }

            public void SaveAndLoad()
            {
                var snapshotter = new TimelineSnapshotter();
                var snapshot = TimelineSnapshot.Create(Allocator.Persistent, 4096);
                try
                {
                    Assert.IsTrue(snapshotter.Capture(Entities, ref snapshot));
                    Assert.IsTrue(snapshotter.Restore(Entities, in snapshot));
                }
                finally
                {
                    snapshotter.Dispose();
                    snapshot.Dispose();
                }
            }

            public void Dispose()
            {
                if (Buffer.IsCreated) Buffer.Dispose(Entities);
                World.Dispose();
            }
        }

        [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static byte[] s_first, s_second;

        [OneTimeSetUp]
        public void Bake()
        {
            s_first = PureControls.Library(false);
            s_second = PureControls.Library(true);
        }

        static string Differs(List<string> mine, List<string> right)
        {
            for (var i = 0; i < Math.Max(mine.Count, right.Count); i++)
            {
                var a = i < mine.Count ? mine[i] : "nothing";
                var b = i < right.Count ? right[i] : "nothing";
                if (a != b) return "rewound: " + a + "\nstraight: " + b;
            }
            return null;
        }

        static int Seeds(int few) => int.TryParse(Environment.GetEnvironmentVariable("TL_REWIND_SEEDS"), out var many) ? many : few;

        static void Journey(uint seed, int steps, int rows, int ticks, long bytes, bool lives, bool swaps, bool turns, int trips, int farthest)
        {
            var script = new Script(seed, steps, rows, lives, swaps, turns);
            var right = new List<string>[steps + 1];
            using (var straight = new Game(script, s_first, s_second, 0, 0, true))
            {
                right[0] = straight.Look();
                for (var s = 0; s < steps; s++)
                {
                    straight.Play(s);
                    right[s + 1] = straight.Look();
                }
            }
            var random = new Random((int)seed * 7 + 1);
            using var game = new Game(script, s_first, s_second, ticks, bytes, (seed & 1) == 0);
            var buffer = game.Buffer;
            var start = buffer.Latest;

            void Check(string doing, int tick)
            {
                Assert.AreEqual(tick, buffer.Now - start, "seed " + seed + " after " + doing);
                var differs = Differs(game.Look(), right[tick]);
                if (differs != null) Assert.Fail("seed " + seed + " after " + doing + " at tick " + tick + " of " + (buffer.Oldest - start) + " to " + (buffer.Latest - start) + "\n" + differs);
            }

            int Reach()
            {
                var oldest = (int)(buffer.Oldest - start);
                var latest = (int)(buffer.Latest - start);
                return Math.Max(oldest, latest - random.Next(random.Next(3) == 0 ? farthest + 1 : Math.Min(farthest, 12) + 1));
            }

            for (var s = 0; s < steps; s++)
            {
                game.Play(s);
                Check("a step", s + 1);
                if (random.Next(100) >= trips) continue;
                var tick = Reach();
                switch (random.Next(4))
                {
                    case 0:
                        for (var n = random.Next(1, 5); n > 0; n--)
                        {
                            tick = Reach();
                            Assert.IsTrue(buffer.GoTo(game.Entities, start + tick));
                            Check("going to " + tick + " from " + (s + 1), tick);
                            if (tick > buffer.Oldest - start && random.Next(2) == 0)
                            {
                                Assert.IsTrue(buffer.Back(game.Entities));
                                Check("one back", tick - 1);
                                Assert.IsTrue(buffer.Forward(game.Entities));
                                Check("one forward", tick);
                            }
                        }
                        buffer.Return(game.Entities);
                        Check("coming back to the present", s + 1);
                        break;
                    case 1:
                        buffer.Rewind(game.Entities, start + tick);
                        Check("rewinding from " + (s + 1), tick);
                        for (var again = tick; again <= s; again++)
                        {
                            game.Play(again);
                            Check("playing again from " + tick, again + 1);
                        }
                        break;
                    case 2:
                        buffer.Rewind(game.Entities, start + tick);
                        for (var wrong = random.Next(1, 6); wrong > 0; wrong--)
                        {
                            var acts = new List<Act>();
                            for (var r = 0; r < rows; r++) if (random.Next(3) == 0) acts.Add(Script.Ask(random, r, false));
                            if (lives) acts.Add(new Act { Op = Op.Destroy, Row = random.Next(rows) });
                            if (lives) acts.Add(new Act { Op = Op.Spawn, Row = 100000 + wrong });
                            game.Play(acts, random.Next(4) != 0, s < steps && script.Second[Math.Max(0, tick - 1)]);
                        }
                        if (tick < buffer.Oldest - start) return;
                        buffer.Rewind(game.Entities, start + tick);
                        Check("rewinding a wrong turn", tick);
                        for (var again = tick; again <= s; again++) game.Play(again);
                        Check("playing the right turn", s + 1);
                        break;
                    default:
                        Assert.IsTrue(buffer.GoTo(game.Entities, start + tick));
                        buffer.Resume(game.Entities);
                        Check("resuming", tick);
                        if ((tick & 1) == 0)
                        {
                            game.SaveAndLoad();
                            Check("saving and loading at once", tick);
                        }
                        for (var again = tick; again <= s; again++) game.Play(again);
                        Check("playing on", s + 1);
                        break;
                }
            }
        }

        static void Late(uint seed, int steps, int rows, bool lives, bool turns, int latest)
        {
            var script = new Script(seed, steps, rows, lives, false, turns);
            var random = new Random((int)seed * 3 + 5);
            var arrives = new int[steps][];
            var waiting = new int[steps + latest + 2];
            for (var s = 0; s < steps; s++)
            {
                arrives[s] = new int[script.Steps[s].Count];
                for (var i = 0; i < arrives[s].Length; i++)
                {
                    var late = script.Steps[s][i].Op != Op.Spawn && s != 0 && random.Next(3) == 0;
                    arrives[s][i] = late ? s + random.Next(1, latest + 1) : s;
                    for (var t = s; t < arrives[s][i]; t++) waiting[t]++;
                }
            }
            using var straight = new Game(script, s_first, s_second, 0, 0, true);
            using var game = new Game(script, s_first, s_second, latest + 2, 0, (seed & 1) == 0);
            var buffer = game.Buffer;
            var start = buffer.Latest;

            List<Act> Known(int step, int now)
            {
                var acts = new List<Act>();
                for (var i = 0; i < arrives[step].Length; i++) if (arrives[step][i] <= now) acts.Add(script.Steps[step][i]);
                return acts;
            }

            int checks = 0, corrections = 0;
            for (var now = 0; now < steps; now++)
            {
                straight.Play(now);
                var from = now;
                for (var s = Math.Max(0, now - latest); s < now; s++)
                    if (Array.IndexOf(arrives[s], now) >= 0) from = Math.Min(from, s);
                if (from != now)
                {
                    corrections++;
                    var step = from;
                    Assert.IsTrue(buffer.Again(game.Entities, start + from, () => { game.Play(Known(step, now), script.Forward[step], false); step++; }));
                }
                game.Play(Known(now, now), script.Forward[now], false);
                Assert.AreEqual(now + 1, buffer.Now - start);
                if (waiting[now] != 0) continue;
                checks++;
                var differs = Differs(game.Look(), straight.Look());
                if (differs != null) Assert.Fail("seed " + seed + " after step " + now + " and " + corrections + " corrections\n" + differs);
            }
            Assert.Greater(corrections, steps / 12);
            Assert.Greater(checks, 0);
        }

        [Test]
        public void ALateShotEndsWhereAnOnTimeShotDoes([Values(1, 2, 3, 4)] int part, [Values(8, 40)] int latest)
        {
            for (var seed = 0; seed < Seeds(2); seed++) Late((uint)(part * 1000 + latest * 10 + seed), 200, 12, part > 2, part % 2 == 0, latest);
        }

        [Test]
        public void AWorldThatGoesBackMatchesOneThatNeverDid([Values(1, 2, 3, 4, 5, 6)] int part)
        {
            for (var seed = 0; seed < Seeds(3); seed++) Journey((uint)(part * 1000 + seed), 120, 24, 60, 0, false, false, part % 2 == 0, 25, 60);
        }

        [Test]
        public void DeadBornMovedAndSleepingEntitiesComeBack([Values(1, 2, 3, 4, 5, 6)] int part)
        {
            for (var seed = 0; seed < Seeds(3); seed++) Journey((uint)(part * 1000 + 500 + seed), 120, 24, 60, 0, true, false, part % 2 == 0, 25, 60);
        }

        [Test]
        public void ALibraryThatChangesStartsTheBufferAgain([Values(1, 2)] int part)
        {
            for (var seed = 0; seed < Seeds(3); seed++) Journey((uint)(part * 1000 + 700 + seed), 160, 24, 60, 0, true, true, true, 15, 60);
        }

        [Test]
        public void EveryKindOfRowPlaysTheSameGame([Values(1, 2, 3, 4)] int part)
        {
            for (var seed = 0; seed < Seeds(3); seed++)
            {
                var worlds = new Game[3];
                var scripts = new Script[3];
                for (var kind = 0; kind < 3; kind++) worlds[kind] = new Game(scripts[kind] = new Script((uint)(part * 1000 + seed), 160, 24, true, part > 2, part % 2 == 0, kind), s_first, s_second, 0, 0, true);
                for (var step = 0; step < 160; step++)
                {
                    foreach (var world in worlds) world.Play(step);
                    var right = worlds[0].Look();
                    for (var kind = 1; kind < 3; kind++)
                    {
                        var differs = Differs(worlds[kind].Look(), right);
                        if (differs != null) Assert.Fail("seed " + (part * 1000 + seed) + " " + (PureRows)kind + " after step " + step + "\n" + differs);
                    }
                }
                foreach (var world in worlds) world.Dispose();
            }
        }

        [Test]
        public void ARowSentToTheSameTickOnTwoTicksInARowComesBackAtEachOfThem([Values(0, 1, 2)] int kind)
        {
            const int Steps = 40, Rows = 12;
            var script = new Script(7, Steps, Rows, false, false, false, kind);
            for (var s = 0; s < Steps; s++)
            {
                script.Steps[s].Clear();
                for (var r = 0; r < Rows; r++)
                    if (s == 0) script.Steps[s].Add(new Act { Row = r, Ask = global::Tl.RequestOp.Start, Timeline = 4, At = r });
                    else if (s > 6 && (s + r) % 5 < 2) script.Steps[s].Add(new Act { Row = r, Ask = global::Tl.RequestOp.Seek, Timeline = 4, At = 3 + r % 4 });
            }
            using var game = new Game(script, s_first, s_second, Steps, 0, true);
            var start = game.Buffer.Latest;
            var seen = new List<List<string>> { game.Look() };
            for (var s = 0; s < Steps; s++)
            {
                game.Play(s);
                seen.Add(game.Look());
            }
            for (var tick = Steps - 1; tick > 0; tick--)
            {
                Assert.IsTrue(game.Buffer.Back(game.Entities));
                Assert.IsNull(Differs(game.Look(), seen[tick]), "tick " + tick);
            }
            for (var tick = 1; tick < Steps; tick++)
            {
                Assert.IsTrue(game.Buffer.GoTo(game.Entities, start + tick));
                Assert.IsNull(Differs(game.Look(), seen[tick]), "tick " + tick);
                game.Buffer.Return(game.Entities);
            }
            game.Buffer.Rewind(game.Entities, start + 10);
            game.SaveAndLoad();
            for (var s = 10; s < Steps; s++)
            {
                game.Play(s);
                Assert.IsNull(Differs(game.Look(), seen[s + 1]), "again " + s);
            }
        }

        [Test]
        public void AThousandTicksComeBack([Values(false, true)] bool lives)
        {
            Journey(lives ? 91u : 90u, 1300, 24, 1000, 0, lives, false, true, 1, 1000);
        }

        [Test]
        public void AByteLimitDropsTheOldestTicksFirst()
        {
            for (var seed = 0; seed < Seeds(3); seed++) Journey((uint)(9000 + seed), 200, 24, 1000, 700_000, true, false, true, 20, 200);
        }
    }
}
