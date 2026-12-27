using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using System.Linq;
using System.Reflection;
using Tl.Generated;
using Tl.Unity;
using Tl.Unity.Editor;
using Unity.Core;
using Unity.Entities;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.TestTools;
using float3 = Tl.Mathematics.float3;

namespace Tl.Pack.Motion.Tests
{
    public class MotionSceneTests
    {
        const ulong CliHash = 8135196821926729955UL;

        [Test]
        public void TheTimelineCatalogIncludesEveryInstalledPackKind()
        {
            var registry = TimelineKindSets.Registry;
            var names = TlTimelinePacker.Catalog.Names;
            Assert.LessOrEqual(names.Count, 64);
            CollectionAssert.Contains(names, typeof(MotionPosition).FullName);
            for (var i = 0; i < registry.Count; i++)
                if (registry.SourceOf(i).StartsWith("Tl.Pack.", System.StringComparison.Ordinal))
                    CollectionAssert.Contains(names, registry[i].Name, registry.SourceOf(i));
        }

        static T Add<T>(TimelineAsset timeline, string menu, double start = 0) where T : TlClipData
        {
            var stub = TypeCache.GetTypesDerivedFrom<TlMenuTrack>().Single(type =>
                type.GetCustomAttribute<System.ComponentModel.DisplayNameAttribute>()?.DisplayName == menu);
            var helpers = typeof(TimelineEditor).Assembly.GetType("UnityEditor.Timeline.TimelineHelpers", true);
            var create = helpers.GetMethod("CreateTrack", BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(TimelineAsset), typeof(System.Type), typeof(TrackAsset), typeof(string) }, null);
            create.Invoke(null, new object[] { timeline, stub, null, null });
            var track = (TlTrack)timeline.GetRootTracks().Last();
            var clip = track.CreateClip<TlClip>();
            clip.start = start;
            clip.duration = 1;
            EditorUtility.SetDirty(clip.asset);
            return (T)((TlClip)clip.asset).Data;
        }

