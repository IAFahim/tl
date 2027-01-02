using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEditor;
using Tl;
using Tl.Generated;
using Tl.Unity;
using Tl.Unity.Editor;
using Object = UnityEngine.Object;

namespace DirectorExample
{
    public class TlDirectorTests
    {
        [Test]
        public void EditingAPlayableDirectorDeliversTicksWithoutLivePlayback()
        {
            using var scene = new LiftScene();
            var trace = new TickTrace();
            scene.Bell.Clock = trace;
            trace.Observe = tick => Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
            scene.Host.Bind(scene.Lift, scene.Bell);
            scene.Host.Play();
            scene.Host.Seek(0.9);
            scene.Player.time = 1;
            scene.Player.Evaluate();
            Assert.Greater(trace.Ends, 1);
            Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
            scene.Host.BeginLogicalBatch(true);
            Assert.IsFalse(scene.Host.IsLiveForwardPlayback);
            scene.Host.Stop();
        }

        struct RecordedAsset
        {
            public long LocalId;
            public bool Loops;
        }

        [StructLayout(LayoutKind.Explicit, Size = 8)]
        struct Overlay
        {
            [FieldOffset(0)] public uint Word;
            [FieldOffset(0)] public byte First;
            [FieldOffset(6)] public ushort Last;
        }

        struct AuthoredMotion
        {
            public RecordedAsset Source;
            public Overlay Payload;
            public TlCurve Curve;
            public PresentationClock Clock;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ClipWritesKeepFixedSamplesAndSharedFieldsButClearNestedAndTailPadding(bool populated)
        {
            var size = TlClipBytes.SizeOf<AuthoredMotion>();
            var source = Enumerable.Repeat((byte)0xcc, size).ToArray();
            ref var clip = ref MemoryMarshal.Cast<byte, AuthoredMotion>(source.AsSpan())[0];
            clip.Source.LocalId = populated ? long.MinValue + 7 : 0;
            clip.Source.Loops = populated;
            clip.Payload.Word = populated ? 0x31425364u : 0u;
            clip.Payload.First = populated ? (byte)0x15 : (byte)0;
            clip.Payload.Last = populated ? (ushort)0x8007 : (ushort)0;
            clip.Curve = TlCurve.Constant(populated ? -1.25f : 0f);
            clip.Clock = populated ? PresentationClock.UnityUnscaled : PresentationClock.Logical;
            int payload = TlClipBytes.SizeOf<RecordedAsset>();
            int end = payload + 8 + TlClipBytes.SizeOf<TlCurve>() + 1;
            var expected = new byte[size];
            source.AsSpan(0, 9).CopyTo(expected);
            source.AsSpan(payload, 4).CopyTo(expected.AsSpan(payload));
            source.AsSpan(payload + 6, end - payload - 6).CopyTo(expected.AsSpan(payload + 6));
            var first = Enumerable.Repeat((byte)0xee, size + 2).ToArray();
            TlClipBytes.Write(in clip, first, 1);
            Assert.AreEqual(0xee, first[0]);
            Assert.AreEqual(0xee, first[size + 1]);
            CollectionAssert.AreEqual(expected, first.Skip(1).Take(size));
            var second = new byte[size];
            source.AsSpan(9, payload - 9).Fill(0x55);
            source.AsSpan(payload + 4, 2).Fill(0x55);
            source.AsSpan(end).Fill(0x55);
            TlClipBytes.Write(in clip, second, 0);
            CollectionAssert.AreEqual(expected, second);
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 4096; i++) TlClipBytes.Write(in clip, second, 0);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            CollectionAssert.AreEqual(expected, second);
            Assert.AreEqual(0, allocated);
        }

        [TestCase(false, true)]
        [TestCase(true, true)]
        [TestCase(true, false)]
        public void RebindingFromReleaseKeepsTheReplacementTickOwner(bool duringRelease, bool reuseReceiver)
        {
            var stage = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                using var scene = new LiftScene();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(scene.Root, stage);
                var original = new TickTrace { AllowSameOwner = true };
                var replacement = reuseReceiver ? original : new TickTrace();
                var receiver = reuseReceiver ? scene.Bell : scene.Root.AddComponent<TlBellCounter>();
                scene.Bell.Clock = original;
                receiver.Clock = replacement;
                scene.Host.Bind(scene.Lift, scene.Bell);
                Assert.AreSame(scene.Host, original.Owner);

                int callbacks = 0;
                if (duringRelease)
                    scene.Bell.Resetting = () =>
                    {
                        callbacks++;
                        scene.Bell.Resetting = null;
                        scene.Host.Bind(scene.Lift, receiver);
                        Assert.AreSame(scene.Host, replacement.Owner);
                        Assert.That(scene.Host.Tick, Is.GreaterThanOrEqualTo(0));
                    };
                scene.Host.Bind(scene.Lift, duringRelease ? scene.Bell : receiver);

                Assert.AreEqual(duringRelease ? 1 : 0, callbacks);
                Assert.AreEqual(1, original.Releases);
                Assert.AreSame(scene.Host, replacement.Owner);
                scene.Host.Seek(.8);
                Assert.AreEqual(3, receiver.Rings);
                Assert.AreEqual(0, replacement.Errors);
                if (!reuseReceiver)
                    Assert.AreEqual(0, scene.Bell.Rings);

                scene.Host.Seek(0);
                scene.Player.RebuildGraph();
                scene.Host.Seek(.8);
                Assert.AreEqual(3, receiver.Rings);
                Assert.AreSame(scene.Host, replacement.Owner);
                if (!reuseReceiver)
                    Assert.AreEqual(0, scene.Bell.Rings);
            }
            finally
            {
                Assert.IsTrue(UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NestedReleasesFinishOutgoingHostsEvenWhenAReceiverThrows(bool throws)
        {
            var stage = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                using var scene = new LiftScene();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(scene.Root, stage);
                var track = scene.Timeline.CreateTrack<TlTrack>(null, "Pose");
                track.Template = new PoseData();
                var clip = track.CreateClip<TlClip>();
                clip.start = 0;
                clip.duration = 1;
                ((TlClip)clip.asset).Data = new PoseData();
                scene.Player.RebuildGraph();

                var pose = scene.Root.AddComponent<PoseReceiver>();
                var poseClock = new TickTrace();
                var bellClock = new TickTrace();
                pose.Clock = poseClock;
                scene.Bell.Clock = bellClock;
                scene.Host.Bind(scene.Lift, scene.Bell, pose);
                var replacementPose = scene.Root.AddComponent<PoseReceiver>();
                var middle = scene.Root.AddComponent<TlBellCounter>();
                var final = scene.Root.AddComponent<TlBellCounter>();
                var middleClock = new TickTrace();
                var finalClock = new TickTrace();
                middle.Clock = middleClock;
                final.Clock = finalClock;
                var expected = new InvalidOperationException("Receiver reset failed");
                int resets = 0;
                pose.Resetting = () =>
                {
                    pose.Resetting = null;
                    Assert.AreEqual(1, ++resets);
                    if (throws)
                        Assert.AreSame(expected, Assert.Throws<InvalidOperationException>(() => scene.Host.Bind(scene.Lift, middle, replacementPose)));
                    else
                        scene.Host.Bind(scene.Lift, middle, replacementPose);
                };
                scene.Bell.Resetting = () =>
                {
                    scene.Bell.Resetting = null;
                    Assert.AreEqual(2, ++resets);
                    Assert.AreEqual(0, poseClock.Releases);
                    Assert.AreEqual(0, bellClock.Releases);
                    if (throws) throw expected;
                    scene.Host.Bind(scene.Lift, final, replacementPose);
                    Assert.AreSame(scene.Host, finalClock.Owner);
                };

                if (throws)
                {
                    Assert.AreSame(expected, Assert.Throws<InvalidOperationException>(() => scene.Host.Bind(scene.Lift, scene.Bell, pose)));
                    Assert.AreEqual(-1, scene.Host.Tick);
                    Assert.AreEqual(0, finalClock.Starts);
                    scene.Host.Bind(scene.Lift, final, replacementPose);
                }
                else
                    scene.Host.Bind(scene.Lift, scene.Bell, pose);

                Assert.AreEqual(2, resets);
                Assert.AreEqual(1, poseClock.Releases);
                Assert.AreEqual(1, bellClock.Releases);
                Assert.IsNull(poseClock.Owner);
                Assert.IsNull(bellClock.Owner);
                Assert.AreEqual(0, middleClock.Starts);
                Assert.AreEqual(1, finalClock.Starts);
                Assert.AreSame(scene.Host, finalClock.Owner);
                scene.Host.Seek(.8);
                Assert.AreEqual(0, scene.Bell.Rings);
                Assert.AreEqual(3, final.Rings);
                Assert.AreEqual(0, finalClock.Errors);
            }
            finally
            {
                Assert.IsTrue(UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage));
            }
        }

