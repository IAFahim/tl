using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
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
        public void ABackwardBatchReconstructsQuietlyEvenWithAForwardFrame()
        {
            using var scene = new LiftScene();
            var ownerObject = new GameObject("Sequence owner");
            try
            {
                var owner = ownerObject.AddComponent<TlDirector>();
                var sequence = new TlSequence(scene.Timeline, new TlBinding[] { scene.Lift, scene.Bell }, scene.Player);
                var observations = new List<(int Rings, bool Live)>();
                scene.Bell.ObserveApply = (tick, rings, rate) => observations.Add((rings, owner.IsLiveForwardPlayback));

                sequence.Evaluate(1.2, false, owner, 0);
                Assert.AreEqual(10, scene.Bell.Rings);
                observations.Clear();

                sequence.Evaluate(0.8, false, owner, 0, liveForward: true);
                Assert.AreEqual((int)Math.Round(0.8 * sequence.Rate), scene.Bell.ReturnedTo);
                Assert.AreEqual(3, scene.Bell.Rings);
                Assert.AreEqual(new[] { (3, false) }, observations);
                Assert.IsFalse(owner.IsLiveForwardPlayback);
            }
            finally
            {
                Object.DestroyImmediate(ownerObject);
            }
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
        public IEnumerator NativePlaybackDistinguishesLiveTicksFromSeeks()
        {
            using var scene = new LiftScene();
            using var other = new LiftScene();
            var trace = new TickTrace();
            scene.Bell.Clock = trace;
            var otherTrace = new TickTrace();
            other.Bell.Clock = otherTrace;
            other.Host.Bind(other.Lift, other.Bell);
            otherTrace.Observe = tick => Assert.IsFalse(other.Host.IsLiveForwardPlayback);
            scene.Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            scene.Timeline.fixedDuration = 4;
            scene.Player.RebuildGraph();
            scene.Host.Bind(scene.Lift, scene.Bell);
            var liveTicks = 0;
            var lastFrame = -1;
            var crossedTogether = false;
            trace.Observe = tick =>
            {
                if (!scene.Host.IsLiveForwardPlayback) return;
                Assert.IsTrue(scene.Host.IsLiveForwardPlayback);
                if (lastFrame == Time.frameCount) crossedTogether = true;
                lastFrame = Time.frameCount;
                liveTicks++;
                other.At(tick);
            };

            scene.Host.Seek(0.25);
            Assert.AreEqual(0, liveTicks);
            Assert.AreEqual((int)Math.Round(0.25 * trace.Rate), scene.Host.Tick);

            var capture = Time.captureDeltaTimeRational;
            try
            {
                Time.captureDeltaTime = 1f / 20f;
                scene.Player.timeUpdateMode = DirectorUpdateMode.GameTime;
                scene.Host.Play();
                for (var frame = 0; frame < 8; frame++)
                {
                    yield return null;
                    Assert.IsFalse(scene.Host.IsLiveForwardPlayback, "Playback context must be clear after a frame callback.");
                }
                Assert.Greater(liveTicks, 0, "The live director must mark actual advancing ticks.");
                Assert.IsTrue(crossedTogether, "One real frame must deliver multiple logical ticks.");

                var beforeSeek = liveTicks;
                scene.Host.Seek(2);
                Assert.AreEqual(2 * (int)trace.Rate, scene.Host.Tick);
                Assert.AreEqual(beforeSeek, liveTicks, "A forward seek can replay logic while Play is active.");
                scene.Player.time = 2.2;
                scene.Player.Evaluate();
                Assert.AreEqual((int)Math.Round(2.2 * trace.Rate), scene.Host.Tick);
                Assert.AreEqual(beforeSeek, liveTicks, "Direct evaluation while playing is still manual.");
                scene.Host.Seek(0.75);
                Assert.AreEqual(beforeSeek, liveTicks, "A backward seek reconstructs state without live ticks.");
                scene.Host.Pause();
                var paused = scene.Host.Tick;
                yield return null;
                Assert.AreEqual(paused, scene.Host.Tick);
                scene.Player.Evaluate();
                Assert.AreEqual(beforeSeek, liveTicks, "Repeated evaluation of a held tick stays silent.");

                scene.Host.Resume();
                for (var frame = 0; frame < 4; frame++)
                    yield return null;
                Assert.Greater(liveTicks, beforeSeek);
                scene.Host.Stop();
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                Assert.AreEqual(-1, scene.Host.Tick);
                Assert.AreEqual(0, trace.Errors);
            }
            finally
            {
                Time.captureDeltaTimeRational = capture;
            }
        }

        [UnityTest]
        public IEnumerator NativePauseInsideAMarkerClearsTheRestOfTheLiveBatch()
        {
            using var scene = new LiftScene();
            scene.Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            scene.Timeline.fixedDuration = 2;
            scene.Player.timeUpdateMode = DirectorUpdateMode.GameTime;
            scene.Player.RebuildGraph();
            var trace = new TickTrace();
            scene.Bell.Clock = trace;
            scene.Host.Bind(scene.Lift, scene.Bell);
            var ends = new List<(int Tick, bool Live)>();
            trace.Observe = tick => ends.Add((tick, scene.Host.IsLiveForwardPlayback));
            var pauseTick = -1;
            var liveAfterPause = true;
            scene.Bell.ObserveApply = (tick, rings, rate) =>
            {
                if (rings != 3 || !scene.Host.IsLiveForwardPlayback) return;
                pauseTick = tick;
                scene.Player.Pause();
                liveAfterPause = scene.Host.IsLiveForwardPlayback;
            };

            var capture = Time.captureDeltaTimeRational;
            try
            {
                Time.captureDeltaTime = 1f / 5f;
                scene.Host.Play();
                scene.Host.Seek(0.45);
                for (var frame = 0; frame < 8 && pauseTick < 0; frame++)
                    yield return null;

                Assert.AreEqual((int)Math.Round(0.75 * trace.Rate), pauseTick);
                Assert.IsFalse(liveAfterPause);
                Assert.AreEqual(PlayState.Paused, scene.Player.state);
                var paused = scene.Host.Tick;
                Assert.Greater(paused, pauseTick, "The paused frame must contain later logical ticks.");
                Assert.AreEqual(Enumerable.Range(pauseTick, paused - pauseTick + 1).Select(tick => (tick, false)),
                    ends.Where(sample => sample.Tick >= pauseTick));
                yield return null;
                Assert.AreEqual(paused, scene.Host.Tick);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);

                scene.Player.Resume();
                for (var frame = 0; frame < 4 && scene.Host.Tick == paused; frame++)
                    yield return null;
                Assert.Greater(scene.Host.Tick, paused);
                Assert.That(ends.Any(sample => sample.Tick > paused && sample.Live));
                Assert.AreEqual(0, trace.Errors);

                var stoppedEnds = trace.Ends;
                scene.Player.enabled = false;
                yield return null;
                Assert.AreEqual(stoppedEnds, trace.Ends);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
            }
            finally
            {
                Time.captureDeltaTimeRational = capture;
            }
        }

        [Test]
        public void LiveClockRequiresPositiveRateAndAdvancingTime()
        {
            Assert.IsTrue(TlDirector.AdvancesForward(1, 1.2, 0.2f, 1));
            Assert.IsFalse(TlDirector.AdvancesForward(1, 1.2, 0.2f, -1));
            Assert.IsFalse(TlDirector.AdvancesForward(1, 1.2, 0.2f, 0));
            Assert.IsFalse(TlDirector.AdvancesForward(1, 1.2, 0, 1));
            Assert.IsFalse(TlDirector.AdvancesForward(1, 1.2, -0.2f, 1));
            Assert.IsFalse(TlDirector.AdvancesForward(1, 1, 0.2f, 1));
            Assert.IsFalse(TlDirector.AdvancesForward(1, 0.8, 0.2f, 1));
        }

        [UnityTest]
        public IEnumerator NativeBackwardClockAssignmentAndHoldOnlyMarkLiveForwardTicks()
        {
            using var scene = new LiftScene();
            var trace = new TickTrace();
            scene.Bell.Clock = trace;
            scene.Host.Bind(scene.Lift, scene.Bell);
            Assert.Greater(trace.Rate, 0);
            var lastTick = 2 * (int)trace.Rate - 1;
            scene.Timeline.markerTrack.CreateMarker<TlMarker>(lastTick / (double)trace.Rate).Data =
                new DirectorExample_Bell_TlMarkerData { Rings = 11 };
            scene.Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            scene.Timeline.fixedDuration = 2;
            scene.Player.extrapolationMode = DirectorWrapMode.Hold;
            scene.Player.timeUpdateMode = DirectorUpdateMode.GameTime;
            scene.Player.RebuildGraph();
            var live = new List<int>();
            var finalMarker = new List<(int Tick, bool Live)>();
            trace.Observe = tick =>
            {
                if (scene.Host.IsLiveForwardPlayback) live.Add(tick);
            };
            scene.Bell.ObserveApply = (tick, rings, rate) =>
            {
                if (rings == 11) finalMarker.Add((tick, scene.Host.IsLiveForwardPlayback));
            };
            scene.Host.Bind(scene.Lift, scene.Bell);

            var capture = Time.captureDeltaTimeRational;
            try
            {
                Time.captureDeltaTime = 1f / 20f;
                scene.Host.Play();
                scene.Host.Seek(1.2);
                var beforeReverse = scene.Host.Tick;
                var priorResets = trace.Resets;
                var priorLive = live.Count;
                Assert.AreEqual(PlayState.Playing, scene.Player.state);
                scene.Player.time = 0.8;
                for (var frame = 0; frame < 8 && scene.Host.Tick >= beforeReverse; frame++)
                    yield return null;
                Assert.AreEqual(PlayState.Playing, scene.Player.state);
                Assert.Less(scene.Host.Tick, beforeReverse, "The native clock change must return to an earlier logical tick.");
                Assert.AreEqual(scene.Host.Tick, scene.Bell.ReturnedTo);
                Assert.Greater(trace.Resets, priorResets);
                Assert.AreEqual(priorLive, live.Count);
                Assert.IsEmpty(finalMarker);

                scene.Host.Seek(1.8);
                for (var frame = 0; frame < 12 && scene.Host.Tick != lastTick; frame++)
                    yield return null;
                Assert.AreEqual(lastTick, scene.Host.Tick);
                Assert.AreEqual(new[] { (lastTick, true) }, finalMarker,
                    "The final logical marker crossed by forward playback must run once before the held evaluations.");
                Assert.AreEqual(lastTick, live.Last());
                var heldEnds = trace.Ends;
                for (var frame = 0; frame < 4; frame++)
                {
                    yield return null;
                    Assert.AreEqual(lastTick, scene.Host.Tick);
                    Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                }
                Assert.AreEqual(heldEnds, trace.Ends);
                Assert.AreEqual(1, finalMarker.Count);
                Assert.AreEqual(0, trace.Errors);
            }
            finally
            {
                scene.Host.Stop();
                Time.captureDeltaTimeRational = capture;
            }
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator NativeClockAssignmentKeepsReplayedMarkersAndClipsQuietAt50And60()
        {
            var capture = Time.captureDeltaTimeRational;
            try
            {
                Time.captureDeltaTime = 1f / 20f;
                foreach (var rate in new[] { 50u, 60u })
                {
                    using var scene = new LiftScene();
                    var receiver = scene.Root.AddComponent<PoseReceiver>();
                    var track = scene.Timeline.CreateTrack<TlTrack>(null, "Logical pose");
                    track.Template = new PoseData();
                    var clip = track.CreateClip<TlClip>();
                    clip.duration = 3;
                    ((TlClip)clip.asset).Data = new PoseData();
                    track.CreateMarker<TlMarker>(1.25).Data = new DirectorExample_Bell_TlMarkerData { Rings = 11 };
                    foreach (var output in scene.Timeline.GetOutputTracks().OfType<TlTrack>())
                    {
                        using var serialized = new UnityEditor.SerializedObject(output);
                        serialized.FindProperty("bakedRate").intValue = (int)rate;
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                    }
                    scene.Player.timeUpdateMode = DirectorUpdateMode.GameTime;
                    scene.Player.RebuildGraph();
                    var trace = new TickTrace();
                    var clips = new List<(int Tick, uint Rate, bool Live)>();
                    var ends = new List<(int Tick, uint Rate, bool Live)>();
                    var markers = new List<(int Tick, int Rings, uint Rate, bool Live)>();
                    scene.Bell.Clock = trace;
                    receiver.ObserveApply = (tick, deliveredRate) => clips.Add((tick, deliveredRate, scene.Host.IsLiveForwardPlayback));
                    scene.Bell.ObserveApply = (tick, rings, deliveredRate) => markers.Add((tick, rings, deliveredRate, scene.Host.IsLiveForwardPlayback));
                    trace.Observe = tick => ends.Add((tick, trace.Rate, scene.Host.IsLiveForwardPlayback));
                    scene.Host.Bind(scene.Lift, scene.Bell, receiver);
                    scene.Host.Play();
                    for (var frame = 0; frame < 8 && scene.Host.Tick < At(.15); frame++)
                        yield return null;
                    var before = scene.Host.Tick;
                    Assert.That(before, Is.InRange(At(.15), At(.75) - 1));

                    scene.Player.time = 1.1;
                    for (var frame = 0; frame < 8 && scene.Host.Tick < At(1.25); frame++)
                        yield return null;
                    Assert.GreaterOrEqual(scene.Host.Tick, At(1.25));
                    Assert.AreEqual(Enumerable.Range(before + 1, At(1.1) - before).Select(tick => (tick, rate, false)),
                        clips.Where(sample => sample.Tick > before && sample.Tick <= At(1.1)),
                        "Writing the playing Director clock must keep traversed seek ticks quiet.");
                    Assert.AreEqual(new[] { (At(.75), 3, rate, false), (At(1), 7, rate, false), (At(1.25), 11, rate, true) }, markers);
                    Assert.AreEqual((At(1.25), rate, true), clips.Single(sample => sample.Tick == At(1.25)));
                    Assert.AreEqual(clips, ends);
                    Assert.AreEqual(0, trace.Errors);
                    Assert.IsFalse(scene.Host.IsLiveForwardPlayback);

                    int At(double seconds) => (int)Math.Round(seconds * rate);
                }
            }
            finally
            {
                Time.captureDeltaTimeRational = capture;
            }
        }
#endif

        [UnityTest]
        public IEnumerator NativeWrapAndRebuildDeliverStateWithoutMarkingAnImpulse()
        {
            using var scene = new LiftScene();
            var receiver = scene.Root.AddComponent<PoseReceiver>();
            var track = scene.Timeline.CreateTrack<TlTrack>(null, "Presented pose");
            track.Template = new PoseData();
            var clip = track.CreateClip<TlClip>();
            clip.duration = 2;
            ((TlClip)clip.asset).Data = new PoseData();
            ((TlClip)clip.asset).Clock = PresentationClock.Interpolated;
            scene.Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            scene.Timeline.fixedDuration = 2;
            scene.Player.extrapolationMode = DirectorWrapMode.Loop;
            scene.Player.timeUpdateMode = DirectorUpdateMode.GameTime;
            scene.Player.RebuildGraph();

            var trace = new TickTrace();
            scene.Bell.Clock = trace;
            scene.Host.Bind(scene.Lift, scene.Bell, receiver);
            var liveFrames = new HashSet<int>();
            var lastTick = -1;
            var wrapFrame = -1;
            var presented = 0;
            receiver.ObservePresentation = () =>
            {
                presented++;
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
            };
            trace.Observe = tick =>
            {
                if (tick < lastTick) wrapFrame = Time.frameCount;
                if (scene.Host.IsLiveForwardPlayback) liveFrames.Add(Time.frameCount);
                lastTick = tick;
            };

            var capture = Time.captureDeltaTimeRational;
            try
            {
                Time.captureDeltaTime = 1f / 20f;
                scene.Host.Play();
                scene.Host.Seek(1.99);
                for (var frame = 0; frame < 8 && wrapFrame < 0; frame++)
                    yield return null;
                Assert.GreaterOrEqual(wrapFrame, 0, "Native Loop must restart the logical sequence.");
                Assert.IsFalse(liveFrames.Contains(wrapFrame), "Neither tail nor restart ticks on a wrap frame are live.");
                for (var frame = 0; frame < 4; frame++)
                    yield return null;
                Assert.Greater(liveFrames.Count, 0);
                Assert.Greater(presented, 0);

                var before = liveFrames.Count;
                scene.Host.Seek(0);
                scene.Player.RebuildGraph();
                scene.Player.Evaluate();
                scene.Host.Bind(scene.Lift, scene.Bell, receiver);
                Assert.AreEqual(before, liveFrames.Count);
                Assert.AreEqual(0, scene.Host.Tick);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                Assert.AreEqual(0, trace.Errors);
            }
            finally
            {
                Time.captureDeltaTimeRational = capture;
            }
        }

        [UnityTest]
        public IEnumerator NativeWrapRebindDefersReplacementAndKeepsItsReplayQuiet()
        {
            using var scene = new LiftScene();
            var replacement = scene.Root.AddComponent<TlBellCounter>();
            var outgoing = new TickTrace();
            var incoming = new TickTrace();
            scene.Bell.Clock = outgoing;
            replacement.Clock = incoming;
            scene.Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            scene.Timeline.fixedDuration = 2;
            scene.Timeline.markerTrack.CreateMarker<TlMarker>(0).Data = new DirectorExample_Bell_TlMarkerData { Rings = 19 };
            scene.Timeline.markerTrack.CreateMarker<TlMarker>(119 / 60.0).Data = new DirectorExample_Bell_TlMarkerData { Rings = 31 };
            scene.Player.extrapolationMode = DirectorWrapMode.Loop;
            scene.Player.timeUpdateMode = DirectorUpdateMode.GameTime;
            scene.Player.RebuildGraph();
            scene.Host.Bind(scene.Lift, scene.Bell);

            var tailFrame = -1;
            var wrapFrame = -1;
            var initialMarkers = 0;
            var live = 0;
            scene.Bell.ObserveApply = (tick, rings, _) =>
            {
                if (rings != 31) return;
                Assert.AreEqual(-1, tailFrame);
                Assert.AreEqual(119, tick);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                tailFrame = Time.frameCount;
            };
            replacement.ObserveApply = (tick, rings, _) =>
            {
                if (rings != 19) return;
                Assert.AreEqual(0, tick);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                initialMarkers++;
            };
            incoming.Observe = tick =>
            {
                if (!scene.Host.IsLiveForwardPlayback) return;
                Assert.Greater(tick, 0);
                live++;
            };

            var capture = Time.captureDeltaTimeRational;
            try
            {
                Time.captureDeltaTime = 1f / 20f;
                scene.Host.Play();
                scene.Host.Seek(118 / 60.0);
                Assert.AreEqual(60u, outgoing.Rate);
                Assert.AreEqual(118, scene.Host.Tick);
                Assert.AreSame(scene.Host, outgoing.Owner);
                scene.Bell.Resetting = () =>
                {
                    if (wrapFrame >= 0) return;
                    wrapFrame = Time.frameCount;
                    Assert.AreEqual(tailFrame, wrapFrame);
                    Assert.IsTrue(scene.Host.ResettingAtWrap);
                    Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                    scene.Host.Bind(scene.Lift, replacement);
                    Assert.Zero(incoming.Starts, "The nested bind must defer evaluation past the wrap callback.");
                    Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                };

                for (var frame = 0; frame < 12 && live == 0; frame++)
                    yield return null;

                Assert.GreaterOrEqual(wrapFrame, 0, "The native loop reset did not run.");
                Assert.AreEqual(1, initialMarkers);
                Assert.Greater(live, 0, "Forward playback on the replacement must resume.");
                Assert.AreEqual(1, outgoing.Releases);
                Assert.IsNull(outgoing.Owner);
                Assert.AreEqual(1, incoming.Starts);
                Assert.Zero(incoming.Releases);
                Assert.AreSame(scene.Host, incoming.Owner);
                Assert.Zero(outgoing.Errors + incoming.Errors);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                scene.Host.Stop();
                Assert.AreEqual(1, incoming.Releases);
                Assert.IsNull(incoming.Owner);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
            }
            finally
            {
                scene.Bell.Resetting = null;
                Time.captureDeltaTimeRational = capture;
            }
        }

#if UNITY_EDITOR
        [Test]
        public void PlaybackWorldTracksPreviewParentingAndGraphRebuild()
        {
            var preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var playingParent = new GameObject("Playing parent");
            try
            {
                using var scene = new LiftScene();
                var previewParent = new GameObject("Preview parent");
                SceneManager.MoveGameObjectToScene(previewParent, preview);
                var graph = scene.Player.playableGraph;
                Assert.IsTrue(graph.IsValid());
                CheckPlaybackWorld(true);

                scene.Root.transform.SetParent(previewParent.transform, false);
                Assert.AreEqual(preview, scene.Root.scene);
                TestContext.WriteLine($"Preview parenting reused the valid graph: {graph.IsValid() && graph.Equals(scene.Player.playableGraph)}");
                CheckPlaybackWorld(false);

                scene.Player.RebuildGraph();
                Assert.IsTrue(scene.Player.playableGraph.IsValid());
                CheckPlaybackWorld(false);
                scene.Host.Seek(.8);
                Assert.AreEqual(3, scene.Bell.Rings);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);

                scene.Root.transform.SetParent(playingParent.transform, false);
                Assert.AreEqual(playingParent.scene, scene.Root.scene);
                CheckPlaybackWorld(true);
                scene.Host.enabled = false;
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                scene.Host.enabled = true;
                CheckPlaybackWorld(true);
                scene.Host.Seek(.8);
                Assert.AreEqual(3, scene.Bell.Rings);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);

                void CheckPlaybackWorld(bool expected)
                {
                    Assert.AreEqual(expected, Application.IsPlaying(scene.Host));
                    scene.Host.BeginLogicalBatch(true);
                    Assert.AreEqual(expected, scene.Host.IsLiveForwardPlayback);
                    Assert.AreEqual(expected, scene.Host.IsLiveForwardPlayback);
                }
            }
            finally
            {
                Object.DestroyImmediate(playingParent);
                Assert.IsTrue(UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview));
            }
        }
