using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tl.Unity;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;

namespace KindPure
{
    [TestFixture]
    public class RewindUseTests
    {
        [global::Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static byte[] s_library;

        [OneTimeSetUp]
        public void Bake() => s_library = PureControls.Library(false);

        sealed class Host : IDisposable
        {
            public readonly PureWorld Game;
            public readonly EntityManager Entities;
            readonly ComponentSystemGroup _fixed;

            public Host(int rows)
            {
                Game = new PureWorld(rows, s_library);
                Entities = Game.Entities;
                var world = Game.World;
                _fixed = world.CreateSystemManaged<FixedStepSimulationSystemGroup>();
                _fixed.RateManager = null;
                var outer = world.CreateSystemManaged<global::Tl.TlSimulationGroup>();
                var inner = world.CreateSystemManaged<TimelineSimulationGroup>();
                _fixed.AddSystemToUpdateList(world.CreateSystem<TlRewindSystem>());
                _fixed.AddSystemToUpdateList(world.CreateSystemManaged<BeginFixedStepSimulationEntityCommandBufferSystem>());
                _fixed.AddSystemToUpdateList(outer);
                _fixed.AddSystemToUpdateList(world.CreateSystemManaged<EndFixedStepSimulationEntityCommandBufferSystem>());
                _fixed.AddSystemToUpdateList(world.CreateSystem<TlRewindRecordSystem>());
                outer.AddSystemToUpdateList(inner);
                inner.AddSystemToUpdateList(world.CreateSystem<TimelineRequestSystem>());
                inner.AddSystemToUpdateList(world.CreateSystem<TimelineAdvanceSystem>());
                inner.AddSystemToUpdateList(Game.TickHandle);
                inner.AddSystemToUpdateList(Game.MovementHandle);
                _fixed.SortSystems();
                outer.SortSystems();
                inner.SortSystems();
                for (var r = 0; r < rows; r++) Game.Start(r, (ushort)(1 + r % 5), 0);
            }

            public ulong Tick()
            {
                _fixed.Update();
                return Game.Hash();
            }

            public void Ask(TlRewindRequest request)
            {
                using var asked = Entities.CreateEntityQuery(typeof(TlRewindRequest));
                asked.GetSingletonBuffer<TlRewindRequest>().Add(request);
            }

            public TlRewindBuffer Buffer
            {
                get
                {
                    using var open = Entities.CreateEntityQuery(typeof(TlRewindBuffer));
                    return open.IsEmptyIgnoreFilter ? default : open.GetSingleton<TlRewindBuffer>();
                }
            }

            public void Dispose() => Game.Dispose();
        }

        static ulong[] Straight(int rows, int ticks)
        {
            using var host = new Host(rows);
            var hashes = new ulong[ticks + 1];
            hashes[0] = host.Game.Hash();
            for (var t = 1; t <= ticks; t++) hashes[t] = host.Tick();
            Assert.IsFalse(host.Buffer.IsCreated);
            return hashes;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ForwardSaturatesAtThePresent(bool queued)
        {
            const int rows = 40;
            var right = Straight(rows, 5);
            using var host = new Host(rows);
            var entity = host.Entities.CreateEntity(typeof(TlRewind), typeof(TlRewindRequest));
            host.Entities.SetComponentData(entity, new TlRewind { Ticks = 50 });
            for (var t = 1; t <= 3; t++) Assert.AreEqual(right[t], host.Tick());
            host.Ask(TlRewindRequest.GoTo(1));
            Assert.AreEqual(right[1], host.Tick());
            if (queued)
            {
                host.Ask(TlRewindRequest.Forward(long.MaxValue));
                Assert.AreEqual(right[4], host.Tick());
                host.Ask(TlRewindRequest.Forward(long.MaxValue));
                Assert.AreEqual(right[5], host.Tick());
            }
            else
            {
                Assert.IsTrue(host.Buffer.Forward(host.Entities, long.MaxValue));
                Assert.AreEqual(3, host.Buffer.Now);
                Assert.AreEqual(right[3], host.Game.Hash());
                Assert.IsFalse(host.Buffer.Forward(host.Entities, long.MaxValue));
            }
        }

        [TestCase(0, false, false)]
        [TestCase(1, false, false)]
        [TestCase(1, true, false)]
        [TestCase(1, false, true)]
        [TestCase(1, true, true)]
        public void NestedReplayKeepsTheOuterStepQuiet(int back, bool innerFails, bool outerFails)
        {
            using var host = new Host(40);
            var entity = host.Entities.CreateEntity(typeof(TlRewind), typeof(TlRewindRequest));
            host.Entities.SetComponentData(entity, new TlRewind { Ticks = 50 });
            var seen = new ulong[6];
            for (var t = 1; t <= 5; t++) seen[t] = host.Tick();
            var buffer = host.Buffer;
            var calls = 0;
            var quiet = true;
            void Inner()
            {
                Assert.IsTrue(buffer.Repeating);
                calls++;
                host.Tick();
                if (innerFails) throw new ApplicationException();
            }
            void Outer()
            {
                quiet &= buffer.Repeating;
                var start = buffer.Latest - back;
                if (innerFails) Assert.Throws<ApplicationException>(() => buffer.Again(host.Entities, start, Inner));
                else Assert.IsTrue(buffer.Again(host.Entities, start, Inner));
                quiet &= buffer.Repeating;
                if (outerFails) throw new OperationCanceledException();
                host.Tick();
            }
            if (outerFails) Assert.Throws<OperationCanceledException>(() => buffer.Again(host.Entities, 3, Outer));
            else Assert.IsTrue(buffer.Again(host.Entities, 3, Outer));
            var end = outerFails ? 3 : 5;
            Assert.AreEqual((outerFails ? 1 : 2) * back, calls);
            Assert.IsFalse(buffer.Repeating);
            Assert.IsFalse(buffer.Looking);
            Assert.AreEqual(end, buffer.Latest);
            Assert.AreEqual(end, buffer.Now);
            Assert.AreEqual(seen[end], host.Game.Hash());
            for (var tick = end - 1; tick > 0; tick--)
            {
                Assert.IsTrue(buffer.GoTo(host.Entities, tick));
                Assert.AreEqual(seen[tick], host.Game.Hash());
            }
            buffer.Return(host.Entities);
            Assert.AreEqual(end, buffer.Now);
            Assert.IsFalse(buffer.Looking);
            Assert.AreEqual(seen[end], host.Game.Hash());
            Assert.IsTrue(quiet);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void AgainRequiresOneForwardRecordAndThePresent(int mode)
        {
            using var host = new Host(40);
            var entity = host.Entities.CreateEntity(typeof(TlRewind), typeof(TlRewindRequest));
            host.Entities.SetComponentData(entity, new TlRewind { Ticks = 50 });
            ulong right = 0;
            for (var t = 0; t < 4; t++) right = host.Tick();
            var buffer = host.Buffer;
            Assert.AreEqual(4, buffer.Latest);
            var calls = 0;
            void Step()
            {
                Assert.IsTrue(buffer.Repeating);
                calls++;
                if (mode == 1) return;
                if (mode == 4) throw new ApplicationException("step failed");
                host.Tick();
                if (mode == 2) host.Tick();
                if (mode == 3) Assert.IsTrue(buffer.GoTo(host.Entities, 2));
                if (mode == 0) Assert.IsTrue(buffer.GoTo(host.Entities, buffer.Latest));
            }
            if (mode == 0)
            {
                Assert.IsTrue(buffer.Again(host.Entities, 3, Step));
                Assert.AreEqual(right, host.Game.Hash());
            }
            else if (mode == 4) Assert.Throws<ApplicationException>(() => buffer.Again(host.Entities, 3, Step));
            else Assert.Throws<InvalidOperationException>(() => buffer.Again(host.Entities, 3, Step));
            Assert.AreEqual(1, calls);
            Assert.IsFalse(buffer.Repeating);
            Assert.AreEqual(mode == 1 || mode == 4 ? 3L : mode == 2 ? 5L : 4L, buffer.Latest);
            Assert.AreEqual(mode == 3, buffer.Looking);
            Assert.AreEqual(mode == 3 ? 2L : buffer.Latest, buffer.Now);
            if (buffer.Looking) buffer.Return(host.Entities);
            Assert.AreEqual(buffer.Latest, buffer.Now);
            Assert.IsFalse(buffer.Looking);
        }

        [Test]
        public void AGameThatNeverAsksForABufferGetsNone()
        {
            var right = Straight(40, 30);
            using var plain = new PureWorld(40, s_library);
            for (var r = 0; r < 40; r++) plain.Start(r, (ushort)(1 + r % 5), 0);
            for (var t = 1; t <= 30; t++)
            {
                plain.Step(true);
                Assert.AreEqual(right[t], plain.Hash(), "tick " + t);
            }
        }

        [Test]
        public void ARequestGoesBackAndTheGameStandsStillUntilItPlaysOn()
        {
            const int rows = 40;
            var right = Straight(rows, 80);
            using var host = new Host(rows);
            var entity = host.Entities.CreateEntity(typeof(TlRewind), typeof(TlRewindRequest));
            host.Entities.SetComponentData(entity, new TlRewind { Ticks = 50 });
            for (var t = 1; t <= 60; t++) Assert.AreEqual(right[t], host.Tick(), "tick " + t);
            Assert.AreEqual(60, host.Buffer.Now);
            Assert.AreEqual(10, host.Buffer.Oldest);

            host.Ask(TlRewindRequest.GoTo(20));
            for (var i = 0; i < 4; i++) Assert.AreEqual(right[20], host.Tick());
            Assert.IsTrue(host.Buffer.Looking);
            for (var t = 19; t >= 10; t--)
            {
                host.Ask(TlRewindRequest.Back());
                Assert.AreEqual(right[t], host.Tick(), "one back to " + t);
            }
            host.Ask(TlRewindRequest.Back());
            Assert.AreEqual(right[10], host.Tick());
            host.Ask(TlRewindRequest.Forward(5));
            Assert.AreEqual(right[15], host.Tick());
            host.Ask(TlRewindRequest.Return());
            Assert.AreEqual(right[61], host.Tick());

            host.Ask(TlRewindRequest.Rewind(21));
            for (var t = 22; t <= 80; t++) Assert.AreEqual(right[t], host.Tick(), "playing on at " + t);
            host.Ask(TlRewindRequest.GoTo(40));
            Assert.AreEqual(right[40], host.Tick());
            host.Ask(TlRewindRequest.Resume());
            Assert.AreEqual(right[41], host.Tick());
            Assert.AreEqual(41, host.Buffer.Latest);
        }

        [Test]
        public void TakingTheSwitchAwayClosesTheBuffer()
        {
            const int rows = 20;
            var right = Straight(rows, 40);
            using var host = new Host(rows);
            var entity = host.Entities.CreateEntity(typeof(TlRewind));
            host.Entities.SetComponentData(entity, new TlRewind { Ticks = 50 });
            for (var t = 1; t <= 20; t++) host.Tick();
            host.Ask(TlRewindRequest.GoTo(5));
            Assert.AreEqual(right[5], host.Tick());
            host.Entities.RemoveComponent<TlRewind>(entity);
            for (var t = 21; t <= 40; t++) Assert.AreEqual(right[t], host.Tick(), "tick " + t);
            Assert.IsFalse(host.Buffer.IsCreated);
            Assert.IsFalse(host.Entities.HasComponent<TlKeepHandovers>(entity));
        }

        [Test]
        public void TheHandoverSwitchAGameSetItselfStaysOn()
        {
            using var host = new Host(1);
            var entity = host.Entities.CreateEntity(typeof(TlRewind), typeof(TlKeepHandovers));
            host.Entities.SetComponentData(entity, new TlRewind { Ticks = 5 });
            host.Tick();
            Assert.IsTrue(host.Buffer.IsCreated);
            host.Entities.RemoveComponent<TlRewind>(entity);
            host.Tick();
            Assert.IsTrue(host.Entities.HasComponent<TlKeepHandovers>(entity));
        }

        [Test]
        public void AHitWaitingForTheNextTickStaysInThePresent()
        {
            using var host = new Host(1);
            var entity = host.Entities.CreateEntity(typeof(TlRewind));
            host.Entities.SetComponentData(entity, new TlRewind { Ticks = 50 });
            for (var t = 1; t <= 20; t++) host.Tick();
            var row = host.Game.Rows[0];
            int Health() => host.Entities.GetComponentData<Vitals_HealthData>(row).Value.Value;
            using var plain = new Host(1);
            for (var t = 1; t <= 21; t++) plain.Tick();
            var unhurt = plain.Entities.GetComponentData<Vitals_HealthData>(plain.Game.Rows[0]).Value.Value;

            host.Game.Damage(0, 7);
            host.Ask(TlRewindRequest.GoTo(8));
            host.Tick();
            host.Ask(TlRewindRequest.Return());
            host.Tick();
            Assert.AreEqual(unhurt - 7, Health());

            host.Ask(TlRewindRequest.Rewind(20));
            host.Game.Damage(0, 7);
            host.Tick();
            Assert.AreEqual(unhurt, Health());
        }

        [Test]
        public void EditsInThePresentStayAndEditsInThePastDoNot()
        {
            using var host = new Host(3);
            var buffer = TlRewindBuffer.Create(host.Entities, 100).Keep<RewindPlace>();
            var row = host.Game.Rows[1];
            float At() => host.Entities.GetComponentData<RewindPlace>(row).X;
            void Put(float x) => host.Entities.SetComponentData(row, new RewindPlace { X = x });
            host.Entities.AddComponentData(row, new RewindPlace { X = 1 });
            for (var t = 1; t <= 10; t++) host.Tick();
            Put(2);
            for (var t = 11; t <= 20; t++) host.Tick();
            Put(3);
            Assert.IsTrue(buffer.GoTo(host.Entities, 15));
            Assert.AreEqual(2, At());
            Put(9);
            Assert.IsTrue(buffer.GoTo(host.Entities, 14));
            Assert.AreEqual(2, At());
            Put(9);
            Assert.IsTrue(buffer.GoTo(host.Entities, 5));
            Assert.AreEqual(1, At());
            Put(9);
            buffer.Return(host.Entities);
            Assert.AreEqual(3, At());
            Assert.IsTrue(buffer.GoTo(host.Entities, 15));
            Put(4);
            buffer.Resume(host.Entities);
            Assert.AreEqual(4, At());
            host.Tick();
            Assert.IsTrue(buffer.GoTo(host.Entities, 15));
            Assert.AreEqual(4, At());
            Assert.IsTrue(buffer.GoTo(host.Entities, 14));
            Assert.AreEqual(2, At());
        }

        [Test]
        public void AnOldValueCanBeReadWithoutGoingBack()
        {
            using var host = new Host(3);
            var buffer = TlRewindBuffer.Create(host.Entities, 100);
            var row = host.Game.Rows[1];
            var seen = new List<float> { host.Entities.GetComponentData<Movement_MotionData>(row).Value.X };
            for (var t = 1; t <= 40; t++)
            {
                host.Tick();
                seen.Add(host.Entities.GetComponentData<Movement_MotionData>(row).Value.X);
            }
            for (var t = 0; t <= 40; t++)
            {
                Assert.IsTrue(buffer.TryRead<Movement_MotionData>(row, t, out var motion));
                Assert.AreEqual(seen[t], motion.Value.X, "tick " + t);
            }
            Assert.IsFalse(buffer.TryRead<Movement_MotionData>(row, 41, out _));
            Assert.IsFalse(buffer.TryRead<Movement_MotionData>(Entity.Null, 5, out _));
            Assert.IsFalse(buffer.TryRead<RewindShield>(row, 5, out _));
        }

        [Test]
        public void ListsThatGrowShrinkAndChangeComeBackAtEveryTick([Range(1, 8)] int seed)
        {
            const int Ticks = 200;
            var random = new Random(seed);
            using var host = new Host(1);
            var rows = new Entity[new[] { 1, 3, 40, 150 }[seed % 4]];
            for (var i = 0; i < rows.Length; i++) rows[i] = host.Entities.CreateEntity(typeof(RewindTrail));
            var buffer = TlRewindBuffer.Create(host.Entities, 1000).Keep<RewindTrail>();
            string Look()
            {
                var said = new System.Text.StringBuilder();
                foreach (var row in rows)
                {
                    if (host.Entities.HasBuffer<RewindTrail>(row))
                        foreach (var item in host.Entities.GetBuffer<RewindTrail>(row, true)) said.Append(item.A).Append('/').Append(item.B).Append(' ');
                    else said.Append("none");
                    said.Append('|');
                }
                return said.ToString();
            }
            RewindTrail Some() => new RewindTrail { A = random.Next(3), B = (short)random.Next(3) };
            void Edit(Entity row)
            {
                if (!host.Entities.HasBuffer<RewindTrail>(row))
                {
                    host.Entities.AddBuffer<RewindTrail>(row).Add(Some());
                    return;
                }
                var trail = host.Entities.GetBuffer<RewindTrail>(row);
                var what = random.Next(20);
                if (what == 0) host.Entities.RemoveComponent<RewindTrail>(row);
                else if (what == 1) trail.Clear();
                else if (what < 5 && trail.Length != 0) trail[random.Next(trail.Length)] = Some();
                else if (what < 8 && trail.Length != 0) trail.RemoveAt(random.Next(2) == 0 ? 0 : trail.Length - 1);
                else if (what == 8) for (var i = random.Next(40); i > 0; i--) trail.Add(Some());
                else trail.Add(Some());
            }
            var seen = new List<string>();
            void Play()
            {
                while (seen.Count < Ticks)
                {
                    foreach (var row in rows) if (random.Next(3) != 0) Edit(row);
                    host.Tick();
                    seen.Add(Look());
                }
            }
            Play();
            for (var round = 0; round < 3; round++)
            {
                for (var tick = Ticks; tick > 0; tick--)
                {
                    Assert.IsTrue(buffer.GoTo(host.Entities, tick));
                    Assert.AreEqual(seen[tick - 1], Look(), "back to tick " + tick);
                }
                for (var i = 0; i < 60; i++)
                {
                    var tick = random.Next(1, Ticks + 1);
                    Assert.IsTrue(buffer.GoTo(host.Entities, tick));
                    Assert.AreEqual(seen[tick - 1], Look(), "tick " + tick);
                }
                var from = random.Next(20, Ticks - 20);
                buffer.Rewind(host.Entities, from);
                Assert.AreEqual(seen[from - 1], Look());
                seen.RemoveRange(from, Ticks - from);
                Play();
            }
        }

        [Test]
        public void AListThatOnlyGrowsCostsWhatWasAdded()
        {
            const int Ticks = 1000;
            long Bytes(bool grows)
            {
                using var host = new Host(1);
                var row = host.Entities.CreateEntity(typeof(RewindTrail));
                if (!grows) host.Entities.GetBuffer<RewindTrail>(row).ResizeUninitialized(Ticks);
                var buffer = TlRewindBuffer.Create(host.Entities, 2 * Ticks).Keep<RewindTrail>();
                for (var t = 0; t < Ticks; t++)
                {
                    if (grows) host.Entities.GetBuffer<RewindTrail>(row).Add(new RewindTrail { A = t });
                    host.Tick();
                }
                var bytes = buffer.NativeBytes;
                for (var length = Ticks; grows && length > 0; length -= 100)
                {
                    Assert.IsTrue(buffer.GoTo(host.Entities, length));
                    Assert.AreEqual(length, host.Entities.GetBuffer<RewindTrail>(row, true).Length);
                }
                return bytes;
            }
            Assert.Less(Bytes(true) - Bytes(false), 200 * Ticks);
        }

        static unsafe void Scribble(byte* bytes, int size, Random random)
        {
            for (var i = random.Next(6) == 0 ? size : random.Next(1, 4); i > 0; i--) bytes[random.Next(size)] = (byte)random.Next(4);
        }

        static unsafe void Mix(ref ulong hash, byte* bytes, long size)
        {
            for (var i = 0L; i < size; i++) hash = (hash ^ bytes[i]) * 1099511628211;
            hash = (hash ^ (ulong)size) * 1099511628211;
        }

        abstract class Kept
        {
            public abstract void Keep(TlRewindBuffer buffer, EntityManager entities, Entity row);
            public abstract void Edit(EntityManager entities, Entity row, Random random);
            public abstract void Look(EntityManager entities, Entity row, ref ulong hash);
        }

        sealed unsafe class KeptValue<T> : Kept where T : unmanaged, IComponentData
        {
            public override void Keep(TlRewindBuffer buffer, EntityManager entities, Entity row)
            {
                if (row == Entity.Null) buffer.Keep<T>();
                else entities.AddComponent<T>(row);
            }

            public override void Edit(EntityManager entities, Entity row, Random random)
            {
                var value = entities.GetComponentData<T>(row);
                Scribble((byte*)&value, sizeof(T), random);
                entities.SetComponentData(row, value);
            }

            public override void Look(EntityManager entities, Entity row, ref ulong hash)
            {
                var value = entities.GetComponentData<T>(row);
                Mix(ref hash, (byte*)&value, sizeof(T));
            }
        }

        sealed unsafe class KeptList<T> : Kept where T : unmanaged, IBufferElementData
        {
            public override void Keep(TlRewindBuffer buffer, EntityManager entities, Entity row)
            {
                if (row == Entity.Null) buffer.Keep<T>();
                else entities.AddBuffer<T>(row);
            }

            public override void Edit(EntityManager entities, Entity row, Random random)
            {
                var list = entities.GetBuffer<T>(row);
                var what = random.Next(12);
                if (what == 0) list.Clear();
                else if (what == 1) for (var i = random.Next(200); i > 0; i--) list.Add(default);
                else if (what < 4) list.Add(default);
                else if (what == 4 && list.Length != 0) list.RemoveAt(random.Next(list.Length));
                else if (what == 5) list.Insert(random.Next(list.Length + 1), default);
                if (list.Length != 0) Scribble((byte*)list.GetUnsafePtr() + (long)random.Next(list.Length) * sizeof(T), sizeof(T), random);
            }

            public override void Look(EntityManager entities, Entity row, ref ulong hash)
            {
                var list = entities.GetBuffer<T>(row, true);
                Mix(ref hash, (byte*)list.GetUnsafeReadOnlyPtr(), (long)list.Length * sizeof(T));
            }
        }

        [Test]
        public void ValuesOfEverySizeComeBackAtEveryTick([Range(1, 6)] int seed, [Values(false, true)] bool inTurns)
        {
            const int Ticks = 120;
            var random = new Random(seed);
            using var host = new Host(1);
            var kept = new Kept[]
            {
                new KeptValue<Rewind1>(), new KeptValue<Rewind3>(), new KeptValue<Rewind6>(), new KeptValue<Rewind20>(), new KeptValue<Rewind65>(), new KeptValue<Rewind68>(), new KeptValue<Rewind130>(),
                new KeptValue<Rewind256>(), new KeptValue<Rewind300>(), new KeptValue<Rewind1030>(),
                new KeptList<RewindItem1>(), new KeptList<RewindItem3>(), new KeptList<RewindItem6>(), new KeptList<RewindItem40>(), new KeptList<RewindItem65>(), new KeptList<RewindItem130>(),
            };
            var rows = new Entity[new[] { 2, 7, 60, 33 }[seed % 4]];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = host.Entities.CreateEntity();
                foreach (var part in kept) part.Keep(default, host.Entities, rows[i]);
            }
            var buffer = TlRewindBuffer.Create(host.Entities, 1000);
            foreach (var part in kept) part.Keep(buffer, host.Entities, Entity.Null);
            ulong[] Look()
            {
                var hashes = new ulong[kept.Length];
                for (var k = 0; k < kept.Length; k++)
                    foreach (var row in rows) kept[k].Look(host.Entities, row, ref hashes[k]);
                return hashes;
            }
            var seen = new List<ulong[]>();
            void Play()
            {
                while (seen.Count < Ticks)
                {
                    foreach (var row in rows)
                    {
                        if (inTurns) kept[seen.Count * kept.Length / Ticks].Edit(host.Entities, row, random);
                        else if (random.Next(3) == 0) kept[random.Next(kept.Length)].Edit(host.Entities, row, random);
                        else if (random.Next(5) == 0) kept[random.Next(3)].Edit(host.Entities, row, random);
                        if (seed % 2 == 0 && random.Next(40) == 0)
                        {
                            if (host.Entities.HasComponent<RewindTeam>(row)) host.Entities.RemoveComponent<RewindTeam>(row);
                            else host.Entities.AddComponent<RewindTeam>(row);
                        }
                    }
                    host.Tick();
                    seen.Add(Look());
                }
            }
            var frame = host.Game.World.CreateSystem<RewindFrameSystem>();
            Play();
            for (var round = 0; round < 3; round++)
            {
                for (var tick = Ticks; tick > 0; tick--)
                {
                    if (round != 0) frame.Update(host.Game.World.Unmanaged);
                    Assert.IsTrue(buffer.GoTo(host.Entities, tick));
                    Assert.AreEqual(seen[tick - 1], Look(), "back to tick " + tick);
                }
                for (var i = 0; i < 40; i++)
                {
                    var tick = random.Next(1, Ticks + 1);
                    if (round != 0) frame.Update(host.Game.World.Unmanaged);
                    if (random.Next(4) == 0) buffer.Return(host.Entities);
                    Assert.IsTrue(buffer.GoTo(host.Entities, tick));
                    Assert.AreEqual(seen[tick - 1], Look(), "tick " + tick);
                }
                var from = random.Next(20, Ticks - 20);
                buffer.Rewind(host.Entities, from);
                Assert.AreEqual(seen[from - 1], Look(), "played on from tick " + from);
                seen.RemoveRange(from, Ticks - from);
                Play();
            }
        }

        [Test]
        public unsafe void AListOfMillionsComesBack()
        {
            const int Length = 3_000_000;
            using var host = new Host(1);
            var row = host.Entities.CreateEntity(typeof(RewindItem1));
            var buffer = TlRewindBuffer.Create(host.Entities, 100).Keep<RewindItem1>();
            var list = host.Entities.GetBuffer<RewindItem1>(row);
            list.ResizeUninitialized(Length);
            UnsafeUtility.MemClear(list.GetUnsafePtr(), Length);
            host.Tick();
            for (byte t = 1; t <= 6; t++)
            {
                list = host.Entities.GetBuffer<RewindItem1>(row);
                if (t != 3) list[t] = new RewindItem1 { V = t };
                if (t != 2) list[Length - t] = new RewindItem1 { V = t };
                host.Tick();
            }
            for (var t = 6; t >= 0; t--)
            {
                Assert.IsTrue(buffer.GoTo(host.Entities, t + 1));
                list = host.Entities.GetBuffer<RewindItem1>(row, true);
                Assert.AreEqual(Length, list.Length);
                for (var i = 1; i <= 6; i++)
                {
                    Assert.AreEqual(i <= t && i != 3 ? i : 0, list[i].V, "front " + i + " at " + t);
                    Assert.AreEqual(i <= t && i != 2 ? i : 0, list[Length - i].V, "back " + i + " at " + t);
                }
            }
        }

        [Test]
        public unsafe void AnItemAddedToAListOfMillionsCostsLittle()
        {
            const int Length = 3_000_000, Ticks = 20;
            using var host = new Host(1);
            var row = host.Entities.CreateEntity(typeof(RewindItem1));
            var buffer = TlRewindBuffer.Create(host.Entities, 100).Keep<RewindItem1>();
            var list = host.Entities.GetBuffer<RewindItem1>(row);
            list.ResizeUninitialized(Length);
            UnsafeUtility.MemClear(list.GetUnsafePtr(), Length);
            host.Tick();
            var before = buffer.NativeBytes;
            for (var t = 0; t < Ticks; t++)
            {
                host.Entities.GetBuffer<RewindItem1>(row).Add(default);
                host.Tick();
            }
            Assert.Less(buffer.NativeBytes - before, 1_500_000);
            for (var t = Ticks; t >= 0; t--)
            {
                Assert.IsTrue(buffer.GoTo(host.Entities, t + 1));
                Assert.AreEqual(Length + t, host.Entities.GetBuffer<RewindItem1>(row, true).Length);
            }
        }

        [Test]
        public unsafe void AFieldThatChangesCostsItselfAndNotItsWholeComponent()
        {
            const int Ticks = 1000, Rows = 100;
            using var host = new Host(1);
            var rows = new Entity[Rows];
            for (var i = 0; i < Rows; i++) rows[i] = host.Entities.CreateEntity(typeof(Rewind256));
            var buffer = TlRewindBuffer.Create(host.Entities, 2 * Ticks).Keep<Rewind256>();
            host.Tick();
            var before = buffer.NativeBytes;
            for (var t = 1; t <= Ticks; t++)
            {
                foreach (var row in rows)
                {
                    var value = host.Entities.GetComponentData<Rewind256>(row);
                    value.V[7] = t;
                    host.Entities.SetComponentData(row, value);
                }
                host.Tick();
            }
            Assert.Less(buffer.NativeBytes - before, 32L * Ticks * Rows);
        }

        [Test]
        public void ADestroyedGroupComesBackWhole()
        {
            using var host = new Host(4);
            var buffer = TlRewindBuffer.Create(host.Entities, 100);
            for (var t = 1; t <= 5; t++) host.Tick();
            var root = host.Game.Rows[2];
            var sword = host.Entities.CreateEntity(typeof(RewindPlace));
            var group = host.Entities.AddBuffer<LinkedEntityGroup>(root);
            group.Add(root);
            group.Add(sword);
            host.Tick();
            var before = host.Game.Hash();
            using (var commands = new EntityCommandBuffer(Allocator.Temp))
            {
                commands.TlDestroy(root);
                commands.Playback(host.Entities);
            }
            host.Tick();
            using var seen = host.Entities.CreateEntityQuery(typeof(RewindPlace));
            Assert.AreEqual(0, seen.CalculateEntityCount());
            Assert.IsFalse(host.Entities.IsEnabled(root));
            Assert.IsTrue(buffer.GoTo(host.Entities, 6));
            Assert.IsTrue(host.Entities.IsEnabled(root));
            Assert.AreEqual(1, seen.CalculateEntityCount());
            Assert.AreEqual(before, host.Game.Hash());
            buffer.Return(host.Entities);
            Assert.IsFalse(host.Entities.IsEnabled(root));
            Assert.AreEqual(0, seen.CalculateEntityCount());
            for (var t = 0; t < 101; t++) host.Entities.CompleteAllTrackedJobs();
            for (var t = 8; t <= 110; t++) Step(host);
            Assert.IsFalse(host.Entities.Exists(root));
            Assert.IsFalse(host.Entities.Exists(sword));
        }

        static void Step(Host host)
        {
            host.Game.TickHandle.Update(host.Game.World.Unmanaged);
            host.Game.MovementHandle.Update(host.Game.World.Unmanaged);
            host.Game.World.GetExistingSystem<TlRewindRecordSystem>().Update(host.Game.World.Unmanaged);
        }

        [Test]
        public void ThePlainDestroyIsCountedAsMissing()
        {
            using var host = new Host(4);
            var buffer = TlRewindBuffer.Create(host.Entities, 100);
            for (var t = 1; t <= 5; t++) host.Tick();
            host.Entities.DestroyEntity(host.Game.Rows[3]);
            Step(host);
            var later = host.Game.Spawn(PureRows.Eager);
            Step(host);
            Assert.IsTrue(buffer.GoTo(host.Entities, 5));
            Assert.AreEqual(1, buffer.Missing);
            Assert.IsFalse(host.Entities.IsEnabled(later));
            Assert.IsTrue(buffer.GoTo(host.Entities, 7));
            Assert.IsTrue(host.Entities.IsEnabled(later));
            Assert.IsTrue(buffer.GoTo(host.Entities, 6));
            Assert.AreEqual(0, buffer.Missing);
        }

        [Test]
        public void TheSpeedTestEndsWhereItStarted()
        {
            var line = RewindShapeBench.Cell(PureShapeBench.Library(PureShapeBench.LiveTracks), 1000, 4, 20, 2, 600);
            TestContext.WriteLine(line);
            System.Console.WriteLine(line);
            StringAssert.Contains("same=True", line);
            StringAssert.Contains("exact=True", line);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ALibraryPublishedWhileLookingComesBackToThePresentFirst(bool sameLibrary)
        {
            const int rows = 20;
            using var other = TlLibrary.FromBytes(sameLibrary ? s_library : PureControls.Library(true));
            using var straightOther = TlLibrary.FromBytes(sameLibrary ? s_library : PureControls.Library(true));
            using var straight = new Host(rows);
            for (var t = 1; t <= 20; t++) straight.Tick();
            Publish(straight, straightOther);
            using var host = new Host(rows);
            var entity = host.Entities.CreateEntity(typeof(TlRewind));
            host.Entities.SetComponentData(entity, new TlRewind { Ticks = 50 });
            for (var t = 1; t <= 20; t++) host.Tick();
            host.Ask(TlRewindRequest.GoTo(6));
            host.Tick();
            Assert.IsTrue(host.Buffer.Looking);
            Publish(host, other);
            Assert.IsFalse(host.Buffer.Looking);
            Assert.AreEqual(straight.Game.Hash(), host.Game.Hash());
            for (var t = 0; t < 30; t++) Assert.AreEqual(straight.Tick(), host.Tick(), "tick " + t);
            var seen = host.Game.Hash();
            host.Ask(TlRewindRequest.Back(3));
            host.Tick();
            Assert.IsTrue(host.Buffer.Looking);
            host.Ask(TlRewindRequest.Return());
            host.Ask(TlRewindRequest.GoTo(host.Buffer.Latest));
            Assert.AreEqual(straight.Tick(), host.Tick());
            Assert.AreNotEqual(seen, host.Game.Hash());
        }

        static void Publish(Host host, TlLibrary library)
        {
            using var libraries = host.Entities.CreateEntityQuery(typeof(TimelineLibrary));
            library.Publish(host.Entities, libraries.GetSingletonEntity());
        }

        [TestCase(300)]
        [TestCase(500)]
        public unsafe void AParameterTableReplacedWhileLookingIsNeverReadAgain(int count)
        {
            foreach (var resumes in new[] { false, true })
            {
                using var host = new Host(1);
                var old = new global::Tl.ParamTable(3, 2, 300);
                using var next = new global::Tl.ParamTable(3, 2, count);
                using var libraries = host.Entities.CreateEntityQuery(typeof(TimelineLibrary));
                var kinds = libraries.GetSingleton<TimelineLibrary>().Kinds;
                var holder = host.Entities.CreateEntity(typeof(TimelineParams));
                host.Entities.SetComponentData(holder, TimelineParams.For(kinds, old.Rows));
                var buffer = TlRewindBuffer.Create(host.Entities, 100);
                for (var t = 1; t <= 20; t++)
                {
                    old.ValuesOf(t)[0] = t;
                    host.Tick();
                }
                Assert.IsTrue(buffer.GoTo(host.Entities, 8));
                host.Entities.SetComponentData(holder, TimelineParams.For(kinds, next.Rows));
                old.Dispose();
                if (count != 300)
                {
                    Assert.Throws<InvalidOperationException>(() => buffer.Return(host.Entities));
                    Assert.IsFalse(buffer.GoTo(host.Entities, 6));
                    Assert.IsTrue(buffer.Looking);
                }
                if (resumes || count != 300) buffer.Resume(host.Entities);
                else
                {
                    buffer.Return(host.Entities);
                    for (var t = 1; t <= 20; t++) Assert.AreEqual(t, next.ValuesOf(t)[0]);
                }
                Assert.IsFalse(buffer.Looking);
                for (var t = 0; t < 10; t++)
                {
                    next.ValuesOf(5)[1] = 100 + t;
                    host.Tick();
                }
                Assert.IsTrue(buffer.GoTo(host.Entities, buffer.Latest - 2));
                Assert.AreEqual(107, next.ValuesOf(5)[1]);
                buffer.Return(host.Entities);
                Assert.AreEqual(109, next.ValuesOf(5)[1]);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AWorldThatGoesAwayTakesItsBufferWithIt(bool looks)
        {
            for (var n = 0; n < 5; n++)
            {
                using var host = new Host(10);
                var entity = host.Entities.CreateEntity(typeof(TlRewind));
                host.Entities.SetComponentData(entity, new TlRewind { Ticks = 50 });
                for (var t = 1; t <= 12; t++) host.Tick();
                if (!looks) continue;
                host.Ask(TlRewindRequest.GoTo(4));
                host.Tick();
                Assert.IsTrue(host.Buffer.Looking);
            }
        }

        [Test]
        public void TicksPlayedInThePastAreUndoneByAReturn()
        {
            using var host = new Host(20);
            var buffer = TlRewindBuffer.Create(host.Entities, 100);
            for (var t = 1; t <= 15; t++) host.Tick();
            var present = host.Game.Hash();
            Assert.IsTrue(buffer.GoTo(host.Entities, 14));
            for (var n = 0; n < 6; n++) host.Game.Step(true);
            host.Entities.CompleteAllTrackedJobs();
            buffer.Return(host.Entities);
            Assert.AreEqual(present, host.Game.Hash());
        }

        [Test]
        public unsafe void TheParameterTableGoesBackToo()
        {
            using var host = new Host(1);
            using var table = new global::Tl.ParamTable(3, 2, 300);
            var layout = table.AddLayout(new ushort[] { 0, 2 });
            using var libraries = host.Entities.CreateEntityQuery(typeof(TimelineLibrary));
            var holder = host.Entities.CreateEntity(typeof(TimelineParams));
            host.Entities.SetComponentData(holder, TimelineParams.For(libraries.GetSingleton<TimelineLibrary>().Kinds, table.Rows));
            var buffer = TlRewindBuffer.Create(host.Entities, 100);
            var random = new Random(5);
            var seen = new List<int[]>();

            int[] Look()
            {
                var rows = new int[300 * 3 + 6];
                var header = table.Rows.Header;
                for (var i = 0; i < 300; i++) (rows[i * 3], rows[i * 3 + 1], rows[i * 3 + 2]) = (header->Layouts[i], header->Values[i * 2], header->Values[i * 2 + 1]);
                for (var i = 0; i < 5; i++) rows[900 + i] = header->Words[i].GetHashCode();
                rows[905] = header->Bound;
                return rows;
            }

            seen.Add(Look());
            for (var t = 1; t <= 60; t++)
            {
                for (var n = random.Next(t % 9 == 0 ? 200 : 4); n > 0; n--)
                {
                    var row = random.Next(300);
                    if (random.Next(3) == 0) table.SetLayout(row, random.Next(2) == 0 ? layout : 0);
                    else table.ValuesOf(row)[random.Next(2)] = random.Next(5);
                }
                host.Tick();
                seen.Add(Look());
            }
            for (var n = 0; n < 60; n++)
            {
                var tick = random.Next(61);
                Assert.IsTrue(buffer.GoTo(host.Entities, tick));
                CollectionAssert.AreEqual(seen[tick], Look(), "tick " + tick);
            }
            buffer.Return(host.Entities);
            CollectionAssert.AreEqual(seen[60], Look());
            buffer.Rewind(host.Entities, 30);
            CollectionAssert.AreEqual(seen[30], Look());
            table.ValuesOf(7)[0] = 77;
            host.Tick();
            Assert.IsTrue(buffer.GoTo(host.Entities, 30));
            CollectionAssert.AreEqual(seen[30], Look());
            Assert.IsTrue(buffer.GoTo(host.Entities, 31));
            Assert.AreEqual(77, table.ValuesOf(7)[0]);
        }

        [Test]
        public unsafe void TheBuiltInPickedRouteHandleLeavesTheOrdinaryCapacityUnchanged()
        {
            Assert.AreEqual(264, RewindHandles.Capacity);
            var stride = sizeof(DynamicComponentTypeHandle);
            Assert.Greater(stride, 0);
            Assert.AreEqual(8 * stride, sizeof(HandlesOf8));
            Assert.AreEqual(64 * stride, sizeof(HandlesOf64));
            Assert.AreEqual(265 * stride, sizeof(RewindHandles));
            var handles = default(RewindHandles);
            var start = (byte*)&handles;
            Assert.IsTrue(RewindHandles.At(&handles, 0) == &handles.A.A.A);
            Assert.IsTrue(RewindHandles.At(&handles, 263) == &handles.Tail.H);
            Assert.IsTrue(RewindHandles.At(&handles, 264) == &handles.Picked);
            Assert.AreEqual(263L * stride, (byte*)&handles.Tail.H - start);
            Assert.AreEqual(264L * stride, (byte*)&handles.Picked - start);
            Assert.AreEqual((long)sizeof(RewindHandles), (byte*)(&handles.Picked + 1) - start);
        }

        [Test]
        public void AProjectWhoseKindsOutgrowTheBufferOpensItForTheKindsItsLibraryPlays()
        {
            const int rows = 40;
            var right = Straight(rows, 30);
            using var host = new Host(rows);
            ManyKinds.On = true;
            try
            {
                var learnable = new HashSet<TypeIndex>();
                void Count(Type type)
                {
                    if (type != null) learnable.Add(TypeManager.GetTypeIndex(type));
                }
                var registry = KindRegistry.Discover();
                for (var k = 0; k < registry.Count; k++)
                {
                    Count(registry[k].Entry);
                    Count(registry[k].Active);
                    Count(registry[k].Enabled);
                    foreach (var column in registry[k].Columns) Count(column);
                }
                Assume.That(learnable.Count, Is.GreaterThan(RewindHandles.Capacity));
                var entity = host.Entities.CreateEntity(typeof(TlRewind), typeof(TlRewindRequest));
                host.Entities.SetComponentData(entity, new TlRewind { Ticks = 50 });
                for (var t = 1; t <= 30; t++) Assert.AreEqual(right[t], host.Tick(), "tick " + t);
                Assert.IsTrue(host.Buffer.IsCreated);
                Assert.AreEqual(30, host.Buffer.Now);
                host.Ask(TlRewindRequest.GoTo(12));
                Assert.AreEqual(right[12], host.Tick());
            }
            finally
            {
                ManyKinds.On = false;
            }
        }
    }

    [DisableAutoCreation]
    public partial struct RewindFrameSystem : ISystem
    {
        public void OnUpdate(ref SystemState state) { }
    }

    public struct Rewind1 : IComponentData { public byte V; }
    public unsafe struct Rewind3 : IComponentData { public fixed byte V[3]; }
    public unsafe struct Rewind6 : IComponentData { public fixed short V[3]; }
    public unsafe struct Rewind20 : IComponentData { public fixed int V[5]; }
    public unsafe struct Rewind65 : IComponentData { public fixed byte V[65]; }
    public unsafe struct Rewind68 : IComponentData { public fixed int V[17]; }
    public unsafe struct Rewind130 : IComponentData { public fixed short V[65]; }
    public unsafe struct Rewind256 : IComponentData { public fixed int V[64]; }
    public unsafe struct Rewind300 : IComponentData { public fixed int V[75]; }
    public unsafe struct Rewind1030 : IComponentData { public fixed short V[515]; }
    public struct RewindItem1 : IBufferElementData { public byte V; }
    public unsafe struct RewindItem3 : IBufferElementData { public fixed byte V[3]; }
    public unsafe struct RewindItem6 : IBufferElementData { public fixed short V[3]; }
    public unsafe struct RewindItem40 : IBufferElementData { public fixed int V[10]; }
    public unsafe struct RewindItem65 : IBufferElementData { public fixed byte V[65]; }
    public unsafe struct RewindItem130 : IBufferElementData { public fixed short V[65]; }

    public struct RewindTrail : IBufferElementData
    {
        public int A;
        public short B;
    }

    [UnityEngine.Scripting.Preserve]
    public sealed partial class ManyKinds : IKindModule
    {
        [global::Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
        internal static bool On;

        public void Register(KindRegistry registry)
        {
            if (!On) return;
            var types = new List<Type>();
            foreach (var info in TypeManager.AllTypes)
            {
                if (info.Category != TypeManager.TypeCategory.ComponentData || info.TypeIndex.IsEnableable) continue;
                var type = TypeManager.GetType(info.TypeIndex);
                if (type != null && type.IsValueType) types.Add(type);
            }
            if (types.Count < 4) return;
            registry.Add(new KindDescriptor("KindPure.ManyKinds", types[0], types[1], types[2], 0, 0, "", types.GetRange(3, types.Count - 3).ToArray(), 0));
        }
    }
}
