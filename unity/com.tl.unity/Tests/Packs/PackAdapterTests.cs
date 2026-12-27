using System;
using System.Collections.Generic;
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
using UnityEditor;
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

        static void AddClip<T>(TimelineAsset asset, string name, double start, double duration, T data) where T : TlClipData, new()
        {
            var track = asset.GetOutputTracks().OfType<TlTrack>().FirstOrDefault(item => item.name == name);
            if (track == null)
            {
                track = asset.CreateTrack<TlTrack>(null, name);
                track.Template = new T();
            }
            var clip = track.CreateClip<TlClip>();
            clip.start = start;
            clip.duration = duration;
            ((TlClip)clip.asset).Data = data;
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

        [Test]
        public void EveryMotionTrackOnAnObjectWithoutAReceiverOffersItsComponent()
        {
            _timeline = FixedTimeline("Offers", 1.0);
            AddClip(_timeline, "Move", 0, 1, new Tl_Pack_Motion_MoveClip_TlData());
            AddClip(_timeline, "Step", 0, 1, new Tl_Pack_Motion_StepClip_TlData());
            AddClip(_timeline, "Spin", 0, 1, new Tl_Pack_Motion_SpinClip_TlData());
            AddClip(_timeline, "Scale", 0, 1, new Tl_Pack_Motion_ScaleClip_TlData());
            AddClip(_timeline, "Tint", 0, 1, new Tl_Pack_Motion_TintClip_TlData());
            _made = new GameObject("Stage", typeof(PlayableDirector), typeof(TlDirector));
            var actor = new GameObject("Actor");
            actor.transform.SetParent(_made.transform);
            var director = _made.GetComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            foreach (var track in _timeline.GetOutputTracks().OfType<TlTrack>())
            {
                director.SetGenericBinding(track, actor);
                StringAssert.Contains("needs Tl" + track.name + " on Actor", TlTargetTrackEditor.Problem(director, track, out var missing));
                Assert.AreEqual("TlPacks.Motion.Tl" + track.name, missing.FullName);
                actor.AddComponent(missing);
                Assert.IsNull(TlTargetTrackEditor.Problem(director, track, out missing));
            }
        }

        [Test]
        public void MotionClipsGiveAGameObjectTheSamePoseAsAnEntityAndPreviewLeavesNoTrace([Values] bool stepsFirst)
        {
            _timeline = FixedTimeline("SamePose", 2.0);
            if (!stepsFirst)
                AddMove(_timeline, 0.6, 0.5, new Tl.Mathematics.float3(20f, 1f, 0f), new Tl.Mathematics.float3(30f, 0f, 2f));
            foreach (var (start, duration, up) in new[] { (0.0, 0.5, 0f), (0.3, 0.4, 2f), (0.9, 0.7, 4f) })
                AddClip(_timeline, "Step", start, duration, new Tl_Pack_Motion_StepClip_TlData { By = new Tl.Mathematics.float3(6f, up, 1f), Ease = AnimationCurve.Linear(0f, 0f, 1f, 1f) });
            if (stepsFirst)
                AddMove(_timeline, 0.6, 0.5, new Tl.Mathematics.float3(20f, 1f, 0f), new Tl.Mathematics.float3(30f, 0f, 2f));
            foreach (var (start, duration) in new[] { (0.1, 0.6), (0.5, 0.5) })
                AddClip(_timeline, "Spin", start, duration, new Tl_Pack_Motion_SpinClip_TlData { FromYaw = 20f, ToYaw = 200f, Ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f) });
            AddClip(_timeline, "Scale", 0.2, 1, new Tl_Pack_Motion_ScaleClip_TlData { From = new Tl.Mathematics.float3(1f, 2f, 1f), To = new Tl.Mathematics.float3(3f, 1f, 2f), Ease = AnimationCurve.Linear(0f, 0f, 1f, 1f) });
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            var start0 = new float3(10f, 0f, 3f);
            var poses = new (float3 Position, quaternion Rotation, float3 Scale)[110];
            RunMotionWorld(_made, start0, (_, entities, row, _, frame) =>
            {
                if (frame == 0) return;
                var transform = entities.GetComponentData<LocalTransform>(row);
                poses[frame - 1] = (transform.Position, transform.Rotation, entities.GetComponentData<PostTransformMatrix>(row).Value.Scale());
            }, poses.Length + 1);
            var twin = new GameObject("Twin", typeof(TlPacks.Motion.TlMove), typeof(TlPacks.Motion.TlStep), typeof(TlPacks.Motion.TlSpin), typeof(TlPacks.Motion.TlScale));
            try
            {
                twin.transform.localPosition = start0;
                var player = twin.AddComponent<PlayableDirector>();
                player.timeUpdateMode = DirectorUpdateMode.Manual;
                player.playableAsset = _timeline;
                var host = twin.AddComponent<TlDirector>();
                host.Bind(twin.GetComponents<TlBinding>());
                for (var tick = 0; tick < poses.Length; tick++)
                {
                    host.Seek(tick / 60.0);
                    Assert.IsNull(host.BindingError);
                    Assert.AreEqual(tick, host.Tick);
                    AssertNear(poses[tick].Position, twin.transform.localPosition, message: "position at tick " + tick);
                    Assert.Less(Quaternion.Angle(poses[tick].Rotation, twin.transform.localRotation), 0.1f, "rotation at tick " + tick);
                    AssertNear(poses[tick].Scale, twin.transform.localScale, message: "scale at tick " + tick);
                }
                host.Stop();
                Assert.AreEqual((Vector3)start0, twin.transform.localPosition);
                Assert.AreEqual(Quaternion.identity, twin.transform.localRotation);
                Assert.AreEqual(Vector3.one, twin.transform.localScale);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(twin);
            }
        }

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
        public void RepeatedPresentationObservesMoveEnablementAndExternalEditsWithoutNewPose()
        {
            _timeline = FixedTimeline("StationaryMove", 1.0);
            var point = new Tl.Mathematics.float3(5f, 0f, 0f);
            AddMove(_timeline, 0.0, 1.0, point, point);
            _made = new GameObject("Actor");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            RunMotionWorld(_made, new float3(11f, 0f, 0f), (world, entities, row, _, frame) =>
            {
                if (frame != 3) return;
                var presentation = world.GetExistingSystem<TlPacks.Motion.MotionPresentationSystem>();
                void Check(float x)
                {
                    presentation.Update(world.Unmanaged);
                    entities.CompleteAllTrackedJobs();
                    AssertNear(new float3(x, 0f, 0f), entities.GetComponentData<LocalTransform>(row).Position);
                }
                Check(5f);
                entities.SetComponentData(row, LocalTransform.FromPosition(new float3(-17f, 0f, 0f)));
                Check(5f);
                entities.SetComponentEnabled<MotionPositionEnabled>(row, false);
                entities.SetComponentData(row, LocalTransform.FromPosition(new float3(-8f, 0f, 0f)));
                Check(-8f);
                Check(-8f);
                entities.SetComponentEnabled<MotionPositionEnabled>(row, true);
                Check(5f);
                entities.AddComponent<Disabled>(row);
                var pose = entities.GetComponentData<Pose>(row);
                pose.Position.x = 7f;
                entities.SetComponentData(row, pose);
                entities.SetComponentData(row, LocalTransform.FromPosition(new float3(-9f, 0f, 0f)));
                entities.SetComponentEnabled<MotionPositionEnabled>(row, false);
                Check(-9f);
                entities.RemoveComponent<Disabled>(row);
                Check(-7f);
                Check(-7f);
                entities.SetComponentEnabled<MotionPositionEnabled>(row, true);
                Check(7f);
            }, 4);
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
        [TestCase(false)]
        [TestCase(true)]
        public void TintOwnsSkinnedAndStaticMeshesAcrossRendererEnableChanges(bool bindActor)
        {
            _timeline = MakeTintTimeline("MixedTint", ("Tint", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)));
            var track = _timeline.GetOutputTracks().OfType<TlTrack>().Single();
            _made = new GameObject("Owner");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            var actor = _made;
            if (bindActor)
            {
                actor = new GameObject("Actor");
                actor.transform.SetParent(_made.transform, false);
                director.SetGenericBinding(track, actor);
            }
            var rigid = MakeMeshChild(actor.transform, "Rigid").GetComponent<MeshRenderer>();
            var skin = new GameObject("Skin").AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(actor.transform, false);
            skin.transform.localPosition = new Vector3(2f, 1f, 0f);
            var bone = new GameObject("Bone").transform;
            bone.SetParent(skin.transform, false);
            var weight = new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            var mesh = new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 },
                bindposes = new[] { Matrix4x4.identity },
                boneWeights = new[] { weight, weight, weight }
            };
            try
            {
                mesh.RecalculateNormals();
                skin.sharedMesh = mesh;
                skin.bones = new[] { bone };
                skin.rootBone = bone;
                skin.sharedMaterial = rigid.sharedMaterial;
                var message = TlTargetTrackEditor.Problem(director, track, out var missing);
                Assert.IsNull(missing);
                Assert.That(message ?? "", Does.Not.Contain("SkinnedMeshRenderer"));
                using var baked = new Baked(_made);
                var entities = baked.World.EntityManager;
                var target = bindActor ? entities.GetBuffer<TlBoundActor>(baked.Single<TlBoundActor>())[0].Target : baked.Single<TlTimelineSet>();
                var skinEntity = EntityNamed(entities, "Skin");
                CollectionAssert.AreEquivalent(new[] { skinEntity, EntityNamed(entities, "Rigid") }, ChildRendererEntities(entities, target));
                Assert.IsTrue(entities.HasComponent<URPMaterialPropertyBaseColor>(skinEntity));
                Assert.IsFalse(entities.HasComponent<Pose>(skinEntity));
                var original = new MaterialPropertyBlock();
                original.SetFloat("_TintProbe", 0.75f);
                original.SetColor("_BaseColor", Color.green);
                skin.SetPropertyBlock(original);
                AnimationMode.StartAnimationMode();
                director.time = 0.3;
                director.Evaluate();
                AssertColorNear(Color.red, PropertyBlockColor(skin));
                var builds = TlPacks.Motion.Editor.MotionTintPreview.CacheRebuildCount;
                skin.enabled = false;
                director.time = 0.4;
                director.Evaluate();
                AssertColorNear(Color.green, PropertyBlockColor(skin));
                AssertColorNear(Color.red, PropertyBlockColor(rigid));
                skin.enabled = true;
                director.time = 0.5;
                director.Evaluate();
                AssertColorNear(Color.red, PropertyBlockColor(skin));
                Assert.AreEqual(builds, TlPacks.Motion.Editor.MotionTintPreview.CacheRebuildCount);
                Assert.AreEqual(new Vector3(2f, 1f, 0f), skin.transform.localPosition);
                Assert.AreEqual(Vector3.zero, bone.localPosition);
                TlPreview.Clear();
                AssertColorNear(Color.green, PropertyBlockColor(skin));
                skin.GetPropertyBlock(original);
                Assert.AreEqual(0.75f, original.GetFloat("_TintProbe"));
                Assert.IsFalse(rigid.HasPropertyBlock());
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                TlPreview.Clear();
                UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void DirectorWithoutTlTracksStillRoutesCustomTintToChildren()
        {
            _made = new GameObject("CustomTint");
            _made.AddComponent<PlayableDirector>();
            var child = MakeMeshChild(_made.transform, "Body");
            using var baked = new Baked(_made);
            var entities = baked.World.EntityManager;
            var owner = baked.Single<TlPacks.Motion.Editor.ChildRendererToTint>();
            entities.AddComponent<Tint>(owner);
            var bake = baked.World.CreateSystem<TlPacks.Motion.Editor.MotionBakingSystem>();
            bake.Update(baked.World.Unmanaged);
            CollectionAssert.AreEqual(new[] { EntityNamed(entities, child.name) }, ChildRendererEntities(entities, owner));
        }

        static Entity TintedCar(EntityManager entities)
        {
            using var cars = entities.CreateEntityQuery(ComponentType.ReadOnly<TlBoundActor>(), ComponentType.ReadOnly<Tint>());
            var car = cars.GetSingletonEntity();
            Assert.AreEqual("Car", entities.GetName(car));
            return car;
        }

        PlayableDirector MakeCar(out TlTrack tint, out TlTrack scale, out GameObject wheel)
        {
            var red = new Rgba(1f, 0f, 0f, 1f);
            _timeline = MakeTintTimeline("CarTint", ("Tint", 0.0, 1.0, red, red));
            tint = _timeline.GetOutputTracks().OfType<TlTrack>().Single();
            scale = _timeline.CreateTrack<TlTrack>(null, "Scale");
            scale.Template = new Tl_Pack_Motion_ScaleClip_TlData();
            scale.CreateClip<TlClip>().duration = 1;
            _made = MakeMeshRoot("Car");
            wheel = MakeMeshChild(_made.transform, "Wheel");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            director.SetGenericBinding(scale, wheel);
            return director;
        }

        [Test]
        public void CarTintReachesScaleBoundWheelInPreviewBakeAndPlayback()
        {
            var director = MakeCar(out _, out _, out var wheel);
            var rim = MakeMeshChild(wheel.transform, "Rim");
            var renderers = new[] { _made.GetComponent<Renderer>(), wheel.GetComponent<Renderer>(), rim.GetComponent<Renderer>() };
            CollectionAssert.AreEquivalent(renderers, TlPacks.Motion.Editor.MotionTintPreview.RenderersTintedBy(director));
            AnimationMode.StartAnimationMode();
            try
            {
                director.time = 0.4;
                director.Evaluate();
                foreach (var renderer in renderers)
                    AssertColorNear(Color.red, PropertyBlockColor(renderer));
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                TlPreview.Clear();
            }
            foreach (var renderer in renderers)
                Assert.IsFalse(renderer.HasPropertyBlock());

            using var baked = new Baked(_made);
            var entities = baked.World.EntityManager;
            var carEntity = baked.Single<TlBoundActor>();
            Assert.AreEqual(carEntity, TintedCar(entities));
            var wheelEntity = EntityNamed(entities, "Wheel");
            Assert.IsTrue(entities.HasComponent<Pose>(wheelEntity));
            Assert.IsTrue(entities.HasBuffer<TlTimelineSet>(wheelEntity));
            Assert.IsFalse(entities.HasComponent<Tint>(wheelEntity));
            CollectionAssert.AreEquivalent(new[] { wheelEntity, EntityNamed(entities, "Rim") }, ChildRendererEntities(entities, carEntity));

            using var world = new World("CarTintRuntime");
            TlPreview.InstallSystems(world);
            var live = world.EntityManager;
            using (var all = entities.UniversalQuery.ToEntityArray(Allocator.Temp))
                TimelineTicks.CopyEntitiesFrom(live, entities, all);
            var init = world.GetExistingSystemManaged<InitializationSystemGroup>();
            var group = world.GetExistingSystemManaged<global::Tl.TlSimulationGroup>();
            for (var frame = 0; frame < 5; frame++)
            {
                world.SetTime(new Unity.Core.TimeData(frame / 60.0, 1f / 60f));
                init.Update();
                group.Update();
                live.CompleteAllTrackedJobs();
            }
            var liveCar = TintedCar(live);
            foreach (var renderer in renderers)
            {
                var target = renderer.gameObject == _made ? liveCar : EntityNamed(live, renderer.name);
                Assert.IsTrue(live.HasComponent<URPMaterialPropertyBaseColor>(target), renderer.name);
                AssertNear(new float4(1f, 0f, 0f, 1f), live.GetComponentData<URPMaterialPropertyBaseColor>(target).Value);
            }
        }

        [Test]
        public void SharedTintTimelineKeepsNestedDirectorBindingsLocalAcrossRebinds()
        {
            var car = MakeCar(out var tint, out var scale, out var wheel);
            var nested = MakeMeshChild(_made.transform, "NestedCar");
            var other = nested.AddComponent<PlayableDirector>();
            other.playableAsset = _timeline;
            other.playOnAwake = true;
            var otherWheel = MakeMeshChild(nested.transform, "OtherWheel");
            var rim = MakeMeshChild(otherWheel.transform, "OtherRim");
            var hub = MakeMeshChild(wheel.transform, "Hub").GetComponent<Renderer>();
            other.SetGenericBinding(scale, hub.gameObject);
            other.SetGenericBinding(tint, otherWheel);
            var body = _made.GetComponent<Renderer>();
            var tire = wheel.GetComponent<Renderer>();
            var inner = otherWheel.GetComponent<Renderer>();
            CollectionAssert.AreEquivalent(new[] { body, tire, hub }, TlPacks.Motion.Editor.MotionTintPreview.RenderersTintedBy(car));
            CollectionAssert.AreEquivalent(new[] { inner, rim.GetComponent<Renderer>() }, TlPacks.Motion.Editor.MotionTintPreview.RenderersTintedBy(other));
            using var baked = new Baked(_made);
            var entities = baked.World.EntityManager;
            CollectionAssert.AreEquivalent(new[] { EntityNamed(entities, "Wheel"), EntityNamed(entities, "Hub") }, ChildRendererEntities(entities, TintedCar(entities)));
            CollectionAssert.AreEqual(new[] { EntityNamed(entities, "OtherRim") }, ChildRendererEntities(entities, EntityNamed(entities, "OtherWheel")));
            var original = new MaterialPropertyBlock();
            original.SetColor("_BaseColor", Color.green);
            tire.SetPropertyBlock(original);
            AnimationMode.StartAnimationMode();
            try
            {
                other.time = 0.3;
                other.Evaluate();
                foreach (var target in new[] { _made, wheel, _made })
                {
                    car.SetGenericBinding(tint, target);
                    car.RebuildGraph();
                    car.time = 0.4;
                    car.Evaluate();
                    Assert.AreEqual(target == _made, body.HasPropertyBlock());
                    AssertColorNear(Color.red, PropertyBlockColor(tire));
                    AssertColorNear(Color.red, PropertyBlockColor(hub));
                    AssertColorNear(Color.red, PropertyBlockColor(inner));
                    Assert.IsFalse(nested.GetComponent<Renderer>().HasPropertyBlock());
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                TlPreview.Clear();
            }
            AssertColorNear(Color.green, PropertyBlockColor(tire));
            Assert.IsFalse(body.HasPropertyBlock());
            Assert.IsFalse(inner.HasPropertyBlock());
            Assert.IsFalse(hub.HasPropertyBlock());
        }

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

        [Test]
        public void SeparateActorAndPrefabInstanceBakeAndTintChildRenderersAtRuntimeWithoutLeakingToDirector()
        {
            var folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "TlTintSep" + Guid.NewGuid().ToString("N")));
            GameObject actor = null;
            GameObject prefabSource = null;
            GameObject prefabInstance = null;
            try
            {
                _timeline = MakeTintTimeline("SeparateTint",
                    ("ActorTint", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(0f, 1f, 0f, 1f)),
                    ("PrefabTint", 0.0, 1.0, new Rgba(0f, 0f, 1f, 1f), new Rgba(1f, 1f, 0f, 1f)));
                var tracks = _timeline.GetOutputTracks().OfType<TlTrack>().ToArray();
                _made = MakeMeshRoot("Stage");
                var director = _made.AddComponent<PlayableDirector>();
                director.playableAsset = _timeline;
                director.playOnAwake = true;
                actor = new GameObject("Actor");
                MakeMeshChild(actor.transform, "Body");
                MakeMeshChild(actor.transform, "Head");
                var arm = new GameObject("Arm");
                arm.transform.SetParent(actor.transform, false);
                MakeMeshChild(arm.transform, "Hand");
                prefabSource = new GameObject("PropPrefab");
                MakeMeshChild(prefabSource.transform, "Hull");
                MakeMeshChild(prefabSource.transform, "Turret");
                var prefabPath = folder + "/Prop.prefab";
                PrefabUtility.SaveAsPrefabAsset(prefabSource, prefabPath);
                AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceSynchronousImport);
                UnityEngine.Object.DestroyImmediate(prefabSource);
                prefabSource = null;
                prefabInstance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
                director.SetGenericBinding(tracks[0], actor);
                director.SetGenericBinding(tracks[1], prefabInstance);

                using var baked = new Baked(_made, actor, prefabInstance);
                var bakedEntities = baked.World.EntityManager;
                var stageEntity = baked.Single<TlBoundActor>();
                var actorEntity = EntityNamed(bakedEntities, "Actor");
                var propEntity = EntityNamed(bakedEntities, prefabInstance.name);
                var bodyEntity = EntityNamed(bakedEntities, "Body");
                var headEntity = EntityNamed(bakedEntities, "Head");
                var handEntity = EntityNamed(bakedEntities, "Hand");
                var hullEntity = EntityNamed(bakedEntities, "Hull");
                var turretEntity = EntityNamed(bakedEntities, "Turret");
                var links = bakedEntities.GetBuffer<TlBoundActor>(stageEntity);
                Assert.AreEqual(2, links.Length);
                CollectionAssert.AreEquivalent(new[] { actorEntity, propEntity }, new[] { links[0].Target, links[1].Target });
                Assert.IsFalse(bakedEntities.HasComponent<Tint>(stageEntity));
                Assert.IsFalse(bakedEntities.HasBuffer<TlPacks.Motion.TintedChildRenderer>(stageEntity));
                Assert.IsFalse(bakedEntities.HasComponent<URPMaterialPropertyBaseColor>(stageEntity));
                CollectionAssert.AreEquivalent(new[] { bodyEntity, headEntity, handEntity }, ChildRendererEntities(bakedEntities, actorEntity));
                CollectionAssert.AreEquivalent(new[] { hullEntity, turretEntity }, ChildRendererEntities(bakedEntities, propEntity));
                foreach (var mesh in new[] { bodyEntity, headEntity, handEntity, hullEntity, turretEntity })
                    Assert.IsTrue(bakedEntities.HasComponent<URPMaterialPropertyBaseColor>(mesh));

                using var world = new World("TlSeparateTintRuntime");
                TlPreview.InstallSystems(world);
                var entities = world.EntityManager;
                using (var all = bakedEntities.UniversalQuery.ToEntityArray(Allocator.Temp))
                    TimelineTicks.CopyEntitiesFrom(entities, bakedEntities, all);
                var liveActor = EntityNamed(entities, "Actor");
                var liveProp = EntityNamed(entities, prefabInstance.name);
                var liveBody = EntityNamed(entities, "Body");
                var liveHead = EntityNamed(entities, "Head");
                var liveHand = EntityNamed(entities, "Hand");
                var liveHull = EntityNamed(entities, "Hull");
                var liveTurret = EntityNamed(entities, "Turret");
                var init = world.GetExistingSystemManaged<InitializationSystemGroup>();
                var group = world.GetExistingSystemManaged<global::Tl.TlSimulationGroup>();
                for (var frame = 0; frame < 30; frame++)
                {
                    world.SetTime(new Unity.Core.TimeData(frame / 60.0, 1f / 60f));
                    init.Update();
                    group.Update();
                    entities.CompleteAllTrackedJobs();
                }
                var actorColor = entities.GetComponentData<Tint>(liveActor).Color;
                var propColor = entities.GetComponentData<Tint>(liveProp).Color;
                AssertNear(new float4(actorColor.R, actorColor.G, actorColor.B, actorColor.A), entities.GetComponentData<URPMaterialPropertyBaseColor>(liveBody).Value);
                AssertNear(new float4(actorColor.R, actorColor.G, actorColor.B, actorColor.A), entities.GetComponentData<URPMaterialPropertyBaseColor>(liveHead).Value);
                AssertNear(new float4(actorColor.R, actorColor.G, actorColor.B, actorColor.A), entities.GetComponentData<URPMaterialPropertyBaseColor>(liveHand).Value);
                AssertNear(new float4(propColor.R, propColor.G, propColor.B, propColor.A), entities.GetComponentData<URPMaterialPropertyBaseColor>(liveHull).Value);
                AssertNear(new float4(propColor.R, propColor.G, propColor.B, propColor.A), entities.GetComponentData<URPMaterialPropertyBaseColor>(liveTurret).Value);

                var presentation = world.GetExistingSystem<TlPacks.Motion.MotionPresentationSystem>();
                presentation.Update(world.Unmanaged);
                entities.CompleteAllTrackedJobs();
                entities.SetComponentData(liveHead, default(URPMaterialPropertyBaseColor));
                var beforeBytes = GC.GetAllocatedBytesForCurrentThread();
                for (var update = 0; update < 16; update++)
                {
                    presentation.Update(world.Unmanaged);
                    entities.CompleteAllTrackedJobs();
                }
                var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
                Assert.AreEqual(0L, allocatedBytes);
                AssertNear(new float4(actorColor.R, actorColor.G, actorColor.B, actorColor.A), entities.GetComponentData<URPMaterialPropertyBaseColor>(liveHead).Value);

                var frozenHull = entities.GetComponentData<URPMaterialPropertyBaseColor>(liveHull).Value;
                entities.DestroyEntity(liveBody);
                entities.AddComponent<Disabled>(liveProp);
                for (var frame = 30; frame < 45; frame++)
                {
                    world.SetTime(new Unity.Core.TimeData(frame / 60.0, 1f / 60f));
                    init.Update();
                    group.Update();
                    entities.CompleteAllTrackedJobs();
                }
                var updatedActorColor = entities.GetComponentData<Tint>(liveActor).Color;
                AssertNear(new float4(updatedActorColor.R, updatedActorColor.G, updatedActorColor.B, updatedActorColor.A), entities.GetComponentData<URPMaterialPropertyBaseColor>(liveHead).Value);
                AssertNear(new float4(updatedActorColor.R, updatedActorColor.G, updatedActorColor.B, updatedActorColor.A), entities.GetComponentData<URPMaterialPropertyBaseColor>(liveHand).Value);
                AssertNear(frozenHull, entities.GetComponentData<URPMaterialPropertyBaseColor>(liveHull).Value);

                entities.RemoveComponent<Disabled>(liveProp);
                entities.RemoveComponent<URPMaterialPropertyBaseColor>(liveTurret);
                var resumed = new float4(0.25f, 0.75f, 0.5f, 1f);
                entities.SetComponentData(liveProp, new Tint { Has = 1, Color = new Rgba(resumed.x, resumed.y, resumed.z, resumed.w) });
                presentation.Update(world.Unmanaged);
                entities.CompleteAllTrackedJobs();
                AssertNear(resumed, entities.GetComponentData<URPMaterialPropertyBaseColor>(liveHull).Value);
                Assert.IsFalse(entities.HasComponent<URPMaterialPropertyBaseColor>(liveTurret));
                entities.AddComponent<URPMaterialPropertyBaseColor>(liveTurret);
                presentation.Update(world.Unmanaged);
                entities.CompleteAllTrackedJobs();
                AssertNear(resumed, entities.GetComponentData<URPMaterialPropertyBaseColor>(liveTurret).Value);
            }
            finally
            {
                if (actor != null) UnityEngine.Object.DestroyImmediate(actor);
                if (prefabSource != null) UnityEngine.Object.DestroyImmediate(prefabSource);
                if (prefabInstance != null) UnityEngine.Object.DestroyImmediate(prefabInstance);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        [Test]
        public void DirectorInsideBoundActorAndNestedBoundActorsKeepDisjointTintOwnershipInEcs()
        {
            var hero = new GameObject("Hero");
            TimelineAsset heroTimeline = null;
            TimelineAsset stageTimeline = null;
            TimelineAsset externalTimeline = null;
            GameObject stage = null;
            try
            {
                heroTimeline = MakeTintTimeline("HeroTint", ("Hero", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)));
                var heroTrack = heroTimeline.GetOutputTracks().OfType<TlTrack>().Single();
                MakeMeshChild(hero.transform, "Body");
                MakeMeshChild(hero.transform, "Head");
                var actionDirectorGo = MakeMeshChild(hero.transform, "ActionDirector");
                var actionDirector = actionDirectorGo.AddComponent<PlayableDirector>();
                actionDirector.playableAsset = heroTimeline;
                actionDirector.SetGenericBinding(heroTrack, hero);
                using (var bakedHero = new Baked(hero))
                {
                    var entities = bakedHero.World.EntityManager;
                    var heroEntity = EntityNamed(entities, "Hero");
                    var bodyEntity = EntityNamed(entities, "Body");
                    var headEntity = EntityNamed(entities, "Head");
                    var dirEntity = bakedHero.Single<TlBoundActor>();
                    CollectionAssert.AreEquivalent(new[] { bodyEntity, headEntity }, ChildRendererEntities(entities, heroEntity));
                    Assert.IsFalse(entities.HasComponent<Tint>(dirEntity));
                    Assert.IsFalse(entities.HasComponent<URPMaterialPropertyBaseColor>(dirEntity));
                }

                stageTimeline = MakeTintTimeline("StageTint",
                    ("Stage", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)),
                    ("Child", 0.0, 1.0, new Rgba(0f, 0f, 1f, 1f), new Rgba(0f, 0f, 1f, 1f)));
                var stageTracks = stageTimeline.GetOutputTracks().OfType<TlTrack>().ToArray();
                externalTimeline = MakeTintTimeline("ExternalTint", ("External", 0.0, 1.0, new Rgba(0f, 1f, 0f, 1f), new Rgba(0f, 1f, 0f, 1f)));
                var externalTrack = externalTimeline.GetOutputTracks().OfType<TlTrack>().Single();
                stage = MakeMeshRoot("Stage");
                var stageDirector = stage.AddComponent<PlayableDirector>();
                stageDirector.playableAsset = stageTimeline;
                stageDirector.playOnAwake = true;
                var stageChildMesh = MakeMeshChild(stage.transform, "StageMesh");
                var childActor = new GameObject("ChildActor");
                childActor.transform.SetParent(stage.transform, false);
                var childMesh = MakeMeshChild(childActor.transform, "ChildMesh");
                var externalActor = new GameObject("ExternalActor");
                externalActor.transform.SetParent(stage.transform, false);
                var externalMesh = MakeMeshChild(externalActor.transform, "ExtMesh");
                var director2Go = new GameObject("Director2");
                var director2 = director2Go.AddComponent<PlayableDirector>();
                director2.playableAsset = externalTimeline;
                director2.playOnAwake = true;
                stageDirector.SetGenericBinding(stageTracks[1], childActor);
                director2.SetGenericBinding(externalTrack, externalActor);
                try
                {
                    using var baked = new Baked(stage, director2Go);
                    var entities = baked.World.EntityManager;
                    using var stages = entities.CreateEntityQuery(ComponentType.ReadOnly<TlBoundActor>(), ComponentType.ReadOnly<Tint>());
                    var stageEntity = stages.GetSingletonEntity();
                    var stageChildEntity = EntityNamed(entities, stageChildMesh.name);
                    var childActorEntity = EntityNamed(entities, childActor.name);
                    var childMeshEntity = EntityNamed(entities, childMesh.name);
                    var externalActorEntity = EntityNamed(entities, externalActor.name);
                    var externalMeshEntity = EntityNamed(entities, externalMesh.name);
                    CollectionAssert.AreEquivalent(new[] { stageChildEntity }, ChildRendererEntities(entities, stageEntity));
                    CollectionAssert.AreEquivalent(new[] { childMeshEntity }, ChildRendererEntities(entities, childActorEntity));
                    CollectionAssert.AreEquivalent(new[] { externalMeshEntity }, ChildRendererEntities(entities, externalActorEntity));
                    using var world = new World("TlDisjointTintRuntime");
                    TlPreview.InstallSystems(world);
                    var live = world.EntityManager;
                    using (var all = entities.UniversalQuery.ToEntityArray(Allocator.Temp))
                        TimelineTicks.CopyEntitiesFrom(live, entities, all);
                    var init = world.GetExistingSystemManaged<InitializationSystemGroup>();
                    var group = world.GetExistingSystemManaged<global::Tl.TlSimulationGroup>();
                    for (var frame = 0; frame < 5; frame++)
                    {
                        world.SetTime(new Unity.Core.TimeData(frame / 60.0, 1f / 60f));
                        init.Update();
                        group.Update();
                        live.CompleteAllTrackedJobs();
                    }
                    AssertNear(new float4(1f, 0f, 0f, 1f), live.GetComponentData<URPMaterialPropertyBaseColor>(EntityNamed(live, stageChildMesh.name)).Value);
                    AssertNear(new float4(0f, 0f, 1f, 1f), live.GetComponentData<URPMaterialPropertyBaseColor>(EntityNamed(live, childMesh.name)).Value);
                    AssertNear(new float4(0f, 1f, 0f, 1f), live.GetComponentData<URPMaterialPropertyBaseColor>(EntityNamed(live, externalMesh.name)).Value);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(director2Go);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(hero);
                if (stage != null) UnityEngine.Object.DestroyImmediate(stage);
                if (heroTimeline != null) UnityEngine.Object.DestroyImmediate(heroTimeline);
                if (stageTimeline != null) UnityEngine.Object.DestroyImmediate(stageTimeline);
                if (externalTimeline != null) UnityEngine.Object.DestroyImmediate(externalTimeline);
            }
        }

        [Test]
        public void IncrementalTintRebindAndRemovalCleansUpOnlyMotionAddedComponents()
        {
            GameObject actorA = null;
            GameObject actorB = null;
            try
            {
                _timeline = MakeTintTimeline("RebindTint", ("Tint", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)));
                var track = _timeline.GetOutputTracks().OfType<TlTrack>().Single();
                _made = new GameObject("Owner");
                var director = _made.AddComponent<PlayableDirector>();
                director.playableAsset = _timeline;
                actorA = new GameObject("ActorA");
                var meshA1 = MakeMeshChild(actorA.transform, "MeshA1");
                var meshA2 = MakeMeshChild(actorA.transform, "MeshA2");
                var authored = meshA2.AddComponent<URPMaterialPropertyBaseColorAuthoring>();
                authored.color = Color.green;
                var authoredLinear = new float4(Color.green.linear.r, Color.green.linear.g, Color.green.linear.b, Color.green.linear.a);
                actorB = new GameObject("ActorB");
                var meshB1 = MakeMeshChild(actorB.transform, "MeshB1");
                director.SetGenericBinding(track, actorA);

                using var baked = new Baked(_made, actorA, actorB);
                var world = baked.World;
                var entities = world.EntityManager;
                var owner = baked.Single<TlBoundActor>();
                var entityA = EntityNamed(entities, "ActorA");
                var entityA1 = EntityNamed(entities, meshA1.name);
                var entityA2 = EntityNamed(entities, meshA2.name);
                var entityB = EntityNamed(entities, "ActorB");
                var entityB1 = EntityNamed(entities, meshB1.name);
                var source = baked.Single<TlBoundSlot>();
                CollectionAssert.AreEquivalent(new[] { entityA1, entityA2 }, ChildRendererEntities(entities, entityA));
                Assert.IsTrue(entities.HasComponent<TlPacks.Motion.Editor.MotionTintBaseColorAdded>(entityA1));
                Assert.IsFalse(entities.HasComponent<TlPacks.Motion.Editor.MotionTintBaseColorAdded>(entityA2));
                AssertNear(authoredLinear, entities.GetComponentData<URPMaterialPropertyBaseColor>(entityA2).Value);

                var motionCleanup = world.CreateSystem<TlPacks.Motion.Editor.MotionTintCleanupSystem>();
                var boundCleanup = world.CreateSystem<TlBoundCleanupSystem>();
                var bind = world.CreateSystem<TlBoundPlayerBakingSystem>();
                var motionBake = world.CreateSystem<TlPacks.Motion.Editor.MotionBakingSystem>();

                motionCleanup.Update(world.Unmanaged);
                boundCleanup.Update(world.Unmanaged);
                Assert.IsFalse(entities.HasBuffer<TlPacks.Motion.TintedChildRenderer>(entityA));
                Assert.IsFalse(entities.HasComponent<URPMaterialPropertyBaseColor>(entityA));
                Assert.IsFalse(entities.HasComponent<URPMaterialPropertyBaseColor>(entityA1));
                Assert.IsTrue(entities.HasComponent<URPMaterialPropertyBaseColor>(entityA2));
                AssertNear(authoredLinear, entities.GetComponentData<URPMaterialPropertyBaseColor>(entityA2).Value);

                entities.SetComponentData(source, new TlBoundPlayer { Target = entityB, Owner = owner });
                var boundActors = entities.GetBuffer<TlBoundActor>(owner);
                boundActors[0] = new TlBoundActor { Target = entityB };
                var bound = entities.GetBuffer<TlPacks.Motion.Editor.BoundRendererToTint>(owner);
                bound.Clear();
                bound.Add(new TlPacks.Motion.Editor.BoundRendererToTint { Actor = entityB, Renderer = entityB1, Depth = 1 });
                bind.Update(world.Unmanaged);
                motionBake.Update(world.Unmanaged);
                Assert.IsFalse(entities.HasBuffer<TlPacks.Motion.TintedChildRenderer>(entityA));
                Assert.IsFalse(entities.HasComponent<URPMaterialPropertyBaseColor>(entityA1));
                AssertNear(authoredLinear, entities.GetComponentData<URPMaterialPropertyBaseColor>(entityA2).Value);
                CollectionAssert.AreEquivalent(new[] { entityB1 }, ChildRendererEntities(entities, entityB));
                Assert.IsTrue(entities.HasComponent<URPMaterialPropertyBaseColor>(entityB1));
                Assert.IsTrue(entities.HasComponent<TlPacks.Motion.Editor.MotionTintBaseColorAdded>(entityB1));

                motionCleanup.Update(world.Unmanaged);
                boundCleanup.Update(world.Unmanaged);
                entities.DestroyEntity(source);
                entities.RemoveComponent<TlPacks.Motion.Editor.BoundRendererToTint>(owner);
                bind.Update(world.Unmanaged);
                motionBake.Update(world.Unmanaged);
                Assert.IsFalse(entities.HasBuffer<TlPacks.Motion.TintedChildRenderer>(entityB));
                Assert.IsFalse(entities.HasComponent<URPMaterialPropertyBaseColor>(entityB));
                Assert.IsFalse(entities.HasComponent<URPMaterialPropertyBaseColor>(entityB1));
                AssertNear(authoredLinear, entities.GetComponentData<URPMaterialPropertyBaseColor>(entityA2).Value);
            }
            finally
            {
                if (actorA != null) UnityEngine.Object.DestroyImmediate(actorA);
                if (actorB != null) UnityEngine.Object.DestroyImmediate(actorB);
            }
        }

        [Test]
        public void PrefabAssetWithBoundTintActorRemapsChildRenderersPerInstantiatedCopy()
        {
            var folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "TlTintPrefab" + Guid.NewGuid().ToString("N")));
            GameObject source = null;
            GameObject first = null;
            GameObject second = null;
            try
            {
                var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
                AssetDatabase.CreateAsset(timeline, folder + "/Tint.playable");
                var track = timeline.CreateTrack<TlTrack>(null, "Tint");
                track.Template = new Tl_Pack_Motion_TintClip_TlData();
                track.CreateClip<TlClip>().duration = 1;
                source = new GameObject("Owner");
                var actor = new GameObject("Actor");
                actor.transform.SetParent(source.transform, false);
                var body = MakeMeshChild(actor.transform, "BodyMesh");
                body.transform.localPosition = new Vector3(1f, 2f, 3f);
                var director = source.AddComponent<PlayableDirector>();
                director.playOnAwake = false;
                director.playableAsset = timeline;
                director.SetGenericBinding(track, actor);
                EditorUtility.SetDirty(track);
                EditorUtility.SetDirty(track.GetClips().Single().asset);
                EditorUtility.SetDirty(timeline);
                AssetDatabase.SaveAssets();
                var path = folder + "/Owner.prefab";
                PrefabUtility.SaveAsPrefabAsset(source, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                first = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                second = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                foreach (var instance in new[] { first, second })
                {
                    var copy = instance.GetComponent<PlayableDirector>();
                    var copyTrack = ((TimelineAsset)copy.playableAsset).GetOutputTracks().OfType<TlTrack>().Single();
                    Assert.AreSame(instance.transform.Find("Actor").gameObject, copy.GetGenericBinding(copyTrack));
                }
                using var baked = new Baked(first, second);
                var entities = baked.World.EntityManager;
                using var actorQuery = entities.CreateEntityQuery(ComponentType.ReadOnly<Tint>(), ComponentType.ReadOnly<TlTimelineSet>());
                using var actors = actorQuery.ToEntityArray(Allocator.Temp);
                Assert.AreEqual(2, actors.Length);
                using var owners = entities.CreateEntityQuery(ComponentType.ReadOnly<TlBoundActor>());
                using var roots = owners.ToEntityArray(Allocator.Temp);
                Assert.AreEqual(2, roots.Length);
                CollectionAssert.AreEquivalent(actors.ToArray(), roots.ToArray().Select(root => entities.GetBuffer<TlBoundActor>(root)[0].Target));
                var firstChildren = ChildRendererEntities(entities, actors[0]);
                var secondChildren = ChildRendererEntities(entities, actors[1]);
                Assert.AreEqual(1, firstChildren.Length);
                Assert.AreEqual(1, secondChildren.Length);
                Assert.AreNotEqual(firstChildren[0], secondChildren[0]);
                Assert.AreEqual(actors[0], entities.GetComponentData<Parent>(firstChildren[0]).Value);
                Assert.AreEqual(actors[1], entities.GetComponentData<Parent>(secondChildren[0]).Value);
            }
            finally
            {
                if (first != null) UnityEngine.Object.DestroyImmediate(first);
                if (second != null) UnityEngine.Object.DestroyImmediate(second);
                if (source != null) UnityEngine.Object.DestroyImmediate(source);
                AssetDatabase.DeleteAsset(folder);
            }
        }
