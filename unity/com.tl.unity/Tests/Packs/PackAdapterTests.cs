using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Tl.Generated;
using Tl.Pack.Motion;
using Tl.Pack.Stats;
using Tl.Unity;
using Tl.Unity.Editor;
using Pose = Tl.Pack.Motion.Pose;
using TlPacks.Stats;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
#if TL_URP
using Unity.Rendering;
#endif
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TlPacks.Tests
{
    public class PackAdapterTests
    {
        GameObject _made;
        TimelineAsset _timeline;

        [TearDown]
        public void TearDown()
        {
            if (_made != null)
                UnityEngine.Object.DestroyImmediate(_made);
            if (_timeline != null)
                UnityEngine.Object.DestroyImmediate(_timeline);
        }

        [Test]
        public void EveryPackClipGetsATimelineMenuEntry()
        {
            var wanted = TlMenuStubFiles.Wanted();
            foreach (var stub in new[] { "Tl_Pack_Motion_MoveClip_TlMenu.cs", "Tl_Pack_Motion_ScaleClip_TlMenu.cs", "Tl_Pack_Motion_SpinClip_TlMenu.cs", "Tl_Pack_Motion_TintClip_TlMenu.cs", "Tl_Pack_Stats_HitClip_TlMenu.cs", "Tl_Pack_Stats_HealClip_TlMenu.cs", "Tl_Pack_Stats_PoisonClip_TlMenu.cs", "Tl_Pack_Stats_BuffClip_TlMenu.cs", "Tl_Pack_Inventory_GiveClip_TlMenu.cs", "Tl_Pack_Inventory_CraftClip_TlMenu.cs", "Tl_Pack_Force_ForceClip_TlMenu.cs" })
                Assert.IsTrue(wanted.ContainsKey(stub), stub);
            StringAssert.Contains("\"Motion/Tint\"", wanted["Tl_Pack_Motion_TintClip_TlMenu.cs"]);
            StringAssert.Contains("TlMenuMarker", wanted["Tl_Pack_Inventory_PickupMarker_TlMarkerMenu.cs"]);
        }

        T FromMenu<T>(string menu) where T : TlClipData
        {
            var type = UnityEditor.TypeCache.GetTypesDerivedFrom<TlMenuTrack>().Single(candidate =>
                candidate.GetCustomAttribute<System.ComponentModel.DisplayNameAttribute>()?.DisplayName == menu);
            var stub = (TlMenuTrack)_timeline.CreateTrack(type, null, menu);
            var track = TlTrackSwap.Replace(stub);
            return (T)((TlClip)track.CreateClip<TlClip>().asset).Data;
        }

        [Test]
        public void FreshStatsClipsApplyOnePointAndPoisonRepeatsEveryThirtyTicks()
        {
            _timeline = TlTimelines.CreateAsset();
            Assert.AreEqual(1, FromMenu<Tl_Pack_Stats_HitClip_TlData>("Stats/Hit").ToClip().Amount);
            Assert.AreEqual(1, FromMenu<Tl_Pack_Stats_HealClip_TlData>("Stats/Heal").ToClip().Amount);
            Assert.AreEqual(1, FromMenu<Tl_Pack_Stats_BuffClip_TlData>("Stats/Buff").ToClip().AttackBonus);
            var data = FromMenu<Tl_Pack_Stats_PoisonClip_TlData>("Stats/Poison");
            Assert.AreEqual(30, data.Every);
            Assert.AreEqual(1, data.Amount);
            var health = new Health { Value = 100, Max = 100 };
            for (ushort tick = 0; tick <= 30; tick++)
            {
                var frame = new Tl.Frame<Tl.TlNoSettings<PoisonClip>, PoisonClip>(default, data.ToClip(), tick, 60, tick, 0, default);
                StatsDamage.Apply(PoisonTrack.Tick(new Tl.TlFrame<PoisonClip>(frame)), ref health);
                Assert.AreEqual(tick < 30 ? 99 : 98, health.Value);
            }
            data.Amount = data.Every = 0;
            var saved = JsonUtility.ToJson(data);
            var restored = (Tl_Pack_Stats_PoisonClip_TlData)data.CreateDefault();
            JsonUtility.FromJsonOverwrite(saved, restored);
            Assert.AreEqual(0, restored.ToClip().Every);
            Assert.AreEqual(0, restored.ToClip().Amount);
            Assert.AreEqual(30, ((Tl_Pack_Stats_PoisonClip_TlData)data.CreateDefault()).Every);
        }

        [Test]
        public void NewInventoryActionsGiveOneItemOrTurnOneWoodIntoOnePlank()
        {
            _timeline = TlTimelines.CreateAsset();
            var give = FromMenu<Tl_Pack_Inventory_GiveClip_TlData>("Inventory/Give").ToClip();
            Assert.AreEqual(1, give.Count);
            var craft = FromMenu<Tl_Pack_Inventory_CraftClip_TlData>("Inventory/Craft").ToClip();
            Assert.AreEqual(Tl.Pack.Inventory.Item.Wood, craft.Input);
            Assert.AreEqual(Tl.Pack.Inventory.Item.Plank, craft.Output);
            Assert.AreEqual(1, craft.InputCount);
            Assert.AreEqual(1, craft.OutputCount);
        }

        [Test]
        public void FreshForcePushesAtTheStartAndFallsToZero()
        {
            _timeline = TlTimelines.CreateAsset();
            var data = FromMenu<Tl_Pack_Force_ForceClip_TlData>("Force/Force");
            var clip = data.ToClip();
            var frame = new Tl.Frame<Tl.TlNoSettings<Tl.Pack.Force.ForceClip>, Tl.Pack.Force.ForceClip>(default, clip, 0, 60, 0, 0, default);
            var push = Tl.Pack.Force.ForceTrack.Evaluate(new Tl.TlFrame<Tl.Pack.Force.ForceClip>(frame));
            Assert.AreEqual(new Tl.Mathematics.float3(1), push);
            Assert.AreEqual(0f, clip.Falloff.Evaluate(1f));
            data.Strength = 0f;
            Assert.AreEqual(0f, data.ToClip().Strength);
        }

        [Test]
        public void SameNamedClipsInTwoNamespacesGetTwoMirrors()
        {
            var pack = Type.GetType("Tl.Generated.Tl_Pack_Force_ForceClip_TlData, Tl.Pack.Force", true);
            var game = Type.GetType("Tl.Generated.ForceContract_ForceClip_TlData, Tl.Unity.ForceContract", true);
            Assert.AreEqual("Tl.Pack.Force.ForceClip", ((TlClipData)Activator.CreateInstance(pack)).ClipType.FullName);
            Assert.AreEqual("ForceContract.ForceClip", ((TlClipData)Activator.CreateInstance(game)).ClipType.FullName);
        }

        [Test]
        public void AScaleAndTintTimelineBakesPoseTintIdentityScaleAndWhite()
        {
            _timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            _timeline.name = "Breathe";
            var scale = _timeline.CreateTrack<TlTrack>(null, "Scale");
            scale.Template = new Tl_Pack_Motion_ScaleClip_TlData();
            var clip = scale.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 1;
            var tint = _timeline.CreateTrack<TlTrack>(null, "Tint");
            tint.Template = new Tl_Pack_Motion_TintClip_TlData();
            clip = tint.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 1;
            _made = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            using var baked = new Baked(_made);
            var entities = baked.World.EntityManager;
            var entity = baked.Single<TlTimelineSet>();
            Assert.IsTrue(entities.HasComponent<Pose>(entity));
            Assert.IsTrue(entities.HasComponent<Tint>(entity));
            Assert.AreEqual(float4x4.identity, entities.GetComponentData<PostTransformMatrix>(entity).Value);
#if TL_URP
            Assert.AreEqual(new float4(1f, 1f, 1f, 1f), entities.GetComponentData<URPMaterialPropertyBaseColor>(entity).Value);
#endif
        }

        [Test]
        public void AScaleAndTintTrackOnAnotherObjectBakesItsScaleAndColor()
        {
            _timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            _timeline.name = "Breathe";
            var scale = _timeline.CreateTrack<TlTrack>(null, "Scale");
            scale.Template = new Tl_Pack_Motion_ScaleClip_TlData();
            scale.CreateClip<TlClip>().duration = 1;
            var tint = _timeline.CreateTrack<TlTrack>(null, "Tint");
            tint.Template = new Tl_Pack_Motion_TintClip_TlData();
            tint.CreateClip<TlClip>().duration = 1;
            _made = new GameObject("Stage");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            var actor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            actor.transform.SetParent(_made.transform);
            director.SetGenericBinding(scale, actor);
            director.SetGenericBinding(tint, actor);
            using var baked = new Baked(_made);
            var entities = baked.World.EntityManager;
            var target = entities.GetBuffer<TlBoundActor>(baked.Single<TlBoundActor>())[0].Target;
            Assert.IsTrue(entities.HasComponent<Pose>(target));
            Assert.IsTrue(entities.HasComponent<Tint>(target));
            Assert.AreEqual(float4x4.identity, entities.GetComponentData<PostTransformMatrix>(target).Value);
#if TL_URP
            Assert.AreEqual(new float4(1f, 1f, 1f, 1f), entities.GetComponentData<URPMaterialPropertyBaseColor>(target).Value);
#endif
        }

        [Test]
        public void ScrubbingAScaleClipPreviewsItsStretch()
        {
            _timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            _timeline.name = "Stretch";
            var scale = _timeline.CreateTrack<TlTrack>(null, "Scale");
            scale.Template = new Tl_Pack_Motion_ScaleClip_TlData();
            var clip = scale.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 1;
            var stretch = (Tl_Pack_Motion_ScaleClip_TlData)((TlClip)clip.asset).Data;
            stretch.From = new Tl.Mathematics.float3(2f, 3f, 4f);
            stretch.To = new Tl.Mathematics.float3(2f, 3f, 4f);
            _made = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            try
            {
                var shown = TlPreview.Evaluate(director, 0.5);
                Assert.IsTrue(shown.Ran);
                Assert.AreEqual(new float3(2f, 3f, 4f), shown.LocalScale, "the preview shows the Scale clip's stretch");
            }
            finally
            {
                TlPreview.Clear();
            }
        }

        [Test]
        public void SpinTurnsOnTopOfTheRestRotationAndLeavesOtherTurnsAloneWhileTheYawHolds()
        {
            using var world = new World("TlSpinTest");
            var entities = world.EntityManager;
            var tilted = quaternion.RotateX(math.radians(90f));
            var spinner = entities.CreateEntity(typeof(LocalTransform), typeof(Pose));
            entities.SetComponentData(spinner, LocalTransform.FromRotation(tilted));
            entities.SetComponentData(spinner, new Pose { Yaw = 90f, Has = 4 });
            var presentation = world.CreateSystem<TlPacks.Motion.MotionPresentationSystem>();
            presentation.Update(world.Unmanaged);
            entities.CompleteAllTrackedJobs();
            var expected = math.mul(quaternion.RotateY(math.radians(90f)), tilted);
            Assert.Greater(math.abs(math.dot(expected.value, entities.GetComponentData<LocalTransform>(spinner).Rotation.value)), 1f - 1e-5f, "the yaw turns the tilted object, it does not replace the tilt");
            var turnedByGameplay = quaternion.RotateZ(math.radians(30f));
            entities.SetComponentData(spinner, LocalTransform.FromRotation(turnedByGameplay));
            presentation.Update(world.Unmanaged);
            entities.CompleteAllTrackedJobs();
            Assert.AreEqual(turnedByGameplay, entities.GetComponentData<LocalTransform>(spinner).Rotation, "a yaw that does not move leaves other rotations alone");
        }

        [Test]
        public void PoseContainsOnlyPortableFieldsAndLeavesPaddingZero()
        {
            Assert.AreEqual(32, System.Runtime.InteropServices.Marshal.SizeOf<Pose>());
            var fields = typeof(Pose).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            CollectionAssert.AreEqual(new[] { "Position", "Scale", "Yaw", "Has" }, fields.Select(static f => f.Name).ToArray());
        }

        static TimelineAsset FixedTimeline(string name, double duration, TlEnd end = TlEnd.Stop)
        {
            var asset = ScriptableObject.CreateInstance<TimelineAsset>();
            asset.name = name;
            asset.durationMode = TimelineAsset.DurationMode.FixedLength;
            asset.fixedDuration = duration;
            if (end != TlEnd.Stop)
            {
                asset.CreateMarkerTrack();
                asset.markerTrack.CreateMarker<TlTimelineSettings>(0).End = end;
            }
            return asset;
        }

        static void AddMove(TimelineAsset asset, double start, double duration, Tl.Mathematics.float3 from, Tl.Mathematics.float3 to)
        {
            var track = asset.CreateTrack<TlTrack>(null, "Move");
            track.Template = new Tl_Pack_Motion_MoveClip_TlData();
            var clip = track.CreateClip<TlClip>();
            clip.start = start;
            clip.duration = duration;
            var data = (Tl_Pack_Motion_MoveClip_TlData)((TlClip)clip.asset).Data;
            data.From = from;
            data.To = to;
            data.Ease = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }

        static void AddStep(TimelineAsset asset, double start, double duration, Tl.Mathematics.float3 by)
        {
            var track = asset.CreateTrack<TlTrack>(null, "Step");
            track.Template = new Tl_Pack_Motion_StepClip_TlData();
            var clip = track.CreateClip<TlClip>();
            clip.start = start;
            clip.duration = duration;
            var data = (Tl_Pack_Motion_StepClip_TlData)((TlClip)clip.asset).Data;
            data.By = by;
            data.Ease = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }

        static void RunMotionWorld(GameObject root, float3 start, Action<World, EntityManager, Entity, ushort, int> onFrame, int frames, Action cleanup = null)
        {
            using var baked = new Baked(root);
            using var world = new World("TlMotionPresentationTest");
            TlPreview.InstallSystems(world);
            var entities = world.EntityManager;
            using (var all = baked.World.EntityManager.UniversalQuery.ToEntityArray(Allocator.Temp))
                TimelineTicks.CopyEntitiesFrom(entities, baked.World.EntityManager, all);
            using var query = entities.CreateEntityQuery(ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Playback>(), ComponentType.ReadOnly<TlTimelineSet>());
            var row = query.GetSingletonEntity();
            entities.SetComponentData(row, LocalTransform.FromPosition(start));
            var fixedStep = world.GetExistingSystemManaged<FixedStepSimulationSystemGroup>();
            if (fixedStep != null)
                fixedStep.Timestep = 1f / 60f;
            var init = world.GetExistingSystemManaged<InitializationSystemGroup>();
            var group = world.GetExistingSystemManaged<global::Tl.TlSimulationGroup>();
            ushort id = 0;
            try
            {
                for (var frame = 0; frame < frames; frame++)
                {
                    world.SetTime(new Unity.Core.TimeData(frame / 60.0, 1f / 60));
                    if (frame > 0)
                        onFrame(world, entities, row, id, frame);
                    init.Update();
                    if (frame == 0)
                    {
                        var set = entities.GetBuffer<TlTimelineSet>(row, true);
                        id = set[0].Id;
                        Assert.AreNotEqual((ushort)0, id);
                        onFrame(world, entities, row, id, frame);
                    }
                    group.Update();
                    entities.CompleteAllTrackedJobs();
                }
            }
            finally
            {
                cleanup?.Invoke();
            }
        }

        static void AssertNear(float3 expected, float3 actual, float tolerance = 0.001f, string message = null)
            => Assert.Less(math.distance(expected, actual), tolerance, message);

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void ReplayingStepRestoresTheAnchorAndEveryShownPosition(bool keepTransform, bool moveAfterStep)
        {
            _timeline = FixedTimeline("ReplayStep", 2.0);
            AddStep(_timeline, 0, 1, new Tl.Mathematics.float3(6f, 0f, 0f));
            if (moveAfterStep)
                AddMove(_timeline, 1, 0.5, new Tl.Mathematics.float3(20f), new Tl.Mathematics.float3(30f));
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            var positions = new float3[91];
            var history = default(TlRewindBuffer);
            RunMotionWorld(_made, new float3(10f, 0f, 0f), (_, entities, row, _, frame) =>
            {
                if (frame == 0) return;
                if (frame == 1)
                {
                    history = TlRewindBuffer.Create(entities, 100);
                    if (keepTransform) history.Keep<LocalTransform>();
                }
                history.Record(entities);
                if (frame <= 90)
                    positions[frame] = entities.GetComponentData<LocalTransform>(row).Position;
                if (frame == 90)
                {
                    Assert.Greater(positions[30].x, 10f);
                    Assert.Greater(positions[90].x, positions[30].x);
                    Assert.IsTrue(history.GoTo(entities, history.Now - 60));
                    history.Resume(entities);
                }
                if (frame >= 90)
                    Assert.AreEqual(positions[frame - 60], entities.GetComponentData<LocalTransform>(row).Position, "replayed frame " + (frame - 60));
                if (frame == 150) history.Dispose(entities);
            }, 151);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void SnapshotDuringStepRestoresEveryShownPosition(bool restoreTransform, bool moveAfterStep)
        {
            _timeline = FixedTimeline("SaveStep", 2.0);
            AddStep(_timeline, 0, 1, new Tl.Mathematics.float3(6f, 0f, 0f));
            if (moveAfterStep)
                AddMove(_timeline, 1, 0.5, new Tl.Mathematics.float3(20f), new Tl.Mathematics.float3(30f));
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            var positions = new float3[92];
            var snapshot = TimelineSnapshot.Create();
            var snapshotter = default(TimelineSnapshotter);
            var saved = default(LocalTransform);
            var neighbor = Entity.Null;
            try
            {
                RunMotionWorld(_made, new float3(10f, 0f, 0f), (_, entities, row, _, frame) =>
                {
                    if (frame == 30)
                    {
                        neighbor = entities.CreateEntity(typeof(Playback), typeof(LocalTransform));
                        saved = entities.GetComponentData<LocalTransform>(row);
                        Assert.Greater(saved.Position.x, 10f);
                        Assert.IsTrue(snapshotter.Capture(entities, ref snapshot));
                    }
                    if (frame >= 30 && frame <= 91)
                        positions[frame] = entities.GetComponentData<LocalTransform>(row).Position;
                    if (frame == 90 && moveAfterStep) AssertNear(new float3(20f + 10f * (29f / 30f)), positions[90]);
                    if (frame == 91)
                    {
                        if (moveAfterStep) Assert.AreEqual(positions[90], positions[91], "the gap holds the last sampled Move position");
                        entities.SetComponentData(neighbor, LocalTransform.FromPosition(new float3(70f)));
                        Assert.IsTrue(snapshotter.Restore(entities, in snapshot));
                        Assert.AreEqual(new float3(70f), entities.GetComponentData<LocalTransform>(neighbor).Position);
                        if (restoreTransform) entities.SetComponentData(row, saved);
                    }
                    if (frame >= 91)
                        Assert.AreEqual(positions[frame - 61], entities.GetComponentData<LocalTransform>(row).Position, "restored frame " + (frame - 61));
                }, 153, () => snapshotter.Dispose());
            }
            finally
            {
                snapshot.Dispose();
            }
        }

        [TestCase(50f)]
        [TestCase(16f)]
        public void ReusedActorStartsStepOnTheResetTick(float origin)
        {
            _timeline = FixedTimeline("ReuseStep", 2.0);
            AddStep(_timeline, 0, 1, new Tl.Mathematics.float3(6f, 0f, 0f));
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            var positions = new float3[61];
            RunMotionWorld(_made, new float3(10f, 0f, 0f), (_, entities, row, id, frame) =>
            {
                var position = entities.GetComponentData<LocalTransform>(row).Position;
                if (frame <= 60) positions[frame] = position;
                if (frame == 68)
                    entities.GetBuffer<TimelineRequest>(row).Add(TimelineRequest.Stop(0, id));
                if (frame == 70)
                {
                    AssertNear(new float3(16f, 0f, 0f), position);
                    entities.SetComponentData(row, LocalTransform.FromPosition(new float3(origin, 0f, 0f)));
                    entities.SetComponentData(row, default(Pose));
                    entities.SetComponentData(row, default(TlPacks.Motion.SpinOnTopOfRest));
                    entities.GetBuffer<TimelineRequest>(row).Add(TimelineRequest.Start(0, id, 0));
                }
                if (frame > 70)
                    AssertNear(new float3(origin + positions[frame - 70].x - 10f, 0f, 0f), position, message: "reused frame " + (frame - 70));
            }, 131);
        }

        [Test]
        public void StepUsesTheRestingPoseAndResetsWhenReused()
        {
            using var world = new World("RestingPose");
            var entities = world.EntityManager;
            var row = entities.CreateEntity(typeof(LocalTransform), typeof(Pose));
            var presentation = world.CreateSystem<TlPacks.Motion.MotionPresentationSystem>();
            foreach (var start in new[] { 5f, 0f })
            {
                var origin = start == 0f ? 20f : 5f;
                entities.SetComponentData(row, LocalTransform.FromPosition(new float3(origin, 0f, 0f)));
                var pose = new Pose { Position = new Tl.Mathematics.float3(start, 0f, 0f) };
                entities.SetComponentData(row, pose);
                presentation.Update(world.Unmanaged);
                Assert.AreEqual(origin, entities.GetComponentData<LocalTransform>(row).Position.x);
                pose.Has = 1;
                pose.Position.x += 2f;
                entities.SetComponentData(row, pose);
                presentation.Update(world.Unmanaged);
                Assert.AreEqual(origin + 2f, entities.GetComponentData<LocalTransform>(row).Position.x);
            }
        }

        [Test]
        public void StepAnchorsWithoutOriginJumpAndMoveResetsOffsetIncludingToOrigin()
        {
            _timeline = FixedTimeline("StepAndMove", 2.0);
            AddStep(_timeline, 0.0, 0.5, new Tl.Mathematics.float3(0f, 0f, 3f));
            AddMove(_timeline, 1.0, 0.25, new Tl.Mathematics.float3(10f, 0f, 5f), new Tl.Mathematics.float3(10f, 0f, 5f));
            AddMove(_timeline, 1.25, 0.25, new Tl.Mathematics.float3(0f, 0f, 0f), new Tl.Mathematics.float3(0f, 0f, 0f));
            AddStep(_timeline, 1.5, 0.5, new Tl.Mathematics.float3(0f, 0f, 2f));
            var scale = _timeline.CreateTrack<TlTrack>(null, "Scale");
            scale.Template = new Tl_Pack_Motion_ScaleClip_TlData();
            var scaleClip = scale.CreateClip<TlClip>();
            scaleClip.start = 0;
            scaleClip.duration = 2.0;
            var scaleData = (Tl_Pack_Motion_ScaleClip_TlData)((TlClip)scaleClip.asset).Data;
            scaleData.From = new Tl.Mathematics.float3(2f, 3f, 4f);
            scaleData.To = new Tl.Mathematics.float3(2f, 3f, 4f);
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            RunMotionWorld(_made, new float3(10f, 0f, 3f), (_, entities, row, _, frame) =>
            {
                var position = entities.GetComponentData<LocalTransform>(row).Position;
                if (frame == 1)
                    Assert.Greater(position.x, 9.9f, "Step stays anchored instead of jumping to origin");
                if (frame == 40)
                {
                    AssertNear(new float3(10f, 0f, 6f), position, message: "Step completes at start + By");
                    Assert.AreEqual(float4x4.Scale(2f, 3f, 4f), entities.GetComponentData<PostTransformMatrix>(row).Value);
                    entities.SetComponentData(row, LocalTransform.FromPosition(new float3(16f, 3f, 11f)));
                }
                if (frame == 50)
                    AssertNear(new float3(16f, 3f, 11f), position, message: "External movement in gap is preserved");
                if (frame == 65)
                    AssertNear(new float3(10f, 0f, 5f), position, message: "Move overrides external anchor");
                if (frame == 80)
                    AssertNear(float3.zero, position, message: "Move to origin resets offset");
                if (frame == 90)
                    entities.SetComponentData(row, LocalTransform.FromPosition(new float3(4f, 1f, -2f)));
                if (frame == 120)
                    AssertNear(new float3(4f, 1f, 0f), position, message: "Step re-anchors after Move");
            }, 121);
        }

        [Test]
        public void AppliedMoveResetsAnchorOnceEvenWhenStepCancelsItsDisplacement()
        {
            _timeline = FixedTimeline("Cancellation", 2.0);
            AddStep(_timeline, 0, 0.5, new Tl.Mathematics.float3(3f, 0f, 0f));
            AddMove(_timeline, 1, 1.0 / 60, new Tl.Mathematics.float3(7f, 0f, 0f), new Tl.Mathematics.float3(7f, 0f, 0f));
            AddStep(_timeline, 59.0 / 60, 2.0 / 60, new Tl.Mathematics.float3(-4f, 0f, 0f));
            AddStep(_timeline, 1.5, 0.25, new Tl.Mathematics.float3(-3f, 0f, 0f));
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            RunMotionWorld(_made, new float3(10f, 0f, 0f), (_, entities, row, _, frame) =>
            {
                if (frame == 60 || frame == 61)
                {
                    var pose = entities.GetComponentData<Pose>(row);
                    Assert.AreEqual(1, pose.Has);
                    Assert.AreEqual(3f, pose.Position.x, 0.001f);
                    AssertNear(new float3(frame == 60 ? 13f : 3f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position);
                    if (frame == 61)
                        entities.SetComponentData(row, LocalTransform.FromPosition(new float3(20f, 0f, 0f)));
                }
                if (frame == 62)
                    AssertNear(new float3(20f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position);
                if (frame == 110)
                    AssertNear(new float3(17f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position);
            }, 111);
        }

        [Test]
        public void MoveMatchingThePreviousStepClearsOnlyItsOwnAnchor()
        {
            _timeline = FixedTimeline("CoincidentMove", 2.0);
            AddStep(_timeline, 0, 0.5, new Tl.Mathematics.float3(3f, 0f, 0f));
            AddMove(_timeline, 1, 1, new Tl.Mathematics.float3(3f, 0f, 0f), new Tl.Mathematics.float3(3f, 0f, 0f));
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            var paused = Entity.Null;
            var disabled = Entity.Null;
            var future = Entity.Null;
            RunMotionWorld(_made, new float3(10f, 0f, 0f), (_, entities, row, id, frame) =>
            {
                if (frame == 40)
                {
                    AssertNear(new float3(13f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position);
                    paused = entities.Instantiate(row);
                    disabled = entities.Instantiate(row);
                    future = entities.Instantiate(row);
                    entities.GetBuffer<TimelineRequest>(future).Add(TimelineRequest.Pause(0, id));
                    entities.SetComponentEnabled<MotionPositionEnabled>(disabled, false);
                }
                if (frame == 65)
                {
                    AssertNear(new float3(3f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position);
                    AssertNear(new float3(13f, 0f, 0f), entities.GetComponentData<LocalTransform>(disabled).Position);
                    AssertNear(new float3(13f, 0f, 0f), entities.GetComponentData<LocalTransform>(future).Position);
                    entities.GetBuffer<TimelineRequest>(paused).Add(TimelineRequest.Pause(0, id));
                }
                if (frame == 68)
                {
                    Assert.IsTrue(entities.IsComponentEnabled<MotionPositionActive>(paused));
                    entities.SetComponentData(paused, LocalTransform.FromPosition(new float3(19f, 0f, 0f)));
                    entities.SetComponentData(row, LocalTransform.FromPosition(new float3(23f, 0f, 0f)));
                    entities.SetComponentEnabled<MotionPositionEnabled>(disabled, true);
                }
                if (frame == 71)
                {
                    AssertNear(new float3(3f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position);
                    AssertNear(new float3(19f, 0f, 0f), entities.GetComponentData<LocalTransform>(paused).Position);
                    AssertNear(new float3(3f, 0f, 0f), entities.GetComponentData<LocalTransform>(disabled).Position);
                    AssertNear(new float3(13f, 0f, 0f), entities.GetComponentData<LocalTransform>(future).Position);
                }
            }, 72);
        }

        [Test]
        public void UneditedMoveRowsBeforePausedAndEditedNeighborsRemainIndependent()
        {
            _timeline = FixedTimeline("MoveNeighbors", 2.0);
            AddMove(_timeline, 0, 2, new Tl.Mathematics.float3(3f, 0f, 0f), new Tl.Mathematics.float3(3f, 0f, 0f));
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            var paused = Entity.Null;
            var moving = Entity.Null;
            RunMotionWorld(_made, new float3(-8f, 0f, 0f), (_, entities, row, id, frame) =>
            {
                if (frame == 5)
                {
                    paused = entities.Instantiate(row);
                    moving = entities.Instantiate(row);
                    entities.GetBuffer<TimelineRequest>(paused).Add(TimelineRequest.Pause(0, id));
                }
                if (frame == 8)
                {
                    Assert.IsTrue(entities.IsComponentEnabled<MotionPositionActive>(paused));
                    entities.SetComponentData(paused, LocalTransform.FromPosition(new float3(-17f, 0f, 0f)));
                    entities.SetComponentData(moving, LocalTransform.FromPosition(new float3(-19f, 0f, 0f)));
                }
                if (frame == 9 || frame == 10)
                {
                    AssertNear(new float3(3f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position);
                    AssertNear(new float3(-17f, 0f, 0f), entities.GetComponentData<LocalTransform>(paused).Position);
                    AssertNear(new float3(3f, 0f, 0f), entities.GetComponentData<LocalTransform>(moving).Position);
                }
            }, 11);
        }

        [Test]
        public void PausedMoveLeavesExternalMovementAndStepAloneUntilResumed()
        {
            _timeline = FixedTimeline("PausedMove", 2.0);
            AddMove(_timeline, 0.0, 2.0, new Tl.Mathematics.float3(10f, 0f, 0f), new Tl.Mathematics.float3(10f, 0f, 0f));
            var stepAsset = FixedTimeline("ConcurrentStep", 2.0);
            AddStep(stepAsset, 0.25, 0.5, new Tl.Mathematics.float3(0f, 0f, 4f));
            try
            {
                _made = new GameObject("Actor");
                var director = _made.AddComponent<PlayableDirector>();
                director.playableAsset = _timeline;
                director.playOnAwake = true;
                var also = _made.AddComponent<TlAlsoPlays>();
                also.Timelines.Add(stepAsset);
                also.PlayOnAwake.Add(stepAsset);
                RunMotionWorld(_made, new float3(10f, 0f, 0f), (_, entities, row, id, frame) =>
                {
                    var position = entities.GetComponentData<LocalTransform>(row).Position;
                    if (frame == 5)
                    {
                        AssertNear(new float3(10f, 0f, 0f), position);
                        entities.GetBuffer<TimelineRequest>(row).Add(TimelineRequest.Pause(0, id));
                    }
                    if (frame == 10)
                    {
                        Assert.IsTrue(entities.IsComponentEnabled<MotionPositionActive>(row));
                        entities.SetComponentData(row, LocalTransform.FromPosition(new float3(25f, 1f, 2f)));
                    }
                    if (frame == 50)
                    {
                        Assert.IsTrue(entities.IsComponentEnabled<MotionPositionActive>(row));
                        AssertNear(new float3(25f, 1f, 6f), position, message: "Paused Move preserves external move and concurrent Step");
                        entities.GetBuffer<TimelineRequest>(row).Add(TimelineRequest.Resume(0, id));
                    }
                    if (frame == 55)
                        AssertNear(new float3(10f, 0f, 0f), position, message: "Resumed Move applies absolute position again");
                }, 60);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stepAsset);
            }
        }

        [Test]
        public void DisabledMotionPositionLeavesTransformAndStepUntouched()
        {
            _timeline = FixedTimeline("MutedMove", 1.0);
            AddMove(_timeline, 0.0, 1.0, new Tl.Mathematics.float3(0f, 0f, 0f), new Tl.Mathematics.float3(0f, 0f, 0f));
            var stepAsset = FixedTimeline("StepWhileMuted", 1.0);
            AddStep(stepAsset, 0.0, 0.5, new Tl.Mathematics.float3(0f, 0f, 3f));
            try
            {
                _made = new GameObject("Actor");
                var director = _made.AddComponent<PlayableDirector>();
                director.playableAsset = _timeline;
                director.playOnAwake = true;
                var also = _made.AddComponent<TlAlsoPlays>();
                also.Timelines.Add(stepAsset);
                also.PlayOnAwake.Add(stepAsset);
                RunMotionWorld(_made, new float3(7f, 2f, -5f), (_, entities, row, _, frame) =>
                {
                    if (frame == 0)
                        entities.SetComponentEnabled<MotionPositionEnabled>(row, false);
                    if (frame == 35)
                        AssertNear(new float3(7f, 2f, -2f), entities.GetComponentData<LocalTransform>(row).Position, message: "Disabled Move does not overwrite anchored Step");
                }, 40);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stepAsset);
            }
        }

        [Test]
        public void RestartingMoveAndHoldEndpointBehaveAsAuthored()
        {
            _timeline = FixedTimeline("HeldMove", 0.5, TlEnd.Hold);
            AddMove(_timeline, 0.0, 0.5, new Tl.Mathematics.float3(1f, 0f, 0f), new Tl.Mathematics.float3(5f, 0f, 0f));
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            RunMotionWorld(_made, float3.zero, (_, entities, row, id, frame) =>
            {
                var position = entities.GetComponentData<LocalTransform>(row).Position;
                if (frame == 35)
                    entities.SetComponentData(row, LocalTransform.FromPosition(new float3(20f, 0f, 0f)));
                if (frame == 45)
                {
                    AssertNear(new float3(20f, 0f, 0f), position, message: "Held Move endpoint does not keep overwriting external movement");
                    entities.GetBuffer<TimelineRequest>(row).Add(TimelineRequest.Stop(0, id));
                }
                if (frame == 47)
                    entities.GetBuffer<TimelineRequest>(row).Add(TimelineRequest.Start(0, id, 0));
                if (frame == 50)
                {
                    Assert.GreaterOrEqual(position.x, 1f, "Restarted Move starts at or past From");
                    Assert.Less(position.x, 3f, "Restarted Move snaps back near From");
                }
            }, 55);
        }

        [Test]
        public void FastPlaybackCrossingWholeMoveAndSlowPlaybackNonCrossingFramesBehaveCorrectly()
        {
            _timeline = FixedTimeline("FastMove", 2.0);
            AddMove(_timeline, 0.1, 0.15, new Tl.Mathematics.float3(12f, 0f, 0f), new Tl.Mathematics.float3(12f, 0f, 0f));
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            RunMotionWorld(_made, new float3(50f, 0f, 0f), (_, entities, row, id, frame) =>
            {
                if (frame == 1)
                    entities.GetBuffer<TimelineRequest>(row).Add(TimelineRequest.SetSpeed(0, id, 255));
                if (frame == 2)
                {
                    Assert.IsFalse(entities.IsComponentEnabled<MotionPositionActive>(row));
                    AssertNear(new float3(12f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position, message: "Fast playback crossing whole Move still applies absolute position");
                }
            }, 4);
            UnityEngine.Object.DestroyImmediate(_made);
            UnityEngine.Object.DestroyImmediate(_timeline);

            _timeline = FixedTimeline("FastEndingMove", 0.25);
            AddMove(_timeline, 0.05, 0.15, new Tl.Mathematics.float3(12f, 0f, 0f), new Tl.Mathematics.float3(12f, 0f, 0f));
            _made = new GameObject("EndingActor");
            director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            RunMotionWorld(_made, new float3(50f, 0f, 0f), (_, entities, row, id, frame) =>
            {
                if (frame == 1)
                    entities.GetBuffer<TimelineRequest>(row).Add(TimelineRequest.SetSpeed(0, id, 255));
                if (frame == 2)
                {
                    var playbacks = entities.GetBuffer<Playback>(row, true);
                    Assert.IsTrue(playbacks.Length == 0 || playbacks[0].Timeline == 0);
                    Assert.IsFalse(entities.IsComponentEnabled<MotionPositionActive>(row));
                    AssertNear(new float3(12f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position, message: "Fast playback finishing finite timeline after Move still applies absolute position");
                }
            }, 3);
            UnityEngine.Object.DestroyImmediate(_made);
            UnityEngine.Object.DestroyImmediate(_timeline);

            _timeline = FixedTimeline("SlowMove", 1.0);
            AddMove(_timeline, 0.0, 1.0, new Tl.Mathematics.float3(12f, 0f, 0f), new Tl.Mathematics.float3(12f, 0f, 0f));
            _made = new GameObject("SlowActor");
            director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            RunMotionWorld(_made, new float3(50f, 0f, 0f), (_, entities, row, id, frame) =>
            {
                if (frame == 1)
                {
                    entities.GetBuffer<TimelineRequest>(row).Add(TimelineRequest.SetSpeed(0, id, 8));
                    entities.SetComponentData(row, LocalTransform.FromPosition(new float3(30f, 0f, 0f)));
                }
                if (frame == 2)
                    AssertNear(new float3(30f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position, message: "Slow playback non-crossing frame leaves external movement alone");
                if (frame == 3)
                    AssertNear(new float3(12f, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position, message: "Slow playback crossing frame restores Move");
            }, 4);
        }

#if TL_URP
        [Test]
        public void ATintClipAlsoReachesRenderersOnChildObjects()
        {
            _timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            _timeline.name = "Blush";
            var tint = _timeline.CreateTrack<TlTrack>(null, "Tint");
            tint.Template = new Tl_Pack_Motion_TintClip_TlData();
            var clip = tint.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 1;
            _made = new GameObject("Hero");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(_made.transform);
            CollectionAssert.AreEqual(new[] { body.GetComponent<Renderer>() }, TlPacks.Motion.Editor.MotionTintPreview.RenderersTintedBy(director));
            using var baked = new Baked(_made);
            var entities = baked.World.EntityManager;
            var hero = baked.Single<TlTimelineSet>();
            var children = entities.GetBuffer<TlPacks.Motion.TintedChildRenderer>(hero);
            Assert.AreEqual(1, children.Length, "the capsule under the hero is tinted with it");
            Assert.IsTrue(entities.HasComponent<URPMaterialPropertyBaseColor>(children[0].Renderer));
        }
#endif

        [Test]
        public void TlStatsKeepsTheDesignersStartingValues()
        {
            _timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            _timeline.name = "Duel";
            var hits = _timeline.CreateTrack<TlTrack>(null, "Hit");
            hits.Template = new Tl_Pack_Stats_HitClip_TlData();
            var clip = hits.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 1;
            _made = new GameObject("Hero");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            var stats = _made.AddComponent<TlStatsAuthoring>();
            stats.Health = 80;
            stats.MaxHealth = 120;
            stats.Attack = 7;
            using var baked = new Baked(_made);
            var entities = baked.World.EntityManager;
            var entity = baked.Single<TlTimelineSet>();
            var health = entities.GetComponentData<Health>(entity);
            Assert.AreEqual(80, health.Value);
            Assert.AreEqual(120, health.Max);
            Assert.AreEqual(7, entities.GetComponentData<Attack>(entity).Base);
        }

        static string PortableJson(string folder, string file)
            => File.ReadAllText(Path.Combine(folder, file)).Replace("\r\n", "\n").TrimEnd('\n');

        [Test]
        public void ExportedGiftMatchesTheDotNetInventoryInput()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Tl.Pack.Inventory.Bag).Assembly);
            var fixture = package == null ? null : Path.Combine(package.resolvedPath, "..", "..", "tests", "Tl.Packs.Tests", "EditorExport");
            _timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            _timeline.name = "Gift";
            _timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            _timeline.fixedDuration = 2;
            var track = _timeline.CreateTrack<TlTrack>(null, "Supplies");
            track.Template = new Tl_Pack_Inventory_GiveClip_TlData();
            var clip = track.CreateClip<TlClip>();
            clip.displayName = "Reward";
            clip.start = 1;
            clip.duration = 1;
            var asset = (TlClip)clip.asset;
            asset.Data = new Tl_Pack_Inventory_GiveClip_TlData { Item = Tl.Pack.Inventory.Item.Wood, Count = 7 };
            _made = new GameObject("Backpack");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            _made.AddComponent<TlPacks.Inventory.TlBagAuthoring>().Stone = 2;
            var selection = UnityEditor.Selection.objects;
            var directory = Path.Combine(Path.GetTempPath(), "tl-gift-" + Guid.NewGuid().ToString("N"));
            try
            {
                UnityEditor.Selection.activeObject = _made;
                Assert.IsTrue(TlExport.CanExport);
                TlExport.Write(directory);
                var gift = File.ReadAllText(Path.Combine(directory, "Gift.json"));
                StringAssert.Contains("\"Count\": 7", gift);
                var scene = File.ReadAllText(Path.Combine(directory, TlSceneExport.SceneFile));
                StringAssert.Contains("\"Stone\": 2", scene);
                StringAssert.Contains("\"timeline\": \"Gift\"", scene);
                StringAssert.Contains("\"name\": \"Backpack\"", scene);
                StringAssert.Contains("\"start\": 60", gift);
                StringAssert.Contains("\"end\": 120", gift);
                StringAssert.Contains("\"Item\": \"Wood\"", gift);
                if (Directory.Exists(fixture))
                    foreach (var file in new[] { "Gift.json", "tl.project.json", TlSceneExport.SceneFile })
                        Assert.AreEqual(PortableJson(fixture, file), PortableJson(directory, file), file);
                Assert.Throws<InvalidOperationException>(() => TlExport.Write(directory));
                asset.Data = null;
                var error = Assert.Throws<InvalidOperationException>(() => TlExport.ExportJson(new[] { _timeline }, directory));
                StringAssert.Contains("Gift", error.Message);
                Assert.AreEqual(gift, File.ReadAllText(Path.Combine(directory, "Gift.json")));
            }
            finally
            {
                UnityEditor.Selection.objects = selection;
                if (Directory.Exists(directory))
                    Directory.Delete(directory, true);
            }
        }

        [Test]
        public void TlBagKeepsTheDesignersStartingItemsAndAPickupMarkerReachesTheBag()
        {
            _timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            _timeline.name = "Loot";
            _timeline.CreateMarkerTrack();
            var pickup = _timeline.markerTrack.CreateMarker<TlMarker>(0.5);
            pickup.Data = new Tl_Pack_Inventory_PickupMarker_TlMarkerData { Item = Tl.Pack.Inventory.Item.Coin, Count = 10 };
            _made = new GameObject("Backpack");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            var bag = _made.AddComponent<TlPacks.Inventory.TlBagAuthoring>();
            bag.Stone = 2;
            bag.Key = 1;
            using var baked = new Baked(_made);
            var entities = baked.World.EntityManager;
            var entity = baked.Single<TlTimelineSet>();
            var start = entities.GetComponentData<Tl.Pack.Inventory.Bag>(entity);
            Assert.AreEqual(2, start.Stone);
            Assert.AreEqual(1, start.Key);
            Assert.AreEqual(0, start.Coin);
            Assert.IsTrue(entities.HasComponent(entity, ComponentType.ReadWrite(TimelineKindSets.Registry[TimelineKindSets.Registry.IndexOf("Tl.Pack.Inventory.InventoryItems")].Entry)), "the pickup marker reaches the InventoryItems kind");
        }

        [Test]
        public void AForceClipBakesAPushThatMovesTheObjectForOneTickThenClears()
        {
            _timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            _timeline.name = "Shove";
            var shove = _timeline.CreateTrack<TlTrack>(null, "Force");
            shove.Template = new Tl_Pack_Force_ForceClip_TlData();
            var clip = shove.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 1;
            _made = new GameObject("Crate");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            using var baked = new Baked(_made);
            var entities = baked.World.EntityManager;
            var crate = baked.Single<TlTimelineSet>();
            Assert.IsTrue(entities.HasComponent<Tl.Pack.Force.Force>(crate), "the Force clip reaches the pushed object");
            Assert.IsTrue(entities.HasComponent<LocalTransform>(crate), "the pushed object can move");
            entities.SetComponentData(crate, LocalTransform.Identity);
            entities.SetComponentData(crate, new Tl.Pack.Force.Force { Value = new Tl.Mathematics.float3(3f, 0f, -1f) });
            const float secondsPerTick = 0.5f;
            baked.World.SetTime(new Unity.Core.TimeData(secondsPerTick, secondsPerTick));
            var push = baked.World.CreateSystem<TlPacks.Force.ForcePushSystem>();
            push.Update(baked.World.Unmanaged);
            entities.CompleteAllTrackedJobs();
            Assert.AreEqual(new float3(1.5f, 0f, -0.5f), entities.GetComponentData<LocalTransform>(crate).Position);
            Assert.AreEqual(0f, entities.GetComponentData<Tl.Pack.Force.Force>(crate).Value.x);
            Assert.AreEqual(0f, entities.GetComponentData<Tl.Pack.Force.Force>(crate).Value.z);
            push.Update(baked.World.Unmanaged);
            entities.CompleteAllTrackedJobs();
            Assert.AreEqual(new float3(1.5f, 0f, -0.5f), entities.GetComponentData<LocalTransform>(crate).Position, "a push that no clip renews moves nothing on the next tick");
        }

        sealed class Baked : IDisposable
        {
            public readonly World World;
            readonly BlobAssetStore _blobs;

            public Baked(params GameObject[] roots)
            {
                var hybrid = typeof(Baker<>).Assembly;
                var utility = hybrid.GetType("Unity.Entities.BakingUtility", true);
                var flags = Enum.Parse(utility.GetNestedType("BakingFlags", BindingFlags.Public | BindingFlags.NonPublic), "AssignName");
                World = new World("TlPackBakingTest");
                _blobs = new BlobAssetStore(128);
                var settings = Activator.CreateInstance(hybrid.GetType("Unity.Entities.BakingSettings", true), flags, _blobs);
                utility.GetMethod("BakeGameObjects", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { World, roots, settings });
            }

            public Entity Single<T>() where T : unmanaged, IBufferElementData
            {
                using var query = World.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<T>());
                using var found = query.ToEntityArray(Allocator.Temp);
                Assert.AreEqual(1, found.Length, typeof(T).Name + " entities");
                return found[0];
            }

            public void Dispose()
            {
                World.Dispose();
                _blobs.Dispose();
            }
        }
    }
}
