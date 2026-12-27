using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEditor;
using Tl.Generated;
using Tl.Unity;
using Object = UnityEngine.Object;

namespace DirectorExample
{
    public class TlDirectorTests
    {
        [Test]
        public void VisibleSerializedWindowsScrubReversiblyWithoutWarmAllocations()
        {
            using var scene = new LiftScene();
            var root = scene.Root.AddComponent<MeshRenderer>();
            var child = new GameObject("Child");
            child.transform.SetParent(scene.Root.transform);
            var nested = child.AddComponent<MeshRenderer>();
            var authored = new GameObject("Hidden");
            authored.transform.SetParent(scene.Root.transform);
            var hidden = authored.AddComponent<MeshRenderer>();
            hidden.forceRenderingOff = true;
            var track = scene.Timeline.CreateTrack<TlTrack>(null, "Visible");
            track.Template = new Tl_Unity_Visible_TlData();
            var first = track.CreateClip<TlClip>();
            first.start = 0.25;
            first.duration = 0.5;
            var second = track.CreateClip<TlClip>();
            second.start = 0.5;
            second.duration = 0.5;
            var data = (Tl_Unity_Visible_TlData)((TlClip)first.asset).Data;
            data.TargetOnly = true;
            var copy = Object.Instantiate((TlClip)first.asset);
            try
            {
                var duplicate = (Tl_Unity_Visible_TlData)copy.Data;
                Assert.IsTrue(duplicate.TargetOnly);
                duplicate.TargetOnly = false;
                Assert.IsTrue(data.TargetOnly);
                Assert.IsFalse(((Tl_Unity_Visible_TlData)((TlClip)second.asset).Data).TargetOnly);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
            scene.Player.RebuildGraph();
            scene.At(0);
            Assert.IsTrue(root.forceRenderingOff);
            Assert.IsTrue(nested.forceRenderingOff);
            scene.At(15);
            Assert.IsFalse(root.forceRenderingOff);
            Assert.IsTrue(nested.forceRenderingOff);
            scene.At(30);
            Assert.IsFalse(nested.forceRenderingOff);
            scene.At(59);
            scene.At(29);
            Assert.IsTrue(nested.forceRenderingOff);
            Assert.IsTrue(hidden.forceRenderingOff);
            scene.At(30);
            scene.At(29);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var tick = 0; tick < 180; tick++)
                scene.At(tick % 60);
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, bytes);
            scene.At(5);
            Assert.IsTrue(root.forceRenderingOff);
            scene.Host.Stop();
            Assert.IsFalse(root.forceRenderingOff);
            Assert.IsFalse(nested.forceRenderingOff);
            Assert.IsTrue(hidden.forceRenderingOff);
        }

