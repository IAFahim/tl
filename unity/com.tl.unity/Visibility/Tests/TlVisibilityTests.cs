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
            manager.RemoveComponent<TlVisibilitySource>(owner);
            bake.Update(world.Unmanaged);
            Assert.IsFalse(manager.HasBuffer<TlVisibilityLink>(primary));
            Assert.IsFalse(manager.HasBuffer<TlVisibilityLink>(split));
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
                var entity = manager.CreateEntity(typeof(MaterialMeshInfo));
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
