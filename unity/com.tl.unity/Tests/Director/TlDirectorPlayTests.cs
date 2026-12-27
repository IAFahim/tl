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

        public LiftScene()
        {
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

    public class TlDirectorPlayTests
    {
#if UNITY_EDITOR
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