        [Test]
        public void TwoThrowingResetReceiversReleaseBothHostsAndReportBothFailures()
        {
            var stage = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                using var scene = new LiftScene();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(scene.Root, stage);
                var pose = scene.Root.AddComponent<PoseReceiver>();
                var poseClock = new TickTrace();
                var bellClock = new TickTrace();
                pose.Clock = poseClock;
                scene.Bell.Clock = bellClock;
                AddReleasePoseTrack(scene, "Pose", null);
                scene.Host.Bind(scene.Lift, scene.Bell, pose);
                Assert.AreSame(scene.Host, poseClock.Owner);
                Assert.AreSame(scene.Host, bellClock.Owner);

                var poseFailure = new InvalidOperationException("Pose reset failed");
                var bellFailure = new ApplicationException("Bell reset failed");
                int poseResets = 0;
                int bellResets = 0;
                pose.Resetting = () =>
                {
                    pose.Resetting = null;
                    poseResets++;
                    throw poseFailure;
                };
                scene.Bell.Resetting = () =>
                {
                    scene.Bell.Resetting = null;
                    bellResets++;
                    throw bellFailure;
                };

                var error = Assert.Catch(() => scene.Host.Bind(scene.Lift, scene.Bell, pose));
                Assert.AreEqual(1, poseResets);
                Assert.AreEqual(1, bellResets);
                Assert.AreEqual(1, poseClock.Releases);
                Assert.AreEqual(1, bellClock.Releases);
                Assert.IsNull(poseClock.Owner);
                Assert.IsNull(bellClock.Owner);
                Assert.AreEqual(-1, scene.Host.Tick);
                Assert.That(error, Is.TypeOf<AggregateException>());
                CollectionAssert.AreEqual(new Exception[] { poseFailure, bellFailure }, ((AggregateException)error).InnerExceptions);
            }
            finally
            {
                Assert.IsTrue(UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage));
            }
        }

        [Test]
        public void FailedBeginReleasesEarlierHostsWhenTheLaterRollbackThrows()
        {
            var stage = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                using var owner = new LiftScene();
                using var contender = new LiftScene();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(owner.Root, stage);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(contender.Root, stage);
                var shared = new TickTrace();
                owner.Bell.Clock = shared;
                owner.Host.Bind(owner.Lift, owner.Bell);

                var firstActor = new GameObject("First");
                firstActor.transform.SetParent(contender.Root.transform, false);
                var first = new TickTrace();
                firstActor.AddComponent<PoseReceiver>().Clock = first;
                AddReleasePoseTrack(contender, "First", firstActor);

                var secondActor = new GameObject("Second");
                secondActor.transform.SetParent(contender.Root.transform, false);
                var second = new TickTrace();
                secondActor.AddComponent<PoseReceiver>().Clock = second;
                AddReleasePoseTrack(contender, "Second", secondActor);
                contender.Bell.Clock = shared;

                var rollback = new System.Collections.Generic.List<int>();
                first.ObserveRelease = () => rollback.Add(1);
                second.ObserveRelease = () =>
                {
                    second.ObserveRelease = null;
                    rollback.Add(2);
                    throw new InvalidOperationException("Second host rollback failed");
                };
                LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Tl: tick receiver unavailable|Second host rollback failed"));
                contender.Host.Bind(contender.Lift, contender.Bell);

                Assert.AreEqual(1, first.Starts);
                Assert.AreEqual(1, second.Starts);
                CollectionAssert.AreEqual(new[] { 2, 1 }, rollback);
                Assert.AreEqual(1, first.Releases);
                Assert.AreEqual(1, second.Releases);
                Assert.IsNull(first.Owner);
                Assert.IsNull(second.Owner);
                Assert.AreEqual(0, first.Ends + second.Ends);
                StringAssert.Contains("tick receiver unavailable", contender.Host.BindingError);
                StringAssert.Contains("Second host rollback failed", contender.Host.BindingError);
                Assert.AreSame(owner.Host, shared.Owner);
                Assert.AreEqual(0, shared.Releases);
                owner.Host.Seek(.8);
                Assert.AreEqual(3, owner.Bell.Rings);

                owner.Host.Stop();
                contender.Host.Bind(contender.Lift, contender.Bell);
                Assert.IsNull(contender.Host.BindingError);
                Assert.AreEqual(2, first.Starts);
                Assert.AreEqual(2, second.Starts);
                Assert.AreSame(contender.Host, shared.Owner);
            }
            finally
            {
                Assert.IsTrue(UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage));
            }
        }

        static void AddReleasePoseTrack(LiftScene scene, string name, GameObject actor)
        {
            var track = scene.Timeline.CreateTrack<TlTrack>(null, name);
            track.Template = new PoseData();
            var clip = track.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 1;
            ((TlClip)clip.asset).Data = new PoseData();
            if (actor != null) scene.Player.SetGenericBinding(track, actor);
        }

        [Test]
        public void ATrackNamesTheComponentThatReceivesItsClips()
        {
            using var scene = new LiftScene();
            var track = scene.Timeline.GetOutputTracks().OfType<TlTrack>().First(item => item.Template?.ClipType == typeof(Lift));
            scene.Host.Bind(scene.Lift, scene.Bell);
            Assert.AreSame(scene.Lift, scene.Host.ReceiverOf(track));
            var actor = new GameObject("Actor");
            actor.transform.SetParent(scene.Root.transform);
            scene.Player.SetGenericBinding(track, actor);
            Assert.IsNull(scene.Host.ReceiverOf(track));
            var receiver = actor.AddComponent<TlLift>();
            Assert.AreSame(receiver, scene.Host.ReceiverOf(track));
        }

        [Serializable]
        sealed class PickChild : TlTrackPick
        {
            public override ulong Who => 1;

            public override GameObject Find(GameObject player) => player.transform.Find("Actor")?.gameObject;
        }

        [Test]
        public void ATrackThatPicksItsObjectReachesTheReceiverOnIt()
        {
            using var scene = new LiftScene();
            var track = scene.Timeline.GetOutputTracks().OfType<TlTrack>().First(item => item.Template?.ClipType == typeof(Lift));
            scene.Host.Bind(scene.Lift, scene.Bell);
            track.Pick = new PickChild();
            Assert.IsNull(TlTrack.TargetOf(scene.Player, track));
            Assert.IsNull(scene.Host.ReceiverOf(track));
            var actor = new GameObject("Actor");
            actor.transform.SetParent(scene.Root.transform);
            var receiver = actor.AddComponent<TlLift>();
            Assert.AreSame(actor, TlTrack.TargetOf(scene.Player, track));
            Assert.AreSame(receiver, scene.Host.ReceiverOf(track));
            var copy = Object.Instantiate(track);
            Assert.IsInstanceOf<PickChild>(copy.Pick);
            Object.DestroyImmediate(copy);
        }

        [Test]
        public void BoundVisibilityRewindsWithFractionalPresentationAndRestoresOnStop()
        {
            using var scene = new LiftScene();
            var actor = new GameObject("Actor");
            actor.transform.SetParent(scene.Root.transform);
            var renderer = actor.AddComponent<MeshRenderer>();
            var receiver = actor.AddComponent<PoseReceiver>();
            var visible = scene.Timeline.CreateTrack<TlTrack>(null, "Visible");
            visible.Template = new Tl_Unity_Visible_TlData();
            scene.Player.SetGenericBinding(visible, actor);
            var window = visible.CreateClip<TlClip>();
            window.start = 0.5;
            window.duration = 0.5;
            var pose = scene.Timeline.CreateTrack<TlTrack>(null, "Pose");
            pose.Template = new PoseData();
            scene.Player.SetGenericBinding(pose, actor);
            var clip = pose.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 1;
            var asset = (TlClip)clip.asset;
            asset.Data = new PoseData { Id = 42 };
            asset.Clock = PresentationClock.Interpolated;
            scene.Player.RebuildGraph();
            scene.Host.Bind(scene.Lift, scene.Bell);
            Assert.IsTrue(renderer.forceRenderingOff);
            scene.Host.Seek(0.875);
            Assert.IsFalse(renderer.forceRenderingOff);
            Assert.AreEqual(3, scene.Bell.Delivered);
            scene.Host.Seek(0.25 / TlPreviewHook.AuthoringRate);
            Assert.IsTrue(renderer.forceRenderingOff);
            Assert.AreEqual(0, scene.Bell.Rings);
            Assert.AreEqual(3, scene.Bell.Delivered);
            Assert.AreEqual(42, receiver.FirstId);
            Assert.AreEqual(0.25, receiver.First.LocalTicks, 1e-6);
            scene.Host.Stop();
            Assert.IsFalse(renderer.forceRenderingOff);
            Assert.AreEqual(0, receiver.Samples);
        }

        [TestCase(PresentationClock.UnityScaled)]
        [TestCase(PresentationClock.UnityUnscaled)]
        public void SkippedReceiverRebasesWithoutRedeliveringGameplay(PresentationClock clock)
        {
            using var scene = new LiftScene();
            var actor = new GameObject("Pose actor");
            actor.transform.SetParent(scene.Root.transform);
            var receiver = actor.AddComponent<PoseReceiver>();
            var track = scene.Timeline.CreateTrack<TlTrack>(null, "Pose");
            track.Template = new PoseData();
            scene.Player.SetGenericBinding(track, actor);
            Add(0, 1.25);
            Add(1.5, 0.5);
            scene.Player.extrapolationMode = DirectorWrapMode.Loop;
            scene.Player.RebuildGraph();
            scene.Host.Play();
            scene.Host.Seek(0.125);
            var graph = scene.Player.playableGraph;
            graph.Play();
            receiver.enabled = false;
            graph.Evaluate(0.25f);
            receiver.enabled = true;
            graph.Evaluate(0.125f);
            Assert.AreEqual(0.5, receiver.First.Seconds, 1e-5);
            var applied = receiver.Applies;
            actor.SetActive(false);
            graph.Evaluate(0.375f);
            var skippedThrough = scene.Host.Tick;
            actor.SetActive(true);
            graph.Evaluate(0.125f);
            Assert.AreEqual(1, receiver.First.Seconds, 1e-5);
            Assert.AreEqual(applied + scene.Host.Tick - skippedThrough, receiver.Applies);
            Assert.AreEqual(10, scene.Bell.Delivered);
            scene.Host.Seek(0.25);
            Assert.AreEqual(0.25, receiver.First.Seconds, 1e-5);
            var samples = receiver.Samples;
            scene.Host.Seek(1.375);
            Assert.AreEqual(samples, receiver.Samples);
            scene.Host.Seek(1.75);
            Assert.AreEqual(0.25, receiver.Second.Seconds, 1e-5);
            graph.Evaluate(0.375f);
            Assert.AreEqual(0.125, receiver.First.Seconds, 1e-5);
            scene.Host.Stop();
            Assert.AreEqual(0, receiver.Samples);
            scene.Host.Play();
            receiver.SeekOnSample = scene.Host;
            scene.Host.Seek(0.625);
            Assert.AreEqual(0.625, scene.Player.time, 1e-5);
            Assert.AreEqual(0.625, receiver.First.Seconds, 1e-5);
            receiver.SeekOnSample = null;
            scene.Host.Seek(0.25);
            Assert.AreEqual(0.25, receiver.First.Seconds, 1e-5);
            var replacement = scene.Root.AddComponent<PoseReceiver>();
            scene.Player.SetGenericBinding(track, scene.Root);
            scene.Player.RebuildGraph();
            scene.Player.time = 0.25;
            scene.Host.Bind(scene.Lift, scene.Bell, replacement);
            Assert.AreEqual(0, receiver.Samples);
            Assert.AreEqual(0.25, replacement.First.Seconds, 1e-5);

            void Add(double start, double length)
            {
                var clip = track.CreateClip<TlClip>();
                clip.start = start;
                clip.duration = length;
                var asset = (TlClip)clip.asset;
                asset.Data = new PoseData { Id = 17 };
                asset.Clock = clock;
            }
        }

        [Test]
        public void WarmOptedInSeekAllocatesNothing()
        {
            using var scene = new LiftScene();
            var receiver = scene.Root.AddComponent<PoseReceiver>();
            var track = scene.Timeline.CreateTrack<TlTrack>(null, "Pose");
            track.Template = new PoseData();
            var clip = track.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 2;
            var asset = (TlClip)clip.asset;
            asset.Data = new PoseData { Id = 41 };
            asset.Clock = PresentationClock.UnityUnscaled;
            scene.Player.RebuildGraph();
            scene.Host.Bind(scene.Lift, scene.Bell, receiver);
            var rate = TlPreviewHook.AuthoringRate;
            for (var i = 0; i < 64; i++) scene.Host.Seek((0.1 + i * 0.001) / rate);
            var calls = receiver.Samples;
            var applies = receiver.Applies;
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 256; i++) scene.Host.Seek((0.17 + i * 0.001) / rate);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, allocated);
            Assert.AreEqual(calls + 256, receiver.Samples);
            Assert.AreEqual(applies, receiver.Applies);
            Assert.AreEqual(41, receiver.FirstId);
        }

        [Test]
        public void FractionalPresentationResolvesEachReceiverAndOverlappingWindow()
        {
            using var scene = new LiftScene();
            var first = scene.Root.AddComponent<PoseReceiver>();
            var actor = new GameObject("Second");
            actor.transform.SetParent(scene.Root.transform);
            var second = actor.AddComponent<PoseReceiver>();
            var rate = TlPreviewHook.AuthoringRate;
            var lift = (TlClip)scene.Timeline.GetOutputTracks().OfType<TlTrack>().Single().GetClips().First().asset;
            Assert.IsFalse(lift.SupportsPresentation);
            Assert.Throws<ArgumentException>(() => lift.Clock = PresentationClock.Interpolated);
            var serialized = new SerializedObject(lift);
            serialized.FindProperty("clock").intValue = (int)PresentationClock.Interpolated;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(PresentationClock.Logical, lift.Clock);
            Add(scene.Root, 101);
            Add(actor, 201);
            scene.Host.Bind(scene.Lift, scene.Bell, first);
            Assert.IsNull(scene.Host.BindingError);
            Assert.AreEqual(1, first.Samples);
            Assert.AreEqual(1, second.Samples);
            Assert.AreEqual(101, first.FirstId);
            Assert.AreEqual(201, second.FirstId);
            var calls = first.Applies;
            scene.Host.Seek(0.25 / rate);
            Assert.AreEqual(calls, first.Applies);
            Assert.AreEqual(0.25, first.First.LocalTicks, 1e-6);
            Assert.AreEqual(0, scene.Bell.Delivered);
            scene.Host.Seek(0.875);
            Assert.AreEqual(3, scene.Bell.Delivered);
            Assert.AreEqual(102, first.SecondId);
            Assert.AreEqual(202, second.SecondId);
            Assert.AreNotEqual(first.First.Track, second.First.Track);
            Assert.AreEqual(0.875, first.First.Seconds, 1e-6);
            Assert.AreEqual(0.875 - Math.Round(0.75 * rate) / rate, first.Second.Seconds, 1e-6);
            Assert.AreEqual(1, first.First.Weight + first.Second.Weight, 1e-6);
            var count = first.Samples;
            scene.Host.Seek(1.25);
            Assert.AreEqual(count + 1, first.Samples);
            Assert.AreEqual(1.25 - Math.Round(0.75 * rate) / rate, first.Second.Seconds, 1e-6);
            Assert.AreEqual(10, scene.Bell.Delivered);
            scene.Host.Seek(0.125);
            Assert.AreEqual(0, first.SecondId);
            Assert.AreEqual(0.125, first.First.Seconds, 1e-6);
            scene.Host.Stop();
            Assert.AreEqual(0, first.Samples);
            Assert.AreEqual(0, second.Samples);

            void Add(GameObject target, int id)
            {
                var track = scene.Timeline.CreateTrack<TlTrack>(null, target.name);
                track.Template = new PoseData();
                scene.Player.SetGenericBinding(track, target);
                Create(0, id, PresentationClock.Interpolated);
                Create(0.75, id + 1, PresentationClock.UnityUnscaled);

                void Create(double start, int key, PresentationClock clock)
                {
                    var clip = track.CreateClip<TlClip>();
                    clip.start = start;
                    clip.duration = 1;
                    var asset = (TlClip)clip.asset;
                    asset.Data = new PoseData { Id = key };
                    Assert.IsTrue(asset.SupportsPresentation);
                    asset.Clock = clock;
                }
            }
        }

        [Test]
        public void ProjectRateBareReimportKeepsNestedTracksAndMarkersOnTheirOwnClocks()
        {
            var original = TlPreviewHook.AuthoringRate;
            var folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "TlBareClock" + Guid.NewGuid().ToString("N")));
            try
            {
                TlPreviewHook.AuthoringRate = 60;
                var empty = Create("Empty");
                Assert.AreEqual(60u, TlSequence.StoredRate(empty));
                TlPreviewHook.AuthoringRate = 50;
                var mixed = Create("Mixed");
                mixed.editorSettings.frameRate = 24;
                var group = mixed.CreateTrack<GroupTrack>(null, "Group");
                var nested = mixed.CreateTrack<TlTrack>(group, "Lift");
                nested.Template = new Tl_Unity_Lift_TlData();
                nested.CreateClip<TlClip>().duration = 2;
                mixed.CreateMarkerTrack();
                mixed.markerTrack.CreateMarker<TlMarker>(1).Data = new DirectorExample_Bell_TlMarkerData { Rings = 3 };
                Save(mixed);
                TlPreviewHook.AuthoringRate = 120;
                var markerOnly = Create("Bells");
                markerOnly.CreateMarkerTrack();
                markerOnly.markerTrack.CreateMarker<TlMarker>(1).Data = new DirectorExample_Bell_TlMarkerData { Rings = 7 };
                Save(markerOnly);
                TlPreviewHook.AuthoringRate = 60;
                var first = Reload("Mixed");
                var second = Reload("Bells");
                Assert.AreEqual(50u, TlSequence.StoredRate(first));
                Assert.AreEqual(120u, TlSequence.StoredRate(second));
                Assert.AreEqual(24d, first.editorSettings.frameRate, 1e-9);
                Assert.AreEqual(2d, first.GetOutputTracks().OfType<TlTrack>().Single().GetClips().Single().duration, 1e-9);
                Assert.AreEqual(50u, ((TlMarker)first.markerTrack.GetMarker(0)).bakedRate);
                Assert.AreEqual(60u, TlSequence.StoredRate(Reload("Empty")));
            }
            finally
            {
                TlPreviewHook.AuthoringRate = original;
                AssetDatabase.DeleteAsset(folder);
            }

            TimelineAsset Create(string name)
            {
                var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
                AssetDatabase.CreateAsset(timeline, folder + "/" + name + ".playable");
                return timeline;
            }

            void Save(TimelineAsset timeline)
            {
                EditorUtility.SetDirty(timeline);
                AssetDatabase.SaveAssetIfDirty(timeline);
            }

            TimelineAsset Reload(string name)
            {
                var path = folder + "/" + name + ".playable";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                return AssetDatabase.LoadAssetAtPath<TimelineAsset>(path);
            }
        }

        [TestCase(50u)]
        [TestCase(60u)]
        [TestCase(120u)]
        public void ProjectRateReplaysMarkersOnceOnSeekPauseAndRewind(uint rate)
        {
            var original = TlPreviewHook.AuthoringRate;
            try
            {
                TlPreviewHook.AuthoringRate = rate;
                using var scene = new LiftScene();
                scene.Timeline.editorSettings.frameRate = 24;
                scene.Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                scene.Timeline.fixedDuration = 2;
                var delivered = scene.Bell.Delivered;
                var expected = delivered;
                var previous = 0;
                foreach (var seconds in new[] { 0d, 0.5, 0.75, 0.75, 1, 1.5, 0.5, 1.5 })
                {
                    scene.Host.Seek(seconds);
                    Assert.AreEqual(Math.Round(seconds * rate), scene.Host.Tick);
                    var rings = seconds < 0.75 ? 0 : seconds < 1 ? 3 : 10;
                    Assert.AreEqual(rings, scene.Bell.Rings);
                    expected += rings < previous ? rings : rings - previous;
                    previous = rings;
                    Assert.AreEqual(expected, scene.Bell.Delivered, "Host.Seek at " + seconds);
                    scene.Host.Pause();
                    Assert.AreEqual(expected, scene.Bell.Delivered, "Host.Pause at " + seconds);
                    scene.Player.Evaluate();
                    Assert.AreEqual(Math.Round(seconds * rate), scene.Host.Tick, "Native tick at " + seconds + ", director time " + scene.Player.time);
                    Assert.AreEqual(expected, scene.Bell.Delivered, "Native Evaluate at " + seconds);
                    Assert.AreEqual(seconds < 0.75 ? 0 : seconds < 1 ? 3 : 10, scene.Bell.Rings);
                }
                Assert.AreEqual(delivered + 20, scene.Bell.Delivered);
                scene.Host.Seek(2 - 1d / rate);
                Assert.AreEqual(2 * rate - 1, scene.Host.Tick);
            }
            finally
            {
                TlPreviewHook.AuthoringRate = original;
            }
        }

        [Test]
        public void ProjectRateRefreshesAnAlreadyBoundDirectorAfterEdits()
        {
            var original = TlPreviewHook.AuthoringRate;
            try
            {
                TlPreviewHook.AuthoringRate = 50;
                using var scene = new LiftScene();
                scene.Host.Seek(1.5);
                Assert.AreEqual(61, scene.Host.Tick);
                scene.Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                scene.Timeline.fixedDuration = 2;
                scene.Host.Seek(1.5);
                Assert.AreEqual(75, scene.Host.Tick);
                scene.Host.Seek(2);
                Assert.AreEqual(99, scene.Host.Tick);
                scene.Timeline.fixedDuration = 3;
                scene.Host.Seek(2);
                Assert.AreEqual(100, scene.Host.Tick);
                scene.Timeline.editorSettings.frameRate = 24;
                scene.Host.Seek(1);
                Assert.AreEqual(50, scene.Host.Tick);
                Assert.AreEqual(10, scene.Bell.Rings);
                scene.Timeline.markerTrack.GetMarker(0).time = 1.75;
                scene.Host.Seek(1);
                Assert.AreEqual(7, scene.Bell.Rings);
                TlPreviewHook.AuthoringRate = 120;
                scene.Host.Seek(1);
                Assert.AreEqual(120, scene.Host.Tick);
                scene.Host.Seek(1.75);
                Assert.AreEqual(10, scene.Bell.Rings);
                scene.Host.Seek(3);
                Assert.AreEqual(359, scene.Host.Tick);
            }
            finally
            {
                TlPreviewHook.AuthoringRate = original;
            }
        }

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

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        public void ExistingDirectorPreviewRevalidatesEditedSettingsAtSameTick(bool ordinaryTrack, bool nextReference)
        {
            var rate = TlPreviewHook.AuthoringRate;
            try
            {
                TlPreviewHook.AuthoringRate = 60;
                using var scene = new LiftScene();
                var trace = new TickTrace();
                scene.Bell.Clock = trace;
                TrackAsset track = ordinaryTrack ? scene.Timeline.GetOutputTracks().OfType<TlTrack>().Single() : scene.Timeline.markerTrack;
                var settings = track.CreateMarker<TlTimelineSettings>(0);
                settings.End = TlEnd.Stop;
                scene.Player.extrapolationMode = DirectorWrapMode.Hold;
                scene.Host.Bind(scene.Lift, scene.Bell);
                Assert.IsNull(scene.Host.BindingError);
                scene.Host.Seek(1);
                Assert.IsNull(scene.Host.BindingError);
                Assert.AreEqual((int)TlPreviewHook.AuthoringRate, scene.Host.Tick);
                Assert.AreEqual(10, scene.Bell.Rings);
                Assert.AreEqual(100f, scene.Root.transform.localPosition.y);
                Assert.AreSame(scene.Host, trace.Owner);
                Assert.AreEqual(DirectorWrapMode.Hold, scene.Player.extrapolationMode);

                var graph = scene.Player.playableGraph;
                var source = graph.GetRootPlayable(0);
                var starts = trace.Starts;
                var releases = trace.Releases;
                var delivered = scene.Bell.Delivered;
                var ends = trace.Ends;
                var resets = trace.Resets;
                var next = nextReference ? ScriptableObject.CreateInstance<TimelineAsset>() : null;
                try
                {
                    if (nextReference)
                        settings.Next = next;
                    else
                        settings.Channel = 2;
                    Assert.IsTrue(scene.Player.playableGraph.IsValid());
                    Assert.AreEqual(source, scene.Player.playableGraph.GetRootPlayable(0));
                    LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(
                        $"End=Stop, Channel={(nextReference ? 0 : 2)}.*clear Next"));
                    scene.Host.Seek(1);
                    Assert.IsTrue(scene.Player.playableGraph.IsValid());
                    Assert.AreEqual(source, scene.Player.playableGraph.GetRootPlayable(0));
                    Assert.AreEqual(-1, scene.Host.Tick);
                    Assert.That(scene.Host.BindingError, Does.Contain($"End=Stop, Channel={(nextReference ? 0 : 2)}"));
                    Assert.AreEqual(0, scene.Bell.Rings);
                    Assert.AreEqual(0f, scene.Root.transform.localPosition.y);
                    Assert.AreEqual(delivered, scene.Bell.Delivered);
                    Assert.IsNull(trace.Owner);
                    Assert.AreEqual(starts, trace.Starts);
                    Assert.AreEqual(releases + 1, trace.Releases);
                    Assert.AreEqual(ends, trace.Ends);
                    Assert.AreEqual(resets, trace.Resets);
                    Assert.AreEqual(DirectorWrapMode.Hold, scene.Player.extrapolationMode);

                    settings.Channel = 0;
                    settings.Next = null;
                    var failure = scene.Host.BindingError;
                    scene.Host.Seek(1);
                    Assert.IsTrue(scene.Player.playableGraph.IsValid());
                    Assert.AreEqual(source, scene.Player.playableGraph.GetRootPlayable(0));
                    Assert.AreEqual(failure, scene.Host.BindingError);
                    Assert.AreEqual(-1, scene.Host.Tick);
                    Assert.AreEqual(0, scene.Bell.Rings);
                    Assert.AreEqual(0f, scene.Root.transform.localPosition.y);
                    Assert.AreEqual(delivered, scene.Bell.Delivered);
                    Assert.AreEqual(starts, trace.Starts);
                    Assert.AreEqual(releases + 1, trace.Releases);
                    Assert.AreEqual(ends, trace.Ends);
                    Assert.AreEqual(resets, trace.Resets);
                    Assert.IsNull(trace.Owner);

                    scene.Host.Bind(scene.Lift, scene.Bell);
                    scene.Host.Seek(1);
                    Assert.IsNull(scene.Host.BindingError);
                    Assert.AreEqual((int)TlPreviewHook.AuthoringRate, scene.Host.Tick);
                    Assert.AreEqual(10, scene.Bell.Rings);
                    Assert.AreEqual(100f, scene.Root.transform.localPosition.y);
                    Assert.AreSame(scene.Host, trace.Owner);
                    Assert.AreEqual(starts + 1, trace.Starts);
                    Assert.AreEqual(releases + 1, trace.Releases);
                    Assert.AreEqual(ends + 61, trace.Ends);
                    Assert.AreEqual(resets, trace.Resets);
                    Assert.AreEqual(delivered + 10, scene.Bell.Delivered);
                    Assert.AreEqual(0, trace.Errors);
                }
                finally
                {
                    scene.Host.Stop();
                    settings.Next = null;
                    if (next != null) Object.DestroyImmediate(next);
                }
            }
            finally
            {
                TlPreviewHook.AuthoringRate = rate;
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
        public void ParameterControlsFollowTheInspectedPlayerOfTheClip()
        {
            using var scene = new LiftScene();
            var track = scene.Timeline.GetOutputTracks().OfType<TlTrack>().Single();
            var clip = (TlClip)track.GetClips().First().asset;
            var data = (Tl_Unity_Lift_TlData)clip.Data;
            data.Height_Param = "Altitude";
            var entity = new GameObject("Other director");
            try
            {
                var other = entity.AddComponent<PlayableDirector>();
                other.playOnAwake = false;
                other.playableAsset = scene.Timeline;
                Assert.IsNull(TlClipSource.HostFor(clip, null, out _));
                using var fields = new SerializedObject(clip);
                var chain = fields.FindProperty(nameof(TlClip.Data)).FindPropertyRelative(nameof(Tl_Unity_Lift_TlData.Height_Param));
                Assert.IsNull(TlClipSource.HostFor(clip, other, out var same));
                Assert.AreSame(track, same);
                TlClipEditor.PickParam(chain, "OtherAltitude", false);
                Assert.AreEqual("OtherAltitude", chain.stringValue);
                TlClipEditor.PickParam(chain, "Altitude", false);
                Assert.AreSame(scene.Host, TlClipSource.HostFor(clip, scene.Player, out var bound));
                Assert.AreSame(track, bound);
                StringAssert.Contains("Entities", TlClipEditor.EntitiesOnly);
                Assert.IsNull(TlClipSource.HostFor(clip, other, out _));
                scene.Player.playableAsset = null;
                Assert.IsNull(TlClipSource.HostFor(clip, scene.Player, out _));
                Assert.AreEqual("Altitude", data.Height_Param);
            }
            finally
            {
                Object.DestroyImmediate(entity);
            }
        }

        [Test]
        public void LockedInspectorLeavesAnotherTimelineAloneAndCanUndoAnExplicitUnlink()
        {
            using var scene = new LiftScene();
            using var unrelated = new LiftScene();
            var track = scene.Timeline.GetOutputTracks().OfType<TlTrack>().Single();
            var clip = (TlClip)track.GetClips().First().asset;
            Assert.IsNull(TlClipSource.HostFor(clip, unrelated.Player, out _));
            var data = (Tl_Unity_Lift_TlData)clip.Data;
            data.Height = 4.25f;
            data.Height_Param = "MissingAltitude";
            Assert.AreSame(scene.Host, TlClipSource.HostFor(clip, scene.Player, out _));
            Assert.AreEqual("MissingAltitude", data.Height_Param);
            Undo.IncrementCurrentGroup();
            using (var fields = new SerializedObject(clip))
            {
                var chain = fields.FindProperty(nameof(TlClip.Data)).FindPropertyRelative(nameof(Tl_Unity_Lift_TlData.Height_Param));
                TlClipEditor.PickParam(chain, "OtherAltitude", true);
                Assert.AreEqual("MissingAltitude", chain.stringValue);
                TlClipEditor.PickParam(chain, string.Empty, true);
                Assert.IsTrue(fields.ApplyModifiedProperties());
            }
            Assert.IsEmpty(((Tl_Unity_Lift_TlData)clip.Data).Height_Param);
            Assert.AreEqual(4.25f, ((Tl_Unity_Lift_TlData)clip.Data).Height);
            Undo.PerformUndo();
            Assert.AreEqual("MissingAltitude", ((Tl_Unity_Lift_TlData)clip.Data).Height_Param);
            Assert.AreEqual(4.25f, ((Tl_Unity_Lift_TlData)clip.Data).Height);
            Undo.PerformRedo();
            Assert.IsEmpty(((Tl_Unity_Lift_TlData)clip.Data).Height_Param);
            scene.Host.Bind(scene.Lift, scene.Bell);
            Assert.IsNull(scene.Host.BindingError);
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

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void TimelineResetKeepsTheReceiverChosenByANestedBind(bool loop, bool rebind)
        {
            var stage = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                using var scene = new LiftScene();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(scene.Root, stage);
                AddReleasePoseTrack(scene, "Pose on reset", null);
                var track = scene.Timeline.GetOutputTracks().OfType<TlTrack>().Single(item => item.Template is PoseData);
                if (loop)
                {
                    scene.Timeline.markerTrack.CreateMarker<TlMarker>(74 / 60.0).Data = new DirectorExample_Bell_TlMarkerData { Rings = 11 };
                    scene.Player.extrapolationMode = DirectorWrapMode.Loop;
                }
                scene.Player.RebuildGraph();

                var original = scene.Root.AddComponent<PoseReceiver>();
                var replacement = scene.Root.AddComponent<PoseReceiver>();
                var outgoingClock = new TickTrace();
                var replacementClock = new TickTrace();
                var bellClock = new TickTrace();
                original.Clock = outgoingClock;
                replacement.Clock = replacementClock;
                scene.Bell.Clock = bellClock;
                scene.Host.Bind(scene.Lift, scene.Bell, original);

                var graph = scene.Player.playableGraph;
                Assert.IsTrue(graph.IsValid());
                if (loop)
                {
                    scene.Host.Play();
                    scene.At(72);
                    graph = scene.Player.playableGraph;
                    graph.Play();
                    graph.Evaluate(1f / 60f);
                }
                else scene.At(65);
                Assert.AreEqual(loop ? 73 : 65, scene.Host.Tick);
                Assert.AreEqual(10, scene.Bell.Rings);
                Assert.AreSame(scene.Host, outgoingClock.Owner);
                Assert.AreSame(scene.Host, bellClock.Owner);

                var beforeReturnedTo = scene.Bell.ReturnedTo;
                var beforeDelivered = scene.Bell.Delivered;
                int binds = 0;
                int firstResets = 0;
                int bellResets = 0;
                original.Resetting = () =>
                {
                    firstResets++;
                    if (!rebind || binds != 0) return;
                    binds++;
                    scene.Host.Bind(scene.Lift, scene.Bell, replacement);
                };
                scene.Bell.Resetting = () => bellResets++;

                if (loop) graph.Evaluate(4f / 60f);
                else scene.At(50);
                original.Resetting = null;
                scene.Bell.Resetting = null;

                var selected = rebind ? replacement : original;
                var selectedClock = rebind ? replacementClock : outgoingClock;
                int boundaryStarts = replacementClock.Starts;
                int boundaryTick = scene.Host.Tick;
                int boundaryRings = scene.Bell.Rings;
                int boundaryReturnedTo = scene.Bell.ReturnedTo;
                int boundaryBellReleases = bellClock.Releases;
                int boundaryBellClockResets = bellClock.Resets;
                int boundaryOutgoingReleases = outgoingClock.Releases;
                string Outcome() => $"loop={loop}, rebind={rebind}, binds={binds}, first resets={firstResets}, bell resets={bellResets}, boundary tick={boundaryTick}, bells={boundaryRings}, ReturnTo={boundaryReturnedTo}, bell host releases={boundaryBellReleases}, bell host resets={boundaryBellClockResets}, replacement starts={boundaryStarts}";

                Assert.AreEqual(rebind ? 1 : 0, binds, Outcome());
                Assert.IsNull(scene.Host.BindingError, Outcome());
                Assert.AreSame(selected, scene.Host.ReceiverOf(track), Outcome());
                if (rebind)
                {
                    Assert.IsNull(outgoingClock.Owner, Outcome());
                    Assert.AreEqual(0, replacementClock.Releases, Outcome());
                    if (boundaryStarts != 0)
                    {
                        Assert.AreEqual(1, boundaryStarts, Outcome());
                        Assert.AreSame(scene.Host, replacementClock.Owner, Outcome());
                        Assert.AreSame(scene.Host, bellClock.Owner, Outcome());
                    }
                }
                else
                {
                    Assert.AreSame(scene.Host, outgoingClock.Owner, Outcome());
                    Assert.AreSame(scene.Host, bellClock.Owner, Outcome());
                    if (loop) Assert.That(boundaryTick, Is.InRange(0, 3), Outcome());
                    else Assert.AreEqual(50, boundaryTick, Outcome());
                    Assert.AreEqual(loop ? 0 : 3, boundaryRings, Outcome());
                }

                if (loop && rebind)
                {
                    graph.Evaluate(1f / 60f);
                    Assert.IsNull(scene.Host.BindingError, Outcome());
                    Assert.AreEqual(1, replacementClock.Starts, Outcome());
                    Assert.AreEqual(0, replacementClock.Releases, Outcome());
                    Assert.AreSame(scene.Host, replacementClock.Owner, Outcome());
                    Assert.AreSame(scene.Host, bellClock.Owner, Outcome());
                    Assert.That(scene.Host.Tick, Is.InRange(1, 4), Outcome());
                    Assert.AreEqual(0, scene.Bell.Rings, Outcome());
                    Assert.AreEqual(beforeDelivered + 11, scene.Bell.Delivered, Outcome());
                }

                CheckStableSeek();
                scene.Player.RebuildGraph();
                CheckStableSeek();

                Assert.AreEqual(rebind ? 1 : 0, boundaryOutgoingReleases, Outcome());
                Assert.AreEqual(rebind ? 1 : 0, boundaryBellReleases, Outcome());
                Assert.AreEqual(rebind ? 0 : 1, boundaryBellClockResets, Outcome());
                Assert.AreEqual(1, bellResets, Outcome());
                Assert.AreEqual(!loop && !rebind ? 50 : beforeReturnedTo, boundaryReturnedTo, Outcome());

                void CheckStableSeek()
                {
                    scene.At(0);
                    scene.At(50);
                    Assert.IsNull(scene.Host.BindingError, Outcome());
                    Assert.AreSame(selected, scene.Host.ReceiverOf(track), Outcome());
                    Assert.AreSame(scene.Host, selectedClock.Owner, Outcome());
                    Assert.AreSame(scene.Host, bellClock.Owner, Outcome());
                    Assert.AreEqual(50, scene.Host.Tick, Outcome());
                    Assert.AreEqual(3, scene.Bell.Rings, Outcome());
                    Assert.That(selected.Applies, Is.Positive, Outcome());
                    Assert.AreEqual(0, outgoingClock.Errors + replacementClock.Errors + bellClock.Errors, Outcome());
                }
            }
            finally
            {
                Assert.IsTrue(UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage));
            }
        }

        [Test]
        public void TickEndCompletesTheLoopTailBeforeReplayAndReleasesOnRebinding()
        {
            using var scene = new LiftScene();
            var trace = new TickTrace();
            scene.Timeline.markerTrack.CreateMarker<TlMarker>(74 / 60.0).Data = new DirectorExample_Bell_TlMarkerData { Rings = 11 };
            scene.Player.extrapolationMode = DirectorWrapMode.Loop;
            scene.Player.RebuildGraph();
            scene.Bell.Clock = trace;
            scene.Host.Bind(scene.Lift, scene.Bell);
            scene.Host.Play();
            scene.At(72);
            var tail = 0;
            trace.Observe = tick =>
            {
                if (tick == 74) tail = scene.Bell.Rings;
            };
            var graph = scene.Player.playableGraph;
            graph.Play();
            graph.Evaluate(1f / 60f);
            var before = trace.Ends;
            graph.Evaluate(4f / 60f);
            Assert.AreEqual(21, tail);
            Assert.AreEqual(1, trace.Resets);
            Assert.AreEqual(2 + scene.Host.Tick, trace.Ends - before);
            Assert.AreEqual(0, trace.Errors);
            var releases = trace.Releases;
            scene.Bell.Clock = null;
            scene.Host.Bind(scene.Lift, scene.Bell);
            Assert.AreEqual(releases + 1, trace.Releases);
            before = trace.Ends;
            scene.At(60);
            Assert.AreEqual(before, trace.Ends);
        }

        [Test]
        public void TickEndDisablingTheDirectorDuringAJumpCancelsRemainingHostsAndTicks()
        {
            using var scene = new LiftScene();
            var receiver = scene.Root.AddComponent<PoseReceiver>();
            var track = scene.Timeline.CreateTrack<TlTrack>(null, "Pose");
            track.Template = new PoseData();
            var clip = track.CreateClip<TlClip>();
            clip.start = 0;
            clip.duration = 1;
            ((TlClip)clip.asset).Data = new PoseData();
            var first = new TickTrace();
            var second = new TickTrace();
            receiver.Clock = first;
            scene.Bell.Clock = second;
            first.Observe = tick =>
            {
                if (tick == 4) scene.Host.enabled = false;
            };
            scene.Host.Bind(scene.Lift, scene.Bell, receiver);
            scene.At(30);
            Assert.AreEqual(5, first.Ends);
            Assert.AreEqual(4, second.Ends);
            Assert.AreEqual(1, first.Releases);
            Assert.AreEqual(1, second.Releases);
            Assert.AreEqual(-1, scene.Host.Tick);
            first.Observe = null;
            scene.Host.enabled = true;
            scene.At(2);
            Assert.AreEqual(3, first.Next);
            Assert.AreEqual(3, second.Next);
            Assert.AreEqual(0, first.Errors + second.Errors);
        }

        [Test]
        public void TickEndIgnoresAnUnboundOrMissingReceiverWhileOtherActorsAdvance()
        {
            using var scene = new LiftScene();
            var unused = scene.Root.AddComponent<PoseReceiver>();
            var trace = new TickTrace();
            unused.Clock = trace;
            scene.Host.Bind(scene.Lift, scene.Bell, unused);
            scene.At(45);
            Assert.AreEqual(0, trace.Starts);
            scene.Bell.Clock = trace;
            scene.Host.Bind(scene.Lift, scene.Bell);
            var count = trace.Ends;
            scene.Bell.enabled = false;
            scene.At(50);
            Assert.AreEqual(count, trace.Ends);
            Object.DestroyImmediate(scene.Bell);
            scene.At(61);
            Assert.AreEqual(count, trace.Ends);
            Assert.AreEqual(61, scene.Host.Tick);
            Assert.AreEqual(100, scene.Root.transform.localPosition.y);
            scene.Host.Stop();
            Assert.AreEqual(1, trace.Releases);
        }

        [Test]
        public void WarmSharedTickEnd()
        {
            using var scene = new LiftScene();
            var trace = new TickTrace();
            scene.Bell.Clock = trace;
            scene.Host.Bind(scene.Lift, scene.Bell);
            const int runs = 40;
            for (var i = 0; i < 3; i++) Sweep();
            var start = trace.Ends;
            var timer = new System.Diagnostics.Stopwatch();
            var before = GC.GetAllocatedBytesForCurrentThread();
            timer.Start();
            for (var i = 0; i < runs; i++) Sweep();
            timer.Stop();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(runs * 75, trace.Ends - start);
            Assert.AreEqual(0, trace.Errors);
            Assert.AreEqual(10, scene.Bell.Rings);
            Assert.AreEqual(100f, scene.Root.transform.localPosition.y);
            TestContext.WriteLine($"One director, shared tick end, {runs} sweeps, 75 evaluations/sweep, {timer.Elapsed.TotalMilliseconds} ms, {allocated} managed bytes");
            Assert.AreEqual(0, allocated);

            void Sweep()
            {
                for (var i = 0; i < 75; i++) scene.At(i);
            }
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


        [TestCase(false, false, false)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        [TestCase(true, true, true)]
        public void NativeDirectorAndForwardSeekRespectEachMarkersTrackMute(bool global, bool ordinary, bool parent)
        {
            WithMarkerMuteScene(global, ordinary, parent, scene =>
            {
                scene.Player.RebuildGraph();
                scene.At(0);
                scene.At(45);
                Assert.AreEqual(global ? 0 : 3, scene.Bell.Rings, "Native Director evaluate crossed the global marker.");
                scene.Host.Seek(0.9);
                int middle = (global ? 0 : 3) + (parent ? 0 : 11);
                Assert.AreEqual(middle, scene.Bell.Rings, "Forward seek crossed the nested track marker.");
                scene.Host.Seek(1);
                int all = middle + (ordinary ? 0 : 7);
                Assert.AreEqual(all, scene.Bell.Rings, "Forward seek crossed the ordinary track marker.");
                scene.Host.Seek(1);
                Assert.AreEqual(all, scene.Bell.Rings, "A same-tick seek did not re-emit.");
                scene.Host.Seek(0.5);
                Assert.AreEqual(0, scene.Bell.Rings, "Rewind rebuilt the earlier position.");
                scene.Host.Seek(1);
                Assert.AreEqual(all, scene.Bell.Rings, "Forward seek replayed each enabled marker once.");
            });
        }

        [TestCase(false, false, false)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        [TestCase(true, true, true)]
        public void PortableJsonOmitsMutedMarkersAndRetainsTheEnabledTicks(bool global, bool ordinary, bool parent)
        {
            WithMarkerMuteScene(global, ordinary, parent, scene =>
            {
                uint rate = TlProjectSettings.instance.TicksPerSecond;
                var expected = new (uint Tick, int Rings)?[]
                {
                    global ? null : (TlTimelinePacker.Ticks(.75, rate), 3),
                    parent ? null : (TlTimelinePacker.Ticks(.9, rate), 11),
                    ordinary ? null : (rate, 7)
                }.Where(item => item.HasValue).Select(item => item.Value).ToArray();
                var directory = Path.Combine(Path.GetTempPath(), "tl-marker-mute-" + Guid.NewGuid().ToString("N"));
                try
                {
                    var assetDir = Path.Combine(directory, "asset");
                    var actorDir = Path.Combine(directory, "actor");
                    Check(TlExport.ExportJson(new[] { scene.Timeline }, assetDir).Single(), assetDir);
                    Check(TlExport.ExportJson(new[] { scene.Player }, actorDir).Single(), actorDir);
                }
                finally
                {
                    if (Directory.Exists(directory)) Directory.Delete(directory, true);
                }

                void Check(string file, string folder)
                {
                    using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, file + ".json")));
                    var rows = json.RootElement.TryGetProperty("markers", out var markers)
                        ? markers.EnumerateArray().Select(marker => (
                            marker.GetProperty("tick").GetUInt32(),
                            marker.GetProperty("data").GetProperty("Rings").GetInt32())).ToArray()
                        : Array.Empty<(uint, int)>();
                    CollectionAssert.AreEqual(expected, rows);
                }
            });
        }

        [Test]
        public void ExistingDirectorPreviewRebuildsWhenGlobalMarkerMuteChangesAtTheSameTick()
        {
            uint rate = TlPreviewHook.AuthoringRate;
            try
            {
                TlPreviewHook.AuthoringRate = 120;
                WithMarkerMuteScene(false, false, false, scene =>
                {
                    scene.Player.RebuildGraph();
                    scene.Host.Seek(1);
                    Assert.AreEqual(120, scene.Host.Tick);
                    Assert.AreEqual(21, scene.Bell.Rings);
                    scene.Timeline.markerTrack.muted = true;
                    scene.Host.Seek(1);
                    Assert.AreEqual(120, scene.Host.Tick);
                    Assert.AreEqual(18, scene.Bell.Rings);
                    scene.Timeline.markerTrack.muted = false;
                    scene.Host.Seek(1);
                    Assert.AreEqual(120, scene.Host.Tick);
                    Assert.AreEqual(21, scene.Bell.Rings);
                });
            }
            finally
            {
                TlPreviewHook.AuthoringRate = rate;
            }
        }

        [Test]
        public void GlobalMarkerMutePreservesStoredRateAndTimelineSettings()
        {
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            timeline.CreateMarkerTrack();
            var track = timeline.markerTrack;
            var bell = track.CreateMarker<TlMarker>(0.75);
            bell.Data = new DirectorExample_Bell_TlMarkerData { Rings = 3 };
            var settings = track.CreateMarker<TlTimelineSettings>(0);
            settings.Channel = 2;
            try
            {
                using var serialized = new SerializedObject(bell);
                serialized.FindProperty("bakedRate").intValue = 120;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Check();
                track.muted = true;
                Check();
                track.muted = false;
                Check();
            }
            finally
            {
                Object.DestroyImmediate(settings);
                Object.DestroyImmediate(bell);
                Object.DestroyImmediate(track);
                Object.DestroyImmediate(timeline);
            }

            void Check()
            {
                Assert.AreEqual(120u, TlSequence.StoredRate(timeline));
                Assert.AreSame(settings, TlDirectorTimelines.Settings(timeline));
                Assert.AreEqual(2, settings.Channel);
            }
        }

        static void WithMarkerMuteScene(bool global, bool ordinary, bool parent, Action<LiftScene> verify)
        {
            var stage = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                using var scene = new LiftScene(stage);
                Assert.AreEqual(stage, scene.Root.scene);
                scene.Timeline.name = "MarkerMuteLift";
                var control = scene.Timeline.CreateTrack<TlTrack>(null, "Audible control");
                control.Template = new Tl_Unity_Lift_TlData();
                var clip = control.CreateClip<TlClip>();
                clip.start = 0;
                clip.duration = 1.25;
                ((TlClip)clip.asset).Data = new Tl_Unity_Lift_TlData { Height = 10 };
                var track = scene.Timeline.GetOutputTracks().OfType<TlTrack>().Single(item => item != control);
                var group = scene.Timeline.CreateTrack<GroupTrack>(null, "Parent group");
                var child = scene.Timeline.CreateTrack<TlTrack>(group, "Grouped markers");
                child.Template = new Tl_Unity_Lift_TlData();
                var groupedClip = child.CreateClip<TlClip>();
                groupedClip.start = 0;
                groupedClip.duration = 1.25;
                ((TlClip)groupedClip.asset).Data = new Tl_Unity_Lift_TlData();
                child.CreateMarker<TlMarker>(0.9).Data = new DirectorExample_Bell_TlMarkerData { Rings = 11 };
                try
                {
                    scene.Timeline.markerTrack.muted = global;
                    track.muted = ordinary;
                    group.muted = parent;
                    Assert.AreEqual(parent, child.mutedInHierarchy);
                    Assert.Contains(child, scene.Timeline.GetOutputTracks().ToArray());
                    verify(scene);
                }
                finally
                {
                    scene.Timeline.DeleteTrack(group);
                }
            }
            finally
            {
                Assert.IsTrue(UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage));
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