#endif

        [Test]
        public void ScrubbingTintOnSeparateActorTintsChildMeshesAndPrefabInstanceWithoutLeakingToDirector()
        {
            var folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "TlTintScrub" + Guid.NewGuid().ToString("N")));
            GameObject actor = null;
            GameObject prefabSource = null;
            GameObject prefabInstance = null;
            Material sharedActorMaterial = null;
            Material sharedPropMaterial = null;
            try
            {
                _timeline = MakeTintTimeline("ScrubTint",
                    ("ActorTint", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)),
                    ("PropTint", 0.0, 1.0, new Rgba(0f, 0f, 1f, 1f), new Rgba(0f, 0f, 1f, 1f)));
                var tracks = _timeline.GetOutputTracks().OfType<TlTrack>().ToArray();
                _made = MakeMeshRoot("Stage");
                var director = _made.AddComponent<PlayableDirector>();
                director.playableAsset = _timeline;
                director.playOnAwake = true;
                var stageRenderer = _made.GetComponent<Renderer>();
                var templateMaterial = stageRenderer.sharedMaterial;
                sharedActorMaterial = new Material(templateMaterial) { name = "SharedActorMat", color = Color.white };
                sharedPropMaterial = new Material(templateMaterial) { name = "SharedPropMat", color = Color.white };
                if (sharedActorMaterial.HasProperty("_BaseColor"))
                    sharedActorMaterial.SetColor("_BaseColor", Color.white);
                if (sharedPropMaterial.HasProperty("_BaseColor"))
                    sharedPropMaterial.SetColor("_BaseColor", Color.white);
                AssetDatabase.CreateAsset(sharedPropMaterial, folder + "/SharedPropMat.mat");
                AssetDatabase.SaveAssets();
                sharedPropMaterial = AssetDatabase.LoadAssetAtPath<Material>(folder + "/SharedPropMat.mat");
                var stageColorBefore = templateMaterial.color;
                actor = new GameObject("Actor");
                var body = MakeMeshChild(actor.transform, "Body", sharedActorMaterial);
                var head = MakeMeshChild(actor.transform, "Head", sharedActorMaterial);
                var arm = new GameObject("Arm");
                arm.transform.SetParent(actor.transform, false);
                var hand = MakeMeshChild(arm.transform, "Hand", sharedActorMaterial);
                var existingBlock = new MaterialPropertyBlock();
                existingBlock.SetColor("_BaseColor", Color.green);
                var headRenderer = head.GetComponent<Renderer>();
                headRenderer.SetPropertyBlock(existingBlock);

                prefabSource = new GameObject("PropPrefab");
                MakeMeshChild(prefabSource.transform, "Hull", sharedPropMaterial).transform.localPosition = new Vector3(1f, 2f, 3f);
                MakeMeshChild(prefabSource.transform, "Turret", sharedPropMaterial);
                var prefabPath = folder + "/Prop.prefab";
                PrefabUtility.SaveAsPrefabAsset(prefabSource, prefabPath);
                AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceSynchronousImport);
                UnityEngine.Object.DestroyImmediate(prefabSource);
                prefabSource = null;
                prefabInstance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
                sharedPropMaterial = AssetDatabase.LoadAssetAtPath<Material>(folder + "/SharedPropMat.mat");
                var hullRenderer = prefabInstance.transform.Find("Hull").GetComponent<Renderer>();
                var turretRenderer = prefabInstance.transform.Find("Turret").GetComponent<Renderer>();
                var importedMaterial = hullRenderer.sharedMaterial;
                Assert.AreEqual(sharedPropMaterial.GetEntityId(), importedMaterial.GetEntityId());
                Assert.AreSame(importedMaterial, turretRenderer.sharedMaterial);
                var localPose = hullRenderer.transform.localPosition;
                director.SetGenericBinding(tracks[0], actor);
                director.SetGenericBinding(tracks[1], prefabInstance);

                AnimationMode.StartAnimationMode();
                try
                {
                    director.time = 0.5;
                    director.Evaluate();
                    var bodyRenderer = body.GetComponent<Renderer>();
                    var handRenderer = hand.GetComponent<Renderer>();
                    AssertColorNear(Color.red, PropertyBlockColor(bodyRenderer));
                    AssertColorNear(Color.red, PropertyBlockColor(headRenderer));
                    AssertColorNear(Color.red, PropertyBlockColor(handRenderer));
                    AssertColorNear(Color.blue, PropertyBlockColor(hullRenderer));
                    AssertColorNear(Color.blue, PropertyBlockColor(turretRenderer));
                    Assert.IsFalse(stageRenderer.HasPropertyBlock());
                    Assert.AreEqual(localPose, hullRenderer.transform.localPosition);
                    Assert.AreSame(sharedActorMaterial, bodyRenderer.sharedMaterial);
                    Assert.AreSame(importedMaterial, hullRenderer.sharedMaterial);
                    Assert.AreSame(importedMaterial, turretRenderer.sharedMaterial);
                    AssertColorNear(Color.white, sharedActorMaterial.color);
                    AssertColorNear(Color.white, sharedPropMaterial.color);
                    AssertColorNear(stageColorBefore, stageRenderer.sharedMaterial.color);
                    var rebuilds = TlPacks.Motion.Editor.MotionTintPreview.CacheRebuildCount;
                    director.time = 0.6;
                    director.Evaluate();
                    director.time = 0.7;
                    director.Evaluate();
                    Assert.AreEqual(rebuilds, TlPacks.Motion.Editor.MotionTintPreview.CacheRebuildCount);
                }
                finally
                {
                    AnimationMode.StopAnimationMode();
                    TlPreview.Clear();
                }
                Assert.IsFalse(body.GetComponent<Renderer>().HasPropertyBlock());
                Assert.IsFalse(hand.GetComponent<Renderer>().HasPropertyBlock());
                Assert.IsFalse(hullRenderer.HasPropertyBlock());
                Assert.IsFalse(turretRenderer.HasPropertyBlock());
                Assert.IsTrue(headRenderer.HasPropertyBlock());
                AssertColorNear(Color.green, PropertyBlockColor(headRenderer));
            }
            finally
            {
                if (actor != null) UnityEngine.Object.DestroyImmediate(actor);
                if (prefabSource != null) UnityEngine.Object.DestroyImmediate(prefabSource);
                if (prefabInstance != null) UnityEngine.Object.DestroyImmediate(prefabInstance);
                if (sharedActorMaterial != null) UnityEngine.Object.DestroyImmediate(sharedActorMaterial);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        [Test]
        public void ScrubbingTintHandlesDirectorUnderActorAndNestedBoundActorsWithoutLeak()
        {
            var hero = new GameObject("Hero");
            TimelineAsset heroTimeline = null;
            TimelineAsset stageTimeline = null;
            GameObject stage = null;
            try
            {
                heroTimeline = MakeTintTimeline("HeroScrub", ("Hero", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)));
                var heroTrack = heroTimeline.GetOutputTracks().OfType<TlTrack>().Single();
                var body = MakeMeshChild(hero.transform, "Body");
                var head = MakeMeshChild(hero.transform, "Head");
                var actionDirGo = MakeMeshChild(hero.transform, "ActionDirector");
                var actionDirector = actionDirGo.AddComponent<PlayableDirector>();
                actionDirector.playableAsset = heroTimeline;
                actionDirector.playOnAwake = true;
                actionDirector.SetGenericBinding(heroTrack, hero);

                stageTimeline = MakeTintTimeline("StageScrub",
                    ("Stage", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)),
                    ("Child", 0.0, 1.0, new Rgba(0f, 0f, 1f, 1f), new Rgba(0f, 0f, 1f, 1f)));
                var stageTracks = stageTimeline.GetOutputTracks().OfType<TlTrack>().ToArray();
                stage = MakeMeshRoot("Stage");
                var stageDirector = stage.AddComponent<PlayableDirector>();
                stageDirector.playableAsset = stageTimeline;
                stageDirector.playOnAwake = true;
                var childActor = new GameObject("ChildActor");
                childActor.transform.SetParent(stage.transform, false);
                var childBody = MakeMeshChild(childActor.transform, "ChildBody");
                var childHead = MakeMeshChild(childActor.transform, "ChildHead");
                stageDirector.SetGenericBinding(stageTracks[1], childActor);

                AnimationMode.StartAnimationMode();
                try
                {
                    actionDirector.time = 0.5;
                    actionDirector.Evaluate();
                    AssertColorNear(Color.red, PropertyBlockColor(body.GetComponent<Renderer>()));
                    AssertColorNear(Color.red, PropertyBlockColor(head.GetComponent<Renderer>()));
                    Assert.IsFalse(actionDirGo.GetComponent<Renderer>().HasPropertyBlock());

                    stageDirector.time = 0.5;
                    stageDirector.Evaluate();
                    AssertColorNear(Color.red, PropertyBlockColor(stage.GetComponent<Renderer>()));
                    AssertColorNear(Color.blue, PropertyBlockColor(childBody.GetComponent<Renderer>()));
                    AssertColorNear(Color.blue, PropertyBlockColor(childHead.GetComponent<Renderer>()));
                }
                finally
                {
                    AnimationMode.StopAnimationMode();
                    TlPreview.Clear();
                }
                Assert.IsFalse(body.GetComponent<Renderer>().HasPropertyBlock());
                Assert.IsFalse(head.GetComponent<Renderer>().HasPropertyBlock());
                Assert.IsFalse(stage.GetComponent<Renderer>().HasPropertyBlock());
                Assert.IsFalse(childBody.GetComponent<Renderer>().HasPropertyBlock());
                Assert.IsFalse(childHead.GetComponent<Renderer>().HasPropertyBlock());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(hero);
                if (stage != null) UnityEngine.Object.DestroyImmediate(stage);
                if (heroTimeline != null) UnityEngine.Object.DestroyImmediate(heroTimeline);
                if (stageTimeline != null) UnityEngine.Object.DestroyImmediate(stageTimeline);
            }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator DestroyedDirectorReleasesLiveActorWithoutEndingAnimationMode()
        {
            _timeline = MakeTintTimeline("ReleaseTint", ("Release", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)));
            _made = new GameObject("Owner");
            var director = _made.AddComponent<PlayableDirector>();
            director.playableAsset = _timeline;
            director.playOnAwake = true;
            var actor = MakeMeshRoot("DetachedActor");
            var renderer = actor.GetComponent<Renderer>();
            director.SetGenericBinding(_timeline.GetOutputTracks().Single(), actor);
            AnimationMode.StartAnimationMode();
            try
            {
                director.time = 0.4;
                director.Evaluate();
                AssertColorNear(Color.red, PropertyBlockColor(renderer));
                UnityEngine.Object.DestroyImmediate(_made);
                for (var attempt = 0; attempt < 5 && renderer.HasPropertyBlock(); attempt++)
                    yield return null;
                Assert.IsTrue(AnimationMode.InAnimationMode());
                Assert.IsFalse(renderer.HasPropertyBlock());
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                TlPreview.Clear();
                UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void AnotherDirectorsNestedActorKeepsItsOwnPreviewAndOriginalProperties()
        {
            _timeline = MakeTintTimeline("Outer", ("Outer", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)));
            _made = MakeMeshRoot("Stage");
            var outer = _made.AddComponent<PlayableDirector>();
            outer.playableAsset = _timeline;
            outer.playOnAwake = true;
            var actor = new GameObject("External");
            actor.transform.SetParent(_made.transform, false);
            var body = MakeMeshChild(actor.transform, "ExternalBody").GetComponent<Renderer>();
            var initial = new MaterialPropertyBlock();
            initial.SetColor("_BaseColor", Color.green);
            body.SetPropertyBlock(initial);
            var other = new GameObject("Other").AddComponent<PlayableDirector>();
            var timeline = MakeTintTimeline("Inner", ("Inner", 0.0, 1.0, new Rgba(0f, 0f, 1f, 1f), new Rgba(0f, 0f, 1f, 1f)));
            try
            {
                other.playableAsset = timeline;
                other.playOnAwake = true;
                other.SetGenericBinding(timeline.GetOutputTracks().OfType<TlTrack>().Single(), actor);
                CollectionAssert.AreEqual(new[] { _made.GetComponent<Renderer>() }, TlPacks.Motion.Editor.MotionTintPreview.RenderersTintedBy(outer));
                AnimationMode.StartAnimationMode();
                other.time = 0.3;
                other.Evaluate();
                AssertColorNear(Color.blue, PropertyBlockColor(body));
                outer.time = 0.4;
                outer.Evaluate();
                AssertColorNear(Color.red, PropertyBlockColor(_made.GetComponent<Renderer>()));
                AssertColorNear(Color.blue, PropertyBlockColor(body));
                TlPreview.Clear();
                AssertColorNear(Color.green, PropertyBlockColor(body));
                Assert.IsFalse(_made.GetComponent<Renderer>().HasPropertyBlock());
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                TlPreview.Clear();
                UnityEngine.Object.DestroyImmediate(other.gameObject);
                UnityEngine.Object.DestroyImmediate(timeline);
            }
        }

        [Test]
        public void ScrubbingTintRestoresOwnershipAcrossRebindUndoDisableDeleteAndBeforeClip()
        {
            GameObject actorA = null;
            GameObject actorB = null;
            try
            {
                _timeline = MakeTintTimeline("LifecycleTint", ("Tint", 0.25, 0.75, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)));
                var track = _timeline.GetOutputTracks().OfType<TlTrack>().Single();
                _made = MakeMeshRoot("Stage");
                var director = _made.AddComponent<PlayableDirector>();
                director.playableAsset = _timeline;
                director.playOnAwake = true;
                var stageRenderer = _made.GetComponent<Renderer>();
                actorA = new GameObject("ActorA");
                var bodyA = MakeMeshChild(actorA.transform, "BodyA");
                var headA = MakeMeshChild(actorA.transform, "HeadA");
                actorB = new GameObject("ActorB");
                var bodyB = MakeMeshChild(actorB.transform, "BodyB");
                var bodyARenderer = bodyA.GetComponent<Renderer>();
                var headARenderer = headA.GetComponent<Renderer>();
                var bodyBRenderer = bodyB.GetComponent<Renderer>();
                director.SetGenericBinding(track, actorA);

                AnimationMode.StartAnimationMode();
                try
                {
                    director.time = 0.5;
                    director.Evaluate();
                    AssertColorNear(Color.red, PropertyBlockColor(bodyARenderer));
                    AssertColorNear(Color.red, PropertyBlockColor(headARenderer));
                    Assert.IsFalse(stageRenderer.HasPropertyBlock());

                    Undo.IncrementCurrentGroup();
                    Undo.RecordObject(director, "Rebind Tint");
                    director.SetGenericBinding(track, actorB);
                    director.RebuildGraph();
                    director.time = 0.5;
                    director.Evaluate();
                    Assert.IsFalse(bodyARenderer.HasPropertyBlock());
                    Assert.IsFalse(headARenderer.HasPropertyBlock());
                    AssertColorNear(Color.red, PropertyBlockColor(bodyBRenderer));

                    Undo.PerformUndo();
                    director.RebuildGraph();
                    director.time = 0.5;
                    director.Evaluate();
                    Assert.IsFalse(bodyBRenderer.HasPropertyBlock());
                    AssertColorNear(Color.red, PropertyBlockColor(bodyARenderer));
                    AssertColorNear(Color.red, PropertyBlockColor(headARenderer));

                    headA.SetActive(false);
                    director.time = 0.55;
                    director.Evaluate();
                    Assert.IsFalse(headARenderer.HasPropertyBlock());
                    AssertColorNear(Color.red, PropertyBlockColor(bodyARenderer));

                    actorA.SetActive(false);
                    director.time = 0.6;
                    director.Evaluate();
                    Assert.IsFalse(bodyARenderer.HasPropertyBlock());
                    Assert.IsFalse(stageRenderer.HasPropertyBlock());

                    actorA.SetActive(true);
                    headA.SetActive(true);
                    director.time = 0.65;
                    director.Evaluate();
                    AssertColorNear(Color.red, PropertyBlockColor(bodyARenderer));
                    AssertColorNear(Color.red, PropertyBlockColor(headARenderer));

                    UnityEngine.Object.DestroyImmediate(headA);
                    headA = null;
                    director.time = 0.7;
                    director.Evaluate();
                    AssertColorNear(Color.red, PropertyBlockColor(bodyARenderer));

                    UnityEngine.Object.DestroyImmediate(actorA);
                    actorA = null;
                    director.time = 0.75;
                    director.Evaluate();
                    Assert.IsFalse(stageRenderer.HasPropertyBlock());

                    director.ClearGenericBinding(track);
                    director.RebuildGraph();
                    director.time = 0.5;
                    director.Evaluate();
                    AssertColorNear(Color.red, PropertyBlockColor(stageRenderer));
                    director.time = 0.0;
                    director.Evaluate();
                    Assert.IsFalse(stageRenderer.HasPropertyBlock());
                }
                finally
                {
                    AnimationMode.StopAnimationMode();
                    TlPreview.Clear();
                }
            }
            finally
            {
                if (actorA != null) UnityEngine.Object.DestroyImmediate(actorA);
                if (actorB != null) UnityEngine.Object.DestroyImmediate(actorB);
            }
        }

        [Test]
        public void TintTrackValidationReportsHelpfulMessagesForUnsupportedTargetsAndMaterials()
        {
            var created = new List<GameObject>();
            Material noBaseColor = null;
            Material defaultMat = null;
            try
            {
                _timeline = MakeTintTimeline("ValidateTint", ("Tint", 0.0, 1.0, new Rgba(1f, 0f, 0f, 1f), new Rgba(1f, 0f, 0f, 1f)));
                var track = _timeline.GetOutputTracks().OfType<TlTrack>().Single();
                _made = new GameObject("Director");
                var director = _made.AddComponent<PlayableDirector>();
                director.playableAsset = _timeline;

                var empty = Tracked("Empty");
                director.SetGenericBinding(track, empty);
                var message = TlTargetTrackEditor.Problem(director, track, out var missing);
                Assert.IsNull(missing);
                Assert.That(message, Does.Contain("Tint").And.Contain("Empty").And.Contain("Renderer"));

                var nestedOwner = Tracked("NestedOwner");
                var nestedDir = MakeMeshChild(nestedOwner.transform, "NestedDirector");
                nestedDir.AddComponent<PlayableDirector>();
                director.SetGenericBinding(track, nestedOwner);
                message = TlTargetTrackEditor.Problem(director, track, out missing);
                Assert.IsNull(missing);
                Assert.That(message, Does.Contain("no owned Renderer"));

                var ownDirector = MakeMeshRoot("OwnDirector");
                created.Add(ownDirector);
                ownDirector.AddComponent<PlayableDirector>();
                director.SetGenericBinding(track, ownDirector);
                message = TlTargetTrackEditor.Problem(director, track, out missing);
                Assert.IsNull(missing);
                Assert.That(message, Does.Contain("PlayableDirector").And.Contain("OwnDirector"));

                var disabled = MakeMeshRoot("DisabledMesh");
                created.Add(disabled);
                disabled.GetComponent<MeshRenderer>().enabled = false;
                director.SetGenericBinding(track, disabled);
                message = TlTargetTrackEditor.Problem(director, track, out missing);
                Assert.IsNull(missing);
                Assert.That(message, Does.Contain("no active enabled Renderer"));

                var sprite = Tracked("SpriteActor");
                sprite.AddComponent<SpriteRenderer>();
                director.SetGenericBinding(track, sprite);
                message = TlTargetTrackEditor.Problem(director, track, out missing);
                Assert.IsNull(missing);
                Assert.That(message, Does.Contain("SpriteRenderer").And.Contain("MeshRenderer"));

                var multi = MakeMeshRoot("MultiMat");
                created.Add(multi);
                defaultMat = multi.GetComponent<MeshRenderer>().sharedMaterial;
                multi.GetComponent<MeshRenderer>().sharedMaterials = new[] { defaultMat, defaultMat };
                director.SetGenericBinding(track, multi);
                message = TlTargetTrackEditor.Problem(director, track, out missing);
                Assert.IsNull(missing);
                Assert.That(message, Does.Contain("multi-material").And.Contain("MeshRenderer"));

                var shader = Shader.Find("Unlit/Texture") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Sprites/Default");
                Assert.IsNotNull(shader);
                noBaseColor = new Material(shader) { name = "NoBaseColorMat" };
                Assert.IsFalse(noBaseColor.HasProperty("_BaseColor"));
                var wrongMat = MakeMeshRoot("WrongMat");
                created.Add(wrongMat);
                wrongMat.GetComponent<MeshRenderer>().sharedMaterial = noBaseColor;
                director.SetGenericBinding(track, wrongMat);
                message = TlTargetTrackEditor.Problem(director, track, out missing);
                Assert.IsNull(missing);
#if !TL_URP
                Assert.That(message, Does.Contain("Universal RP"));
#else
                var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                if (pipeline == null)
                    Assert.That(message, Does.Contain("Built-in Render Pipeline"));
                else if (!pipeline.GetType().Name.Contains("Universal"))
                    Assert.That(message, Does.Contain("Universal RP"));
                else
                    Assert.That(message, Does.Contain("_BaseColor").And.Contain("NoBaseColorMat"));
#endif
            }
            finally
            {
                foreach (var go in created)
                    if (go != null)
                        UnityEngine.Object.DestroyImmediate(go);
                if (noBaseColor != null) UnityEngine.Object.DestroyImmediate(noBaseColor);
            }

            GameObject Tracked(string name)
            {
                var go = new GameObject(name);
                created.Add(go);
                return go;
            }
        }

        static TimelineAsset MakeTintTimeline(string name, params (string trackName, double start, double duration, Rgba from, Rgba to)[] tracks)
        {
            var asset = ScriptableObject.CreateInstance<TimelineAsset>();
            asset.name = name;
            foreach (var entry in tracks)
            {
                var track = asset.CreateTrack<TlTrack>(null, entry.trackName);
                track.Template = new Tl_Pack_Motion_TintClip_TlData();
                var clip = track.CreateClip<TlClip>();
                clip.start = entry.start;
                clip.duration = entry.duration;
                var data = (Tl_Pack_Motion_TintClip_TlData)((TlClip)clip.asset).Data;
                data.From = entry.from;
                data.To = entry.to;
                data.Ease = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            }
            return asset;
        }

        static GameObject MakeMeshRoot(string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject MakeMeshChild(Transform parent, string name, Material material = null)
        {
            var go = MakeMeshRoot(name);
            go.transform.SetParent(parent, false);
            if (material != null)
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static Entity EntityNamed(EntityManager entities, string name)
        {
            using var all = entities.UniversalQuery.ToEntityArray(Allocator.Temp);
            foreach (var entity in all)
                if (entities.GetName(entity) == name)
                    return entity;
            Assert.Fail("Entity not found: " + name);
            return Entity.Null;
        }

        static Entity[] ChildRendererEntities(EntityManager entities, Entity actor)
        {
            if (!entities.HasBuffer<TlPacks.Motion.TintedChildRenderer>(actor))
                return Array.Empty<Entity>();
            var buffer = entities.GetBuffer<TlPacks.Motion.TintedChildRenderer>(actor, true);
            var result = new Entity[buffer.Length];
            for (var i = 0; i < buffer.Length; i++)
                result[i] = buffer[i].Renderer;
            return result;
        }

        static Color PropertyBlockColor(Renderer renderer)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            return block.GetColor("_BaseColor");
        }

        static void AssertColorNear(Color expected, Color actual, float tolerance = 0.01f)
            => Assert.Less(math.distance(new float4(expected.r, expected.g, expected.b, expected.a), new float4(actual.r, actual.g, actual.b, actual.a)), tolerance);

        static void AssertNear(float4 expected, float4 actual, float tolerance = 0.01f)
            => Assert.Less(math.distance(expected, actual), tolerance);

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
