#if TL_GRAPHICS
using NUnit.Framework;
using Unity.Entities;
using Unity.Rendering;
#if UNITY_EDITOR
using Unity.Entities.Hybrid.Baking;
#endif

namespace Tl.Unity.Visibility.Tests
{
    public class TlVisibilityTests
    {
#if UNITY_EDITOR
        [Test]
        public void VisibleBakingLinksAdditionalRenderEntitiesAndLeavesDisabledMeshesAlone()
        {
            using var world = new World("Visible bake");
            var manager = world.EntityManager;
            var bake = world.CreateSystem<TlVisibilityBakingSystem>();
            var owner = manager.CreateEntity();
            var actor = manager.CreateEntity();
            var primary = manager.CreateEntity(typeof(MaterialMeshInfo));
            var split = manager.CreateEntity(typeof(MaterialMeshInfo));
            var off = manager.CreateEntity(typeof(MaterialMeshInfo));
            manager.SetComponentEnabled<MaterialMeshInfo>(off, false);
            var extra = manager.AddBuffer<AdditionalEntitiesBakingData>(primary);
            extra.Add(new AdditionalEntitiesBakingData { Value = split });
            extra.Add(new AdditionalEntitiesBakingData { Value = off });
            var sources = manager.AddBuffer<TlVisibilitySource>(owner);
            sources.Add(new TlVisibilitySource { Actor = actor, Mesh = primary, Slot = 1, Child = true });
            sources.Add(new TlVisibilitySource { Actor = actor, Mesh = primary, Slot = 1, Child = true });
            bake.Update(world.Unmanaged);
            foreach (var mesh in new[] { primary, split })
            {
                var links = manager.GetBuffer<TlVisibilityLink>(mesh);
                Assert.AreEqual(1, links.Length);
                Assert.AreEqual(actor, links[0].Actor);
                Assert.AreEqual(1, links[0].Slot);
                Assert.AreEqual(2, links[0].Mask);
            }
            Assert.IsFalse(manager.HasBuffer<TlVisibilityLink>(off));
            var order = manager.EntityOrderVersion;
            bake.Update(world.Unmanaged);
            Assert.AreEqual(order, manager.EntityOrderVersion);
            Assert.AreEqual(1, manager.GetBuffer<TlVisibilityLink>(split).Length);
            manager.RemoveComponent<TlVisibilitySource>(owner);
            bake.Update(world.Unmanaged);
            Assert.IsFalse(manager.HasBuffer<TlVisibilityLink>(primary));
            Assert.IsFalse(manager.HasBuffer<TlVisibilityLink>(split));
            Assert.IsFalse(manager.HasComponent<TlVisibilityState>(split));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void VisibleStillHidesAnActorThatRestartsWithoutItsDirector(bool destroy)
        {
            using var world = new World("Visible restart");
            var manager = world.EntityManager;
            var render = world.CreateSystem<TlVisibilitySystem>();
            var director = manager.CreateEntity(typeof(TlTimelineSet));
            var actor = manager.CreateEntity(typeof(VisibleSurfaces));
            manager.AddBuffer<TlTimelineSet>(actor).Add(new TlTimelineSet { Id = 7 });
            manager.AddBuffer<Playback>(actor).Add(new Playback { Timeline = 7 });
            var mesh = manager.CreateEntity(typeof(MaterialMeshInfo));
            manager.AddBuffer<TlVisibilitySource>(director).Add(new TlVisibilitySource { Actor = actor, Mesh = mesh });
            world.CreateSystem<TlVisibilityBakingSystem>().Update(world.Unmanaged);
            Assert.IsFalse(Shown());
            if (destroy) manager.DestroyEntity(director);
            else manager.AddComponent<Disabled>(director);
            Play(global::Tl.PlaybackFlags.Stopping);
            Assert.IsTrue(Shown());
            Play(default);
            Assert.IsFalse(Shown());
            manager.SetComponentData(actor, new VisibleSurfaces { Mask = VisibleSurfaces.Root });
            Assert.IsTrue(Shown());

            void Play(global::Tl.PlaybackFlags flags)
            {
                var slots = manager.GetBuffer<Playback>(actor);
                slots[0] = new Playback { Timeline = 7, Flags = flags };
            }

            bool Shown()
            {
                render.Update(world.Unmanaged);
                manager.CompleteAllTrackedJobs();
                return manager.IsComponentEnabled<MaterialMeshInfo>(mesh);
            }
        }
#endif

        [Test]
        public void VisibleRestoresOnlyItsOwnHidesAcrossRebindAndLostLinks()
        {
            using var world = new World("Visible ownership");
            var manager = world.EntityManager;
            var render = world.CreateSystem<TlVisibilitySystem>();
            var actor = manager.CreateEntity(typeof(VisibleSurfaces));
            manager.AddBuffer<TlTimelineSet>(actor).Add(new TlTimelineSet { Id = 7 });
            manager.AddBuffer<Playback>(actor);
            var external = Mesh();
            var owned = Mesh();
            Step(true, true);
            manager.SetComponentEnabled<MaterialMeshInfo>(external, false);
            Step(false, true);
            manager.GetBuffer<Playback>(actor).Add(new Playback { Timeline = 7 });
            Step(false, false);
            manager.SetComponentData(actor, new VisibleSurfaces { Mask = 1 });
            Step(false, true);
            manager.SetComponentData(actor, new VisibleSurfaces());
            Step(false, false);
            var set = manager.GetBuffer<TlTimelineSet>(actor);
            set[0] = new TlTimelineSet { Id = 8 };
            Step(false, true);
            var slots = manager.GetBuffer<Playback>(actor);
            slots[0] = new Playback { Timeline = 8 };
            Step(false, false);
            manager.RemoveComponent<TlVisibilityLink>(owned);
            Step(false, true);
            manager.AddBuffer<TlVisibilityLink>(owned).Add(new TlVisibilityLink { Actor = actor, Mask = 1 });
            Step(false, false);
            manager.DestroyEntity(actor);
            Step(false, true);
            manager.DestroyEntity(owned);
            render.Update(world.Unmanaged);
            manager.CompleteAllTrackedJobs();
            Assert.IsFalse(manager.IsComponentEnabled<MaterialMeshInfo>(external));

            Entity Mesh()
            {
                var mesh = manager.CreateEntity(typeof(MaterialMeshInfo), typeof(TlVisibilityState));
                manager.AddBuffer<TlVisibilityLink>(mesh).Add(new TlVisibilityLink { Actor = actor, Mask = 1 });
                return mesh;
            }

            void Step(bool gameplay, bool timeline)
            {
                var order = manager.EntityOrderVersion;
                render.Update(world.Unmanaged);
                manager.CompleteAllTrackedJobs();
                Assert.AreEqual(order, manager.EntityOrderVersion);
                Assert.AreEqual(gameplay, manager.IsComponentEnabled<MaterialMeshInfo>(external));
                Assert.AreEqual(timeline, manager.IsComponentEnabled<MaterialMeshInfo>(owned));
            }
        }

        [TestCase(1)]
        [TestCase(4096)]
        public void VisibleMeasuresIdleHiddenAndShownMeshes(int count)
        {
            using var world = new World("Visible timing");
            var manager = world.EntityManager;
            var render = world.CreateSystem<TlVisibilitySystem>();
            var actor = manager.CreateEntity(typeof(VisibleSurfaces));
            manager.AddBuffer<TlTimelineSet>(actor).Add(new TlTimelineSet { Id = 7 });
            manager.AddBuffer<Playback>(actor);
            var prefab = manager.CreateEntity(typeof(Prefab), typeof(MaterialMeshInfo), typeof(TlVisibilityState));
            manager.AddBuffer<TlVisibilityLink>(prefab).Add(new TlVisibilityLink { Actor = actor, Mask = 1 });
            using var instances = new global::Unity.Collections.NativeArray<Entity>(count, global::Unity.Collections.Allocator.Temp);
            manager.Instantiate(prefab, instances);
            var order = manager.EntityOrderVersion;
            Measure("idle", true);
            manager.GetBuffer<Playback>(actor).Add(new Playback { Timeline = 7 });
            Measure("hidden", false);
            manager.SetComponentData(actor, new VisibleSurfaces { Mask = 1 });
            Measure("shown", true);
            Assert.AreEqual(order, manager.EntityOrderVersion);

            void Measure(string phase, bool expected)
            {
                var samples = new double[5];
                var timer = new System.Diagnostics.Stopwatch();
                Batch();
                var allocated = 0L;
                for (var i = 0; i < samples.Length; i++)
                {
                    var before = System.GC.GetAllocatedBytesForCurrentThread();
                    timer.Restart();
                    Batch();
                    timer.Stop();
                    allocated += System.GC.GetAllocatedBytesForCurrentThread() - before;
                    samples[i] = timer.Elapsed.TotalMilliseconds / 60;
                }
                System.Array.Sort(samples);
                TestContext.WriteLine($"Visible {phase}, {count} meshes, {(global::Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount)} workers, median of 5 x 60 updates including completion {samples[2]} ms/update, {allocated} main thread bytes");
                Assert.AreEqual(0, allocated);
                Assert.IsTrue(manager.IsComponentEnabled<MaterialMeshInfo>(prefab));
                foreach (var mesh in instances)
                    Assert.AreEqual(expected, manager.IsComponentEnabled<MaterialMeshInfo>(mesh));
            }

            void Batch()
            {
                for (var tick = 0; tick < 60; tick++)
                {
                    render.Update(world.Unmanaged);
                    manager.CompleteAllTrackedJobs();
                }
            }
        }

        [Test]
        public void VisibleRemapsTwoMeshesPerInstanceAndRestoresAfterStopDisableAndRemoval()
        {
            using var world = new World("Visible");
            var manager = world.EntityManager;
            var render = world.CreateSystem<TlVisibilitySystem>();
            var actor = manager.CreateEntity(typeof(VisibleSurfaces));
            manager.AddBuffer<TlTimelineSet>(actor).Add(new TlTimelineSet { Id = 7 });
            manager.AddBuffer<Playback>(actor).Add(new Playback { Timeline = 7 });
            var root = Mesh(1);
            var child = Mesh(2);
            var artistOff = manager.CreateEntity(typeof(MaterialMeshInfo));
            manager.SetComponentEnabled<MaterialMeshInfo>(artistOff, false);
            var neighbour = manager.CreateEntity(typeof(MaterialMeshInfo));
            var group = manager.AddBuffer<LinkedEntityGroup>(actor);
            group.Add(new LinkedEntityGroup { Value = actor });
            group.Add(new LinkedEntityGroup { Value = root });
            group.Add(new LinkedEntityGroup { Value = child });
            var clone = manager.Instantiate(actor);
            var other = manager.GetBuffer<LinkedEntityGroup>(clone)[2].Value;
            manager.SetComponentData(clone, new VisibleSurfaces { Mask = 3 });
            var order = manager.EntityOrderVersion;
            var changes = 0;
            var previous = true;
            for (var tick = 1; tick <= 180; tick++)
            {
                var visible = tick % 60 < 30;
                manager.SetComponentData(actor, new VisibleSurfaces { Mask = visible ? 3 : 0 });
                Step();
                Assert.AreEqual(visible, Enabled(root));
                Assert.AreEqual(visible, Enabled(child));
                Assert.IsTrue(Enabled(other));
                if (previous != Enabled(root)) changes++;
                previous = visible;
            }
            Assert.AreEqual(6, changes);
            Assert.AreEqual(order, manager.EntityOrderVersion);
            manager.SetComponentData(actor, new VisibleSurfaces { Mask = 1 });
            Step();
            Assert.IsTrue(Enabled(root));
            Assert.IsFalse(Enabled(child));
            StepWithPlayback(new Playback { Timeline = 7, Flags = global::Tl.PlaybackFlags.Stopping });
            Assert.IsTrue(Enabled(child));
            StepWithPlayback(default);
            Assert.IsTrue(Enabled(child));
            StepWithPlayback(new Playback { Timeline = 7 });
            Assert.IsFalse(Enabled(child));
            Assert.AreEqual(order, manager.EntityOrderVersion);
            manager.AddComponent<Disabled>(actor);
            Step();
            Assert.IsTrue(Enabled(child));
            manager.RemoveComponent<Disabled>(actor);
            Step();
            Assert.IsFalse(Enabled(child));
            manager.RemoveComponent<VisibleSurfaces>(actor);
            Step();
            Assert.IsTrue(Enabled(child));
            Assert.IsTrue(Enabled(neighbour));
            Assert.IsFalse(Enabled(artistOff));

            Entity Mesh(int mask)
            {
                var entity = manager.CreateEntity(typeof(MaterialMeshInfo), typeof(TlVisibilityState));
                manager.AddBuffer<TlVisibilityLink>(entity).Add(new TlVisibilityLink { Actor = actor, Mask = mask });
                return entity;
            }

            void StepWithPlayback(Playback playback)
            {
                var slots = manager.GetBuffer<Playback>(actor);
                slots[0] = playback;
                Step();
            }

            void Step()
            {
                render.Update(world.Unmanaged);
                manager.CompleteAllTrackedJobs();
            }

            bool Enabled(Entity mesh) => manager.IsComponentEnabled<MaterialMeshInfo>(mesh);
        }
    }
}
#endif