        static void WithTimeline(System.Action<TimelineAsset> author, System.Action<PlayableDirector> check)
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/MotionTest.playable");
            var root = new GameObject("Parent");
            try
            {
                var timeline = TlTimelines.CreateAsset();
                AssetDatabase.CreateAsset(timeline, path);
                author(timeline);
                EditorUtility.SetDirty(timeline);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var director = new GameObject("Player").AddComponent<PlayableDirector>();
                director.transform.SetParent(root.transform, false);
                director.transform.localPosition = new Vector3(10, 0, 3);
                root.transform.position = new Vector3(5, 2, -4);
                root.transform.rotation = Quaternion.Euler(0, 90, 0);
                root.transform.localScale = Vector3.one * 2;
                director.playableAsset = AssetDatabase.LoadAssetAtPath<TimelineAsset>(path);
                director.playOnAwake = true;
                check(director);
            }
            finally
            {
                TlPreview.Clear();
                Object.DestroyImmediate(root);
                AssetDatabase.DeleteAsset(path);
            }
        }

        static void At(PlayableDirector director, int tick, Vector3 local)
        {
            var sample = TlPreview.Evaluate(director, tick / 60.0);
            Assert.IsTrue(sample.Ran);
            Assert.AreEqual(tick, sample.Tick);
            Assert.Less(Vector3.Distance(local, sample.Position), 0.0001f);
        }

        static void Steps(TimelineAsset timeline)
        {
            foreach (var start in new[] { 0, 2 })
            {
                var step = Add<Tl_Pack_Motion_StepClip_TlData>(timeline, "Motion/Step", start);
                step.By = new float3(0, 0, 3);
            }
        }

        [Test]
        public void StepReplaysFromEachLocalRest()
        {
            WithTimeline(Steps, director =>
            {
                var rest = director.transform.localPosition;
                At(director, 0, rest);
                At(director, 59, rest + Vector3.forward * 3);
                At(director, 0, rest);
                At(director, 59, rest + Vector3.forward * 3);
                TlPreview.Clear();
                director.transform.localPosition = new Vector3(-7, 4, 2);
                At(director, 59, new Vector3(-7, 4, 5));
            });
        }

        [UnityTearDown]
        public System.Collections.IEnumerator LeavePlayMode()
        {
            if (EditorApplication.isPlaying)
                yield return new ExitPlayMode();
        }

        [UnityTest]
        public System.Collections.IEnumerator StepReanchorsInPlayMode()
        {
            yield return new EnterPlayMode();
            WithTimeline(Steps, director =>
            {
                using var blobs = new BlobAssetStore(128);
                using var baked = new World("Motion bake", WorldFlags.Editor);
                TlPreview.Bake(baked, director.transform.parent.gameObject, blobs);
                using var world = new World("Motion runtime");
                TlPreview.InstallSystems(world);
                var entities = world.EntityManager;
                using (var all = baked.EntityManager.UniversalQuery.ToEntityArray(global::Unity.Collections.Allocator.Temp))
                    TimelineTicks.CopyEntitiesFrom(entities, baked.EntityManager, all);
                using var query = entities.CreateEntityQuery(ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<global::Tl.Unity.Playback>());
                var row = query.GetSingletonEntity();
                var parent = entities.CreateEntity(typeof(LocalTransform), typeof(LocalToWorld));
                entities.SetComponentData(parent, LocalTransform.FromPositionRotationScale(new Vector3(5, 2, -4), Quaternion.Euler(0, 90, 0), 2));
                entities.SetComponentData(row, LocalTransform.FromPosition(new Vector3(10, 0, 3)));
                entities.AddComponentData(row, new Parent { Value = parent });
                var init = world.GetExistingSystemManaged<InitializationSystemGroup>();
                var group = world.GetExistingSystemManaged<TlSimulationGroup>();
                for (var frame = 0; frame < 200; frame++)
                {
                    world.SetTime(new TimeData(frame / 60.0, 1f / 60));
                    init.Update();
                    group.Update();
                    entities.CompleteAllTrackedJobs();
                    var transform = entities.GetComponentData<LocalTransform>(row);
                    if (frame == 85)
                    {
                        Assert.Less(Vector3.Distance(transform.Position, new Vector3(10, 0, 6)), 0.0001f);
                        transform.Position = new Vector3(16, 3, 11);
                        entities.SetComponentData(row, transform);
                    }
                    if (frame == 100)
                        Assert.Less(Vector3.Distance(transform.Position, new Vector3(16, 3, 11)), 0.0001f);
                }
                Assert.Less(Vector3.Distance(entities.GetComponentData<LocalTransform>(row).Position, new Vector3(16, 3, 14)), 0.0001f);
            });
        }

        [Test]
        public void NewMotionClipsRunFromStartToEndWithoutEditingEase()
        {
            WithTimeline(timeline =>
            {
                var move = Add<Tl_Pack_Motion_MoveClip_TlData>(timeline, "Motion/Move");
                move.From = new float3(6, 0, 3);
                move.To = new float3(6, 0, 6);
                var scale = Add<Tl_Pack_Motion_ScaleClip_TlData>(timeline, "Motion/Scale");
                Assert.AreEqual(new float3(1), scale.ToClip().From);
                Assert.AreEqual(new float3(2), scale.ToClip().To);
                var spin = Add<Tl_Pack_Motion_SpinClip_TlData>(timeline, "Motion/Spin");
                Assert.AreEqual(0f, spin.ToClip().FromYaw);
                Assert.AreEqual(90f, spin.ToClip().ToYaw);
                var tint = Add<Tl_Pack_Motion_TintClip_TlData>(timeline, "Motion/Tint");
                tint.From = new Rgba(1, 0, 0, 1);
                tint.To = new Rgba(0, 0, 1, 1);
            }, director =>
            {
                var timeline = (TimelineAsset)director.playableAsset;
                Assert.AreEqual(4, timeline.GetRootTracks().Count());
                foreach (var track in timeline.GetRootTracks())
                {
                    var data = ((TlClip)track.GetClips().Single().asset).Data;
                    var curve = (AnimationCurve)data.GetType().GetField("Ease").GetValue(data);
                    Assert.AreEqual(0f, curve.Evaluate(0), data.MenuName);
                    Assert.AreEqual(1f, curve.Evaluate(1), data.MenuName);
                    var sampled = TlCurveAuthoring.Sample(curve);
                    Assert.AreEqual(0f, sampled.Evaluate(0), data.MenuName);
                    Assert.AreEqual(1f, sampled.Evaluate(1), data.MenuName);
                }
                At(director, 0, new Vector3(6, 0, 3));
                At(director, 59, new Vector3(6, 0, 3 + 3 * (59f / 60)));
                At(director, 0, new Vector3(6, 0, 3));
            });
        }

        [Test]
        public void AStoredFallingEaseSurvivesImportAndBakesIdentically()
        {
            byte[] bytes = null;
            WithTimeline(timeline =>
            {
                var move = Add<Tl_Pack_Motion_MoveClip_TlData>(timeline, "Motion/Move");
                move.From = new float3(6, 0, 3);
                move.To = new float3(6, 0, 6);
                move.Ease = TlCurveAuthoring.Default();
                bytes = new byte[move.ClipSize];
                move.WriteClip(bytes, 0);
            }, director =>
            {
                var timeline = (TimelineAsset)director.playableAsset;
                var data = ((TlClip)timeline.GetRootTracks().Single().GetClips().Single().asset).Data;
                var saved = new byte[data.ClipSize];
                data.WriteClip(saved, 0);
                CollectionAssert.AreEqual(bytes, saved);
                At(director, 0, new Vector3(6, 0, 6));
                At(director, 59, new Vector3(6, 0, 6 - 3 * (59f / 60)));
            });
        }

        [Test]
        public void TheCrowdSceneGivesTheCliHashAndCheckpointsInUnity()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Pose).Assembly);
            var folder = package == null ? null : Path.Combine(package.resolvedPath, "..", "..", "demos", "crowd");
            if (folder == null || !File.Exists(Path.Combine(folder, "crowd.scene.json")))
                Assert.Ignore("the tl demos folder is not next to this pack");
            var library = File.ReadAllBytes(Path.Combine(folder, "crowd.tlib"));
            var data = global::Tl.Unity.Editor.TlSceneRunner.Read(File.ReadAllBytes(Path.Combine(folder, "crowd.scene.json")), library);
            var seen = new Dictionary<int, ulong>();
            var hash = global::Tl.Unity.Editor.TlSceneRunner.Run(data, library, 600, (step, h) => seen[step] = h);
            Assert.AreEqual(4483540017221611796UL, seen[150]);
            Assert.AreEqual(3023856772940684917UL, seen[300]);
            Assert.AreEqual(18173102685482712549UL, seen[450]);
            Assert.AreEqual(CliHash, hash);
        }
    }
}
