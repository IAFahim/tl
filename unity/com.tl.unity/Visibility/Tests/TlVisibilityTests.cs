#if TL_GRAPHICS
using NUnit.Framework;
using Unity.Entities;
using Unity.Rendering;

namespace Tl.Unity.Visibility.Tests
{
    public class TlVisibilityTests
    {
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
            manager.SetComponentData(actor, new VisibleSurfaces { Mask = 1 });
            Step();
            Assert.IsTrue(Enabled(root));
            Assert.IsFalse(Enabled(child));
            manager.GetBuffer<Playback>(actor).Clear();
            Step();
            Assert.IsTrue(Enabled(child));
            manager.GetBuffer<Playback>(actor).Add(new Playback { Timeline = 7 });
            Step();
            Assert.IsFalse(Enabled(child));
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
