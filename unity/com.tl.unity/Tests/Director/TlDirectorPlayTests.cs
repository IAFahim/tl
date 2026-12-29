using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Tl;
using Tl.Generated;
using Tl.Unity;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

namespace DirectorExample
{
    public sealed class LiftScene : IDisposable
    {
        public readonly GameObject Root = new GameObject("Lift");
        public readonly TimelineAsset Timeline = ScriptableObject.CreateInstance<TimelineAsset>();
        public readonly PlayableDirector Player;
        public readonly TlDirector Host;
        public readonly TlLift Lift;
        public readonly TlBellCounter Bell;

        public LiftScene() : this(default) { }

        public LiftScene(Scene stage)
        {
            if (stage.IsValid()) SceneManager.MoveGameObjectToScene(Root, stage);
            var track = Timeline.CreateTrack<TlTrack>(null, "Height");
            track.Template = new Tl_Unity_Lift_TlData();
            Add(30, 10);
            Add(45, 100);
            Timeline.CreateMarkerTrack();
            Timeline.markerTrack.CreateMarker<TlMarker>(0.75).Data = new DirectorExample_Bell_TlMarkerData { Rings = 3 };
            track.CreateMarker<TlMarker>(1).Data = new DirectorExample_Bell_TlMarkerData { Rings = 7 };
            Player = Root.AddComponent<PlayableDirector>();
            Player.playOnAwake = false;
            Player.timeUpdateMode = DirectorUpdateMode.Manual;
            Player.playableAsset = Timeline;
            Lift = Root.AddComponent<TlLift>();
            Bell = Root.AddComponent<TlBellCounter>();
            Host = Root.AddComponent<TlDirector>();
            Host.Bind(Lift, Bell);

            void Add(int start, float height)
            {
                var clip = track.CreateClip<TlClip>();
                clip.start = start / 60.0;
                clip.duration = 0.5;
                ((TlClip)clip.asset).Data = new Tl_Unity_Lift_TlData { Height = height };
            }
        }

        public void At(int tick)
        {
            Player.time = tick / 60.0;
            Player.Evaluate();
        }

        public void Dispose()
        {
            if (Root != null) Object.DestroyImmediate(Root);
            foreach (var output in Timeline.GetOutputTracks())
            {
                foreach (var clip in output.GetClips())
                    Object.DestroyImmediate(clip.asset);
                foreach (var marker in output.GetMarkers())
                    Object.DestroyImmediate((Object)marker);
                Object.DestroyImmediate(output);
            }
            Object.DestroyImmediate(Timeline);
        }
    }

    public struct TimelineJump
    {
        public global::Tl.TlTimeline Destination;
    }

    public struct TimelineJumpMarker : global::Tl.IMarker<TimelineJump>
    {
    }

