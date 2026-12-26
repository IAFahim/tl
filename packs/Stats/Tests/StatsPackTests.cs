using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tl.Gen.Tlb;
using Tl.Unity;
using Unity.Entities;

namespace Tl.Pack.Stats.Tests
{
    public class StatsPackTests
    {
        const ulong Pinned = 12183504288633381751UL;
        const ushort Duel = 1;
        const ushort Haste = 2;
        const int Steps = 600;

        static ulong Mix(ulong h, int v) { var s = new global::Tl.TlStateHash { Value = h }; s.Int(v); return s.Value; }

        static byte[] CloudLibrary()
        {
            var timeline = new TypedTimeline { Name = "cloud", Duration = 15, Loops = true };
            var track = new TypedTrack { Type = typeof(TlNoSettings<PoisonClip>) };
            var data = new Tl.Generated.Tl_Pack_Stats_PoisonClip_TlData { Amount = 1, Every = 15 };
            var bytes = new byte[data.ClipSize];
            data.WriteClip(bytes, 0);
            track.Clips.Add(new TypedClip { Type = typeof(PoisonClip), Start = 0, End = 15, Data = bytes });
            timeline.Tracks.Add(track);
            var manifest = LibraryBake.Manifest(new[] { "cloud" }, Array.Empty<string>(), 60);
            var tlb = LibraryBake.BakeTyped(timeline, manifest);
            var kinds = LibraryBake.Kinds(new[] { typeof(StatsDamage).Assembly });
            var part = new LibraryPart { Name = "cloud", Tlb = tlb, Kinds = LibraryBake.KindPayload("cloud", tlb, kinds) };
            return LibraryAssembler.Assemble(new List<LibraryPart> { part }, 60, LibrarySettings.Default);
        }

        public struct CloudTimer : IComponentData
        {
            public int Remaining;
        }

        static void UpdateCloud(ref CloudTimer timer, bool touching, ushort timeline,
            DynamicBuffer<TimelineRequest> requests)
        {
            const uint key = 42;
            if (touching)
            {
                requests.Start(timeline, 0, key);
                timer.Remaining = 120;
            }
            else if (timer.Remaining > 0 && --timer.Remaining == 0)
            {
                requests.StopInstance(key);
            }
        }

        [Test]
        public void ReapplyingPoisonKeepsItsPhaseUntilExpiry()
        {
            using var library = TlLibrary.FromBytes(CloudLibrary());
            using var world = new World("TlStatsPack");
            var entities = world.EntityManager;
            library.Publish(entities);
            var pack = typeof(StatsDamage).Assembly;
            var tick = world.CreateSystem<global::Tl.Unity.TimelineKindTickSystem>();
            var apply = world.CreateSystem(typeof(global::Tl.Unity.TlKindSystem<>).MakeGenericType(pack.GetType("Tl.Generated.TlAuto_Tl_Pack_Stats_Jobs", true)));
            var types = new List<ComponentType> { typeof(global::Tl.Unity.Playback), typeof(global::Tl.Unity.TimelineRequest), typeof(global::Tl.Unity.TimelinePlaying), typeof(Health), typeof(Attack) };
            types.AddRange(StatsDamageKind.Types);
            types.AddRange(StatsAttackBonusKind.Types);
            var hero = entities.CreateEntity(types.ToArray());
            entities.SetComponentEnabled<global::Tl.Unity.TimelinePlaying>(hero, false);
            StatsDamageKind.Init(entities, hero);
            StatsAttackBonusKind.Init(entities, hero);
            entities.SetComponentData(hero, new Health { Value = 100, Max = 100 });
            var cloud = library.Find("cloud");
            Assert.AreNotEqual(0, cloud);
            entities.AddComponentData(hero, new CloudTimer());
            var hits = new List<int>();
            var previous = 100;
            for (var step = 0; step < 270; step++)
            {
                var timer = entities.GetComponentData<CloudTimer>(hero);
                UpdateCloud(ref timer, step < 120, cloud, entities.GetBuffer<TimelineRequest>(hero));
                entities.SetComponentData(hero, timer);
                tick.Update(world.Unmanaged);
                apply.Update(world.Unmanaged);
                entities.CompleteAllTrackedJobs();
                var current = entities.GetComponentData<Health>(hero).Value;
                if (current != previous)
                {
                    Assert.AreEqual(previous - 1, current, $"tick {step}");
                    hits.Add(step);
                    previous = current;
                }
            }
            CollectionAssert.AreEqual(new[] { 0, 15, 30, 45, 60, 75, 90, 105, 120, 135, 150, 165, 180, 195, 210, 225 }, hits);
            Assert.IsFalse(entities.IsComponentEnabled<TimelinePlaying>(hero));
        }

        [Test]
        public void TheDuelGivesTheDemoCheckpointsAndTheDotNetHash()
        {
            using var library = global::Tl.Unity.TlLibrary.FromBytes(StatsLibraryBytes.Bytes());
            using var world = new World("TlStatsPack");
            var entities = world.EntityManager;
            library.Publish(entities);
            var pack = typeof(StatsDamage).Assembly;
            var tick = world.CreateSystem<global::Tl.Unity.TimelineKindTickSystem>();
            var apply = world.CreateSystem(typeof(global::Tl.Unity.TlKindSystem<>).MakeGenericType(pack.GetType("Tl.Generated.TlAuto_Tl_Pack_Stats_Jobs", true)));
            var types = new List<ComponentType> { typeof(global::Tl.Unity.Playback), typeof(global::Tl.Unity.TimelineRequest), typeof(global::Tl.Unity.TimelinePlaying), typeof(Health), typeof(Attack) };
            types.AddRange(StatsDamageKind.Types);
            types.AddRange(StatsAttackBonusKind.Types);
            var hero = entities.CreateEntity(types.ToArray());
            entities.SetComponentEnabled<global::Tl.Unity.TimelinePlaying>(hero, false);
            StatsDamageKind.Init(entities, hero);
            StatsAttackBonusKind.Init(entities, hero);
            entities.SetComponentData(hero, new Health { Value = 100, Max = 100 });
            entities.SetComponentData(hero, new Attack { Base = 10 });
            var h = global::Tl.TlStateHash.Seed;
            long warm = 0;
            var seen = new Dictionary<int, (int, int)>();
            for (var s = 0; s < Steps; s++)
            {
                if (s == 0) entities.GetBuffer<global::Tl.Unity.TimelineRequest>(hero).Add(global::Tl.Unity.TimelineRequest.Start(0, Duel, 0));
                if (s == 100 || s == 250) entities.GetBuffer<global::Tl.Unity.TimelineRequest>(hero).Add(global::Tl.Unity.TimelineRequest.Start(0, Haste, 0));
                var before = GC.GetAllocatedBytesForCurrentThread();
                tick.Update(world.Unmanaged);
                apply.Update(world.Unmanaged);
                entities.CompleteAllTrackedJobs();
                var delta = GC.GetAllocatedBytesForCurrentThread() - before;
                if (s >= 10) warm += delta;
                var health = entities.GetComponentData<Health>(hero);
                var attack = entities.GetComponentData<Attack>(hero);
                h = Mix(Mix(Mix(h, health.Value), attack.Base), attack.Bonus);
                if (s + 1 == 200 || s + 1 == 450 || s + 1 == 600) seen[s + 1] = (health.Value, attack.Value);
            }
            Assert.AreEqual((64, 20), seen[200]);
            Assert.AreEqual((53, 20), seen[450]);
            Assert.AreEqual((72, 10), seen[600]);
            Assert.AreEqual(0L, warm);
            Assert.AreEqual(Pinned, h);
        }
    }
}