#endif

        [UnityTest]
        public IEnumerator PlaybackContextClearsAfterAThrowAndDuringTeardown()
        {
            using var scene = new LiftScene();
            var trace = new TickTrace();
            scene.Bell.Clock = trace;
            scene.Host.Bind(scene.Lift, scene.Bell);
            scene.Player.timeUpdateMode = DirectorUpdateMode.GameTime;
            var testedThrow = false;
            trace.Observe = tick =>
            {
                if (!scene.Host.IsLiveForwardPlayback || testedThrow) return;
                testedThrow = true;
                throw new InvalidOperationException("live tick test exception");
            };
            var capture = Time.captureDeltaTimeRational;
            try
            {
                Time.captureDeltaTime = 1f / 20f;
                LogAssert.Expect(LogType.Exception, new Regex("live tick test exception"));
                scene.Host.Play();
                for (var frame = 0; frame < 8 && !testedThrow; frame++)
                    yield return null;
                Assert.IsTrue(testedThrow);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                scene.Host.Stop();

                var testedRelease = false;
                trace.ObserveRelease = () => Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                trace.Observe = tick =>
                {
                    if (!scene.Host.IsLiveForwardPlayback) return;
                    testedRelease = true;
                    scene.Host.enabled = false;
                };
                scene.Host.Play();
                for (var frame = 0; frame < 8 && !testedRelease; frame++)
                    yield return null;
                Assert.IsTrue(testedRelease);
                Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
                Assert.IsNull(trace.Owner);
                Assert.AreEqual(-1, scene.Host.Tick);
            }
            finally
            {
                Time.captureDeltaTimeRational = capture;
            }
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