    public class TlDirectorPlayTests
    {
#if UNITY_EDITOR
        [Test]
        public void TickEndUsesTheBakedRateThroughGapsAfterTracksAndMarkers()
        {
            using var scene = new LiftScene();
            var receiver = scene.Root.AddComponent<PoseReceiver>();
            var track = scene.Timeline.CreateTrack<TlTrack>(null, "Pose");
            track.Template = new PoseData();
            var clip = track.CreateClip<TlClip>();
            clip.start = 0.75;
            clip.duration = 0.25;
            ((TlClip)clip.asset).Data = new PoseData();
            foreach (var row in scene.Timeline.GetOutputTracks().OfType<TlTrack>())
            {
                using var serialized = new UnityEditor.SerializedObject(row);
                serialized.FindProperty("bakedRate").intValue = 120;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            scene.Player.RebuildGraph();
            var trace = new TickTrace();
            scene.Bell.Clock = receiver.Clock = trace;
            var seen = new (int Applies, int Rings)[121];
            trace.Observe = tick => seen[tick] = (receiver.Applies, scene.Bell.Rings);
            scene.Host.Bind(scene.Lift, scene.Bell, receiver);
            scene.Host.Seek(1);
            scene.Host.Pause();
            scene.Host.Seek(1);
            scene.Host.Seek(1.001);
            Assert.AreEqual(1, trace.Starts);
            Assert.AreEqual(120u, trace.Rate);
            Assert.AreEqual(121, trace.Ends);
            Assert.AreEqual(0, trace.Errors);
            for (var tick = 0; tick <= 120; tick++)
            {
                Assert.AreEqual(Math.Clamp(tick - 89, 0, 30), seen[tick].Applies);
                Assert.AreEqual(tick < 90 ? 0 : tick < 120 ? 3 : 10, seen[tick].Rings);
            }
            scene.Host.Seek(0.75);
            Assert.AreEqual(1, trace.Resets);
            Assert.AreEqual(212, trace.Ends);
            Assert.AreEqual((1, 3), seen[90]);
            Assert.AreEqual(0, trace.Errors);
            scene.Host.Stop();
            Assert.AreEqual(1, trace.Releases);
        }

        [Test]
        public void LogicalApplyUsesTheDeliveringSequenceRateOnSharedAndReboundActors()
        {
            using var slow = new LiftScene();
            using var fast = new LiftScene();
            var shared = slow.Root.AddComponent<PoseReceiver>();
            var other = fast.Root.AddComponent<PoseReceiver>();
            Prepare(slow, 50);
            Prepare(fast, 120);
            Check(slow, shared, 50);
            Check(fast, shared, 120);
            Check(slow, shared, 50);
            Bind(slow, other, 50);
            Check(fast, shared, 120);
            Bind(slow, shared, 50);
            Check(fast, shared, 120);

            void Prepare(LiftScene scene, int rate)
            {
                var track = scene.Timeline.CreateTrack<TlTrack>(null, "Pose");
                track.Template = new PoseData();
                var clip = track.CreateClip<TlClip>();
                clip.start = 0;
                clip.duration = 2;
                ((TlClip)clip.asset).Data = new PoseData();
                foreach (var row in scene.Timeline.GetOutputTracks().OfType<TlTrack>())
                {
                    using var serialized = new UnityEditor.SerializedObject(row);
                    serialized.FindProperty("bakedRate").intValue = rate;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                scene.Host.Bind(scene.Lift, scene.Bell, shared);
            }

            static void Bind(LiftScene scene, PoseReceiver receiver, uint rate)
            {
                scene.Host.Bind(scene.Lift, scene.Bell, receiver);
                Assert.AreEqual(rate, receiver.AppliedRate);
                Assert.AreEqual(0.5, receiver.AppliedSeconds);
            }

            static void Check(LiftScene scene, PoseReceiver receiver, uint rate)
            {
                scene.Host.Seek(0);
                scene.Host.Seek(0.5);
                Assert.AreEqual(rate, receiver.AppliedRate);
                Assert.AreEqual(0.5, receiver.AppliedSeconds);
                Assert.AreEqual(0, receiver.Samples);
            }
        }
#endif

        [UnityTest]
        public IEnumerator ExplicitStopKeepsTheBindingChosenInItsResetCallback() => CheckStop(true, false);

        [UnityTest]
        public IEnumerator RawStopKeepsTheBindingChosenInItsResetCallback() => CheckStop(true, true);

        [UnityTest]
        public IEnumerator ExplicitStopReleasesTheRunningBindingOnce() => CheckStop(false, false);

        static IEnumerator CheckStop(bool rebind, bool raw)
        {
            using var scene = new LiftScene();
            var original = new TickTrace();
            var replacement = scene.Root.AddComponent<TlBellCounter>();
            var next = new TickTrace();
            scene.Bell.Clock = original;
            replacement.Clock = next;
            scene.Host.Bind(scene.Lift, scene.Bell);
            scene.Host.Play();
            yield return null;
            scene.At(50);
            Assert.AreEqual(PlayState.Playing, scene.Player.state);
            Assert.AreEqual(50, scene.Host.Tick);
            Assert.AreEqual(3, scene.Bell.Rings);
            Assert.AreSame(scene.Host, original.Owner);

            var outgoingGraph = scene.Player.playableGraph;
            Assert.IsTrue(outgoingGraph.IsValid());
            var outgoingRoot = outgoingGraph.GetRootPlayable(0);
            int nativeStops = 0;
            int resets = 0;
            int bindTick = -1;
            int stopsAtReset = -1;
            bool oldGraphAliveAtReset = false;
            bool usedOutgoingRoot = false;
            bool acquiredInsideReset = false;
            scene.Player.stopped += _ => nativeStops++;
            scene.Bell.Resetting = () =>
            {
                scene.Bell.Resetting = null;
                resets++;
                if (!rebind) return;
                stopsAtReset = nativeStops;
                oldGraphAliveAtReset = outgoingGraph.IsValid();
                scene.Host.Bind(scene.Lift, replacement);
                bindTick = scene.Host.Tick;
                acquiredInsideReset = next.Owner == scene.Host;
                var graph = scene.Player.playableGraph;
                usedOutgoingRoot = graph.IsValid() && graph.GetRootPlayableCount() != 0 && graph.GetRootPlayable(0).Equals(outgoingRoot);
            };

            if (raw)
                scene.Player.Stop();
            else
                scene.Host.Stop();

            string State() => $"raw={raw}, native stops={nativeStops}, resets={resets}, stops at reset={stopsAtReset}, old graph at reset={oldGraphAliveAtReset}, old graph now={outgoingGraph.IsValid()}, reused root={usedOutgoingRoot}, acquired in reset={acquiredInsideReset}, bind tick={bindTick}, current tick={scene.Host.Tick}, replacement starts={next.Starts}, releases={next.Releases}";
            Assert.AreEqual(1, nativeStops, State());
            Assert.AreEqual(1, resets, State());
            Assert.AreEqual(1, original.Releases, State());
            Assert.IsNull(original.Owner, State());
            Assert.AreEqual(0, original.Errors, State());
            Assert.AreEqual(0, scene.Bell.Rings, State());
            if (!rebind)
            {
                Assert.AreEqual(-1, scene.Host.Tick, State());
                Assert.AreEqual(0, next.Starts, State());
                Assert.AreEqual(0, scene.Root.transform.localPosition.y, State());
            }
            else
            {
                Assert.IsTrue(acquiredInsideReset, State());
                Assert.That(bindTick, Is.GreaterThanOrEqualTo(0), State());
                Assert.AreEqual(1, next.Starts, State());
                Assert.AreEqual(0, next.Releases, State());
                Assert.AreSame(scene.Host, next.Owner, State());
            }

            yield return null;
            Assert.IsFalse(outgoingGraph.IsValid(), State());
            if (!rebind)
            {
                Assert.AreEqual(-1, scene.Host.Tick, State());
                Assert.AreEqual(1, original.Releases, State());
                yield break;
            }
            Assert.AreEqual(0, next.Releases, State());
            Assert.AreSame(scene.Host, next.Owner, State());
            scene.Host.Seek(0);
            scene.Host.Seek(.8);
            Assert.AreEqual(0, scene.Bell.Rings, State());
            Assert.AreEqual(3, replacement.Rings, State());
            Assert.AreEqual(0, next.Errors, State());
        }

        [UnityTest]
        public IEnumerator ABindingHearsWhichTickItGoesBackTo()
        {
            using var scene = new LiftScene();
            yield return null;
            scene.At(65);
            Assert.AreEqual(-1, scene.Bell.ReturnedTo);
            Assert.AreEqual(10, scene.Bell.Rings);
            scene.At(50);
            Assert.AreEqual(50, scene.Bell.ReturnedTo);
            Assert.AreEqual(3, scene.Bell.Rings);
            Assert.AreEqual(-1, scene.Bell.ReplayedTo);

            scene.Player.RebuildGraph();
            scene.At(48);
            Assert.AreEqual(48, scene.Bell.ReplayedTo);
            Assert.AreEqual(3, scene.Bell.Rings);
        }

        [Test]
        public void TickEndReleasesOnlyAcquiredHostsWhenAnotherDirectorIsRefused()
        {
            using var owner = new LiftScene();
            using var contender = new LiftScene();
            var shared = new TickTrace();
            var first = new TickTrace();
            owner.Bell.Clock = shared;
            owner.Host.Bind(owner.Lift, owner.Bell);
            var pose = contender.Root.AddComponent<PoseReceiver>();
            var track = contender.Timeline.CreateTrack<TlTrack>(null, "Pose");
            track.Template = new PoseData();
            var clip = track.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 1;
            ((TlClip)clip.asset).Data = new PoseData();
            pose.Clock = first;
            contender.Bell.Clock = shared;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Tl: tick receiver unavailable"));
            contender.Host.Bind(contender.Lift, contender.Bell, pose);
            StringAssert.Contains("tick receiver unavailable", contender.Host.BindingError);
            Assert.AreEqual(0, pose.Applies);
            Assert.AreEqual(1, first.Releases);
            Assert.AreEqual(0, shared.Releases);
            owner.At(45);
            Assert.AreEqual(46, shared.Ends);
            owner.Host.Stop();
            contender.Host.Bind(contender.Lift, contender.Bell, pose);
            Assert.IsNull(contender.Host.BindingError);
            Assert.AreSame(contender.Host, shared.Owner);
            Assert.AreEqual(1, pose.Applies);
            Assert.AreEqual(1, shared.Releases);
            Assert.AreEqual(0, shared.Errors + first.Errors);
        }

        [UnityTest]
        public IEnumerator VisibleLoopsSixTimesAndRestoresTheBoundHierarchy()
        {
            using var scene = new LiftScene();
            using var actor = new LiftScene();
            using var neighbour = new LiftScene();
            var timeline = scene.Timeline;
            timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            timeline.fixedDuration = 1;
            var lift = timeline.GetOutputTracks().OfType<TlTrack>().Single();
            lift.muted = true;
            timeline.markerTrack.muted = true;
            var track = timeline.CreateTrack<TlTrack>(null, "Visible");
            track.Template = new Tl_Unity_Visible_TlData();
            var clip = track.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 0.5;
            var first = actor.Root.AddComponent<MeshRenderer>();
            var child = new GameObject("Group");
            child.transform.SetParent(actor.Root.transform);
            var nested = new GameObject("Mesh");
            nested.transform.SetParent(child.transform);
            var second = nested.AddComponent<MeshRenderer>();
            var off = child.AddComponent<MeshRenderer>();
            off.enabled = false;
            var other = neighbour.Root.AddComponent<MeshRenderer>();
            scene.Player.SetGenericBinding(track, actor.Root);
            scene.Player.extrapolationMode = DirectorWrapMode.Loop;
            scene.Player.RebuildGraph();
            scene.Host.Play();
            scene.At(0);
            var changes = 0;
            var previous = first.forceRenderingOff;
            for (var tick = 1; tick <= 180; tick++)
            {
                scene.At(tick % 60);
                var hidden = tick % 60 >= 30;
                if (first.forceRenderingOff != previous) changes++;
                previous = first.forceRenderingOff;
                Assert.AreEqual(hidden, previous, tick.ToString());
                Assert.AreEqual(hidden, second.forceRenderingOff);
                Assert.IsFalse(off.enabled);
                Assert.IsFalse(other.forceRenderingOff);
                Assert.IsTrue(actor.Root.activeSelf);
            }
            Assert.AreEqual(6, changes);
            scene.At(55);
            scene.At(15);
            Assert.IsFalse(second.forceRenderingOff);
            scene.At(32);
            scene.Host.Stop();
            Assert.IsFalse(second.forceRenderingOff);
            Assert.IsFalse(off.enabled);
            scene.Host.Play();
            scene.At(45);
            Assert.IsTrue(second.forceRenderingOff);
            scene.Player.SetGenericBinding(track, neighbour.Root);
            scene.Player.RebuildGraph();
            scene.At(45);
            Assert.IsFalse(second.forceRenderingOff);
            Assert.IsTrue(other.forceRenderingOff);
            scene.Host.enabled = false;
            Assert.IsFalse(other.forceRenderingOff);
            yield return null;
        }

        [UnityTest]
        public IEnumerator IndependentDirectorsDriveSharedTracksAcrossSeekRebindAndStop()
        {
            using var first = new LiftScene();
            using var second = new LiftScene();
            using var actor = new LiftScene();
            using var other = new LiftScene();
            var track = first.Timeline.GetOutputTracks().OfType<TlTrack>().Single();
            second.Player.playableAsset = first.Timeline;
            first.Player.SetGenericBinding(track, actor.Root);
            second.Player.SetGenericBinding(track, other.Root);
            first.Player.RebuildGraph();
            second.Player.RebuildGraph();
            first.Host.Play();
            second.Host.Play();
            first.At(60);
            second.At(52);
            Assert.AreEqual(100f, actor.Root.transform.localPosition.y);
            Assert.AreEqual(55f, other.Root.transform.localPosition.y);
            first.At(45);
            Assert.AreEqual(10f, actor.Root.transform.localPosition.y);
            first.Host.Pause();
            yield return null;
            Assert.AreEqual(10f, actor.Root.transform.localPosition.y);
            first.Host.Stop();
            Assert.AreEqual(0f, actor.Root.transform.localPosition.y);
            Assert.AreEqual(55f, other.Root.transform.localPosition.y);
            first.Host.Play();
            first.At(60);
            Assert.AreEqual(100f, actor.Root.transform.localPosition.y);
            actor.Root.SetActive(false);
            first.At(61);
            Assert.AreEqual(0f, first.Root.transform.localPosition.y);
            Assert.AreEqual(55f, other.Root.transform.localPosition.y);
            first.Player.SetGenericBinding(track, first.Root);
            first.Player.RebuildGraph();
            first.At(60);
            Assert.AreEqual(100f, first.Root.transform.localPosition.y);
            Assert.AreEqual(55f, other.Root.transform.localPosition.y);
            first.Host.Stop();
            second.Host.Stop();
            Assert.AreEqual(0f, first.Root.transform.localPosition.y);
            Assert.AreEqual(0f, other.Root.transform.localPosition.y);
        }

        [UnityTest]
        public IEnumerator UnloadingTheOwnerReleasesAnExternalTargetAndReloadUsesFreshState()
        {
            using var live = new LiftScene();
            using var actor = new LiftScene();
            using var replacement = new LiftScene();
            var level = SceneManager.CreateScene("LiftDirectorTest");
            SceneManager.MoveGameObjectToScene(actor.Root, level);
            actor.Player.playableAsset = live.Timeline;
            actor.Player.RebuildGraph();
            actor.Host.Bind(replacement.Lift, replacement.Bell);
            actor.Host.Play();
            actor.At(60);
            live.At(52);
            Assert.AreEqual(10, replacement.Bell.Rings);
            Assert.AreEqual(100f, replacement.Root.transform.localPosition.y);
            yield return SceneManager.UnloadSceneAsync(level);
            Assert.IsTrue(actor.Host == null);
            Assert.AreEqual(0, replacement.Bell.Rings);
            Assert.AreEqual(0f, replacement.Root.transform.localPosition.y);
            Assert.AreEqual(3, live.Bell.Rings);
            Assert.AreEqual(55f, live.Root.transform.localPosition.y);
            var reloaded = SceneManager.CreateScene("LiftDirectorTest");
            try
            {
                SceneManager.MoveGameObjectToScene(replacement.Root, reloaded);
                replacement.Player.playableAsset = live.Timeline;
                replacement.Player.RebuildGraph();
                replacement.Host.Play();
                replacement.At(45);
                Assert.AreEqual(3, replacement.Bell.Rings);
                Assert.AreEqual(10, replacement.Root.transform.localPosition.y);
                replacement.Host.Pause();
                live.At(60);
                Assert.AreEqual(10, live.Bell.Rings);
                Assert.AreEqual(3, replacement.Bell.Rings);
            }
            finally
            {
                SceneManager.UnloadSceneAsync(reloaded);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseSeekResumeDisableDestroyAndReplayBesideALiveDirector()
        {
            using var scene = new LiftScene();
            using var other = new LiftScene();
            other.At(60);
            scene.Host.Play();
            yield return null;
            scene.At(52);
            Assert.AreEqual(55, scene.Root.transform.localPosition.y);
            scene.Host.Pause();
            yield return null;
            Assert.AreEqual(52, scene.Host.Tick);
            scene.Host.Seek(0.5);
            Assert.AreEqual(10, scene.Root.transform.localPosition.y);
            Assert.AreEqual(0, scene.Bell.Rings);
            scene.Host.Resume();
            scene.At(60);
            Assert.AreEqual(10, scene.Bell.Rings);
            scene.Host.enabled = false;
            scene.At(50);
            Assert.AreEqual(0, scene.Bell.Rings);
            scene.Host.enabled = true;
            scene.At(50);
            Assert.AreEqual(3, scene.Bell.Rings);
            scene.Host.Stop();
            Assert.AreEqual(-1, scene.Host.Tick);
            Assert.AreEqual(0, scene.Root.transform.localPosition.y);
            scene.Host.Play();
            scene.At(60);
            Assert.AreEqual(10, scene.Bell.Rings);
            Object.Destroy(scene.Root);
            yield return null;
            Assert.IsTrue(scene.Bell == null);
            using var replacement = new LiftScene();
            replacement.At(30);
            Assert.AreEqual(0, replacement.Bell.Rings);
            Assert.AreEqual(10, other.Bell.Rings);
            Assert.AreEqual(100, other.Root.transform.localPosition.y);
        }
    }
}