        [Test]
        public void ExplicitTargetSkipsDisabledAndDestroyedActorsAndClearRestoresLocalBinding()
        {
            using var scene = new LiftScene();
            using var other = new LiftScene();
            var track = scene.Timeline.GetOutputTracks().OfType<TlTrack>().Single();
            var target = new GameObject("Actor");
            try
            {
                Assert.AreSame(scene.Root, TlTrack.TargetOf(scene.Player, track));
                scene.Player.SetGenericBinding(track, target);
                Assert.AreSame(target, TlTrack.TargetOf(scene.Player, track));
                other.Player.playableAsset = scene.Timeline;
                Assert.AreSame(other.Root, TlTrack.TargetOf(other.Player, track));
                target.SetActive(false);
                Assert.IsNull(TlTrack.TargetOf(scene.Player, track));
                target.SetActive(true);
                Assert.AreSame(target, TlTrack.TargetOf(scene.Player, track));
                Object.DestroyImmediate(target);
                Assert.IsNull(TlTrack.TargetOf(scene.Player, track));
                scene.Player.ClearGenericBinding(track);
                Assert.AreSame(scene.Root, TlTrack.TargetOf(scene.Player, track));
            }
            finally
            {
                if (target != null) Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void AReopenedPrefabResolvesItsOwnTargetOnEachInstance()
        {
            var directory = AssetDatabase.CreateFolder("Assets", "TlTarget" + Guid.NewGuid().ToString("N"));
            var folder = AssetDatabase.GUIDToAssetPath(directory);
            var root = new GameObject("Owner");
            GameObject first = null;
            GameObject second = null;
            try
            {
                var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
                AssetDatabase.CreateAsset(timeline, folder + "/Shared.playable");
                var track = timeline.CreateTrack<TlTrack>(null, "Lift");
                track.Template = new Tl_Unity_Lift_TlData();
                track.CreateClip<TlClip>().duration = 1;
                EditorUtility.SetDirty(track);
                var target = new GameObject("Target");
                target.transform.SetParent(root.transform, false);
                var player = root.AddComponent<PlayableDirector>();
                player.playOnAwake = false;
                player.playableAsset = timeline;
                player.SetGenericBinding(track, target);
                AssetDatabase.SaveAssets();
                var path = folder + "/Director.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                first = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                second = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                foreach (var instance in new[] { first, second })
                {
                    var director = instance.GetComponent<PlayableDirector>();
                    var saved = ((TimelineAsset)director.playableAsset).GetOutputTracks().OfType<TlTrack>().Single();
                    Assert.AreSame(instance.transform.GetChild(0).gameObject, TlTrack.TargetOf(director, saved));
                }
            }
            finally
            {
                if (first != null) Object.DestroyImmediate(first);
                if (second != null) Object.DestroyImmediate(second);
                Object.DestroyImmediate(root);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        [Test]
        public void NativeBindingsSeparateTwoHeightTracksAndRestoreOnRebuildAndStop()
        {
            using var scene = new LiftScene();
            using var left = new LiftScene();
            using var right = new LiftScene();
            var first = scene.Timeline.GetOutputTracks().OfType<TlTrack>().Single();
            var second = scene.Timeline.CreateTrack<TlTrack>(null, "Height");
            second.Template = new Tl_Unity_Lift_TlData();
            var clip = second.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 2;
            ((TlClip)clip.asset).Data = new Tl_Unity_Lift_TlData { Height = 12 };
            scene.Player.SetGenericBinding(first, left.Root);
            scene.Player.SetGenericBinding(second, right.Root);
            scene.Player.RebuildGraph();
            scene.At(60);
            Assert.IsNull(scene.Host.BindingError);
            Assert.AreEqual(100f, left.Root.transform.localPosition.y);
            Assert.AreEqual(12f, right.Root.transform.localPosition.y);
            Assert.AreEqual(0f, scene.Root.transform.localPosition.y);
            Assert.AreEqual(7, left.Bell.Rings);
            Assert.AreEqual(3, scene.Bell.Rings);
            scene.Player.SetGenericBinding(first, scene.Root);
            scene.Player.RebuildGraph();
            scene.At(60);
            Assert.AreEqual(0f, left.Root.transform.localPosition.y);
            Assert.AreEqual(100f, scene.Root.transform.localPosition.y);
            Assert.AreEqual(12f, right.Root.transform.localPosition.y);
            scene.Host.Stop();
            Assert.AreEqual(0f, right.Root.transform.localPosition.y);
            Assert.AreEqual(0f, scene.Root.transform.localPosition.y);
        }

        [Test]
        public void InspectorEditRepairsMissingBindingAndRestoresReplacedTarget()
        {
            using var scene = new LiftScene();
            scene.At(52);
            var replacement = scene.Root.AddComponent<TlBellCounter>();
            var serialized = new SerializedObject(scene.Host);
            var receiver = serialized.FindProperty("bindings").GetArrayElementAtIndex(1);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("TlBinding<Bell>.*Entities"));
            Assign(null);
            Assert.That(scene.Host.BindingError, Does.Contain("Bell"));
            Assign(scene.Bell);
            Assert.IsNull(scene.Host.BindingError);
            Assert.AreEqual(3, scene.Bell.Rings);
            Assign(replacement);
            Assert.AreEqual(0, scene.Bell.Rings);
            Assert.AreEqual(3, replacement.Rings);
            scene.At(60);
            Assert.AreEqual(10, replacement.Rings);

            void Assign(TlBinding target)
            {
                receiver.objectReferenceValue = target;
                Assert.IsTrue(serialized.ApplyModifiedProperties());
                scene.At(52);
            }
        }

        [Test]
        public void MarkersWithoutAMixerExplainHowToActivatePlayback()
        {
            using var scene = new LiftScene();
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            try
            {
                timeline.CreateMarkerTrack();
                timeline.markerTrack.CreateMarker<TlMarker>(0).Data = new DirectorExample_Bell_TlMarkerData { Rings = 1 };
                scene.Host.Stop();
                scene.Player.playableAsset = timeline;
                Assert.That(scene.Host.BindingError, Does.Contain("unmuted Tl Track"));
                var track = timeline.CreateTrack<TlTrack>(null, "Muted");
                track.Template = new Tl_Unity_Lift_TlData();
                var clip = track.CreateClip<TlClip>();
                ((TlClip)clip.asset).Data = new Tl_Unity_Lift_TlData();
                track.muted = true;
                Assert.That(scene.Host.BindingError, Does.Contain("unmuted Tl Track"));
                track.muted = false;
                Assert.IsNull(scene.Host.BindingError);
                Object.DestroyImmediate(clip.asset);
                Object.DestroyImmediate(track);
                Object.DestroyImmediate((Object)timeline.markerTrack.GetMarker(0));
                Object.DestroyImmediate(timeline.markerTrack);
            }
            finally
            {
                Object.DestroyImmediate(timeline);
            }
        }

        [TestCase(TlEnd.Loop, 0)]
        [TestCase(TlEnd.Hold, 0)]
        [TestCase(TlEnd.Next, 0)]
        [TestCase(TlEnd.Stop, 2)]
        public void SettingsThatNeedTheEntityHostExplainTheDirectorClock(TlEnd end, int channel)
        {
            using var scene = new LiftScene();
            var settings = scene.Timeline.markerTrack.CreateMarker<TlTimelineSettings>(0);
            settings.End = end;
            settings.Channel = channel;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("End=.*Channel=.*wrap mode"));
            scene.Host.Bind(scene.Lift, scene.Bell);
            Assert.That(scene.Host.BindingError, Does.Contain($"End={end}, Channel={channel}"));
            Assert.AreEqual(-1, scene.Host.Tick);
        }

        [Test]
        public void ParameterChainCannotSilentlySampleTheLiteral()
        {
            using var scene = new LiftScene();
            var track = scene.Timeline.GetOutputTracks().OfType<TlTrack>().Single();
            var clip = (TlClip)track.GetClips().First().asset;
            ((Tl_Unity_Lift_TlData)clip.Data).Height_Param = "Altitude";
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Altitude.*Entities"));
            scene.Host.Bind(scene.Lift, scene.Bell);
            Assert.That(scene.Host.BindingError, Does.Contain("Altitude"));
        }

        [Test]
        public void FixedLengthWrapStopsBeforeTheCutEvenWhenAClipContinues()
        {
            using var scene = new LiftScene();
            scene.Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            scene.Timeline.fixedDuration = 1;
            scene.Timeline.markerTrack.CreateMarker<TlMarker>(59 / 60.0).Data = new DirectorExample_Bell_TlMarkerData { Rings = 11 };
            scene.Timeline.markerTrack.CreateMarker<TlMarker>(61 / 60.0).Data = new DirectorExample_Bell_TlMarkerData { Rings = 17 };
            scene.Player.extrapolationMode = DirectorWrapMode.Loop;
            scene.Player.RebuildGraph();
            scene.Host.Play();
            scene.At(57);
            var graph = scene.Player.playableGraph;
            graph.Play();
            graph.Evaluate(1f / 60f);
            Assert.AreEqual(58, scene.Host.Tick);
            var before = scene.Bell.Delivered;
            graph.Evaluate(4f / 60f);
            Assert.AreEqual(11, scene.Bell.Delivered - before);
            Assert.AreEqual(0, scene.Bell.Rings);
            Assert.That(scene.Host.Tick, Is.InRange(0, 3));
        }

        [Test]
        public void LoopDeliversTheLastMarkerBeforeResetting()
        {
            using var scene = new LiftScene();
            scene.Timeline.markerTrack.CreateMarker<TlMarker>(74 / 60.0).Data = new DirectorExample_Bell_TlMarkerData { Rings = 11 };
            scene.Player.extrapolationMode = DirectorWrapMode.Loop;
            scene.Player.RebuildGraph();
            scene.Host.Play();
            scene.At(72);
            var graph = scene.Player.playableGraph;
            graph.Play();
            graph.Evaluate(1f / 60f);
            Assert.AreEqual(73, scene.Host.Tick);
            var before = scene.Bell.Delivered;
            graph.Evaluate(4f / 60f);
            Assert.AreEqual(11, scene.Bell.Delivered - before);
            Assert.AreEqual(0, scene.Bell.Rings);
            Assert.That(scene.Host.Tick, Is.InRange(0, 3));
        }

        [Test]
        public void LongTrackReplaysEveryBoundaryAndMarkerWithoutWarmAllocations()
        {
            using var scene = new LiftScene();
            var track = scene.Timeline.CreateTrack<TlTrack>(null, "Long");
            track.Template = new Tl_Unity_Lift_TlData();
            for (var i = 0; i < 300; i++)
            {
                var clip = track.CreateClip<TlClip>();
                clip.start = i;
                clip.duration = 1;
                ((TlClip)clip.asset).Data = new Tl_Unity_Lift_TlData { Height = i };
                track.CreateMarker<TlMarker>(i).Data = new DirectorExample_Bell_TlMarkerData { Rings = 1 };
            }
            scene.Player.RebuildGraph();
            scene.At(17999);
            Assert.AreEqual(299, scene.Root.transform.localPosition.y);
            Assert.AreEqual(310, scene.Bell.Rings);
            scene.At(0);
            Assert.AreEqual(1, scene.Bell.Rings);
            var before = GC.GetAllocatedBytesForCurrentThread();
            scene.At(17998);
            scene.At(17999);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(17999, scene.Host.Tick);
            Assert.AreEqual(299, scene.Root.transform.localPosition.y);
            Assert.AreEqual(310, scene.Bell.Rings);
            Assert.AreEqual(0, allocated);
        }

        [Test]
        public void NativeScrubMatchesTheEcsFadeFixtureAtEveryBoundaryAndAfterRewind()
        {
            using var scene = new LiftScene();
            foreach (var tick in new[] { 0, 29, 30, 44, 45, 46, 52, 58, 59, 60, 74, 45, 29, 74 })
            {
                scene.At(tick);
                var expected = tick < 30 ? 0f : tick < 45 ? 10f : tick < 60 ? 10f + 90f * ((tick - 45) / 14f) : 100f;
                Assert.AreEqual(tick, scene.Host.Tick);
                Assert.AreEqual(expected, scene.Root.transform.localPosition.y);
                Assert.AreEqual(tick < 45 ? 0 : tick < 60 ? 3 : 10, scene.Bell.Rings);
            }
        }

        [Test]
        public void RebindingAndDestroyingTheOldTargetLeavesOneReceiver()
        {
            using var scene = new LiftScene();
            scene.At(52);
            var replacement = scene.Root.AddComponent<TlBellCounter>();
            scene.Host.Bind(scene.Lift, replacement);
            Assert.AreEqual(0, scene.Bell.Rings);
            Assert.AreEqual(3, replacement.Rings);
            Object.DestroyImmediate(scene.Bell);
            scene.At(60);
            scene.At(60);
            Assert.AreEqual(10, replacement.Rings);
            Object.DestroyImmediate(replacement);
            scene.At(62);
            Assert.AreEqual(62, scene.Host.Tick);
        }

        [Test]
        public void MissingBindingNamesTheTypeAndHostAndCanBeRepaired()
        {
            using var scene = new LiftScene();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("TlBinding<Bell>.*Entities"));
            scene.Host.Bind(scene.Lift);
            Assert.That(scene.Host.BindingError, Does.Contain("Bell"));
            scene.Host.Bind(scene.Lift, scene.Bell);
            scene.At(60);
            Assert.IsNull(scene.Host.BindingError);
            Assert.AreEqual(10, scene.Bell.Rings);
        }

        [Test]
        public void RootClockAndNativeStopRestoreTheCapturedPose()
        {
            using var scene = new LiftScene();
            scene.Root.transform.localPosition = Vector3.one;
            var graph = scene.Player.playableGraph;
            var root = graph.GetRootPlayable(0);
            root.SetTime(52 / 60.0);
            graph.Evaluate(0);
            Assert.AreEqual(52, scene.Host.Tick);
            Assert.AreEqual(56, scene.Root.transform.localPosition.y);
            root.SetTime(45 / 60.0);
            graph.Evaluate(0);
            graph.Evaluate(0);
            Assert.AreEqual(3, scene.Bell.Rings);
            Assert.AreEqual(11, scene.Root.transform.localPosition.y);
            scene.Player.Stop();
            Assert.AreEqual(-1, scene.Host.Tick);
            Assert.AreEqual(Vector3.one, scene.Root.transform.localPosition);
            Assert.AreEqual(0, scene.Bell.Rings);
        }

        [Test]
        public void TwoObjectsShareAnAssetAndSwitchIndependentlyWithFreshClipFields()
        {
            using var first = new LiftScene();
            using var second = new LiftScene();
            foreach (var track in second.Timeline.GetOutputTracks())
            {
                foreach (var clip in track.GetClips())
                    ((Tl_Unity_Lift_TlData)((TlClip)clip.asset).Data).Height = 12;
            }
            second.Player.playableAsset = first.Timeline;
            second.Player.RebuildGraph();
            first.At(74);
            second.At(52);
            Assert.AreEqual(55, second.Root.transform.localPosition.y);
            Assert.AreEqual(3, second.Bell.Rings);
            second.Player.playableAsset = second.Timeline;
            second.Player.RebuildGraph();
            second.At(30);
            Assert.AreEqual(12, second.Root.transform.localPosition.y);
            Assert.AreEqual(0, second.Bell.Rings);
            second.Host.Stop();
            Assert.AreEqual(100, first.Root.transform.localPosition.y);
            Assert.AreEqual(10, first.Bell.Rings);
        }

        [Test]
        public void StoppingWithADisabledReceiverClearsItsPreviousPass()
        {
            using var scene = new LiftScene();
            scene.At(52);
            Assert.AreEqual(3, scene.Bell.Rings);
            scene.Bell.enabled = false;
            scene.Host.Stop();
            Assert.AreEqual(0, scene.Bell.Rings);
            scene.Bell.enabled = true;
            scene.At(60);
            Assert.AreEqual(10, scene.Bell.Rings);
        }

        [Test]
        public void ADisabledBindingMissesMarkersAndAStoppedGraphReplaysFromZero()
        {
            using var scene = new LiftScene();
            scene.Bell.enabled = false;
            scene.At(52);
            Assert.AreEqual(0, scene.Bell.Rings);
            scene.Bell.enabled = true;
            scene.At(60);
            Assert.AreEqual(7, scene.Bell.Rings);
            scene.Host.Stop();
            scene.At(60);
            Assert.AreEqual(10, scene.Bell.Rings);
            scene.Player.RebuildGraph();
            scene.At(60);
            Assert.AreEqual(10, scene.Bell.Rings);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void WarmForwardAndBackwardDirectorSweeps(bool backwards, bool targeted)
        {
            using var scene = new LiftScene();
            using var actor = new LiftScene();
            if (targeted)
            {
                var track = scene.Timeline.GetOutputTracks().OfType<TlTrack>().Single();
                scene.Player.SetGenericBinding(track, actor.Root);
                scene.Player.RebuildGraph();
            }
            var receiver = targeted ? actor : scene;
            const int runs = 40;
            const int ticks = 75;
            var samples = new (int Tick, float Height, int DirectorRings, int ActorRings)[runs * ticks];
            var timer = new System.Diagnostics.Stopwatch();
            for (var i = 0; i < 3; i++)
                Sweep(0);
            var checksum = 0f;
            var before = GC.GetAllocatedBytesForCurrentThread();
            timer.Start();
            for (var i = 0; i < runs; i++)
                checksum += Sweep(i * ticks);
            timer.Stop();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            var expected = new (float Height, int DirectorRings, int ActorRings)[ticks];
            for (var tick = 0; tick < ticks; tick++)
            {
                var height = tick < 30 ? 0f : tick < 45 ? 10f : tick < 60 ? 10f + 90f * ((tick - 45) / 14f) : 100f;
                var globalRings = tick < 45 ? 0 : 3;
                var trackRings = tick < 60 ? 0 : 7;
                expected[tick] = (height, globalRings + (targeted ? 0 : trackRings), targeted ? trackRings : 0);
            }
            var expectedChecksum = 0f;
            for (var run = 0; run < runs; run++)
            {
                var subtotal = 0f;
                for (var step = 0; step < ticks; step++)
                {
                    var tick = backwards ? ticks - 1 - step : step;
                    var reference = expected[tick];
                    var actual = samples[run * ticks + step];
                    Assert.AreEqual(tick, actual.Tick);
                    Assert.AreEqual(reference.Height, actual.Height);
                    Assert.AreEqual(reference.DirectorRings, actual.DirectorRings);
                    Assert.AreEqual(reference.ActorRings, actual.ActorRings);
                    subtotal += reference.Height + (reference.DirectorRings + reference.ActorRings);
                }
                expectedChecksum += subtotal;
            }
            Assert.AreEqual(expectedChecksum, checksum);
            Assert.AreEqual(0f, (targeted ? scene : actor).Root.transform.localPosition.y);
            TestContext.WriteLine($"One director, one track, two clips, two markers, targeted={targeted}, backwards={backwards}, {runs} sweeps, 75 evaluations/sweep, {timer.Elapsed.TotalMilliseconds} ms, {allocated} managed bytes");
            Assert.AreEqual(0, allocated);

            float Sweep(int offset)
            {
                var total = 0f;
                for (var step = 0; step < ticks; step++)
                {
                    scene.At(backwards ? ticks - 1 - step : step);
                    var height = receiver.Root.transform.localPosition.y;
                    var directorRings = scene.Bell.Rings;
                    var actorRings = actor.Bell.Rings;
                    samples[offset + step] = (scene.Host.Tick, height, directorRings, actorRings);
                    total += height + (directorRings + actorRings);
                }
                return total;
            }
        }

        [Test]
        public void WarmDirector()
        {
            using var scene = new LiftScene();
            const int runs = 200;
            var timer = new System.Diagnostics.Stopwatch();
            for (var i = 0; i < 20; i++)
                Run(scene);
            var checksum = 0f;
            var before = GC.GetAllocatedBytesForCurrentThread();
            timer.Start();
            for (var i = 0; i < runs; i++)
                checksum += Run(scene);
            timer.Stop();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(165f * runs, checksum);
            TestContext.WriteLine($"One director, one track, two clips, two markers, {runs} runs: {timer.Elapsed.TotalMilliseconds} ms, {allocated} managed bytes");
            Assert.AreEqual(0, allocated);
        }

        [Test]
        public void TimelineMenuAndStudioWritePortableClipsAndMarkers()
        {
            var export = Type.GetType("Tl.Unity.Editor.TlExport, Tl.Unity.Tracks.Editor", true);
            var menus = export.GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
                .SelectMany(method => method.GetCustomAttributes<MenuItem>());
            Assert.IsTrue(menus.Any(menu => menu.menuItem == "Tl/Export"));
            using var scene = new LiftScene();
            scene.Timeline.name = "Lift";
            using var next = new LiftScene();
            next.Timeline.name = "Landing";
            scene.Timeline.markerTrack.CreateMarker<TlMarker>(1.1).Data = new DirectorExample_TimelineJump_TlMarkerData { Destination = next.Timeline };
            WriteStudioSelection(scene, scene.Timeline, next.Timeline);
        }

        [Test]
        public void StudioWritesSelectedHierarchyTimelines()
        {
            if (Type.GetType("Unity.Entities.World, Unity.Entities") != null)
                Assert.Ignore("GameObject hierarchy export runs in projects without Entities.");
            using var scene = new LiftScene();
            using var other = new LiftScene();
            scene.Timeline.name = "Lift";
            other.Timeline.name = "Other";
            WriteStudioSelection(scene, scene.Root);
        }

        static void WriteStudioSelection(LiftScene scene, Object selected, TimelineAsset linked = null)
        {
            if (Type.GetType("Studio.Authoring.IJsonExport, Studio.Authoring.Editor") == null)
                Assert.Ignore("Install Studio Authoring to test the Timeline JSON adapter.");
            var type = Type.GetType("Tl.Unity.Editor.Studio.TlTimelineJsonExport, Tl.Unity.Tracks.Editor.Studio", true);
            var adapter = Activator.CreateInstance(type);
            var canExport = type.GetProperty("CanExport").GetMethod.CreateDelegate<Func<bool>>(adapter);
            var write = type.GetMethod("Write").CreateDelegate<Action<string>>(adapter);
            var previous = Selection.objects;
            var directory = Path.Combine(Path.GetTempPath(), "tl-studio-" + Guid.NewGuid().ToString("N"));
            try
            {
                Selection.objects = new Object[] { scene.Root, scene.Timeline };
                Assert.IsFalse(canExport());
                Selection.objects = new[] { selected };
                Assert.IsTrue(canExport());
                write(directory);
                Assert.Throws<InvalidOperationException>(() => write(directory));
                var expected = linked == null ? new[] { "Lift.json" } : new[] { "Landing.json", "Lift.json" };
                CollectionAssert.AreEquivalent(expected.Append("tl.project.json"), Directory.GetFiles(directory).Select(path => Path.GetFileName(path)));
                using var project = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(directory, "tl.project.json")));
                var files = project.RootElement.GetProperty("timelines");
                CollectionAssert.AreEquivalent(expected, files.EnumerateArray().Select(file => file.GetString()));
                using var timeline = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(directory, "Lift.json")));
                var clips = timeline.RootElement.GetProperty("tracks")[0].GetProperty("clips");
                Assert.AreEqual(30, clips[0].GetProperty("start").GetInt32());
                Assert.AreEqual(100f, clips[1].GetProperty("data").GetProperty("Height").GetSingle());
                var markers = timeline.RootElement.GetProperty("markers");
                Assert.AreEqual(45, markers[0].GetProperty("tick").GetInt32());
                Assert.AreEqual(7, markers[1].GetProperty("data").GetProperty("Rings").GetInt32());
                if (linked != null)
                {
                    var asset = markers[2].GetProperty("data").GetProperty("Destination").GetProperty("Asset");
                    var guid = new UnityEngine.GUID(asset.GetProperty("X").GetUInt32(), asset.GetProperty("Y").GetUInt32(),
                        asset.GetProperty("Z").GetUInt32(), asset.GetProperty("W").GetUInt32());
                    Assert.AreEqual(UnityEngine.Hash128.Compute(linked.name).ToString(), guid.ToString());
                }
            }
            finally
            {
                Selection.objects = previous;
                if (Directory.Exists(directory))
                    Directory.Delete(directory, true);
            }
        }

        static float Run(LiftScene scene)
        {
            scene.At(0);
            scene.At(52);
            var middle = scene.Root.transform.localPosition.y;
            scene.At(74);
            return middle + scene.Root.transform.localPosition.y + scene.Bell.Rings;
        }
    }
}
